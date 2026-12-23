using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class EditorSessionTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Non_editing_actions_EC10_EC12_EC13_do_not_modify_document_revision_or_undo_history()
    {
        var doc = MixedDocumentFixture.Create();
        using var session = new EditorSession(doc, Catalog);
        var initialRev = session.CurrentSnapshot.Revision;

        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var firstCluster = (NeumeCluster)mixedPara.Inlines[0];
        var secondCluster = (NeumeCluster)mixedPara.Inlines[2];
        var thirdCluster = (NeumeCluster)mixedPara.Inlines[4];

        // EC13: F11 (FreeText) -> F9 (Neume) without typing
        session.MoveCaret(CaretPosition.AfterInline(mixedPara.Id, firstCluster.Id));
        session.SwitchMode(EditorMode.FreeText);
        session.SwitchMode(EditorMode.Neume);

        // EC10: Space navigation in Lyrics mode skips TextRun and SoftLineBreak without inserting spaces
        session.SwitchMode(EditorMode.Lyrics);
        var nav1 = session.NavigateLyricsSpace();
        Assert.Equal(LyricsNavigationOutcome.Moved, nav1.Outcome);
        Assert.Equal(secondCluster.Id, nav1.Caret.InlineId);

        var nav2 = session.NavigateLyricsSpace();
        Assert.Equal(LyricsNavigationOutcome.Moved, nav2.Outcome);
        Assert.Equal(thirdCluster.Id, nav2.Caret.InlineId);

        // EC12: Space on last cluster of section remains on last cluster and sets end-of-section indicator
        var nav3 = session.NavigateLyricsSpace();
        Assert.Equal(LyricsNavigationOutcome.ReachedEndOfSection, nav3.Outcome);
        Assert.Equal(thirdCluster.Id, nav3.Caret.InlineId);
        Assert.True(nav3.SectionEndIndicatorVisible);
        Assert.True(session.IsEndOfSectionIndicatorVisible);

        Assert.Equal(initialRev, session.CurrentSnapshot.Revision);
        Assert.Equal(doc, session.CurrentSnapshot.Document);
        Assert.False(session.CanUndo);
        Assert.False(session.CanRedo);
    }

    [Fact]
    public void Session_Undo_and_Redo_restore_document_and_caret_and_cancel_active_layout_EC14()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        using var session = new EditorSession(doc, Catalog);
        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.oligon"));
        var initialCaret = CaretPosition.AtBlockStart(para.Id);

        var applyRes = session.ApplyTransaction(new EditTransaction(
            "Insert neume",
            [new InsertClusterOperation(para.Id, 0, c1)],
            DocumentSelection.Collapsed(initialCaret)));
        Assert.True(applyRes.IsSuccess);
        Assert.Equal(new DocumentRevision(1), session.CurrentSnapshot.Revision);
        Assert.Equal(CaretPosition.AfterInline(para.Id, c1.Id), session.Selection.Active);

        // EC14: Start async layout job, then Undo -> cancels token, bumps revision, rejects stale revision
        var (layoutRev, layoutToken) = session.BeginLayoutJob();
        Assert.Equal(new DocumentRevision(1), layoutRev);
        Assert.False(layoutToken.IsCancellationRequested);

        var undoRes = session.Undo();
        Assert.True(undoRes.IsSuccess);
        Assert.True(layoutToken.IsCancellationRequested);
        Assert.False(session.IsLayoutRevisionCurrent(layoutRev));
        Assert.Equal(new DocumentRevision(2), session.CurrentSnapshot.Revision);
        Assert.Equal(doc, session.CurrentSnapshot.Document);
        Assert.Equal(initialCaret, session.Selection.Active);

        var redoRes = session.Redo();
        Assert.True(redoRes.IsSuccess);
        Assert.Equal(new DocumentRevision(3), session.CurrentSnapshot.Revision);
        Assert.Single(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines);
        Assert.Equal(CaretPosition.AfterInline(para.Id, c1.Id), session.Selection.Active);
    }

    [Fact]
    public void BeginLayoutRequest_tracks_identity_sequence_supersedes_same_revision_and_ignores_stale_dispose()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        using var session = new EditorSession(doc, Catalog);
        var cluster = new NeumeCluster(new InlineId("inl_drag"), sec, new SignId("neume.oligon"));
        Assert.True(session.ApplyTransaction(new EditTransaction(
            "Insert cluster",
            [new InsertClusterOperation(para.Id, 0, cluster)],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(para.Id)))).IsSuccess);

        var rev = session.DocumentRevision;
        var lease1 = session.BeginLayoutRequest();
        Assert.Equal(session.SessionId, lease1.Identity.SessionId);
        Assert.Equal(doc.DocumentId, lease1.Identity.DocumentId);
        Assert.Equal(rev, lease1.Identity.Revision);
        Assert.True(lease1.IsCurrent);

        // Same-revision request supersedes lease1 and cancels its token
        var lease2 = session.BeginLayoutRequest();
        Assert.True(lease2.Identity.RequestSequence > lease1.Identity.RequestSequence);
        Assert.Equal(rev, lease2.Identity.Revision);
        Assert.True(lease1.Token.IsCancellationRequested);
        Assert.False(lease1.IsCurrent);
        Assert.True(lease2.IsCurrent);

        // Disposing superseded lease1 must NOT cancel or clear lease2
        lease1.Dispose();
        Assert.False(lease2.Token.IsCancellationRequested);
        Assert.True(lease2.IsCurrent);

        // Visual drag preview change on same revision supersedes lease2
        var target = new VisualAdjustmentTarget(para.Id, cluster.Id, VisualAdjustmentTargetKind.ClusterBase);
        Assert.True(session.BeginVisualDrag(target, 24.0).IsSuccess);
        Assert.True(lease2.Token.IsCancellationRequested);
        Assert.False(lease2.IsCurrent);

        var lease3 = session.BeginLayoutRequest();
        Assert.True(lease3.IsCurrent);
        Assert.True(session.UpdateVisualDragDeltaEm(0.1, -0.05).IsSuccess);
        Assert.True(lease3.Token.IsCancellationRequested);
        Assert.False(lease3.IsCurrent);

        // RebindDocumentId invalidates active lease with equal revision
        var lease4 = session.BeginLayoutRequest();
        Assert.True(lease4.IsCurrent);
        var newDocId = new DocumentId("doc_rebound");
        session.RebindDocumentId(newDocId);
        Assert.True(lease4.Token.IsCancellationRequested);
        Assert.False(lease4.IsCurrent);

        // Dispose invalidates and cancels active lease
        var lease5 = session.BeginLayoutRequest();
        Assert.Equal(newDocId, lease5.Identity.DocumentId);
        Assert.True(lease5.IsCurrent);
        session.Dispose();
        Assert.True(session.IsDisposed);
        Assert.True(lease5.Token.IsCancellationRequested);
        Assert.False(lease5.IsCurrent);
        Assert.False(session.IsLayoutRevisionCurrent(rev));

        // Request after dispose returns already-canceled lease
        using var afterDispose = session.BeginLayoutRequest();
        Assert.True(afterDispose.Token.IsCancellationRequested);
        Assert.Equal(0, afterDispose.Identity.RequestSequence);
        Assert.False(afterDispose.IsCurrent);

        lease2.Dispose();
        lease3.Dispose();
        lease4.Dispose();
        lease5.Dispose();
    }
}
