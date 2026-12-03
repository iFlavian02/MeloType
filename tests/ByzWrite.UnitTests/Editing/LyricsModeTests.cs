using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class LyricsModeTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Doam_Space_ne_Space_empty_chain_commits_before_advance_and_supports_Undo_Redo()
    {
        var (doc, para, clusters) = CreateChantDocument(4);
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        session.MoveCaret(CaretPosition.AfterInline(para.Id, clusters[0].Id));
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F12, EditorPhysicalKey.F12, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.Lyrics, session.Mode);
        Assert.True(session.LyricsState.HasTargetCluster);
        Assert.Equal(clusters[0].Id, session.LyricsState.ClusterId);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);

        // Type "Doam" -> buffered in draft, not committed yet
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Doam")).Handled);
        Assert.Equal("Doam", session.LyricsState.DraftText);
        Assert.True(session.LyricsState.IsDirty);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.Null(GetCluster(session, 0).Lyrics);

        // Space -> applies SetLyrics("Doam") BEFORE advancing to cluster 2
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
        Assert.Equal("Doam", GetCluster(session, 0).Lyrics?.Text);
        Assert.Equal(clusters[1].Id, session.Caret.InlineId);
        Assert.Equal(clusters[1].Id, session.LyricsState.ClusterId);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);
        Assert.False(session.LyricsState.IsDirty);

        // Simulate stray OS WM_CHAR(' ') arriving right after KeyDown(Space): must NOT insert " " or advance again
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent(" ")).Handled);
        Assert.Equal(clusters[1].Id, session.LyricsState.ClusterId);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);

        // Type "ne" + Space -> commits "ne" on cluster 2 and advances to cluster 3
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("ne")).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new DocumentRevision(2), session.DocumentRevision);
        Assert.Equal("ne", GetCluster(session, 1).Lyrics?.Text);
        Assert.Equal(clusters[2].Id, session.Caret.InlineId);
        Assert.Equal(clusters[2].Id, session.LyricsState.ClusterId);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);

        // EC10: Space on empty cluster 3 -> NO " " written, NO Undo entry, NO revision bump, advances to cluster 4
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Null(GetCluster(session, 2).Lyrics);
        Assert.Equal(new DocumentRevision(2), session.DocumentRevision);
        Assert.Equal(clusters[3].Id, session.Caret.InlineId);
        Assert.Equal(clusters[3].Id, session.LyricsState.ClusterId);

        // Document stays 100% valid
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));

        // Undo #1 reverts "ne" on cluster 2 while preserving "Doam" on cluster 1
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Z, EditorPhysicalKey.KeyZ, EditorKeyModifiers.Control)).Handled);
        Assert.Equal("Doam", GetCluster(session, 0).Lyrics?.Text);
        Assert.Null(GetCluster(session, 1).Lyrics);
        Assert.Null(GetCluster(session, 2).Lyrics);
        Assert.Equal(clusters[1].Id, session.LyricsState.ClusterId);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);

        // Undo #2 reverts "Doam" on cluster 1
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Z, EditorPhysicalKey.KeyZ, EditorKeyModifiers.Control)).Handled);
        Assert.Null(GetCluster(session, 0).Lyrics);
        Assert.Equal(clusters[0].Id, session.LyricsState.ClusterId);
        Assert.False(session.CanUndo);

        // Redo #1 and #2 restore "Doam" and "ne"
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Y, EditorPhysicalKey.KeyY, EditorKeyModifiers.Control)).Handled);
        Assert.Equal("Doam", GetCluster(session, 0).Lyrics?.Text);
        Assert.Equal("Doam", session.LyricsState.DraftText);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Y, EditorPhysicalKey.KeyY, EditorKeyModifiers.Control)).Handled);
        Assert.Equal("ne", GetCluster(session, 1).Lyrics?.Text);
        Assert.Equal("ne", session.LyricsState.DraftText);
    }

    [Fact]
    public void EC10_Space_skips_TextRun_SoftLineBreak_and_Martyria_and_clearing_existing_syllable_sets_null()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.ison"));
        var text = new TextRun(new InlineId("inl_txt"), "rubric", DocumentStyles.BuiltinTextStyleId);
        var br = new SoftLineBreak(new InlineId("inl_br"));
        var martyria = new MartyriaNode(
            new InlineId("inl_m"),
            sec,
            new SignId("martyria.pa_note"),
            new SignId("martyria.pa_sign"),
            PitchDescriptor.Pa,
            MartyriaRole.Verification,
            doc.Styles.DefaultMusicStyleId);
        var c2 = new NeumeCluster(
            new InlineId("inl_c2"),
            sec,
            new SignId("neume.oligon"),
            lyrics: new LyricsAttachment("Κύ", language: "el"));
        var c3 = new NeumeCluster(new InlineId("inl_c3"), sec, new SignId("neume.petaste"));

        doc = doc with { Blocks = [para with { Inlines = [c1, text, br, martyria, c2, c3] }] };

        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        session.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
        session.SwitchMode(EditorMode.Lyrics);

        // Space on empty c1 skips text, soft break, martyria -> lands on c2 without mutating doc
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(c2.Id, session.Caret.InlineId);
        Assert.Equal("Κύ", session.LyricsState.DraftText);
        Assert.False(session.LyricsState.IsDirty);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);

        // Space on unmodified c2 -> no Undo entry, moves to c3
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(c3.Id, session.Caret.InlineId);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);

        // Shift+Tab moves back to c2; clearing "Κύ" with Backspace and pressing Space commits null (not " ")
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Tab, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Handled);
        Assert.Equal(c2.Id, session.Caret.InlineId);
        Assert.Equal("Κύ", session.LyricsState.DraftText);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);
        Assert.True(session.LyricsState.IsDirty);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
        Assert.True(session.CanUndo);
        Assert.Equal(c3.Id, session.Caret.InlineId);

        var updatedC2 = (NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4];
        Assert.Null(updatedC2.Lyrics);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));

        // Undo restores original LyricsAttachment including language="el"
        Assert.True(session.Undo().IsSuccess);
        var restoredC2 = (NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4];
        Assert.Equal("Κύ", restoredC2.Lyrics?.Text);
        Assert.Equal("el", restoredC2.Lyrics?.Language);
    }

    [Fact]
    public void EC11_Space_during_IME_composition_is_consumed_by_IME_and_does_not_confirm_or_advance()
    {
        var (doc, para, clusters) = CreateChantDocument(2);
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        session.MoveCaret(CaretPosition.AfterInline(para.Id, clusters[0].Id));
        session.SwitchMode(EditorMode.Lyrics);

        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Κ")).Handled);
        controller.HandlePreedit("΄", 1);
        Assert.True(session.IsComposing);

        // Space, Enter, Backspace, Delete, Left, Right must all defer to IME
        foreach (var key in new[] { EditorKey.Space, EditorKey.Enter, EditorKey.Backspace, EditorKey.Delete, EditorKey.Left, EditorKey.Right })
        {
            var res = controller.HandleKeyDown(new EditorKeyEvent(key, EditorPhysicalKey.None, EditorKeyModifiers.None));
            Assert.False(res.Handled);
            Assert.Equal(EditorInputDispatchOutcome.DeferredToIme, res.Outcome);
        }

        // Still on cluster 0, nothing committed, preedit intact
        Assert.Equal(clusters[0].Id, session.Caret.InlineId);
        Assert.Equal("Κ", session.LyricsState.DraftText);
        Assert.Null(GetCluster(session, 0).Lyrics);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.True(session.IsComposing);

        // IME commits composed accented vowel -> clears preedit, appends to draft
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("ύ")).Handled);
        Assert.False(session.IsComposing);
        Assert.Equal("Κύ", session.LyricsState.DraftText);

        // Now Space commits "Κύ" and advances to cluster 1
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("Κύ", GetCluster(session, 0).Lyrics?.Text);
        Assert.Equal(clusters[1].Id, session.Caret.InlineId);
    }

    [Fact]
    public void EC12_Space_on_last_cluster_commits_keeps_focus_shows_indicator_and_never_crosses_section()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var secA = doc.MusicSections[0];
        var secB = new MusicSection(new MusicSectionId("sec_b"), "Chant B", PitchDescriptor.Ni, ScaleProfileRef.DiatonicDefault);

        var a1 = new NeumeCluster(new InlineId("inl_a1"), secA.Id, new SignId("neume.ison"));
        var a2 = new NeumeCluster(new InlineId("inl_a2"), secA.Id, new SignId("neume.oligon"));
        var b1 = new NeumeCluster(new InlineId("inl_b1"), secB.Id, new SignId("neume.petaste"));

        doc = doc with
        {
            MusicSections = [secA, secB],
            Blocks = [para with { Inlines = [a1, a2, b1] }],
        };

        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        session.MoveCaret(CaretPosition.AfterInline(para.Id, a2.Id));
        session.SwitchMode(EditorMode.Lyrics);

        // 1. Empty Space on last cluster of secA: stays on a2, shows indicator, no Undo/mutation, never jumps to b1
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(a2.Id, session.Caret.InlineId);
        Assert.Equal(a2.Id, session.LyricsState.ClusterId);
        Assert.True(session.IsEndOfSectionIndicatorVisible);
        Assert.True(session.LyricsState.IsEndOfSectionIndicatorVisible);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);
        Assert.Equal(3, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);

        // 2. Modified Space on last cluster of secA: commits "min", stays on a2, shows indicator, never jumps to b1
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("min")).Handled);
        Assert.False(session.IsEndOfSectionIndicatorVisible);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
        Assert.Equal(a2.Id, session.Caret.InlineId);
        Assert.Equal(a2.Id, session.LyricsState.ClusterId);
        Assert.True(session.IsEndOfSectionIndicatorVisible);
        Assert.True(session.LyricsState.IsEndOfSectionIndicatorVisible);

        var inlines = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines;
        Assert.Equal(3, inlines.Length);
        Assert.Equal("min", ((NeumeCluster)inlines[1]).Lyrics?.Text);
        Assert.Null(((NeumeCluster)inlines[2]).Lyrics);
    }

    [Fact]
    public void Romanian_and_polytonic_Greek_diacritics_are_grapheme_safe_and_Backspace_never_deletes_cluster()
    {
        var (doc, para, clusters) = CreateChantDocument(2);
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        session.MoveCaret(CaretPosition.AfterInline(para.Id, clusters[0].Id));
        session.SwitchMode(EditorMode.Lyrics);

        // Backspace on empty field must NOT delete the NeumeCluster
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(2, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

        // Insert decomposed polytonic Greek "α\u0313\u0301" (1 grapheme, 3 UTF-16 chars) + Romanian "șț" (2 graphemes)
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("α\u0313\u0301șț")).Handled);
        Assert.Equal(3, session.LyricsState.CaretGraphemeOffset);

        // IME surrounding text converts grapheme offset to exact UTF-16 offset
        var surrounding = session.GetSurroundingTextForIme(out var utf16Offset);
        Assert.Equal("α\u0313\u0301șț", surrounding);
        Assert.Equal("α\u0313\u0301șț".Length, utf16Offset);

        // Move Home, Right 1 grapheme -> lands right after "α\u0313\u0301" (UTF-16 index 3)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Home, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(1, session.LyricsState.CaretGraphemeOffset);
        _ = session.GetSurroundingTextForIme(out var midUtf16);
        Assert.Equal(3, midUtf16);

        // Backspace removes entire decomposed grapheme "α\u0313\u0301" atomically
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("șț", session.LyricsState.DraftText);
        Assert.Equal(0, session.LyricsState.CaretGraphemeOffset);

        // Delete removes "ș" forward
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Delete, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("ț", session.LyricsState.DraftText);

        // Shift+Right selects "ț", typing "ăâî" replaces selection atomically
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Handled);
        Assert.True(session.LyricsState.HasSelection);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("ăâî")).Handled);
        Assert.Equal("ăâî", session.LyricsState.DraftText);

        // Enter commits without splitting paragraph or advancing
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Single(session.CurrentSnapshot.Document.Blocks);
        Assert.Equal("ăâî", GetCluster(session, 0).Lyrics?.Text);
        Assert.Equal(clusters[0].Id, session.Caret.InlineId);

        // Typing + Escape discards draft without mutating document or creating Undo entry
        var revBeforeDraft = session.DocumentRevision;
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("!")).Handled);
        Assert.Equal("ăâî!", session.LyricsState.DraftText);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Escape, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("ăâî", session.LyricsState.DraftText);
        Assert.False(session.LyricsState.IsDirty);
        Assert.Equal(revBeforeDraft, session.DocumentRevision);
    }

    [Fact]
    public void Activating_LyricsMode_on_text_targets_nearest_following_cluster_and_empty_doc_prompts_safely()
    {
        // 1. Text followed by clusters -> anchors to nearest following cluster without mutating caret on F12
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;
        var run = new TextRun(new InlineId("inl_intro"), "Intro", DocumentStyles.BuiltinTextStyleId);
        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.ison"));
        var c2 = new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.oligon"));
        doc = doc with { Blocks = [para with { Inlines = [run, c1, c2] }] };

        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);
        var textCaret = CaretPosition.InText(para.Id, run.Id, 2);
        session.MoveCaret(textCaret);

        session.SwitchMode(EditorMode.Lyrics);
        Assert.Equal(textCaret, session.Caret);
        Assert.True(session.LyricsState.HasTargetCluster);
        Assert.Equal(c1.Id, session.LyricsState.ClusterId);

        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Doam")).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal("Doam", ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[1]).Lyrics?.Text);
        Assert.Equal(c2.Id, session.Caret.InlineId);

        // 2. Empty document (no clusters) -> NeedsClusterSelection, never mutates document
        using var emptySession = new EditorSession(BookDocument.CreateEmpty(), Catalog);
        var emptyController = new EditorInputController(emptySession, isMacOs: false);
        emptySession.SwitchMode(EditorMode.Lyrics);

        Assert.False(emptySession.LyricsState.HasTargetCluster);
        Assert.True(emptySession.LyricsState.NeedsClusterSelection);

        var typeRes = emptyController.HandleTextInput(new EditorTextInputEvent("a"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, typeRes.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, typeRes.Diagnostic?.Code);

        var spaceRes = emptySession.CommitAndAdvanceLyrics();
        Assert.True(spaceRes.IsSuccess);
        Assert.Equal(LyricsNavigationOutcome.NoClusterInSection, spaceRes.Value.Navigation.Outcome);
        Assert.Equal(new DocumentRevision(0), emptySession.DocumentRevision);
        Assert.False(emptySession.CanUndo);
    }

    [Fact]
    public void MultiParagraph_same_section_navigation_and_EC14_Undo_cancels_active_layout()
    {
        var doc = BookDocument.CreateEmpty();
        var sec = doc.MusicSections[0].Id;
        var p1 = new FlowParagraph(
            new BlockId("blk_p1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.ison"))]);
        var p2 = new FlowParagraph(
            new BlockId("blk_p2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.oligon"))]);
        doc = doc with { Blocks = [p1, p2] };

        using var session = new EditorSession(doc, Catalog);
        session.MoveCaret(CaretPosition.AfterInline(p1.Id, new InlineId("inl_c1")));
        session.SwitchMode(EditorMode.Lyrics);

        Assert.True(session.InsertLyricsText("A").IsSuccess);
        var adv = session.CommitAndAdvanceLyrics();
        Assert.True(adv.IsSuccess);
        Assert.True(adv.Value.CommittedToDocument);
        Assert.Equal(LyricsNavigationOutcome.Moved, adv.Value.Navigation.Outcome);
        Assert.Equal(p2.Id, session.Caret.BlockId);
        Assert.Equal(new InlineId("inl_c2"), session.LyricsState.ClusterId);

        // EC14: Undo while async layout job is active cancels token and resyncs LyricsState
        var (rev, token) = session.BeginLayoutJob();
        Assert.False(token.IsCancellationRequested);

        Assert.True(session.Undo().IsSuccess);
        Assert.True(token.IsCancellationRequested);
        Assert.False(session.IsLayoutRevisionCurrent(rev));
        Assert.Equal(p1.Id, session.Caret.BlockId);
        Assert.Equal(new InlineId("inl_c1"), session.LyricsState.ClusterId);
        Assert.Equal(string.Empty, session.LyricsState.DraftText);
    }

    [Fact]
    public void LyricsAnchorResolver_anchors_below_NeumeCluster_and_MainViewModel_uses_EditorSession()
    {
        var clusterId = new InlineId("inl_c1");
        var blockId = new BlockId("blk_1");
        var coreBounds = new RectPt(20.0, 10.0, 18.0, 14.0);
        var fragment = new LineFragment(
            LineFragmentKind.NeumeCluster,
            blockId,
            clusterId,
            new PointPt(20.0, 18.0),
            coreBounds,
            coreBounds,
            18.0,
            baseSignId: new SignId("neume.oligon"));
        var layout = new SingleLineLayoutResult(
            new LineLayout(0, new RectPt(0, 0, 80, 40), 18.0, []),
            [fragment],
            new HitTestIndex([]));

        var fieldRect = LyricsAnchorResolver.ResolveLyricsFieldRectPt(layout, clusterId);
        Assert.NotNull(fieldRect);
        Assert.True(fieldRect.Value.Top > coreBounds.Bottom);
        var clusterCenterX = (coreBounds.Left + coreBounds.Right) * 0.5;
        var fieldCenterX = (fieldRect.Value.Left + fieldRect.Value.Right) * 0.5;
        Assert.Equal(clusterCenterX, fieldCenterX, 5);
        Assert.Null(LyricsAnchorResolver.ResolveLyricsFieldRectPt(layout, new InlineId("inl_missing")));

        // ViewModel commands route strictly through EditorSession
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog));

        vm.NewDocumentCommand.Execute(null);
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.ison"));
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.oligon"));
        vm.SwitchModeCommand.Execute(EditorMode.Lyrics);

        Assert.True(vm.IsLyricsMode);
        Assert.True(vm.HasLyricsTarget);
        Assert.False(vm.IsLyricsEndOfSectionVisible);

        Assert.True(vm.ActiveSession!.InsertLyricsText("Doam").IsSuccess);
        Assert.Equal("Doam", vm.LyricsDraftText);

        vm.AdvanceLyricsCommand.Execute(null);
        Assert.True(vm.IsLyricsEndOfSectionVisible);
        Assert.Equal(3, vm.DocumentRevision);

        vm.ClearLyricsCommand.Execute(null);
        Assert.Equal(4, vm.DocumentRevision);
        Assert.Equal(string.Empty, vm.LyricsDraftText);
    }

    private static (BookDocument Document, FlowParagraph Paragraph, NeumeCluster[] Clusters) CreateChantDocument(int clusterCount)
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        SignId[] signs =
        [
            new("neume.ison"),
            new("neume.oligon"),
            new("neume.petaste"),
            new("neume.apostrophos"),
        ];

        var clusters = new NeumeCluster[clusterCount];
        for (var i = 0; i < clusterCount; i++)
        {
            clusters[i] = new NeumeCluster(new InlineId($"inl_c{i + 1}"), sec, signs[i % signs.Length]);
        }

        var updatedPara = para with { Inlines = [.. clusters] };
        var updatedDoc = doc with { Blocks = [updatedPara] };
        return (updatedDoc, updatedPara, clusters);
    }

    private static NeumeCluster GetCluster(EditorSession session, int index)
        => (NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[index];

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }
}
