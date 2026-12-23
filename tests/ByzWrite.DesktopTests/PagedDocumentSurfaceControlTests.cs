using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PagedDocumentSurfaceControlTests
{
    [AvaloniaFact]
    public async Task Paged_surface_scrolls_205_pages_with_bounded_painted_and_cached_counts()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var layoutEngine = provider.GetRequiredService<ILayoutEngine>();
        var painter = provider.GetRequiredService<IPagedSurfacePainter>();

        var snapshot = await Build205PageLayoutAsync(layoutEngine);
        Assert.True(snapshot.Pages.Length >= 205, $"Expected >= 205 pages, got {snapshot.Pages.Length}.");

        var control = new PagedDocumentSurfaceControl
        {
            LayoutSnapshot = snapshot,
            Painter = painter,
            ZoomFactor = 1.0,
            OverscanPages = 1,
        };

        var scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = control,
        };

        var window = new Window
        {
            Width = 1024,
            Height = 768,
            Content = scrollViewer,
        };

        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            window.CaptureRenderedFrame();

            // Must use a page index and custom Skia draw op rather than child controls per glyph/page.
            Assert.Empty(control.GetVisualChildren());

            int[] samplePages = [0, 15, 35, 55, 75, 95, 102, 125, 145, 165, 185, 195, snapshot.Pages.Length - 1];
            double[] zooms = [0.75, 1.0, 1.5];

            foreach (var zoom in zooms)
            {
                control.ZoomFactor = zoom;
                scrollViewer.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                foreach (var pageIndex in samplePages)
                {
                    var targetOffset = control.GetScrollOffsetForPage(pageIndex);
                    Assert.NotNull(targetOffset);

                    scrollViewer.Offset = targetOffset.Value;
                    control.InvalidateVisual();
                    scrollViewer.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    window.CaptureRenderedFrame();

                    Assert.Contains(pageIndex, control.LastPaintedPageIndices);
                    Assert.True(
                        control.LastPaintedPageCount <= control.LastVisibleRange.VisibleCount + (control.OverscanPages * 2),
                        $"Painted count {control.LastPaintedPageCount} exceeded visible + overscan bounds.");
                    Assert.True(
                        control.LastPaintedPageCount <= 6,
                        $"Expected bounded painted page count <= 6 out of {snapshot.Pages.Length}, got {control.LastPaintedPageCount} at zoom={zoom}, page={pageIndex}.");

                    var metrics = control.CurrentCacheMetrics;
                    Assert.NotNull(metrics);
                    Assert.True(
                        metrics.CachedPageCount <= metrics.MaxCachedPages,
                        $"CachedPageCount {metrics.CachedPageCount} exceeded MaxCachedPages {metrics.MaxCachedPages}.");
                }
            }

            var finalMetrics = control.CurrentCacheMetrics;
            Assert.NotNull(finalMetrics);
            Assert.True(finalMetrics.EvictionCount > 0, "Expected LRU cache evictions after scrolling across 205+ pages.");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Paged_surface_hit_tests_and_renders_viewport_png_consistently_across_zoom_and_dpi()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var layoutEngine = provider.GetRequiredService<ILayoutEngine>();
        var painter = provider.GetRequiredService<IPagedSurfacePainter>();

        var snapshot = await Build205PageLayoutAsync(layoutEngine);
        var control = new PagedDocumentSurfaceControl
        {
            LayoutSnapshot = snapshot,
            Painter = painter,
            ZoomFactor = 1.0,
            OverscanPages = 1,
        };

        var scrollViewer = new ScrollViewer
        {
            Content = control,
        };

        var window = new Window
        {
            Width = 1024,
            Height = 768,
            Content = scrollViewer,
        };

        window.Show();
        try
        {
            int[] targetPages = [0, snapshot.Pages.Length / 2, snapshot.Pages.Length - 1];
            double[] zooms = [0.75, 1.0, 1.5];
            double[] dpiScales = [1.0, 1.5, 2.0];

            foreach (var zoom in zooms)
            {
                control.ZoomFactor = zoom;
                scrollViewer.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                foreach (var pageIndex in targetPages)
                {
                    var page = snapshot.Pages[pageIndex];
                    var cluster = page.Fragments.First(static f => f.Kind == LineFragmentKind.NeumeCluster);
                    var targetPt = new PointPt(
                        cluster.CoreBoundsPt.Left + (cluster.CoreBoundsPt.Width * 0.25),
                        cluster.CoreBoundsPt.Top + (cluster.CoreBoundsPt.Height * 0.5));

                    var expectedHit = LineHitTester.HitTest(page, targetPt);
                    Assert.NotNull(expectedHit);

                    var surfaceWidthDip = control.Bounds.Width > 0 ? control.Bounds.Width : control.DesiredSize.Width;
                    var dip = control.ViewportIndex.PagePointPtToDip(pageIndex, targetPt, zoom, surfaceWidthDip);
                    var dipHit = control.HitTestDip(new Point(dip.X, dip.Y));

                    Assert.NotNull(dipHit);
                    Assert.Equal(pageIndex, dipHit.PageIndex);
                    Assert.Equal(expectedHit, dipHit.LineHit);

                    foreach (var dpiScale in dpiScales)
                    {
                        var pxHit = control.HitTestPhysicalPixel(dip.X * dpiScale, dip.Y * dpiScale, dpiScale);
                        Assert.NotNull(pxHit);
                        Assert.Equal(pageIndex, pxHit.PageIndex);
                        Assert.Equal(expectedHit, pxHit.LineHit);
                    }

                    // Validate rendered viewport PNG geometry against direct page PNG.
                    var pageRectDip = control.GetPageRectDip(pageIndex);
                    Assert.NotNull(pageRectDip);
                    control.ExplicitViewportDip = pageRectDip.Value;

                    const double dpi = 96.0;
                    var viewportPngResult = control.RenderCurrentViewportToPng(dpi);
                    Assert.True(viewportPngResult.IsSuccess, viewportPngResult.IsFailure ? viewportPngResult.Error.Message : string.Empty);

                    var directPagePngResult = painter.RenderPageToPng(snapshot, page, dpi * zoom);
                    Assert.True(directPagePngResult.IsSuccess, directPagePngResult.IsFailure ? directPagePngResult.Error.Message : string.Empty);

                    using var actualBitmap = SKBitmap.Decode(viewportPngResult.Value);
                    using var expectedBitmap = SKBitmap.Decode(directPagePngResult.Value);
                    Assert.NotNull(actualBitmap);
                    Assert.NotNull(expectedBitmap);
                    Assert.Equal(expectedBitmap.Width, actualBitmap.Width);
                    Assert.Equal(expectedBitmap.Height, actualBitmap.Height);

                    // Compare interior pixels (excluding the 1px outer seam where the #E2E8F0 viewport
                    // backdrop meets the fractional point-sized page edge).
                    var maxDelta = 0;
                    var diffCount = 0;
                    var innerWidth = Math.Max(1, actualBitmap.Width - 2);
                    var innerHeight = Math.Max(1, actualBitmap.Height - 2);
                    var total = innerWidth * innerHeight;
                    for (var y = 1; y < actualBitmap.Height - 1; y++)
                    {
                        for (var x = 1; x < actualBitmap.Width - 1; x++)
                        {
                            var e = expectedBitmap.GetPixel(x, y);
                            var a = actualBitmap.GetPixel(x, y);
                            var delta = Math.Max(
                                Math.Max(Math.Abs(e.Red - a.Red), Math.Abs(e.Green - a.Green)),
                                Math.Max(Math.Abs(e.Blue - a.Blue), Math.Abs(e.Alpha - a.Alpha)));
                            if (delta > maxDelta)
                            {
                                maxDelta = delta;
                            }

                            if (delta > 2)
                            {
                                diffCount++;
                            }
                        }
                    }

                    Assert.True(maxDelta <= 12, $"Max pixel delta {maxDelta} exceeded 12 on page {pageIndex} at zoom={zoom}.");
                    Assert.True((diffCount * 100.0) / total < 1.0, $"Diff percentage exceeded 1.0% on page {pageIndex} at zoom={zoom}.");
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task<LayoutSnapshot> Build205PageLayoutAsync(ILayoutEngine layoutEngine)
    {
        var sec = new MusicSectionId("sec_1");
        const int pageCount = 205;
        var styles = CreateStyles();
        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>(pageCount * 2);

        for (var i = 0; i < pageCount; i++)
        {
            if (i > 0)
            {
                blocks.Add(new PageBreakBlock(new BlockId($"blk_dpb_{i:D3}")));
            }

            blocks.Add(new FlowParagraph(
                new BlockId($"blk_dp_{i:D3}"),
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new NeumeCluster(
                        new InlineId($"inl_dc_{i:D3}"),
                        sec,
                        i % 2 == 0 ? new SignId("neume.oligon") : new SignId("neume.petaste"),
                        lyrics: new LyricsAttachment("Κύ", language: "el")),
                    new TextRun(
                        new InlineId($"inl_dt_{i:D3}"),
                        $" Page {i + 1}",
                        DocumentStyles.BuiltinTextStyleId),
                ]));
        }

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s06_3_desktop_205p"),
            new DocumentMetadata(title: "Desktop 205 Page Fixture"),
            PageSettings.DefaultA4,
            styles,
            [MusicSection.CreateDefault(sec, "Main")],
            blocks.ToImmutable());

        var result = await layoutEngine.LayoutAsync(
            DocumentSnapshot.CreateInitial(doc),
            PageSettings.DefaultA4,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);
        return result.Value;
    }

    private static DocumentStyles CreateStyles()
        => new(
            [
                new ParagraphStyle(
                    DocumentStyles.BuiltinParagraphStyleId,
                    "Body",
                    ParagraphAlignment.Left,
                    defaultTextStyleId: DocumentStyles.BuiltinTextStyleId,
                    defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId),
            ],
            [
                new TextStyle(DocumentStyles.BuiltinTextStyleId, "Body Text", "Times New Roman", 11.0, "#1A1A1A"),
                new TextStyle(DocumentStyles.BuiltinLyricsTextStyleId, "Lyrics", "Times New Roman", 10.0, "#1F2937"),
            ],
            [
                new MusicStyle(
                    DocumentStyles.BuiltinMusicStyleId,
                    "Default Chant",
                    FontProfileId.DefaultEzPsaltica,
                    22.0,
                    lyricsTextStyleId: DocumentStyles.BuiltinLyricsTextStyleId),
            ],
            DocumentStyles.BuiltinParagraphStyleId,
            DocumentStyles.BuiltinTextStyleId,
            DocumentStyles.BuiltinMusicStyleId);
}
