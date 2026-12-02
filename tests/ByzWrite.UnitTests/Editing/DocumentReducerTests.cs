using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class DocumentReducerTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Invalid_transaction_does_not_apply_partial_operations_or_bump_revision()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var secId = doc.MusicSections[0].Id;
        var snapshot = DocumentSnapshot.CreateInitial(doc);

        var validCluster = new NeumeCluster(InlineId.New(), secId, new SignId("neume.oligon"));
        var invalidCluster = new NeumeCluster(InlineId.New(), secId, new SignId("neume.does_not_exist"));

        var tx = new EditTransaction(
            "Mixed valid and invalid",
            [
                new InsertClusterOperation(para.Id, 0, validCluster),
                new InsertClusterOperation(para.Id, 1, invalidCluster),
            ],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)));

        var result = DocumentReducer.Apply(snapshot, tx, Catalog);

        Assert.True(result.IsFailure);
        Assert.Equal(DiagnosticCodes.CatUnknownSignId, result.Error.Code);
        Assert.Equal(DocumentRevision.Initial, snapshot.Revision);
        Assert.Empty(((FlowParagraph)snapshot.Document.Blocks[0]).Inlines);
    }

    [Fact]
    public void Insert_replace_delete_text_and_cluster_operations_update_revision_and_changeset()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var secId = doc.MusicSections[0].Id;
        var snap = DocumentSnapshot.CreateInitial(doc);

        var tx1 = new EditTransaction(
            "Insert text",
            [new InsertTextOperation(para.Id, null, 0, 0, "Doamne", DocumentStyles.BuiltinTextStyleId)],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)),
            isTypingCoalesceable: true);

        var r1 = DocumentReducer.Apply(snap, tx1, Catalog);
        Assert.True(r1.IsSuccess);
        Assert.Equal(new DocumentRevision(1), r1.Value.Snapshot.Revision);
        Assert.True(r1.Value.ChangeSet.Flags.HasFlag(ChangeFlags.Semantic | ChangeFlags.Layout));
        Assert.True(r1.Value.UndoData.IsTypingCoalesceable);

        var run = ((FlowParagraph)r1.Value.Snapshot.Document.Blocks[0]).Inlines.OfType<TextRun>().Single();
        var tx2 = new EditTransaction(
            "Replace text",
            [new ReplaceTextOperation(para.Id, run.Id, 0, 6, "Miluiește")],
            r1.Value.SelectionRemap.SelectionAfter);

        var r2 = DocumentReducer.Apply(r1.Value.Snapshot, tx2, Catalog);
        Assert.True(r2.IsSuccess);
        Assert.Equal(new DocumentRevision(2), r2.Value.Snapshot.Revision);
        Assert.Equal("Miluiește", ((TextRun)((FlowParagraph)r2.Value.Snapshot.Document.Blocks[0]).Inlines[0]).Text);

        var cluster = new NeumeCluster(InlineId.New(), secId, new SignId("neume.oligon"));
        var tx3 = new EditTransaction(
            "Insert cluster + lyrics + ison + component",
            [
                new InsertClusterOperation(para.Id, 1, cluster),
                new SetLyricsOperation(para.Id, cluster.Id, new LyricsAttachment("Mi")),
                new SetIsonOperation(para.Id, cluster.Id, IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))),
                new UpdateComponentOperation(
                    para.Id,
                    cluster.Id,
                    ComponentUpdateKind.Add,
                    new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)),
            ],
            r2.Value.SelectionRemap.SelectionAfter);

        var r3 = DocumentReducer.Apply(r2.Value.Snapshot, tx3, Catalog);
        Assert.True(r3.IsSuccess);
        var updatedCluster = (NeumeCluster)((FlowParagraph)r3.Value.Snapshot.Document.Blocks[0]).Inlines[1];
        Assert.Equal("Mi", updatedCluster.Lyrics?.Text);
        Assert.Equal(IsonChangeKind.Set, updatedCluster.IsonChange?.Kind);
        Assert.Single(updatedCluster.Components);
    }

    [Fact]
    public void Style_split_merge_and_StartNewChant_operations_work_deterministically()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec1 = doc.MusicSections[0].Id;
        var snap = DocumentSnapshot.CreateInitial(doc);

        var run = new TextRun(InlineId.New(), "AlphaBeta", DocumentStyles.BuiltinTextStyleId);
        var c1 = new NeumeCluster(InlineId.New(), sec1, new SignId("neume.ison"));
        var initTx = new EditTransaction(
            "Init",
            [
                new InsertInlineOperation(para.Id, 0, c1),
                new InsertInlineOperation(para.Id, 1, run),
            ],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)));
        snap = DocumentReducer.Apply(snap, initTx, Catalog).Value.Snapshot;

        var splitId = new BlockId("blk_split_2");
        var splitTx = new EditTransaction(
            "Split",
            [new SplitParagraphOperation(para.Id, CaretPosition.InText(para.Id, run.Id, 5), splitId)],
            DocumentSelection.Collapsed(CaretPosition.InText(para.Id, run.Id, 5)));
        var splitRes = DocumentReducer.Apply(snap, splitTx, Catalog);
        Assert.True(splitRes.IsSuccess);
        Assert.Equal(2, splitRes.Value.Snapshot.Document.Blocks.Length);
        Assert.Equal("Alpha", ((TextRun)((FlowParagraph)splitRes.Value.Snapshot.Document.Blocks[0]).Inlines[1]).Text);
        Assert.Equal("Beta", ((TextRun)((FlowParagraph)splitRes.Value.Snapshot.Document.Blocks[1]).Inlines[0]).Text);

        var newSec = MusicSection.CreateDefault(new MusicSectionId("sec_new_chant"), "Chant 2");
        var p2 = (FlowParagraph)splitRes.Value.Snapshot.Document.Blocks[1];
        var chantTx = new EditTransaction(
            "StartNewChant",
            [
                new StartNewChantOperation(p2.Id, CaretPosition.AtBlockEnd(p2.Id), newSec),
                new SetParagraphStyleOperation(p2.Id, DocumentStyles.BuiltinParagraphStyleId, HeadingLevel: 1, UpdateHeadingLevel: true, KeepWithNext: true),
            ],
            DocumentSelection.Collapsed(CaretPosition.AtBlockEnd(p2.Id)));
        var chantRes = DocumentReducer.Apply(splitRes.Value.Snapshot, chantTx, Catalog);
        Assert.True(chantRes.IsSuccess);
        Assert.Equal(2, chantRes.Value.Snapshot.Document.MusicSections.Length);
        var updatedP2 = (FlowParagraph)chantRes.Value.Snapshot.Document.Blocks[1];
        Assert.Equal(1, updatedP2.HeadingLevel);
        Assert.True(updatedP2.KeepWithNext);
        Assert.IsType<MusicContextNode>(updatedP2.Inlines[^1]);
    }

    [Fact]
    public void SelectionRemap_remaps_bookmark_across_text_run_split()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var run = new TextRun(new InlineId("inl_split_target"), "HelloWorld", DocumentStyles.BuiltinTextStyleId);
        var snap = DocumentSnapshot.CreateInitial(doc with
        {
            Blocks = [para with { Inlines = [run] }],
        });

        var bookmark = new InsertionBookmark(doc.DocumentId, snap.Revision, para.Id, run.Id, null);
        var cluster = new NeumeCluster(InlineId.New(), doc.MusicSections[0].Id, new SignId("neume.oligon"));

        var tx = new EditTransaction(
            "Insert mid-run",
            [new InsertInlinesAtCaretOperation(CaretPosition.InText(para.Id, run.Id, 5), [cluster])],
            DocumentSelection.Collapsed(CaretPosition.InText(para.Id, run.Id, 5)));

        var res = DocumentReducer.Apply(snap, tx, Catalog);
        Assert.True(res.IsSuccess);

        var remapped = res.Value.SelectionRemap.RemapBookmark(bookmark, res.Value.Snapshot.Document, res.Value.Snapshot.Revision);
        Assert.Equal(res.Value.Snapshot.Revision, remapped.InitialRevision);
        Assert.Equal(run.Id, remapped.LeftInlineId);
        Assert.NotNull(remapped.RightInlineId);
        Assert.NotEqual(run.Id, remapped.RightInlineId);
    }
}
