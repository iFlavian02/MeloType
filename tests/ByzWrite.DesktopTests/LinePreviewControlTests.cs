using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class LinePreviewControlTests
{
    [AvaloniaFact]
    public void LinePreviewControl_scales_and_hit_tests_identically_at_75_100_and_150_percent_zoom()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var engine = provider.GetRequiredService<SingleLineLayoutEngine>();
        var painter = provider.GetRequiredService<ILinePreviewPainter>();

        var sec = new MusicSectionId("sec_1");
        var para = new FlowParagraph(
            new BlockId("blk_preview"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(
                    new InlineId("inl_p1"),
                    sec,
                    new SignId("neume.oligon"),
                    [new SignComponent(new ComponentId("cmp_p1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                    new LyricsAttachment("Κύ", language: "el")),
                new TextRun(new InlineId("inl_pt"), "(Glas 1)", DocumentStyles.BuiltinTextStyleId),
            ]);

        var layout = engine.LayoutParagraph(para, CreateStyles()).Value;
        var control = new LinePreviewControl
        {
            LayoutResult = layout,
            Painter = painter,
            PaddingPt = 8.0,
        };

        var window = new Window
        {
            Width = 800,
            Height = 300,
            Content = control,
        };

        window.Show();
        try
        {
            var clusterFrag = layout.Fragments[0];
            var compBox = clusterFrag.Components[0];
            var textFrag = layout.Fragments[1];

            var canonicalTargets = new[]
            {
                RectCenter(compBox.BoundsPt),
                RectCenter(clusterFrag.CoreBoundsPt),
                RectCenter(textFrag.BoundsPt),
            };

            var originOffset = new PointPt(
                control.PaddingPt - layout.Line.BoundsPt.Left,
                control.PaddingPt - layout.Line.BoundsPt.Top);

            LineHitTestResult?[]? baseline = null;
            double[] widths = new double[3];
            double[] zooms = [0.75, 1.0, 1.5];

            for (var z = 0; z < zooms.Length; z++)
            {
                control.ZoomFactor = zooms[z];
                control.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                control.Arrange(new Rect(control.DesiredSize));
                widths[z] = control.DesiredSize.Width;

                var hits = new LineHitTestResult?[canonicalTargets.Length];
                for (var i = 0; i < canonicalTargets.Length; i++)
                {
                    var dip = ViewportCoordinateTransform.PointPtToDip(canonicalTargets[i], zooms[z], originOffset);
                    hits[i] = control.HitTestDip(new Point(dip.X, dip.Y));
                    Assert.NotNull(hits[i]);
                }

                if (baseline is null)
                {
                    baseline = hits;
                }
                else
                {
                    for (var i = 0; i < canonicalTargets.Length; i++)
                    {
                        Assert.Equal(baseline[i], hits[i]);
                    }
                }
            }

            // 150% zoom width must be exactly 2x 75% zoom width.
            Assert.Equal(widths[0] * 2.0, widths[2], precision: 3);
        }
        finally
        {
            window.Close();
        }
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

    private static PointPt RectCenter(RectPt rect)
        => new(rect.Left + rect.Width * 0.5, rect.Top + rect.Height * 0.5);
}
