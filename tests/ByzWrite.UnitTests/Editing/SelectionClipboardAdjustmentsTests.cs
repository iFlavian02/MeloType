using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class SelectionClipboardAdjustmentsTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void EC06_Mixed_selection_spanning_PageBreak_and_Decoration_cut_and_delete_are_atomic_and_undoable()
    {
        var doc = MixedDocumentFixture.Create();
        var sec1 = doc.MusicSections[0].Id;
        var p1 = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var p1Cluster = p1.Inlines.OfType<NeumeCluster>().First();
        var p2 = new FlowParagraph(
            new BlockId("blk_p2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_p2_c"), sec1, new SignId("neume.ison"), lyrics: new LyricsAttachment("Pa")),
                new TextRun(new InlineId("inl_p2_t"), "End", DocumentStyles.BuiltinTextStyleId),
            ]);

        var docWithBreaks = doc with
        {
            Blocks =
            [
                p1,
                new PageBreakBlock(new BlockId("blk_pb")),
                new DecorationBlock(new BlockId("blk_dec"), doc.Assets[0].Id, 40, 20),
                p2,
            ],
        };

        using var session = new EditorSession(docWithBreaks, Catalog);
        var clipboard = new InMemoryClipboard();

        session.SetSelection(new DocumentSelection(
            CaretPosition.AfterInline(p1.Id, p1Cluster.Id),
            CaretPosition.BeforeInline(p2.Id, p2.Inlines[1].Id)));

        var cutRes = session.Cut(clipboard);
        Assert.True(cutRes.IsSuccess, cutRes.IsFailure ? cutRes.Error.Message : string.Empty);
        Assert.NotNull(clipboard.CurrentPayload?.SemanticFragment);
        Assert.Single(session.CurrentSnapshot.Document.Blocks);
        Assert.Equal(1, session.History.UndoCount);

        var mergedPara = Assert.IsType<FlowParagraph>(session.CurrentSnapshot.Document.Blocks[0]);
        Assert.Equal(2, mergedPara.Inlines.Length);
        Assert.Equal(p1Cluster.Id, mergedPara.Inlines[0].Id);
        Assert.Equal("End", Assert.IsType<TextRun>(mergedPara.Inlines[1]).Text);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));

        Assert.True(session.Undo().IsSuccess);
        Assert.Equal(4, session.CurrentSnapshot.Document.Blocks.Length);
    }

    [Fact]
    public void EC07_Mixed_selection_crossing_two_MusicSections_preserves_remaining_and_removes_emptied_section()
    {
        var doc = MixedDocumentFixture.Create();
        var secA = doc.MusicSections[0].Id;
        var secB = doc.MusicSections[1].Id;
        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var sec2Para = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_sec2"));
        var lastInMixed = mixedPara.Inlines[^1];
        var sec2Cluster = sec2Para.Inlines.OfType<NeumeCluster>().Single();

        using var session = new EditorSession(doc, Catalog);
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(mixedPara.Id, lastInMixed.Id),
            CaretPosition.AfterInline(sec2Para.Id, sec2Cluster.Id)));

        var delRes = session.DeleteBackward();
        Assert.True(delRes.IsSuccess, delRes.IsFailure ? delRes.Error.Message : string.Empty);

        var updatedDoc = session.CurrentSnapshot.Document;
        Assert.Single(updatedDoc.MusicSections);
        Assert.Equal(secA, updatedDoc.MusicSections[0].Id);
        Assert.DoesNotContain(updatedDoc.MusicSections, s => s.Id == secB);
        Assert.Empty(DocumentValidator.Validate(updatedDoc, Catalog));
    }

    [Fact]
    public void EC08_EC09_Copy_and_paste_preserves_lyrics_ison_components_overrides_styles_and_assets_and_remaps_section()
    {
        var sourceDoc = MixedDocumentFixture.Create();
        var sourcePara = sourceDoc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var customTextStyle = new TextStyle(
            new StyleId("text.custom_rubric"),
            "Custom Rubric",
            "Times New Roman",
            14.0,
            isItalic: true,
            colorHex: "#B3261E");
        var customRun = new TextRun(new InlineId("inl_custom_run"), "Slavă", customTextStyle.Id);
        var sourceCluster = (NeumeCluster)sourcePara.Inlines[0];

        sourceDoc = sourceDoc with
        {
            Styles = sourceDoc.Styles with
            {
                TextStyles = sourceDoc.Styles.TextStyles.Add(customTextStyle),
            },
            Blocks = sourceDoc.Blocks.Select(b => b.Id == sourcePara.Id
                ? sourcePara with { Inlines = [sourceCluster, customRun] }
                : b).ToImmutableArray(),
        };

        var clipboard = new InMemoryClipboard();
        using (var sourceSession = new EditorSession(sourceDoc, Catalog))
        {
            sourceSession.SetSelection(new DocumentSelection(
                CaretPosition.BeforeInline(sourcePara.Id, sourceCluster.Id),
                CaretPosition.AfterInline(sourcePara.Id, customRun.Id)));
            Assert.True(sourceSession.Copy(clipboard).IsSuccess);
        }

        // Target document with a DIFFERENT MusicSectionId and no customTextStyle
        var targetDoc = BookDocument.CreateEmpty();
        var targetSecId = targetDoc.MusicSections[0].Id;
        var targetPara = (FlowParagraph)targetDoc.Blocks[0];
        var targetText = new TextRun(new InlineId("inl_target_txt"), "AlphaOmega", DocumentStyles.BuiltinTextStyleId);
        targetDoc = targetDoc with { Blocks = [targetPara with { Inlines = [targetText] }] };

        using var targetSession = new EditorSession(targetDoc, Catalog);
        targetSession.MoveCaret(CaretPosition.InText(targetPara.Id, targetText.Id, 5));

        var pasteRes = targetSession.Paste(clipboard);
        Assert.True(pasteRes.IsSuccess, pasteRes.IsFailure ? pasteRes.Error.Message : string.Empty);

        var updatedDoc = targetSession.CurrentSnapshot.Document;
        Assert.Contains(updatedDoc.Styles.TextStyles, s => s.Id == customTextStyle.Id);

        var updatedPara = Assert.IsType<FlowParagraph>(updatedDoc.Blocks[0]);
        Assert.Equal(4, updatedPara.Inlines.Length);
        Assert.Equal("Alpha", Assert.IsType<TextRun>(updatedPara.Inlines[0]).Text);
        var pastedCluster = Assert.IsType<NeumeCluster>(updatedPara.Inlines[1]);
        Assert.Equal(targetSecId, pastedCluster.MusicSectionId);
        Assert.Equal(sourceCluster.Lyrics?.Text, pastedCluster.Lyrics?.Text);
        Assert.Equal(sourceCluster.IsonChange?.Pitch, pastedCluster.IsonChange?.Pitch);
        Assert.Equal(sourceCluster.VisualOverrides.LyricsOffsetEm, pastedCluster.VisualOverrides.LyricsOffsetEm);
        Assert.Equal(sourceCluster.Components.Length, pastedCluster.Components.Length);
        Assert.NotEqual(sourceCluster.Id, pastedCluster.Id);

        var pastedRun = Assert.IsType<TextRun>(updatedPara.Inlines[2]);
        Assert.Equal("Slavă", pastedRun.Text);
        Assert.Equal(customTextStyle.Id, pastedRun.TextStyleId);
        Assert.Equal("Omega", Assert.IsType<TextRun>(updatedPara.Inlines[3]).Text);
        Assert.Empty(DocumentValidator.Validate(updatedDoc, Catalog));
    }

    [Fact]
    public void Paste_replacing_non_collapsed_mixed_selection_succeeds_in_single_undo_step()
    {
        var doc = BookDocument.CreateEmpty();
        var sec = doc.MusicSections[0].Id;
        var para = (FlowParagraph)doc.Blocks[0];
        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Doam"));
        var t1 = new TextRun(new InlineId("inl_t1"), "AlphaBeta", DocumentStyles.BuiltinTextStyleId);
        var c2 = new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.ison"), lyrics: new LyricsAttachment("ne"));
        doc = doc with { Blocks = [para with { Inlines = [c1, t1, c2] }] };

        using var session = new EditorSession(doc, Catalog);
        var clipboard = new InMemoryClipboard();

        // Copy c1
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(para.Id, c1.Id),
            CaretPosition.AfterInline(para.Id, c1.Id)));
        Assert.True(session.Copy(clipboard).IsSuccess);

        // Select mixed range from middle of t1 ("Beta") + c2 and paste over it
        session.SetSelection(new DocumentSelection(
            CaretPosition.InText(para.Id, t1.Id, 4),
            CaretPosition.AfterInline(para.Id, c2.Id)));

        var pasteRes = session.Paste(clipboard);
        Assert.True(pasteRes.IsSuccess, pasteRes.IsFailure ? pasteRes.Error.Message : string.Empty);

        var updatedPara = Assert.IsType<FlowParagraph>(session.CurrentSnapshot.Document.Blocks[0]);
        Assert.Equal(3, updatedPara.Inlines.Length);
        Assert.Equal("Alph", Assert.IsType<TextRun>(updatedPara.Inlines[1]).Text);
        Assert.Equal(new SignId("neume.oligon"), Assert.IsType<NeumeCluster>(updatedPara.Inlines[2]).BaseSignId);
        Assert.Equal(1, session.History.UndoCount);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));

        Assert.True(session.Undo().IsSuccess);
        var restoredPara = Assert.IsType<FlowParagraph>(session.CurrentSnapshot.Document.Blocks[0]);
        Assert.Equal(3, restoredPara.Inlines.Length);
        Assert.Equal("AlphaBeta", Assert.IsType<TextRun>(restoredPara.Inlines[1]).Text);
        Assert.Equal(c2.Id, restoredPara.Inlines[2].Id);
    }

    [Fact]
    public void EC16_Visual_drag_100_updates_then_Escape_reverts_preview_with_zero_undo_entries()
    {
        var (doc, blockId, cluster, compId) = CreateClusterWithComponentAndIson();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session);
        session.MoveCaret(CaretPosition.AfterInline(blockId, cluster.Id));

        var target = new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.Component, compId);
        Assert.True(session.BeginVisualDrag(target, 24.0).IsSuccess);

        for (var i = 1; i <= 100; i++)
        {
            var update = session.UpdateVisualDragDeltaPt(i * 0.12, -i * 0.08);
            Assert.True(update.IsSuccess);
        }

        Assert.True(session.IsDraggingVisualAdjustment);
        Assert.Equal(100, session.ActiveVisualDrag!.UpdateCount);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.Equal(0, session.History.UndoCount);

        var previewCluster = ((FlowParagraph)session.PreviewDocument.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.NotEqual(OffsetEm.Zero, previewCluster.VisualOverrides.ComponentOverrides.Single().OffsetEm);

        // Escape cancels cleanly without creating any Undo entry
        var escResult = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Escape, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.True(escResult.Handled);
        Assert.False(session.IsDraggingVisualAdjustment);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.Equal(0, session.History.UndoCount);
        Assert.Equal(session.CurrentSnapshot.Document, session.PreviewDocument);
    }

    [Fact]
    public void EC16_Visual_drag_100_updates_then_commit_compresses_to_single_undo_preserves_pitch_and_scales_with_font_size()
    {
        var (doc, blockId, cluster, compId) = CreateClusterWithComponentAndIson();
        using var session = new EditorSession(doc, Catalog);
        session.MoveCaret(CaretPosition.AfterInline(blockId, cluster.Id));

        var target = new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.Component, compId);
        Assert.True(session.BeginVisualDrag(target, 24.0).IsSuccess);

        for (var i = 1; i <= 100; i++)
        {
            Assert.True(session.UpdateVisualDragDeltaPt(i * 0.12, -i * 0.06).IsSuccess);
        }

        var commitRes = session.CommitVisualDrag();
        Assert.True(commitRes.IsSuccess);
        Assert.NotNull(commitRes.Value);
        Assert.False(commitRes.Value!.ChangeSet.Flags.HasFlag(ChangeFlags.Semantic));
        Assert.True(commitRes.Value.ChangeSet.Flags.HasFlag(ChangeFlags.Layout));
        Assert.Equal(1, session.History.UndoCount);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);

        var updatedCluster = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.Equal(cluster.BaseSignId, updatedCluster.BaseSignId);
        Assert.Equal(cluster.IsonChange, updatedCluster.IsonChange);
        Assert.Equal(0.5, updatedCluster.VisualOverrides.ComponentOverrides.Single().OffsetEm.X, 4);
        Assert.Equal(0.25, updatedCluster.VisualOverrides.ComponentOverrides.Single().OffsetEm.Y, 4);

        // Scaling check: 24pt vs 48pt scales component position by 2x
        var profile = CreateTestProfile();
        var composer = new ClusterComposer(new FakeFontResolver(profile), new FakeGlyphMetrics(), new FakeTextShaper());
        var style24 = new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "24pt", profile.ProfileId, 24.0);
        var style48 = new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "48pt", profile.ProfileId, 48.0);

        var c24 = composer.Compose(updatedCluster, style24).Value;
        var c48 = composer.Compose(updatedCluster, style48).Value;
        var base24 = composer.Compose(cluster, style24).Value;
        var compDelta24 = c24.NotationParts.Single(p => p.Kind == ClusterPartKind.Component).PositionPt.X
            - base24.NotationParts.Single(p => p.Kind == ClusterPartKind.Component).PositionPt.X;
        var base48 = composer.Compose(cluster, style48).Value;
        var compDelta48 = c48.NotationParts.Single(p => p.Kind == ClusterPartKind.Component).PositionPt.X
            - base48.NotationParts.Single(p => p.Kind == ClusterPartKind.Component).PositionPt.X;
        Assert.Equal(12.0, compDelta24, 3);
        Assert.Equal(24.0, compDelta48, 3);

        // Single Undo restores VisualOverrides.None
        Assert.True(session.Undo().IsSuccess);
        var undoneCluster = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.Equal(VisualOverrides.None, undoneCluster.VisualOverrides);
    }

    [Fact]
    public void Visual_drag_on_ison_100_updates_escape_and_commit_never_changes_ison_pitch_and_does_not_shift_neighbors()
    {
        var doc = BookDocument.CreateEmpty();
        var sec = doc.MusicSections[0].Id;
        var para = (FlowParagraph)doc.Blocks[0];
        var c1 = new NeumeCluster(
            new InlineId("inl_c1"),
            sec,
            new SignId("neume.oligon"),
            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")));
        var c2 = new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.apostrophos"));
        doc = doc with { Blocks = [para with { Inlines = [c1, c2] }] };

        var profile = CreateTestProfile();
        var engine = new SingleLineLayoutEngine(new FakeFontResolver(profile), new FakeTextShaper(), new ClusterComposer(new FakeFontResolver(profile), new FakeGlyphMetrics(), new FakeTextShaper()));
        var populatedPara = (FlowParagraph)doc.Blocks[0];
        var baselineLayout = engine.LayoutParagraph(populatedPara, doc.Styles).Value;
        var neighborLeftBefore = baselineLayout.Fragments[1].OriginPt.X;

        using var session = new EditorSession(doc, Catalog);
        session.MoveCaret(CaretPosition.AfterInline(para.Id, c1.Id));
        var target = new VisualAdjustmentTarget(para.Id, c1.Id, VisualAdjustmentTargetKind.Ison);

        Assert.True(session.BeginVisualDrag(target, 24.0).IsSuccess);
        for (var i = 1; i <= 100; i++)
        {
            Assert.True(session.UpdateVisualDragDeltaPt(i * 0.3, -i * 0.1).IsSuccess);
        }

        Assert.True(session.CommitVisualDrag().IsSuccess);
        Assert.Equal(1, session.History.UndoCount);

        var updatedPara = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var updatedC1 = Assert.IsType<NeumeCluster>(updatedPara.Inlines[0]);
        Assert.Equal(PitchDescriptor.Pa, updatedC1.IsonChange?.Pitch);
        Assert.Equal(new SignId("ison.pa"), updatedC1.IsonChange?.SignId);
        Assert.NotEqual(OffsetEm.Zero, updatedC1.VisualOverrides.IsonOffsetEm);

        // Neighbor cluster horizontal position is unchanged by manual ison X offset
        var afterLayout = engine.LayoutParagraph(updatedPara, doc.Styles).Value;
        Assert.Equal(neighborLeftBefore, afterLayout.Fragments[1].OriginPt.X, 4);
    }

    [Fact]
    public void Manual_overlap_emits_warning_without_reverting_user_override()
    {
        var profile = CreateTestProfile();
        var composer = new ClusterComposer(new FakeFontResolver(profile), new FakeGlyphMetrics(), new FakeTextShaper());
        var style = new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Default", profile.ProfileId, 20.0);

        var compId = new ComponentId("cmp_overlap");
        var cluster = new NeumeCluster(
            new InlineId("inl_overlap"),
            new MusicSectionId("sec_1"),
            new SignId("neume.oligon"),
            [new SignComponent(compId, new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            visualOverrides: new VisualOverrides(
                componentOverrides: [new ComponentVisualOverride(compId, new OffsetEm(-0.5, 0.0))]));

        var composed = composer.Compose(cluster, style);
        Assert.True(composed.IsSuccess);
        Assert.Contains(composed.Value.Diagnostics, d => d.Code == DiagnosticCodes.LayoutManualOverlap);
        var compPart = composed.Value.NotationParts.Single(p => p.Kind == ClusterPartKind.Component);
        // User's manual X offset (-0.5 * 20 = -10pt from baseEndX 12pt -> 2pt) was preserved, not reverted
        Assert.Equal(2.0, compPart.PositionPt.X, 3);
    }

    [Fact]
    public void ResetPosition_resets_selected_target_or_cluster_in_single_undo_and_noops_when_default()
    {
        var (doc, blockId, cluster, compId) = CreateClusterWithComponentAndIson();
        var adjustedCluster = cluster with
        {
            VisualOverrides = new VisualOverrides(
                baseOffsetEm: new OffsetEm(0.1, 0.1),
                isonOffsetEm: new OffsetEm(0.2, -0.1),
                componentOverrides: [new ComponentVisualOverride(compId, new OffsetEm(0.3, 0.2), "#00AA00")]),
        };
        var para = (FlowParagraph)doc.Blocks[0];
        doc = doc with { Blocks = [para with { Inlines = [adjustedCluster] }] };

        using var session = new EditorSession(doc, Catalog);
        session.MoveCaret(CaretPosition.AfterInline(blockId, cluster.Id));
        var compTarget = new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.Component, compId);
        session.SelectVisualTarget(compTarget);

        // Reset only selected component target (preserving ColorHexOverride and other offsets)
        var reset1 = session.ResetPosition();
        Assert.True(reset1.IsSuccess);
        Assert.NotNull(reset1.Value);
        Assert.Equal(1, session.History.UndoCount);

        var afterCompReset = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.Equal(OffsetEm.Zero, afterCompReset.VisualOverrides.ComponentOverrides.Single().OffsetEm);
        Assert.Equal("#00AA00", afterCompReset.VisualOverrides.ComponentOverrides.Single().ColorHexOverride);
        Assert.Equal(new OffsetEm(0.2, -0.1), afterCompReset.VisualOverrides.IsonOffsetEm);

        // Reset all cluster positions
        var resetAll = session.ResetAllClusterPositions();
        Assert.True(resetAll.IsSuccess);
        Assert.NotNull(resetAll.Value);
        Assert.Equal(2, session.History.UndoCount);

        var afterAllReset = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.Equal(OffsetEm.Zero, afterAllReset.VisualOverrides.BaseOffsetEm);
        Assert.Equal(OffsetEm.Zero, afterAllReset.VisualOverrides.IsonOffsetEm);

        // Calling ResetPosition again when already default is a clean no-op without adding Undo
        var resetNoop = session.ResetPosition();
        Assert.True(resetNoop.IsSuccess);
        Assert.Null(resetNoop.Value);
        Assert.Equal(2, session.History.UndoCount);

        Assert.True(session.Undo().IsSuccess);
        var restored = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.OfType<NeumeCluster>().Single();
        Assert.Equal(new OffsetEm(0.2, -0.1), restored.VisualOverrides.IsonOffsetEm);
    }

    [Fact]
    public void SelectAll_and_Ctrl_C_X_V_through_EditorInputController_work_across_mixed_content()
    {
        var doc = BookDocument.CreateEmpty();
        var sec = doc.MusicSections[0].Id;
        var para = (FlowParagraph)doc.Blocks[0];
        var c1 = new NeumeCluster(new InlineId("inl_1"), sec, new SignId("neume.oligon"));
        var t1 = new TextRun(new InlineId("inl_2"), "Kyrie", DocumentStyles.BuiltinTextStyleId);
        doc = doc with { Blocks = [para with { Inlines = [c1, t1] }] };

        using var session = new EditorSession(doc, Catalog);
        var clipboard = new InMemoryClipboard();
        var controller = new EditorInputController(session, clipboard: clipboard, isMacOs: false);

        var selectAll = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.Control));
        Assert.True(selectAll.Handled);
        Assert.False(session.Selection.IsCollapsed);

        var copy = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.C, EditorPhysicalKey.KeyC, EditorKeyModifiers.Control));
        Assert.True(copy.Handled);
        Assert.NotNull(clipboard.CurrentPayload?.SemanticFragment);

        session.MoveCaret(CaretPosition.AtBlockEnd(para.Id));
        var paste = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.V, EditorPhysicalKey.KeyV, EditorKeyModifiers.Control));
        Assert.True(paste.Handled);
        Assert.Equal(4, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
    }

    [Fact]
    public void Stage04_Gate_manual_authoring_complete_passage_without_json_edits_validates_cleanly()
    {
        var doc = BookDocument.CreateEmpty("Stage 04 Gate Passage");
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, clipboard: new InMemoryClipboard(), isMacOs: false);

        // 1. Neume Mode: insert 2 neume clusters + temporal component
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)); // Oligon
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)); // Klasma -> placement prompt
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)); // Above
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)); // Petaste

        // 2. Ison Mode: set Pa on first cluster, Stop on second
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F10, EditorPhysicalKey.F10, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)); // ison.pa
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)); // advance
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None)); // ison.stop

        // 3. Lyrics Mode: move to first cluster (Shift+Tab), enter "Doam" -> Space -> "ne" -> Enter
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F12, EditorPhysicalKey.F12, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Tab, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        controller.HandleTextInput(new EditorTextInputEvent("Doam"));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None));
        controller.HandleTextInput(new EditorTextInputEvent("ne"));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None));

        // 4. Free Text Mode: inline text + Shift+Enter + rubric text
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F11, EditorPhysicalKey.F11, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.End, EditorPhysicalKey.None, EditorKeyModifiers.None));
        controller.HandleTextInput(new EditorTextInputEvent(" (Glas 1)"));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.Shift));
        Assert.True(session.ApplyTextStylePreset(FreeTextStyleModel.RubricStyleId).IsSuccess);
        controller.HandleTextInput(new EditorTextInputEvent("Stihira"));

        var finalDoc = session.CurrentSnapshot.Document;
        var para = Assert.IsType<FlowParagraph>(Assert.Single(finalDoc.Blocks));
        Assert.Equal(5, para.Inlines.Length);
        var first = Assert.IsType<NeumeCluster>(para.Inlines[0]);
        var second = Assert.IsType<NeumeCluster>(para.Inlines[1]);
        Assert.Equal("Doam", first.Lyrics?.Text);
        Assert.Equal("ne", second.Lyrics?.Text);
        Assert.Equal(IsonChangeKind.Set, first.IsonChange?.Kind);
        Assert.Equal(IsonChangeKind.Stop, second.IsonChange?.Kind);
        Assert.Single(first.Components);
        Assert.IsType<TextRun>(para.Inlines[2]);
        Assert.IsType<SoftLineBreak>(para.Inlines[3]);
        Assert.IsType<TextRun>(para.Inlines[4]);
        Assert.Empty(DocumentValidator.Validate(finalDoc, Catalog));
    }

    private static (BookDocument Doc, BlockId BlockId, NeumeCluster Cluster, ComponentId ComponentId) CreateClusterWithComponentAndIson()
    {
        var doc = BookDocument.CreateEmpty();
        var sec = doc.MusicSections[0].Id;
        var para = (FlowParagraph)doc.Blocks[0];
        var compId = new ComponentId("cmp_1");
        var cluster = new NeumeCluster(
            new InlineId("inl_c1"),
            sec,
            new SignId("neume.oligon"),
            [new SignComponent(compId, new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            lyrics: new LyricsAttachment("Doam"),
            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")));
        doc = doc with { Blocks = [para with { Inlines = [cluster] }] };
        return (doc, para.Id, cluster, compId);
    }

    private static NotationFontProfile CreateTestProfile()
    {
        var subFont = new SubFontDescriptor(
            "test_sub",
            "Test.ttf",
            "Test",
            SubFontRole.PrimaryNotation,
            2048,
            CmapMode.SymbolPua);

        var signs = ImmutableArray.Create(
            new SignMapping(
                new SignId("neume.oligon"),
                new GlyphRef("test_sub", glyphId: 49),
                PlacementMode.Advance,
                AdvancePolicy.UseFontAdvance),
            new SignMapping(
                new SignId("neume.apostrophos"),
                new GlyphRef("test_sub", glyphId: 33),
                PlacementMode.Advance,
                AdvancePolicy.UseFontAdvance),
            new SignMapping(
                new SignId("time.klasma"),
                new GlyphRef("test_sub", glyphId: 97),
                PlacementMode.BackstrikeFromBaseEnd,
                AdvancePolicy.ZeroAdvance),
            new SignMapping(
                new SignId("ison.pa"),
                new GlyphRef("test_sub", glyphId: 120),
                PlacementMode.BackstrikeFromBaseOrigin,
                AdvancePolicy.ZeroAdvance));

        return new NotationFontProfile(
            "1.0.0",
            new FontProfileId("test-profile"),
            "1.0.0",
            "Test Profile",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [subFont],
            new ProfileMetrics(20.0, 0.25, -0.35, 0.0),
            signs);
    }

    private sealed class FakeFontResolver(NotationFontProfile profile) : IFontResolver
    {
        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;
        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(profile.ProfileId, profile.DisplayName, profile.ProfileVersion, profile.CompositionStrategy, true)];
        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Ok(GetAvailableMusicFontProfiles()[0]);
        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
            => new(profileId, profile, false, NotationFallbackMode.None, profile.CompositionStrategy);
        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(string fontFamily, double fontSizePt, bool isBold = false, bool isItalic = false, string? language = null)
        {
            var effective = new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0");
            var identity = new FontIdentity(fontFamily, "1.0", new string('a', 64), null, 2048, 1600, -400, false, false);
            return Result.Ok(new ResolvedTextFont(fontFamily, effective, identity, false));
        }
    }

    private sealed class FakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
        {
            var gid = (uint)(glyphRef.GlyphId ?? glyphRef.CharCode ?? 1);
            var bounds = gid switch
            {
                97 => new RectPt(0, -14, 10, 6),  // klasma above base
                120 => new RectPt(0, -18, 10, 6), // ison above base
                _ => new RectPt(0, -10, 12, 8),   // base
            };
            return Result.Ok(new NotationGlyphMetrics(gid, 12.0, bounds));
        }
    }

    private sealed class FakeTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var width = text.Length * 6.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 6.0, 0, 0, new RectPt(i * 6.0, -8, 6.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
