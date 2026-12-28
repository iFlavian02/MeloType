using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Services;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class PlaybackLifecycleAndDeviceLossTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public async Task Semantic_edit_stops_playback_before_snapshot_publication_and_disposes_stream()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");
        InsertCluster(session, "neume.petaste");

        using var audioOutput = new FakeAudioOutput();
        var dispatcher = new InlineUiDispatcher();
        using var coordinator = CreateCoordinator(audioOutput, dispatcher);
        coordinator.AttachSession(session);

        var publishedChecks = new List<(PlaybackState State, InlineId? Highlight, bool OutputPlaying, bool StreamReadable)>();
        Stream? observedStream = null;

        session.SnapshotChanged += (_, _) =>
        {
            publishedChecks.Add((
                coordinator.State,
                coordinator.CurrentPosition.ActiveSourceNodeId,
                audioOutput.IsPlaying,
                observedStream?.CanRead ?? false));
        };

        // 1. InsertNeumeCluster
        await StartAsync(coordinator, session, sectionId, ct);
        observedStream = audioOutput.LastStartedStream;
        Assert.NotNull(observedStream);
        Assert.True(observedStream.CanRead);
        Assert.True(session.InsertNeumeCluster(new SignId("neume.ison")).IsSuccess);

        // 2. SetIsonOnActiveCluster
        await StartAsync(coordinator, session, sectionId, ct);
        observedStream = audioOutput.LastStartedStream;
        Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Ni).IsSuccess);

        // 3. DeleteBackward
        await StartAsync(coordinator, session, sectionId, ct);
        observedStream = audioOutput.LastStartedStream;
        Assert.True(session.DeleteBackward().IsSuccess);

        // 4. Undo
        await StartAsync(coordinator, session, sectionId, ct);
        observedStream = audioOutput.LastStartedStream;
        Assert.True(session.Undo().IsSuccess);

        // 5. Redo
        await StartAsync(coordinator, session, sectionId, ct);
        observedStream = audioOutput.LastStartedStream;
        Assert.True(session.Redo().IsSuccess);

        Assert.Equal(5, publishedChecks.Count);
        foreach (var check in publishedChecks)
        {
            Assert.Equal(PlaybackState.Stopped, check.State);
            Assert.Null(check.Highlight);
            Assert.False(check.OutputPlaying);
            Assert.False(check.StreamReadable);
        }
    }

    [Fact]
    public async Task Semantic_edit_while_paused_stops_and_disposes_stream_and_clears_highlight()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");
        InsertCluster(session, "neume.petaste");

        using var audioOutput = new FakeAudioOutput();
        using var coordinator = CreateCoordinator(audioOutput, new InlineUiDispatcher());
        coordinator.AttachSession(session);

        await StartAsync(coordinator, session, sectionId, ct);
        var stream1 = audioOutput.LastStartedStream;
        Assert.NotNull(stream1);
        audioOutput.PumpFrames(1000);
        Assert.True((await coordinator.PauseAsync(ct)).IsSuccess);
        Assert.Equal(PlaybackState.Paused, coordinator.State);
        Assert.True(stream1.CanRead);
        Assert.NotNull(coordinator.CurrentPosition.ActiveSourceNodeId);

        Assert.True(session.InsertNeumeCluster(new SignId("neume.ison")).IsSuccess);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);
        Assert.Null(coordinator.CurrentPosition.ActiveSourceNodeId);
        Assert.False(stream1.CanRead);

        // Next PlayOrResumeAsync compiles fresh revision with a new stream.
        var restarted = await StartAsync(coordinator, session, sectionId, ct);
        Assert.True(restarted.Started);
        Assert.NotSame(stream1, audioOutput.LastStartedStream);
    }

    [Fact]
    public async Task Caret_selection_mode_layout_only_and_failed_edits_preserve_playback()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        var blockId = session.Caret.BlockId;
        var c1 = InsertCluster(session, "neume.oligon");
        var c2 = InsertCluster(session, "neume.petaste");

        using var audioOutput = new FakeAudioOutput();
        var dispatcher = new InlineUiDispatcher();
        using var coordinator = CreateCoordinator(audioOutput, dispatcher);
        coordinator.AttachSession(session);

        await StartAsync(coordinator, session, sectionId, ct);
        Assert.Equal(PlaybackState.Playing, coordinator.State);
        Assert.Equal(c1, coordinator.CurrentPosition.ActiveSourceNodeId);

        // Caret move, selection change, mode switch without dirty lyrics.
        session.MoveCaret(CaretPosition.AfterInline(blockId, c2));
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(blockId, c1),
            CaretPosition.AfterInline(blockId, c2)));
        session.SwitchMode(EditorMode.Ison);

        // Layout-only edit (UpdateVisualOverrides).
        var layoutOnlyResult = session.ApplyTransaction(new EditTransaction(
            "Adjust offset",
            [
                new UpdateComponentOperation(
                    blockId,
                    c1,
                    ComponentUpdateKind.UpdateVisualOverrides,
                    VisualOverrides: new VisualOverrides(baseOffsetEm: new OffsetEm(0.1, 0.0))),
            ],
            session.Selection));
        Assert.True(layoutOnlyResult.IsSuccess);

        // Failing transaction must not stop playback.
        var failedResult = session.ApplyTransaction(new EditTransaction(
            "Invalid delete",
            [new DeleteBlockOperation(new BlockId("blk_does_not_exist"))],
            session.Selection));
        Assert.True(failedResult.IsFailure);

        Assert.Equal(PlaybackState.Playing, coordinator.State);
        Assert.True(audioOutput.IsPlaying);

        audioOutput.PumpFrames(50000); // At 60 BPM, > 1s => c2
        coordinator.RequestClockSync();
        Assert.Equal(c2, coordinator.CurrentPosition.ActiveSourceNodeId);
    }

    [Fact]
    public async Task In_flight_start_interrupted_by_semantic_edit_stops_output_and_never_mixes_revisions()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");
        var rev1Snapshot = session.CurrentSnapshot;

        using var gatedOutput = new GatedAudioOutput();
        var dispatcher = new InlineUiDispatcher();
        using var coordinator = CreateCoordinator(gatedOutput, dispatcher);
        coordinator.AttachSession(session);

        var rev1Highlights = new List<DocumentRevision>();
        coordinator.PositionChanged += (_, pos) =>
        {
            if (pos.State != PlaybackState.Stopped && pos.Revision is { } rev)
            {
                rev1Highlights.Add(rev);
            }
        };

        var startTask = coordinator.PlayOrResumeAsync(
            rev1Snapshot,
            sectionId,
            tempoBpm: 60.0,
            PitchDescriptor.Pa,
            new VoiceMixSettings(),
            ct);

        await gatedOutput.StartEntered.Task.WaitAsync(TimeSpan.FromSeconds(2), ct);

        // Semantic edit arrives while StartAsync is still in-flight on rev 1.
        Assert.True(session.InsertNeumeCluster(new SignId("neume.petaste")).IsSuccess);
        var rev2 = session.CurrentSnapshot.Revision;
        Assert.True(rev2.Value > rev1Snapshot.Revision.Value);

        gatedOutput.ReleaseStart.TrySetResult();
        var startResult = await startTask;
        await coordinator.WaitForIdleAsync(ct);

        Assert.True(startResult.IsSuccess);
        Assert.False(startResult.Value.Started);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);
        Assert.False(gatedOutput.IsPlaying);
        Assert.True(gatedOutput.StopCallCount >= 1);
        Assert.False(gatedOutput.LastStartedStream!.CanRead);
        Assert.DoesNotContain(rev1Highlights, rev => rev == rev1Snapshot.Revision);

        // Subsequent playback on rev 2 runs cleanly with only rev 2 highlights.
        rev1Highlights.Clear();
        var rev2Start = await StartAsync(coordinator, session, sectionId, ct);
        Assert.True(rev2Start.Started);
        Assert.Equal(PlaybackState.Playing, coordinator.State);
        Assert.All(rev1Highlights, rev => Assert.Equal(rev2, rev));
    }

    [Fact]
    public async Task Stale_delayed_ui_clock_sync_callbacks_are_rejected_after_semantic_edit_and_new_revision_play()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");
        var rev1 = session.CurrentSnapshot.Revision;

        using var audioOutput = new FakeAudioOutput();
        var dispatcher = new DeferredUiDispatcher();
        using var coordinator = CreateCoordinator(audioOutput, dispatcher);
        coordinator.AttachSession(session);

        var observedRevisions = new List<DocumentRevision>();
        coordinator.PositionChanged += (_, pos) =>
        {
            if (pos.State != PlaybackState.Stopped && pos.Revision is { } rev)
            {
                observedRevisions.Add(rev);
            }
        };

        await StartAsync(coordinator, session, sectionId, ct);
        observedRevisions.Clear();

        dispatcher.IsDelayed = true;
        audioOutput.PumpFrames(12000);
        coordinator.RequestClockSync();
        Assert.Equal(1, dispatcher.PendingCount);

        // Semantic edit invalidates rev 1 while clock sync callback is queued.
        Assert.True(session.InsertNeumeCluster(new SignId("neume.petaste")).IsSuccess);
        var rev2 = session.CurrentSnapshot.Revision;

        dispatcher.Flush();
        Assert.DoesNotContain(rev1, observedRevisions);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);

        // Restart on rev 2 and verify only rev 2 highlights are emitted.
        observedRevisions.Clear();
        await StartAsync(coordinator, session, sectionId, ct);
        dispatcher.Flush();
        Assert.NotEmpty(observedRevisions);
        Assert.All(observedRevisions, rev => Assert.Equal(rev2, rev));
    }

    [Fact]
    public async Task Unavailable_device_and_mid_playback_device_loss_report_diagnostics_release_stream_and_recover()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");
        InsertCluster(session, "neume.petaste");

        using var audioOutput = new FakeAudioOutput();
        var dispatcher = new InlineUiDispatcher();
        using var coordinator = CreateCoordinator(audioOutput, dispatcher);
        coordinator.AttachSession(session);

        var faults = new List<Diagnostic>();
        coordinator.PlaybackFaulted += (_, diag) => faults.Add(diag);

        // Part A: Unavailable device on StartAsync.
        audioOutput.StartFailureDiagnostic = Diagnostic.Error(
            DiagnosticCodes.AudioDeviceUnavailable,
            "No playback device available.");
        var failResult = await coordinator.PlayOrResumeAsync(
            session.CurrentSnapshot,
            sectionId,
            tempoBpm: 60.0,
            PitchDescriptor.Pa,
            new VoiceMixSettings(),
            ct);
        Assert.True(failResult.IsFailure);
        Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, failResult.Error.Code);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);

        // Part B: Mid-playback event-driven device loss.
        audioOutput.StartFailureDiagnostic = null;
        await StartAsync(coordinator, session, sectionId, ct);
        var streamB = audioOutput.LastStartedStream;
        Assert.NotNull(streamB);

        audioOutput.SimulateDeviceLost();
        await coordinator.WaitForIdleAsync(ct);

        Assert.Single(faults);
        Assert.Equal(DiagnosticCodes.AudioDeviceLost, faults[0].Code);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);
        Assert.Null(coordinator.CurrentPosition.ActiveSourceNodeId);
        Assert.False(streamB.CanRead);

        // Part C: Poll-only device loss (event suppressed, detected via LastDeviceFault on RequestClockSync).
        faults.Clear();
        await StartAsync(coordinator, session, sectionId, ct);
        var streamC = audioOutput.LastStartedStream;
        Assert.NotNull(streamC);

        audioOutput.SimulateDeviceLost(raiseEvent: false);
        coordinator.RequestClockSync();
        await coordinator.WaitForIdleAsync(ct);

        Assert.Single(faults);
        Assert.Equal(DiagnosticCodes.AudioDeviceLost, faults[0].Code);
        Assert.Equal(PlaybackState.Stopped, coordinator.State);
        Assert.False(streamC.CanRead);

        // Part D: Recovery on subsequent start clears LastDeviceFault.
        var recovered = await StartAsync(coordinator, session, sectionId, ct);
        Assert.True(recovered.Started);
        Assert.Null(audioOutput.LastDeviceFault);
        Assert.Equal(PlaybackState.Playing, coordinator.State);
    }

    [Fact]
    public async Task Coordinator_dispose_stops_audio_disposes_stream_and_blocks_subsequent_playback()
    {
        var ct = TestContext.Current.CancellationToken;
        using var session = CreateSession();
        var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
        InsertCluster(session, "neume.oligon");

        using var audioOutput = new FakeAudioOutput();
        var coordinator = CreateCoordinator(audioOutput, new InlineUiDispatcher());
        coordinator.AttachSession(session);

        await StartAsync(coordinator, session, sectionId, ct);
        var stream = audioOutput.LastStartedStream;
        Assert.NotNull(stream);
        Assert.True(audioOutput.IsPlaying);

        coordinator.Dispose();

        Assert.False(audioOutput.IsPlaying);
        Assert.False(stream.CanRead);
        Assert.True(audioOutput.StopCallCount >= 1);

        var afterDispose = await coordinator.PlayOrResumeAsync(
            session.CurrentSnapshot,
            sectionId,
            tempoBpm: 60.0,
            PitchDescriptor.Pa,
            new VoiceMixSettings(),
            ct);
        Assert.True(afterDispose.IsFailure);
        Assert.Equal(DiagnosticCodes.AudioOutputDisposed, afterDispose.Error.Code);
    }

    private static async Task<PlaybackStartOutcome> StartAsync(
        PlaybackCoordinator coordinator,
        EditorSession session,
        MusicSectionId sectionId,
        CancellationToken ct)
    {
        var result = await coordinator.PlayOrResumeAsync(
            session.CurrentSnapshot,
            sectionId,
            tempoBpm: 60.0,
            PitchDescriptor.Pa,
            new VoiceMixSettings(),
            ct);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        return result.Value;
    }

    private static PlaybackCoordinator CreateCoordinator(IAudioOutput audioOutput, IUiThreadDispatcher dispatcher)
        => new(
            new MinimalScoreInterpreter(Catalog),
            new TwoVoicePcmSynthesizer(),
            audioOutput,
            new NoOpOperationLogger(),
            dispatcher,
            pollInterval: TimeSpan.FromSeconds(30));

    private static EditorSession CreateSession()
    {
        var sectionId = new MusicSectionId("sec_s085_test");
        var section = new MusicSection(
            sectionId,
            "S08.5 Chant",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 60.0,
            new IsonPolicy(isEnabled: true, initialIsonPitch: null, allowImplicitStart: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var paragraph = new FlowParagraph(
            new BlockId("blk_s085_test"),
            DocumentStyles.BuiltinParagraphStyleId);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s085_test"),
            new DocumentMetadata("S08.5 Playback Lifecycle Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [paragraph]);
        return new EditorSession(doc, Catalog);
    }

    private static InlineId InsertCluster(EditorSession session, string signId)
    {
        var result = session.InsertNeumeCluster(new SignId(signId));
        Assert.True(result.IsSuccess);
        return session.ActiveCluster!.Id;
    }

    private sealed class NoOpOperationLogger : IOperationLogger
    {
        public OperationId BeginOperation(string operationName) => OperationId.New();
        public void CompleteOperation(OperationId operationId, string operationName) { }
        public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic) { }
        public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception) { }
    }

    private sealed class InlineUiDispatcher : IUiThreadDispatcher
    {
        public bool CheckAccess() => true;
        public void Post(Action action) => action();
    }

    private sealed class DeferredUiDispatcher : IUiThreadDispatcher
    {
        private readonly Queue<Action> _queue = [];
        private readonly Lock _sync = new();

        public bool IsDelayed { get; set; }

        public int PendingCount
        {
            get
            {
                lock (_sync)
                {
                    return _queue.Count;
                }
            }
        }

        public bool CheckAccess() => !IsDelayed;

        public void Post(Action action)
        {
            if (!IsDelayed)
            {
                action();
                return;
            }

            lock (_sync)
            {
                _queue.Enqueue(action);
            }
        }

        public void Flush()
        {
            while (true)
            {
                Action next;
                lock (_sync)
                {
                    if (_queue.Count == 0)
                    {
                        return;
                    }

                    next = _queue.Dequeue();
                }

                next();
            }
        }
    }

    private sealed class GatedAudioOutput : IAudioOutput
    {
        private bool _isPlaying;

        public TaskCompletionSource StartEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseStart { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Stream? LastStartedStream { get; private set; }
        public int StopCallCount { get; private set; }

        public long CurrentSamplePosition => 0;
        public bool IsPlaying => _isPlaying;
        public Diagnostic? LastDeviceFault => null;
        public event EventHandler<Diagnostic>? DeviceFaulted
        {
            add { }
            remove { }
        }

        public async Task<Result<Unit, Diagnostic>> StartAsync(
            Stream pcmStream,
            AudioDeviceConfig config,
            CancellationToken cancellationToken = default)
        {
            LastStartedStream = pcmStream;
            StartEntered.TrySetResult();
            await ReleaseStart.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            _isPlaying = true;
            return Result.Ok(Unit.Value);
        }

        public Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default)
        {
            _isPlaying = false;
            StopCallCount++;
            return Task.FromResult(Result.Ok(Unit.Value));
        }

        public void Dispose()
        {
            _isPlaying = false;
        }
    }
}
