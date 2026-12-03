using SkiaSharp;

namespace ByzWrite.IntegrationTests.Layout;

internal sealed record PngComparisonReport(
    bool MatchesSize,
    int Width,
    int Height,
    int MaxChannelDelta,
    double PercentPixelsAboveTolerance,
    int PrimaryInkPixelCount,
    int RubricRedPixelCount);

internal static class PngImageComparer
{
    public static PngComparisonReport Compare(
        byte[] expectedPng,
        byte[] actualPng,
        int channelTolerance = 2)
    {
        using var expectedBitmap = SKBitmap.Decode(expectedPng)
            ?? throw new InvalidOperationException("Failed to decode expected PNG.");
        using var actualBitmap = SKBitmap.Decode(actualPng)
            ?? throw new InvalidOperationException("Failed to decode actual PNG.");

        var primaryInk = 0;
        var rubricInk = 0;

        for (var y = 0; y < actualBitmap.Height; y++)
        {
            for (var x = 0; x < actualBitmap.Width; x++)
            {
                var p = actualBitmap.GetPixel(x, y);
                if (p.Red > 120 && p.Green < 80 && p.Blue < 80)
                {
                    rubricInk++;
                }
                else if (p.Red < 245 || p.Green < 245 || p.Blue < 245)
                {
                    primaryInk++;
                }
            }
        }

        if (expectedBitmap.Width != actualBitmap.Width || expectedBitmap.Height != actualBitmap.Height)
        {
            return new PngComparisonReport(
                MatchesSize: false,
                Width: actualBitmap.Width,
                Height: actualBitmap.Height,
                MaxChannelDelta: 255,
                PercentPixelsAboveTolerance: 100.0,
                PrimaryInkPixelCount: primaryInk,
                RubricRedPixelCount: rubricInk);
        }

        var maxDelta = 0;
        var diffPixels = 0;
        var totalPixels = actualBitmap.Width * actualBitmap.Height;

        for (var y = 0; y < actualBitmap.Height; y++)
        {
            for (var x = 0; x < actualBitmap.Width; x++)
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

                if (delta > channelTolerance)
                {
                    diffPixels++;
                }
            }
        }

        var percentDiff = totalPixels > 0 ? (diffPixels * 100.0) / totalPixels : 0.0;
        return new PngComparisonReport(
            MatchesSize: true,
            Width: actualBitmap.Width,
            Height: actualBitmap.Height,
            MaxChannelDelta: maxDelta,
            PercentPixelsAboveTolerance: percentDiff,
            PrimaryInkPixelCount: primaryInk,
            RubricRedPixelCount: rubricInk);
    }
}
