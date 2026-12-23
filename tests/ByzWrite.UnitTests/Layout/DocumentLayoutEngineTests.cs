using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class DocumentLayoutEngineTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly MusicSectionId Sec2 = new("sec_2");
    private static readonly StyleId HeadingStyleId = new("para.heading");
    private static readonly StyleId BodyStyleId = DocumentStyles.BuiltinParagraphStyleId;

    private static readonly JsonSerializerOptions GoldenJsonOptions = new()
    {
        WriteIndented = true,
    };

    [Fact]
    public void Paginated_heading_with_next_content_pushes_heading_and_first_row_together()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        // Fill most of A4 content height (841.89 - 113.38 = 728.51pt) so heading alone would fit
        // at bottom of page 0, but heading + next content first row must move together to page 1.
        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        blocks.Add(new DecorationBlock(new BlockId("blk_spacer_top"), new AssetId("ast_spacer"), 200.0, 650.0));
        blocks.Add(new FlowParagraph(
            new BlockId("blk_heading"),
            HeadingStyleId,
            headingLevel: 1,
            keepWithNext: true,
            inlines: [new TextRun(new InlineId("inl_h_text"), "Irmos Glas 1", DocumentStyles.BuiltinTextStyleId)]));
        blocks.Add(new FlowParagraph(
            new BlockId("blk_body_after_heading"),
            BodyStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_c_h1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Doam")),
                new NeumeCluster(new InlineId("inl_c_h2"), Sec1, new SignId("neume.petaste"), lyrics: new LyricsAttachment("ne")),
            ]));

        var snapshot = CreateSnapshot(blocks.ToImmutable(), styles);
        var result = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);

        var layout = result.Value;
        Assert.Equal(2, layout.Pages.Length);
        Assert.Empty(layout.Diagnostics);

        var headingAnchor = Assert.Single(layout.Pages[1].Anchors, static a => a.Kind == PageAnchorKind.Heading);
        Assert.Equal(new BlockId("blk_heading"), headingAnchor.BlockId);
        Assert.Equal(1, headingAnchor.HeadingLevel);
        Assert.Equal(1, headingAnchor.PageIndex);

        var firstClusterAnchor = layout.Pages[1].Anchors.First(static a => a.Kind == PageAnchorKind.MusicCluster);
        Assert.Equal(new InlineId("inl_c_h1"), firstClusterAnchor.InlineId);
        Assert.Equal(Sec1, firstClusterAnchor.MusicSectionId);
        Assert.Equal(1, firstClusterAnchor.PageIndex);

        AssertMatchesGolden("paginated_heading_with_next_content", SerializeLayout(layout));
    }

    [Fact]
    public void Paginated_explicit_page_break_starts_new_page_at_top_margin()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new FlowParagraph(
                new BlockId("blk_p0"),
                BodyStyleId,
                inlines: [new TextRun(new InlineId("inl_p0_t"), "Before break", DocumentStyles.BuiltinTextStyleId)]),
            new PageBreakBlock(new BlockId("blk_pb")),
            new FlowParagraph(
                new BlockId("blk_p1"),
                BodyStyleId,
                inlines:
                [
                    new NeumeCluster(new InlineId("inl_p1_c1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Pa")),
                    new TextRun(new InlineId("inl_p1_t"), " After break", DocumentStyles.BuiltinTextStyleId),
                ]));

        var snapshot = CreateSnapshot(blocks, styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.Equal(2, layout.Pages.Length);
        Assert.Empty(layout.Diagnostics);

        var breakAnchor = Assert.Single(layout.Pages[0].Anchors, static a => a.Kind == PageAnchorKind.PageBreak);
        Assert.Equal(new BlockId("blk_pb"), breakAnchor.BlockId);
        Assert.Equal(PageSettings.DefaultA4.TopMarginPt, layout.Pages[1].Lines[0].BoundsPt.Top, 6);

        AssertMatchesGolden("paginated_explicit_page_break", SerializeLayout(layout));
    }

    [Fact]
    public void Paginated_pushed_music_preserves_original_cluster_and_section_ids_on_next_page()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new DecorationBlock(new BlockId("blk_fill"), new AssetId("ast_fill"), 200.0, 690.0),
            new FlowParagraph(
                new BlockId("blk_music"),
                BodyStyleId,
                inlines:
                [
                    new MartyriaNode(
                        new InlineId("inl_mart_sec2"),
                        Sec2,
                        new SignId("martyria.pa_note"),
                        new SignId("martyria.pa_sign"),
                        PitchDescriptor.Pa,
                        MartyriaRole.SectionOpening,
                        DocumentStyles.BuiltinMusicStyleId),
                    new NeumeCluster(
                        new InlineId("inl_c_sec2_1"),
                        Sec2,
                        new SignId("neume.petaste"),
                        [
                            new SignComponent(new ComponentId("cmp_above"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                            new SignComponent(new ComponentId("cmp_below"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below),
                        ],
                        lyrics: new LyricsAttachment("Doamne"),
                        isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
                    new NeumeCluster(
                        new InlineId("inl_c_sec2_2"),
                        Sec2,
                        new SignId("neume.oligon"),
                        lyrics: new LyricsAttachment("miluiește")),
                ]));

        var snapshot = CreateSnapshot(blocks, styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.Equal(2, layout.Pages.Length);
        Assert.Empty(layout.Diagnostics);

        var page1 = layout.Pages[1];
        Assert.Contains(page1.Anchors, a => a.Kind == PageAnchorKind.Martyria && a.InlineId == new InlineId("inl_mart_sec2") && a.MusicSectionId == Sec2);
        Assert.Contains(page1.Anchors, a => a.Kind == PageAnchorKind.MusicCluster && a.InlineId == new InlineId("inl_c_sec2_1") && a.MusicSectionId == Sec2);
        Assert.Contains(page1.Anchors, a => a.Kind == PageAnchorKind.MusicCluster && a.InlineId == new InlineId("inl_c_sec2_2") && a.MusicSectionId == Sec2);

        AssertMatchesGolden("paginated_pushed_music", SerializeLayout(layout));
    }

    [Fact]
    public void Paginated_tall_element_terminates_with_diagnostic_and_continues_next_page()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var tallBlockId = new BlockId("blk_tall_decoration");
        var blocks = ImmutableArray.Create<DocumentBlock>(
            new FlowParagraph(
                new BlockId("blk_before_tall"),
                BodyStyleId,
                inlines: [new TextRun(new InlineId("inl_before"), "Intro", DocumentStyles.BuiltinTextStyleId)]),
            new DecorationBlock(tallBlockId, new AssetId("ast_tall"), 180.0, 800.0, altText: "SecretAltText"),
            new FlowParagraph(
                new BlockId("blk_after_tall"),
                BodyStyleId,
                inlines: [new TextRun(new InlineId("inl_after"), "After tall element", DocumentStyles.BuiltinTextStyleId)]));

        var snapshot = CreateSnapshot(blocks, styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.Equal(3, layout.Pages.Length);

        var diag = Assert.Single(layout.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutPageOverflow);
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.Equal(tallBlockId.Value, diag.SourceId);
        Assert.DoesNotContain("SecretAltText", diag.Message, StringComparison.Ordinal);

        var decImage = Assert.Single(layout.Pages[1].Images);
        Assert.Equal(tallBlockId, decImage.BlockId);
        Assert.Equal(800.0, decImage.BoundsPt.Height, 6);
        Assert.Equal(PageSettings.DefaultA4.TopMarginPt, decImage.BoundsPt.Top, 6);

        Assert.Contains(layout.Pages[2].Anchors, static a => a.BlockId == new BlockId("blk_after_tall"));

        AssertMatchesGolden("paginated_tall_element", SerializeLayout(layout));
    }

    [Fact]
    public void Paginated_long_paragraph_spanning_multiple_pages_preserves_spans_and_ids()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var inlines = ImmutableArray.CreateBuilder<InlineNode>();
        var textId = new InlineId("inl_long_text");
        var longText = string.Join(" ", Enumerable.Range(1, 220).Select(static i => $"word{i:D3}"));
        inlines.Add(new TextRun(textId, longText, DocumentStyles.BuiltinTextStyleId));
        inlines.Add(new SoftLineBreak(new InlineId("inl_long_br")));

        // Add enough clusters to reliably span 3+ A4 pages.
        for (var i = 1; i <= 140; i++)
        {
            inlines.Add(new NeumeCluster(
                new InlineId($"inl_long_c_{i:D3}"),
                i <= 70 ? Sec1 : Sec2,
                i % 2 == 0 ? new SignId("neume.petaste") : new SignId("neume.oligon"),
                lyrics: new LyricsAttachment("sil")));
        }

        var paraId = new BlockId("blk_long_para");
        var blocks = ImmutableArray.Create<DocumentBlock>(
            new FlowParagraph(paraId, BodyStyleId, inlines: inlines.ToImmutable()));

        var snapshot = CreateSnapshot(blocks, styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.True(layout.Pages.Length >= 3, $"Expected >= 3 pages, got {layout.Pages.Length}.");
        Assert.Empty(layout.Diagnostics);

        // Verify page indices, line indices, and content bounds.
        for (var p = 0; p < layout.Pages.Length; p++)
        {
            var page = layout.Pages[p];
            Assert.Equal(p, page.PageIndex);
            for (var l = 0; l < page.Lines.Length; l++)
            {
                var line = page.Lines[l];
                Assert.Equal(l, line.LineIndex);
                Assert.Equal(paraId, line.BlockId);
                Assert.True(line.BoundsPt.Top >= page.ContentBoundsPt.Top - 1e-6);
                Assert.True(line.BoundsPt.Bottom <= page.ContentBoundsPt.Bottom + 1e-6);
            }
        }

        // Verify contiguous grapheme spans across pages.
        var textFragments = layout.Pages
            .SelectMany(static p => p.Fragments)
            .Where(f => f.InlineId == textId)
            .ToArray();
        Assert.NotEmpty(textFragments);
        Assert.Equal(0, textFragments[0].GraphemeStartOffset);
        for (var i = 1; i < textFragments.Length; i++)
        {
            Assert.Equal(textFragments[i - 1].GraphemeEndOffset, textFragments[i].GraphemeStartOffset);
        }

        Assert.Equal(longText.Length, textFragments[^1].GraphemeEndOffset);

        // Verify all 140 original cluster anchors preserved with exact MusicSectionIds.
        var clusterAnchors = layout.Pages
            .SelectMany(static p => p.Anchors)
            .Where(static a => a.Kind == PageAnchorKind.MusicCluster)
            .ToArray();
        Assert.Equal(140, clusterAnchors.Length);
        Assert.Equal(70, clusterAnchors.Count(static a => a.MusicSectionId == Sec1));
        Assert.Equal(70, clusterAnchors.Count(static a => a.MusicSectionId == Sec2));

        AssertMatchesGolden("paginated_long_paragraph_spanning_pages", SerializeLayout(layout));
    }

    [Fact]
    public void Impossible_keep_chain_emits_diagnostic_and_makes_forward_progress()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        for (var i = 0; i < 25; i++)
        {
            blocks.Add(new FlowParagraph(
                new BlockId($"blk_keep_{i:D2}"),
                BodyStyleId,
                keepWithNext: true,
                inlines:
                [
                    new NeumeCluster(new InlineId($"inl_k_{i:D2}"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("pa")),
                ]));
        }

        var snapshot = CreateSnapshot(blocks.ToImmutable(), styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.True(layout.Pages.Length >= 2);
        var brokenDiag = Assert.Single(layout.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutKeepChainBroken);
        Assert.Equal(DiagnosticSeverity.Warning, brokenDiag.Severity);
        Assert.Equal("blk_keep_00", brokenDiag.SourceId);

        var placedBlocks = layout.Pages
            .SelectMany(static p => p.Anchors)
            .Where(static a => a.Kind == PageAnchorKind.Block)
            .Select(static a => a.BlockId.Value)
            .ToArray();
        Assert.Equal(25, placedBlocks.Length);
        for (var i = 0; i < 25; i++)
        {
            Assert.Equal($"blk_keep_{i:D2}", placedBlocks[i]);
        }
    }

    [Fact]
    public void MirrorMargins_alternates_left_margin_between_recto_and_verso_pages()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();
        var settings = new PageSettings(
            widthPt: 595.28,
            heightPt: 841.89,
            topMarginPt: 50.0,
            bottomMarginPt: 50.0,
            innerMarginPt: 72.0,
            outerMarginPt: 36.0,
            mirrorMargins: true);

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new FlowParagraph(new BlockId("blk_m0"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_m0"), "Recto", DocumentStyles.BuiltinTextStyleId)]),
            new PageBreakBlock(new BlockId("blk_mpb")),
            new FlowParagraph(new BlockId("blk_m1"), BodyStyleId, inlines: [new TextRun(new InlineId("inl_m1"), "Verso", DocumentStyles.BuiltinTextStyleId)]));

        var layout = engine.Layout(CreateSnapshot(blocks, styles), settings, TestContext.Current.CancellationToken).Value;

        Assert.Equal(2, layout.Pages.Length);
        Assert.Equal(72.0, layout.Pages[0].ContentBoundsPt.Left, 6);
        Assert.Equal(36.0, layout.Pages[1].ContentBoundsPt.Left, 6);
        Assert.Equal(layout.Pages[0].ContentBoundsPt.Width, layout.Pages[1].ContentBoundsPt.Width, 6);
        Assert.Equal(72.0, layout.Pages[0].Lines[0].BoundsPt.Left, 6);
        Assert.Equal(36.0, layout.Pages[1].Lines[0].BoundsPt.Left, 6);
    }

    [Fact]
    public void Diagnostic_order_is_deterministic_and_preserved_across_blocks()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new DecorationBlock(new BlockId("blk_1_wide"), new AssetId("ast_w"), 900.0, 20.0),
            new FlowParagraph(
                new BlockId("blk_2_tall"),
                BodyStyleId,
                keepWithNext: true,
                inlines: [new InlineImage(new InlineId("inl_tall_img"), new AssetId("ast_i"), 100.0, 800.0)]),
            new FlowParagraph(
                new BlockId("blk_3_after"),
                BodyStyleId,
                inlines: [new TextRun(new InlineId("inl_ok"), "ok", DocumentStyles.BuiltinTextStyleId)]));

        var snapshot = CreateSnapshot(blocks, styles);
        var layout = engine.Layout(snapshot, PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;

        Assert.True(layout.Diagnostics.Length >= 3);
        Assert.Equal(DiagnosticCodes.LayoutLineOverflow, layout.Diagnostics[0].Code);
        Assert.Equal("blk_1_wide", layout.Diagnostics[0].SourceId);
        Assert.Equal(DiagnosticCodes.LayoutKeepChainBroken, layout.Diagnostics[1].Code);
        Assert.Equal("blk_2_tall", layout.Diagnostics[1].SourceId);
        Assert.Equal(DiagnosticCodes.LayoutPageOverflow, layout.Diagnostics[2].Code);
        Assert.Equal("blk_2_tall", layout.Diagnostics[2].SourceId);
    }

    [Fact]
    public void Page_local_drawing_and_hit_test_representation_is_reusable()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();

        var clusterId = new InlineId("inl_hit_cluster");
        var compId = new ComponentId("cmp_hit_klasma");
        var textId = new InlineId("inl_hit_text");
        var paraId = new BlockId("blk_hit_page1");

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new PageBreakBlock(new BlockId("blk_hit_pb")),
            new FlowParagraph(
                paraId,
                BodyStyleId,
                inlines:
                [
                    new NeumeCluster(
                        clusterId,
                        Sec1,
                        new SignId("neume.petaste"),
                        [new SignComponent(compId, new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        lyrics: new LyricsAttachment("Κύριε"),
                        isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
                    new TextRun(textId, "alpha beta", DocumentStyles.BuiltinTextStyleId),
                ]));

        var layout = engine.Layout(CreateSnapshot(blocks, styles), PageSettings.DefaultA4, TestContext.Current.CancellationToken).Value;
        var page1 = layout.Pages[1];

        var clusterFrag = Assert.Single(page1.Fragments, f => f.InlineId == clusterId);
        var comp = Assert.Single(clusterFrag.Components);

        var compHit = LineHitTester.HitTest(page1, new PointPt(comp.BoundsPt.Left + 1.0, comp.BoundsPt.Top + 1.0));
        Assert.NotNull(compHit);
        Assert.Equal(HitTestKind.NeumeComponent, compHit.Kind);
        Assert.Equal(compId, compHit.ComponentId);

        var isonHit = LineHitTester.HitTest(page1, new PointPt(clusterFrag.IsonBoundsPt!.Value.Left + 1.0, clusterFrag.IsonBoundsPt.Value.Top + 1.0));
        Assert.NotNull(isonHit);
        Assert.Equal(HitTestKind.Ison, isonHit.Kind);

        var lyricsHit = LineHitTester.HitTest(page1, new PointPt(clusterFrag.LyricsBoundsPt!.Value.Left + 2.0, clusterFrag.LyricsBoundsPt.Value.Top + 2.0));
        Assert.NotNull(lyricsHit);
        Assert.Equal(HitTestKind.Lyrics, lyricsHit.Kind);

        var textFrag = Assert.Single(page1.Fragments, f => f.InlineId == textId);
        var textHit = LineHitTester.HitTest(page1, new PointPt(textFrag.OriginPt.X + 14.0, textFrag.BoundsPt.Top + 2.0));
        Assert.NotNull(textHit);
        Assert.Equal(HitTestKind.TextRun, textHit.Kind);
        Assert.Equal(2, textHit.GraphemeIndex);

        var caretRect = LineHitTester.ResolveCaretRectPt(page1, CaretPosition.InText(paraId, textId, 2));
        Assert.Equal(textFrag.OriginPt.X + 14.0, caretRect.Left, 6);
        Assert.Equal(textFrag.BoundsPt.Top, caretRect.Top, 6);
    }

    [Fact]
    public async Task Invalid_page_settings_and_cancellation_are_handled()
    {
        var engine = CreateEngine();
        var styles = CreateStyles();
        var snapshot = CreateSnapshot(ImmutableArray<DocumentBlock>.Empty, styles);

        var badSettings = new PageSettings(widthPt: 100.0, heightPt: 200.0, innerMarginPt: 60.0, outerMarginPt: 60.0);
        var failResult = engine.Layout(snapshot, badSettings, TestContext.Current.CancellationToken);
        Assert.True(failResult.IsFailure);
        Assert.Equal(DiagnosticCodes.DocInvalidPageSettings, failResult.Error.Code);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => engine.Layout(snapshot, PageSettings.DefaultA4, cts.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => engine.LayoutAsync(snapshot, PageSettings.DefaultA4, cancellationToken: cts.Token));
    }

    private static object SerializeLayout(LayoutSnapshot layout) => new
    {
        pageCount = layout.Pages.Length,
        diagnostics = layout.Diagnostics.Select(static d => new
        {
            code = d.Code,
            severity = d.Severity.ToString(),
            sourceId = d.SourceId,
        }).ToArray(),
        pages = layout.Pages.Select(static p => new
        {
            pageIndex = p.PageIndex,
            sizePt = new { width = Round3(p.SizePt.Width), height = Round3(p.SizePt.Height) },
            contentBoundsPt = SerializeRect(p.ContentBoundsPt),
            lineCount = p.Lines.Length,
            firstLineBoundsPt = p.Lines.IsEmpty ? null : SerializeRect(p.Lines[0].BoundsPt),
            lastLineBoundsPt = p.Lines.IsEmpty ? null : SerializeRect(p.Lines[^1].BoundsPt),
            imageCount = p.Images.Length,
            images = p.Images.Select(static img => new
            {
                kind = img.Kind.ToString(),
                blockId = img.BlockId.Value,
                inlineId = img.InlineId?.Value,
                assetId = img.AssetId.Value,
                boundsPt = SerializeRect(img.BoundsPt),
            }).ToArray(),
            anchorCount = p.Anchors.Length,
            firstAnchors = p.Anchors.Take(6).Select(static a => new
            {
                kind = a.Kind.ToString(),
                pageIndex = a.PageIndex,
                blockId = a.BlockId.Value,
                inlineId = a.InlineId?.Value,
                musicSectionId = a.MusicSectionId?.Value,
                headingLevel = a.HeadingLevel,
                boundsPt = SerializeRect(a.BoundsPt),
            }).ToArray(),
        }).ToArray(),
    };

    private static double Round3(double value)
        => Math.Round(value, 3, MidpointRounding.AwayFromZero);

    private static object SerializeRect(RectPt r) => new
    {
        x = Round3(r.X),
        y = Round3(r.Y),
        width = Round3(r.Width),
        height = Round3(r.Height),
        right = Round3(r.Right),
        bottom = Round3(r.Bottom),
    };

    private static void AssertMatchesGolden(string fixtureName, object payload)
    {
        var actualJson = JsonSerializer.Serialize(payload, GoldenJsonOptions).Replace("\r\n", "\n", StringComparison.Ordinal);
        var updateMode = string.Equals(Environment.GetEnvironmentVariable("BYZWRITE_UPDATE_GOLDENS"), "1", StringComparison.Ordinal);

        if (updateMode)
        {
            var sourcePath = ResolveSourceGoldenPath("S06.2", $"{fixtureName}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllText(sourcePath, actualJson + "\n");

            var binPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", "S06.2", $"{fixtureName}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(binPath)!);
            File.WriteAllText(binPath, actualJson + "\n");
            return;
        }

        var expectedPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", "S06.2", $"{fixtureName}.json");
        Assert.True(File.Exists(expectedPath), $"Missing golden file '{expectedPath}'. Run with BYZWRITE_UPDATE_GOLDENS=1 to generate.");

        var expectedJson = File.ReadAllText(expectedPath).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
        Assert.Equal(expectedJson, actualJson);
    }

    private static string ResolveSourceGoldenPath(string stageFolder, string fileName)
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir, "ByzWrite.sln")))
            {
                return Path.Combine(dir, "tests", "ByzWrite.UnitTests", "Fixtures", "Golden", stageFolder, fileName);
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing ByzWrite.sln.");
    }

    private static DocumentSnapshot CreateSnapshot(ImmutableArray<DocumentBlock> blocks, DocumentStyles styles)
    {
        var sections = ImmutableArray.Create(
            MusicSection.CreateDefault(Sec1, "Section 1"),
            MusicSection.CreateDefault(Sec2, "Section 2"));

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s06_2"),
            new DocumentMetadata(title: "S06.2 Test"),
            PageSettings.DefaultA4,
            styles,
            sections,
            blocks);

        return DocumentSnapshot.CreateInitial(doc);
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
                    spaceBeforePt: 10.0,
                    spaceAfterPt: 4.0,
                    defaultTextStyleId: DocumentStyles.BuiltinTextStyleId,
                    defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId)),
        };
    }

    private static DocumentLayoutEngine CreateEngine()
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
            [
                new SignMapping(new SignId("neume.oligon"), new GlyphRef("sub", glyphId: 49), PlacementMode.Advance),
                new SignMapping(new SignId("neume.petaste"), new GlyphRef("sub", glyphId: 50), PlacementMode.Advance),
                new SignMapping(new SignId("martyria.pa_note"), new GlyphRef("sub", glyphId: 51), PlacementMode.Advance),
                new SignMapping(new SignId("martyria.pa_sign"), new GlyphRef("sub", glyphId: 52), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("time.klasma"), new GlyphRef("sub", glyphId: 97), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("quality.psifiston"), new GlyphRef("sub", glyphId: 98), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("ison.ni"), new GlyphRef("sub", glyphId: 99), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
            ]);

        var resolver = new FakeFontResolver(profile);
        var shaper = new FakeTextShaper();
        var composer = new ClusterComposer(resolver, new FakeGlyphMetrics(), shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        return new DocumentLayoutEngine(resolver, lineEngine);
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

    private sealed class FakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
        {
            var id = (uint)(glyphRef.GlyphId ?? 1);
            var bounds = id switch
            {
                50 => new RectPt(0, -26, 12, 8),
                51 => new RectPt(0, -24, 10, 6),
                52 => new RectPt(0, -34, 8, 6),
                97 => new RectPt(0, -34, 8, 6),
                98 => new RectPt(0, -14, 10, 6),
                99 => new RectPt(0, -44, 10, 8),
                _ => new RectPt(0, -23, 12, 4),
            };
            return Result.Ok(new NotationGlyphMetrics(id, 12.0, bounds));
        }
    }

    private sealed class FakeTextShaper : ITextShaper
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
