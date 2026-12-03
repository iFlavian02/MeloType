using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class ClusterComposerTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly StyleId MusicStyleId = new("music.default");

    [Fact]
    public void Contextual_variant_priority_selects_highest_matching_rule()
    {
        var profile = CreateTestProfile();
        var composer = CreateComposer(profile);
        var style = new MusicStyle(MusicStyleId, "Default", profile.ProfileId, 20.0);

        var cluster = new NeumeCluster(
            new InlineId("inl_1"),
            Sec1,
            new SignId("neume.apostrophos"), // Narrow widthClass
            [
                new SignComponent(new ComponentId("cmp_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                new SignComponent(new ComponentId("cmp_2"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above),
            ]);

        var result = composer.Compose(cluster, style);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);

        var klasmaPart = Assert.Single(result.Value.NotationParts, static p => p.SignId == new SignId("time.klasma"));
        // Priority 20 (PresentComponentSignIds: time.gorgon -> glyphId 90) beats priority 10 (Narrow -> glyphId 65).
        Assert.Equal(90u, klasmaPart.GlyphId);
        Assert.Equal(0.0, result.Value.ZeroAdvanceBackstrikeDriftPt);
        Assert.Equal(12.0, result.Value.AdvanceWidthPt, 3);
    }

    [Fact]
    public void AnchorToBase_and_ExplicitEm_advance_and_visual_overrides_are_applied()
    {
        var profile = CreateTestProfile();
        var composer = CreateComposer(profile);
        var style = new MusicStyle(MusicStyleId, "Default", profile.ProfileId, 20.0);

        var compId = new ComponentId("cmp_anchor");
        var cluster = new NeumeCluster(
            new InlineId("inl_2"),
            Sec1,
            new SignId("neume.oligon"),
            [new SignComponent(compId, new SignId("quality.anchor_test"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            visualOverrides: new VisualOverrides(
                baseOffsetEm: new OffsetEm(0.1, 0.0),
                componentOverrides: [new ComponentVisualOverride(compId, new OffsetEm(0.05, 0.1), "#00AA00")]));

        var result = composer.Compose(cluster, style);
        Assert.True(result.IsSuccess);

        var basePart = Assert.Single(result.Value.NotationParts, static p => p.Kind == ClusterPartKind.Base);
        Assert.Equal(2.0, basePart.PositionPt.X, 3); // 0.1 * 20

        var compPart = Assert.Single(result.Value.NotationParts, static p => p.Kind == ClusterPartKind.Component);
        // BaseOriginX(2.0) + Anchor.X(0.5*20=10.0) - Attach.X(0.1*20=2.0) + Override.X(0.05*20=1.0) = 11.0
        Assert.Equal(11.0, compPart.PositionPt.X, 3);
        // BaseOriginY(0.0) - (Anchor.Y(0.8*20=16.0) - Attach.Y(0)) - Override.Y(0.1*20=2.0) = -18.0
        Assert.Equal(-18.0, compPart.PositionPt.Y, 3);
        Assert.Equal("#00AA00", compPart.ColorHex);
        // BaseOriginX(2.0) + BaseAdvance(12.0) + ExplicitEm(0.25 * 20 = 5.0) -> 19.0
        Assert.Equal(19.0, result.Value.AdvanceWidthPt, 3);
    }

    [Fact]
    public void Lyrics_centering_computes_symmetric_overhang_and_anti_collision_clearance()
    {
        var profile = CreateTestProfile();
        var composer = CreateComposer(profile);
        var style = new MusicStyle(MusicStyleId, "Default", profile.ProfileId, 20.0);

        var cluster = new NeumeCluster(
            new InlineId("inl_3"),
            Sec1,
            new SignId("neume.oligon"),
            [new SignComponent(new ComponentId("cmp_below"), new SignId("quality.below_test"), SemanticRole.AttachedComponent, AnchorRole.Below)],
            lyrics: new LyricsAttachment("Doamne"));

        var result = composer.Compose(cluster, style);
        Assert.True(result.IsSuccess);

        var composed = result.Value;
        Assert.NotNull(composed.Lyrics);
        Assert.NotNull(composed.LyricsBoundsPt);

        // Below component extends to Y = +12.0, so lyrics top must be >= NeumeBoundsPt.Bottom.
        Assert.True(composed.NeumeBoundsPt.Bottom >= 12.0);
        Assert.True(composed.LyricsBoundsPt.Value.Top >= composed.NeumeBoundsPt.Bottom);

        // Long syllable extends past base advance (12 pt) on both left and right.
        Assert.True(composed.LeftOverhangPt > 0.0);
        Assert.True(composed.RightOverhangPt > 0.0);
    }

    [Fact]
    public void Unmapped_sign_fails_with_FontSignNotMapped_diagnostic()
    {
        var profile = CreateTestProfile();
        var composer = CreateComposer(profile);
        var style = new MusicStyle(MusicStyleId, "Default", profile.ProfileId, 20.0);

        var cluster = new NeumeCluster(
            new InlineId("inl_err"),
            Sec1,
            new SignId("neume.unmapped"));

        var result = composer.Compose(cluster, style);
        Assert.True(result.IsFailure);
        Assert.Equal(DiagnosticCodes.FontSignNotMapped, result.Error.Code);
    }

    private static ClusterComposer CreateComposer(NotationFontProfile profile)
        => new(new FakeFontResolver(profile), new FakeGlyphMetrics(), new FakeTextShaper());

    private static NotationFontProfile CreateTestProfile()
    {
        var subFont = new SubFontDescriptor(
            "test_sub",
            "Test.ttf",
            "Test",
            SubFontRole.PrimaryNotation,
            2048,
            CmapMode.SymbolPua);

        var signs = ImmutableArray.Create(
            new SignMapping(
                new SignId("neume.oligon"),
                new GlyphRef("test_sub", glyphId: 49),
                PlacementMode.Advance,
                AdvancePolicy.UseFontAdvance,
                widthClass: WidthClass.Wide,
                anchors: ImmutableDictionary<AnchorRole, CoordinatePoint>.Empty
                    .Add(AnchorRole.Above, new CoordinatePoint(0.5, 0.8))),
            new SignMapping(
                new SignId("neume.apostrophos"),
                new GlyphRef("test_sub", glyphId: 33),
                PlacementMode.Advance,
                AdvancePolicy.UseFontAdvance,
                widthClass: WidthClass.Narrow),
            new SignMapping(
                new SignId("time.klasma"),
                new GlyphRef("test_sub", glyphId: 97),
                PlacementMode.BackstrikeFromBaseEnd,
                AdvancePolicy.ZeroAdvance,
                contextualVariants:
                [
                    new ContextualVariantRule(
                        new ContextualCondition(baseWidthClass: WidthClass.Narrow),
                        new GlyphRef("test_sub", glyphId: 65),
                        priority: 10),
                    new ContextualVariantRule(
                        new ContextualCondition(presentComponentSignIds: [new SignId("time.gorgon")]),
                        new GlyphRef("test_sub", glyphId: 90),
                        priority: 20),
                ]),
            new SignMapping(
                new SignId("time.gorgon"),
                new GlyphRef("test_sub", glyphId: 115),
                PlacementMode.BackstrikeFromBaseEnd,
                AdvancePolicy.ZeroAdvance),
            new SignMapping(
                new SignId("quality.anchor_test"),
                new GlyphRef("test_sub", glyphId: 200),
                PlacementMode.AnchorToBase,
                AdvancePolicy.ExplicitEm,
                explicitAdvanceEm: 0.25,
                attachPoint: new CoordinatePoint(0.1, 0.0)),
            new SignMapping(
                new SignId("quality.below_test"),
                new GlyphRef("test_sub", glyphId: 201),
                PlacementMode.BackstrikeFromBaseEnd,
                AdvancePolicy.ZeroAdvance));

        return new NotationFontProfile(
            "1.0.0",
            new FontProfileId("test-profile"),
            "1.0.0",
            "Test Profile",
            CompositionStrategy.GeometricAnchors,
            new LicensingMetadata("Test", false, false, false),
            [subFont],
            new ProfileMetrics(20.0, 0.25, -0.35, 0.0),
            signs);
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
        {
            var gid = (uint)(glyphRef.GlyphId ?? glyphRef.CharCode ?? 1);
            var bounds = gid switch
            {
                201 => new RectPt(-8, 4, 8, 8), // extends to Bottom = +12
                _ => new RectPt(0, -10, 12, 8),
            };
            return Result.Ok(new NotationGlyphMetrics(gid, 12.0, bounds));
        }
    }

    private sealed class FakeTextShaper : ITextShaper
    {
        public Result<ShapedTextResult, Diagnostic> Shape(string text, ResolvedFontRef font, string? language = null)
        {
            var width = text.Length * 6.0;
            var glyphs = Enumerable.Range(0, text.Length)
                .Select(i => new ShapedGlyph((uint)(100 + i), i, 6.0, 0, 0, new RectPt(i * 6.0, -8, 6.0, 8)))
                .ToImmutableArray();
            var map = Enumerable.Range(0, text.Length).ToImmutableArray();
            return Result.Ok(new ShapedTextResult(glyphs, map, width, new RectPt(0, -8, width, 8)));
        }
    }
}
