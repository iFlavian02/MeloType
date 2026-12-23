using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Input;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.HitTesting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PagedEditorNavigationDesktopTests
{
    [AvaloniaFact]
    public async Task Keyboard_and_mouse_navigate_wrapped_rows_and_pages_at_varied_zoom_with_scroll_to_caret()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            var scrollViewer = window.FindControl<ScrollViewer>("EditorScrollViewer");
            Assert.NotNull(editorSurface);
            Assert.NotNull(scrollViewer);

            SeedMultiPageDocument(vm.ActiveSession!, pageCount: 3);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            Assert.True(vm.ActivePagedLayout!.Pages.Length >= 3);
            Assert.True(editorSurface.IsUsingPagedLayout);

            foreach (var zoom in new[] { 0.75, 1.0, 1.5 })
            {
                vm.ZoomFactor = zoom;
                Dispatcher.UIThread.RunJobs();

                // Navigate to document start on page 0
                window.KeyPressQwerty(PhysicalKey.Home, RawInputModifiers.Control);
                await WaitForLayoutPumpAsync();
                Assert.Equal(0, editorSurface.ResolveCaretLocationPt()?.PageIndex);

                // Move right inside first text run to establish a non-zero desired vertical X
                for (var i = 0; i < 6; i++)
                {
                    window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
                }

                var startLoc = editorSurface.ResolveCaretLocationPt();
                Assert.NotNull(startLoc);
                var expectedDesiredX = startLoc.CaretRectPt.Left;
                Assert.True(expectedDesiredX > 0.0);

                // ArrowDown preserves DesiredVerticalXPt
                window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
                Assert.NotNull(editorSurface.DesiredVerticalXPt);
                Assert.Equal(expectedDesiredX, editorSurface.DesiredVerticalXPt.Value, 2);

                // PageDown moves forward across pages and scrolls caret into view
                window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
                window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
                await WaitForLayoutPumpAsync();
                var afterPageDown = editorSurface.ResolveCaretLocationPt();
                Assert.NotNull(afterPageDown);
                Assert.True(afterPageDown.PageIndex >= 1 || afterPageDown.LineIndex > startLoc.LineIndex);
                Assert.True(scrollViewer.Offset.Y >= 0.0);

                // Bounded painted pages check
                Assert.InRange(editorSurface.LastPaintedPageCount, 1, 5);

                // Jump to end on last page and verify scroll follows caret
                window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.Control);
                await WaitForLayoutPumpAsync();
                var endLoc = editorSurface.ResolveCaretLocationPt();
                Assert.NotNull(endLoc);
                Assert.Equal(vm.ActivePagedLayout.Pages.Length - 1, endLoc.PageIndex);
                Assert.True(scrollViewer.Offset.Y > 0.0);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Cross_page_pointer_drag_selection_works_at_zoom_125_and_supports_copy_delete_undo()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            vm.ZoomFactor = 1.25;

            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            Assert.NotNull(editorSurface);

            var session = vm.ActiveSession!;
            SeedMultiPageDocument(session, pageCount: 2);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            Assert.True(vm.ActivePagedLayout!.Pages.Length >= 2);
            var page0Frag = vm.ActivePagedLayout.Pages[0].Fragments.First(static f => f.Kind == ByzWrite.Layout.Lines.LineFragmentKind.NeumeCluster);
            var page1Frag = vm.ActivePagedLayout.Pages[1].Fragments.First(static f => f.Kind == ByzWrite.Layout.Lines.LineFragmentKind.TextRun);

            Assert.True(editorSurface.TryGetFragmentBoundsDip(page0Frag.BlockId, page0Frag.InlineId, out var startRect));
            Assert.True(editorSurface.TryGetFragmentBoundsDip(page1Frag.BlockId, page1Frag.InlineId, out var endRect));

            // Drag directly in surface coordinates using ScrollViewer offset
            var startWin = editorSurface.TranslatePoint(new Point(startRect.Left + 2.0, startRect.Center.Y), window)!.Value;
            window.MouseDown(startWin, MouseButton.Left);

            // Scroll page 1 into view and complete drag
            editorSurface.EnsureCaretVisible();
            var scrollViewer = window.FindControl<ScrollViewer>("EditorScrollViewer")!;
            scrollViewer.Offset = new Vector(0.0, Math.Max(0.0, endRect.Top - 100.0));
            Dispatcher.UIThread.RunJobs();

            var endWin = editorSurface.TranslatePoint(new Point(endRect.Left + 20.0, endRect.Center.Y), window)!.Value;
            window.MouseMove(endWin, RawInputModifiers.LeftMouseButton);
            window.MouseUp(endWin, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(vm.HasSelection);
            Assert.NotEqual(session.Selection.Anchor.BlockId, session.Selection.Active.BlockId);

            // Copy + Undo smoke
            vm.CopyCommand.Execute(null);
            Assert.True(vm.CanPaste);
            var blockCountBefore = session.CurrentSnapshot.Document.Blocks.Length;
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            Assert.True(session.CurrentSnapshot.Document.Blocks.Length < blockCountBefore);
            vm.UndoCommand.Execute(null);
            Assert.Equal(blockCountBefore, session.CurrentSnapshot.Document.Blocks.Length);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Lyrics_commit_and_reflow_keep_IME_aligned_and_return_to_same_cluster_id()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            Assert.NotNull(editorSurface);

            var session = vm.ActiveSession!;
            var doc = session.CurrentSnapshot.Document;
            var para = (FlowParagraph)doc.Blocks[0];
            var sec = doc.MusicSections[0].Id;

            var c1 = new NeumeCluster(new InlineId("inl_reflow_c1"), sec, new SignId("neume.oligon"));
            var c2 = new NeumeCluster(new InlineId("inl_reflow_c2"), sec, new SignId("neume.petaste"));
            Assert.True(session.ApplyTransaction(new EditTransaction(
                "Seed clusters",
                [
                    new InsertClusterOperation(para.Id, 0, c1),
                    new InsertClusterOperation(para.Id, 1, c2),
                ],
                DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)))).IsSuccess);

            session.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
            window.KeyPressQwerty(PhysicalKey.F12, RawInputModifiers.None);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            // IME cursor aligns inside paged lyrics overlay
            var imeArgs = new TextInputMethodClientRequestedEventArgs
            {
                RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                Source = editorSurface,
            };
            editorSurface.RaiseEvent(imeArgs);
            var imeClient = Assert.IsType<EditorTextInputMethodClient>(imeArgs.Client);

            var fieldBefore = editorSurface.LyricsFieldRectDip!.Value;
            Assert.True(imeClient.CursorRectangle.Left >= fieldBefore.Left);
            Assert.True(imeClient.CursorRectangle.Right <= fieldBefore.Right + 2.0);

            // Commit syllable on c1
            window.KeyTextInput("Κύ");
            vm.CommitLyricsCommand.Execute(null);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            // Force reflow by inserting text ahead of c1
            Assert.True(session.ApplyTransaction(new EditTransaction(
                "Insert long prefix",
                [
                    new InsertInlineOperation(
                        para.Id,
                        0,
                        new TextRun(
                            new InlineId("inl_prefix"),
                            new string('α', 90) + " ",
                            DocumentStyles.BuiltinTextStyleId)),
                ],
                session.Selection)).IsSuccess);

            session.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            // Verify caret & lyrics overlay still anchor on the exact same cluster ID after reflow
            Assert.Equal(c1.Id, session.Caret.InlineId);
            Assert.Equal(c1.Id, session.LyricsState.ClusterId);
            var fieldAfter = editorSurface.LyricsFieldRectDip;
            Assert.NotNull(fieldAfter);
            Assert.True(fieldAfter.Value.Top > fieldBefore.Top || fieldAfter.Value.Left != fieldBefore.Left);
            Assert.Equal("Κύ", editorSurface.LyricsFieldText);
        }
        finally
        {
            window.Close();
        }
    }

    private static void SeedMultiPageDocument(EditorSession session, int pageCount)
    {
        var doc = session.CurrentSnapshot.Document;
        var para0 = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var ops = new List<EditOperation>
        {
            new InsertClusterOperation(para0.Id, 0, new NeumeCluster(new InlineId("inl_p0_c1"), sec, new SignId("neume.oligon"))),
            new InsertInlineOperation(
                para0.Id,
                1,
                new TextRun(
                    new InlineId("inl_p0_t1"),
                    " Κυριε ελεησον ημας τους αμαρτωλους ",
                    DocumentStyles.BuiltinTextStyleId)),
        };

        for (var p = 1; p < pageCount; p++)
        {
            var breakId = new BlockId($"blk_pb_{p}");
            var nextParaId = new BlockId($"blk_p_{p}");
            ops.Add(new InsertBlockOperation(doc.Blocks.Length + ((p - 1) * 2), new PageBreakBlock(breakId)));
            ops.Add(new InsertBlockOperation(
                doc.Blocks.Length + ((p - 1) * 2) + 1,
                new FlowParagraph(
                    nextParaId,
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines:
                    [
                        new NeumeCluster(new InlineId($"inl_p{p}_c1"), sec, new SignId("neume.petaste")),
                        new TextRun(
                            new InlineId($"inl_p{p}_t1"),
                            $" Page {p + 1} text content for cross-page navigation ",
                            DocumentStyles.BuiltinTextStyleId),
                    ])));
        }

        Assert.True(session.ApplyTransaction(new EditTransaction(
            "Seed multi-page document",
            [.. ops],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para0.Id)))).IsSuccess);
    }

    private static async Task WaitForPagedLayoutAsync(PagedLayoutCoordinator? coordinator)
    {
        if (coordinator is null)
        {
            Dispatcher.UIThread.RunJobs();
            return;
        }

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

    private static async Task WaitForLayoutPumpAsync()
    {
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(10, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();
    }
}
