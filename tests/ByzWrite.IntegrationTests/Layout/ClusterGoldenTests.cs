using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class ClusterGoldenTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly StyleId MusicStyleId = new("music.default");
    private static readonly StyleId LyricsStyleId = new("text.lyrics");

    public static IEnumerable<object[]> GetClusterFixtures()
    {
        yield return
        [
            "cluster_oligon_klasma_above_lyrics",
            new NeumeCluster(
                new InlineId("inl_c1"),
                Sec1,
                new SignId("neume.oligon"),
                [new SignComponent(new ComponentId("cmp_c1_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("Κύ", language: "el")),
            null!,
        ];

        yield return
        [
            "cluster_apostrophos_narrow_klasma_lyrics",
            new NeumeCluster(
                new InlineId("inl_c2"),
                Sec1,
                new SignId("neume.apostrophos"),
                [new SignComponent(new ComponentId("cmp_c2_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("ρι", language: "el")),
            null!,
        ];

        yield return
        [
            "cluster_oligon_klasma_gorgon_combo",
            new NeumeCluster(
                new InlineId("inl_c3"),
                Sec1,
                new SignId("neume.oligon"),
                [
                    new SignComponent(new ComponentId("cmp_c3_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                    new SignComponent(new ComponentId("cmp_c3_2"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above),
                ],
                new LyricsAttachment("ε", language: "el")),
            null!,
        ];

        yield return
        [
            "cluster_oligon_psifiston_below_lyrics",
            new NeumeCluster(
                new InlineId("inl_c4"),
                Sec1,
                new SignId("neume.oligon"),
                [new SignComponent(new ComponentId("cmp_c4_1"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below)],
                new LyricsAttachment("Doam", language: "ro")),
            null!,
        ];

        yield return
        [
            "cluster_oligon_fthora_ison_lyrics",
            new NeumeCluster(
                new InlineId("inl_c5"),
                Sec1,
                new SignId("neume.oligon"),
                [new SignComponent(new ComponentId("cmp_c5_1"), new SignId("fthora.diatonic_ni"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("ște", language: "ro"),
                IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
            null!,
        ];

        yield return
        [
            "cluster_petaste_ison_stop_long_syllable",
            new NeumeCluster(
                new InlineId("inl_c6"),
                Sec1,
                new SignId("neume.petaste"),
                [new SignComponent(new ComponentId("cmp_c6_1"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("miluiește", language: "ro"),
                IsonChange.Stop(new SignId("ison.stop"))),
            null!,
        ];

        yield return
        [
            "cluster_oxeia_klasma_multifont",
            new NeumeCluster(
                new InlineId("inl_c7"),
                Sec1,
                new SignId("neume.oxeia"),
                [new SignComponent(new ComponentId("cmp_c7_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("ψυ", language: "el")),
            null!,
        ];

        yield return
        [
            "cluster_oligon_kentima_above_gorgon_raised",
            new NeumeCluster(
                new InlineId("inl_c8"),
                Sec1,
                new SignId("neume.oligon_kentima_above"),
                [
                    new SignComponent(new ComponentId("cmp_c8_1"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above),
                    new SignComponent(new ComponentId("cmp_c8_2"), new SignId("time.hapli"), SemanticRole.AttachedComponent, AnchorRole.Below),
                ],
                new LyricsAttachment("χῶν", language: "el")),
            null!,
        ];
    }

    [Theory]
    [MemberData(nameof(GetClusterFixtures))]
    public void Cluster_composition_matches_geometric_golden_and_anti_collision_invariants(
        string fixtureName,
        NeumeCluster cluster,
        SignId? previousSignId)
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);

        var musicStyle = new MusicStyle(MusicStyleId, "Default Chant", FontProfileId.DefaultEzPsaltica, 22.0);
        var lyricsStyle = new TextStyle(LyricsStyleId, "Lyrics", "Times New Roman", 10.0, "#1F2937");

        var result = composer.Compose(cluster, musicStyle, lyricsStyle, previousSignId);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);

        var composed = result.Value;

        // Automated anti-collision & zero-notdef invariants:
        Assert.Equal(0.0, composed.ZeroAdvanceBackstrikeDriftPt);
        Assert.All(composed.NotationParts, static p => Assert.NotEqual(0u, p.GlyphId));

        foreach (var part in composed.NotationParts)
        {
            if (part.Kind is ClusterPartKind.Base or ClusterPartKind.Component)
            {
                Assert.True(part.BoundsPt.Left >= composed.NeumeBoundsPt.Left - 1e-4);
                Assert.True(part.BoundsPt.Top >= composed.NeumeBoundsPt.Top - 1e-4);
                Assert.True(part.BoundsPt.Right <= composed.NeumeBoundsPt.Right + 1e-4);
                Assert.True(part.BoundsPt.Bottom <= composed.NeumeBoundsPt.Bottom + 1e-4);
            }
        }

        if (composed.Lyrics is { } lyrics)
        {
            Assert.All(lyrics.Shaped.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));
            Assert.True(
                lyrics.BoundsPt.Top >= composed.NeumeBoundsPt.Bottom - 1e-4,
                $"Lyrics top ({lyrics.BoundsPt.Top:F3}) collides with neume bottom ({composed.NeumeBoundsPt.Bottom:F3}).");
        }

        if (composed.IsonBoundsPt is { } isonBounds)
        {
            Assert.False(
                RectsOverlap(isonBounds, composed.NeumeBoundsPt),
                $"Ison bounds {isonBounds} overlap with neume bounds {composed.NeumeBoundsPt}.");
        }

        var payload = new
        {
            fixture = fixtureName,
            clusterId = composed.ClusterId.Value,
            profileId = composed.ProfileId.Value,
            profileVersion = composed.ProfileVersion,
            strategy = composed.Strategy.ToString(),
            advanceWidthPt = GeometricGoldenHelper.Round3(composed.AdvanceWidthPt),
            leftOverhangPt = GeometricGoldenHelper.Round3(composed.LeftOverhangPt),
            rightOverhangPt = GeometricGoldenHelper.Round3(composed.RightOverhangPt),
            zeroAdvanceBackstrikeDriftPt = GeometricGoldenHelper.Round3(composed.ZeroAdvanceBackstrikeDriftPt),
            baseBoundsPt = GeometricGoldenHelper.SerializeRect(composed.BaseBoundsPt),
            neumeBoundsPt = GeometricGoldenHelper.SerializeRect(composed.NeumeBoundsPt),
            isonBoundsPt = composed.IsonBoundsPt is { } ib ? GeometricGoldenHelper.SerializeRect(ib) : null,
            lyricsBoundsPt = composed.LyricsBoundsPt is { } lb ? GeometricGoldenHelper.SerializeRect(lb) : null,
            combinedBoundsPt = GeometricGoldenHelper.SerializeRect(composed.CombinedBoundsPt),
            notationParts = composed.NotationParts.Select(static p => new
            {
                kind = p.Kind.ToString(),
                signId = p.SignId.Value,
                anchorRole = p.AnchorRole?.ToString(),
                subFontId = p.SubFontId,
                glyphId = p.GlyphId,
                xPt = GeometricGoldenHelper.Round3(p.PositionPt.X),
                yPt = GeometricGoldenHelper.Round3(p.PositionPt.Y),
                advanceXPt = GeometricGoldenHelper.Round3(p.AdvanceXPt),
                colorHex = p.ColorHex,
                boundsPt = GeometricGoldenHelper.SerializeRect(p.BoundsPt),
            }).ToArray(),
            lyrics = composed.Lyrics is null
                ? null
                : new
                {
                    text = composed.Lyrics.Text,
                    originXPt = GeometricGoldenHelper.Round3(composed.Lyrics.OriginPt.X),
                    originYPt = GeometricGoldenHelper.Round3(composed.Lyrics.OriginPt.Y),
                    totalAdvancePt = GeometricGoldenHelper.Round3(composed.Lyrics.Shaped.TotalAdvancePt),
                    glyphCount = composed.Lyrics.Shaped.Glyphs.Length,
                    boundsPt = GeometricGoldenHelper.SerializeRect(composed.Lyrics.BoundsPt),
                },
        };

        GeometricGoldenHelper.AssertMatchesGolden("S03.3", fixtureName, payload);
    }

    private static bool RectsOverlap(RectPt a, RectPt b)
    {
        const double epsilon = 1e-4;
        return a.Left < b.Right - epsilon
            && a.Right > b.Left + epsilon
            && a.Top < b.Bottom - epsilon
            && a.Bottom > b.Top + epsilon;
    }
}
