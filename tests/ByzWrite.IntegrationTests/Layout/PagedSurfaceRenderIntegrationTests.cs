using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class PagedSurfaceRenderIntegrationTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");

    [Fact]
    public async Task Cache_stays_bounded_records_hits_evicts_lru_and_invalidates_on_key_changes()
    {
        using var resolver = new DefaultFontResolver();
        var (engine, renderer) = CreateEngineAndRenderer(resolver);

        var snapshot = await BuildLongBookLayoutAsync(engine, pageCount: 205);
        Assert.True(snapshot.Pages.Length >= 205, $"Expected >= 205 pages, got {snapshot.Pages.Length}.");

        using var cache = new SkiaPagePictureCache(renderer, maxCachedPages: 8);
        var options = new PageRenderOptions(
            ClearBackground: true,
            BackgroundColorHex: "#FFFFFF",
            DrawPageBorder: true);

        // Traverse 30 distinct pages across the 205+ page book.
        for (var i = 0; i < 30; i++)
        {
            var pageIndex = (i * 7) % snapshot.Pages.Length;
            var prep = cache.PreparePage(snapshot, snapshot.Pages[pageIndex], options);
            Assert.True(prep.IsSuccess, prep.IsFailure ? prep.Error.Message : string.Empty);

            var metrics = cache.GetMetrics();
            Assert.True(metrics.CachedPageCount <= metrics.MaxCachedPages);
        }

        var afterSweep = cache.GetMetrics();
        Assert.Equal(8, afterSweep.CachedPageCount);
        Assert.Equal(30, afterSweep.MissCount);
        Assert.Equal(22, afterSweep.EvictionCount);

        // Revisiting an MRU page must hit the cache.
        var lastPageIndex = (29 * 7) % snapshot.Pages.Length;
        var revisit = cache.PreparePage(snapshot, snapshot.Pages[lastPageIndex], options);
        Assert.True(revisit.IsSuccess);
        Assert.Equal(1, cache.GetMetrics().HitCount);

        // Changing revision, font fingerprint, render options, or resource version must miss.
        var rev2Snapshot = snapshot with { Revision = new DocumentRevision(snapshot.Revision.Value + 1) };
        Assert.True(cache.PreparePage(rev2Snapshot, rev2Snapshot.Pages[lastPageIndex], options).IsSuccess);
        Assert.Equal(31, cache.GetMetrics().MissCount);

        var altFontVersions = snapshot.FontProfileVersions.SetItem(new FontProfileId("profile.alt"), "9.9.9");
        var altFontSnapshot = snapshot with { FontProfileVersions = altFontVersions };
        Assert.True(cache.PreparePage(altFontSnapshot, altFontSnapshot.Pages[lastPageIndex], options).IsSuccess);
        Assert.Equal(32, cache.GetMetrics().MissCount);

        var altOptions = options with { DrawContentMarginGuide = true };
        Assert.True(cache.PreparePage(snapshot, snapshot.Pages[lastPageIndex], altOptions).IsSuccess);
        Assert.Equal(33, cache.GetMetrics().MissCount);

        Assert.True(cache.PreparePage(snapshot, snapshot.Pages[lastPageIndex], options, resourceVersion: "res-v2").IsSuccess);
        Assert.Equal(34, cache.GetMetrics().MissCount);
    }

    [Fact]
    public async Task Headless_viewport_png_matches_direct_page_render_across_first_middle_last_pages_and_zoom_dpi()
    {
        using var resolver = new DefaultFontResolver();
        var (engine, renderer) = CreateEngineAndRenderer(resolver);

        var snapshot = await BuildLongBookLayoutAsync(engine, pageCount: 205);
        Assert.True(snapshot.Pages.Length >= 205, $"Expected >= 205 pages, got {snapshot.Pages.Length}.");

        var renderOptions = new PageRenderOptions(
            ClearBackground: true,
            BackgroundColorHex: "#FFFFFF",
            DrawPageBorder: true,
            PageBorderColorHex: "#CBD5E1",
            PageBorderThicknessPt: 0.75);

        using var cache = new SkiaPagePictureCache(renderer, maxCachedPages: 6);
        var painter = new SkiaPagedSurfacePainter(cache, renderOptions);
        var viewportIndex = PageViewportIndex.Build(snapshot, new PageViewportLayoutOptions(pageGapPt: 16.0, viewportPaddingPt: 20.0));

        int[] targetPages = [0, snapshot.Pages.Length / 2, snapshot.Pages.Length - 1];
        (double Zoom, double Dpi)[] viewConfigs =
        [
            (0.75, 96.0),
            (1.0, 96.0),
            (1.0, 144.0),
            (1.5, 192.0),
        ];

        const double surfaceWidthDip = 1280.0;

        foreach (var (zoom, dpi) in viewConfigs)
        {
            var dipScale = dpi / 96.0;
            var ptToPxScale = (dpi / 72.0) * zoom;

            foreach (var pageIndex in targetPages)
            {
                var page = snapshot.Pages[pageIndex];
                var pageRectDip = viewportIndex.GetPageRectDip(pageIndex, zoom, surfaceWidthDip);

                // Place viewport so the target page sits at exact pixel (0, 0) in the rendered viewport PNG.
                var viewportDip = new ViewportRectDip(pageRectDip.X, pageRectDip.Y, pageRectDip.Width, pageRectDip.Height);
                var viewportPngResult = painter.RenderViewportToPng(
                    snapshot,
                    viewportIndex,
                    viewportDip,
                    surfaceWidthDip,
                    zoom,
                    dpi,
                    overscanPages: 1,
                    backdropColorHex: "#FFFFFF");
                Assert.True(viewportPngResult.IsSuccess, viewportPngResult.IsFailure ? viewportPngResult.Error.Message : string.Empty);

                var directPngResult = renderer.RenderPageToPng(page, dpi: dpi * zoom, renderOptions);
                Assert.True(directPngResult.IsSuccess, directPngResult.IsFailure ? directPngResult.Error.Message : string.Empty);

                var report = PngImageComparer.Compare(directPngResult.Value, viewportPngResult.Value, channelTolerance: 2);
                Assert.True(report.MatchesSize, $"Size mismatch for page {pageIndex} at zoom={zoom}, dpi={dpi}: {report.Width}x{report.Height}.");
                Assert.True(report.MaxChannelDelta <= 12, $"MaxChannelDelta {report.MaxChannelDelta} > 12 for page {pageIndex} at zoom={zoom}, dpi={dpi}.");
                Assert.True(report.PercentPixelsAboveTolerance < 1.0, $"PercentPixelsAboveTolerance {report.PercentPixelsAboveTolerance:F3}% >= 1.0% for page {pageIndex} at zoom={zoom}, dpi={dpi}.");
                Assert.True(report.PrimaryInkPixelCount > 100, $"Expected primary ink pixels on page {pageIndex}, got {report.PrimaryInkPixelCount}.");

                // Verify projected cluster geometry actually contains dark ink pixels.
                var cluster = page.Fragments.FirstOrDefault(static f => f.Kind == LineFragmentKind.NeumeCluster);
                if (cluster is not null)
                {
                    using var bitmap = SKBitmap.Decode(viewportPngResult.Value);
                    Assert.NotNull(bitmap);
                    var x0 = Math.Clamp((int)Math.Floor(cluster.CoreBoundsPt.Left * ptToPxScale) - 1, 0, bitmap.Width - 1);
                    var y0 = Math.Clamp((int)Math.Floor(cluster.CoreBoundsPt.Top * ptToPxScale) - 1, 0, bitmap.Height - 1);
                    var x1 = Math.Clamp((int)Math.Ceiling(cluster.CoreBoundsPt.Right * ptToPxScale) + 1, 0, bitmap.Width - 1);
                    var y1 = Math.Clamp((int)Math.Ceiling(cluster.CoreBoundsPt.Bottom * ptToPxScale) + 1, 0, bitmap.Height - 1);

                    var hasInk = false;
                    for (var y = y0; y <= y1 && !hasInk; y++)
                    {
                        for (var x = x0; x <= x1; x++)
                        {
                            var px = bitmap.GetPixel(x, y);
                            if (px.Red < 230 || px.Green < 230 || px.Blue < 230)
                            {
                                hasInk = true;
                                break;
                            }
                        }
                    }

                    Assert.True(hasInk, $"Expected ink inside projected cluster bounds on page {pageIndex} (zoom={zoom}, dpi={dpi}, dipScale={dipScale}).");
                }
            }
        }

        Assert.True(cache.GetMetrics().CachedPageCount <= cache.MaxCachedPages);
        Assert.True(cache.GetMetrics().EvictionCount >= 0);
    }

    private static (DocumentLayoutEngine Engine, SkiaDisplayListRenderer Renderer) CreateEngineAndRenderer(DefaultFontResolver resolver)
    {
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        return (new DocumentLayoutEngine(resolver, lineEngine), new SkiaDisplayListRenderer(resolver));
    }

    private static async Task<LayoutSnapshot> BuildLongBookLayoutAsync(DocumentLayoutEngine engine, int pageCount)
    {
        var styles = MixedRowGoldenTests.CreateTestStyles();
        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>(pageCount * 2);

        for (var i = 0; i < pageCount; i++)
        {
            if (i > 0)
            {
                blocks.Add(new PageBreakBlock(new BlockId($"blk_pb_{i:D3}")));
            }

            if (i == 0 || i == pageCount / 2 || i == pageCount - 1)
            {
                blocks.Add(new FlowParagraph(
                    new BlockId($"blk_rich_{i:D3}"),
                    DocumentStyles.BuiltinParagraphStyleId,
                    headingLevel: 1,
                    inlines:
                    [
                        new TextRun(new InlineId($"inl_h_{i:D3}"), $"Page {i + 1} — Glas 1", DocumentStyles.BuiltinTextStyleId),
                        new SoftLineBreak(new InlineId($"inl_br_{i:D3}")),
                        new NeumeCluster(
                            new InlineId($"inl_c1_{i:D3}"),
                            Sec1,
                            new SignId("neume.oligon"),
                            [new SignComponent(new ComponentId($"cmp_{i:D3}"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: new LyricsAttachment("Κύριε", language: "el")),
                        new NeumeCluster(
                            new InlineId($"inl_c2_{i:D3}"),
                            Sec1,
                            new SignId("neume.petaste"),
                            lyrics: new LyricsAttachment("miluiește", language: "ro"),
                            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))),
                        new TextRun(new InlineId($"inl_t_{i:D3}"), " (ăâîșț)", DocumentStyles.BuiltinTextStyleId),
                    ]));
            }
            else
            {
                blocks.Add(new FlowParagraph(
                    new BlockId($"blk_p_{i:D3}"),
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines:
                    [
                        new NeumeCluster(new InlineId($"inl_s_{i:D3}"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Pa")),
                        new TextRun(new InlineId($"inl_st_{i:D3}"), $" Page {i + 1}", DocumentStyles.BuiltinTextStyleId),
                    ]));
            }
        }

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s06_3_200p"),
            new DocumentMetadata(title: "S06.3 200+ Page Test Book"),
            PageSettings.DefaultA4,
            styles,
            [MusicSection.CreateDefault(Sec1, "Main")],
            blocks.ToImmutable());

        var result = await engine.LayoutAsync(
            DocumentSnapshot.CreateInitial(doc),
            PageSettings.DefaultA4,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);
        return result.Value;
    }
}
