using ByzWrite.Layout.Contracts;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Pdf;

internal sealed record PageRenderComparisonReport(
    int WidthDeltaPx,
    int HeightDeltaPx,
    int InkLeftDeltaPx,
    int InkTopDeltaPx,
    int InkRightDeltaPx,
    int InkBottomDeltaPx,
    double PercentPixelsAboveTolerance,
    int MaxDiffPixelsOutsideTolerance,
    int EditorPrimaryInkPixels,
    int PdfPrimaryInkPixels,
    int EditorRubricRedPixels,
    int PdfRubricRedPixels);

/// <summary>
/// Compares editor-rendered page bitmaps against PDFium-rasterized PDF page bitmaps using
/// ink bounding-box geometry and a symmetric neighborhood-tolerant pixel check for antialiasing.
/// </summary>
internal static class PageRenderGeometryComparer
{
    public static PageRenderComparisonReport Compare(
        SKBitmap editorBitmap,
        SKBitmap pdfBitmap,
        int channelTolerance = 24,
        int antialiasRadiusPx = 1)
    {
        ArgumentNullException.ThrowIfNull(editorBitmap);
        ArgumentNullException.ThrowIfNull(pdfBitmap);

        var widthDelta = Math.Abs(editorBitmap.Width - pdfBitmap.Width);
        var heightDelta = Math.Abs(editorBitmap.Height - pdfBitmap.Height);
        var width = Math.Min(editorBitmap.Width, pdfBitmap.Width);
        var height = Math.Min(editorBitmap.Height, pdfBitmap.Height);

        var editorStats = AnalyzeInk(editorBitmap, width, height);
        var pdfStats = AnalyzeInk(pdfBitmap, width, height);

        var diffPixels = 0;
        var totalPixels = width * height;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var e = editorBitmap.GetPixel(x, y);
                var p = pdfBitmap.GetPixel(x, y);
                if (MaxChannelDelta(e, p) <= channelTolerance)
                {
                    continue;
                }

                // Symmetric antialiasing tolerance: allow sub-pixel edge shifts and rasterizer
                // gamma/stem-darkening differences between Skia and PDFium on identical glyphs.
                var eIsInk = IsInkPixel(e);
                var pIsInk = IsInkPixel(p);
                if (eIsInk == pIsInk &&
                    HasMatchingInkClassInNeighborhood(eIsInk, pdfBitmap, x, y, width, height, antialiasRadiusPx))
                {
                    continue;
                }

                if (MatchesInkOrBackgroundInNeighborhood(eIsInk, pdfBitmap, x, y, width, height, antialiasRadiusPx) &&
                    MatchesInkOrBackgroundInNeighborhood(pIsInk, editorBitmap, x, y, width, height, antialiasRadiusPx))
                {
                    continue;
                }

                diffPixels++;
            }
        }

        var percentDiff = totalPixels > 0 ? (diffPixels * 100.0) / totalPixels : 0.0;

        return new PageRenderComparisonReport(
            WidthDeltaPx: widthDelta,
            HeightDeltaPx: heightDelta,
            InkLeftDeltaPx: Math.Abs(editorStats.MinX - pdfStats.MinX),
            InkTopDeltaPx: Math.Abs(editorStats.MinY - pdfStats.MinY),
            InkRightDeltaPx: Math.Abs(editorStats.MaxX - pdfStats.MaxX),
            InkBottomDeltaPx: Math.Abs(editorStats.MaxY - pdfStats.MaxY),
            PercentPixelsAboveTolerance: percentDiff,
            MaxDiffPixelsOutsideTolerance: diffPixels,
            EditorPrimaryInkPixels: editorStats.PrimaryInkPixels,
            PdfPrimaryInkPixels: pdfStats.PrimaryInkPixels,
            EditorRubricRedPixels: editorStats.RubricRedPixels,
            PdfRubricRedPixels: pdfStats.RubricRedPixels);
    }

    public static void AssertGlyphPositionsPresentInPdfPage(
        PageLayout page,
        PdfPageContentInfo pdfPage,
        double tolerancePt = 0.5)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(pdfPage);

        var samplePoints = new List<(string Label, PointPt Point)>();

        var firstGlyph = page.Lines
            .SelectMany(static l => l.GlyphRuns)
            .SelectMany(static r => r.Glyphs)
            .FirstOrDefault();
        if (firstGlyph != default)
        {
            samplePoints.Add(("first body glyph", firstGlyph.PositionPt));
        }

        var lastGlyph = page.Lines
            .SelectMany(static l => l.GlyphRuns)
            .LastOrDefault(static r => !r.Glyphs.IsEmpty)?
            .Glyphs.FirstOrDefault() ?? default;
        if (lastGlyph != default)
        {
            samplePoints.Add(("last body run origin", lastGlyph.PositionPt));
        }

        var firstFurnitureGlyph = page.Furniture
            .SelectMany(static f => f.Line.GlyphRuns)
            .SelectMany(static r => r.Glyphs)
            .FirstOrDefault();
        if (firstFurnitureGlyph != default)
        {
            samplePoints.Add(("first furniture glyph", firstFurnitureGlyph.PositionPt));
        }

        var lastFurnitureGlyph = page.Furniture
            .SelectMany(static f => f.Line.GlyphRuns)
            .LastOrDefault(static r => !r.Glyphs.IsEmpty)?
            .Glyphs.FirstOrDefault() ?? default;
        if (lastFurnitureGlyph != default)
        {
            samplePoints.Add(("last furniture run origin", lastFurnitureGlyph.PositionPt));
        }

        if (samplePoints.Count == 0)
        {
            return;
        }

        Assert.True(pdfPage.TextBlockCount > 0, $"Page {page.PageIndex} is missing vector BT/ET text blocks.");
        Assert.NotEmpty(pdfPage.TextPositionsTopLeftPt);

        foreach (var (label, target) in samplePoints)
        {
            var minDist = pdfPage.TextPositionsTopLeftPt.Min(pt =>
                Math.Sqrt(Math.Pow(pt.X - target.X, 2) + Math.Pow(pt.Y - target.Y, 2)));
            Assert.True(
                minDist <= tolerancePt,
                $"Page {page.PageIndex} {label} ({target.X:F2},{target.Y:F2}) did not match any PDF position within {tolerancePt:F2}pt (min distance {minDist:F3}pt).");
        }
    }

    public static void AssertPointPresentInPdfPage(
        PointPt expectedPt,
        PdfPageContentInfo pdfPage,
        string label,
        double tolerancePt = 0.5)
    {
        ArgumentNullException.ThrowIfNull(pdfPage);
        Assert.NotEmpty(pdfPage.TextPositionsTopLeftPt);

        var minDist = pdfPage.TextPositionsTopLeftPt.Min(pt =>
            Math.Sqrt(Math.Pow(pt.X - expectedPt.X, 2) + Math.Pow(pt.Y - expectedPt.Y, 2)));
        Assert.True(
            minDist <= tolerancePt,
            $"Page {pdfPage.PageIndex} {label} ({expectedPt.X:F2},{expectedPt.Y:F2}) did not match any PDF position within {tolerancePt:F2}pt (min distance {minDist:F3}pt).");
    }

    private static InkStats AnalyzeInk(SKBitmap bitmap, int width, int height)
    {
        var minX = width;
        var minY = height;
        var maxX = -1;
        var maxY = -1;
        var primary = 0;
        var rubric = 0;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var p = bitmap.GetPixel(x, y);
                var isRubric = p.Red > 120 && p.Green < 80 && p.Blue < 80;
                var isInk = p.Red < 245 || p.Green < 245 || p.Blue < 245;

                if (!isInk && !isRubric)
                {
                    continue;
                }

                if (isRubric)
                {
                    rubric++;
                }
                else
                {
                    primary++;
                }

                if (x < minX) { minX = x; }
                if (y < minY) { minY = y; }
                if (x > maxX) { maxX = x; }
                if (y > maxY) { maxY = y; }
            }
        }

        if (maxX < 0)
        {
            return new InkStats(0, 0, 0, 0, 0, 0);
        }

        return new InkStats(minX, minY, maxX, maxY, primary, rubric);
    }

    private static bool IsInkPixel(SKColor c)
        => c.Red < 245 || c.Green < 245 || c.Blue < 245;

    private static bool HasMatchingInkClassInNeighborhood(
        bool targetIsInk,
        SKBitmap other,
        int cx,
        int cy,
        int width,
        int height,
        int radius)
    {
        var y0 = Math.Max(0, cy - radius);
        var y1 = Math.Min(height - 1, cy + radius);
        var x0 = Math.Max(0, cx - radius);
        var x1 = Math.Min(width - 1, cx + radius);

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                if (IsInkPixel(other.GetPixel(x, y)) == targetIsInk)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool MatchesInkOrBackgroundInNeighborhood(
        bool targetIsInk,
        SKBitmap other,
        int cx,
        int cy,
        int width,
        int height,
        int radius)
        => !targetIsInk || HasMatchingInkClassInNeighborhood(true, other, cx, cy, width, height, radius);

    private static int MaxChannelDelta(SKColor a, SKColor b)
        => Math.Max(
            Math.Max(Math.Abs(a.Red - b.Red), Math.Abs(a.Green - b.Green)),
            Math.Max(Math.Abs(a.Blue - b.Blue), Math.Abs(a.Alpha - b.Alpha)));

    private readonly record struct InkStats(
        int MinX,
        int MinY,
        int MaxX,
        int MaxY,
        int PrimaryInkPixels,
        int RubricRedPixels);
}
