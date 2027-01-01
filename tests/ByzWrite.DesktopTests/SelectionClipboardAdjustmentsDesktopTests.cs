using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class SelectionClipboardAdjustmentsDesktopTests
{
    [AvaloniaFact]
    public async Task Mixed_pointer_drag_selection_copy_cut_paste_and_menu_commands_work_in_MainWindow()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            Assert.NotNull(editorSurface);

            // Build mixed content: Oligon (O -> O) + " Kyrie"
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            window.KeyTextInput(" Kyrie");
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            var initPara = Assert.IsType<FlowParagraph>(Assert.Single(vm.ActiveSession!.CurrentSnapshot.Document.Blocks));
            Assert.True(editorSurface.TryGetFragmentBoundsDip(initPara.Id, initPara.Inlines[0].Id, out var startRect));
            Assert.True(editorSurface.TryGetFragmentBoundsDip(initPara.Id, initPara.Inlines[1].Id, out var endRect));

            var startDip = editorSurface.TranslatePoint(new Point(startRect.Left + 1.0, startRect.Center.Y), window)!.Value;
            var endDip = editorSurface.TranslatePoint(new Point(endRect.Right - 1.0, endRect.Center.Y), window)!.Value;

            // Pointer drag selection across neume + text
            window.MouseDown(startDip, MouseButton.Left);
            window.MouseMove(endDip, RawInputModifiers.LeftMouseButton);
            window.MouseUp(endDip, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(vm.HasSelection);
            Assert.True(vm.CanCopy);
            Assert.True(vm.CanCut);

            // Copy via Menu / Command, move to end, Paste twice
            vm.CopyCommand.Execute(null);
            Assert.True(vm.CanPaste);

            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            vm.PasteCommand.Execute(null);
            vm.PasteCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            var para = Assert.IsType<FlowParagraph>(Assert.Single(vm.ActiveSession!.CurrentSnapshot.Document.Blocks));
            Assert.Equal(6, para.Inlines.Length);
            Assert.Empty(DocumentValidator.Validate(vm.ActiveSession.CurrentSnapshot.Document, vm.ActiveSession.Catalog));

            // SelectAll + Cut + Undo
            vm.SelectAllCommand.Execute(null);
            Assert.True(vm.HasSelection);
            vm.CutCommand.Execute(null);
            Assert.Empty(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines);

            vm.UndoCommand.Execute(null);
            Assert.Equal(6, ((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Pointer_drag_component_and_ison_100_moves_escape_cancels_and_release_commits_single_undo_plus_ResetPosition()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            Assert.NotNull(editorSurface);

            // Insert Oligon (O -> O) + Klasma (T -> T -> Digit1 Above) + Ison Pa (F10 -> Digit2)
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            var revBeforeDrag = vm.DocumentRevision;
            var undoBeforeDrag = vm.ActiveSession!.History.UndoCount;
            var dragPara = Assert.IsType<FlowParagraph>(vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]);
            var dragCluster = Assert.IsType<NeumeCluster>(dragPara.Inlines[0]);
            var dragComp = Assert.Single(dragCluster.Components);
            Assert.True(editorSurface.TryGetComponentBoundsDip(dragPara.Id, dragCluster.Id, dragComp.Id, out var compRect));
            var compCenterDip = editorSurface.TranslatePoint(new Point(compRect.Center.X, compRect.Center.Y), window)!.Value;

            // 1. EC16: 100 mouse moves + Escape cancels cleanly with 0 Undo entries
            window.MouseDown(compCenterDip, MouseButton.Left);
            for (var i = 1; i <= 100; i++)
            {
                window.MouseMove(new Point(compCenterDip.X + i * 0.2, compCenterDip.Y - i * 0.1), RawInputModifiers.LeftMouseButton);
            }

            Assert.True(vm.IsDraggingVisualAdjustment);
            Assert.Equal(revBeforeDrag, vm.DocumentRevision);
            Assert.Equal(undoBeforeDrag, vm.ActiveSession.History.UndoCount);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.MouseUp(new Point(compCenterDip.X + 20, compCenterDip.Y - 10), MouseButton.Left);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);

            Assert.False(vm.IsDraggingVisualAdjustment);
            Assert.Equal(revBeforeDrag, vm.DocumentRevision);
            Assert.Equal(undoBeforeDrag, vm.ActiveSession.History.UndoCount);

            // 2. 100 mouse moves + release compresses to 1 Undo step
            Assert.True(editorSurface.TryGetComponentBoundsDip(dragPara.Id, dragCluster.Id, dragComp.Id, out compRect));
            compCenterDip = editorSurface.TranslatePoint(new Point(compRect.Center.X, compRect.Center.Y), window)!.Value;

            window.MouseDown(compCenterDip, MouseButton.Left);
            for (var i = 1; i <= 100; i++)
            {
                window.MouseMove(new Point(compCenterDip.X + i * 0.18, compCenterDip.Y - i * 0.09), RawInputModifiers.LeftMouseButton);
            }

            window.MouseUp(new Point(compCenterDip.X + 18, compCenterDip.Y - 9), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(vm.IsDraggingVisualAdjustment);
            Assert.Equal(revBeforeDrag + 1, vm.DocumentRevision);
            Assert.Equal(undoBeforeDrag + 1, vm.ActiveSession.History.UndoCount);
            Assert.True(vm.CanResetPosition);

            var adjustedCluster = Assert.IsType<NeumeCluster>(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines[0]);
            Assert.Equal(PitchDescriptor.Pa, adjustedCluster.IsonChange?.Pitch);
            Assert.NotEqual(OffsetEm.Zero, adjustedCluster.VisualOverrides.ComponentOverrides.Single().OffsetEm);

            // 3. ResetPosition restores default offset in 1 Undo step
            vm.ResetPositionCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(undoBeforeDrag + 2, vm.ActiveSession.History.UndoCount);
            Assert.False(vm.CanResetPosition);

            var resetCluster = Assert.IsType<NeumeCluster>(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines[0]);
            Assert.Empty(resetCluster.VisualOverrides.ComponentOverrides);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Stage04_Gate_author_writes_complete_passage_with_neumes_syllables_ison_and_text_in_MainWindow()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            // Neume Mode: Oligon (O -> O) + Klasma (T -> T), Petaste (P -> P)
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);

            // Ison Mode: move to first cluster, Set Pa, advance, Stop
            window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit0, RawInputModifiers.None);

            // Lyrics Mode: Shift+Tab to first cluster -> "Doam" -> Space -> "ne" -> Enter
            window.KeyPressQwerty(PhysicalKey.F12, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
            window.KeyTextInput("Doam");
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyTextInput("ne");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            // Free Text Mode: End -> " (Glas 1)" -> Shift+Enter -> Rubric "Stihira"
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            window.KeyTextInput(" (Glas 1)");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.Shift);
            vm.ApplyFreeTextStyleCommand.Execute(FreeTextStyleModel.RubricStyleId);
            window.KeyTextInput("Stihira");
            Dispatcher.UIThread.RunJobs();

            var doc = vm.ActiveSession!.CurrentSnapshot.Document;
            var para = Assert.IsType<FlowParagraph>(Assert.Single(doc.Blocks));
            Assert.Equal(5, para.Inlines.Length);
            Assert.Equal("Doam", Assert.IsType<NeumeCluster>(para.Inlines[0]).Lyrics?.Text);
            Assert.Equal("ne", Assert.IsType<NeumeCluster>(para.Inlines[1]).Lyrics?.Text);
            Assert.Equal(IsonChangeKind.Set, Assert.IsType<NeumeCluster>(para.Inlines[0]).IsonChange?.Kind);
            Assert.Equal(IsonChangeKind.Stop, Assert.IsType<NeumeCluster>(para.Inlines[1]).IsonChange?.Kind);
            Assert.Equal(" (Glas 1)", Assert.IsType<TextRun>(para.Inlines[2]).Text);
            Assert.IsType<SoftLineBreak>(para.Inlines[3]);
            Assert.Equal("Stihira", Assert.IsType<TextRun>(para.Inlines[4]).Text);
            Assert.NotNull(vm.ActiveLineLayout);
            Assert.Empty(DocumentValidator.Validate(doc, vm.ActiveSession.Catalog));
        }
        finally
        {
            window.Close();
        }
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
}
