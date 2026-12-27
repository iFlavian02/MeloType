using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using SkiaSharp;

namespace ByzWrite.IntegrationTests.Layout;

internal sealed record BookFixtureAnchors(
    BlockId TocBlockId,
    BlockId MixedRowParagraphId,
    BlockId CompoundSignsParagraphId,
    BlockId OffsetComparisonParagraphId,
    BlockId MidChapterHeadingBlockId,
    InlineId UnadjustedClusterId,
    InlineId ManualOffsetClusterId,
    AssetId VignetteAssetId,
    AssetId InlineCrossAssetId,
    ImmutableArray<BlockId> HeadingBlockIds);

internal sealed record BuiltBookFixture(
    BookDocument Document,
    ImmutableArray<ProjectAssetPayload> Assets,
    BookFixtureAnchors Anchors);

/// <summary>
/// Builds deterministic <c>[SYNTHETIC]</c> representative Byzantine chant books for Stage 07.5 / M2
/// verification: a 20–30 page book and a 200+ page book exercising TOC, mirrored odd/even margins,
/// running page furniture, Romanian diacritics, polytonic Greek, compound signs, decorations,
/// inline images, multiple chant sections, and manual visual offsets.
/// </summary>
internal static class BookAuthoringFixtureBuilder
{
    public const int VignetteWidthPx = 240;
    public const int VignetteHeightPx = 80;
    public const int InlineCrossWidthPx = 48;
    public const int InlineCrossHeightPx = 48;

    private static readonly SignId[] CompoundSignIds =
    [
        new("neume.oligon_kentima_below"),
        new("neume.oligon_kentima_above"),
        new("neume.oligon_hypsili"),
        new("neume.oligon_kentemata_below"),
        new("neume.oligon_kentemata_above"),
        new("neume.elafron_apostrophos"),
    ];

    private static readonly SignId[] IsonSignIds =
    [
        new("ison.ni"),
        new("ison.pa"),
        new("ison.di"),
        new("ison.stop"),
    ];

    public static BuiltBookFixture BuildRepresentativeAuthorBook(
        FontProfileId musicProfileId,
        string textFontFamily)
        => BuildBook(
            title: "Anastasimatarion — Synthetic M2 Book",
            musicProfileId: musicProfileId,
            textFontFamily: textFontFamily,
            chapterCount: 12,
            paragraphsPerChapter: 7);

    public static BuiltBookFixture BuildLargeRepresentativeBook(
        FontProfileId musicProfileId,
        string textFontFamily)
        => BuildBook(
            title: "Sticherarion — Synthetic 200+ Page Book",
            musicProfileId: musicProfileId,
            textFontFamily: textFontFamily,
            chapterCount: 24,
            paragraphsPerChapter: 44);

    private static BuiltBookFixture BuildBook(
        string title,
        FontProfileId musicProfileId,
        string textFontFamily,
        int chapterCount,
        int paragraphsPerChapter)
    {
        var vignetteBytes = CreateVignettePngBytes(VignetteWidthPx, VignetteHeightPx);
        var crossBytes = CreateCrossPngBytes(InlineCrossWidthPx, InlineCrossHeightPx);

        var vignetteId = new AssetId("ast_m2_vignette");
        var crossId = new AssetId("ast_m2_inline_cross");

        var vignettePath = ProjectPackagePath.BuildAssetEntryPath(vignetteId, "image/png");
        var crossPath = ProjectPackagePath.BuildAssetEntryPath(crossId, "image/png");

        var vignettePayload = ProjectAssetPayload.Create(vignetteId, vignettePath, "image/png", vignetteBytes);
        var crossPayload = ProjectAssetPayload.Create(crossId, crossPath, "image/png", crossBytes);

        var vignetteRef = new AssetReference(
            vignetteId,
            AssetKind.Image,
            vignettePath,
            "image/png",
            vignettePayload.Sha256,
            vignettePayload.ByteLength,
            "m2-vignette.png");

        var crossRef = new AssetReference(
            crossId,
            AssetKind.Image,
            crossPath,
            "image/png",
            crossPayload.Sha256,
            crossPayload.ByteLength,
            "m2-inline-cross.png");

        var styles = BuildBookStyles(musicProfileId, textFontFamily);
        var pageSettings = new PageSettings(
            widthPt: PageSettings.DefaultA4WidthPt,
            heightPt: PageSettings.DefaultA4HeightPt,
            topMarginPt: 56.69,
            bottomMarginPt: 56.69,
            innerMarginPt: 64.0,
            outerMarginPt: 40.0,
            mirrorMargins: true,
            headerTemplate: "{title} — {chapter}",
            footerTemplate: "ByzWrite M2 Book Verification",
            showPageNumbers: true);

        var sections = ImmutableArray.CreateBuilder<MusicSection>();
        for (var s = 0; s < Math.Min(chapterCount, 4); s++)
        {
            var pitch = s switch
            {
                0 => PitchDescriptor.Ni,
                1 => PitchDescriptor.Pa,
                2 => PitchDescriptor.Vu,
                _ => PitchDescriptor.Di,
            };
            sections.Add(new MusicSection(
                new MusicSectionId($"sec_m2_{s + 1:D2}"),
                $"Chant {s + 1}",
                pitch,
                ScaleProfileRef.DiatonicDefault,
                tempoBpm: 72.0,
                isonPolicy: IsonPolicy.Default,
                defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId,
                defaultFontProfileId: musicProfileId));
        }

        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        var headingIds = ImmutableArray.CreateBuilder<BlockId>();

        var tocBlockId = new BlockId("blk_m2_toc");
        blocks.Add(new TocBlock(
            tocBlockId,
            "Cuprins / Table of Contents",
            maxHeadingLevel: 2,
            includePageNumbers: true));

        BlockId mixedRowParaId = default;
        BlockId compoundParaId = default;
        BlockId offsetParaId = default;
        BlockId midChapterHeadingId = default;
        InlineId unadjustedClusterId = default;
        InlineId manualOffsetClusterId = default;

        var clusterCounter = 0;
        var midChapterIndex = chapterCount / 2;

        for (var c = 1; c <= chapterCount; c++)
        {
            var section = sections[Math.Min(sections.Count - 1, ((c - 1) * sections.Count) / chapterCount)];
            var chapterPolicy = c == 1 ? ChapterPagePolicy.NextPage : (c % 3 == 0 ? ChapterPagePolicy.NextOddPage : ChapterPagePolicy.NextPage);
            var chapterTitle = $"Chapter {c}: Tone {((c - 1) % 8) + 1}";

            blocks.Add(new ChapterBreakBlock(
                new BlockId($"blk_m2_chbrk_{c:D2}"),
                chapterTitle,
                chapterPolicy,
                startsNewMusicSection: false));

            var h1Id = new BlockId($"blk_m2_h1_{c:D2}");
            headingIds.Add(h1Id);
            if (c == midChapterIndex)
            {
                midChapterHeadingId = h1Id;
            }

            blocks.Add(new FlowParagraph(
                h1Id,
                DocumentStyles.BuiltinHeading1ParagraphStyleId,
                headingLevel: 1,
                keepWithNext: true,
                inlines:
                [
                    new TextRun(
                        new InlineId($"inl_m2_h1_{c:D2}"),
                        $"Slujba {c} — Glas {((c - 1) % 8) + 1} (Κύριε ἐλέησον)",
                        DocumentStyles.BuiltinHeading1TextStyleId),
                ]));

            if (c == 1 || c == midChapterIndex || c == chapterCount)
            {
                blocks.Add(new DecorationBlock(
                    new BlockId($"blk_m2_decor_{c:D2}"),
                    vignetteId,
                    180.0,
                    60.0,
                    ParagraphAlignment.Center,
                    $"Ornament Chapter {c}"));
            }

            var rubricId = new BlockId($"blk_m2_rub_{c:D2}");
            blocks.Add(new FlowParagraph(
                rubricId,
                DocumentStyles.BuiltinRubricParagraphStyleId,
                keepWithNext: true,
                inlines:
                [
                    new TextRun(
                        new InlineId($"inl_m2_rub_{c:D2}"),
                        $"Indicație tipiconală (ăâîșț ĂÂÎȘȚ) — τῷ Θεῷ ἡ δόξα — secțiunea {section.Name}.",
                        DocumentStyles.BuiltinRubricTextStyleId),
                ]));

            // Chapter 1 holds explicit anchored showcase paragraphs for mixed row, compound signs, and manual offsets.
            if (c == 1)
            {
                mixedRowParaId = new BlockId("blk_m2_mixed_row");
                blocks.Add(new FlowParagraph(
                    mixedRowParaId,
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines:
                    [
                        new TextRun(new InlineId("inl_m2_mix_t1"), "Rând mixt: ăâîșț ĂÂÎȘȚ ", DocumentStyles.BuiltinTextStyleId),
                        new MartyriaNode(
                            new InlineId("inl_m2_mix_mart"),
                            section.Id,
                            new SignId("martyria.pa_note"),
                            new SignId("martyria.pa_sign"),
                            PitchDescriptor.Pa,
                            MartyriaRole.SectionOpening,
                            DocumentStyles.BuiltinMusicStyleId,
                            musicFontProfileId: musicProfileId),
                        new NeumeCluster(
                            new InlineId("inl_m2_mix_c1"),
                            section.Id,
                            new SignId("neume.oligon"),
                            components: [new SignComponent(new ComponentId("cmp_m2_mix_1"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: new LyricsAttachment("Doam", language: "ro"),
                            isonChange: new IsonChange(IsonChangeKind.Set, PitchDescriptor.Pa, new SignId("ison.pa")),
                            musicFontProfileId: musicProfileId),
                        new InlineImage(new InlineId("inl_m2_mix_img"), crossId, 20.0, 20.0, InlineVerticalAlignment.Baseline, "Cross mark"),
                        new TextRun(new InlineId("inl_m2_mix_t2"), " Κύριε ἐλέησον, ψυχῶν ἡμῶν, ἅγιος ", DocumentStyles.BuiltinTextStyleId),
                        new NeumeCluster(
                            new InlineId("inl_m2_mix_c2"),
                            section.Id,
                            new SignId("neume.petaste"),
                            lyrics: new LyricsAttachment("ne", language: "ro"),
                            isonChange: new IsonChange(IsonChangeKind.Stop, signId: new SignId("ison.stop")),
                            musicFontProfileId: musicProfileId),
                    ]));

                compoundParaId = new BlockId("blk_m2_compound");
                var compInlines = ImmutableArray.CreateBuilder<InlineNode>();
                compInlines.Add(new TextRun(new InlineId("inl_m2_cmp_lbl"), "Semne compuse: ", DocumentStyles.BuiltinTextStyleId));
                for (var i = 0; i < CompoundSignIds.Length; i++)
                {
                    compInlines.Add(new NeumeCluster(
                        new InlineId($"inl_m2_cmp_{i + 1:D2}"),
                        section.Id,
                        CompoundSignIds[i],
                        components:
                        [
                            new SignComponent(new ComponentId($"cmp_m2_k_{i + 1:D2}"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                            new SignComponent(new ComponentId($"cmp_m2_f_{i + 1:D2}"), i % 2 == 0 ? new SignId("fthora.diatonic_pa") : new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below),
                        ],
                        lyrics: new LyricsAttachment($"s{i + 1}", language: "ro"),
                        isonChange: i == 0
                            ? new IsonChange(IsonChangeKind.Set, PitchDescriptor.Ni, IsonSignIds[0])
                            : (i == CompoundSignIds.Length - 1 ? new IsonChange(IsonChangeKind.Stop, signId: IsonSignIds[3]) : null),
                        musicFontProfileId: musicProfileId));
                }

                blocks.Add(new FlowParagraph(
                    compoundParaId,
                    DocumentStyles.BuiltinMusicParagraphStyleId,
                    inlines: compInlines.ToImmutable()));

                offsetParaId = new BlockId("blk_m2_offset_cmp");
                unadjustedClusterId = new InlineId("inl_m2_unadjusted");
                manualOffsetClusterId = new InlineId("inl_m2_manual_offset");
                blocks.Add(new FlowParagraph(
                    offsetParaId,
                    DocumentStyles.BuiltinMusicParagraphStyleId,
                    inlines:
                    [
                        new NeumeCluster(
                            unadjustedClusterId,
                            section.Id,
                            new SignId("neume.oligon"),
                            components: [new SignComponent(new ComponentId("cmp_m2_u_k"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: new LyricsAttachment("un", language: "ro"),
                            isonChange: new IsonChange(IsonChangeKind.Set, PitchDescriptor.Ni, new SignId("ison.ni")),
                            musicFontProfileId: musicProfileId),
                        new TextRun(new InlineId("inl_m2_off_gap"), "   ", DocumentStyles.BuiltinTextStyleId),
                        new NeumeCluster(
                            manualOffsetClusterId,
                            section.Id,
                            new SignId("neume.oligon"),
                            components: [new SignComponent(new ComponentId("cmp_m2_m_k"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: new LyricsAttachment("un", language: "ro"),
                            isonChange: new IsonChange(IsonChangeKind.Set, PitchDescriptor.Ni, new SignId("ison.ni")),
                            visualOverrides: new VisualOverrides(
                                baseOffsetEm: new OffsetEm(0.25, -0.15),
                                lyricsOffsetEm: new OffsetEm(0.10, 0.14),
                                isonOffsetEm: new OffsetEm(-0.12, -0.10),
                                componentOverrides: [new ComponentVisualOverride(new ComponentId("cmp_m2_m_k"), new OffsetEm(0.18, -0.12))]),
                            musicFontProfileId: musicProfileId),
                    ]));
            }

            var h2Id = new BlockId($"blk_m2_h2_{c:D2}");
            headingIds.Add(h2Id);
            blocks.Add(new FlowParagraph(
                h2Id,
                DocumentStyles.BuiltinHeading2ParagraphStyleId,
                headingLevel: 2,
                keepWithNext: true,
                inlines:
                [
                    new TextRun(
                        new InlineId($"inl_m2_h2_{c:D2}"),
                        $"Stihira {c}.1 — Ἅγιος ὁ Θεός",
                        DocumentStyles.BuiltinHeading2TextStyleId),
                ]));

            for (var p = 1; p <= paragraphsPerChapter; p++)
            {
                var pInlines = ImmutableArray.CreateBuilder<InlineNode>();
                var alignmentStyleId = (p % 4) switch
                {
                    0 => new StyleId("para.justify"),
                    2 => new StyleId("para.center"),
                    _ => DocumentStyles.BuiltinMusicParagraphStyleId,
                };

                if (p == 1)
                {
                    pInlines.Add(new MartyriaNode(
                        new InlineId($"inl_m2_ch{c:D2}_p{p:D2}_m"),
                        section.Id,
                        new SignId("martyria.pa_note"),
                        new SignId("martyria.pa_sign"),
                        PitchDescriptor.Pa,
                        MartyriaRole.SectionOpening,
                        DocumentStyles.BuiltinMusicStyleId,
                        musicFontProfileId: musicProfileId));
                }

                pInlines.Add(new TextRun(
                    new InlineId($"inl_m2_ch{c:D2}_p{p:D2}_t1"),
                    $"Cântarea {c}.{p}: Doamne miluiește (ăâîșț) Κύριε ἐλέησον, ψυχῶν ἡμῶν ",
                    DocumentStyles.BuiltinTextStyleId));

                for (var n = 0; n < 10; n++)
                {
                    clusterCounter++;
                    var sign = (clusterCounter % 5 == 0)
                        ? CompoundSignIds[clusterCounter % CompoundSignIds.Length]
                        : (n % 2 == 0 ? new SignId("neume.oligon") : new SignId("neume.petaste"));

                    var hasManualOffset = c == midChapterIndex && p == 2 && n == 3;
                    pInlines.Add(new NeumeCluster(
                        new InlineId($"inl_m2_ch{c:D2}_p{p:D2}_n{n:D2}"),
                        section.Id,
                        sign,
                        components: n % 3 == 0
                            ? [new SignComponent(new ComponentId($"cmp_m2_{clusterCounter}"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)]
                            : ImmutableArray<SignComponent>.Empty,
                        lyrics: new LyricsAttachment(n % 2 == 0 ? "Doam" : "ne", language: "ro"),
                        isonChange: n == 0 && p == 1
                            ? new IsonChange(IsonChangeKind.Set, PitchDescriptor.Pa, new SignId("ison.pa"))
                            : null,
                        visualOverrides: hasManualOffset
                            ? new VisualOverrides(baseOffsetEm: new OffsetEm(0.20, -0.10))
                            : VisualOverrides.None,
                        musicFontProfileId: musicProfileId));
                }

                if (p == 2)
                {
                    pInlines.Add(new InlineImage(
                        new InlineId($"inl_m2_ch{c:D2}_p{p:D2}_img"),
                        crossId,
                        16.0,
                        16.0));
                }

                pInlines.Add(new TextRun(
                    new InlineId($"inl_m2_ch{c:D2}_p{p:D2}_t2"),
                    " Amin. Slavă Tatălui și Fiului și Sfântului Duh.",
                    DocumentStyles.BuiltinTextStyleId));

                blocks.Add(new FlowParagraph(
                    new BlockId($"blk_m2_ch{c:D2}_p{p:D2}"),
                    alignmentStyleId,
                    inlines: pInlines.ToImmutable()));
            }
        }

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId($"doc_m2_{chapterCount}ch"),
            new DocumentMetadata(title, "ByzWrite M2 Fixture"),
            pageSettings,
            styles,
            sections.ToImmutable(),
            blocks.ToImmutable(),
            [vignetteRef, crossRef]);

        return new BuiltBookFixture(
            doc,
            [vignettePayload, crossPayload],
            new BookFixtureAnchors(
                tocBlockId,
                mixedRowParaId,
                compoundParaId,
                offsetParaId,
                midChapterHeadingId,
                unadjustedClusterId,
                manualOffsetClusterId,
                vignetteId,
                crossId,
                headingIds.ToImmutable()));
    }

    private static DocumentStyles BuildBookStyles(FontProfileId musicProfileId, string textFontFamily)
    {
        var baseStyles = DocumentStyles.CreateBookDefault(musicProfileId);

        var updatedText = baseStyles.TextStyles
            .Select(s => s with { FontFamily = textFontFamily })
            .ToImmutableArray();

        var centerPara = new ParagraphStyle(
            new StyleId("para.center"),
            "Centered Body",
            ParagraphAlignment.Center,
            lineHeightMultiplier: 1.35,
            spaceBeforePt: 2.0,
            spaceAfterPt: 6.0,
            defaultTextStyleId: DocumentStyles.BuiltinTextStyleId,
            defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId,
            basedOnStyleId: DocumentStyles.BuiltinParagraphStyleId,
            overriddenProperties: ParagraphStyleProperty.Alignment | ParagraphStyleProperty.SpaceBeforePt);

        var justifyPara = new ParagraphStyle(
            new StyleId("para.justify"),
            "Justified Body",
            ParagraphAlignment.Justify,
            lineHeightMultiplier: 1.35,
            spaceBeforePt: 2.0,
            spaceAfterPt: 6.0,
            defaultTextStyleId: DocumentStyles.BuiltinTextStyleId,
            defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId,
            basedOnStyleId: DocumentStyles.BuiltinParagraphStyleId,
            overriddenProperties: ParagraphStyleProperty.Alignment | ParagraphStyleProperty.SpaceBeforePt);

        return baseStyles with
        {
            TextStyles = updatedText,
            ParagraphStyles = [.. baseStyles.ParagraphStyles, centerPara, justifyPara],
        };
    }

    private static byte[] CreateVignettePngBytes(int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(new SKColor(0x99, 0x1B, 0x1B));

        using var borderPaint = new SKPaint
        {
            Color = new SKColor(0xD9, 0x77, 0x06),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4f,
            IsAntialias = true,
        };
        canvas.DrawRect(4f, 4f, width - 8f, height - 8f, borderPaint);

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static byte[] CreateCrossPngBytes(int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(new SKColor(0x1E, 0x3A, 0x8A));

        using var crossPaint = new SKPaint
        {
            Color = new SKColor(0xF5, 0x9E, 0x0B),
            Style = SKPaintStyle.Fill,
            IsAntialias = true,
        };
        var barW = width * 0.22f;
        canvas.DrawRect((width - barW) * 0.5f, height * 0.14f, barW, height * 0.72f, crossPaint);
        canvas.DrawRect(width * 0.14f, (height - barW) * 0.5f, width * 0.72f, barW, crossPaint);

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
