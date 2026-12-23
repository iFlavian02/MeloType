using System.Collections.Immutable;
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
using ByzWrite.Layout.Pagination;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class IncrementalLayoutEngineTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private static readonly MusicSectionId Sec1 = new("sec_inc_1");
    private static readonly StyleId HeadingStyleId = new("para.heading");
    private static readonly StyleId BodyStyleId = DocumentStyles.BuiltinParagraphStyleId;
    private static readonly StyleId AltTextStyleId = new("text.alt");
    private static readonly StyleId AltMusicStyleId = new("music.alt");

    [Fact]
    public async Task Local_edits_match_full_layout_and_reuse_untouched_blocks_and_pages()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 5);
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        var ct = TestContext.Current.CancellationToken;

        var initial = await harness.Engine.LayoutAsync(snap0, doc.PageSettings, changeSet: null, ct);
        Assert.True(initial.IsSuccess);
        Assert.Equal(5, initial.Value.Pages.Length);
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.NoPreviousCache, harness.Engine.LastExecutionMetrics.FallbackReason);

        // Edit text in the middle block (page 2).
        var midPara = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p2_body"));
        var midTextRun = midPara.Inlines.OfType<TextRun>().First();
        var textEdit = ApplyEdit(snap0, new ReplaceTextOperation(midPara.Id, midTextRun.Id, 0, 4, "EDIT"));
        harness.ResetCounters();

        var inc1 = await harness.Engine.LayoutAsync(textEdit.Snapshot, doc.PageSettings, textEdit.ChangeSet, ct);
        Assert.True(inc1.IsSuccess);
        var m1 = harness.Engine.LastExecutionMetrics!;
        Assert.Equal(LayoutExecutionMode.Incremental, m1.Mode);
        Assert.Equal(LayoutFullFallbackReason.None, m1.FallbackReason);
        Assert.Equal(1, m1.RecomputedPreparedBlockCount);
        Assert.True(m1.ReusedPreparedBlockCount > 0);
        Assert.True(m1.ReusedPrefixPageCount >= 1);
        Assert.True(m1.ReusedSuffixPageCount >= 1);
        Assert.Equal(3, harness.Shaper.CallCount); // 1 TextRun + 2 lyric syllables in midPara only
        Assert.Equal(3, harness.Metrics.CallCount); // 1 reference oligon + 2 NeumeClusters in midPara only
        AssertEquivalentToFreshFull(harness, inc1.Value, textEdit.Snapshot, doc.PageSettings, ct);

        // Edit neume lyrics/ison/visual override in the same middle block.
        var midCluster = ((FlowParagraph)textEdit.Snapshot.Document.Blocks.First(b => b.Id == midPara.Id))
            .Inlines.OfType<NeumeCluster>().First();
        var clusterEdit = ApplyEdit(
            textEdit.Snapshot,
            new SetLyricsOperation(midPara.Id, midCluster.Id, new LyricsAttachment("sol")),
            new SetIsonOperation(midPara.Id, midCluster.Id, IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
            new UpdateComponentOperation(
                midPara.Id,
                midCluster.Id,
                ComponentUpdateKind.UpdateVisualOverrides,
                VisualOverrides: new VisualOverrides(baseOffsetEm: new OffsetEm(0.1, 0.05))));

        harness.ResetCounters();
        var inc2 = await harness.Engine.LayoutAsync(clusterEdit.Snapshot, doc.PageSettings, clusterEdit.ChangeSet, ct);
        Assert.True(inc2.IsSuccess);
        var m2 = harness.Engine.LastExecutionMetrics!;
        Assert.Equal(LayoutExecutionMode.Incremental, m2.Mode);
        Assert.Equal(1, m2.RecomputedPreparedBlockCount);
        Assert.True(m2.ReusedPrefixPageCount >= 1);
        Assert.True(m2.ReusedSuffixPageCount >= 1);
        AssertEquivalentToFreshFull(harness, inc2.Value, clusterEdit.Snapshot, doc.PageSettings, ct);
    }

    [Fact]
    public async Task Page_boundary_push_same_count_and_plus_one_page_and_pull_back_match_full_layout()
    {
        var harness = CreateHarness();
        var settings = new PageSettings(widthPt: 400.0, heightPt: 220.0, topMarginPt: 20.0, bottomMarginPt: 20.0, innerMarginPt: 20.0, outerMarginPt: 20.0);
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_boundary"),
            DocumentMetadata.Empty,
            settings,
            CreateStyles(),
            [MusicSection.CreateDefault(Sec1, "Sec")],
            [
                new FlowParagraph(new BlockId("blk_b0"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_b0"), "line zero", BodyTextStyleId)]),
                new FlowParagraph(new BlockId("blk_b1"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_b1"), "line one", BodyTextStyleId)]),
                new FlowParagraph(new BlockId("blk_b2"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_b2"), "line two", BodyTextStyleId)]),
                new DecorationBlock(new BlockId("blk_b3_big"), new AssetId("ast_big"), 120.0, 140.0),
                new PageBreakBlock(new BlockId("blk_pb_tail")),
                new FlowParagraph(new BlockId("blk_b4_tail"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_b4"), "tail page", BodyTextStyleId)]),
            ],
            [
                new AssetReference(new AssetId("ast_big"), AssetKind.Image, "assets/big.png", "image/png"),
                new AssetReference(new AssetId("ast_ins"), AssetKind.Image, "assets/ins.png", "image/png"),
            ]);

        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        var baseLayout = (await harness.Engine.LayoutAsync(snap0, settings, null, ct)).Value;
        AssertEquivalentToFreshFull(harness, baseLayout, snap0, settings, ct);

        // Push blk_b3_big to next page by inserting tall decoration before it (causes +1 page & suffix rebasing).
        var insertTall = ApplyEdit(
            snap0,
            new InsertBlockOperation(2, new DecorationBlock(new BlockId("blk_ins_tall"), new AssetId("ast_ins"), 120.0, 110.0)));
        var pushed = (await harness.Engine.LayoutAsync(insertTall.Snapshot, settings, insertTall.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.True(pushed.Pages.Length > baseLayout.Pages.Length);
        Assert.True(harness.Engine.LastExecutionMetrics.ReusedSuffixPageCount >= 1);
        AssertEquivalentToFreshFull(harness, pushed, insertTall.Snapshot, settings, ct);

        // Delete the inserted tall block so blk_b3_big pulls back onto the previous page.
        var pullBack = ApplyEdit(insertTall.Snapshot, new DeleteBlockOperation(new BlockId("blk_ins_tall")));
        var pulled = (await harness.Engine.LayoutAsync(pullBack.Snapshot, settings, pullBack.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(baseLayout.Pages.Length, pulled.Pages.Length);
        AssertEquivalentToFreshFull(harness, pulled, pullBack.Snapshot, settings, ct);
    }

    [Fact]
    public async Task Structural_split_merge_insert_delete_and_multiblock_delete_match_full_layout()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 5);
        var ct = TestContext.Current.CancellationToken;
        var snap = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap, doc.PageSettings, null, ct)).IsSuccess);

        var p2 = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p2_body"));
        var p2Text = p2.Inlines.OfType<TextRun>().First();

        // Split paragraph.
        var splitRes = ApplyEdit(snap, new SplitParagraphOperation(p2.Id, CaretPosition.InText(p2.Id, p2Text.Id, 4), new BlockId("blk_p2_split")));
        var splitLayout = (await harness.Engine.LayoutAsync(splitRes.Snapshot, doc.PageSettings, splitRes.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, splitLayout, splitRes.Snapshot, doc.PageSettings, ct);

        // Merge back.
        var mergeRes = ApplyEdit(splitRes.Snapshot, new MergeParagraphOperation(p2.Id, new BlockId("blk_p2_split")));
        var mergeLayout = (await harness.Engine.LayoutAsync(mergeRes.Snapshot, doc.PageSettings, mergeRes.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, mergeLayout, mergeRes.Snapshot, doc.PageSettings, ct);

        // Insert a FlowParagraph and a PageBreakBlock.
        var insRes = ApplyEdit(
            mergeRes.Snapshot,
            new InsertBlockOperation(4, new FlowParagraph(new BlockId("blk_ins_p"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_ins_p"), "inserted paragraph", BodyTextStyleId)])),
            new InsertBlockOperation(5, new PageBreakBlock(new BlockId("blk_ins_pb"))));
        var insLayout = (await harness.Engine.LayoutAsync(insRes.Snapshot, doc.PageSettings, insRes.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, insLayout, insRes.Snapshot, doc.PageSettings, ct);

        // Delete the inserted page break.
        var delRes = ApplyEdit(insRes.Snapshot, new DeleteBlockOperation(new BlockId("blk_ins_pb")));
        var delLayout = (await harness.Engine.LayoutAsync(delRes.Snapshot, doc.PageSettings, delRes.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, delLayout, delRes.Snapshot, doc.PageSettings, ct);

        // Multi-block DeleteSelection across p2 and blk_ins_p.
        var sel = new DocumentSelection(
            CaretPosition.AtBlockStart(p2.Id),
            CaretPosition.AtBlockEnd(new BlockId("blk_ins_p")));
        var delSelRes = ApplyEdit(delRes.Snapshot, new DeleteSelectionOperation(sel));
        var delSelLayout = (await harness.Engine.LayoutAsync(delSelRes.Snapshot, doc.PageSettings, delSelRes.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, delSelLayout, delSelRes.Snapshot, doc.PageSettings, ct);
    }

    [Fact]
    public async Task KeepWithNext_chains_and_impossible_keep_chain_match_full_layout()
    {
        var harness = CreateHarness();
        var settings = new PageSettings(widthPt: 400.0, heightPt: 210.0, topMarginPt: 20.0, bottomMarginPt: 20.0, innerMarginPt: 20.0, outerMarginPt: 20.0);
        var blocks = ImmutableArray.Create<DocumentBlock>(
            new DecorationBlock(new BlockId("blk_k_spacer"), new AssetId("ast_sp"), 100.0, 120.0),
            new FlowParagraph(new BlockId("blk_k_h"), HeadingStyleId, headingLevel: 1, keepWithNext: true, inlines: [new TextRun(new InlineId("inl_kh"), "Heading", BodyTextStyleId)]),
            new FlowParagraph(new BlockId("blk_k_b"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_kb"), "Body after heading", BodyTextStyleId)]),
            new PageBreakBlock(new BlockId("blk_k_pb")),
            new FlowParagraph(new BlockId("blk_k_tail"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_kt"), "Tail", BodyTextStyleId)]));

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_keep"),
            DocumentMetadata.Empty,
            settings,
            CreateStyles(),
            [MusicSection.CreateDefault(Sec1, "Sec")],
            blocks,
            [
                new AssetReference(new AssetId("ast_sp"), AssetKind.Image, "assets/sp.png", "image/png"),
                new AssetReference(new AssetId("ast_h"), AssetKind.Image, "assets/h.png", "image/png"),
            ]);

        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, settings, null, ct)).IsSuccess);

        // Toggle KeepWithNext off on heading: heading should pull back onto page 0.
        var toggleOff = ApplyEdit(snap0, new SetParagraphStyleOperation(new BlockId("blk_k_h"), HeadingStyleId, KeepWithNext: false));
        var offLayout = (await harness.Engine.LayoutAsync(toggleOff.Snapshot, settings, toggleOff.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, offLayout, toggleOff.Snapshot, settings, ct);

        // Toggle KeepWithNext on and grow body into an impossible chain.
        var impossible = ApplyEdit(
            toggleOff.Snapshot,
            new SetParagraphStyleOperation(new BlockId("blk_k_h"), HeadingStyleId, KeepWithNext: true),
            new SetParagraphStyleOperation(new BlockId("blk_k_b"), BodyStyleId, KeepWithNext: true),
            new InsertBlockOperation(2, new DecorationBlock(new BlockId("blk_k_huge"), new AssetId("ast_h"), 100.0, 150.0)));
        var impLayout = (await harness.Engine.LayoutAsync(impossible.Snapshot, settings, impossible.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Contains(impLayout.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutKeepChainBroken);
        AssertEquivalentToFreshFull(harness, impLayout, impossible.Snapshot, settings, ct);
    }

    [Fact]
    public async Task MirrorMargins_and_NextOddPage_chapter_break_parity_shift_matches_full_layout()
    {
        var harness = CreateHarness();
        var settings = new PageSettings(
            widthPt: 400.0,
            heightPt: 220.0,
            topMarginPt: 20.0,
            bottomMarginPt: 20.0,
            innerMarginPt: 50.0,
            outerMarginPt: 20.0,
            mirrorMargins: true);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_parity"),
            DocumentMetadata.Empty,
            settings,
            CreateStyles(),
            [MusicSection.CreateDefault(Sec1, "Sec")],
            [
                new FlowParagraph(new BlockId("blk_par_0"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_p0"), "Page 0", BodyTextStyleId)]),
                new PageBreakBlock(new BlockId("blk_par_pb0")),
                new FlowParagraph(new BlockId("blk_par_1"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_p1"), "Page 1", BodyTextStyleId)]),
                new ChapterBreakBlock(new BlockId("blk_par_ch"), "Chapter", ChapterPagePolicy.NextOddPage),
                new FlowParagraph(new BlockId("blk_par_2"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_p2"), "Chapter body", BodyTextStyleId)]),
                new PageBreakBlock(new BlockId("blk_par_pb1")),
                new FlowParagraph(new BlockId("blk_par_3"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_p3"), "Final", BodyTextStyleId)]),
            ]);

        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, settings, null, ct)).IsSuccess);

        // Insert a page break before blk_par_1 to flip parity of every subsequent page.
        var edit = ApplyEdit(snap0, new InsertBlockOperation(1, new PageBreakBlock(new BlockId("blk_par_ins_pb"))));
        var inc = (await harness.Engine.LayoutAsync(edit.Snapshot, settings, edit.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, inc, edit.Snapshot, settings, ct);
    }

    [Fact]
    public async Task Local_style_changes_are_incremental_and_global_style_or_asset_changes_fallback_to_full()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 4);
        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        var p2 = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p2_body"));
        var p2Text = p2.Inlines.OfType<TextRun>().First();
        var p2Cluster = p2.Inlines.OfType<NeumeCluster>().First();

        // Local paragraph/text/music style changes stay incremental.
        var localStyle = ApplyEdit(
            snap0,
            new SetParagraphStyleOperation(p2.Id, HeadingStyleId),
            new SetTextStyleOperation(p2.Id, p2Text.Id, AltTextStyleId),
            new SetMusicStyleOperation(p2.Id, p2Cluster.Id, AltMusicStyleId));
        var localRes = (await harness.Engine.LayoutAsync(localStyle.Snapshot, doc.PageSettings, localStyle.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(1, harness.Engine.LastExecutionMetrics.RecomputedPreparedBlockCount);
        AssertEquivalentToFreshFull(harness, localRes, localStyle.Snapshot, doc.PageSettings, ct);

        // Global style change falls back to full.
        var newStyles = localStyle.Snapshot.Document.Styles with
        {
            TextStyles = localStyle.Snapshot.Document.Styles.TextStyles
                .Select(ts => ts.Id == BodyTextStyleId ? ts with { FontSizePt = 13.0 } : ts)
                .ToImmutableArray(),
        };
        var globalStyle = ApplyEdit(localStyle.Snapshot, new UpdateDocumentStylesOperation(newStyles));
        var globalRes = (await harness.Engine.LayoutAsync(globalStyle.Snapshot, doc.PageSettings, globalStyle.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.DocumentStylesChanged, harness.Engine.LastExecutionMetrics.FallbackReason);
        AssertEquivalentToFreshFull(harness, globalRes, globalStyle.Snapshot, doc.PageSettings, ct);

        // Asset import falls back to full.
        var assetEdit = ApplyEdit(
            globalStyle.Snapshot,
            new ImportAssetsOperation([new AssetReference(new AssetId("ast_new_img"), AssetKind.Image, "assets/new.png", "image/png")]));
        var assetRes = (await harness.Engine.LayoutAsync(assetEdit.Snapshot, doc.PageSettings, assetEdit.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.DocumentAssetsChanged, harness.Engine.LastExecutionMetrics.FallbackReason);
        AssertEquivalentToFreshFull(harness, assetRes, assetEdit.Snapshot, doc.PageSettings, ct);

        // Local DecorationBlock insert/delete runs incrementally.
        var decInsert = ApplyEdit(
            assetEdit.Snapshot,
            new InsertBlockOperation(2, new DecorationBlock(new BlockId("blk_dec_local"), new AssetId("ast_new_img"), 80.0, 40.0)));
        var decRes = (await harness.Engine.LayoutAsync(decInsert.Snapshot, doc.PageSettings, decInsert.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, decRes, decInsert.Snapshot, doc.PageSettings, ct);
    }

    [Fact]
    public async Task Overflow_diagnostics_preserve_exact_order_across_incremental_edits()
    {
        var harness = CreateHarness();
        var settings = new PageSettings(widthPt: 200.0, heightPt: 200.0, topMarginPt: 20.0, bottomMarginPt: 20.0, innerMarginPt: 20.0, outerMarginPt: 20.0);
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_diag"),
            DocumentMetadata.Empty,
            settings,
            CreateStyles(),
            [MusicSection.CreateDefault(Sec1, "Sec")],
            [
                new DecorationBlock(new BlockId("blk_ov_0"), new AssetId("ast_w0"), 250.0, 30.0),
                new PageBreakBlock(new BlockId("blk_ov_pb1")),
                new FlowParagraph(new BlockId("blk_ov_mid"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_ov_mid"), "ok", BodyTextStyleId)]),
                new PageBreakBlock(new BlockId("blk_ov_pb2")),
                new DecorationBlock(new BlockId("blk_ov_tall"), new AssetId("ast_t"), 100.0, 220.0),
            ],
            [
                new AssetReference(new AssetId("ast_w0"), AssetKind.Image, "assets/w0.png", "image/png"),
                new AssetReference(new AssetId("ast_t"), AssetKind.Image, "assets/t.png", "image/png"),
                new AssetReference(new AssetId("ast_mid"), AssetKind.Image, "assets/mid.png", "image/png"),
            ]);

        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, settings, null, ct)).IsSuccess);

        var edit = ApplyEdit(
            snap0,
            new InsertInlineOperation(new BlockId("blk_ov_mid"), 1, new InlineImage(new InlineId("inl_ov_img"), new AssetId("ast_mid"), 260.0, 190.0)));
        var inc = (await harness.Engine.LayoutAsync(edit.Snapshot, settings, edit.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, inc, edit.Snapshot, settings, ct);
    }

    [Fact]
    public async Task Changed_page_settings_and_font_resources_invalidate_cache_and_fallback_to_full()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 4);
        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        var p2 = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p2_body"));
        var p2Text = p2.Inlines.OfType<TextRun>().First();
        var edit1 = ApplyEdit(snap0, new ReplaceTextOperation(p2.Id, p2Text.Id, 0, 4, "PAGE"));

        // Changed PageSettings invalidates cache.
        var newSettings = doc.PageSettings with { InnerMarginPt = doc.PageSettings.InnerMarginPt + 12.0 };
        var resSettings = (await harness.Engine.LayoutAsync(edit1.Snapshot, newSettings, edit1.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.PageSettingsChanged, harness.Engine.LastExecutionMetrics.FallbackReason);
        AssertEquivalentToFreshFull(harness, resSettings, edit1.Snapshot, newSettings, ct);

        // Changed notation font profile version invalidates cache.
        var edit2 = ApplyEdit(edit1.Snapshot, new ReplaceTextOperation(p2.Id, p2Text.Id, 0, 4, "FONT"));
        harness.FontResolver.BumpNotationProfileVersion("2.0.0");
        var resFontProfile = (await harness.Engine.LayoutAsync(edit2.Snapshot, newSettings, edit2.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.FontOrResourceChanged, harness.Engine.LastExecutionMetrics.FallbackReason);
        Assert.Equal("2.0.0", resFontProfile.FontProfileVersions[FontProfileId.DefaultEzPsaltica]);
        AssertEquivalentToFreshFull(harness, resFontProfile, edit2.Snapshot, newSettings, ct);

        // Changed text font fallback/version invalidates cache.
        var edit3 = ApplyEdit(edit2.Snapshot, new ReplaceTextOperation(p2.Id, p2Text.Id, 0, 4, "TEXT"));
        harness.FontResolver.TextFontVersion = "2.5";
        var resTextFont = (await harness.Engine.LayoutAsync(edit3.Snapshot, newSettings, edit3.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Full, harness.Engine.LastExecutionMetrics!.Mode);
        Assert.Equal(LayoutFullFallbackReason.FontOrResourceChanged, harness.Engine.LastExecutionMetrics.FallbackReason);
        AssertEquivalentToFreshFull(harness, resTextFont, edit3.Snapshot, newSettings, ct);
    }

    [Fact]
    public async Task Missing_unknown_mismatched_base_revision_and_unclassified_changes_fallback_to_full()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 3);
        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);
        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        var p1 = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p1_body"));
        var p1Text = p1.Inlines.OfType<TextRun>().First();
        var edit = ApplyEdit(snap0, new ReplaceTextOperation(p1.Id, p1Text.Id, 0, 4, "FALL"));

        // Null ChangeSet.
        var rNull = (await harness.Engine.LayoutAsync(edit.Snapshot, doc.PageSettings, null, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.MissingChangeSet, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rNull, edit.Snapshot, doc.PageSettings, ct);

        // Unknown BaseRevision.
        var noBase = edit.ChangeSet with { BaseRevision = null };
        var rNoBase = (await harness.Engine.LayoutAsync(edit.Snapshot, doc.PageSettings, noBase, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.UnknownBaseRevision, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rNoBase, edit.Snapshot, doc.PageSettings, ct);

        // Mismatched BaseRevision.
        var badBase = edit.ChangeSet with { BaseRevision = new DocumentRevision(999) };
        var rBadBase = (await harness.Engine.LayoutAsync(edit.Snapshot, doc.PageSettings, badBase, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.BaseRevisionMismatch, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rBadBase, edit.Snapshot, doc.PageSettings, ct);

        // Different DocumentId.
        var otherDocSnap = new DocumentSnapshot(edit.Snapshot.Document with { DocumentId = new DocumentId("doc_other") }, edit.Snapshot.Revision);
        var rOtherDoc = (await harness.Engine.LayoutAsync(otherDocSnap, doc.PageSettings, edit.ChangeSet, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.DocumentChanged, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rOtherDoc, otherDocSnap, doc.PageSettings, ct);

        // Re-seed cache with snap0 before checking global/unclassified ChangeSet fallbacks.
        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        // ReflowRange.Full.
        var fullRange = edit.ChangeSet with { ReflowRange = ReflowRange.Full };
        var rFull = (await harness.Engine.LayoutAsync(edit.Snapshot, doc.PageSettings, fullRange, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.GlobalOrUnclassifiedChange, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rFull, edit.Snapshot, doc.PageSettings, ct);

        // Re-seed cache with snap0 before checking ChangeFlags.None fallback.
        harness.Engine.ClearCache();
        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        // ChangeFlags.None.
        var noFlags = edit.ChangeSet with { Flags = ChangeFlags.None };
        var rNoFlags = (await harness.Engine.LayoutAsync(edit.Snapshot, doc.PageSettings, noFlags, ct)).Value;
        Assert.Equal(LayoutFullFallbackReason.GlobalOrUnclassifiedChange, harness.Engine.LastExecutionMetrics!.FallbackReason);
        AssertEquivalentToFreshFull(harness, rNoFlags, edit.Snapshot, doc.PageSettings, ct);
    }

    [Fact]
    public async Task LayoutAsync_runs_on_worker_cancels_promptly_and_preserves_prior_cache()
    {
        var harness = CreateHarness();
        var doc = CreateMultiPageDocument(pageCount: 4);
        var ct = TestContext.Current.CancellationToken;
        var snap0 = DocumentSnapshot.CreateInitial(doc);

        Assert.True((await harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, ct)).IsSuccess);

        // Pre-cancelled token throws promptly.
        using (var preCancelled = new CancellationTokenSource())
        {
            preCancelled.Cancel();
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => harness.Engine.LayoutAsync(snap0, doc.PageSettings, null, preCancelled.Token));
        }

        // Mid-layout cancellation stops promptly and preserves cached rev:0.
        using var midCts = new CancellationTokenSource();
        var editCancel = ApplyEdit(
            snap0,
            new InsertBlockOperation(
                2,
                new FlowParagraph(
                    new BlockId("blk_cancel_big"),
                    BodyStyleId,
                    inlines: [.. Enumerable.Range(0, 50).Select(i => (InlineNode)new TextRun(new InlineId($"inl_c_{i}"), "cancel text", BodyTextStyleId))])));

        harness.ResetCounters();
        harness.Shaper.OnShapeCall = count =>
        {
            if (count == 2)
            {
                midCts.Cancel();
            }
        };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => harness.Engine.LayoutAsync(editCancel.Snapshot, doc.PageSettings, editCancel.ChangeSet, midCts.Token));
        Assert.True(harness.Shaper.CallCount <= 3, $"Expected prompt cancellation, got {harness.Shaper.CallCount} shape calls.");

        // Prior cache for snap0 is still valid, so a fresh edit from snap0 runs incrementally.
        harness.Shaper.OnShapeCall = null;
        var p2 = (FlowParagraph)doc.Blocks.First(b => b.Id == new BlockId("blk_p2_body"));
        var p2Text = p2.Inlines.OfType<TextRun>().First();
        var editAfterCancel = ApplyEdit(snap0, new ReplaceTextOperation(p2.Id, p2Text.Id, 0, 4, "SAFE"));
        var recovered = (await harness.Engine.LayoutAsync(editAfterCancel.Snapshot, doc.PageSettings, editAfterCancel.ChangeSet, ct)).Value;
        Assert.Equal(LayoutExecutionMode.Incremental, harness.Engine.LastExecutionMetrics!.Mode);
        AssertEquivalentToFreshFull(harness, recovered, editAfterCancel.Snapshot, doc.PageSettings, ct);
    }

    private static StyleId BodyTextStyleId => DocumentStyles.BuiltinTextStyleId;

    private static DocumentEditResult ApplyEdit(DocumentSnapshot snapshot, params EditOperation[] ops)
    {
        var firstBlock = snapshot.Document.Blocks[0].Id;
        var tx = new EditTransaction(
            "Test Edit",
            [.. ops],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(firstBlock)));
        var res = DocumentReducer.Apply(snapshot, tx, Catalog);
        Assert.True(res.IsSuccess, res.IsFailure ? res.Error.Message : string.Empty);
        return res.Value;
    }

    private static void AssertEquivalentToFreshFull(
        TestHarness harness,
        LayoutSnapshot actual,
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        CancellationToken ct)
    {
        var freshEngine = harness.CreateFreshEngine();
        var fullResult = freshEngine.Layout(snapshot, pageSettings, ct);
        Assert.True(fullResult.IsSuccess, fullResult.IsFailure ? fullResult.Error.Message : string.Empty);
        AssertLayoutEquivalent(fullResult.Value, actual);
    }

    private static void AssertLayoutEquivalent(LayoutSnapshot expected, LayoutSnapshot actual)
    {
        Assert.Equal(expected.Revision, actual.Revision);
        Assert.Equal(
            expected.FontProfileVersions.OrderBy(static kv => kv.Key.Value, StringComparer.Ordinal).ToArray(),
            actual.FontProfileVersions.OrderBy(static kv => kv.Key.Value, StringComparer.Ordinal).ToArray());
        Assert.Equal(expected.Diagnostics, actual.Diagnostics);
        Assert.Equal(expected.HitTestIndex.Targets, actual.HitTestIndex.Targets);
        Assert.Equal(expected.Pages.Length, actual.Pages.Length);

        for (var p = 0; p < expected.Pages.Length; p++)
        {
            var ep = expected.Pages[p];
            var ap = actual.Pages[p];
            Assert.Equal(ep.PageIndex, ap.PageIndex);
            Assert.Equal(ep.SizePt, ap.SizePt);
            Assert.Equal(ep.ContentBoundsPt, ap.ContentBoundsPt);
            Assert.Equal(ep.Images, ap.Images);
            Assert.Equal(ep.Anchors, ap.Anchors);
            Assert.Equal(ep.Fragments.Length, ap.Fragments.Length);
            for (var f = 0; f < ep.Fragments.Length; f++)
            {
                var ef = ep.Fragments[f];
                var af = ap.Fragments[f];
                Assert.Equal(ef.Kind, af.Kind);
                Assert.Equal(ef.BlockId, af.BlockId);
                Assert.Equal(ef.InlineId, af.InlineId);
                Assert.Equal(ef.OriginPt, af.OriginPt);
                Assert.Equal(ef.BoundsPt, af.BoundsPt);
                Assert.Equal(ef.CoreBoundsPt, af.CoreBoundsPt);
                Assert.Equal(ef.AdvanceWidthPt, af.AdvanceWidthPt);
                Assert.Equal(ef.BaseSignId, af.BaseSignId);
                Assert.Equal(ef.Components, af.Components);
                Assert.Equal(ef.IsonSignId, af.IsonSignId);
                Assert.Equal(ef.IsonBoundsPt, af.IsonBoundsPt);
                Assert.Equal(ef.LyricsText, af.LyricsText);
                Assert.Equal(ef.LyricsBoundsPt, af.LyricsBoundsPt);
                Assert.Equal(ef.GraphemeStartOffset, af.GraphemeStartOffset);
                Assert.Equal(ef.GraphemeLength, af.GraphemeLength);
                Assert.Equal(ef.AssetId, af.AssetId);
                Assert.Equal(ef.MusicSectionId, af.MusicSectionId);
            }

            Assert.Equal(ep.Lines.Length, ap.Lines.Length);
            for (var l = 0; l < ep.Lines.Length; l++)
            {
                var el = ep.Lines[l];
                var al = ap.Lines[l];
                Assert.Equal(el.LineIndex, al.LineIndex);
                Assert.Equal(el.BoundsPt, al.BoundsPt);
                Assert.Equal(el.BaselineYPt, al.BaselineYPt);
                Assert.Equal(el.BlockId, al.BlockId);
                Assert.Equal(el.GlyphRuns.Length, al.GlyphRuns.Length);
                for (var r = 0; r < el.GlyphRuns.Length; r++)
                {
                    var er = el.GlyphRuns[r];
                    var ar = al.GlyphRuns[r];
                    Assert.Equal(er.BlockId, ar.BlockId);
                    Assert.Equal(er.InlineId, ar.InlineId);
                    Assert.Equal(er.Font, ar.Font);
                    Assert.Equal(er.ColorHex, ar.ColorHex);
                    Assert.Equal(er.OriginPt, ar.OriginPt);
                    Assert.Equal(er.BoundsPt, ar.BoundsPt);
                    Assert.Equal(er.Glyphs, ar.Glyphs);
                }
            }
        }
    }

    private static BookDocument CreateMultiPageDocument(int pageCount)
    {
        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        for (var p = 0; p < pageCount; p++)
        {
            if (p > 0)
            {
                blocks.Add(new PageBreakBlock(new BlockId($"blk_pb_{p}")));
            }

            blocks.Add(new FlowParagraph(
                new BlockId($"blk_p{p}_heading"),
                HeadingStyleId,
                headingLevel: 1,
                keepWithNext: true,
                inlines: [new TextRun(new InlineId($"inl_p{p}_h"), $"Page {p} Heading", BodyTextStyleId)]));

            blocks.Add(new FlowParagraph(
                new BlockId($"blk_p{p}_body"),
                BodyStyleId,
                inlines:
                [
                    new TextRun(new InlineId($"inl_p{p}_t"), $"word{p} body text", BodyTextStyleId),
                    new NeumeCluster(new InlineId($"inl_p{p}_c1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("pa")),
                    new NeumeCluster(new InlineId($"inl_p{p}_c2"), Sec1, new SignId("neume.petaste"), lyrics: new LyricsAttachment("vu")),
                ]));
        }

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_inc_test"),
            new DocumentMetadata(title: "Incremental Test"),
            PageSettings.DefaultA4,
            CreateStyles(),
            [MusicSection.CreateDefault(Sec1, "Section 1")],
            blocks.ToImmutable());
    }

    private static DocumentStyles CreateStyles()
    {
        var defaults = DocumentStyles.CreateDefault();
        return defaults with
        {
            ParagraphStyles = defaults.ParagraphStyles.Add(
                new ParagraphStyle(
                    HeadingStyleId,
                    "Heading",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.35,
                    spaceBeforePt: 8.0,
                    spaceAfterPt: 4.0,
                    defaultTextStyleId: BodyTextStyleId,
                    defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId)),
            TextStyles = defaults.TextStyles.Add(
                new TextStyle(AltTextStyleId, "Alt Text", "Noto Serif", 14.0, "#224488")),
            MusicStyles = defaults.MusicStyles.Add(
                new MusicStyle(AltMusicStyleId, "Alt Music", FontProfileId.DefaultEzPsaltica, 26.0, lyricsTextStyleId: DocumentStyles.BuiltinLyricsTextStyleId)),
        };
    }

    private static TestHarness CreateHarness()
    {
        var resolver = new MutableFakeFontResolver(BuildProfile("1.0.0"));
        var shaper = new CountingFakeTextShaper();
        var metrics = new CountingFakeGlyphMetrics();
        var composer = new ClusterComposer(resolver, metrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var engine = new DocumentLayoutEngine(resolver, lineEngine);
        return new TestHarness(resolver, shaper, metrics, engine);
    }

    private static NotationFontProfile BuildProfile(string version)
        => new(
            "1.0.0",
            FontProfileId.DefaultEzPsaltica,
            version,
            "Test",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [new SubFontDescriptor("sub", "Test.ttf", "Test", SubFontRole.PrimaryNotation, 2048, CmapMode.SymbolPua)],
            new ProfileMetrics(22.0, 0.25, -0.35, 0.0),
            [
                new SignMapping(new SignId("neume.oligon"), new GlyphRef("sub", glyphId: 49), PlacementMode.Advance),
                new SignMapping(new SignId("neume.petaste"), new GlyphRef("sub", glyphId: 50), PlacementMode.Advance),
                new SignMapping(new SignId("time.klasma"), new GlyphRef("sub", glyphId: 97), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("ison.ni"), new GlyphRef("sub", glyphId: 99), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
            ]);

    private sealed class TestHarness(
        MutableFakeFontResolver fontResolver,
        CountingFakeTextShaper shaper,
        CountingFakeGlyphMetrics metrics,
        DocumentLayoutEngine engine)
    {
        public MutableFakeFontResolver FontResolver { get; } = fontResolver;

        public CountingFakeTextShaper Shaper { get; } = shaper;

        public CountingFakeGlyphMetrics Metrics { get; } = metrics;

        public DocumentLayoutEngine Engine { get; } = engine;

        public void ResetCounters()
        {
            Shaper.CallCount = 0;
            Metrics.CallCount = 0;
        }

        public DocumentLayoutEngine CreateFreshEngine()
        {
            var shaper = new CountingFakeTextShaper();
            var metrics = new CountingFakeGlyphMetrics();
            var composer = new ClusterComposer(FontResolver, metrics, shaper);
            var lineEngine = new SingleLineLayoutEngine(FontResolver, shaper, composer);
            return new DocumentLayoutEngine(FontResolver, lineEngine);
        }
    }

    private sealed class MutableFakeFontResolver(NotationFontProfile profile) : IFontResolver
    {
        public NotationFontProfile CurrentProfile { get; private set; } = profile;

        public string TextFontVersion { get; set; } = "1.0";

        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public void BumpNotationProfileVersion(string version)
            => CurrentProfile = BuildProfile(version);

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(CurrentProfile.ProfileId, CurrentProfile.DisplayName, CurrentProfile.ProfileVersion, CurrentProfile.CompositionStrategy, true)];

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Ok(GetAvailableMusicFontProfiles()[0]);

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
            => new(profileId, CurrentProfile, false, NotationFallbackMode.None, CurrentProfile.CompositionStrategy);

        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
            string fontFamily,
            double fontSizePt,
            bool isBold = false,
            bool isItalic = false,
            string? language = null)
        {
            var version = TextFontVersion;
            var effective = new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: version);
            var identity = new FontIdentity(fontFamily, version, new string('a', 64), null, 2048, 1600, -400, false, false);
            return Result.Ok(new ResolvedTextFont(fontFamily, effective, identity, false));
        }
    }

    private sealed class CountingFakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        private int _callCount;

        public int CallCount
        {
            get => Volatile.Read(ref _callCount);
            set => Volatile.Write(ref _callCount, value);
        }

        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
        {
            Interlocked.Increment(ref _callCount);
            var id = (uint)(glyphRef.GlyphId ?? 1);
            var bounds = id switch
            {
                50 => new RectPt(0, -26, 12, 8),
                97 => new RectPt(0, -34, 8, 6),
                99 => new RectPt(0, -44, 10, 8),
                _ => new RectPt(0, -23, 12, 4),
            };
            return Result.Ok(new NotationGlyphMetrics(id, 12.0, bounds));
        }
    }

    private sealed class CountingFakeTextShaper : ITextShaper
    {
        private int _callCount;

        public int CallCount
        {
            get => Volatile.Read(ref _callCount);
            set => Volatile.Write(ref _callCount, value);
        }

        public Action<int>? OnShapeCall { get; set; }

        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var count = Interlocked.Increment(ref _callCount);
            OnShapeCall?.Invoke(count);
            var width = text.Length * 7.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 7.0, 0, 0, new RectPt(i * 7.0, -8, 7.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
