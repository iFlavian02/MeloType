using System.Collections.Immutable;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PagedLayoutPublicationDesktopTests
{
    [AvaloniaFact]
    public async Task Production_engine_publishes_ActivePagedLayout_while_preserving_synchronous_ActiveLineLayout()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);

            // Synchronous line layout stays immediately available before async paged layout completes.
            Assert.NotNull(vm.ActiveLineLayout);
            Assert.NotEmpty(vm.ActiveLineLayout.Line.GlyphRuns);

            await WaitForIdleWithUiPumpAsync(vm.ActivePagedLayoutCoordinator!);

            Assert.NotNull(vm.ActivePagedLayout);
            Assert.Equal(vm.DocumentRevision, vm.ActivePagedLayout.Revision.Value);
            Assert.NotEmpty(vm.ActivePagedLayout.Pages);
            Assert.Null(vm.LastPagedLayoutError);
            Assert.False(vm.IsPagedLayoutInProgress);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task MainViewModel_publishes_only_latest_result_handles_same_revision_race_session_replace_and_current_failure()
    {
        var engine = new ControllableLayoutEngine();
        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            services.AddSingleton<ILayoutEngine>(engine);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var reqRev0 = await engine.WaitForRequestAsync(0);

            // Insert neume (O -> O, rev 1) -> cancels rev 0
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            var reqRev1 = await engine.WaitForRequestAsync(1);
            Assert.True(reqRev0.Token.IsCancellationRequested);

            // Undo (rev 2) -> cancels rev 1
            vm.UndoCommand.Execute(null);
            var reqRev2 = await engine.WaitForRequestAsync(2);
            Assert.True(reqRev1.Token.IsCancellationRequested);
            var caretAtRev2 = vm.ActiveSession!.Caret;

            // Complete out of order: rev 2 then stale rev 1 and stale rev 0
            reqRev2.CompleteSuccess(CreateLayout(reqRev2.Snapshot.Revision, pageCount: 2));
            reqRev1.CompleteSuccess(CreateLayout(reqRev1.Snapshot.Revision, pageCount: 1));
            reqRev0.CompleteSuccess(CreateLayout(reqRev0.Snapshot.Revision, pageCount: 9));
            await WaitForIdleWithUiPumpAsync(vm.ActivePagedLayoutCoordinator!);

            Assert.Equal(new DocumentRevision(2), vm.ActivePagedLayout?.Revision);
            Assert.Equal(2, vm.ActivePagedLayout?.Pages.Length);
            Assert.Equal(caretAtRev2, vm.ActiveSession.Caret);

            // Redo (rev 3) and same-revision settings override race
            vm.RedoCommand.Execute(null);
            var reqRev3 = await engine.WaitForRequestAsync(3);
            vm.RequestPagedLayout(PageSettings.DefaultA4 with { TopMarginPt = 90.0 });
            var reqRev3Override = await engine.WaitForRequestAsync(4);
            Assert.True(reqRev3.Token.IsCancellationRequested);

            reqRev3.CompleteSuccess(CreateLayout(reqRev3.Snapshot.Revision, pageCount: 1));
            reqRev3Override.CompleteSuccess(CreateLayout(reqRev3Override.Snapshot.Revision, pageCount: 3));
            await WaitForIdleWithUiPumpAsync(vm.ActivePagedLayoutCoordinator!);

            Assert.Equal(new DocumentRevision(3), vm.ActivePagedLayout?.Revision);
            Assert.Equal(3, vm.ActivePagedLayout?.Pages.Length);

            // Current job failure surfaces in LastPagedLayoutError and FeedbackMessage
            vm.RequestPagedLayout(PageSettings.DefaultA4 with { TopMarginPt = 100.0 });
            var reqFail = await engine.WaitForRequestAsync(5);
            var layoutErr = Diagnostic.Error(DiagnosticCodes.DocInvalidPageSettings, "Layout failed.");
            reqFail.CompleteFailure(layoutErr);
            await WaitForIdleWithUiPumpAsync(vm.ActivePagedLayoutCoordinator!);

            Assert.Equal(layoutErr, vm.LastPagedLayoutError);
            Assert.True(vm.HasFeedback);
            Assert.Contains(DiagnosticCodes.DocInvalidPageSettings, vm.FeedbackMessage, StringComparison.Ordinal);

            // New valid layout clears layout-owned feedback
            vm.RequestPagedLayout(PageSettings.DefaultA4 with { TopMarginPt = 72.0 });
            var reqRecovered = await engine.WaitForRequestAsync(6);
            reqRecovered.CompleteSuccess(CreateLayout(reqRecovered.Snapshot.Revision, pageCount: 2));
            await WaitForIdleWithUiPumpAsync(vm.ActivePagedLayoutCoordinator!);

            Assert.Null(vm.LastPagedLayoutError);
            Assert.False(vm.HasFeedback);

            // Replace session (equal revision 0) and close document
            var firstSessionId = vm.ActiveSessionId;
            vm.NewDocumentCommand.Execute(null);
            var reqNewSession = await engine.WaitForRequestAsync(7);
            Assert.NotEqual(firstSessionId, vm.ActiveSessionId);
            Assert.Equal(new DocumentRevision(0), reqNewSession.Snapshot.Revision);

            vm.CloseDocumentCommand.Execute(null);
            Assert.True(reqNewSession.Token.IsCancellationRequested);
            Assert.False(vm.HasOpenDocument);
            Assert.Null(vm.ActivePagedLayout);
            Assert.False(vm.IsPagedLayoutInProgress);
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task WaitForIdleWithUiPumpAsync(PagedLayoutCoordinator coordinator)
    {
        var waitTask = coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (!waitTask.IsCompleted && DateTime.UtcNow < deadline)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        Dispatcher.UIThread.RunJobs();
        await waitTask;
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

    private sealed class ControllableLayoutEngine : ILayoutEngine
    {
        private readonly object _gate = new();
        private readonly List<PendingRequest> _requests = [];
        private readonly List<(int Index, TaskCompletionSource<PendingRequest> Tcs)> _waiters = [];

        public Task<Result<LayoutSnapshot, Diagnostic>> LayoutAsync(
            DocumentSnapshot snapshot,
            PageSettings pageSettings,
            ChangeSet? changeSet = null,
            CancellationToken cancellationToken = default)
        {
            var req = new PendingRequest(snapshot, pageSettings, cancellationToken);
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
        CancellationToken token)
    {
        private readonly TaskCompletionSource<Result<LayoutSnapshot, Diagnostic>> _tcs =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public DocumentSnapshot Snapshot { get; } = snapshot;

        public PageSettings PageSettings { get; } = pageSettings;

        public CancellationToken Token { get; } = token;

        public Task<Result<LayoutSnapshot, Diagnostic>> Task => _tcs.Task;

        public void CompleteSuccess(LayoutSnapshot layout) => _tcs.TrySetResult(Result.Ok(layout));

        public void CompleteFailure(Diagnostic error) => _tcs.TrySetResult(Result.Fail<LayoutSnapshot>(error));
    }
}
