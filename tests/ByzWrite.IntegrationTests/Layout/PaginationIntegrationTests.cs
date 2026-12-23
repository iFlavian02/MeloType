using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class PaginationIntegrationTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");

    [Fact]
    public async Task Full_A4_pagination_renders_valid_pages_with_zero_notdef_and_accurate_hit_testing()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var engine = new DocumentLayoutEngine(resolver, lineEngine);
        var renderer = new SkiaDisplayListRenderer(resolver);

        var styles = MixedRowGoldenTests.CreateTestStyles();
        var inlines = ImmutableArray.CreateBuilder<InlineNode>();
        inlines.Add(new MartyriaNode(
            new InlineId("inl_p_mart"),
            Sec1,
            new SignId("martyria.pa_note"),
            new SignId("martyria.pa_sign"),
            PitchDescriptor.Pa,
            MartyriaRole.SectionOpening,
            DocumentStyles.BuiltinMusicStyleId));

        for (var i = 1; i <= 120; i++)
        {
            inlines.Add(new NeumeCluster(
                new InlineId($"inl_p_c_{i:D3}"),
                Sec1,
                i % 2 == 0 ? new SignId("neume.petaste") : new SignId("neume.oligon"),
                lyrics: new LyricsAttachment(i % 3 == 0 ? "Κύριε" : "ăâîșț", language: i % 3 == 0 ? "el" : "ro")));
        }

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new FlowParagraph(
                new BlockId("blk_p_heading"),
                DocumentStyles.BuiltinParagraphStyleId,
                headingLevel: 1,
                keepWithNext: true,
                inlines: [new TextRun(new InlineId("inl_p_h"), "Troparion — Glas 1", DocumentStyles.BuiltinTextStyleId)]),
            new FlowParagraph(
                new BlockId("blk_p_music"),
                DocumentStyles.BuiltinParagraphStyleId,
                inlines: inlines.ToImmutable()),
            new PageBreakBlock(new BlockId("blk_p_break")),
            new FlowParagraph(
                new BlockId("blk_p_tail"),
                DocumentStyles.BuiltinParagraphStyleId,
                inlines: [new TextRun(new InlineId("inl_p_tail_t"), "Amin. Slavă lui Dumnezeu.", DocumentStyles.BuiltinTextStyleId)]));

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s06_2_int"),
            new DocumentMetadata(title: "S06.2 Integration"),
            PageSettings.DefaultA4,
            styles,
            [MusicSection.CreateDefault(Sec1, "Main")],
            blocks);
        var snapshot = DocumentSnapshot.CreateInitial(doc);

        var first = await engine.LayoutAsync(snapshot, PageSettings.DefaultA4, cancellationToken: TestContext.Current.CancellationToken);
        var second = await engine.LayoutAsync(snapshot, PageSettings.DefaultA4, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(first.IsSuccess, first.IsFailure ? first.Error.Message : string.Empty);
        Assert.True(second.IsSuccess);

        var layout = first.Value;
        Assert.True(layout.Pages.Length >= 2);
        Assert.Equal(layout.Pages.Length, second.Value.Pages.Length);
        Assert.Equal(layout.HitTestIndex.Targets.Length, second.Value.HitTestIndex.Targets.Length);

        foreach (var page in layout.Pages)
        {
            foreach (var line in page.Lines)
            {
                Assert.All(line.GlyphRuns, static run =>
                    Assert.All(run.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId)));
            }
        }

        // Render first line of page 0 to PNG to verify unified Skia rendering works on page-local LineLayout.
        var pngResult = renderer.RenderLineToPng(layout.Pages[0].Lines[0], dpi: 96.0, paddingPt: 4.0);
        Assert.True(pngResult.IsSuccess, pngResult.IsFailure ? pngResult.Error.Message : string.Empty);
        Assert.NotEmpty(pngResult.Value);

        // Hit-test the first cluster on page 0 using page-local coordinates.
        var firstCluster = layout.Pages[0].Fragments.First(static f => f.Kind == LineFragmentKind.NeumeCluster);
        var hit = LineHitTester.HitTest(
            layout.Pages[0],
            new ByzWrite.Layout.Contracts.PointPt(
                firstCluster.CoreBoundsPt.Left + (firstCluster.CoreBoundsPt.Width * 0.25),
                firstCluster.CoreBoundsPt.Top + (firstCluster.CoreBoundsPt.Height * 0.5)));
        Assert.NotNull(hit);
        Assert.Equal(firstCluster.InlineId, hit.InlineId);
    }
}
