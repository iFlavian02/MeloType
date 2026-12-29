using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Contracts;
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
    private const string SemanticStopOperationName = "Playback.StopOnSemanticEdit";
    private const string DeviceFaultOperationName = "Playback.DeviceFault";

    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(20);

    private readonly IScoreInterpreter _scoreInterpreter;
    private readonly ITimelineSynthesizer _synthesizer;
    private readonly IAudioOutput _audioOutput;
    private readonly IOperationLogger _logger;
    private readonly IUiThreadDispatcher _uiDispatcher;
    private readonly TimeSpan _pollInterval;
    private readonly SemaphoreSlim _transportLock = new(1, 1);
    private readonly Lock _backgroundTasksLock = new();
    private readonly HashSet<Task> _backgroundTasks = [];

    private EditorSession? _attachedSession;
    private Timer? _pollTimer;
    private PcmAudioStream? _activeStream;
    private TimelineSampleMap? _sampleMap;
    private PlaybackContext? _activeContext;
    private PlaybackState _state = PlaybackState.Stopped;
    private VoiceMixSettings _mixSettings = new();
    private long _baseFrameOffset;
    private long _pausedFrame;
    private long _generation;
    private long _lastReportedFaultGeneration = -1;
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
        _audioOutput.DeviceFaulted += OnAudioDeviceFaulted;
    }

    public PlaybackState State => _state;

    public PlaybackPositionSnapshot CurrentPosition { get; private set; } = PlaybackPositionSnapshot.Stopped;

    public VoiceMixSettings MixSettings => _mixSettings;

    public event EventHandler<PlaybackPositionSnapshot>? PositionChanged;

    public event EventHandler<Diagnostic>? PlaybackFaulted;

    public void AttachSession(EditorSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        DetachSession();
        if (IsDisposed())
        {
            return;
        }

        _attachedSession = session;
        session.SnapshotPublishing += OnSessionSnapshotPublishing;
    }

    public void DetachSession()
    {
        var previous = _attachedSession;
        _attachedSession = null;
        if (previous is not null)
        {
            previous.SnapshotPublishing -= OnSessionSnapshotPublishing;
        }

        if (_state != PlaybackState.Stopped || Volatile.Read(ref _activeStream) is not null)
        {
            StopImmediatelyForInvalidation(StopOperationName);
        }
    }

    public async Task WaitForIdleAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            Task[] snapshot;
            lock (_backgroundTasksLock)
            {
                if (_backgroundTasks.Count == 0)
                {
                    return;
                }

                snapshot = [.. _backgroundTasks];
            }

            await Task.WhenAll(snapshot).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public Task<Result<PlaybackStartOutcome, Diagnostic>> PlayOrResumeAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        CancellationToken cancellationToken = default)
        => PlayOrResumeAsync(
            snapshot,
            sectionId,
            tempoBpm,
            initialPitch,
            mixSettings,
            scaleProfileOverride: null,
            useMinimalProfile: true,
            cancellationToken);

    public async Task<Result<PlaybackStartOutcome, Diagnostic>> PlayOrResumeAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        ScaleProfileRef? scaleProfileOverride,
        bool useMinimalProfile,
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

            var requestedContext = new PlaybackContext(
                snapshot.Revision,
                sectionId,
                tempoBpm,
                initialPitch,
                StartNodeId: null,
                ScaleProfileOverride: scaleProfileOverride,
                UseMinimalProfile: useMinimalProfile);

            // Exact resume: same revision, section, tempo, initial pitch, and scale profile while paused.
            if (_state == PlaybackState.Paused
                && _activeStream is not null
                && _sampleMap is not null
                && _activeContext is not null
                && _activeContext.MatchesTransport(snapshot.Revision, sectionId, tempoBpm, initialPitch, scaleProfileOverride, useMinimalProfile))
            {
                if (IsSnapshotStaleForAttachedSession(snapshot))
                {
                    var staleGen = Interlocked.Increment(ref _generation);
                    ResetToStoppedState(disposeStream: true);
                    PublishOnUi(PlaybackPositionSnapshot.Stopped, staleGen);
                    _logger.CompleteOperation(opId, PlayOperationName);
                    return Result.Ok(new PlaybackStartOutcome(
                        Started: false,
                        Timeline: null,
                        Diagnostics: ImmutableArray<Diagnostic>.Empty,
                        WasEmptyTimeline: false));
                }

                var resumeFrame = _pausedFrame >= _sampleMap.TotalFrames ? 0 : Math.Max(0, _pausedFrame);
                var bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(_activeStream.Channels);
                _activeStream.Seek(checked(resumeFrame * bytesPerFrame), SeekOrigin.Begin);
                ApplyMixToActiveStream(normalizedMix);

                _baseFrameOffset = resumeFrame;
                _pausedFrame = resumeFrame;
                var startGeneration = Interlocked.Increment(ref _generation);

                var startResult = await _audioOutput.StartAsync(
                    _activeStream,
                    _activeStream.ToAudioDeviceConfig(),
                    cancellationToken);
                if (startResult.IsFailure)
                {
                    var failGen = Interlocked.Increment(ref _generation);
                    ResetToStoppedState(disposeStream: true);
                    _logger.LogDiagnostic(opId, PlayOperationName, startResult.Error);
                    PublishOnUi(PlaybackPositionSnapshot.Stopped, failGen);
                    return Result.Fail<PlaybackStartOutcome>(startResult.Error);
                }

                if (IsDisposed()
                    || Interlocked.Read(ref _generation) != startGeneration
                    || IsSnapshotStaleForAttachedSession(snapshot))
                {
                    await _audioOutput.StopAsync(CancellationToken.None);
                    ResetToStoppedState(disposeStream: true);
                    if (!IsDisposed() && Interlocked.Read(ref _generation) == startGeneration)
                    {
                        PublishOnUi(PlaybackPositionSnapshot.Stopped, startGeneration);
                    }

                    _logger.CompleteOperation(opId, PlayOperationName);
                    return Result.Ok(new PlaybackStartOutcome(
                        Started: false,
                        Timeline: null,
                        Diagnostics: ImmutableArray<Diagnostic>.Empty,
                        WasEmptyTimeline: false));
                }

                _state = PlaybackState.Playing;
                StartPollTimer();

                var resumeSnapshot = _sampleMap.ResolveAtSample(resumeFrame, PlaybackState.Playing);
                PublishOnUi(resumeSnapshot, startGeneration);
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
                scaleProfileOverride,
                useMinimalProfile,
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

    public Task<Result<PlaybackStartOutcome, Diagnostic>> PlayFromAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        InlineId startNodeId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        CancellationToken cancellationToken = default)
        => PlayFromAsync(
            snapshot,
            sectionId,
            startNodeId,
            tempoBpm,
            initialPitch,
            mixSettings,
            scaleProfileOverride: null,
            useMinimalProfile: true,
            cancellationToken);

    public async Task<Result<PlaybackStartOutcome, Diagnostic>> PlayFromAsync(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        InlineId startNodeId,
        double tempoBpm,
        PitchDescriptor initialPitch,
        VoiceMixSettings mixSettings,
        ScaleProfileRef? scaleProfileOverride,
        bool useMinimalProfile,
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
                scaleProfileOverride,
                useMinimalProfile,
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
        ScaleProfileRef? scaleProfileOverride,
        bool useMinimalProfile,
        CancellationToken cancellationToken)
    {
        StopPollTimer();
        var stopGen = Interlocked.Increment(ref _generation);
        await _audioOutput.StopAsync(cancellationToken);
        DisposeActiveStream();
        _sampleMap = null;
        _activeContext = null;

        if (IsSnapshotStaleForAttachedSession(snapshot))
        {
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
            _logger.CompleteOperation(opId, operationName);
            return Result.Ok(new PlaybackStartOutcome(
                Started: false,
                Timeline: null,
                Diagnostics: ImmutableArray<Diagnostic>.Empty,
                WasEmptyTimeline: false));
        }

        var compileResult = _scoreInterpreter.Compile(
            snapshot,
            sectionId,
            new ScoreInterpretationOptions(
                UseMinimalProfile: useMinimalProfile,
                InitialPitchOverride: initialPitch,
                TempoBpmOverride: tempoBpm,
                ScaleProfileOverride: scaleProfileOverride));
        if (compileResult.IsFailure)
        {
            ResetToStoppedState(disposeStream: true);
            _logger.LogDiagnostic(opId, operationName, compileResult.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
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
                PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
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
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
            return Result.Fail<PlaybackStartOutcome>(mapResult.Error);
        }

        var sampleMap = mapResult.Value;
        if (sampleMap.TotalFrames <= 0)
        {
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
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
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);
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

        var startGeneration = Interlocked.Increment(ref _generation);
        var outputStart = await _audioOutput.StartAsync(
            stream,
            stream.ToAudioDeviceConfig(),
            cancellationToken);
        if (outputStart.IsFailure)
        {
            stream.Dispose();
            ResetToStoppedState(disposeStream: false);
            _logger.LogDiagnostic(opId, operationName, outputStart.Error);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, startGeneration);
            return Result.Fail<PlaybackStartOutcome>(outputStart.Error);
        }

        if (IsDisposed()
            || Interlocked.Read(ref _generation) != startGeneration
            || IsSnapshotStaleForAttachedSession(snapshot))
        {
            await _audioOutput.StopAsync(CancellationToken.None);
            stream.Dispose();
            ResetToStoppedState(disposeStream: false);
            if (!IsDisposed() && Interlocked.Read(ref _generation) == startGeneration)
            {
                PublishOnUi(PlaybackPositionSnapshot.Stopped, startGeneration);
            }

            _logger.CompleteOperation(opId, operationName);
            return Result.Ok(new PlaybackStartOutcome(
                Started: false,
                Timeline: null,
                Diagnostics: ImmutableArray<Diagnostic>.Empty,
                WasEmptyTimeline: false));
        }

        Volatile.Write(ref _activeStream, stream);
        _sampleMap = sampleMap;
        _activeContext = new PlaybackContext(snapshot.Revision, sectionId, tempoBpm, initialPitch, startNodeId, scaleProfileOverride, useMinimalProfile);
        _baseFrameOffset = startFrame;
        _pausedFrame = startFrame;
        _state = PlaybackState.Playing;
        StartPollTimer();

        var startSnapshot = sampleMap.ResolveAtSample(startFrame, PlaybackState.Playing);
        PublishOnUi(startSnapshot, startGeneration);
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
            var pauseGen = Interlocked.Increment(ref _generation);
            var stopResult = await _audioOutput.StopAsync(cancellationToken);

            var pausedFrame = Math.Clamp(
                _baseFrameOffset + _audioOutput.CurrentSamplePosition,
                0,
                _sampleMap.TotalFrames);

            if (pausedFrame >= _sampleMap.TotalFrames)
            {
                ResetToStoppedState(disposeStream: true);
                PublishOnUi(PlaybackPositionSnapshot.Stopped, pauseGen);
            }
            else
            {
                _pausedFrame = pausedFrame;
                _baseFrameOffset = pausedFrame;
                _state = PlaybackState.Paused;
                var pausedSnapshot = _sampleMap.ResolveAtSample(pausedFrame, PlaybackState.Paused);
                PublishOnUi(pausedSnapshot, pauseGen);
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
            var stopGen = Interlocked.Increment(ref _generation);
            var stopResult = await _audioOutput.StopAsync(cancellationToken);
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGen);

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

        var queuedGeneration = Interlocked.Read(ref _generation);
        _uiDispatcher.Post(() => ProcessClockSyncOnUiThread(queuedGeneration));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _audioOutput.DeviceFaulted -= OnAudioDeviceFaulted;

        var previousSession = _attachedSession;
        _attachedSession = null;
        if (previousSession is not null)
        {
            previousSession.SnapshotPublishing -= OnSessionSnapshotPublishing;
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

    private void OnSessionSnapshotPublishing(object? sender, DocumentMutationNotification notification)
    {
        if (IsDisposed() || !ReferenceEquals(sender, _attachedSession))
        {
            return;
        }

        if ((notification.ChangeFlags & ChangeFlags.Semantic) == 0)
        {
            return;
        }

        StopImmediatelyForInvalidation(SemanticStopOperationName);
    }

    private void StopImmediatelyForInvalidation(string operationName)
    {
        var stopGeneration = Interlocked.Increment(ref _generation);
        StopPollTimer();

        var liveStream = Volatile.Read(ref _activeStream);
        if (liveStream is not null)
        {
            try
            {
                liveStream.VolumeControl.MasterGain = 0.0;
            }
            catch (ObjectDisposedException)
            {
            }
        }

        if (_state == PlaybackState.Stopped && liveStream is null && !_audioOutput.IsPlaying)
        {
            if (CurrentPosition.State != PlaybackState.Stopped)
            {
                PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGeneration);
            }

            return;
        }

        if (!_transportLock.Wait(0))
        {
            _state = PlaybackState.Stopped;
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGeneration);
            TrackBackgroundTask(StopAfterLockAsync(stopGeneration, operationName));
            return;
        }

        var releaseLockInFinally = true;
        try
        {
            var opId = _logger.BeginOperation(operationName);
            var streamToDispose = Interlocked.Exchange(ref _activeStream, null);
            _sampleMap = null;
            _activeContext = null;
            _baseFrameOffset = 0;
            _pausedFrame = 0;
            _state = PlaybackState.Stopped;

            var stopTask = _audioOutput.StopAsync(CancellationToken.None);
            if (stopTask.IsCompleted)
            {
                Result<Unit, Diagnostic> stopResult = Result.Ok(Unit.Value);
                try
                {
                    stopResult = stopTask.GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                streamToDispose?.Dispose();
                if (stopResult.IsFailure)
                {
                    _logger.LogDiagnostic(opId, operationName, stopResult.Error);
                }
                else
                {
                    _logger.CompleteOperation(opId, operationName);
                }

                PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGeneration);
                return;
            }

            releaseLockInFinally = false;
            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGeneration);
            TrackBackgroundTask(FinishAsyncStopHoldingLockAsync(opId, operationName, stopTask, streamToDispose));
        }
        finally
        {
            if (releaseLockInFinally && !IsDisposed())
            {
                _transportLock.Release();
            }
        }
    }

    private async Task FinishAsyncStopHoldingLockAsync(
        OperationId opId,
        string operationName,
        Task<Result<Unit, Diagnostic>> stopTask,
        PcmAudioStream? streamToDispose)
    {
        try
        {
            var stopResult = await stopTask.ConfigureAwait(false);
            if (stopResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, operationName, stopResult.Error);
            }
            else
            {
                _logger.CompleteOperation(opId, operationName);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, operationName);
        }
        catch (ObjectDisposedException)
        {
            _logger.CompleteOperation(opId, operationName);
        }
        finally
        {
            streamToDispose?.Dispose();
            if (!IsDisposed())
            {
                _transportLock.Release();
            }
        }
    }

    private async Task StopAfterLockAsync(long stopGeneration, string operationName)
    {
        if (IsDisposed())
        {
            return;
        }

        try
        {
            await _transportLock.WaitAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (IsDisposed() || Interlocked.Read(ref _generation) != stopGeneration)
            {
                return;
            }

            var opId = _logger.BeginOperation(operationName);
            StopPollTimer();
            var stopResult = await _audioOutput.StopAsync(CancellationToken.None).ConfigureAwait(false);
            ResetToStoppedState(disposeStream: true);
            if (stopResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, operationName, stopResult.Error);
            }
            else
            {
                _logger.CompleteOperation(opId, operationName);
            }

            PublishOnUi(PlaybackPositionSnapshot.Stopped, stopGeneration);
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

    private void OnAudioDeviceFaulted(object? sender, Diagnostic diagnostic)
    {
        if (IsDisposed())
        {
            return;
        }

        var expectedGeneration = Interlocked.Read(ref _generation);
        TrackBackgroundTask(HandleDeviceFaultAsync(expectedGeneration, diagnostic));
    }

    private async Task HandleDeviceFaultAsync(long expectedGeneration, Diagnostic diagnostic)
    {
        if (IsDisposed())
        {
            return;
        }

        try
        {
            await _transportLock.WaitAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (IsDisposed())
            {
                return;
            }

            if (Interlocked.Read(ref _generation) != expectedGeneration
                && _state == PlaybackState.Stopped
                && Volatile.Read(ref _activeStream) is null)
            {
                return;
            }

            if (_lastReportedFaultGeneration == expectedGeneration)
            {
                return;
            }

            _lastReportedFaultGeneration = expectedGeneration;
            StopPollTimer();
            var faultGen = Interlocked.Increment(ref _generation);

            try
            {
                await _audioOutput.StopAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (OperationCanceledException)
            {
            }

            ResetToStoppedState(disposeStream: true);
            var opId = _logger.BeginOperation(DeviceFaultOperationName);
            _logger.LogDiagnostic(opId, DeviceFaultOperationName, diagnostic);

            void PublishFault()
            {
                if (IsDisposed() || Interlocked.Read(ref _generation) != faultGen)
                {
                    return;
                }

                PublishPositionDirect(PlaybackPositionSnapshot.Stopped);
                PlaybackFaulted?.Invoke(this, diagnostic);
            }

            if (_uiDispatcher.CheckAccess())
            {
                PublishFault();
            }
            else
            {
                _uiDispatcher.Post(PublishFault);
            }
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

    private void ProcessClockSyncOnUiThread(long expectedGeneration)
    {
        Interlocked.Exchange(ref _uiSyncPending, 0);

        if (IsDisposed()
            || Interlocked.Read(ref _generation) != expectedGeneration
            || _state != PlaybackState.Playing
            || _sampleMap is null)
        {
            return;
        }

        if (_attachedSession is { } session && _sampleMap.Revision.Value < session.SemanticRevision.Value)
        {
            return;
        }

        var fault = _audioOutput.LastDeviceFault;
        if (fault is not null)
        {
            TrackBackgroundTask(HandleDeviceFaultAsync(expectedGeneration, fault));
            return;
        }

        var outputPosition = _audioOutput.CurrentSamplePosition;
        var outputIsPlaying = _audioOutput.IsPlaying;

        fault = _audioOutput.LastDeviceFault;
        if (fault is not null)
        {
            TrackBackgroundTask(HandleDeviceFaultAsync(expectedGeneration, fault));
            return;
        }

        var absoluteFrame = Math.Clamp(_baseFrameOffset + outputPosition, 0, _sampleMap.TotalFrames);

        if (!outputIsPlaying || absoluteFrame >= _sampleMap.TotalFrames)
        {
            TrackBackgroundTask(CompleteNaturalEndAsync(expectedGeneration));
            return;
        }

        var snapshot = _sampleMap.ResolveAtSample(absoluteFrame, PlaybackState.Playing);
        PublishPositionIfCurrent(snapshot, expectedGeneration);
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
            var endGen = Interlocked.Increment(ref _generation);
            await _audioOutput.StopAsync(CancellationToken.None);
            ResetToStoppedState(disposeStream: true);
            PublishOnUi(PlaybackPositionSnapshot.Stopped, endGen);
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

    private void TrackBackgroundTask(Task task)
    {
        if (task.IsCompleted)
        {
            return;
        }

        lock (_backgroundTasksLock)
        {
            _backgroundTasks.Add(task);
        }

        _ = task.ContinueWith(
            (completed, state) =>
            {
                var coordinator = (PlaybackCoordinator)state!;
                lock (coordinator._backgroundTasksLock)
                {
                    coordinator._backgroundTasks.Remove(completed);
                }
            },
            this,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private bool IsSnapshotStaleForAttachedSession(DocumentSnapshot snapshot)
    {
        var session = _attachedSession;
        if (session is null)
        {
            return false;
        }

        return session.IsDisposed
            || session.CurrentSnapshot.Document.DocumentId != snapshot.Document.DocumentId
            || snapshot.Revision.Value < session.SemanticRevision.Value;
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

    private void PublishOnUi(PlaybackPositionSnapshot snapshot, long expectedGeneration)
    {
        if (_uiDispatcher.CheckAccess())
        {
            PublishPositionIfCurrent(snapshot, expectedGeneration);
            return;
        }

        _uiDispatcher.Post(() => PublishPositionIfCurrent(snapshot, expectedGeneration));
    }

    private void PublishPositionIfCurrent(PlaybackPositionSnapshot snapshot, long expectedGeneration)
    {
        if (IsDisposed() || Interlocked.Read(ref _generation) != expectedGeneration)
        {
            return;
        }

        if (snapshot.State != PlaybackState.Stopped
            && _attachedSession is { } session
            && snapshot.Revision is { } rev
            && rev.Value < session.SemanticRevision.Value)
        {
            return;
        }

        PublishPositionDirect(snapshot);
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
        InlineId? StartNodeId = null,
        ScaleProfileRef? ScaleProfileOverride = null,
        bool UseMinimalProfile = true)
    {
        public bool MatchesTransport(
            DocumentRevision revision,
            MusicSectionId sectionId,
            double tempoBpm,
            PitchDescriptor initialPitch,
            ScaleProfileRef? scaleProfileOverride,
            bool useMinimalProfile)
            => Revision == revision
                && MusicSectionId == sectionId
                && TempoBpm.Equals(tempoBpm)
                && Equals(InitialPitch, initialPitch)
                && Equals(ScaleProfileOverride, scaleProfileOverride)
                && UseMinimalProfile == useMinimalProfile;
    }
}
