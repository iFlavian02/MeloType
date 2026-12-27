using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Synthesis;

/// <summary>
/// Streaming, seekable PCM synthesizer mixing one melody voice and one monophonic ison voice.
/// </summary>
internal sealed class TimelinePcmStream : PcmAudioStream
{
    private const double TwoPi = Math.PI * 2.0;
    private const double NyquistGuardRatio = 0.45;
    private const double MelodyMixWeight = 0.50;
    private const double IsonMixWeight = 0.40;
    private const double CombinedBaseWeight = MelodyMixWeight + IsonMixWeight;
    private const double VolumeSmoothingMs = 5.0;

    private readonly int _sampleRateHz;
    private readonly int _channels;
    private readonly int _bytesPerFrame;
    private readonly long _totalFrames;
    private readonly ImmutableArray<SynthesizedNoteSegment> _melodySegments;
    private readonly ImmutableArray<SynthesizedNoteSegment> _isonSegments;
    private readonly double _headroomPeakLimit;
    private readonly double _headroomScale;
    private readonly double _maxVolumeStepPerFrame;
    private readonly VoiceVolumeControl _volumeControl;
    private readonly byte[] _stagingFrameBytes;

    private int _stagingOffset;
    private int _stagingLength;
    private long _currentFrame;
    private int _melodyCursor;
    private int _isonCursor;
    private double _melodyPhase;
    private double _isonPhase;
    private long _melodyPhaseFrame = -1;
    private long _isonPhaseFrame = -1;
    private double _smoothedMelodyVolume;
    private double _smoothedIsonVolume;
    private double _smoothedMasterGain;
    private bool _disposed;

    public TimelinePcmStream(
        int sampleRateHz,
        int channels,
        long totalFrames,
        ImmutableArray<SynthesizedNoteSegment> melodySegments,
        ImmutableArray<SynthesizedNoteSegment> isonSegments,
        double headroomPeakLimit,
        VoiceMixSettings initialMix)
    {
        _sampleRateHz = sampleRateHz;
        _channels = channels;
        _bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(channels);
        _totalFrames = totalFrames;
        _melodySegments = melodySegments;
        _isonSegments = isonSegments;
        _headroomPeakLimit = headroomPeakLimit;
        _headroomScale = Math.Min(1.0, headroomPeakLimit / CombinedBaseWeight);
        _maxVolumeStepPerFrame = 1.0 / Math.Max(1.0, (VolumeSmoothingMs / 1000.0) * sampleRateHz);
        _volumeControl = new VoiceVolumeControl(initialMix);
        _stagingFrameBytes = new byte[_bytesPerFrame];

        _smoothedMelodyVolume = initialMix.MelodyVolume;
        _smoothedIsonVolume = initialMix.IsonVolume;
        _smoothedMasterGain = initialMix.MasterGain;
    }

    public override int SampleRateHz => _sampleRateHz;

    public override int Channels => _channels;

    public override long TotalFrames => _totalFrames;

    public override IVoiceVolumeController VolumeControl => _volumeControl;

    public override bool CanRead => !_disposed;

    public override bool CanSeek => !_disposed;

    public override bool CanWrite => false;

    public override long Length
    {
        get
        {
            ThrowIfDisposed();
            return checked(_totalFrames * _bytesPerFrame);
        }
    }

    public override long Position
    {
        get
        {
            ThrowIfDisposed();
            return checked((_currentFrame * _bytesPerFrame) - (_stagingLength - _stagingOffset));
        }
        set
        {
            ThrowIfDisposed();
            Seek(value, SeekOrigin.Begin);
        }
    }

    public override int ReadFrames(Span<float> destination)
    {
        ThrowIfDisposed();

        var requestedFrames = destination.Length / _channels;
        if (requestedFrames <= 0 || _currentFrame >= _totalFrames)
        {
            return 0;
        }

        // Reset any buffered sub-frame staging bytes when switching to frame-aligned reads.
        _stagingOffset = 0;
        _stagingLength = 0;

        var framesToRender = (int)Math.Min(requestedFrames, _totalFrames - _currentFrame);
        var nyquistLimitHz = _sampleRateHz * NyquistGuardRatio;

        var targetMelodyVol = _volumeControl.MelodyVolume;
        var targetIsonVol = _volumeControl.IsonVolume;
        var targetMasterGain = _volumeControl.MasterGain;

        for (var i = 0; i < framesToRender; i++)
        {
            var frame = _currentFrame;

            _smoothedMelodyVolume = MoveToward(_smoothedMelodyVolume, targetMelodyVol, _maxVolumeStepPerFrame);
            _smoothedIsonVolume = MoveToward(_smoothedIsonVolume, targetIsonVol, _maxVolumeStepPerFrame);
            _smoothedMasterGain = MoveToward(_smoothedMasterGain, targetMasterGain, _maxVolumeStepPerFrame);

            var melodySample = RenderVoiceSample(
                _melodySegments,
                ref _melodyCursor,
                ref _melodyPhase,
                ref _melodyPhaseFrame,
                frame,
                isMelody: true,
                nyquistLimitHz);

            var isonSample = RenderVoiceSample(
                _isonSegments,
                ref _isonCursor,
                ref _isonPhase,
                ref _isonPhaseFrame,
                frame,
                isMelody: false,
                nyquistLimitHz);

            var mixed = ((melodySample * MelodyMixWeight * _smoothedMelodyVolume)
                       + (isonSample * IsonMixWeight * _smoothedIsonVolume))
                       * _smoothedMasterGain
                       * _headroomScale;

            var clamped = (float)Math.Clamp(mixed, -_headroomPeakLimit, _headroomPeakLimit);
            var baseOffset = i * _channels;
            for (var ch = 0; ch < _channels; ch++)
            {
                destination[baseOffset + ch] = clamped;
            }

            _currentFrame++;
        }

        return framesToRender;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (offset + count > buffer.Length)
        {
            throw new ArgumentException("Offset and count exceed buffer length.", nameof(count));
        }

        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        ThrowIfDisposed();

        if (buffer.IsEmpty)
        {
            return 0;
        }

        var totalBytesRead = 0;

        // Drain any leftover partial-frame bytes first.
        if (_stagingOffset < _stagingLength)
        {
            var available = _stagingLength - _stagingOffset;
            var toCopy = Math.Min(available, buffer.Length);
            _stagingFrameBytes.AsSpan(_stagingOffset, toCopy).CopyTo(buffer);
            _stagingOffset += toCopy;
            totalBytesRead += toCopy;
            buffer = buffer[toCopy..];
        }

        // Write whole frames directly into the destination buffer when possible.
        var wholeFrames = buffer.Length / _bytesPerFrame;
        if (wholeFrames > 0 && _currentFrame < _totalFrames)
        {
            var wholeBytes = wholeFrames * _bytesPerFrame;
            if (BitConverter.IsLittleEndian)
            {
                var floatDest = MemoryMarshal.Cast<byte, float>(buffer[..wholeBytes]);
                var framesRead = ReadFrames(floatDest);
                var bytesRead = framesRead * _bytesPerFrame;
                totalBytesRead += bytesRead;
                buffer = buffer[bytesRead..];
            }
            else
            {
                Span<float> tempFloats = stackalloc float[_channels];
                for (var f = 0; f < wholeFrames && _currentFrame < _totalFrames; f++)
                {
                    if (ReadFrames(tempFloats) == 0)
                    {
                        break;
                    }

                    WriteFrameLittleEndian(tempFloats, buffer);
                    buffer = buffer[_bytesPerFrame..];
                    totalBytesRead += _bytesPerFrame;
                }
            }
        }

        // Stage one final frame if caller requested a non-frame-aligned byte count.
        if (!buffer.IsEmpty && _currentFrame < _totalFrames)
        {
            Span<float> singleFrame = stackalloc float[_channels];
            if (ReadFrames(singleFrame) == 1)
            {
                WriteFrameLittleEndian(singleFrame, _stagingFrameBytes);
                _stagingLength = _bytesPerFrame;
                var toCopy = Math.Min(_stagingLength, buffer.Length);
                _stagingFrameBytes.AsSpan(0, toCopy).CopyTo(buffer);
                _stagingOffset = toCopy;
                totalBytesRead += toCopy;
            }
        }

        return totalBytesRead;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        ThrowIfDisposed();

        var totalBytes = checked(_totalFrames * _bytesPerFrame);
        var targetByte = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => checked(Position + offset),
            SeekOrigin.End => checked(totalBytes + offset),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Invalid seek origin."),
        };

        if (targetByte < 0 || targetByte > totalBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset, "Seek target is outside stream bounds.");
        }

        var targetFrame = targetByte / _bytesPerFrame;
        var byteRemainder = (int)(targetByte % _bytesPerFrame);

        RepositionToFrame(targetFrame);

        if (byteRemainder > 0 && _currentFrame < _totalFrames)
        {
            Span<float> singleFrame = stackalloc float[_channels];
            if (ReadFrames(singleFrame) == 1)
            {
                WriteFrameLittleEndian(singleFrame, _stagingFrameBytes);
                _stagingLength = _bytesPerFrame;
                _stagingOffset = byteRemainder;
            }
        }

        return targetByte;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value)
        => throw new NotSupportedException("Synthesized PCM streams are read-only.");

    public override void Write(byte[] buffer, int offset, int count)
        => throw new NotSupportedException("Synthesized PCM streams are read-only.");

    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            _disposed = true;
        }

        base.Dispose(disposing);
    }

    private void RepositionToFrame(long targetFrame)
    {
        _stagingOffset = 0;
        _stagingLength = 0;
        _currentFrame = targetFrame;

        _melodyCursor = FindSegmentCursor(_melodySegments, targetFrame);
        _isonCursor = FindSegmentCursor(_isonSegments, targetFrame);

        _melodyPhaseFrame = -1;
        _isonPhaseFrame = -1;
        _melodyPhase = 0.0;
        _isonPhase = 0.0;

        if (_melodyCursor < _melodySegments.Length && _melodySegments[_melodyCursor].StartFrame <= targetFrame)
        {
            var seg = _melodySegments[_melodyCursor];
            _melodyPhase = ComputePhase(seg.FrequencyHz, targetFrame - seg.StartFrame);
            _melodyPhaseFrame = targetFrame;
        }

        if (_isonCursor < _isonSegments.Length && _isonSegments[_isonCursor].StartFrame <= targetFrame)
        {
            var seg = _isonSegments[_isonCursor];
            _isonPhase = ComputePhase(seg.FrequencyHz, targetFrame - seg.StartFrame);
            _isonPhaseFrame = targetFrame;
        }

        var snapshot = _volumeControl.Snapshot();
        _smoothedMelodyVolume = snapshot.MelodyVolume;
        _smoothedIsonVolume = snapshot.IsonVolume;
        _smoothedMasterGain = snapshot.MasterGain;
    }

    private double RenderVoiceSample(
        ImmutableArray<SynthesizedNoteSegment> segments,
        ref int cursor,
        ref double phase,
        ref long phaseFrame,
        long frame,
        bool isMelody,
        double nyquistLimitHz)
    {
        while (cursor < segments.Length && segments[cursor].EndFrame <= frame)
        {
            cursor++;
            phaseFrame = -1;
        }

        if (cursor >= segments.Length)
        {
            return 0.0;
        }

        var segment = segments[cursor];
        if (frame < segment.StartFrame)
        {
            return 0.0;
        }

        var localFrame = frame - segment.StartFrame;
        var phaseIncrement = (TwoPi * segment.FrequencyHz) / _sampleRateHz;

        if (phaseFrame != frame)
        {
            phase = ComputePhase(segment.FrequencyHz, localFrame);
        }

        var sample = SynthesizeTimbre(phase, segment.FrequencyHz, isMelody, nyquistLimitHz);
        var envelope = ComputeEnvelope(localFrame, segment.LengthFrames, segment.AttackFrames, segment.ReleaseFrames);

        phase += phaseIncrement;
        if (phase >= TwoPi)
        {
            phase %= TwoPi;
        }

        phaseFrame = frame + 1;
        return sample * envelope * segment.Intensity;
    }

    private double ComputePhase(double frequencyHz, long localFrame)
    {
        if (localFrame <= 0)
        {
            return 0.0;
        }

        var raw = (TwoPi * frequencyHz * localFrame) / _sampleRateHz;
        return raw % TwoPi;
    }

    private static double SynthesizeTimbre(double phase, double frequencyHz, bool isMelody, double nyquistLimitHz)
    {
        // Band-limited additive synthesis with harmonic weights summing to 1.0.
        var h1 = isMelody ? 0.72 : 0.82;
        var h2 = isMelody ? 0.20 : 0.14;
        var h3 = isMelody ? 0.08 : 0.04;

        var sample = h1 * Math.Sin(phase);
        if (frequencyHz * 2.0 < nyquistLimitHz)
        {
            sample += h2 * Math.Sin(phase * 2.0);
        }

        if (frequencyHz * 3.0 < nyquistLimitHz)
        {
            sample += h3 * Math.Sin(phase * 3.0);
        }

        return sample;
    }

    private static double ComputeEnvelope(long localFrame, long lengthFrames, long attackFrames, long releaseFrames)
    {
        if (localFrame < 0 || localFrame >= lengthFrames)
        {
            return 0.0;
        }

        if (attackFrames > 0 && localFrame < attackFrames)
        {
            var ratio = (double)localFrame / attackFrames;
            return 0.5 * (1.0 - Math.Cos(Math.PI * ratio));
        }

        var remainingFromEnd = (lengthFrames - 1) - localFrame;
        if (releaseFrames > 0 && remainingFromEnd < releaseFrames)
        {
            var ratio = (double)remainingFromEnd / releaseFrames;
            return 0.5 * (1.0 - Math.Cos(Math.PI * ratio));
        }

        return 1.0;
    }

    private static int FindSegmentCursor(ImmutableArray<SynthesizedNoteSegment> segments, long targetFrame)
    {
        var low = 0;
        var high = segments.Length;

        while (low < high)
        {
            var mid = low + ((high - low) / 2);
            if (segments[mid].EndFrame <= targetFrame)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private static double MoveToward(double current, double target, double maxDelta)
    {
        var diff = target - current;
        if (Math.Abs(diff) <= maxDelta)
        {
            return target;
        }

        return current + Math.CopySign(maxDelta, diff);
    }

    private static void WriteFrameLittleEndian(ReadOnlySpan<float> frameSamples, Span<byte> destination)
    {
        for (var ch = 0; ch < frameSamples.Length; ch++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(ch * sizeof(float), sizeof(float)), frameSamples[ch]);
        }
    }

    private void ThrowIfDisposed()
        => ObjectDisposedException.ThrowIf(_disposed, this);
}
