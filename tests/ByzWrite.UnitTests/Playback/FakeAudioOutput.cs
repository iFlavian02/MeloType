using System.Buffers.Binary;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.UnitTests.Playback;

/// <summary>
/// Deterministic in-memory <see cref="IAudioOutput"/> test double that pulls interleaved
/// little-endian IEEE 754 float PCM frames from the active stream and tracks exact frame counts.
/// </summary>
internal sealed class FakeAudioOutput : IAudioOutput
{
    private readonly List<float> _capturedSamples = [];
    private Stream? _activeStream;
    private AudioDeviceConfig? _activeConfig;
    private long _currentSamplePosition;
    private bool _isPlaying;
    private bool _disposed;

    public long CurrentSamplePosition => Interlocked.Read(ref _currentSamplePosition);

    public bool IsPlaying => _isPlaying;

    public Diagnostic? LastDeviceFault { get; private set; }

    public bool IsDisposed => _disposed;

    public int StartCallCount { get; private set; }

    public int StopCallCount { get; private set; }

    public Diagnostic? StartFailureDiagnostic { get; set; }

    public Stream? LastStartedStream { get; private set; }

    public AudioDeviceConfig? LastConfig => _activeConfig;

    public IReadOnlyList<float> CapturedSamples => _capturedSamples;

    public event EventHandler<Diagnostic>? DeviceFaulted;

    public void SimulateDeviceLost(Diagnostic? fault = null, bool raiseEvent = true)
    {
        var diagnostic = fault ?? Diagnostic.Error(
            DiagnosticCodes.AudioDeviceLost,
            "Simulated audio device detachment.");
        _isPlaying = false;
        _activeStream = null;
        LastDeviceFault = diagnostic;
        if (raiseEvent)
        {
            DeviceFaulted?.Invoke(this, diagnostic);
        }
    }

    public float[] GetChannelSamples(int channel = 0)
    {
        var channels = _activeConfig?.Channels ?? AudioPcmFormat.DefaultChannels;
        var frameCount = _capturedSamples.Count / channels;
        var result = new float[frameCount];
        for (var i = 0; i < frameCount; i++)
        {
            result[i] = _capturedSamples[(i * channels) + channel];
        }

        return result;
    }

    public Task<Result<Unit, Diagnostic>> StartAsync(
        Stream pcmStream,
        AudioDeviceConfig config,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_disposed)
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.AudioOutputDisposed,
                "FakeAudioOutput has been disposed."));
        }

        if (pcmStream is null || !pcmStream.CanRead)
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.AudioInvalidConfig,
                "PCM stream must be readable."));
        }

        if (config is null
            || !AudioPcmFormat.IsValidSampleRate(config.SampleRateHz)
            || !AudioPcmFormat.IsValidChannelCount(config.Channels))
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.AudioInvalidConfig,
                "Invalid audio device config."));
        }

        if (StartFailureDiagnostic is { } failure)
        {
            LastDeviceFault = failure;
            return Task.FromResult(Result.Fail<Unit>(failure));
        }

        _capturedSamples.Clear();
        _activeStream = pcmStream;
        LastStartedStream = pcmStream;
        LastDeviceFault = null;
        _activeConfig = config;
        Interlocked.Exchange(ref _currentSamplePosition, 0);
        _isPlaying = true;
        StartCallCount++;

        return Task.FromResult(Result.Ok(Unit.Value));
    }

    public Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _isPlaying = false;
        _activeStream = null;
        StopCallCount++;

        return Task.FromResult(Result.Ok(Unit.Value));
    }

    /// <summary>
    /// Pulls up to <paramref name="frameCount"/> frames from the active stream, appending zeroed
    /// frames if the stream has ended or playback is stopped (so callers can verify no stuck notes).
    /// </summary>
    public int PumpFrames(int frameCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);

        if (_activeConfig is null)
        {
            return 0;
        }

        var channels = _activeConfig.Channels;
        var bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(channels);
        var bytesNeeded = checked(frameCount * bytesPerFrame);
        var buffer = new byte[bytesNeeded];

        var actualBytesRead = 0;
        if (_isPlaying && _activeStream is not null)
        {
            while (actualBytesRead < bytesNeeded)
            {
                var read = _activeStream.Read(buffer, actualBytesRead, bytesNeeded - actualBytesRead);
                if (read <= 0)
                {
                    _isPlaying = false;
                    _activeStream = null;
                    break;
                }

                actualBytesRead += read;
            }
        }

        var actualFrames = actualBytesRead / bytesPerFrame;
        if (actualFrames > 0)
        {
            Interlocked.Add(ref _currentSamplePosition, actualFrames);
        }

        var totalSamples = frameCount * channels;
        for (var i = 0; i < totalSamples; i++)
        {
            var byteOffset = i * sizeof(float);
            var sample = byteOffset + sizeof(float) <= actualBytesRead
                ? BinaryPrimitives.ReadSingleLittleEndian(buffer.AsSpan(byteOffset, sizeof(float)))
                : 0f;
            _capturedSamples.Add(sample);
        }

        return actualFrames;
    }

    public long PumpAllFrames(int chunkFrames = 512)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkFrames);

        while (_isPlaying)
        {
            if (PumpFrames(chunkFrames) == 0)
            {
                break;
            }
        }

        return CurrentSamplePosition;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _isPlaying = false;
        _activeStream = null;
        _disposed = true;
    }
}
