using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Text;

/// <summary>
/// Pure grapheme-to-glyph and caret/hit-test helpers over <see cref="ShapedTextResult"/>.
/// </summary>
public static class ShapedTextMetrics
{
    public static (int StartGlyphIndex, int GlyphCount) GetGlyphRangeForGrapheme(
        ShapedTextResult shaped,
        int graphemeIndex)
    {
        ArgumentNullException.ThrowIfNull(shaped);
        var graphemeCount = shaped.GraphemeToFirstGlyphIndex.Length;
        if (graphemeIndex < 0 || graphemeIndex >= graphemeCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(graphemeIndex),
                graphemeIndex,
                $"Grapheme index must be in [0, {graphemeCount}).");
        }

        if (shaped.Glyphs.IsEmpty)
        {
            return (0, 0);
        }

        var start = shaped.GraphemeToFirstGlyphIndex[graphemeIndex];
        if (start < 0 || start >= shaped.Glyphs.Length)
        {
            return (0, 0);
        }

        var end = start;
        while (end < shaped.Glyphs.Length && shaped.Glyphs[end].GraphemeClusterIndex == graphemeIndex)
        {
            end++;
        }

        return (start, end - start);
    }

    public static double GetCaretXPt(ShapedTextResult shaped, int graphemeCaretIndex)
    {
        ArgumentNullException.ThrowIfNull(shaped);
        var graphemeCount = shaped.GraphemeToFirstGlyphIndex.Length;
        if (graphemeCaretIndex < 0 || graphemeCaretIndex > graphemeCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(graphemeCaretIndex),
                graphemeCaretIndex,
                $"Grapheme caret index must be in [0, {graphemeCount}].");
        }

        if (graphemeCaretIndex == 0 || shaped.Glyphs.IsEmpty)
        {
            return 0.0;
        }

        if (graphemeCaretIndex == graphemeCount)
        {
            return shaped.TotalAdvancePt;
        }

        var firstGlyphIdx = shaped.GraphemeToFirstGlyphIndex[graphemeCaretIndex];
        if (firstGlyphIdx <= 0)
        {
            return 0.0;
        }

        var clampedEnd = Math.Min(firstGlyphIdx, shaped.Glyphs.Length);
        var x = 0.0;
        for (var i = 0; i < clampedEnd; i++)
        {
            x += shaped.Glyphs[i].AdvanceXPt;
        }

        return x;
    }

    public static int HitTestGraphemeIndex(ShapedTextResult shaped, double xPt)
    {
        ArgumentNullException.ThrowIfNull(shaped);
        var graphemeCount = shaped.GraphemeToFirstGlyphIndex.Length;
        if (graphemeCount == 0 || xPt <= 0.0)
        {
            return 0;
        }

        if (xPt >= shaped.TotalAdvancePt)
        {
            return graphemeCount;
        }

        var bestIndex = 0;
        var bestDistance = Math.Abs(xPt);

        for (var i = 1; i <= graphemeCount; i++)
        {
            var boundaryX = GetCaretXPt(shaped, i);
            var distance = Math.Abs(xPt - boundaryX);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }
}
