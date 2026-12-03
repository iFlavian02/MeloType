using ByzWrite.Core.Documents;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class MixedRowGoldenTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly BlockId ParaId = new("blk_mixed_1");

    public static IEnumerable<object[]> GetMixedRowFixtures()
    {
        yield return
        [
            "mixed_row_neume_text_neume",
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new NeumeCluster(
                        new InlineId("inl_m1_1"),
                        Sec1,
                        new SignId("neume.oligon"),
                        [new SignComponent(new ComponentId("cmp_m1_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        new LyricsAttachment("Κύ", language: "el")),
                    new NeumeCluster(
                        new InlineId("inl_m1_2"),
                        Sec1,
                        new SignId("neume.apostrophos"),
                        lyrics: new LyricsAttachment("ρι", language: "el")),
                    new TextRun(new InlineId("inl_m1_t"), "(Glas 1)", DocumentStyles.BuiltinTextStyleId),
                    new NeumeCluster(
                        new InlineId("inl_m1_3"),
                        Sec1,
                        new SignId("neume.petaste"),
                        [new SignComponent(new ComponentId("cmp_m1_3"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        new LyricsAttachment("ε", language: "el"),
                        IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
                    new TextRun(new InlineId("inl_m1_t2"), " — amen.", DocumentStyles.BuiltinTextStyleId),
                ]),
        ];

        yield return
        [
            "mixed_row_long_syllable_spacing",
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new NeumeCluster(new InlineId("inl_m2_1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("Doam", language: "ro")),
                    new NeumeCluster(new InlineId("inl_m2_2"), Sec1, new SignId("neume.petaste"), lyrics: new LyricsAttachment("miluiește", language: "ro")),
                    new NeumeCluster(new InlineId("inl_m2_3"), Sec1, new SignId("neume.ison"), lyrics: new LyricsAttachment("ne", language: "ro")),
                ]),
        ];

        yield return
        [
            "mixed_row_romanian_and_polytonic_greek",
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new MartyriaNode(
                        new InlineId("inl_m3_mart"),
                        Sec1,
                        new SignId("martyria.pa_note"),
                        new SignId("martyria.pa_sign"),
                        PitchDescriptor.Pa,
                        MartyriaRole.SectionOpening,
                        DocumentStyles.BuiltinMusicStyleId),
                    new NeumeCluster(
                        new InlineId("inl_m3_1"),
                        Sec1,
                        new SignId("neume.oligon"),
                        [new SignComponent(new ComponentId("cmp_m3_1"), new SignId("fthora.diatonic_ni"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        new LyricsAttachment("ăâîșț", language: "ro")),
                    new TextRun(new InlineId("inl_m3_t"), "Κύριε ἐλέησον", DocumentStyles.BuiltinTextStyleId),
                    new NeumeCluster(
                        new InlineId("inl_m3_2"),
                        Sec1,
                        new SignId("neume.oligon_kentima_above"),
                        [new SignComponent(new ComponentId("cmp_m3_2"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below)],
                        new LyricsAttachment("ψυχῶν", language: "el")),
                ]),
        ];
    }

    [Theory]
    [MemberData(nameof(GetMixedRowFixtures))]
    public void Mixed_row_layout_matches_golden_json_with_zero_collisions_and_zero_notdef(
        string fixtureName,
        FlowParagraph paragraph)
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var engine = new SingleLineLayoutEngine(resolver, shaper, composer);

        var styles = CreateTestStyles();
        var result = engine.LayoutParagraph(paragraph, styles);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);

        var layout = result.Value;

        // Zero .notdef glyphs across the entire line.
        Assert.All(layout.Line.GlyphRuns, static run =>
            Assert.All(run.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId)));

        // Strict horizontal ordering and zero horizontal overlap between adjacent fragments.
        for (var i = 1; i < layout.Fragments.Length; i++)
        {
            var prev = layout.Fragments[i - 1];
            var curr = layout.Fragments[i];
            Assert.True(
                prev.BoundsPt.Right <= curr.BoundsPt.Left + 1e-4,
                $"Fragment {i - 1} ({prev.InlineId.Value}) right {prev.BoundsPt.Right:F3} overlaps fragment {i} ({curr.InlineId.Value}) left {curr.BoundsPt.Left:F3}.");
        }

        // Atomic HitTestTarget per fragment.
        Assert.Equal(layout.Fragments.Length, layout.HitTestIndex.Targets.Length);

        var payload = new
        {
            fixture = fixtureName,
            lineIndex = layout.Line.LineIndex,
            baselineYPt = GeometricGoldenHelper.Round3(layout.Line.BaselineYPt),
            lineBoundsPt = GeometricGoldenHelper.SerializeRect(layout.Line.BoundsPt),
            fragments = layout.Fragments.Select(static f => new
            {
                kind = f.Kind.ToString(),
                inlineId = f.InlineId.Value,
                originXPt = GeometricGoldenHelper.Round3(f.OriginPt.X),
                originYPt = GeometricGoldenHelper.Round3(f.OriginPt.Y),
                advanceWidthPt = GeometricGoldenHelper.Round3(f.AdvanceWidthPt),
                boundsPt = GeometricGoldenHelper.SerializeRect(f.BoundsPt),
                coreBoundsPt = GeometricGoldenHelper.SerializeRect(f.CoreBoundsPt),
                componentCount = f.Components.Length,
                isonSignId = f.IsonSignId?.Value,
                lyricsText = f.LyricsText,
                graphemeLength = f.GraphemeLength,
            }).ToArray(),
            glyphRunCount = layout.Line.GlyphRuns.Length,
        };

        GeometricGoldenHelper.AssertMatchesGolden("S03.4", fixtureName, payload);
    }

    internal static DocumentStyles CreateTestStyles()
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
