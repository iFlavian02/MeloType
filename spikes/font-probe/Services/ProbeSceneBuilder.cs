using System.Collections.Immutable;
using ByzWrite.Spikes.FontProbe.Models;
using SkiaSharp;

namespace ByzWrite.Spikes.FontProbe.Services;

public static class ProbeSceneBuilder
{
    private const float PageWidthPt = 595.28f;
    private const float PageHeightPt = 841.89f;
    private const float MarginPt = 40f;

    private static readonly SKColor HeadingColor = new(0x0F, 0x17, 0x2A);
    private static readonly SKColor MutedColor = new(0x47, 0x55, 0x69);
    private static readonly SKColor InlineTextColor = new(0x1E, 0x29, 0x3B);
    private static readonly SKColor DividerColor = new(0xCB, 0xD5, 0xE1);

    public static ProbeDisplayList Build(NotationFontProfile profile, FontRegistry fonts)
    {
        var runs = ImmutableArray.CreateBuilder<PositionedGlyphRun>();
        var guides = ImmutableArray.CreateBuilder<GuideLine>();
        var mixedItems = ImmutableArray.CreateBuilder<MeasuredInlineItem>();

        float notationSizePt = profile.Metrics.DefaultFontSizePt;
        float lyricsSizePt = 10.5f;
        float inlineTextSizePt = 11.5f;
        float clusterGapPt = profile.Metrics.DefaultClusterGapEm * notationSizePt;

        int totalNotdef = 0;
        float zeroAdvanceDrift = 0f;

        float y = MarginPt + 14f;

        // Header
        y = AddTextLine(runs, fonts.TextFont, "heading",
            "ByzWrite — S00.2 Font Composition, Text Shaping & Unified Screen/PDF Probe",
            MarginPt, y, 13.5f, HeadingColor, ref totalNotdef);
        y += 14f;
        y = AddTextLine(runs, fonts.TextFont, "label",
            $"Profile: {profile.ProfileId} v{profile.ProfileVersion} | Strategy: {profile.CompositionStrategy} | Text font: {fonts.TextFont.FamilyName}",
            MarginPt, y, 9.0f, MutedColor, ref totalNotdef);
        y += 10f;
        guides.Add(new GuideLine(MarginPt, y, PageWidthPt - MarginPt, y, DividerColor, 0.75f));
        y += 18f;

        // Section 1: 15 Representative EZ Combinations
        y = AddTextLine(runs, fonts.TextFont, "heading",
            "1. Representative EZ Combinations (15 clusters across 5 EZ notation fonts, geometric backstrike & contextual variants)",
            MarginPt, y, 10.5f, HeadingColor, ref totalNotdef);
        y += 58f;

        ImmutableArray<ProbeClusterSpec> combinations = Build15Combinations();
        ComposeClusterRow(combinations.AsSpan(0, 8), profile, fonts, MarginPt, y, notationSizePt, lyricsSizePt, clusterGapPt + 10f,
            runs, ref totalNotdef, ref zeroAdvanceDrift, showLabels: true);

        y += 84f;
        ComposeClusterRow(combinations.AsSpan(8, 7), profile, fonts, MarginPt, y, notationSizePt, lyricsSizePt, clusterGapPt + 10f,
            runs, ref totalNotdef, ref zeroAdvanceDrift, showLabels: true);

        y += 30f;
        guides.Add(new GuideLine(MarginPt, y, PageWidthPt - MarginPt, y, DividerColor, 0.75f));
        y += 18f;

        // Section 2: Romanian Diacritics & Greek Polytonic Syllables
        y = AddTextLine(runs, fonts.TextFont, "heading",
            "2. Romanian Diacritics (ă â î ș ț / Ă Â Î Ș Ț) & Greek Polytonic (U+1F00..U+1FFF) Syllables",
            MarginPt, y, 10.5f, HeadingColor, ref totalNotdef);
        y += 38f;

        ImmutableArray<ProbeClusterSpec> romanianRow = ImmutableArray.Create(
            new ProbeClusterSpec("RO1", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "ă-â"),
            new ProbeClusterSpec("RO2", "", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.klasma")), "î-ș"),
            new ProbeClusterSpec("RO3", "", "neume.petaste", ImmutableArray.Create(new ComponentSpec("quality.omalon")), "țî"),
            new ProbeClusterSpec("RO4", "", "neume.apostrophos", ImmutableArray<ComponentSpec>.Empty, "Ă-Â"),
            new ProbeClusterSpec("RO5", "", "neume.elafron", ImmutableArray<ComponentSpec>.Empty, "Î-Ș"),
            new ProbeClusterSpec("RO6", "", "neume.oligon_kentima_above", ImmutableArray.Create(new ComponentSpec("time.gorgon")), "Ță"),
            new ProbeClusterSpec("RO7", "", "neume.ison", ImmutableArray.Create(new ComponentSpec("time.hapli")), "știi")
        );
        ComposeClusterRow(romanianRow.AsSpan(), profile, fonts, MarginPt, y, notationSizePt, lyricsSizePt, clusterGapPt + 10f,
            runs, ref totalNotdef, ref zeroAdvanceDrift, showLabels: false);

        y += 58f;

        ImmutableArray<ProbeClusterSpec> greekRow = ImmutableArray.Create(
            new ProbeClusterSpec("EL1", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "Κύ-"),
            new ProbeClusterSpec("EL2", "", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.klasma")), "ρι-"),
            new ProbeClusterSpec("EL3", "", "neume.apostrophos", ImmutableArray<ComponentSpec>.Empty, "ε,"),
            new ProbeClusterSpec("EL4", "", "neume.oligon", ImmutableArray<ComponentSpec>.Empty, "ἐ-"),
            new ProbeClusterSpec("EL5", "", "neume.petaste", ImmutableArray.Create(new ComponentSpec("quality.omalon")), "λέ-"),
            new ProbeClusterSpec("EL6", "", "neume.apostrophos", ImmutableArray<ComponentSpec>.Empty, "η-"),
            new ProbeClusterSpec("EL7", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "σον"),
            new ProbeClusterSpec("EL8", "", "neume.oligon_kentima_above", ImmutableArray<ComponentSpec>.Empty, "ψυ-"),
            new ProbeClusterSpec("EL9", "", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.klasma")), "χῶν"),
            new ProbeClusterSpec("EL10", "", "neume.elafron", ImmutableArray<ComponentSpec>.Empty, "ἡ-"),
            new ProbeClusterSpec("EL11", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "μῶν")
        );
        ComposeClusterRow(greekRow.AsSpan(), profile, fonts, MarginPt, y, notationSizePt, lyricsSizePt, clusterGapPt + 6f,
            runs, ref totalNotdef, ref zeroAdvanceDrift, showLabels: false);

        y += 30f;
        guides.Add(new GuideLine(MarginPt, y, PageWidthPt - MarginPt, y, DividerColor, 0.75f));
        y += 18f;

        // Section 3: Mixed Line (Neume -> Free Text -> Neume) on shared visual baseline
        y = AddTextLine(runs, fonts.TextFont, "heading",
            "3. Mixed Line (Neume → Free Text → Neume on shared baseline)",
            MarginPt, y, 10.5f, HeadingColor, ref totalNotdef);
        y += 38f;

        float textBaselineY = y;
        // EZ notation glyphs sit ~0.87..1.27 em above EZ baseline 0; shift EZ baseline down by +0.72*em so neumes align visually with text x-height.
        float mixedNotationBaselineY = textBaselineY + 0.72f * notationSizePt;
        float cursorX = MarginPt;
        float inlineGap = 6.0f;

        ImmutableArray<ProbeClusterSpec> leftMixed = ImmutableArray.Create(
            new ProbeClusterSpec("MX1", "", "martyria.mode_pa", ImmutableArray<ComponentSpec>.Empty),
            new ProbeClusterSpec("MX2", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "Doam-", "ison.pa"),
            new ProbeClusterSpec("MX3", "", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.klasma")), "ne")
        );

        foreach (ProbeClusterSpec spec in leftMixed)
        {
            ComposedCluster c = ClusterComposer.Compose(spec, profile, fonts, cursorX, mixedNotationBaselineY, notationSizePt, lyricsSizePt);
            if (c.TotalBoundsPt.Left < cursorX)
            {
                float fixShift = cursorX - c.TotalBoundsPt.Left;
                c = ClusterComposer.Compose(spec, profile, fonts, cursorX + fixShift, mixedNotationBaselineY, notationSizePt, lyricsSizePt);
            }
            runs.AddRange(c.Runs);
            totalNotdef += c.NotdefCount;
            zeroAdvanceDrift += c.ZeroAdvanceBackstrikeDriftPt;
            mixedItems.Add(new MeasuredInlineItem("cluster", spec.Id, c.TotalBoundsPt));
            cursorX = Math.Max(cursorX + c.CursorAdvancePt, c.TotalBoundsPt.Right) + clusterGapPt;
        }

        cursorX += inlineGap;
        ShapedTextResult inlineText = TextShaper.ShapeText(
            fonts.TextFont,
            "(Glas 1 — ș/ț, τῷ Θεῷ)",
            "inline-text",
            cursorX,
            textBaselineY,
            inlineTextSizePt,
            InlineTextColor);
        runs.Add(inlineText.Run);
        totalNotdef += inlineText.Run.NotdefCount;
        mixedItems.Add(new MeasuredInlineItem("text", "inline-rubric", inlineText.Run.BoundsPt));
        cursorX = Math.Max(cursorX + inlineText.TotalAdvancePt, inlineText.Run.BoundsPt.Right) + inlineGap + clusterGapPt;

        ImmutableArray<ProbeClusterSpec> rightMixed = ImmutableArray.Create(
            new ProbeClusterSpec("MX4", "", "neume.petaste", ImmutableArray.Create(new ComponentSpec("quality.omalon")), "la"),
            new ProbeClusterSpec("MX5", "", "neume.apostrophos", ImmutableArray.Create(new ComponentSpec("fthora.diatonic_ni")), "Ti-"),
            new ProbeClusterSpec("MX6", "", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "ne")
        );

        foreach (ProbeClusterSpec spec in rightMixed)
        {
            ComposedCluster c = ClusterComposer.Compose(spec, profile, fonts, cursorX, mixedNotationBaselineY, notationSizePt, lyricsSizePt);
            if (c.TotalBoundsPt.Left < cursorX)
            {
                float fixShift = cursorX - c.TotalBoundsPt.Left;
                c = ClusterComposer.Compose(spec, profile, fonts, cursorX + fixShift, mixedNotationBaselineY, notationSizePt, lyricsSizePt);
            }
            runs.AddRange(c.Runs);
            totalNotdef += c.NotdefCount;
            zeroAdvanceDrift += c.ZeroAdvanceBackstrikeDriftPt;
            mixedItems.Add(new MeasuredInlineItem("cluster", spec.Id, c.TotalBoundsPt));
            cursorX = Math.Max(cursorX + c.CursorAdvancePt, c.TotalBoundsPt.Right) + clusterGapPt;
        }

        int mixedCollisions = 0;
        ImmutableArray<MeasuredInlineItem> mixedArray = mixedItems.ToImmutable();
        for (int i = 1; i < mixedArray.Length; i++)
        {
            if (mixedArray[i - 1].BoundsPt.Right > mixedArray[i].BoundsPt.Left + 0.01f)
            {
                mixedCollisions++;
            }
        }

        // Section 4: Footer Summary
        float footerY = PageHeightPt - MarginPt - 28f;
        guides.Add(new GuideLine(MarginPt, footerY - 14f, PageWidthPt - MarginPt, footerY - 14f, DividerColor, 0.75f));

        ImmutableArray<PositionedGlyphRun> runsSnapshot = runs.ToImmutable();
        int totalGlyphs = 0;
        foreach (PositionedGlyphRun r in runsSnapshot)
        {
            totalGlyphs += r.GlyphIds.Length;
        }

        string footerText = $"Unified DisplayList: {runsSnapshot.Length} runs | {totalGlyphs} glyphs | .notdef={totalNotdef} | ZeroAdvDrift={zeroAdvanceDrift:0.###}pt | MixedCollisions={mixedCollisions}";
        ShapedTextResult footerRun = TextShaper.ShapeText(fonts.TextFont, footerText, "footer", MarginPt, footerY, 8.8f, MutedColor);
        runs.Add(footerRun.Run);
        totalNotdef += footerRun.Run.NotdefCount;
        totalGlyphs += footerRun.Run.GlyphIds.Length;

        var summary = new ProbeSummary(
            profile.ProfileId,
            profile.CompositionStrategy.ToString(),
            fonts.TextFont.FamilyName,
            Path.GetFileName(fonts.TextFont.FilePath),
            ScreenAndPdfUseSameDisplayList: true,
            CombinationCount: combinations.Length,
            TotalGlyphCount: totalGlyphs,
            NotdefCount: totalNotdef,
            ZeroAdvanceBackstrikeDriftPt: zeroAdvanceDrift,
            MixedLineCollisionCount: mixedCollisions);

        return new ProbeDisplayList(
            PageWidthPt,
            PageHeightPt,
            runs.ToImmutable(),
            guides.ToImmutable(),
            mixedArray,
            summary);
    }

    private static void ComposeClusterRow(
        ReadOnlySpan<ProbeClusterSpec> specs,
        NotationFontProfile profile,
        FontRegistry fonts,
        float startXPt,
        float baselineYPt,
        float notationSizePt,
        float lyricsSizePt,
        float gapPt,
        ImmutableArray<PositionedGlyphRun>.Builder runs,
        ref int totalNotdef,
        ref float zeroAdvanceDrift,
        bool showLabels)
    {
        float x = startXPt;
        foreach (ProbeClusterSpec spec in specs)
        {
            ComposedCluster c = ClusterComposer.Compose(spec, profile, fonts, x, baselineYPt, notationSizePt, lyricsSizePt);
            if (c.TotalBoundsPt.Left < x)
            {
                float shift = x - c.TotalBoundsPt.Left;
                c = ClusterComposer.Compose(spec, profile, fonts, x + shift, baselineYPt, notationSizePt, lyricsSizePt);
            }

            float rightEdge = Math.Max(x + c.CursorAdvancePt, c.TotalBoundsPt.Right);

            if (showLabels && !string.IsNullOrEmpty(spec.Label))
            {
                float labelY = baselineYPt - 48f;
                ShapedTextResult lblMeasure = TextShaper.ShapeText(fonts.TextFont, spec.Label, "label", 0f, labelY, 7.2f, MutedColor);
                float clusterWidth = c.TotalBoundsPt.Width;
                float labelWidth = lblMeasure.TotalAdvancePt;
                if (labelWidth > clusterWidth)
                {
                    float extraCenterShift = (labelWidth - clusterWidth) * 0.5f;
                    c = ClusterComposer.Compose(spec, profile, fonts, x + extraCenterShift, baselineYPt, notationSizePt, lyricsSizePt);
                    if (c.TotalBoundsPt.Left < x + extraCenterShift)
                    {
                        float fix = (x + extraCenterShift) - c.TotalBoundsPt.Left;
                        c = ClusterComposer.Compose(spec, profile, fonts, x + extraCenterShift + fix, baselineYPt, notationSizePt, lyricsSizePt);
                    }
                    rightEdge = Math.Max(x + extraCenterShift + c.CursorAdvancePt, c.TotalBoundsPt.Right);
                }

                float centerX = (c.TotalBoundsPt.Left + c.TotalBoundsPt.Right) * 0.5f;
                float lblX = Math.Max(x, centerX - labelWidth * 0.5f);
                ShapedTextResult lbl = TextShaper.ShapeText(fonts.TextFont, spec.Label, "label", lblX, labelY, 7.2f, MutedColor);
                runs.Add(lbl.Run);
                totalNotdef += lbl.Run.NotdefCount;
                rightEdge = Math.Max(rightEdge, lbl.Run.BoundsPt.Right);
            }

            runs.AddRange(c.Runs);
            totalNotdef += c.NotdefCount;
            zeroAdvanceDrift += c.ZeroAdvanceBackstrikeDriftPt;

            x = rightEdge + gapPt;
        }
    }

    private static float AddTextLine(
        ImmutableArray<PositionedGlyphRun>.Builder runs,
        LoadedFont font,
        string runType,
        string text,
        float xPt,
        float baselineYPt,
        float fontSizePt,
        SKColor color,
        ref int totalNotdef)
    {
        ShapedTextResult shaped = TextShaper.ShapeText(font, text, runType, xPt, baselineYPt, fontSizePt, color);
        runs.Add(shaped.Run);
        totalNotdef += shaped.Run.NotdefCount;
        return baselineYPt;
    }

    private static ImmutableArray<ProbeClusterSpec> Build15Combinations() =>
    [
        new("C01", "C01: Ison", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "Doam-"),
        new("C02", "C02: Olig+Kla(a)", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.klasma", AnchorRole.Above)), "ne"),
        new("C03", "C03: Apo+Kla(A)", "neume.apostrophos", ImmutableArray.Create(new ComponentSpec("time.klasma", AnchorRole.Above)), "mi-"),
        new("C04", "C04: Oli+Gor+Kla(Z)", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.gorgon"), new ComponentSpec("time.klasma")), "lu-"),
        new("C05", "C05: Ela+Kla(z)", "neume.elafron", ImmutableArray.Create(new ComponentSpec("time.klasma", AnchorRole.Below)), "ieș-"),
        new("C06", "C06: Pet+Oma([)", "neume.petaste", ImmutableArray.Create(new ComponentSpec("quality.omalon")), "te"),
        new("C07", "C07: Oli+Oma({)", "neume.oligon", ImmutableArray.Create(new ComponentSpec("quality.omalon")), "pe"),
        new("C08", "C08: Ken+Gor(S)", "neume.oligon_kentima_above", ImmutableArray.Create(new ComponentSpec("time.gorgon")), "ro-"),
        new("C09", "C09: Oli+Gor(x)", "neume.oligon", ImmutableArray.Create(new ComponentSpec("time.gorgon", AnchorRole.Below)), "bii"),
        new("C10", "C10: Oli+Fth(d)", "neume.oligon", ImmutableArray.Create(new ComponentSpec("fthora.diatonic_ni")), "Tăi"),
        new("C11", "C11: Apo+Fth(D)", "neume.apostrophos", ImmutableArray.Create(new ComponentSpec("fthora.diatonic_ni")), "și"),
        new("C12", "C12: Cha+Fth(2)", "neume.chamilis", ImmutableArray.Create(new ComponentSpec("fthora.chromatic_hard_di")), "mân-"),
        new("C13", "C13: Mart(c+C)", "martyria.ni_note", ImmutableArray.Create(new ComponentSpec("martyria.ni_sign")), "Νη"),
        new("C14", "C14: Iso+Ison(C)", "neume.ison", ImmutableArray<ComponentSpec>.Empty, "tu-", "ison.ni"),
        new("C15", "C15: Spec+Oxeia", "neume.oxeia", ImmutableArray.Create(new ComponentSpec("time.klasma"), new ComponentSpec("time.korona")), "ieș-te")
    ];
}
