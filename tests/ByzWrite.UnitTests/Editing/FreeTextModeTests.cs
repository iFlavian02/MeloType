using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class FreeTextModeTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Mixed_inline_flow_neume_F11_text_F9_neume_stays_on_same_paragraph_and_section()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // 1. Neume Mode: insert Oligon (O -> O)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);

        // 2. F11 -> Free Text Mode: type inline text
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.FreeText, session.Mode);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent(" (Glas 1) ")).Handled);

        // 3. F9 -> Neume Mode: insert Petaste (P -> P)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F9, EditorPhysicalKey.F9, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.Neume, session.Mode);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);

        // Verify everything is on the SAME FlowParagraph and SAME MusicSection
        var blocks = session.CurrentSnapshot.Document.Blocks;
        var para = Assert.IsType<FlowParagraph>(Assert.Single(blocks));
        Assert.Equal(3, para.Inlines.Length);

        var firstCluster = Assert.IsType<NeumeCluster>(para.Inlines[0]);
        var textRun = Assert.IsType<TextRun>(para.Inlines[1]);
        var secondCluster = Assert.IsType<NeumeCluster>(para.Inlines[2]);

        Assert.Equal(new SignId("neume.oligon"), firstCluster.BaseSignId);
        Assert.Equal(" (Glas 1) ", textRun.Text);
        Assert.Equal(new SignId("neume.petaste"), secondCluster.BaseSignId);
        Assert.Equal(firstCluster.MusicSectionId, secondCluster.MusicSectionId);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot, Catalog));
    }

    [Fact]
    public void EC13_F11_on_NeumeCluster_then_F9_without_typing_does_not_mutate_document_or_add_Undo()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        var revAfterNeume = session.DocumentRevision;
        var undoBefore = session.History.UndoCount;
        var caretAfterNeume = session.Caret;

        // F11 -> F9 without typing
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.FreeText, session.Mode);
        Assert.Equal(caretAfterNeume, session.Caret);

        // Toggling a pending formatting option without typing must ALSO not mutate document
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.B, EditorPhysicalKey.KeyB, EditorKeyModifiers.Control)).Handled);
        Assert.True(session.ActiveTextStyle.IsBold);
        Assert.Equal(revAfterNeume, session.DocumentRevision);
        Assert.Equal(undoBefore, session.History.UndoCount);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F9, EditorPhysicalKey.F9, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.Neume, session.Mode);
        Assert.Equal(caretAfterNeume, session.Caret);
        Assert.Equal(revAfterNeume, session.DocumentRevision);
        Assert.Equal(undoBefore, session.History.UndoCount);

        var para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        Assert.Single(para.Inlines);
        Assert.IsType<NeumeCluster>(para.Inlines[0]);
    }

    [Fact]
    public void Text_styles_presets_bold_italic_underline_and_color_apply_via_Core_and_preserve_Lyrics()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Insert a NeumeCluster with Lyrics first
        Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        var para0 = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var clusterId = para0.Inlines[0].Id;
        Assert.True(session.ApplyTransaction(new ByzWrite.Core.Editing.EditTransaction(
            "Set Lyrics",
            [new ByzWrite.Core.Editing.SetLyricsOperation(para0.Id, clusterId, new LyricsAttachment("Κύ"))],
            session.Selection)).IsSuccess);

        // Switch to Free Text Mode
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));

        // 1. Body text
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Body ")).Handled);

        // 2. Bold via Ctrl+B
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.B, EditorPhysicalKey.KeyB, EditorKeyModifiers.Control)).Handled);
        Assert.True(session.ActiveTextStyle.IsBold);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Bold ")).Handled);

        // 3. Rubric preset (red + italic)
        Assert.True(session.ApplyTextStylePreset(FreeTextStyleModel.RubricStyleId).IsSuccess);
        Assert.Equal("#B3261E", session.ActiveTextStyle.ColorHex);
        Assert.True(session.ActiveTextStyle.IsItalic);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Rubric ")).Handled);

        // 4. Custom color + Underline via Ctrl+U
        Assert.True(session.SetTextColor("#1D4ED8").IsSuccess);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.U, EditorPhysicalKey.KeyU, EditorKeyModifiers.Control)).Handled);
        Assert.True(session.ActiveTextStyle.IsUnderline);
        Assert.Equal("#1D4ED8", session.ActiveTextStyle.ColorHex);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("BlueU")).Handled);

        var updatedDoc = session.CurrentSnapshot.Document;
        Assert.Empty(DocumentValidator.Validate(updatedDoc, Catalog));

        var para = (FlowParagraph)updatedDoc.Blocks[0];
        Assert.Equal(5, para.Inlines.Length);

        var runBody = Assert.IsType<TextRun>(para.Inlines[1]);
        var runBold = Assert.IsType<TextRun>(para.Inlines[2]);
        var runRubric = Assert.IsType<TextRun>(para.Inlines[3]);
        var runBlueU = Assert.IsType<TextRun>(para.Inlines[4]);

        Assert.False(updatedDoc.Styles.FindTextStyle(runBody.TextStyleId)!.IsBold);
        Assert.True(updatedDoc.Styles.FindTextStyle(runBold.TextStyleId)!.IsBold);
        Assert.Equal("#B3261E", updatedDoc.Styles.FindTextStyle(runRubric.TextStyleId)!.ColorHex);
        Assert.True(updatedDoc.Styles.FindTextStyle(runRubric.TextStyleId)!.IsItalic);
        Assert.Equal("#1D4ED8", updatedDoc.Styles.FindTextStyle(runBlueU.TextStyleId)!.ColorHex);
        Assert.True(updatedDoc.Styles.FindTextStyle(runBlueU.TextStyleId)!.IsUnderline);

        // Select across [NeumeCluster(Lyrics="Κύ"), runBody] and apply Heading style:
        // Lyrics on NeumeCluster MUST remain completely untouched.
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(para.Id, clusterId),
            CaretPosition.InText(para.Id, runBody.Id, 4)));
        var applyHeading = session.ApplyTextStylePreset(FreeTextStyleModel.HeadingStyleId);
        Assert.True(applyHeading.IsSuccess);
        Assert.NotNull(applyHeading.Value);

        var afterPartialStyle = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var untouchedCluster = Assert.IsType<NeumeCluster>(afterPartialStyle.Inlines[0]);
        Assert.Equal("Κύ", untouchedCluster.Lyrics?.Text);
        Assert.Null(untouchedCluster.Lyrics?.TextStyleId);

        var styledPrefix = Assert.IsType<TextRun>(afterPartialStyle.Inlines[1]);
        var unstyledTail = Assert.IsType<TextRun>(afterPartialStyle.Inlines[2]);
        Assert.Equal("Body", styledPrefix.Text);
        Assert.Equal(FreeTextStyleModel.HeadingStyleId, styledPrefix.TextStyleId);
        Assert.Equal(" ", unstyledTail.Text);
        Assert.Equal(DocumentStyles.BuiltinTextStyleId, unstyledTail.TextStyleId);

        // Chaining Italic on the still-selected "Body" run makes it both Bold and Italic
        var chainItalic = session.ToggleItalic();
        Assert.True(chainItalic.IsSuccess);
        var chainedRun = Assert.IsType<TextRun>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[1]);
        var chainedStyle = session.CurrentSnapshot.Document.Styles.FindTextStyle(chainedRun.TextStyleId)!;
        Assert.True(chainedStyle.IsBold);
        Assert.True(chainedStyle.IsItalic);
        Assert.Equal(15.0, chainedStyle.FontSizePt);

        // Invalid style preset and empty color fail with Diagnostics without mutating document
        var revBeforeInvalid = session.DocumentRevision;
        var missingStyle = session.ApplyTextStylePreset(new StyleId("text.does_not_exist"));
        Assert.True(missingStyle.IsFailure);
        Assert.Equal(DiagnosticCodes.RefMissingStyle, missingStyle.Error.Code);

        var badColor = session.SetTextColor("   ");
        Assert.True(badColor.IsFailure);
        Assert.Equal(DiagnosticCodes.EditInvalidRange, badColor.Error.Code);
        Assert.Equal(revBeforeInvalid, session.DocumentRevision);
    }

    [Fact]
    public void Enter_splits_paragraph_and_ShiftEnter_inserts_SoftLineBreak_preserving_MusicSection()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Insert Oligon (O -> O) in sec1, switch to Free Text, type "AlphaBeta"
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        var originalSectionId = ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).MusicSectionId;

        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("AlphaBeta")).Handled);

        // Move left 4 graphemes -> "Alpha|Beta"
        for (var i = 0; i < 4; i++)
        {
            controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.None));
        }

        // Shift+Enter -> SoftLineBreak inside the SAME paragraph
        var softBreakRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        Assert.True(softBreakRes.Handled);
        Assert.Single(session.CurrentSnapshot.Document.Blocks);

        var paraWithBreak = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        Assert.Equal(4, paraWithBreak.Inlines.Length);
        Assert.IsType<NeumeCluster>(paraWithBreak.Inlines[0]);
        Assert.Equal("Alpha", Assert.IsType<TextRun>(paraWithBreak.Inlines[1]).Text);
        Assert.IsType<SoftLineBreak>(paraWithBreak.Inlines[2]);
        Assert.Equal("Beta", Assert.IsType<TextRun>(paraWithBreak.Inlines[3]).Text);

        // Enter -> splits into two FlowParagraphs
        var splitRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.True(splitRes.Handled);
        Assert.Equal(2, session.CurrentSnapshot.Document.Blocks.Length);

        var p1 = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var p2 = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[1];
        Assert.Equal(3, p1.Inlines.Length);
        Assert.Equal("Beta", Assert.IsType<TextRun>(Assert.Single(p2.Inlines)).Text);
        Assert.Equal(p2.Id, session.Caret.BlockId);

        // Switch to Neume Mode in paragraph 2 and insert Ison (I -> I) -> keeps SAME MusicSectionId
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F9, EditorPhysicalKey.F9, EditorKeyModifiers.None));
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        var p2Cluster = Assert.IsType<NeumeCluster>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[1]).Inlines[0]);
        Assert.Equal(originalSectionId, p2Cluster.MusicSectionId);

        // Undo neume, then Backspace at start of p2 merges p2 back into p1 (EC03)
        Assert.True(session.Undo().IsSuccess);
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Single(session.CurrentSnapshot.Document.Blocks);

        // Enter over a non-collapsed selection deletes selection and splits atomically in 1 Undo
        var mergedPara = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var betaRun = (TextRun)mergedPara.Inlines[^1];
        session.SetSelection(new DocumentSelection(
            CaretPosition.InText(mergedPara.Id, betaRun.Id, 1),
            CaretPosition.InText(mergedPara.Id, betaRun.Id, 3)));
        var revBefore = session.DocumentRevision;
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(revBefore.Next(), session.DocumentRevision);
        Assert.Equal(2, session.CurrentSnapshot.Document.Blocks.Length);
        Assert.Equal("a", Assert.IsType<TextRun>(Assert.Single(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[1]).Inlines)).Text);
        Assert.True(session.Undo().IsSuccess);
        Assert.Single(session.CurrentSnapshot.Document.Blocks);
    }

    [Fact]
    public void Grapheme_safe_selection_navigation_replacement_and_EC01_to_EC05_work_in_FreeText()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Enter Free Text Mode and insert polytonic Greek + Romanian combining marks
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));
        // "α\u0313\u0301" (1 grapheme, 3 UTF-16) + "ă" (1) + "î" (1) + "ω" (1) = 4 graphemes, 6 UTF-16
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("α\u0313\u0301ăîω")).Handled);
        Assert.Equal(4, session.Caret.GraphemeOffset);

        // Shift+Left twice selects "îω" (graphemes 2..4 -> UTF-16 4..6)
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        Assert.False(session.Selection.IsCollapsed);
        Assert.Equal(4, session.Selection.Anchor.GraphemeOffset);
        Assert.Equal(2, session.Selection.Active.GraphemeOffset);

        var surrounding = session.GetSurroundingTextForIme(out var selStartUtf16, out var selEndUtf16);
        Assert.Equal("α\u0313\u0301ăîω", surrounding);
        Assert.Equal(6, selStartUtf16);
        Assert.Equal(4, selEndUtf16);

        // Typing replaces selected range atomically in 1 Undo
        var undoBeforeReplace = session.History.UndoCount;
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Ω")).Handled);
        Assert.Equal(undoBeforeReplace + 1, session.History.UndoCount);
        Assert.Equal("α\u0313\u0301ăΩ", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);

        // Undo restores original text atomically
        Assert.True(session.Undo().IsSuccess);
        Assert.Equal("α\u0313\u0301ăîω", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);

        // Shift+Home selects entire run and Delete removes it cleanly without leaving an empty TextRun
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.End, EditorPhysicalKey.None, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Home, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Delete, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Empty(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot, Catalog));

        // EC02: Backspace deletes one full combining polytonic grapheme cluster ("α\u0313\u0301")
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("α\u0313\u0301ω")).Handled);
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("ω", Assert.IsType<TextRun>(Assert.Single(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines)).Text);

        // EC01 & EC05 in Free Text Mode: Backspace after NeumeCluster & Delete before NeumeCluster delete whole cluster
        var sec = doc.MusicSections[0].Id;
        var pMixed = new FlowParagraph(
            new BlockId("blk_ec"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Κύ"), isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))),
                new TextRun(new InlineId("inl_t1"), "ab", DocumentStyles.BuiltinTextStyleId),
                new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.petaste"), lyrics: new LyricsAttachment("ρι")),
            ]);
        var pb = new PageBreakBlock(new BlockId("blk_pb"));
        var pAfterPb = new FlowParagraph(
            new BlockId("blk_after_pb"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new TextRun(new InlineId("inl_t2"), "Keep", DocumentStyles.BuiltinTextStyleId)]);

        using var ecSession = new EditorSession(doc with { Blocks = [pMixed, pb, pAfterPb] }, Catalog);
        var ecCtrl = new EditorInputController(ecSession, isMacOs: false);
        ecSession.SwitchMode(EditorMode.FreeText);

        // EC01: Backspace immediately after c1 deletes entire cluster (with lyrics & ison)
        ecSession.MoveCaret(CaretPosition.AfterInline(pMixed.Id, new InlineId("inl_c1")));
        Assert.True(ecCtrl.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(2, ((FlowParagraph)ecSession.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);

        // EC05: Delete at end of TextRun followed by c2 deletes entire c2
        ecSession.MoveCaret(CaretPosition.InText(pMixed.Id, new InlineId("inl_t1"), 2));
        Assert.True(ecCtrl.HandleKeyDown(new EditorKeyEvent(EditorKey.Delete, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Single(((FlowParagraph)ecSession.CurrentSnapshot.Document.Blocks[0]).Inlines);

        // EC04: Backspace at start of pAfterPb preceded by PageBreakBlock deletes only PageBreakBlock
        ecSession.MoveCaret(CaretPosition.AtBlockStart(pAfterPb.Id));
        Assert.True(ecCtrl.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(2, ecSession.CurrentSnapshot.Document.Blocks.Length);
        Assert.Equal("Keep", Assert.IsType<TextRun>(Assert.Single(((FlowParagraph)ecSession.CurrentSnapshot.Document.Blocks[1]).Inlines)).Text);
    }

    [Fact]
    public void IME_dead_keys_never_reconstruct_from_KeyDown_and_AltGr_is_deferred()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));

        // Raw KeyDown for letters or space NEVER mutates document
        Assert.False(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None, "a")).Handled);
        Assert.False(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None, " ")).Handled);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

        // AltGr+B/I/U must defer, NOT trigger Bold/Italic/Underline
        foreach (var key in new[] { EditorKey.B, EditorKey.I, EditorKey.U })
        {
            var altGr = controller.HandleKeyDown(new EditorKeyEvent(key, EditorPhysicalKey.None, EditorKeyModifiers.Control | EditorKeyModifiers.Alt));
            Assert.Equal(EditorInputDispatchOutcome.DeferredAltGr, altGr.Outcome);
            Assert.False(altGr.Handled);
        }

        Assert.False(session.ActiveTextStyle.IsBold);
        Assert.False(session.ActiveTextStyle.IsItalic);
        Assert.False(session.ActiveTextStyle.IsUnderline);

        // Active IME preedit defers Enter, Shift+Enter, Space, Backspace, Delete
        controller.HandlePreedit("΄", 1);
        Assert.True(session.IsComposing);
        Assert.Equal(EditorInputDispatchOutcome.DeferredToIme,
            controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.DeferredToIme,
            controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Outcome);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

        // TextInput commits composed dead-key result and clears preedit
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("ά")).Handled);
        Assert.False(session.IsComposing);
        Assert.Equal("ά", Assert.IsType<TextRun>(Assert.Single(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines)).Text);
    }

    [Fact]
    public void SingleLineLayoutEngine_lays_out_SoftLineBreak_onto_next_visual_row_and_resolves_caret()
    {
        var engine = CreateLayoutEngine();
        var styles = DocumentStyles.CreateDefault();
        var paraId = new BlockId("blk_soft");
        var run1 = new TextRun(new InlineId("inl_1"), "First", DocumentStyles.BuiltinTextStyleId);
        var softBreak = new SoftLineBreak(new InlineId("inl_br"));
        var run2 = new TextRun(new InlineId("inl_2"), "Second", DocumentStyles.BuiltinTextStyleId);
        var para = new FlowParagraph(paraId, DocumentStyles.BuiltinParagraphStyleId, inlines: [run1, softBreak, run2]);

        var layoutResult = engine.LayoutParagraph(para, styles);
        Assert.True(layoutResult.IsSuccess);
        var layout = layoutResult.Value;

        Assert.Equal(3, layout.Fragments.Length);
        Assert.Equal(LineFragmentKind.TextRun, layout.Fragments[0].Kind);
        Assert.Equal(LineFragmentKind.SoftLineBreak, layout.Fragments[1].Kind);
        Assert.Equal(LineFragmentKind.TextRun, layout.Fragments[2].Kind);

        // Second row starts below first row at X = 0
        Assert.True(layout.Fragments[2].BoundsPt.Top > layout.Fragments[0].BoundsPt.Bottom);
        Assert.Equal(0.0, layout.Fragments[2].OriginPt.X, 3);

        var caretBeforeBreak = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.BeforeInline(paraId, softBreak.Id));
        var caretAfterBreak = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.AfterInline(paraId, softBreak.Id));
        Assert.True(caretAfterBreak.Top > caretBeforeBreak.Top);
        Assert.Equal(0.0, caretAfterBreak.Left, 3);

        // Clicking on row 2 hits run2
        var hitRow2 = LineHitTester.HitTest(
            layout,
            new PointPt(layout.Fragments[2].BoundsPt.Left + 5.0, layout.Fragments[2].BoundsPt.Top + 2.0),
            snapToNearest: true);
        Assert.NotNull(hitRow2);
        Assert.Equal(run2.Id, hitRow2.InlineId);
    }

    [Fact]
    public void MainViewModel_free_text_commands_mutate_only_through_EditorSession()
    {
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog));

        vm.NewDocumentCommand.Execute(null);
        vm.SwitchModeCommand.Execute(EditorMode.FreeText);

        Assert.True(vm.IsFreeTextMode);
        Assert.NotEmpty(vm.FreeTextStylePresets);
        Assert.NotEmpty(vm.FreeTextColorPresets);
        Assert.Equal("Paragraph 1 / 1", vm.ActiveParagraphStatusText);

        vm.ToggleBoldCommand.Execute(null);
        Assert.True(vm.IsActiveTextBold);
        Assert.Equal(0, vm.DocumentRevision); // pending style does not mutate before typing

        Assert.True(vm.ActiveInputController!.HandleTextInput(new EditorTextInputEvent("Title")).Handled);
        Assert.Equal(1, vm.DocumentRevision);

        vm.InsertSoftLineBreakCommand.Execute(null);
        Assert.Equal(2, vm.DocumentRevision);
        Assert.Equal("Paragraph 1 / 1", vm.ActiveParagraphStatusText);

        vm.InsertParagraphBreakCommand.Execute(null);
        Assert.Equal(3, vm.DocumentRevision);
        Assert.Equal("Paragraph 2 / 2", vm.ActiveParagraphStatusText);

        vm.ApplyFreeTextStyleCommand.Execute(FreeTextStyleModel.RubricStyleId);
        Assert.Equal("Rubric", vm.ActiveTextStyleName);
        Assert.Equal("#B3261E", vm.ActiveTextColorHex);
        Assert.True(vm.IsActiveTextItalic);

        vm.UndoCommand.Execute(null);
        Assert.Equal("Paragraph 1 / 1", vm.ActiveParagraphStatusText);
    }

    private static SingleLineLayoutEngine CreateLayoutEngine()
    {
        var profile = new NotationFontProfile(
            "1.0.0",
            FontProfileId.DefaultEzPsaltica,
            "1.0.0",
            "Test",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [new SubFontDescriptor("sub", "Test.ttf", "Test", SubFontRole.PrimaryNotation, 2048, CmapMode.SymbolPua)],
            new ProfileMetrics(22.0, 0.25, -0.35, 0.0),
            [new SignMapping(new SignId("neume.oligon"), new GlyphRef("sub", glyphId: 49), PlacementMode.Advance)]);

        var resolver = new StubFontResolver(profile);
        var shaper = new StubTextShaper();
        var composer = new ClusterComposer(resolver, new StubGlyphMetrics(), shaper);
        return new SingleLineLayoutEngine(resolver, shaper, composer);
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }

    private sealed class StubFontResolver(NotationFontProfile profile) : IFontResolver
    {
        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(profile.ProfileId, profile.DisplayName, profile.ProfileVersion, profile.CompositionStrategy, true)];

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Ok(GetAvailableMusicFontProfiles()[0]);

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
            => new(profileId, profile, false, NotationFallbackMode.None, profile.CompositionStrategy);

        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
            string fontFamily,
            double fontSizePt,
            bool isBold = false,
            bool isItalic = false,
            string? language = null)
        {
            var effective = new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0");
            var identity = new FontIdentity(fontFamily, "1.0", new string('a', 64), null, 2048, 1600, -400, false, false);
            return Result.Ok(new ResolvedTextFont(fontFamily, effective, identity, false));
        }
    }

    private sealed class StubGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
            => Result.Ok(new NotationGlyphMetrics((uint)(glyphRef.GlyphId ?? 1), 12.0, new RectPt(0, -10, 12, 8)));
    }

    private sealed class StubTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var width = text.Length * 7.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 7.0, 0, 0, new RectPt(i * 7.0, -8, 7.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
