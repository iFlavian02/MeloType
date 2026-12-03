using System.Collections.Immutable;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Text;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class ShapedTextMetricsTests
{
    [Fact]
    public void Multi_glyph_combining_cluster_maps_range_and_caret_boundaries_without_splitting()
    {
        var shaped = new ShapedTextResult(
            glyphs:
            [
                new ShapedGlyph(10, 0, 5.0, 0, 0, new RectPt(0, -8, 5, 8)),
                new ShapedGlyph(11, 0, 0.0, 0, -2, new RectPt(1, -11, 3, 2)), // combining mark on grapheme 0
                new ShapedGlyph(12, 1, 6.0, 0, 0, new RectPt(5, -8, 6, 8)),
            ],
            graphemeToFirstGlyphIndex: [0, 2],
            totalAdvancePt: 11.0,
            boundingBoxPt: new RectPt(0, -11, 11, 11));

        Assert.Equal((0, 2), ShapedTextMetrics.GetGlyphRangeForGrapheme(shaped, 0));
        Assert.Equal((2, 1), ShapedTextMetrics.GetGlyphRangeForGrapheme(shaped, 1));

        Assert.Equal(0.0, ShapedTextMetrics.GetCaretXPt(shaped, 0));
        Assert.Equal(5.0, ShapedTextMetrics.GetCaretXPt(shaped, 1));
        Assert.Equal(11.0, ShapedTextMetrics.GetCaretXPt(shaped, 2));

        Assert.Equal(0, ShapedTextMetrics.HitTestGraphemeIndex(shaped, -1.0));
        Assert.Equal(1, ShapedTextMetrics.HitTestGraphemeIndex(shaped, 4.9));
        Assert.Equal(2, ShapedTextMetrics.HitTestGraphemeIndex(shaped, 9.0));
    }

    [Fact]
    public void Ligature_over_two_graphemes_returns_valid_caret_positions()
    {
        var shaped = new ShapedTextResult(
            glyphs:
            [
                new ShapedGlyph(99, 0, 10.0, 0, 0, new RectPt(0, -8, 10, 8)),
                new ShapedGlyph(25, 2, 5.0, 0, 0, new RectPt(10, -8, 5, 8)),
            ],
            graphemeToFirstGlyphIndex: [0, 0, 1],
            totalAdvancePt: 15.0,
            boundingBoxPt: new RectPt(0, -8, 15, 8));

        Assert.Equal(0.0, ShapedTextMetrics.GetCaretXPt(shaped, 0));
        Assert.Equal(0.0, ShapedTextMetrics.GetCaretXPt(shaped, 1));
        Assert.Equal(10.0, ShapedTextMetrics.GetCaretXPt(shaped, 2));
        Assert.Equal(15.0, ShapedTextMetrics.GetCaretXPt(shaped, 3));
    }
}
