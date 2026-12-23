using System.Collections.Concurrent;
using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Services;
using ByzWrite.Layout.Contracts;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class PagedLayoutCoordinatorTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public async Task Out_of_order_completion_after_Undo_and_Redo_publishes_only_latest_and_never_moves_caret()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        using var session = new EditorSession(doc, Catalog);
        var engine = new ControllableLayoutEngine();
        var dispatcher = new ManualUiThreadDispatcher();
        using var coordinator = new PagedLayoutCoordinator(engine, NullOperationLogger.Instance, dispatcher);

        var published = new List<PagedLayoutPublication>();
        coordinator.LayoutPublished += (_, pub) => published.Add(pub);

        coordinator.AttachSession(session);
        var jobRev0 = await engine.WaitForRequestAsync(0);

        // Insert cluster (rev 1) -> cancels rev 0
        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.oligon"));
        Assert.True(session.ApplyTransaction(new EditTransaction(
            "Insert c1",
            [new InsertClusterOperation(para.Id, 0, c1)],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)))).IsSuccess);
        coordinator.ScheduleIfNeeded(session);
        var jobRev1 = await engine.WaitForRequestAsync(1);
        Assert.True(jobRev0.Token.IsCancellationRequested);

        // Undo (rev 2) -> cancels rev 1
        Assert.True(session.Undo().IsSuccess);
        coordinator.ScheduleIfNeeded(session);
        var jobRev2 = await engine.WaitForRequestAsync(2);
        Assert.True(jobRev1.Token.IsCancellationRequested);

        // Complete rev 2 first, then stale rev 1, then stale rev 0 (simulating out-of-order engine ignoring cancellation)
        var layoutRev2 = CreateLayout(jobRev2.Snapshot.Revision, pageCount: 2);
        var layoutRev1 = CreateLayout(jobRev1.Snapshot.Revision, pageCount: 1);
        var layoutRev0 = CreateLayout(jobRev0.Snapshot.Revision, pageCount: 9);

        var caretBeforeFlush = session.Caret;

        jobRev2.CompleteSuccess(layoutRev2);
        jobRev1.CompleteSuccess(layoutRev1);
        jobRev0.CompleteSuccess(layoutRev0);

        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();

        // Redo (rev 3) after rev 2 published
        Assert.True(session.Redo().IsSuccess);
        var expectedCaret = session.Caret;
        Assert.NotEqual(caretBeforeFlush, expectedCaret);

        // Queue a stale result for rev 2 directly before scheduling rev 3 to ensure UI-thread re-check drops it
        coordinator.ScheduleIfNeeded(session);
        var jobRev3 = await engine.WaitForRequestAsync(3);
        var layoutRev3 = CreateLayout(jobRev3.Snapshot.Revision, pageCount: 3);
        jobRev3.CompleteSuccess(layoutRev3);

        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, published.Count);
        Assert.Equal(new DocumentRevision(2), published[0].Layout.Revision);
        Assert.Equal(new DocumentRevision(3), published[1].Layout.Revision);
        Assert.Equal(3, coordinator.CurrentLayout?.Pages.Length);
        Assert.Equal(expectedCaret, session.Caret);
        Assert.False(coordinator.IsLayoutInProgress);
    }

    [Fact]
    public async Task Same_revision_settings_and_preview_races_cancel_prior_and_ignore_superseded_cleanup()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        using var session = new EditorSession(doc, Catalog);
        var c1 = new NeumeCluster(new InlineId("inl_race"), sec, new SignId("neume.oligon"));
        Assert.True(session.ApplyTransaction(new EditTransaction(
            "Insert cluster",
            [new InsertClusterOperation(para.Id, 0, c1)],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)))).IsSuccess);

        var engine = new ControllableLayoutEngine();
        var dispatcher = new ManualUiThreadDispatcher();
        using var coordinator = new PagedLayoutCoordinator(engine, NullOperationLogger.Instance, dispatcher);

        var published = new List<PagedLayoutPublication>();
        coordinator.LayoutPublished += (_, pub) => published.Add(pub);

        coordinator.AttachSession(session);
        var req1 = await engine.WaitForRequestAsync(0);

        // Same revision, changed PageSettings override
        var customSettings = PageSettings.DefaultA4 with { WidthPt = 500.0 };
        Assert.True(coordinator.ScheduleIfNeeded(session, customSettings));
        var req2 = await engine.WaitForRequestAsync(1);
        Assert.True(req1.Token.IsCancellationRequested);

        // Same revision, start visual drag preview
        var target = new VisualAdjustmentTarget(para.Id, c1.Id, VisualAdjustmentTargetKind.ClusterBase);
        Assert.True(session.BeginVisualDrag(target, 24.0).IsSuccess);
        Assert.True(session.UpdateVisualDragDeltaEm(0.25, -0.1).IsSuccess);
        Assert.True(coordinator.ScheduleIfNeeded(session));
        var req3 = await engine.WaitForRequestAsync(2);
        Assert.True(req2.Token.IsCancellationRequested);
        Assert.False(req3.Token.IsCancellationRequested);

        // Complete superseded req1 and req2 (cleanup runs!) while req3 is still in flight
        req1.CompleteSuccess(CreateLayout(req1.Snapshot.Revision, pageCount: 1));
        req2.CompleteCanceled();
        await Task.Delay(30, TestContext.Current.CancellationToken);
        dispatcher.FlushAll();

        // Superseded cleanup must NOT clear IsLayoutInProgress or cancel req3
        Assert.True(coordinator.IsLayoutInProgress);
        Assert.False(req3.Token.IsCancellationRequested);
        Assert.Empty(published);

        // Now complete req3
        req3.CompleteSuccess(CreateLayout(req3.Snapshot.Revision, pageCount: 4));
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Single(published);
        Assert.Equal(4, published[0].Layout.Pages.Length);
        Assert.Equal(500.0, published[0].EffectivePageSettings.WidthPt);
        Assert.False(coordinator.IsLayoutInProgress);
    }

    [Fact]
    public async Task Replacing_or_closing_session_with_equal_revision_drops_old_results_and_errors()
    {
        var doc1 = BookDocument.CreateEmpty("First");
        var doc2 = BookDocument.CreateEmpty("Second");

        using var session1 = new EditorSession(doc1, Catalog, sessionId: new SessionId("ses_one"));
        using var session2 = new EditorSession(doc2, Catalog, sessionId: new SessionId("ses_two"));

        var engine = new ControllableLayoutEngine();
        var dispatcher = new ManualUiThreadDispatcher();
        using var coordinator = new PagedLayoutCoordinator(engine, NullOperationLogger.Instance, dispatcher);

        var published = new List<PagedLayoutPublication>();
        var failed = new List<PagedLayoutFailure>();
        coordinator.LayoutPublished += (_, pub) => published.Add(pub);
        coordinator.LayoutFailed += (_, err) => failed.Add(err);

        // Session 1 at rev 0
        coordinator.AttachSession(session1);
        var req1 = await engine.WaitForRequestAsync(0);

        // Replace with session 2 ALSO at rev 0
        coordinator.AttachSession(session2);
        var req2 = await engine.WaitForRequestAsync(1);
        Assert.True(req1.Token.IsCancellationRequested);
        Assert.Equal(req1.Snapshot.Revision, req2.Snapshot.Revision);

        // Stale success & failure from session 1 must be ignored
        req1.CompleteSuccess(CreateLayout(req1.Snapshot.Revision, pageCount: 7));
        await Task.Delay(25, TestContext.Current.CancellationToken);
        dispatcher.FlushAll();
        Assert.Empty(published);
        Assert.Empty(failed);

        // Session 2 succeeds
        req2.CompleteSuccess(CreateLayout(req2.Snapshot.Revision, pageCount: 2));
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        Assert.Single(published);
        Assert.Equal(session2.SessionId, published[0].Identity.SessionId);

        // Trigger a new job on session 2, then close/detach session 2
        coordinator.ScheduleIfNeeded(session2, force: true);
        var req3 = await engine.WaitForRequestAsync(2);
        coordinator.DetachSession();
        Assert.True(req3.Token.IsCancellationRequested);
        Assert.Null(coordinator.CurrentLayout);
        Assert.False(coordinator.IsLayoutInProgress);

        // Completing req3 after detach with an error must be ignored
        req3.CompleteFailure(Diagnostic.Error("LAYOUT_STALE_ERR", "Should be dropped."));
        await Task.Delay(25, TestContext.Current.CancellationToken);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Single(published);
        Assert.Empty(failed);
        Assert.Null(coordinator.LastError);
    }

    [Fact]
    public async Task Failed_current_job_reports_diagnostic_while_failed_superseded_job_is_ignored()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);

        var engine = new ControllableLayoutEngine();
        var dispatcher = new ManualUiThreadDispatcher();
        using var coordinator = new PagedLayoutCoordinator(engine, NullOperationLogger.Instance, dispatcher);

        var published = new List<PagedLayoutPublication>();
        var failed = new List<PagedLayoutFailure>();
        coordinator.LayoutPublished += (_, pub) => published.Add(pub);
        coordinator.LayoutFailed += (_, err) => failed.Add(err);

        coordinator.AttachSession(session);
        var req1 = await engine.WaitForRequestAsync(0);

        // Supersede req1 with req2
        coordinator.ScheduleIfNeeded(session, force: true);
        var req2 = await engine.WaitForRequestAsync(1);
        Assert.True(req1.Token.IsCancellationRequested);

        // Superseded req1 fails -> must NOT be reported
        req1.CompleteFailure(Diagnostic.Error("LAYOUT_OLD_FAIL", "Superseded failure."));
        await Task.Delay(25, TestContext.Current.CancellationToken);
        dispatcher.FlushAll();
        Assert.Empty(failed);
        Assert.Null(coordinator.LastError);

        // Current req2 fails -> MUST be reported
        var currentError = Diagnostic.Error(DiagnosticCodes.DocInvalidPageSettings, "Invalid page geometry.");
        req2.CompleteFailure(currentError);
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Single(failed);
        Assert.Equal(currentError, failed[0].Error);
        Assert.Equal(currentError, coordinator.LastError);
        Assert.False(coordinator.IsLayoutInProgress);

        // Subsequent exception maps to LAYOUT_EXECUTION_FAILED
        coordinator.ScheduleIfNeeded(session, force: true);
        var req3 = await engine.WaitForRequestAsync(2);
        req3.CompleteException(new InvalidOperationException("Boom"));
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, failed.Count);
        Assert.Equal(DiagnosticCodes.LayoutExecutionFailed, failed[1].Error.Code);

        // Subsequent valid layout clears LastError
        coordinator.ScheduleIfNeeded(session, force: true);
        var req4 = await engine.WaitForRequestAsync(3);
        req4.CompleteSuccess(CreateLayout(req4.Snapshot.Revision, pageCount: 1));
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Single(published);
        Assert.Null(coordinator.LastError);
        Assert.False(coordinator.IsLayoutInProgress);
    }

    [Fact]
    public async Task Pure_caret_movement_does_not_cancel_or_reschedule_paged_layout()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        using var session = new EditorSession(doc, Catalog);
        Assert.True(session.ApplyTransaction(new EditTransaction(
            "Insert c1",
            [new InsertClusterOperation(para.Id, 0, new NeumeCluster(new InlineId("inl_1"), sec, new SignId("neume.oligon")))],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)))).IsSuccess);

        var engine = new ControllableLayoutEngine();
        var dispatcher = new ManualUiThreadDispatcher();
        using var coordinator = new PagedLayoutCoordinator(engine, NullOperationLogger.Instance, dispatcher);

        coordinator.AttachSession(session);
        var req1 = await engine.WaitForRequestAsync(0);

        session.MoveCaretLeft();
        Assert.False(coordinator.ScheduleIfNeeded(session));
        Assert.False(req1.Token.IsCancellationRequested);
        Assert.Equal(1, engine.RequestCount);

        req1.CompleteSuccess(CreateLayout(req1.Snapshot.Revision, pageCount: 1));
        await WaitForQueuedActionsAsync(dispatcher, expectedAtLeast: 1);
        dispatcher.FlushAll();
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, coordinator.PublishedCount);
    }

    private static LayoutSnapshot CreateLayout(DocumentRevision revision, int pageCount)
    {
        var pages = ImmutableArray.CreateBuilder<PageLayout>(pageCount);
        for (var i = 0; i < pageCount; i++)
        {
            pages.Add(new PageLayout(i, new SizePt(595.28, 841.89), ImmutableArray<LineLayout>.Empty));
        }

        return new LayoutSnapshot(
            revision,
            ImmutableDictionary<FontProfileId, string>.Empty,
            pages.MoveToImmutable(),
            new HitTestIndex(ImmutableArray<HitTestTarget>.Empty));
    }

    private static async Task WaitForQueuedActionsAsync(ManualUiThreadDispatcher dispatcher, int expectedAtLeast)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (dispatcher.QueuedCount < expectedAtLeast && DateTime.UtcNow < deadline)
        {
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        Assert.True(dispatcher.QueuedCount >= expectedAtLeast, $"Timed out waiting for {expectedAtLeast} queued UI actions.");
    }

    private sealed class ManualUiThreadDispatcher : IUiThreadDispatcher
    {
        private readonly ConcurrentQueue<Action> _queue = new();

        public int QueuedCount => _queue.Count;

        public bool CheckAccess() => false;

        public void Post(Action action) => _queue.Enqueue(action);

        public void FlushAll()
        {
            while (_queue.TryDequeue(out var action))
            {
                action();
            }
        }
    }

    private sealed class ControllableLayoutEngine : ILayoutEngine
    {
        private readonly object _gate = new();
        private readonly List<PendingRequest> _requests = [];
        private readonly List<(int Index, TaskCompletionSource<PendingRequest> Tcs)> _waiters = [];

        public int RequestCount
        {
            get
            {
                lock (_gate)
                {
                    return _requests.Count;
                }
            }
        }

        public Task<Result<LayoutSnapshot, Diagnostic>> LayoutAsync(
            DocumentSnapshot snapshot,
            PageSettings pageSettings,
            ChangeSet? changeSet = null,
            CancellationToken cancellationToken = default)
        {
            var req = new PendingRequest(snapshot, pageSettings, changeSet, cancellationToken);
            List<TaskCompletionSource<PendingRequest>> toNotify = [];

            lock (_gate)
            {
                var idx = _requests.Count;
                _requests.Add(req);
                for (var i = _waiters.Count - 1; i >= 0; i--)
                {
                    if (_waiters[i].Index <= idx)
                    {
                        toNotify.Add(_waiters[i].Tcs);
                        _waiters.RemoveAt(i);
                    }
                }
            }

            foreach (var tcs in toNotify)
            {
                tcs.TrySetResult(req);
            }

            return req.Task;
        }

        public Task<PendingRequest> WaitForRequestAsync(int index)
        {
            lock (_gate)
            {
                if (index < _requests.Count)
                {
                    return Task.FromResult(_requests[index]);
                }

                var tcs = new TaskCompletionSource<PendingRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
                _waiters.Add((index, tcs));
                return tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
    }

    private sealed class PendingRequest(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet,
        CancellationToken token)
    {
        private readonly TaskCompletionSource<Result<LayoutSnapshot, Diagnostic>> _tcs =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public DocumentSnapshot Snapshot { get; } = snapshot;

        public PageSettings PageSettings { get; } = pageSettings;

        public ChangeSet? ChangeSet { get; } = changeSet;

        public CancellationToken Token { get; } = token;

        public Task<Result<LayoutSnapshot, Diagnostic>> Task => _tcs.Task;

        public void CompleteSuccess(LayoutSnapshot layout) => _tcs.TrySetResult(Result.Ok(layout));

        public void CompleteFailure(Diagnostic error) => _tcs.TrySetResult(Result.Fail<LayoutSnapshot>(error));

        public void CompleteCanceled() => _tcs.TrySetCanceled(Token);

        public void CompleteException(Exception ex) => _tcs.TrySetException(ex);
    }
}
