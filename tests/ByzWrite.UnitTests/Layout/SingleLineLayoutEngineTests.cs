using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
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

    [Fact]
    public void Adding_taller_neumes_and_stacked_signs_above_or_below_does_not_shift_existing_elements()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var firstCluster = new NeumeCluster(new InlineId("inl_1"), Sec1, new SignId("neume.oligon"));
        var basePara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [firstCluster]);

        var expandedPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                firstCluster,
                new NeumeCluster(
                    new InlineId("inl_2"),
                    Sec1,
                    new SignId("neume.petaste"),
                    [
                        new SignComponent(new ComponentId("cmp_above"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                        new SignComponent(new ComponentId("cmp_below"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below),
                    ],
                    lyrics: new LyricsAttachment("Doam"),
                    isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
            ]);

        var baseResult = engine.LayoutParagraph(basePara, styles).Value;
        var expandedResult = engine.LayoutParagraph(expandedPara, styles).Value;

        Assert.Equal(baseResult.Line.BaselineYPt, expandedResult.Line.BaselineYPt, 6);
        Assert.Equal(baseResult.Fragments[0].OriginPt.Y, expandedResult.Fragments[0].OriginPt.Y, 6);
        Assert.Equal(baseResult.Fragments[0].CoreBoundsPt.Top, expandedResult.Fragments[0].CoreBoundsPt.Top, 6);
        Assert.Equal(baseResult.Fragments[0].CoreBoundsPt.Bottom, expandedResult.Fragments[0].CoreBoundsPt.Bottom, 6);
        Assert.Equal(baseResult.Line.GlyphRuns[0].Glyphs[0].PositionPt.Y, expandedResult.Line.GlyphRuns[0].Glyphs[0].PositionPt.Y, 6);
    }

    [Fact]
    public void Free_text_aligns_to_same_visual_baseline_as_neume_clusters()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var textRun = new TextRun(new InlineId("inl_t1"), "(Glas 1)", DocumentStyles.BuiltinTextStyleId);
        var neumeCluster = new NeumeCluster(new InlineId("inl_c1"), Sec1, new SignId("neume.oligon"));

        var mixedPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [neumeCluster, textRun]);
        var textOnlyPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [textRun]);

        var mixedResult = engine.LayoutParagraph(mixedPara, styles).Value;
        var textOnlyResult = engine.LayoutParagraph(textOnlyPara, styles).Value;

        var neumeFragment = mixedResult.Fragments[0];
        var textFragment = mixedResult.Fragments[1];

        Assert.Equal(mixedResult.Line.BaselineYPt, textFragment.OriginPt.Y, 6);
        Assert.Equal(neumeFragment.CoreBoundsPt.Bottom, textFragment.OriginPt.Y, 6);
        Assert.Equal(textOnlyResult.Line.BaselineYPt, mixedResult.Line.BaselineYPt, 6);
        Assert.Equal(textOnlyResult.Fragments[0].OriginPt.Y, textFragment.OriginPt.Y, 6);
    }

    [Fact]
    public void Wrapped_unconstrained_matches_legacy_single_line_geometry()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var para = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(new InlineId("inl_t0"), "Glas 1: ", DocumentStyles.BuiltinTextStyleId),
                new NeumeCluster(
                    new InlineId("inl_c1"),
                    Sec1,
                    new SignId("neume.oligon"),
                    [new SignComponent(new ComponentId("cmp_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                    lyrics: new LyricsAttachment("Doamne")),
                new SoftLineBreak(new InlineId("inl_br")),
                new NeumeCluster(new InlineId("inl_c2"), Sec1, new SignId("neume.petaste"), lyrics: new LyricsAttachment("miluiește")),
                new TextRun(new InlineId("inl_t1"), " amen.", DocumentStyles.BuiltinTextStyleId),
            ]);

        var legacy = engine.LayoutParagraph(para, styles, originXPt: 12.0, lineIndex: 3).Value;
        var wrapped = engine.LayoutParagraphWrapped(para, styles, double.PositiveInfinity, originXPt: 12.0, startingLineIndex: 3, cancellationToken: TestContext.Current.CancellationToken).Value;

        Assert.Equal(2, wrapped.Rows.Length);
        Assert.Equal(3, wrapped.Rows[0].Line.LineIndex);
        Assert.Equal(4, wrapped.Rows[1].Line.LineIndex);
        Assert.True(wrapped.Rows[0].EndsWithSoftLineBreak);
        Assert.False(wrapped.Rows[1].EndsWithSoftLineBreak);

        Assert.Equal(legacy.Line.BoundsPt, wrapped.BoundsPt);
        Assert.Equal(legacy.Line.BaselineYPt, wrapped.Rows[0].Line.BaselineYPt, 6);

        var flatFragments = wrapped.Rows.SelectMany(static r => r.Fragments).ToImmutableArray();
        Assert.Equal(legacy.Fragments.Length, flatFragments.Length);
        for (var i = 0; i < legacy.Fragments.Length; i++)
        {
            Assert.Equal(legacy.Fragments[i].InlineId, flatFragments[i].InlineId);
            Assert.Equal(legacy.Fragments[i].OriginPt, flatFragments[i].OriginPt);
            Assert.Equal(legacy.Fragments[i].BoundsPt, flatFragments[i].BoundsPt);
            Assert.Equal(legacy.Fragments[i].CoreBoundsPt, flatFragments[i].CoreBoundsPt);
        }

        var flatRuns = wrapped.Rows.SelectMany(static r => r.Line.GlyphRuns).ToImmutableArray();
        Assert.Equal(legacy.Line.GlyphRuns.Length, flatRuns.Length);
        for (var i = 0; i < legacy.Line.GlyphRuns.Length; i++)
        {
            Assert.Equal(legacy.Line.GlyphRuns[i].BoundsPt, flatRuns[i].BoundsPt);
            Assert.Equal(legacy.Line.GlyphRuns[i].OriginPt, flatRuns[i].OriginPt);
        }
    }

    [Fact]
    public void Wrapped_breaks_at_permitted_boundaries_preserving_grapheme_spans_ids_and_manual_offsets()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var textId = new InlineId("inl_text_long");
        var text = "alpha beta-gamma delta\u00A0epsilon zeta";
        var clusterId = new InlineId("inl_c_offset");
        var compId = new ComponentId("cmp_klasma");
        var breakId = new InlineId("inl_soft_break");

        var cluster = new NeumeCluster(
            clusterId,
            Sec1,
            new SignId("neume.petaste"),
            [new SignComponent(compId, new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            lyrics: new LyricsAttachment("miluiește"),
            isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni")),
            visualOverrides: new VisualOverrides(
                baseOffsetEm: new OffsetEm(0.1, 0.0),
                lyricsOffsetEm: new OffsetEm(0.05, 0.0),
                extraSpaceBeforeEm: 0.2,
                extraSpaceAfterEm: 0.2));

        var para = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(textId, text, DocumentStyles.BuiltinTextStyleId),
                cluster,
                new SoftLineBreak(breakId),
                new TextRun(new InlineId("inl_after"), "after break", DocumentStyles.BuiltinTextStyleId),
            ]);

        var wrappedResult = engine.LayoutParagraphWrapped(para, styles, maxWidthPt: 110.0, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(wrappedResult.IsSuccess);
        var wrapped = wrappedResult.Value;

        Assert.True(wrapped.Rows.Length >= 4);
        Assert.DoesNotContain(wrapped.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutLineOverflow);

        // Verify deterministic row ordering and vertical progression.
        for (var i = 0; i < wrapped.Rows.Length; i++)
        {
            Assert.Equal(i, wrapped.Rows[i].Line.LineIndex);
            if (i > 0)
            {
                Assert.True(wrapped.Rows[i].Line.BoundsPt.Top > wrapped.Rows[i - 1].Line.BoundsPt.Bottom);
            }
        }

        // Verify exact contiguous grapheme ranges for the wrapped TextRun.
        var textFragments = wrapped.Rows
            .SelectMany(static r => r.Fragments)
            .Where(f => f.InlineId == textId)
            .ToArray();
        Assert.True(textFragments.Length >= 2);
        Assert.Equal(0, textFragments[0].GraphemeStartOffset);
        for (var i = 1; i < textFragments.Length; i++)
        {
            Assert.Equal(textFragments[i - 1].GraphemeEndOffset, textFragments[i].GraphemeStartOffset);
        }

        Assert.Equal(text.Length, textFragments[^1].GraphemeEndOffset);

        // Verify non-breaking space stayed indivisible (delta\u00A0epsilon on a single fragment).
        var nbspIndex = text.IndexOf('\u00A0');
        Assert.Contains(textFragments, f => f.GraphemeStartOffset <= nbspIndex && f.GraphemeEndOffset > nbspIndex + 1);

        // Verify musical IDs, component, ison, lyrics, and actual ink height are preserved on the cluster fragment.
        var clusterFrag = Assert.Single(wrapped.Rows.SelectMany(static r => r.Fragments), f => f.InlineId == clusterId);
        Assert.Equal(new SignId("neume.petaste"), clusterFrag.BaseSignId);
        Assert.Equal(new SignId("ison.ni"), clusterFrag.IsonSignId);
        Assert.Equal("miluiește", clusterFrag.LyricsText);
        Assert.Single(clusterFrag.Components, c => c.ComponentId == compId);

        // Verify LineHitTester uses GraphemeStartOffset on a wrapped TextRun fragment.
        var secondSlice = textFragments[1];
        var secondRow = wrapped.Rows.First(r => r.Fragments.Contains(secondSlice));
        var rowAsSingleLine = new SingleLineLayoutResult(secondRow.Line, secondRow.Fragments, wrapped.HitTestIndex, wrapped.Diagnostics);
        var hit = LineHitTester.HitTest(
            rowAsSingleLine,
            new PointPt(secondSlice.OriginPt.X + 7.0, secondSlice.BoundsPt.Top + 4.0));
        Assert.NotNull(hit);
        Assert.Equal(secondSlice.GraphemeStartOffset + 1, hit.GraphemeIndex);
        Assert.Equal(CaretPosition.InText(ParaId, textId, secondSlice.GraphemeStartOffset + 1), hit.CaretPosition);
    }

    [Fact]
    public void Wrapped_overwide_text_word_stays_on_own_line_with_diagnostic_and_continues()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var textId = new InlineId("inl_overwide_text");
        var overwideWord = "supercalifragilisticexpialidocious";
        var fullText = $"hi {overwideWord} end";
        var trailingClusterId = new InlineId("inl_trailing_cluster");

        var para = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(textId, fullText, DocumentStyles.BuiltinTextStyleId),
                new NeumeCluster(trailingClusterId, Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("a")),
            ]);

        var wrapped = engine.LayoutParagraphWrapped(para, styles, maxWidthPt: 70.0, cancellationToken: TestContext.Current.CancellationToken).Value;

        var overflowDiagnostics = wrapped.Diagnostics
            .Where(static d => d.Code == DiagnosticCodes.LayoutLineOverflow)
            .ToArray();
        var overflowDiag = Assert.Single(overflowDiagnostics);
        Assert.Equal(DiagnosticSeverity.Warning, overflowDiag.Severity);
        Assert.Equal(textId.Value, overflowDiag.SourceId);
        Assert.DoesNotContain(overwideWord, overflowDiag.Message, StringComparison.Ordinal);

        var overflowRow = Assert.Single(wrapped.Rows, static r => r.HasOverflow);
        var overflowFrag = Assert.Single(overflowRow.Fragments);
        Assert.Equal(textId, overflowFrag.InlineId);
        Assert.Equal(3, overflowFrag.GraphemeStartOffset);
        Assert.Equal(overwideWord.Length + 1, overflowFrag.GraphemeLength);
        Assert.Equal((overwideWord.Length + 1) * 7.0, overflowFrag.AdvanceWidthPt, 6);

        // Preceding word is on row before, following word + cluster laid out on row after.
        var overflowRowIndex = wrapped.Rows.IndexOf(overflowRow);
        Assert.True(overflowRowIndex > 0);
        Assert.True(overflowRowIndex < wrapped.Rows.Length - 1);
        Assert.Contains(wrapped.Rows.Skip(overflowRowIndex + 1).SelectMany(static r => r.Fragments), f => f.InlineId == trailingClusterId);
    }

    [Fact]
    public void Wrapped_overwide_neume_with_wide_syllable_stays_on_own_line_with_diagnostic_and_continues()
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();

        var firstId = new InlineId("inl_c1");
        var wideId = new InlineId("inl_c_wide");
        var afterId = new InlineId("inl_c3");
        var afterTextId = new InlineId("inl_t_after");
        var wideSyllable = "supercalifragilistic";

        var wideCluster = new NeumeCluster(wideId, Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment(wideSyllable));
        var para = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(firstId, Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("a")),
                wideCluster,
                new NeumeCluster(afterId, Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("b")),
                new TextRun(afterTextId, "ok", DocumentStyles.BuiltinTextStyleId),
            ]);

        var singleClusterLegacy = engine.LayoutParagraph(
            new FlowParagraph(ParaId, DocumentStyles.BuiltinParagraphStyleId, inlines: [wideCluster]),
            styles).Value;

        var wrapped = engine.LayoutParagraphWrapped(para, styles, maxWidthPt: 80.0, cancellationToken: TestContext.Current.CancellationToken).Value;

        var overflowDiag = Assert.Single(wrapped.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutLineOverflow);
        Assert.Equal(DiagnosticSeverity.Warning, overflowDiag.Severity);
        Assert.Equal(wideId.Value, overflowDiag.SourceId);
        Assert.DoesNotContain(wideSyllable, overflowDiag.Message, StringComparison.Ordinal);

        var overflowRow = Assert.Single(wrapped.Rows, static r => r.HasOverflow);
        var overflowFrag = Assert.Single(overflowRow.Fragments);
        Assert.Equal(wideId, overflowFrag.InlineId);

        // Authored geometry preserved (same width and lyrics width as unconstrained single-cluster layout).
        Assert.Equal(singleClusterLegacy.Fragments[0].BoundsPt.Width, overflowFrag.BoundsPt.Width, 6);
        Assert.Equal(singleClusterLegacy.Fragments[0].LyricsBoundsPt!.Value.Width, overflowFrag.LyricsBoundsPt!.Value.Width, 6);

        // Following content continues cleanly on subsequent row(s).
        var overflowRowIndex = wrapped.Rows.IndexOf(overflowRow);
        Assert.Equal(1, overflowRowIndex);
        Assert.True(wrapped.Rows.Length >= 3);
        var afterFragments = wrapped.Rows.Skip(overflowRowIndex + 1).SelectMany(static r => r.Fragments).ToArray();
        Assert.Contains(afterFragments, f => f.InlineId == afterId);
        Assert.Contains(afterFragments, f => f.InlineId == afterTextId);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-10.0)]
    [InlineData(double.NaN)]
    public void Wrapped_invalid_max_width_returns_diagnostic_failure(double invalidWidth)
    {
        var engine = CreateEngine();
        var styles = DocumentStyles.CreateDefault();
        var para = new FlowParagraph(ParaId, DocumentStyles.BuiltinParagraphStyleId, inlines: []);

        var result = engine.LayoutParagraphWrapped(para, styles, invalidWidth, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.IsFailure);
        Assert.Equal(DiagnosticCodes.DocInvalidDimensions, result.Error.Code);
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
                new SignMapping(new SignId("neume.petaste"), new GlyphRef("sub", glyphId: 50), PlacementMode.Advance),
                new SignMapping(new SignId("time.klasma"), new GlyphRef("sub", glyphId: 97), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("quality.psifiston"), new GlyphRef("sub", glyphId: 98), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
                new SignMapping(new SignId("ison.ni"), new GlyphRef("sub", glyphId: 99), PlacementMode.BackstrikeFromBaseEnd, AdvancePolicy.ZeroAdvance),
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
        {
            var id = (uint)(glyphRef.GlyphId ?? 1);
            var bounds = id switch
            {
                50 => new RectPt(0, -26, 12, 8),   // taller neume
                97 => new RectPt(0, -34, 8, 6),    // stacked sign above
                98 => new RectPt(0, -14, 10, 6),   // stacked sign below
                99 => new RectPt(0, -44, 10, 8),   // high ison mark
                _ => new RectPt(0, -23, 12, 4),    // oligon at elevated visual baseline (-19)
            };
            return Result.Ok(new NotationGlyphMetrics(id, 12.0, bounds));
        }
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
