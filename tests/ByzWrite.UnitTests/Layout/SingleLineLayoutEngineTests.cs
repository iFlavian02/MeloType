using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class SingleLineLayoutEngineTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly BlockId ParaId = new("blk_line_1");

    [Fact]
    public void Long_syllable_widens_spacing_to_both_left_and_right_neighbors()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var shortPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("a")),
                new NeumeCluster(new InlineId("inl_2"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("b")),
                new NeumeCluster(new InlineId("inl_3"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("c")),
            ]);

        var longPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("a")),
                new NeumeCluster(new InlineId("inl_2"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("superlongsyllable")),
                new NeumeCluster(new InlineId("inl_3"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("c")),
            ]);

        var shortResult = engine.LayoutParagraph(shortPara, styles).Value;
        var longResult = engine.LayoutParagraph(longPara, styles).Value;

        Assert.True(longResult.Fragments[1].OriginPt.X > shortResult.Fragments[1].OriginPt.X);
        Assert.True(longResult.Fragments[2].OriginPt.X > shortResult.Fragments[2].OriginPt.X);
        Assert.True(longResult.Fragments[0].BoundsPt.Right < longResult.Fragments[1].BoundsPt.Left);
        Assert.True(longResult.Fragments[1].BoundsPt.Right < longResult.Fragments[2].BoundsPt.Left);
    }

    [Fact]
    public void Free_text_continues_strictly_after_last_cluster_and_cluster_is_atomic_hit_target()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var cluster = new NeumeCluster(
            new InlineId("inl_c1"),
            Sec1,
            new SignId("neume.oligon"),
            [new SignComponent(new ComponentId("cmp_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            lyrics: new LyricsAttachment("miluiește"));
        var textRun = new TextRun(new InlineId("inl_t1"), "(Glas 1)", DocumentStyles.BuiltinTextStyleId);

        var para = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [cluster, textRun]);

        var result = engine.LayoutParagraph(para, styles).Value;

        Assert.Equal(2, result.Fragments.Length);
        Assert.Equal(2, result.HitTestIndex.Targets.Length);
        Assert.Equal(LineFragmentKind.NeumeCluster, result.Fragments[0].Kind);
        Assert.Equal(LineFragmentKind.TextRun, result.Fragments[1].Kind);

        // Free text starts past the cluster's combined right edge (including long syllable).
        Assert.True(result.Fragments[1].BoundsPt.Left > result.Fragments[0].BoundsPt.Right);

        // Cluster produces multiple DisplayGlyphRuns (base + component + lyrics) but ONE atomic HitTestTarget.
        Assert.True(result.Line.GlyphRuns.Count(r => r.InlineId == cluster.Id) >= 2);
        Assert.Single(result.HitTestIndex.Targets, t => t.CaretPosition.InlineId == cluster.Id);
    }

    private static SingleLineLayoutEngine CreateEngine()
    {
        var profile = new NotationFontProfile(
            "1.0.0",
            FontProfileId.DefaultEzPsaltica,
            "1.0.0",
            "Test",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [new SubFontDescriptor("sub", "Test.ttf", "Test", SubFontRole.PrimaryNotation, 2048, CmapMode.SymbolPua)],
            new ProfileMetrics(22.0, 0.25, -0.35, 0.0),
            [
                new SignMapping(new SignId("neume.oligon"), new GlyphRef("sub", glyphId: 49), PlacementMode.Advance),
                new SignMapping(new SignId("time.klasma"), new GlyphRef("sub", glyphId: 97), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
            ]);

        var resolver = new FakeFontResolver(profile);
        var shaper = new FakeTextShaper();
        var composer = new ClusterComposer(resolver, new FakeGlyphMetrics(), shaper);
        return new SingleLineLayoutEngine(resolver, shaper, composer);
    }

    private sealed class FakeFontResolver(NotationFontProfile profile) : IFontResolver
    {
        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(profile.ProfileId, profile.DisplayName, profile.ProfileVersion, profile.CompositionStrategy, true)];

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Ok(GetAvailableMusicFontProfiles()[0]);

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
            => new(profileId, profile, false, NotationFallbackMode.None, profile.CompositionStrategy);

        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
            string fontFamily,
            double fontSizePt,
            bool isBold = false,
            bool isItalic = false,
            string? language = null)
        {
            var effective = new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0");
            var identity = new FontIdentity(fontFamily, "1.0", new string('a', 64), null, 2048, 1600, -400, false, false);
            return Result.Ok(new ResolvedTextFont(fontFamily, effective, identity, false));
        }
    }

    private sealed class FakeGlyphMetrics : INotationGlyphMetricsProvider
    {
        public Result<NotationGlyphMetrics, Diagnostic> MeasureGlyph(FontProfileId profileId, GlyphRef glyphRef, double fontSizePt)
            => Result.Ok(new NotationGlyphMetrics((uint)(glyphRef.GlyphId ?? 1), 12.0, new RectPt(0, -10, 12, 8)));
    }

    private sealed class FakeTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var width = text.Length * 7.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 7.0, 0, 0, new RectPt(i * 7.0, -8, 7.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
