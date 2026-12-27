using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Input;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Lines;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class FreeTextModeDesktopTests
{
    [AvaloniaFact]
    public void Mixed_inline_flow_neume_F11_text_F9_neume_and_EC13_work_on_same_line_in_MainWindow()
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
            var freeTextPanel = window.FindControl<StackPanel>("FreeTextPanel");
            Assert.NotNull(editorSurface);
            Assert.NotNull(freeTextPanel);
            Assert.True(editorSurface.IsFocused);

            // 1. Insert Oligon in Neume Mode (O -> O)
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            Assert.Equal(1, vm.DocumentRevision);
            Assert.Equal(1, vm.ActiveSession!.History.UndoCount);

            // 2. EC13: F11 -> F9 without typing leaves document, revision, and Undo untouched
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            Assert.True(vm.IsFreeTextMode);
            Assert.True(freeTextPanel.IsVisible);

            window.KeyPressQwerty(PhysicalKey.F9, RawInputModifiers.None);
            Assert.True(vm.IsNeumeMode);
            Assert.Equal(1, vm.DocumentRevision);
            Assert.Equal(1, vm.ActiveSession.History.UndoCount);
            Assert.Single(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines);

            // 3. Seamless mixed flow: neume -> F11 -> text -> F9 -> neume on SAME paragraph & line
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            window.KeyTextInput(" (Glas 1) ");
            window.KeyPressQwerty(PhysicalKey.F9, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);

            var blocks = vm.ActiveSession.CurrentSnapshot.Document.Blocks;
            var para = Assert.IsType<FlowParagraph>(Assert.Single(blocks));
            Assert.Equal(3, para.Inlines.Length);
            Assert.Equal(new SignId("neume.oligon"), Assert.IsType<NeumeCluster>(para.Inlines[0]).BaseSignId);
            Assert.Equal(" (Glas 1) ", Assert.IsType<TextRun>(para.Inlines[1]).Text);
            Assert.Equal(new SignId("neume.petaste"), Assert.IsType<NeumeCluster>(para.Inlines[2]).BaseSignId);

            Assert.NotNull(vm.ActiveLineLayout);
            Assert.Equal(3, vm.ActiveLineLayout.Fragments.Length);
            Assert.True(vm.ActiveLineLayout.Fragments[1].BoundsPt.Left > vm.ActiveLineLayout.Fragments[0].BoundsPt.Right);
            Assert.True(vm.ActiveLineLayout.Fragments[2].BoundsPt.Left > vm.ActiveLineLayout.Fragments[1].BoundsPt.Right);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FreeText_styles_Enter_ShiftEnter_grapheme_selection_and_IME_work_in_MainWindow()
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

            // Switch to Free Text Mode
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            Assert.True(vm.IsFreeTextMode);

            // Verify KeyDown alone NEVER reconstructs text
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.None);
            Assert.Equal(0, vm.DocumentRevision);

            // Verify IME client bridge
            var imeArgs = new TextInputMethodClientRequestedEventArgs
            {
                RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                Source = editorSurface,
            };
            editorSurface.RaiseEvent(imeArgs);
            var imeClient = Assert.IsType<EditorTextInputMethodClient>(imeArgs.Client);

            // Preedit defers Enter without mutating document
            imeClient.SetPreeditText("΄", 1);
            Assert.True(vm.ActiveSession!.IsComposing);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(0, vm.DocumentRevision);
            Assert.Single(vm.ActiveSession.CurrentSnapshot.Document.Blocks);

            // TextInput commits composed polytonic Greek + clears preedit
            window.KeyTextInput("α\u0313\u0301βγ");
            Assert.False(vm.ActiveSession.IsComposing);
            Assert.Equal(1, vm.DocumentRevision);

            // Grapheme-safe selection with Shift+Left twice selects "βγ" (UTF-16 3..5)
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
            Assert.False(vm.ActiveSession.Selection.IsCollapsed);
            Assert.Equal("α\u0313\u0301βγ", imeClient.SurroundingText);
            Assert.Equal(new TextSelection(5, 3), imeClient.Selection);

            // Apply Bold via Ctrl+B and Rubric via ViewModel command -> splits run & styles "βγ"
            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);
            Assert.True(vm.IsActiveTextBold);

            vm.ApplyFreeTextStyleCommand.Execute(FreeTextStyleModel.RubricStyleId);
            Assert.Equal("Rubric", vm.ActiveTextStyleName);
            Assert.Equal("#B3261E", vm.ActiveTextColorHex);
            Assert.True(vm.IsActiveTextItalic);

            var styledPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Equal(2, styledPara.Inlines.Length);
            Assert.Equal("α\u0313\u0301", Assert.IsType<TextRun>(styledPara.Inlines[0]).Text);
            var rubricRun = Assert.IsType<TextRun>(styledPara.Inlines[1]);
            Assert.Equal("βγ", rubricRun.Text);
            Assert.Equal(FreeTextStyleModel.RubricStyleId, rubricRun.TextStyleId);

            // Move to end, Shift+Enter inserts SoftLineBreak -> caret Y moves to visual row 2
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);
            var caretYBeforeSoftBreak = editorSurface.CaretRectDip.Y;
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.Shift);
            await WaitForPagedLayoutAsync(vm.ActivePagedLayoutCoordinator);
            Assert.Single(vm.ActiveSession.CurrentSnapshot.Document.Blocks);
            Assert.Contains(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines, static i => i is SoftLineBreak);
            Assert.True(editorSurface.CaretRectDip.Y > caretYBeforeSoftBreak);
            Assert.Contains(vm.ActiveLineLayout!.Fragments, static f => f.Kind == LineFragmentKind.SoftLineBreak);

            window.KeyTextInput("Line 2");

            // Enter splits paragraph via Core transaction
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(2, vm.ActiveSession.CurrentSnapshot.Document.Blocks.Length);
            Assert.Equal("Paragraph 2 / 2", vm.ActiveParagraphStatusText);

            window.KeyTextInput("Para 2");
            var para2 = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[1];
            Assert.Equal("Para 2", Assert.IsType<TextRun>(Assert.Single(para2.Inlines)).Text);

            // Shift+Left selects "2" and Backspace deletes selected range atomically
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            Assert.Equal("Para ", Assert.IsType<TextRun>(Assert.Single(((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[1]).Inlines)).Text);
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
