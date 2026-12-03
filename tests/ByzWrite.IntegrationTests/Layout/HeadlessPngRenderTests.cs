using ByzWrite.Core.Documents;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class HeadlessPngRenderTests
{
    public static IEnumerable<object[]> GetMixedRowPngFixtures()
    {
        foreach (var row in MixedRowGoldenTests.GetMixedRowFixtures())
        {
            var name = (string)row[0];
            var para = (FlowParagraph)row[1];
            var expectsRubric = name != "mixed_row_long_syllable_spacing";
            yield return [name, para, expectsRubric];
        }
    }

    [Theory]
    [MemberData(nameof(GetMixedRowPngFixtures))]
    public void Headless_png_render_matches_reference_within_antialiasing_tolerance(
        string fixtureName,
        FlowParagraph paragraph,
        bool expectsRubric)
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var engine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var renderer = new SkiaDisplayListRenderer(resolver);

        var styles = MixedRowGoldenTests.CreateTestStyles();
        var layoutResult = engine.LayoutParagraph(paragraph, styles);
        Assert.True(layoutResult.IsSuccess);

        var pngResult = renderer.RenderLineToPng(layoutResult.Value.Line, dpi: 144.0, paddingPt: 8.0);
        Assert.True(pngResult.IsSuccess, pngResult.IsFailure ? pngResult.Error.Message : string.Empty);

        var actualPng = pngResult.Value;
        Assert.True(actualPng.Length > 0);

        var updateMode = string.Equals(Environment.GetEnvironmentVariable("BYZWRITE_UPDATE_GOLDENS"), "1", StringComparison.Ordinal);
        if (updateMode)
        {
            var sourcePath = GeometricGoldenHelper.ResolveSourceGoldenPath("S03.5", $"{fixtureName}.png");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllBytes(sourcePath, actualPng);

            var binPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", "S03.5", $"{fixtureName}.png");
            Directory.CreateDirectory(Path.GetDirectoryName(binPath)!);
            File.WriteAllBytes(binPath, actualPng);
        }

        var expectedPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", "S03.5", $"{fixtureName}.png");
        Assert.True(File.Exists(expectedPath), $"Missing reference PNG '{expectedPath}'. Run with BYZWRITE_UPDATE_GOLDENS=1 to generate.");

        var expectedPng = File.ReadAllBytes(expectedPath);
        var report = PngImageComparer.Compare(expectedPng, actualPng, channelTolerance: 2);

        Assert.True(report.MatchesSize, $"PNG dimensions changed for '{fixtureName}': {report.Width}x{report.Height}.");
        Assert.True(report.MaxChannelDelta <= 12, $"Max channel delta {report.MaxChannelDelta} exceeded 12 for '{fixtureName}'.");
        Assert.True(report.PercentPixelsAboveTolerance < 1.0, $"Percent pixels above tolerance ({report.PercentPixelsAboveTolerance:F3}%) exceeded 1.0% for '{fixtureName}'.");
        Assert.True(report.PrimaryInkPixelCount > 100, $"Expected primary ink pixels for '{fixtureName}', got {report.PrimaryInkPixelCount}.");
        if (expectsRubric)
        {
            Assert.True(report.RubricRedPixelCount > 20, $"Expected rubric red pixels for '{fixtureName}', got {report.RubricRedPixelCount}.");
        }
    }

    [Fact]
    public void Real_mixed_row_hit_test_returns_identical_logical_selection_across_zoom_and_dpi()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var engine = new SingleLineLayoutEngine(resolver, shaper, composer);

        var firstFixture = (FlowParagraph)MixedRowGoldenTests.GetMixedRowFixtures().First()[1];
        var layout = engine.LayoutParagraph(firstFixture, MixedRowGoldenTests.CreateTestStyles()).Value;

        var cluster1 = layout.Fragments[0];
        var comp = cluster1.Components[0];
        var textRun = layout.Fragments[2];
        var cluster3 = layout.Fragments[3];

        var targets = new[]
        {
            RectCenter(comp.BoundsPt),
            RectCenter(cluster1.CoreBoundsPt),
            RectCenter(cluster1.LyricsBoundsPt!.Value),
            RectCenter(cluster3.IsonBoundsPt!.Value),
            RectCenter(textRun.BoundsPt),
        };

        var baselineHits = targets
            .Select(pt => LineHitTester.HitTest(layout, pt))
            .ToArray();

        Assert.Equal(HitTestKind.NeumeComponent, baselineHits[0]!.Kind);
        Assert.Equal(HitTestKind.NeumeCluster, baselineHits[1]!.Kind);
        Assert.Equal(HitTestKind.Lyrics, baselineHits[2]!.Kind);
        Assert.Equal(HitTestKind.Ison, baselineHits[3]!.Kind);
        Assert.Equal(HitTestKind.TextRun, baselineHits[4]!.Kind);

        double[] zooms = [0.75, 1.0, 1.5];
        double[] dpis = [96.0, 144.0, 192.0];
        var padding = new PointPt(8.0, 8.0);

        foreach (var zoom in zooms)
        {
            foreach (var dpi in dpis)
            {
                for (var i = 0; i < targets.Length; i++)
                {
                    var px = ViewportCoordinateTransform.PointPtToPhysicalPixels(targets[i], zoom, dpi, padding);
                    var roundTripPt = ViewportCoordinateTransform.PhysicalPixelsToPointPt(px.X, px.Y, zoom, dpi, padding);
                    var actualHit = LineHitTester.HitTest(layout, roundTripPt);

                    Assert.Equal(baselineHits[i], actualHit);
                }
            }
        }
    }

    private static PointPt RectCenter(RectPt rect)
        => new(rect.Left + rect.Width * 0.5, rect.Top + rect.Height * 0.5);
}
