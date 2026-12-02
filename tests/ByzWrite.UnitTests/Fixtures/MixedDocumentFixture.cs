using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.UnitTests.Fixtures;

/// <summary>
/// Provides a deterministic mixed Byzantine document fixture with two music sections and inline neume-text-neume order.
/// </summary>
public static class MixedDocumentFixture
{
    public static BookDocument Create()
    {
        var docId = new DocumentId("doc_mixed_fixture_01");
        var section1Id = new MusicSectionId("sec_chant_1");
        var section2Id = new MusicSectionId("sec_chant_2");
        var imageAssetId = new AssetId("ast_cross_vignette");
        var fontAssetId = new AssetId("ast_font_ez_psaltica");

        var styles = DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica);

        var section1 = new MusicSection(
            section1Id,
            "Troparion Mode 1",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 72.0,
            isonPolicy: new IsonPolicy(true, PitchDescriptor.Pa, false),
            defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId,
            defaultFontProfileId: FontProfileId.DefaultEzPsaltica);

        var section2 = new MusicSection(
            section2Id,
            "Kontakion Plagal 4",
            PitchDescriptor.Ni,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 80.0,
            isonPolicy: new IsonPolicy(true, PitchDescriptor.Ni, false),
            defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId,
            defaultFontProfileId: FontProfileId.DefaultEzPsaltica);

        var compKlasma = new SignComponent(
            new ComponentId("cmp_klasma_01"),
            new SignId("time.klasma"),
            SemanticRole.AttachedComponent,
            AnchorRole.Above);

        var compPsifiston = new SignComponent(
            new ComponentId("cmp_psifiston_01"),
            new SignId("quality.psifiston"),
            SemanticRole.AttachedComponent,
            AnchorRole.Below);

        var cluster1 = new NeumeCluster(
            new InlineId("inl_neume_1"),
            section1Id,
            new SignId("neume.oligon"),
            [compKlasma],
            new LyricsAttachment("Κύ", DocumentStyles.BuiltinLyricsTextStyleId, "el"),
            IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")),
            FontProfileId.DefaultEzPsaltica,
            DocumentStyles.BuiltinMusicStyleId,
            new VisualOverrides(
                baseOffsetEm: OffsetEm.Zero,
                lyricsOffsetEm: new OffsetEm(0.0, -0.05),
                isonOffsetEm: new OffsetEm(0.02, 0.04),
                extraSpaceBeforeEm: 0.1,
                extraSpaceAfterEm: 0.1,
                componentOverrides: [new ComponentVisualOverride(compKlasma.Id, new OffsetEm(0.01, 0.02))]));

        var inlineText = new TextRun(
            new InlineId("inl_text_mid"),
            " (încet) ",
            DocumentStyles.BuiltinTextStyleId);

        var cluster2 = new NeumeCluster(
            new InlineId("inl_neume_2"),
            section1Id,
            new SignId("neume.petaste"),
            [compPsifiston],
            new LyricsAttachment("Doa", DocumentStyles.BuiltinLyricsTextStyleId, "ro"),
            null,
            FontProfileId.DefaultEzPsaltica,
            DocumentStyles.BuiltinMusicStyleId);

        var softBreak = new SoftLineBreak(new InlineId("inl_soft_break_1"));

        var cluster3 = new NeumeCluster(
            new InlineId("inl_neume_3"),
            section1Id,
            new SignId("neume.apostrophos"),
            ImmutableArray<SignComponent>.Empty,
            new LyricsAttachment("mne", DocumentStyles.BuiltinLyricsTextStyleId, "ro"),
            IsonChange.Stop(new SignId("ison.stop")),
            FontProfileId.DefaultEzPsaltica,
            DocumentStyles.BuiltinMusicStyleId);

        var inlineImage = new InlineImage(
            new InlineId("inl_img_1"),
            imageAssetId,
            14.0,
            14.0,
            InlineVerticalAlignment.Middle,
            "Cross");

        var mixedParagraph = new FlowParagraph(
            new BlockId("blk_para_mixed"),
            DocumentStyles.BuiltinParagraphStyleId,
            headingLevel: null,
            keepWithNext: false,
            inlines: [cluster1, inlineText, cluster2, softBreak, cluster3, inlineImage]);

        var tocBlock = new TocBlock(new BlockId("blk_toc"), "Contents", 2, true);

        var headingParagraph = new FlowParagraph(
            new BlockId("blk_heading_1"),
            DocumentStyles.BuiltinParagraphStyleId,
            headingLevel: 1,
            keepWithNext: true,
            inlines: [new TextRun(new InlineId("inl_heading_text"), "Troparion Mode 1", DocumentStyles.BuiltinTextStyleId)]);

        var decoration = new DecorationBlock(
            new BlockId("blk_deco_1"),
            imageAssetId,
            48.0,
            24.0,
            ParagraphAlignment.Center,
            "Ornament");

        var pageBreak = new PageBreakBlock(new BlockId("blk_pagebreak_1"));

        var chapterBreak = new ChapterBreakBlock(
            new BlockId("blk_chapter_2"),
            "Second Chant",
            ChapterPagePolicy.NextPage,
            startsNewMusicSection: true);

        var martyria2 = new MartyriaNode(
            new InlineId("inl_martyria_2"),
            section2Id,
            new SignId("martyria.ni_note"),
            new SignId("martyria.ni_sign"),
            PitchDescriptor.Ni,
            MartyriaRole.SectionOpening,
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var context2 = new MusicContextNode(
            new InlineId("inl_ctx_2"),
            section2Id,
            MusicContextChangeKind.SectionStart,
            PitchDescriptor.Ni,
            ScaleProfileRef.DiatonicDefault,
            80.0,
            IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni")));

        var clusterSec2 = new NeumeCluster(
            new InlineId("inl_neume_sec2_1"),
            section2Id,
            new SignId("neume.ison"),
            ImmutableArray<SignComponent>.Empty,
            new LyricsAttachment("Al", DocumentStyles.BuiltinLyricsTextStyleId, "ro"),
            null,
            FontProfileId.DefaultEzPsaltica,
            DocumentStyles.BuiltinMusicStyleId);

        var section2Paragraph = new FlowParagraph(
            new BlockId("blk_para_sec2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [martyria2, context2, clusterSec2]);

        ImmutableArray<AssetReference> assets =
        [
            new AssetReference(imageAssetId, AssetKind.Image, "assets/cross.png", "image/png", null, 1024, "Cross"),
            new AssetReference(fontAssetId, AssetKind.Font, "assets/ezpsaltica.ttf", "font/ttf", null, 65536, "EZ Psaltica"),
        ];

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            docId,
            new DocumentMetadata("ByzWrite Mixed Fixture", "Stage 02", "Test", "Author", "ro"),
            PageSettings.DefaultA4,
            styles,
            [section1, section2],
            [tocBlock, headingParagraph, mixedParagraph, decoration, pageBreak, chapterBreak, section2Paragraph],
            assets);
    }
}
