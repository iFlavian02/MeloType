using System.Collections.Immutable;
using System.Globalization;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

public sealed class WrappedParagraphGoldenTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");
    private static readonly BlockId ParaId = new("blk_wrap_1");

    public static IEnumerable<object[]> GetWrappedFixtures()
    {
        yield return
        [
            "wrapped_ro_polytonic_greek",
            170.0,
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new MartyriaNode(
                        new InlineId("inl_w1_mart"),
                        Sec1,
                        new SignId("martyria.pa_note"),
                        new SignId("martyria.pa_sign"),
                        PitchDescriptor.Pa,
                        MartyriaRole.SectionOpening,
                        DocumentStyles.BuiltinMusicStyleId),
                    new NeumeCluster(
                        new InlineId("inl_w1_c1"),
                        Sec1,
                        new SignId("neume.oligon"),
                        [new SignComponent(new ComponentId("cmp_w1_1"), new SignId("fthora.diatonic_ni"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        new LyricsAttachment("ăâîșț", language: "ro")),
                    new TextRun(new InlineId("inl_w1_t1"), "Κύριε ἐλέησον, ψυχῶν ἡμῶν ", DocumentStyles.BuiltinTextStyleId),
                    new NeumeCluster(
                        new InlineId("inl_w1_c2"),
                        Sec1,
                        new SignId("neume.oligon_kentima_above"),
                        [new SignComponent(new ComponentId("cmp_w1_2"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below)],
                        new LyricsAttachment("ψυχῶν", language: "el")),
                    new TextRun(new InlineId("inl_w1_t2"), "Doamne miluiește-ne pe noi.", DocumentStyles.BuiltinTextStyleId),
                ]),
        ];

        yield return
        [
            "wrapped_wide_lyrics_and_text_both_sides",
            150.0,
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new TextRun(new InlineId("inl_w2_t_before"), "Glasul 1 (început): ", DocumentStyles.BuiltinTextStyleId),
                    new NeumeCluster(
                        new InlineId("inl_w2_c1"),
                        Sec1,
                        new SignId("neume.oligon"),
                        lyrics: new LyricsAttachment("Doam", language: "ro")),
                    new NeumeCluster(
                        new InlineId("inl_w2_c2"),
                        Sec1,
                        new SignId("neume.petaste"),
                        [new SignComponent(new ComponentId("cmp_w2_2"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                        lyrics: new LyricsAttachment("miluiește-ne", language: "ro"),
                        isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))),
                    new NeumeCluster(
                        new InlineId("inl_w2_c3"),
                        Sec1,
                        new SignId("neume.ison"),
                        lyrics: new LyricsAttachment("pe", language: "ro")),
                    new TextRun(new InlineId("inl_w2_t_after"), " — sfârșit și slavă lui Dumnezeu.", DocumentStyles.BuiltinTextStyleId),
                ]),
        ];

        yield return
        [
            "wrapped_manual_break_and_permitted_boundaries",
            160.0,
            new FlowParagraph(
                ParaId,
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new TextRun(new InlineId("inl_w3_t1"), "Slavă Tatălui și\u00A0Fiului și Sfântului Duh", DocumentStyles.BuiltinTextStyleId),
                    new SoftLineBreak(new InlineId("inl_w3_br")),
                    new NeumeCluster(new InlineId("inl_w3_c1"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("A", language: "ro")),
                    new TextRun(new InlineId("inl_w3_t2"), "acum-pururea și-n vecii vecilor, amin.", DocumentStyles.BuiltinTextStyleId),
                ]),
        ];
    }

    [Theory]
    [MemberData(nameof(GetWrappedFixtures))]
    public void Wrapped_paragraph_matches_golden_with_exact_spans_and_legacy_unbounded_equivalence(
        string fixtureName,
        double maxWidthPt,
        FlowParagraph paragraph)
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var engine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var styles = MixedRowGoldenTests.CreateTestStyles();

        var firstRun = engine.LayoutParagraphWrapped(paragraph, styles, maxWidthPt, cancellationToken: TestContext.Current.CancellationToken);
        var secondRun = engine.LayoutParagraphWrapped(paragraph, styles, maxWidthPt, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(firstRun.IsSuccess, firstRun.IsFailure ? firstRun.Error.Message : string.Empty);
        Assert.True(secondRun.IsSuccess);

        var wrapped = firstRun.Value;
        Assert.True(wrapped.Rows.Length >= 2);
        Assert.DoesNotContain(wrapped.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutLineOverflow);

        // Deterministic across repeated runs.
        Assert.Equal(wrapped.Rows.Length, secondRun.Value.Rows.Length);
        Assert.Equal(wrapped.BoundsPt, secondRun.Value.BoundsPt);

        // Zero .notdef glyphs and zero horizontal overlap within every visual row.
        for (var r = 0; r < wrapped.Rows.Length; r++)
        {
            var row = wrapped.Rows[r];
            Assert.Equal(r, row.Line.LineIndex);

            Assert.All(row.Line.GlyphRuns, static run =>
                Assert.All(run.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId)));

            var contentFragments = row.Fragments
                .Where(static f => f.Kind != LineFragmentKind.SoftLineBreak)
                .ToArray();
            for (var i = 1; i < contentFragments.Length; i++)
            {
                var prev = contentFragments[i - 1];
                var curr = contentFragments[i];
                Assert.True(
                    prev.BoundsPt.Right <= curr.BoundsPt.Left + 1e-4,
                    $"Row {r} fragment {i - 1} ({prev.InlineId.Value}) right {prev.BoundsPt.Right:F3} overlaps fragment {i} ({curr.InlineId.Value}) left {curr.BoundsPt.Left:F3}.");
            }
        }

        // Exact contiguous grapheme source spans for every TextRun.
        var allFragments = wrapped.Rows.SelectMany(static r => r.Fragments).ToImmutableArray();
        foreach (var textRun in paragraph.Inlines.OfType<TextRun>())
        {
            var slices = allFragments.Where(f => f.InlineId == textRun.Id).ToArray();
            Assert.NotEmpty(slices);
            Assert.Equal(0, slices[0].GraphemeStartOffset);
            for (var i = 1; i < slices.Length; i++)
            {
                Assert.Equal(slices[i - 1].GraphemeEndOffset, slices[i].GraphemeStartOffset);
            }

            var expectedGraphemeCount = CountGraphemes(textRun.Text);
            Assert.Equal(expectedGraphemeCount, slices[^1].GraphemeEndOffset);
        }

        // Legacy unbounded equivalence.
        var legacy = engine.LayoutParagraph(paragraph, styles).Value;
        var unbounded = engine.LayoutParagraphWrapped(paragraph, styles, double.PositiveInfinity, cancellationToken: TestContext.Current.CancellationToken).Value;
        Assert.Equal(legacy.Line.BoundsPt, unbounded.BoundsPt);
        Assert.Equal(legacy.Line.BaselineYPt, unbounded.Rows[0].Line.BaselineYPt, 6);
        Assert.Equal(legacy.Fragments.Length, unbounded.Rows.Sum(static r => r.Fragments.Length));

        var payload = new
        {
            fixture = fixtureName,
            maxWidthPt = GeometricGoldenHelper.Round3(maxWidthPt),
            paragraphBoundsPt = GeometricGoldenHelper.SerializeRect(wrapped.BoundsPt),
            rows = wrapped.Rows.Select(static r => new
            {
                lineIndex = r.Line.LineIndex,
                baselineYPt = GeometricGoldenHelper.Round3(r.Line.BaselineYPt),
                boundsPt = GeometricGoldenHelper.SerializeRect(r.Line.BoundsPt),
                hasOverflow = r.HasOverflow,
                endsWithSoftLineBreak = r.EndsWithSoftLineBreak,
                glyphRunCount = r.Line.GlyphRuns.Length,
                fragments = r.Fragments.Select(static f => new
                {
                    kind = f.Kind.ToString(),
                    inlineId = f.InlineId.Value,
                    originXPt = GeometricGoldenHelper.Round3(f.OriginPt.X),
                    originYPt = GeometricGoldenHelper.Round3(f.OriginPt.Y),
                    advanceWidthPt = GeometricGoldenHelper.Round3(f.AdvanceWidthPt),
                    boundsPt = GeometricGoldenHelper.SerializeRect(f.BoundsPt),
                    coreBoundsPt = GeometricGoldenHelper.SerializeRect(f.CoreBoundsPt),
                    graphemeStartOffset = f.GraphemeStartOffset,
                    graphemeLength = f.GraphemeLength,
                    lyricsText = f.LyricsText,
                }).ToArray(),
            }).ToArray(),
        };

        GeometricGoldenHelper.AssertMatchesGolden("S06.1", fixtureName, payload);
    }

    [Fact]
    public void Overwide_text_and_neume_with_wide_syllable_are_diagnosed_on_own_rows_and_remainder_continues()
    {
        using var resolver = new DefaultFontResolver();
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var engine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var styles = MixedRowGoldenTests.CreateTestStyles();

        var overwideTextId = new InlineId("inl_ov_text");
        var overwideWord = "Anticonstituționalistele";
        var trailingTextId = new InlineId("inl_ov_after_text");

        var textPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(overwideTextId, $"Un {overwideWord} cuvânt", DocumentStyles.BuiltinTextStyleId),
                new NeumeCluster(trailingTextId, Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("pa")),
            ]);

        var textWrapped = engine.LayoutParagraphWrapped(textPara, styles, maxWidthPt: 75.0, cancellationToken: TestContext.Current.CancellationToken).Value;
        var textDiag = Assert.Single(textWrapped.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutLineOverflow);
        Assert.Equal(DiagnosticSeverity.Warning, textDiag.Severity);
        Assert.Equal(overwideTextId.Value, textDiag.SourceId);

        var textOverflowRow = Assert.Single(textWrapped.Rows, static r => r.HasOverflow);
        Assert.Single(textOverflowRow.Fragments);
        Assert.Contains(textWrapped.Rows.Skip(textWrapped.Rows.IndexOf(textOverflowRow) + 1).SelectMany(static r => r.Fragments), f => f.InlineId == trailingTextId);

        // Overwide neume cluster with a wide syllable followed by more content.
        var wideClusterId = new InlineId("inl_ov_cluster");
        var afterClusterId = new InlineId("inl_ov_next_cluster");
        var wideCluster = new NeumeCluster(
            wideClusterId,
            Sec1,
            new SignId("neume.petaste"),
            lyrics: new LyricsAttachment("binecuvântează-ne", language: "ro"));

        var clusterPara = new FlowParagraph(
            ParaId,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_ov_prev"), Sec1, new SignId("neume.oligon"), lyrics: new LyricsAttachment("a")),
                wideCluster,
                new NeumeCluster(afterClusterId, Sec1, new SignId("neume.ison"), lyrics: new LyricsAttachment("pa")),
            ]);

        var authoredSingle = engine.LayoutParagraph(
            new FlowParagraph(ParaId, DocumentStyles.BuiltinParagraphStyleId, inlines: [wideCluster]),
            styles).Value;
        var clusterWrapped = engine.LayoutParagraphWrapped(clusterPara, styles, maxWidthPt: 60.0, cancellationToken: TestContext.Current.CancellationToken).Value;

        var clusterDiag = Assert.Single(clusterWrapped.Diagnostics, static d => d.Code == DiagnosticCodes.LayoutLineOverflow);
        Assert.Equal(DiagnosticSeverity.Warning, clusterDiag.Severity);
        Assert.Equal(wideClusterId.Value, clusterDiag.SourceId);

        var clusterOverflowRow = Assert.Single(clusterWrapped.Rows, static r => r.HasOverflow);
        var clusterOverflowFrag = Assert.Single(clusterOverflowRow.Fragments);
        Assert.Equal(wideClusterId, clusterOverflowFrag.InlineId);
        Assert.Equal(authoredSingle.Fragments[0].BoundsPt.Width, clusterOverflowFrag.BoundsPt.Width, 6);
        Assert.Contains(clusterWrapped.Rows.Skip(clusterWrapped.Rows.IndexOf(clusterOverflowRow) + 1).SelectMany(static r => r.Fragments), f => f.InlineId == afterClusterId);
    }

    private static int CountGraphemes(string text)
    {
        var count = 0;
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            count++;
        }

        return count;
    }
}
