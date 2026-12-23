using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class PageViewportIndexTests
{
    [Fact]
    public void Build_220_pages_computes_deterministic_slots_and_total_height()
    {
        var pages = CreateSyntheticPages(220, PageSettings.DefaultA4.WidthPt, PageSettings.DefaultA4.HeightPt);
        var options = new PageViewportLayoutOptions(pageGapPt: 16.0, viewportPaddingPt: 20.0);

        var index = PageViewportIndex.Build(pages, options);

        Assert.Equal(220, index.PageCount);
        Assert.Equal(PageSettings.DefaultA4.WidthPt, index.MaxPageWidthPt, 6);
        Assert.Equal(20.0, index.Slots[0].TopPt, 6);
        Assert.Equal(20.0 + PageSettings.DefaultA4.HeightPt + 16.0, index.Slots[1].TopPt, 6);

        var expectedTotalHeightPt = (2.0 * 20.0) + (220 * PageSettings.DefaultA4.HeightPt) + (219 * 16.0);
        Assert.Equal(expectedTotalHeightPt, index.TotalHeightPt, 6);
    }

    [Fact]
    public void Build_supports_variable_page_heights()
    {
        var pages = ImmutableArray.Create(
            new PageLayout(0, new SizePt(500.0, 400.0), ImmutableArray<LineLayout>.Empty),
            new PageLayout(1, new SizePt(600.0, 900.0), ImmutableArray<LineLayout>.Empty),
            new PageLayout(2, new SizePt(450.0, 300.0), ImmutableArray<LineLayout>.Empty));

        var index = PageViewportIndex.Build(pages, new PageViewportLayoutOptions(pageGapPt: 10.0, viewportPaddingPt: 15.0));

        Assert.Equal(600.0, index.MaxPageWidthPt, 6);
        Assert.Equal(15.0, index.Slots[0].TopPt, 6);
        Assert.Equal(425.0, index.Slots[1].TopPt, 6);
        Assert.Equal(1335.0, index.Slots[2].TopPt, 6);
        Assert.Equal(1650.0, index.TotalHeightPt, 6);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.75)]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void GetVisiblePageRange_with_overscan_stays_bounded_across_first_middle_and_last_pages(double zoom)
    {
        const int totalPages = 220;
        const int overscan = 1;
        var pages = CreateSyntheticPages(totalPages, PageSettings.DefaultA4.WidthPt, PageSettings.DefaultA4.HeightPt);
        var index = PageViewportIndex.Build(pages, new PageViewportLayoutOptions(pageGapPt: 16.0, viewportPaddingPt: 20.0));
        var scale = ViewportCoordinateTransform.DipPerPt * zoom;
        var viewportHeightDip = 720.0;

        int[] targets = [0, 110, totalPages - 1];
        foreach (var targetPage in targets)
        {
            var topDip = index.Slots[targetPage].TopPt * scale;
            var range = index.GetVisiblePageRange(topDip, topDip + viewportHeightDip, zoom, overscan);

            Assert.False(range.IsEmpty);
            Assert.InRange(targetPage, range.FirstVisiblePageIndex, range.LastVisiblePageIndex);
            Assert.InRange(targetPage, range.FirstRenderPageIndex, range.LastRenderPageIndex);
            Assert.Equal(Math.Max(0, range.FirstVisiblePageIndex - overscan), range.FirstRenderPageIndex);
            Assert.Equal(Math.Min(totalPages - 1, range.LastVisiblePageIndex + overscan), range.LastRenderPageIndex);
            Assert.True(range.RenderCount <= range.VisibleCount + (overscan * 2));
            Assert.True(range.ToRenderIndices().Length == range.RenderCount);
        }
    }

    [Fact]
    public void GetVisiblePageRange_handles_empty_outside_and_gap_viewports()
    {
        var emptyIndex = PageViewportIndex.Build(ImmutableArray<PageLayout>.Empty);
        Assert.Equal(VisiblePageRange.Empty, emptyIndex.GetVisiblePageRange(0.0, 500.0, 1.0, 1));

        var pages = CreateSyntheticPages(5, 500.0, 700.0);
        var index = PageViewportIndex.Build(pages, new PageViewportLayoutOptions(pageGapPt: 40.0, viewportPaddingPt: 20.0));
        var scale = ViewportCoordinateTransform.DipPerPt;

        // Completely above and below total content height.
        Assert.Equal(VisiblePageRange.Empty, index.GetVisiblePageRange(-100.0, -1.0, 1.0, 1));
        var totalDip = index.GetTotalHeightDip(1.0);
        Assert.Equal(VisiblePageRange.Empty, index.GetVisiblePageRange(totalDip + 1.0, totalDip + 200.0, 1.0, 1));

        // Purely inside the inter-page gap between page 1 and page 2.
        var gapStartDip = (index.Slots[1].BottomPt + 5.0) * scale;
        var gapEndDip = (index.Slots[1].BottomPt + 30.0) * scale;
        var gapRange = index.GetVisiblePageRange(gapStartDip, gapEndDip, 1.0, overscanPages: 1);
        Assert.False(gapRange.IsEmpty);
        Assert.Equal(1, gapRange.VisibleCount);
        Assert.InRange(gapRange.FirstVisiblePageIndex, 1, 2);
        Assert.True(gapRange.RenderCount <= 3);
    }

    [Fact]
    public void Coordinate_round_trip_and_hit_test_dip_resolve_exact_page_and_fragment()
    {
        var blockId = new BlockId("blk_p2");
        var inlineId = new InlineId("inl_p2_c1");
        var clusterBounds = new RectPt(80.0, 120.0, 36.0, 28.0);
        var fragment = new LineFragment(
            LineFragmentKind.NeumeCluster,
            blockId,
            inlineId,
            originPt: new PointPt(80.0, 140.0),
            boundsPt: clusterBounds,
            coreBoundsPt: clusterBounds,
            advanceWidthPt: 36.0,
            baseSignId: new SignId("neume.oligon"));

        var pages = ImmutableArray.Create(
            new PageLayout(0, PageSettings.DefaultA4.WidthPt > 0 ? new SizePt(595.28, 841.89) : default, ImmutableArray<LineLayout>.Empty),
            new PageLayout(1, new SizePt(595.28, 841.89), ImmutableArray<LineLayout>.Empty),
            new PageLayout(2, new SizePt(595.28, 841.89), ImmutableArray<LineLayout>.Empty, fragments: [fragment]));

        var snapshot = new LayoutSnapshot(
            new DocumentRevision(1),
            ImmutableDictionary<FontProfileId, string>.Empty,
            pages,
            new HitTestIndex(ImmutableArray<HitTestTarget>.Empty));

        var index = PageViewportIndex.Build(snapshot);
        var targetPt = new PointPt(clusterBounds.Left + 18.0, clusterBounds.Top + 14.0);
        double[] zooms = [0.75, 1.0, 1.5];

        foreach (var zoom in zooms)
        {
            const double surfaceWidthDip = 1280.0;
            var dip = index.PagePointPtToDip(2, targetPt, zoom, surfaceWidthDip);
            var back = index.DipToPagePointPt(dip.X, dip.Y, zoom, surfaceWidthDip);

            Assert.NotNull(back);
            Assert.True(back.IsInsidePageBounds);
            Assert.Equal(2, back.PageIndex);
            Assert.Equal(targetPt.X, back.PagePointPt.X, 6);
            Assert.Equal(targetPt.Y, back.PagePointPt.Y, 6);

            var hit = index.HitTestDip(snapshot, dip.X, dip.Y, zoom, surfaceWidthDip);
            Assert.NotNull(hit);
            Assert.Equal(2, hit.PageIndex);
            Assert.Equal(inlineId, hit.LineHit.InlineId);
            Assert.Equal(HitTestKind.NeumeCluster, hit.LineHit.Kind);
        }
    }

    private static ImmutableArray<PageLayout> CreateSyntheticPages(int count, double widthPt, double heightPt)
    {
        var builder = ImmutableArray.CreateBuilder<PageLayout>(count);
        var size = new SizePt(widthPt, heightPt);
        for (var i = 0; i < count; i++)
        {
            builder.Add(new PageLayout(i, size, ImmutableArray<LineLayout>.Empty));
        }

        return builder.MoveToImmutable();
    }
}
