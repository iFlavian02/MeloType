using System.Collections.Immutable;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Desktop.Services;

public sealed record PlaybackStartOutcome(
    bool Started,
    PerformanceTimeline? Timeline,
    ImmutableArray<Diagnostic> Diagnostics,
    bool WasEmptyTimeline);

/// <summary>
/// Coordinates score compilation, two-voice PCM synthesis, audio device transport
/// (<see cref="IAudioOutput"/>), and sample-clock-driven UI position publication.
/// </summary>
public sealed class PlaybackCoordinator : IDisposable
{
    private const string PlayOperationName = "Playback.Play";
    private const string PlayFromOperationName = "Playback.PlayFrom";
    private const string PauseOperationName = "Playback.Pause";
    private const string StopOperationName = "Playback.Stop";

    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(20);

    private readonly IScoreInterpreter _scoreInterpreter;
    private readonly ITimelineSynthesizer _synthesizer;
    private readonly IAudioOutput _audioOutput;
    private readonly IOperationLogger _logger;
    private readonly IUiThreadDispatcher _uiDispatcher;
    private readonly TimeSpan _pollInterval;
    private readonly SemaphoreSlim _transportLock = new(1, 1);

    private Timer? _pollTimer;
    private PcmAudioStream? _activeStream;
    private TimelineSampleMap? _sampleMap;
    private PlaybackContext? _activeContext;
    private PlaybackState _state = PlaybackState.Stopped;
    private VoiceMixSettings _mixSettings = new();
    private long _baseFrameOffset;
    private long _pausedFrame;
    private long _generation;
    private int _uiSyncPending;
    private int _disposed;

    public PlaybackCoordinator(
        IScoreInterpreter scoreInterpreter,
        ITimelineSynthesizer synthesizer,
        IAudioOutput audioOutput,
        IOperationLogger logger,
        IUiThreadDispatcher? uiDispatcher = null,
        TimeSpan? pollInterval = null)
    {
        ArgumentNullException.ThrowIfNull(scoreInterpreter);
        ArgumentNullException.ThrowIfNull(synthesizer);
        ArgumentNullException.ThrowIfNull(audioOutput);
        ArgumentNullException.ThrowIfNull(logger);

        if (pollInterval is { } interval && interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollInterval), pollInterval, "Poll interval must be positive.");
        }

        _scoreInterpreter = scoreInterpreter;
        _synthesizer = synthesizer;
        _audioOutput = audioOutput;
        _logger = logger;
        _uiDispatcher = uiDispatcher ?? new SynchronizationContextUiDispatcher();
        _pollInterval = pollInterval ?? DefaultPollInterval;
    }

    public PlaybackState State => _state;

    public PlaybackPositionSnapshot CurrentPosition { get; private set; } = PlaybackPositionSnapshot.Stopped;

    public VoiceMixSettings MixSettings => _mixSettings;

    public event EventHandler<PlaybackPositionSnapshot>? PositionChanged;

    public async Task<Result<PlaybackStartOutcome, Diagnostic>> PlayOrResumeAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(initialPitch);
        ArgumentNullException.ThrowIfNull(mixSettings);

        var opId = _logger.BeginOperation(PlayOperationName);
        if (IsDisposed())
        {
            var diag = Diagnostic.Error(DiagnosticCodes.AudioOutputDisposed, "Playback coordinator has been disposed.");
            _logger.LogDiagnostic(opId, PlayOperationName, diag);
            return Result.Fail<PlaybackStartOutcome>(diag);
        }

        if (!double.IsFinite(tempoBpm) || tempoBpm <= 0.0)
        {
            var diag = Diagnostic.Error(DiagnosticCodes.PlaybackInvalidOptions, "Tempo must be a finite positive number.");
            _logger.LogDiagnostic(opId, PlayOperationName, diag);
            return Result.Fail<PlaybackStartOutcome>(diag);
        }

        var normalizedMix = NormalizeMix(mixSettings);
        _mixSettings = normalizedMix;

        await _transportLock.WaitAsync(cancellationToken);
        try
        {
            if (IsDisposed())
            {
                var diag = Diagnostic.Error(DiagnosticCodes.AudioOutputDisposed, "Playback coordinator has been disposed.");
                _logger.LogDiagnostic(opId, PlayOperationName, diag);
                return Result.Fail<PlaybackStartOutcome>(diag);
            }

            if (_state == PlaybackState.Playing)
            {
                ApplyMixToActiveStream(normalizedMix);
                _logger.CompleteOperation(opId, PlayOperationName);
                return Result.Ok(new PlaybackStartOutcome(
                    Started: true,
                    Timeline: null,
                    Diagnostics: ImmutableArray<Diagnostic>.Empty,
                    WasEmptyTimeline: false));
            }

            var requestedContext = new PlaybackContext(snapshot.Revision, sectionId, tempoBpm, initialPitch);

            // Exact resume: same revision, section, tempo, and initial pitch while paused.
            if (_state == PlaybackState.Paused
                && _activeStream is not null
                && _sampleMap is not null
                && _activeContext is not null
                && _activeContext.MatchesTransport(snapshot.Revision, sectionId, tempoBpm, initialPitch))
            {
                var resumeFrame = _pausedFrame >= _sampleMap.TotalFrames ? 0 : Math.Max(0, _pausedFrame);
                var bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(_activeStream.Channels);
                _activeStream.Seek(checked(resumeFrame * bytesPerFrame), SeekOrigin.Begin);
                ApplyMixToActiveStream(normalizedMix);

                _baseFrameOffset = resumeFrame;
                _pausedFrame = resumeFrame;

                var startResult = await _audioOutput.StartAsync(
                    _activeStream,
                    _activeStream.ToAudioDeviceConfig(),
                    cancellationToken);
                if (startResult.IsFailure)
                {
                    ResetToStoppedState(disposeStream: true);
                    _logger.LogDiagnostic(opId, PlayOperationName, startResult.Error);
                    PublishOnUi(PlaybackPositionSnapshot.Stopped);
                    return Result.Fail<PlaybackStartOutcome>(startResult.Error);
                }

                Interlocked.Increment(ref _generation);
                _state = PlaybackState.Playing;
                StartPollTimer();

                var resumeSnapshot = _sampleMap.ResolveAtSample(resumeFrame, PlaybackState.Playing);
                PublishOnUi(resumeSnapshot);
                _logger.CompleteOperation(opId, PlayOperationName);
                return Result.Ok(new PlaybackStartOutcome(
                    Started: true,
                    Timeline: null,
                    Diagnostics: ImmutableArray<Diagnostic>.Empty,
                    WasEmptyTimeline: false));
            }

            // If paused on the same revision and section but tempo/pitch changed, preserve beat position
            // and any PlayFrom origin node so playback continues inside the same sliced timeline.
            double? pausedBeat = null;
            InlineId? resumeStartNodeId = null;
            if (_state == PlaybackState.Paused
                && _sampleMap is not null
                && _activeContext is not null
                && _activeContext.Revision == snapshot.Revision
                && _activeContext.MusicSectionId == sectionId)
            {
                pausedBeat = _sampleMap.SampleToBeat(_pausedFrame);
                resumeStartNodeId = _activeContext.StartNodeId;
            }

            return await CompileAndStartLockedAsync(
                opId,
                PlayOperationName,
                snapshot,
                sectionId,
                resumeStartNodeId,
                tempoBpm,
                initialPitch,
                normalizedMix,
                pausedBeat,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, PlayOperationName);
            throw;
        }
        finally
        {
            _transportLock.Release();
        }
    }

    public async Task<Result<PlaybackStartOutcome, Diagnostic>> PlayFromAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        InlineId startNodeId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(initialPitch);
        ArgumentNullException.ThrowIfNull(mixSettings);

        var opId = _logger.BeginOperation(PlayFromOperationName);
        if (IsDisposed())
        {
            var diag = Diagnostic.Error(DiagnosticCodes.AudioOutputDisposed, "Playback coordinator has been disposed.");
            _logger.LogDiagnostic(opId, PlayFromOperationName, diag);
            return Result.Fail<PlaybackStartOutcome>(diag);
        }

        if (!double.IsFinite(tempoBpm) || tempoBpm <= 0.0)
        {
            var diag = Diagnostic.Error(DiagnosticCodes.PlaybackInvalidOptions, "Tempo must be a finite positive number.");
            _logger.LogDiagnostic(opId, PlayFromOperationName, diag);
            return Result.Fail<PlaybackStartOutcome>(diag);
        }

        var normalizedMix = NormalizeMix(mixSettings);
        _mixSettings = normalizedMix;

        await _transportLock.WaitAsync(cancellationToken);
        try
        {
            if (IsDisposed())
            {
                var diag = Diagnostic.Error(DiagnosticCodes.AudioOutputDisposed, "Playback coordinator has been disposed.");
                _logger.LogDiagnostic(opId, PlayFromOperationName, diag);
                return Result.Fail<PlaybackStartOutcome>(diag);
            }

            return await CompileAndStartLockedAsync(
                opId,
                PlayFromOperationName,
                snapshot,
                sectionId,
                startNodeId,
                tempoBpm,
                initialPitch,
                normalizedMix,
                seekBeat: null,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, PlayFromOperationName);
            throw;
        }
        finally
        {
            _transportLock.Release();
        }
    }

    private async Task<Result<PlaybackStartOutcome, Diagnostic>> CompileAndStartLockedAsync(
        OperationId opId,
        string operationName,
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        InlineId? startNodeId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings normalizedMix,
        double? seekBeat,
        CancellationToken cancellationToken)
    {
        StopPollTimer();
        Interlocked.Increment(ref _generation);
        await _audioOutput.StopAsync(cancellationToken);
        DisposeActiveStream();
        _sampleMap = null;
        _activeContext = null;

        var compileResult = _scoreInterpreter.Compile(
            snapshot,
            sectionId,
            new ScoreInterpretationOptions(
                UseMinimalProfile: true,
                InitialPitchOverride: initialPitch,
                TempoBpmOverride: tempoBpm));
        if (compileResult.IsFailure)
        {
            ResetToStoppedState(disposeStream: true);
            _logger.LogDiagnostic(opId, operationName, compileResult.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
            return Result.Fail<PlaybackStartOutcome>(compileResult.Error);
        }

        var timeline = compileResult.Value;
        if (startNodeId is { } originNodeId)
        {
            var sliceResult = timeline.PlayFrom(originNodeId);
            if (sliceResult.IsFailure)
            {
                ResetToStoppedState(disposeStream: true);
                _logger.LogDiagnostic(opId, operationName, sliceResult.Error);
                PublishOnUi(PlaybackPositionSnapshot.Stopped);
                return Result.Fail<PlaybackStartOutcome>(sliceResult.Error);
            }

            timeline = sliceResult.Value;
        }

        var mapResult = TimelineSampleMap.Create(
            timeline,
            AudioPcmFormat.DefaultSampleRateHz,
            tempoBpmOverride: tempoBpm);
        if (mapResult.IsFailure)
        {
            ResetToStoppedState(disposeStream: true);
            _logger.LogDiagnostic(opId, operationName, mapResult.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
            return Result.Fail<PlaybackStartOutcome>(mapResult.Error);
        }

        var sampleMap = mapResult.Value;
        if (sampleMap.TotalFrames <= 0)
        {
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
            _logger.CompleteOperation(opId, operationName);
            return Result.Ok(new PlaybackStartOutcome(
                Started: false,
                Timeline: timeline,
                Diagnostics: timeline.Diagnostics,
                WasEmptyTimeline: true));
        }

        var streamResult = _synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(
                SampleRateHz: sampleMap.SampleRateHz,
                Channels: AudioPcmFormat.DefaultChannels,
                TempoBpmOverride: tempoBpm),
            normalizedMix);
        if (streamResult.IsFailure)
        {
            ResetToStoppedState(disposeStream: true);
            _logger.LogDiagnostic(opId, operationName, streamResult.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
            return Result.Fail<PlaybackStartOutcome>(streamResult.Error);
        }

        var stream = streamResult.Value;
        var startFrame = seekBeat is { } beat
            ? Math.Clamp(sampleMap.BeatToFrame(beat), 0, Math.Max(0, sampleMap.TotalFrames - 1))
            : 0;

        if (startFrame > 0)
        {
            var bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(stream.Channels);
            stream.Seek(checked(startFrame * bytesPerFrame), SeekOrigin.Begin);
        }

        var outputStart = await _audioOutput.StartAsync(
            stream,
            stream.ToAudioDeviceConfig(),
            cancellationToken);
        if (outputStart.IsFailure)
        {
            stream.Dispose();
            ResetToStoppedState(disposeStream: false);
            _logger.LogDiagnostic(opId, operationName, outputStart.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
            return Result.Fail<PlaybackStartOutcome>(outputStart.Error);
        }

        Volatile.Write(ref _activeStream, stream);
        _sampleMap = sampleMap;
        _activeContext = new PlaybackContext(snapshot.Revision, sectionId, tempoBpm, initialPitch, startNodeId);
        _baseFrameOffset = startFrame;
        _pausedFrame = startFrame;
        _state = PlaybackState.Playing;
        Interlocked.Increment(ref _generation);
        StartPollTimer();

        var startSnapshot = sampleMap.ResolveAtSample(startFrame, PlaybackState.Playing);
        PublishOnUi(startSnapshot);
        _logger.CompleteOperation(opId, operationName);
        return Result.Ok(new PlaybackStartOutcome(
            Started: true,
            Timeline: timeline,
            Diagnostics: timeline.Diagnostics,
            WasEmptyTimeline: false));
    }

    public async Task<Result<Unit, Diagnostic>> PauseAsync(CancellationToken cancellationToken = default)
    {
        var opId = _logger.BeginOperation(PauseOperationName);
        if (IsDisposed())
        {
            _logger.CompleteOperation(opId, PauseOperationName);
            return Result.Ok(Unit.Value);
        }

        await _transportLock.WaitAsync(cancellationToken);
        try
        {
            if (IsDisposed() || _state != PlaybackState.Playing || _sampleMap is null)
            {
                _logger.CompleteOperation(opId, PauseOperationName);
                return Result.Ok(Unit.Value);
            }

            StopPollTimer();
            Interlocked.Increment(ref _generation);
            var stopResult = await _audioOutput.StopAsync(cancellationToken);

            var pausedFrame = Math.Clamp(
                _baseFrameOffset + _audioOutput.CurrentSamplePosition,
                0,
                _sampleMap.TotalFrames);

            if (pausedFrame >= _sampleMap.TotalFrames)
            {
                ResetToStoppedState(disposeStream: true);
                PublishOnUi(PlaybackPositionSnapshot.Stopped);
            }
            else
            {
                _pausedFrame = pausedFrame;
                _baseFrameOffset = pausedFrame;
                _state = PlaybackState.Paused;
                var pausedSnapshot = _sampleMap.ResolveAtSample(pausedFrame, PlaybackState.Paused);
                PublishOnUi(pausedSnapshot);
            }

            if (stopResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, PauseOperationName, stopResult.Error);
                return stopResult;
            }

            _logger.CompleteOperation(opId, PauseOperationName);
            return Result.Ok(Unit.Value);
        }
        finally
        {
            _transportLock.Release();
        }
    }

    public async Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default)
    {
        var opId = _logger.BeginOperation(StopOperationName);
        if (IsDisposed())
        {
            _logger.CompleteOperation(opId, StopOperationName);
            return Result.Ok(Unit.Value);
        }

        await _transportLock.WaitAsync(cancellationToken);
        try
        {
            StopPollTimer();
            Interlocked.Increment(ref _generation);
            var stopResult = await _audioOutput.StopAsync(cancellationToken);
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);

            if (stopResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, StopOperationName, stopResult.Error);
                return stopResult;
            }

            _logger.CompleteOperation(opId, StopOperationName);
            return Result.Ok(Unit.Value);
        }
        finally
        {
            _transportLock.Release();
        }
    }

    public void SetMelodyVolume(double volume)
    {
        var clamped = ClampUnit(volume);
        _mixSettings = _mixSettings with { MelodyVolume = clamped };
        var stream = Volatile.Read(ref _activeStream);
        if (stream is not null)
        {
            stream.VolumeControl.MelodyVolume = clamped;
        }
    }

    public void SetIsonVolume(double volume)
    {
        var clamped = ClampUnit(volume);
        _mixSettings = _mixSettings with { IsonVolume = clamped };
        var stream = Volatile.Read(ref _activeStream);
        if (stream is not null)
        {
            stream.VolumeControl.IsonVolume = clamped;
        }
    }

    public void SetMasterGain(double gain)
    {
        var clamped = ClampUnit(gain);
        _mixSettings = _mixSettings with { MasterGain = clamped };
        var stream = Volatile.Read(ref _activeStream);
        if (stream is not null)
        {
            stream.VolumeControl.MasterGain = clamped;
        }
    }

    /// <summary>
    /// Requests a coalesced sample-clock read marshaled through <see cref="IUiThreadDispatcher.Post"/>.
    /// Safe to invoke from background timer ticks or deterministic tests.
    /// </summary>
    public void RequestClockSync()
    {
        if (IsDisposed() || _state != PlaybackState.Playing)
        {
            return;
        }

        if (Interlocked.Exchange(ref _uiSyncPending, 1) != 0)
        {
            return;
        }

        _uiDispatcher.Post(ProcessClockSyncOnUiThread);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        StopPollTimer();
        Interlocked.Increment(ref _generation);

        try
        {
            var stopTask = _audioOutput.StopAsync(CancellationToken.None);
            if (!stopTask.IsCompleted)
            {
                // Avoid deadlocking if called on a UI thread whose SynchronizationContext cannot pump.
                Task.Run(async () => await stopTask.ConfigureAwait(false)).GetAwaiter().GetResult();
            }
            else
            {
                _ = stopTask.GetAwaiter().GetResult();
            }
        }
        catch (ObjectDisposedException)
        {
        }
        catch (OperationCanceledException)
        {
        }

        DisposeActiveStream();
        _sampleMap = null;
        _activeContext = null;
        _state = PlaybackState.Stopped;
        _baseFrameOffset = 0;
        _pausedFrame = 0;
        _transportLock.Dispose();
    }

    private void ProcessClockSyncOnUiThread()
    {
        Interlocked.Exchange(ref _uiSyncPending, 0);

        if (IsDisposed() || _state != PlaybackState.Playing || _sampleMap is null)
        {
            return;
        }

        var expectedGeneration = Interlocked.Read(ref _generation);
        var outputPosition = _audioOutput.CurrentSamplePosition;
        var outputIsPlaying = _audioOutput.IsPlaying;
        var absoluteFrame = Math.Clamp(_baseFrameOffset + outputPosition, 0, _sampleMap.TotalFrames);

        if (!outputIsPlaying || absoluteFrame >= _sampleMap.TotalFrames)
        {
            _ = CompleteNaturalEndAsync(expectedGeneration);
            return;
        }

        var snapshot = _sampleMap.ResolveAtSample(absoluteFrame, PlaybackState.Playing);
        PublishPositionDirect(snapshot);
    }

    private async Task CompleteNaturalEndAsync(long expectedGeneration)
    {
        if (IsDisposed())
        {
            return;
        }

        try
        {
            await _transportLock.WaitAsync();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (IsDisposed() || Interlocked.Read(ref _generation) != expectedGeneration || _state != PlaybackState.Playing)
            {
                return;
            }

            StopPollTimer();
            Interlocked.Increment(ref _generation);
            await _audioOutput.StopAsync(CancellationToken.None);
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped);
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            if (!IsDisposed())
            {
                _transportLock.Release();
            }
        }
    }

    private void StartPollTimer()
    {
        StopPollTimer();
        _pollTimer = new Timer(static state => ((PlaybackCoordinator)state!).RequestClockSync(), this, _pollInterval, _pollInterval);
    }

    private void StopPollTimer()
    {
        var timer = Interlocked.Exchange(ref _pollTimer, null);
        timer?.Dispose();
    }

    private void ResetToStoppedState(bool disposeStream)
    {
        StopPollTimer();
        if (disposeStream)
        {
            DisposeActiveStream();
        }

        _sampleMap = null;
        _activeContext = null;
        _baseFrameOffset = 0;
        _pausedFrame = 0;
        _state = PlaybackState.Stopped;
    }

    private void DisposeActiveStream()
    {
        var stream = Interlocked.Exchange(ref _activeStream, null);
        stream?.Dispose();
    }

    private void ApplyMixToActiveStream(VoiceMixSettings mix)
    {
        var stream = Volatile.Read(ref _activeStream);
        if (stream is null)
        {
            return;
        }

        stream.VolumeControl.MelodyVolume = mix.MelodyVolume;
        stream.VolumeControl.IsonVolume = mix.IsonVolume;
        stream.VolumeControl.MasterGain = mix.MasterGain;
    }

    private void PublishOnUi(PlaybackPositionSnapshot snapshot)
    {
        if (_uiDispatcher.CheckAccess())
        {
            PublishPositionDirect(snapshot);
            return;
        }

        _uiDispatcher.Post(() => PublishPositionDirect(snapshot));
    }

    private void PublishPositionDirect(PlaybackPositionSnapshot snapshot)
    {
        CurrentPosition = snapshot;
        PositionChanged?.Invoke(this, snapshot);
    }

    private bool IsDisposed() => Volatile.Read(ref _disposed) != 0;

    private static VoiceMixSettings NormalizeMix(VoiceMixSettings mix)
        => new(
            ClampUnit(mix.MelodyVolume),
            ClampUnit(mix.IsonVolume),
            ClampUnit(mix.MasterGain));

    private static double ClampUnit(double value)
        => double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.0;

    private sealed record PlaybackContext(
        DocumentRevision Revision,
        MusicSectionId MusicSectionId,
        double TempoBpm,
        PitchDescriptor InitialPitch,
        InlineId? StartNodeId = null)
    {
        public bool MatchesTransport(
            DocumentRevision revision,
            MusicSectionId sectionId,
            double tempoBpm,
            PitchDescriptor initialPitch)
            => Revision == revision
                && MusicSectionId == sectionId
                && TempoBpm.Equals(tempoBpm)
                && Equals(InitialPitch, initialPitch);
    }
}
