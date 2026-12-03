using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class LineHitTesterTests
{
    private static readonly BlockId ParaId = new("blk_hit");
    private static readonly InlineId ClusterId = new("inl_cluster");
    private static readonly InlineId TextId = new("inl_text");
    private static readonly ComponentId CompId = new("cmp_klasma");

    [Fact]
    public void HitTest_distinguishes_component_ison_lyrics_cluster_and_text_grapheme()
    {
        var layout = CreateSyntheticLine();

        // Component hit
        var compHit = LineHitTester.HitTest(layout, new PointPt(12, 5));
        Assert.NotNull(compHit);
        Assert.Equal(HitTestKind.NeumeComponent, compHit.Kind);
        Assert.Equal(CompId, compHit.ComponentId);
        Assert.Equal(ClusterId, compHit.InlineId);

        // Ison hit
        var isonHit = LineHitTester.HitTest(layout, new PointPt(15, -5));
        Assert.NotNull(isonHit);
        Assert.Equal(HitTestKind.Ison, isonHit.Kind);
        Assert.Equal(new SignId("ison.ni"), isonHit.SignId);

        // Lyrics hit
        var lyricsHit = LineHitTester.HitTest(layout, new PointPt(15, 32));
        Assert.NotNull(lyricsHit);
        Assert.Equal(HitTestKind.Lyrics, lyricsHit.Kind);
        Assert.Equal(ClusterId, lyricsHit.InlineId);

        // Cluster core hit (left half -> BeforeInline, right half -> AfterInline)
        var coreLeft = LineHitTester.HitTest(layout, new PointPt(12, 18));
        Assert.NotNull(coreLeft);
        Assert.Equal(HitTestKind.NeumeCluster, coreLeft.Kind);
        Assert.Equal(CaretPosition.BeforeInline(ParaId, ClusterId), coreLeft.CaretPosition);

        var coreRight = LineHitTester.HitTest(layout, new PointPt(24, 18));
        Assert.NotNull(coreRight);
        Assert.Equal(HitTestKind.NeumeCluster, coreRight.Kind);
        Assert.Equal(CaretPosition.AfterInline(ParaId, ClusterId), coreRight.CaretPosition);

        // Text hit -> exact grapheme boundary
        var textHit = LineHitTester.HitTest(layout, new PointPt(49, 18));
        Assert.NotNull(textHit);
        Assert.Equal(HitTestKind.TextRun, textHit.Kind);
        Assert.Equal(TextId, textHit.InlineId);
        Assert.Equal(1, textHit.GraphemeIndex);
        Assert.Equal(CaretPosition.InText(ParaId, TextId, 1), textHit.CaretPosition);
    }

    [Theory]
    [InlineData(0.75, 96.0)]
    [InlineData(1.00, 96.0)]
    [InlineData(1.50, 96.0)]
    [InlineData(0.75, 144.0)]
    [InlineData(1.00, 144.0)]
    [InlineData(1.50, 192.0)]
    public void Coordinate_transform_and_hit_test_are_invariant_across_zoom_and_dpi(
        double zoomFactor,
        double dpi)
    {
        var layout = CreateSyntheticLine();
        var padding = new PointPt(8.0, 8.0);

        var canonicalPoints = new[]
        {
            new PointPt(12, 5),   // component
            new PointPt(15, -5),  // ison
            new PointPt(15, 32),  // lyrics
            new PointPt(24, 18),  // cluster
            new PointPt(49, 18),  // text
        };

        foreach (var targetPt in canonicalPoints)
        {
            var expected = LineHitTester.HitTest(layout, targetPt);
            Assert.NotNull(expected);

            var dip = ViewportCoordinateTransform.PointPtToDip(targetPt, zoomFactor, padding);
            var roundTripDip = ViewportCoordinateTransform.DipToPointPt(dip.X, dip.Y, zoomFactor, padding);
            var fromDip = LineHitTester.HitTest(layout, roundTripDip);
            Assert.Equal(expected, fromDip);

            var px = ViewportCoordinateTransform.PointPtToPhysicalPixels(targetPt, zoomFactor, dpi, padding);
            var roundTripPx = ViewportCoordinateTransform.PhysicalPixelsToPointPt(px.X, px.Y, zoomFactor, dpi, padding);
            var fromPx = LineHitTester.HitTest(layout, roundTripPx);
            Assert.Equal(expected, fromPx);
        }
    }

    private static SingleLineLayoutResult CreateSyntheticLine()
    {
        var clusterFrag = new LineFragment(
            LineFragmentKind.NeumeCluster,
            ParaId,
            ClusterId,
            new PointPt(10, 20),
            new RectPt(5, -10, 25, 48),
            new RectPt(10, 12, 18, 12),
            18.0,
            baseSignId: new SignId("neume.oligon"),
            components: [new ComponentHitBox(CompId, new SignId("time.klasma"), AnchorRole.Above, new RectPt(10, 2, 8, 8))],
            isonSignId: new SignId("ison.ni"),
            isonBoundsPt: new RectPt(10, -10, 12, 8),
            lyricsText: "Κύ",
            lyricsBoundsPt: new RectPt(6, 28, 22, 10));

        var shapedText = new ShapedTextResult(
            [
                new ShapedGlyph(10, 0, 8.0, 0, 0, new RectPt(0, 12, 8, 10)),
                new ShapedGlyph(11, 1, 8.0, 0, 0, new RectPt(8, 12, 8, 10)),
            ],
            [0, 1],
            16.0,
            new RectPt(0, 12, 16, 10));

        var textFrag = new LineFragment(
            LineFragmentKind.TextRun,
            ParaId,
            TextId,
            new PointPt(40, 20),
            new RectPt(40, 12, 16, 10),
            new RectPt(40, 12, 16, 10),
            16.0,
            shapedText: shapedText,
            graphemeLength: 2);

        var line = new LineLayout(0, new RectPt(0, -10, 60, 48), 20.0, ImmutableArray<DisplayGlyphRun>.Empty);
        var hitIndex = new HitTestIndex(
        [
            new HitTestTarget(0, clusterFrag.BoundsPt, CaretPosition.AfterInline(ParaId, ClusterId)),
            new HitTestTarget(0, textFrag.BoundsPt, CaretPosition.AfterInline(ParaId, TextId)),
        ]);

        return new SingleLineLayoutResult(line, [clusterFrag, textFrag], hitIndex);
    }
}
