using Avalonia;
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
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class LyricsModeDesktopTests
{
    [AvaloniaFact]
    public void LyricsMode_anchored_field_scales_with_zoom_and_handles_Doam_Space_ne_Space_empty_and_Undo()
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
            var endBanner = window.FindControl<Border>("LyricsEndOfSectionBanner");
            Assert.NotNull(editorSurface);
            Assert.NotNull(endBanner);
            Assert.True(editorSurface.IsFocused);

            // Insert 3 neume clusters via Neume Mode
            window.KeyPressQwerty(PhysicalKey.Digit0, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);

            var para = (FlowParagraph)vm.ActiveSession!.CurrentSnapshot.Document.Blocks[0];
            Assert.Equal(3, para.Inlines.Length);
            var c1 = (NeumeCluster)para.Inlines[0];
            var c2 = (NeumeCluster)para.Inlines[1];
            var c3 = (NeumeCluster)para.Inlines[2];

            // Anchor on c1 and enter Lyrics Mode (F12)
            vm.ActiveSession.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
            window.KeyPressQwerty(PhysicalKey.F12, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(EditorMode.Lyrics, vm.ActiveMode);
            Assert.True(editorSurface.IsLyricsFieldVisible);
            Assert.False(endBanner.IsVisible);

            // Verify anchored field sits directly under c1 at 75%, 100%, and 150% zoom
            foreach (var zoom in new[] { 0.75, 1.0, 1.5 })
            {
                editorSurface.ZoomFactor = zoom;
                var fieldRect = editorSurface.LyricsFieldRectDip;
                Assert.NotNull(fieldRect);

                var layout = Assert.IsType<ByzWrite.Layout.Lines.SingleLineLayoutResult>(vm.ActiveLineLayout);
                var frag1 = layout.Fragments.Single(f => f.InlineId == c1.Id);
                var originOffset = new PointPt(
                    editorSurface.PaddingPt - layout.Line.BoundsPt.Left,
                    editorSurface.PaddingPt - layout.Line.BoundsPt.Top);
                var clusterBottomDip = ViewportCoordinateTransform.PointPtToDip(
                    new PointPt(frag1.CoreBoundsPt.Left, frag1.CoreBoundsPt.Bottom),
                    zoom,
                    originOffset);

                Assert.True(
                    fieldRect.Value.Top >= clusterBottomDip.Y,
                    $"Expected anchored field top ({fieldRect.Value.Top}) >= cluster bottom ({clusterBottomDip.Y}) at zoom {zoom}.");
            }

            // Type "Doam" -> Space -> "ne" -> Space -> Space (empty on c3 = EC10 + EC12)
            window.KeyTextInput("Doam");
            Assert.Equal("Doam", editorSurface.LyricsFieldText);
            Assert.Equal("Doam", vm.LyricsDraftText);

            var rectOnC1 = editorSurface.LyricsFieldRectDip!.Value;
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            var rectOnC2 = editorSurface.LyricsFieldRectDip!.Value;
            Assert.True(rectOnC2.X > rectOnC1.X, "Anchored field should advance right to the second cluster.");
            Assert.Equal(c2.Id, vm.ActiveSession.Caret.InlineId);

            window.KeyTextInput("ne");
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(c3.Id, vm.ActiveSession.Caret.InlineId);
            Assert.Equal(string.Empty, editorSurface.LyricsFieldText);

            var revBeforeEmptySpace = vm.DocumentRevision;
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            // EC10 + EC12: no " " written, no Undo entry, stays on c3, end-of-section indicator visible
            Assert.Equal(revBeforeEmptySpace, vm.DocumentRevision);
            Assert.Equal(c3.Id, vm.ActiveSession.Caret.InlineId);
            Assert.True(vm.IsLyricsEndOfSectionVisible);
            Assert.True(editorSurface.IsEndOfSectionIndicatorVisible);
            Assert.True(endBanner.IsVisible);

            var updatedPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Equal(3, updatedPara.Inlines.Length);
            Assert.Equal("Doam", ((NeumeCluster)updatedPara.Inlines[0]).Lyrics?.Text);
            Assert.Equal("ne", ((NeumeCluster)updatedPara.Inlines[1]).Lyrics?.Text);
            Assert.Null(((NeumeCluster)updatedPara.Inlines[2]).Lyrics);

            // Undo reverts "ne", then reverts "Doam"
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            updatedPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Equal("Doam", ((NeumeCluster)updatedPara.Inlines[0]).Lyrics?.Text);
            Assert.Null(((NeumeCluster)updatedPara.Inlines[1]).Lyrics);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            updatedPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Null(((NeumeCluster)updatedPara.Inlines[0]).Lyrics);

            // Redo restores "Doam"
            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            updatedPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Equal("Doam", ((NeumeCluster)updatedPara.Inlines[0]).Lyrics?.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LyricsMode_IME_EC11_preedit_Romanian_Greek_composition_and_pointer_reanchoring_work()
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

            // Insert 2 clusters
            window.KeyPressQwerty(PhysicalKey.Digit0, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);

            var para = (FlowParagraph)vm.ActiveSession!.CurrentSnapshot.Document.Blocks[0];
            var c1 = (NeumeCluster)para.Inlines[0];
            var c2 = (NeumeCluster)para.Inlines[1];

            vm.ActiveSession.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
            window.KeyPressQwerty(PhysicalKey.F12, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            // Obtain EditorTextInputMethodClient from EditorSurfaceControl
            var imeArgs = new TextInputMethodClientRequestedEventArgs
            {
                RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                Source = editorSurface,
            };
            editorSurface.RaiseEvent(imeArgs);
            var imeClient = Assert.IsType<EditorTextInputMethodClient>(imeArgs.Client);

            // CursorRectangle for IME is aligned inside the anchored lyrics field
            var fieldRect = editorSurface.LyricsFieldRectDip!.Value;
            var imeCursorRect = imeClient.CursorRectangle;
            Assert.True(imeCursorRect.Left >= fieldRect.Left && imeCursorRect.Right <= fieldRect.Right + 2.0);
            Assert.True(imeCursorRect.Top >= fieldRect.Top && imeCursorRect.Bottom <= fieldRect.Bottom);

            // Type Romanian diacritic "Ș", then start polytonic Greek IME dead-key preedit "΄"
            window.KeyTextInput("Ș");
            imeClient.SetPreeditText("΄", 1);
            Assert.True(vm.ActiveSession.IsComposing);

            // EC11: Space during active IME composition MUST NOT confirm syllable or advance caret
            var revBeforeSpace = vm.DocumentRevision;
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.Equal(revBeforeSpace, vm.DocumentRevision);
            Assert.Equal(c1.Id, vm.ActiveSession.Caret.InlineId);
            Assert.Equal("Ș", editorSurface.LyricsFieldText);
            Assert.True(vm.ActiveSession.IsComposing);

            // IME commits composed accented Greek "ά"
            window.KeyTextInput("ά");
            Assert.False(vm.ActiveSession.IsComposing);
            Assert.Equal("Șά", editorSurface.LyricsFieldText);
            Assert.Equal("Șά", imeClient.SurroundingText);

            // Now Space commits "Șά" and advances to c2
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(c2.Id, vm.ActiveSession.Caret.InlineId);
            Assert.Equal("Șά", ((NeumeCluster)((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Lyrics?.Text);

            // Click back on c1 -> re-anchors lyrics field onto c1 and loads "Șά"
            var layout = vm.ActiveLineLayout!;
            var frag1 = layout.Fragments.Single(f => f.InlineId == c1.Id);
            var originOffset = new PointPt(
                editorSurface.PaddingPt - layout.Line.BoundsPt.Left,
                editorSurface.PaddingPt - layout.Line.BoundsPt.Top);
            var c1CenterPt = new PointPt(
                (frag1.CoreBoundsPt.Left + frag1.CoreBoundsPt.Right) * 0.5,
                (frag1.CoreBoundsPt.Top + frag1.CoreBoundsPt.Bottom) * 0.5);
            var c1LocalDip = ViewportCoordinateTransform.PointPtToDip(c1CenterPt, editorSurface.ZoomFactor, originOffset);
            var c1WindowPoint = editorSurface.TranslatePoint(new Point(c1LocalDip.X, c1LocalDip.Y), window);
            Assert.NotNull(c1WindowPoint);

            window.MouseDown(c1WindowPoint.Value, MouseButton.Left);
            window.MouseUp(c1WindowPoint.Value, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(c1.Id, vm.ActiveSession.Caret.InlineId);
            Assert.Equal("Șά", editorSurface.LyricsFieldText);
        }
        finally
        {
            window.Close();
        }
    }
}
