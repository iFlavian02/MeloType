using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

/// <summary>
/// Explicit reducer coverage for edge cases EC01 through EC09 from PLAN/edge-cases.md.
/// </summary>
public sealed class EdgeCasesEC01ToEC09Tests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void EC01_Backspace_immediately_after_NeumeCluster_deletes_entire_cluster_with_lyrics_and_ison()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var cluster = new NeumeCluster(
            new InlineId("inl_ec01"),
            sec,
            new SignId("neume.oligon"),
            [new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            new LyricsAttachment("Κύ"),
            IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")));

        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [para with { Inlines = [cluster] }] });
        var caret = CaretPosition.AfterInline(para.Id, cluster.Id);

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC01 Backspace", [new DeleteBackwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(result.IsSuccess);
        Assert.Empty(((FlowParagraph)result.Value.Snapshot.Document.Blocks[0]).Inlines);
    }

    [Fact]
    public void EC02_Backspace_in_polytonic_greek_TextRun_deletes_one_complete_grapheme_cluster()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        // "α" + U+0313 + U+0301 (1 grapheme, 3 UTF-16 chars) followed by "ω"
        var run = new TextRun(new InlineId("inl_ec02"), "α\u0313\u0301ω", DocumentStyles.BuiltinTextStyleId);
        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [para with { Inlines = [run] }] });
        var caret = CaretPosition.InText(para.Id, run.Id, 1);

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC02 Backspace", [new DeleteBackwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(result.IsSuccess);
        var updatedRun = (TextRun)((FlowParagraph)result.Value.Snapshot.Document.Blocks[0]).Inlines[0];
        Assert.Equal("ω", updatedRun.Text);
    }

    [Fact]
    public void EC03_Backspace_at_start_of_FlowParagraph_merges_with_preceding_FlowParagraph_and_rejects_A_B_A()
    {
        var doc = BookDocument.CreateEmpty();
        var secA = doc.MusicSections[0].Id;
        var secB = new MusicSection(new MusicSectionId("sec_b"), "Chant B", PitchDescriptor.Ni, ScaleProfileRef.DiatonicDefault);

        var p1 = new FlowParagraph(
            new BlockId("blk_p1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new NeumeCluster(new InlineId("inl_a1"), secA, new SignId("neume.ison"))]);
        var p2 = new FlowParagraph(
            new BlockId("blk_p2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new TextRun(new InlineId("inl_t2"), "text", DocumentStyles.BuiltinTextStyleId)]);

        var snapValid = DocumentSnapshot.CreateInitial(doc with { Blocks = [p1, p2] });
        var caret = CaretPosition.AtBlockStart(p2.Id);

        var merged = DocumentReducer.Apply(
            snapValid,
            new EditTransaction("EC03 Merge", [new DeleteBackwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(merged.IsSuccess);
        Assert.Single(merged.Value.Snapshot.Document.Blocks);
        Assert.Equal(2, ((FlowParagraph)merged.Value.Snapshot.Document.Blocks[0]).Inlines.Length);

        // Now verify A -> B -> A merge rejection
        var pA1 = new FlowParagraph(new BlockId("blk_a1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_1"), secA, new SignId("neume.ison"))]);
        var pB = new FlowParagraph(new BlockId("blk_b"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_2"), secB.Id, new SignId("neume.oligon"))]);
        var pA2 = new FlowParagraph(new BlockId("blk_a2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_3"), secA, new SignId("neume.ison"))]);

        var pB1 = new FlowParagraph(new BlockId("blk_b1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_b1"), secB.Id, new SignId("neume.ison"))]);
        var pB2 = new FlowParagraph(new BlockId("blk_b2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_b2"), secB.Id, new SignId("neume.oligon"))]);
        var pA = new FlowParagraph(new BlockId("blk_a"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(new InlineId("inl_a"), secA, new SignId("neume.ison"))]);
        var snapABA = DocumentSnapshot.CreateInitial(doc with { MusicSections = [doc.MusicSections[0], secB], Blocks = [pB1, pB2, pA] });

        var invalidMerge = DocumentReducer.Apply(
            snapABA,
            new EditTransaction("EC03 Invalid Merge", [new MergeParagraphOperation(pB1.Id, pA.Id)], DocumentSelection.Collapsed(CaretPosition.AtBlockStart(pA.Id))),
            Catalog);

        Assert.True(invalidMerge.IsFailure);
        Assert.Equal(DiagnosticCodes.SecNonContiguousReentry, invalidMerge.Error.Code);
    }

    [Fact]
    public void EC04_Backspace_at_start_of_FlowParagraph_preceded_by_PageBreakBlock_deletes_PageBreakBlock_only()
    {
        var doc = BookDocument.CreateEmpty();
        var p1 = new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new TextRun(new InlineId("inl_1"), "Before", DocumentStyles.BuiltinTextStyleId)]);
        var pb = new PageBreakBlock(new BlockId("blk_pb"));
        var p2 = new FlowParagraph(new BlockId("blk_2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new TextRun(new InlineId("inl_2"), "After", DocumentStyles.BuiltinTextStyleId)]);

        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [p1, pb, p2] });
        var caret = CaretPosition.AtBlockStart(p2.Id);

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC04 Backspace", [new DeleteBackwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Snapshot.Document.Blocks.Length);
        Assert.Equal("After", ((TextRun)((FlowParagraph)result.Value.Snapshot.Document.Blocks[1]).Inlines[0]).Text);
    }

    [Fact]
    public void EC05_Delete_at_end_of_TextRun_followed_by_NeumeCluster_deletes_entire_NeumeCluster()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var run = new TextRun(new InlineId("inl_run"), "abc", DocumentStyles.BuiltinTextStyleId);
        var cluster = new NeumeCluster(new InlineId("inl_nc"), sec, new SignId("neume.oligon"), lyrics: new LyricsAttachment("La"));
        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [para with { Inlines = [run, cluster] }] });
        var caret = CaretPosition.InText(para.Id, run.Id, 3);

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC05 Delete", [new DeleteForwardOperation(caret)], DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(result.IsSuccess);
        var updatedPara = (FlowParagraph)result.Value.Snapshot.Document.Blocks[0];
        Assert.Single(updatedPara.Inlines);
        Assert.Equal(run.Id, updatedPara.Inlines[0].Id);
    }

    [Fact]
    public void EC06_Extended_selection_spanning_PageBreakBlock_deletes_intermediate_block_and_merges_endpoints()
    {
        var doc = BookDocument.CreateEmpty();
        var r1 = new TextRun(new InlineId("inl_r1"), "HelloWorld", DocumentStyles.BuiltinTextStyleId);
        var p1 = new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [r1]);
        var pb = new PageBreakBlock(new BlockId("blk_pb"));
        var r2 = new TextRun(new InlineId("inl_r2"), "GoodBye", DocumentStyles.BuiltinTextStyleId);
        var p2 = new FlowParagraph(new BlockId("blk_p2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [r2]);

        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [p1, pb, p2] });
        var selection = new DocumentSelection(CaretPosition.InText(p1.Id, r1.Id, 5), CaretPosition.InText(p2.Id, r2.Id, 4));

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC06 Delete Selection", [new DeleteSelectionOperation(selection)], selection),
            Catalog);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Snapshot.Document.Blocks);
        var merged = (FlowParagraph)result.Value.Snapshot.Document.Blocks[0];
        Assert.Equal(2, merged.Inlines.Length);
        Assert.Equal("Hello", ((TextRun)merged.Inlines[0]).Text);
        Assert.Equal("Bye", ((TextRun)merged.Inlines[1]).Text);
    }

    [Fact]
    public void EC07_Selection_crossing_two_MusicSections_preserves_remaining_sections_and_removes_emptied_section()
    {
        var doc = BookDocument.CreateEmpty();
        var secA = doc.MusicSections[0];
        var secB = new MusicSection(new MusicSectionId("sec_b"), "Chant B", PitchDescriptor.Ni, ScaleProfileRef.DiatonicDefault);

        var a1 = new NeumeCluster(new InlineId("inl_a1"), secA.Id, new SignId("neume.ison"));
        var a2 = new NeumeCluster(new InlineId("inl_a2"), secA.Id, new SignId("neume.oligon"));
        var b1 = new NeumeCluster(new InlineId("inl_b1"), secB.Id, new SignId("neume.petaste"));
        var para = new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [a1, a2, b1]);

        var snap = DocumentSnapshot.CreateInitial(doc with { MusicSections = [secA, secB], Blocks = [para] });
        var selection = new DocumentSelection(CaretPosition.BeforeInline(para.Id, a2.Id), CaretPosition.AfterInline(para.Id, b1.Id));

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction("EC07 Delete", [new DeleteSelectionOperation(selection)], selection),
            Catalog);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Snapshot.Document.MusicSections);
        Assert.Equal(secA.Id, result.Value.Snapshot.Document.MusicSections[0].Id);
        var remaining = (FlowParagraph)result.Value.Snapshot.Document.Blocks[0];
        Assert.Single(remaining.Inlines);
        Assert.Equal(a1.Id, remaining.Inlines[0].Id);
    }

    [Fact]
    public void EC08_and_EC09_InsertInlinesAtCaret_mid_TextRun_splits_run_and_remaps_section_to_destination_context()
    {
        var doc = BookDocument.CreateEmpty();
        var secA = doc.MusicSections[0].Id;
        var secB = new MusicSectionId("sec_foreign_b");

        var a1 = new NeumeCluster(new InlineId("inl_a1"), secA, new SignId("neume.ison"));
        var run = new TextRun(new InlineId("inl_run"), "LeftRight", DocumentStyles.BuiltinTextStyleId);
        var para = new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [a1, run]);

        var snap = DocumentSnapshot.CreateInitial(doc with { Blocks = [para] });
        var caret = CaretPosition.InText(para.Id, run.Id, 4);
        var foreignCluster = new NeumeCluster(new InlineId("inl_pasted"), secB, new SignId("neume.oligon"));

        var result = DocumentReducer.Apply(
            snap,
            new EditTransaction(
                "EC08+EC09 Insert",
                [new InsertInlinesAtCaretOperation(caret, [foreignCluster], remapMusicalSectionToContext: true)],
                DocumentSelection.Collapsed(caret)),
            Catalog);

        Assert.True(result.IsSuccess);
        var updated = (FlowParagraph)result.Value.Snapshot.Document.Blocks[0];
        Assert.Equal(4, updated.Inlines.Length);
        Assert.Equal("Left", ((TextRun)updated.Inlines[1]).Text);
        var inserted = (NeumeCluster)updated.Inlines[2];
        Assert.Equal(secA, inserted.MusicSectionId);
        Assert.Equal("Right", ((TextRun)updated.Inlines[3]).Text);
    }
}
