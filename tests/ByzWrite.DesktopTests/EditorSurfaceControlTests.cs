using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Input;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class EditorSurfaceControlTests
{
    private static readonly string CatalogPath = ResolveRepoPath("Assets", "notation", "catalog-v1.json");

    [AvaloniaFact]
    public void EditorSurfaceControl_handles_TextInput_KeyDown_IME_preedit_and_grapheme_navigation()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var engine = provider.GetRequiredService<SingleLineLayoutEngine>();
        var painter = provider.GetRequiredService<ILinePreviewPainter>();
        var catalog = LoadCatalog();

        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var run = new TextRun(new InlineId("inl_greek"), "α\u0313\u0301ω", DocumentStyles.BuiltinTextStyleId);
        doc = doc with { Blocks = [para with { Inlines = [run] }] };

        using var session = new EditorSession(doc, catalog);
        var controller = new EditorInputController(session);

        var control = new EditorSurfaceControl
        {
            InputController = controller,
            Painter = painter,
            LayoutResult = engine.LayoutParagraph((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0], doc.Styles).Value,
        };

        var window = new Window
        {
            Width = 800,
            Height = 300,
            Content = control,
        };

        window.Show();
        try
        {
            control.Focus();

            // Verify TextInputMethodClientRequestedEvent returns EditorTextInputMethodClient
            var imeArgs = new TextInputMethodClientRequestedEventArgs
            {
                RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                Source = control,
            };
            control.RaiseEvent(imeArgs);
            var imeClient = Assert.IsType<EditorTextInputMethodClient>(imeArgs.Client);
            Assert.True(imeClient.SupportsPreedit);
            Assert.True(imeClient.SupportsSurroundingText);

            // Switch to FreeText (F11) -> Back to Neume (F9) without typing (EC13)
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            Assert.Equal(EditorMode.FreeText, session.Mode);
            window.KeyPressQwerty(PhysicalKey.F9, RawInputModifiers.None);
            Assert.Equal(EditorMode.Neume, session.Mode);
            Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

            // Switch to FreeText, move right 1 grapheme (past "α\u0313\u0301"), test CaretRectDip advances
            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            var x0 = control.CaretRectDip.X;
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Assert.Equal(1, session.Caret.GraphemeOffset);
            Assert.True(control.CaretRectDip.X > x0);

            // EC11: Active IME preedit defers Backspace
            imeClient.SetPreeditText("΄", 1);
            Assert.True(session.IsComposing);
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

            // TextInput commits composed character and clears preedit
            window.KeyTextInput("ά");
            Assert.False(session.IsComposing);
            Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
            Assert.Equal("α\u0313\u0301άω", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);

            // Backspace deletes 1 complete grapheme cluster ("ά")
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            Assert.Equal("α\u0313\u0301ω", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void EditorSurfaceControl_pointer_click_updates_session_caret()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var engine = provider.GetRequiredService<SingleLineLayoutEngine>();
        var painter = provider.GetRequiredService<ILinePreviewPainter>();
        var catalog = LoadCatalog();

        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;
        var nc = new NeumeCluster(new InlineId("inl_nc"), sec, new SignId("neume.oligon"));
        var run = new TextRun(new InlineId("inl_tr"), "Κύριε", DocumentStyles.BuiltinTextStyleId);
        doc = doc with { Blocks = [para with { Inlines = [nc, run] }] };

        using var session = new EditorSession(doc, catalog);
        var controller = new EditorInputController(session);
        var layout = engine.LayoutParagraph((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0], doc.Styles).Value;

        var control = new EditorSurfaceControl
        {
            InputController = controller,
            Painter = painter,
            LayoutResult = layout,
            PaddingPt = 8.0,
        };

        var window = new Window
        {
            Width = 800,
            Height = 300,
            Content = control,
        };

        window.Show();
        try
        {
            var textFrag = layout.Fragments[1];
            var originOffset = new PointPt(
                control.PaddingPt - layout.Line.BoundsPt.Left,
                control.PaddingPt - layout.Line.BoundsPt.Top);
            var textCenterPt = new PointPt(
                textFrag.BoundsPt.Left + textFrag.BoundsPt.Width * 0.5,
                textFrag.BoundsPt.Top + textFrag.BoundsPt.Height * 0.5);
            var dip = ViewportCoordinateTransform.PointPtToDip(textCenterPt, control.ZoomFactor, originOffset);

            window.MouseDown(new Point(dip.X, dip.Y), MouseButton.Left);
            window.MouseUp(new Point(dip.X, dip.Y), MouseButton.Left);

            Assert.Equal(run.Id, session.Caret.InlineId);
            Assert.Equal(InlineBoundary.TextOffset, session.Caret.Boundary);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void EditorSurfaceControl_neume_mode_hides_caret_bar_and_selects_clicked_neume_from_either_half()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var engine = provider.GetRequiredService<SingleLineLayoutEngine>();
        var painter = provider.GetRequiredService<ILinePreviewPainter>();
        var catalog = LoadCatalog();

        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;
        var nc1 = new NeumeCluster(new InlineId("inl_nc1"), sec, new SignId("neume.oligon"));
        var nc2 = new NeumeCluster(new InlineId("inl_nc2"), sec, new SignId("neume.ison"));
        doc = doc with { Blocks = [para with { Inlines = [nc1, nc2] }] };

        using var session = new EditorSession(doc, catalog);
        var controller = new EditorInputController(session);
        var layout = engine.LayoutParagraph((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0], doc.Styles).Value;

        var control = new EditorSurfaceControl
        {
            InputController = controller,
            Painter = painter,
            LayoutResult = layout,
            PaddingPt = 8.0,
        };

        var window = new Window
        {
            Width = 800,
            Height = 300,
            Content = control,
        };

        window.Show();
        try
        {
            // No typing-like caret bar in Neume, Ison, or Lyrics modes; shown only in FreeText mode.
            Assert.Equal(EditorMode.Neume, session.Mode);
            Assert.False(control.IsCaretBarVisible);

            session.SwitchMode(EditorMode.Ison);
            Assert.False(control.IsCaretBarVisible);

            session.SwitchMode(EditorMode.FreeText);
            Assert.True(control.IsCaretBarVisible);

            session.SwitchMode(EditorMode.Neume);
            Assert.False(control.IsCaretBarVisible);

            var originOffset = new PointPt(
                control.PaddingPt - layout.Line.BoundsPt.Left,
                control.PaddingPt - layout.Line.BoundsPt.Top);

            var frag1 = layout.Fragments[0];
            var frag2 = layout.Fragments[1];

            // Clicking the left half of neume 2 selects neume 2 (not neume 1).
            var leftHalfNc2Pt = new PointPt(
                frag2.CoreBoundsPt.Left + (frag2.CoreBoundsPt.Width * 0.2),
                frag2.CoreBoundsPt.Top + (frag2.CoreBoundsPt.Height * 0.5));
            var leftHalfNc2Dip = ViewportCoordinateTransform.PointPtToDip(leftHalfNc2Pt, control.ZoomFactor, originOffset);
            window.MouseDown(new Point(leftHalfNc2Dip.X, leftHalfNc2Dip.Y), MouseButton.Left);
            window.MouseUp(new Point(leftHalfNc2Dip.X, leftHalfNc2Dip.Y), MouseButton.Left);

            Assert.Equal(nc2.Id, session.ActiveCluster?.Id);
            Assert.Equal(CaretPosition.AfterInline(para.Id, nc2.Id), session.Caret);

            // Clicking the left half of neume 1 selects neume 1 (instead of clearing ActiveCluster).
            var leftHalfNc1Pt = new PointPt(
                frag1.CoreBoundsPt.Left + (frag1.CoreBoundsPt.Width * 0.2),
                frag1.CoreBoundsPt.Top + (frag1.CoreBoundsPt.Height * 0.5));
            var leftHalfNc1Dip = ViewportCoordinateTransform.PointPtToDip(leftHalfNc1Pt, control.ZoomFactor, originOffset);
            window.MouseDown(new Point(leftHalfNc1Dip.X, leftHalfNc1Dip.Y), MouseButton.Left);
            window.MouseUp(new Point(leftHalfNc1Dip.X, leftHalfNc1Dip.Y), MouseButton.Left);

            Assert.Equal(nc1.Id, session.ActiveCluster?.Id);
            Assert.Equal(CaretPosition.AfterInline(para.Id, nc1.Id), session.Caret);
        }
        finally
        {
            window.Close();
        }
    }

    private static NotationCatalog LoadCatalog()
    {
        var json = File.ReadAllText(CatalogPath);
        return NotationCatalogLoader.LoadFromJson(json).Value;
    }

    private static string ResolveRepoPath(params string[] segments)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine([dir.FullName, .. segments]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException($"Could not locate '{Path.Combine(segments)}'.");
    }
}
