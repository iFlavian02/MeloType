using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Validation;

public sealed class DocumentValidatorTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Valid_mixed_document_fixture_produces_zero_diagnostics_and_is_not_modified()
    {
        var doc = MixedDocumentFixture.Create();
        var snapshot = DocumentSnapshot.CreateInitial(doc);

        var diagnostics = DocumentValidator.Validate(snapshot, Catalog);

        Assert.Empty(diagnostics);
        Assert.Equal(MixedDocumentFixture.Create(), doc);
    }

    [Fact]
    public void Non_contiguous_music_sections_A_B_A_are_rejected()
    {
        var doc = MixedDocumentFixture.Create();
        var secA = doc.MusicSections[0].Id;

        var trailingClusterInA = new NeumeCluster(
            new InlineId("inl_reentry_a"),
            secA,
            new SignId("neume.ison"));

        var reentryParagraph = new FlowParagraph(
            new BlockId("blk_reentry"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [trailingClusterInA]);

        var invalidDoc = doc with { Blocks = doc.Blocks.Add(reentryParagraph) };
        var diagnostics = DocumentValidator.Validate(invalidDoc, Catalog);

        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.SecNonContiguousReentry);
    }

    [Fact]
    public void Text_and_page_breaks_between_nodes_of_same_section_remain_valid()
    {
        var doc = BookDocument.CreateEmpty();
        var secId = doc.MusicSections[0].Id;

        var p1 = new FlowParagraph(
            new BlockId("blk_p1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new NeumeCluster(new InlineId("inl_n1"), secId, new SignId("neume.oligon")),
                new TextRun(new InlineId("inl_t1"), "interlude", DocumentStyles.BuiltinTextStyleId),
            ]);
        var pageBreak = new PageBreakBlock(new BlockId("blk_pb"));
        var p2 = new FlowParagraph(
            new BlockId("blk_p2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [new NeumeCluster(new InlineId("inl_n2"), secId, new SignId("neume.ison"))]);

        var validDoc = doc with { Blocks = [p1, pageBreak, p2] };
        var diagnostics = DocumentValidator.Validate(validDoc, Catalog);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Mutually_exclusive_components_are_rejected()
    {
        var doc = BookDocument.CreateEmpty();
        var secId = doc.MusicSections[0].Id;

        var badCluster = new NeumeCluster(
            new InlineId("inl_bad_mutex"),
            secId,
            new SignId("neume.oligon"),
            [
                new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                new SignComponent(ComponentId.New(), new SignId("time.hapli"), SemanticRole.AttachedComponent, AnchorRole.Below),
            ]);

        var invalidDoc = doc with
        {
            Blocks = [new FlowParagraph(BlockId.New(), DocumentStyles.BuiltinParagraphStyleId, inlines: [badCluster])],
        };

        var diagnostics = DocumentValidator.Validate(invalidDoc, Catalog);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatMutuallyExclusiveComponents);
    }

    [Fact]
    public void Exceeding_max_per_cluster_is_rejected()
    {
        var doc = BookDocument.CreateEmpty();
        var secId = doc.MusicSections[0].Id;

        var badCluster = new NeumeCluster(
            new InlineId("inl_bad_max"),
            secId,
            new SignId("neume.oligon"),
            [
                new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
                new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above),
            ]);

        var invalidDoc = doc with
        {
            Blocks = [new FlowParagraph(BlockId.New(), DocumentStyles.BuiltinParagraphStyleId, inlines: [badCluster])],
        };

        var diagnostics = DocumentValidator.Validate(invalidDoc, Catalog);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatMaxPerClusterExceeded);
    }

    [Fact]
    public void Unknown_sign_non_base_sign_and_disallowed_anchor_are_rejected()
    {
        var doc = BookDocument.CreateEmpty();
        var secId = doc.MusicSections[0].Id;

        var unknownCluster = new NeumeCluster(
            new InlineId("inl_unknown"),
            secId,
            new SignId("neume.does_not_exist"));

        var nonBaseCluster = new NeumeCluster(
            new InlineId("inl_nonbase"),
            secId,
            new SignId("time.klasma"));

        var badAnchorCluster = new NeumeCluster(
            new InlineId("inl_bad_anchor"),
            secId,
            new SignId("neume.oligon"),
            [new SignComponent(ComponentId.New(), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Above)]);

        var invalidDoc = doc with
        {
            Blocks =
            [
                new FlowParagraph(
                    BlockId.New(),
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines: [unknownCluster, nonBaseCluster, badAnchorCluster]),
            ],
        };

        var diagnostics = DocumentValidator.Validate(invalidDoc, Catalog);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatUnknownSignId);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatInvalidClusterBase);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatDisallowedAnchorRole);
    }

    [Fact]
    public void Duplicate_ids_missing_refs_and_whitespace_lyrics_are_rejected()
    {
        var doc = BookDocument.CreateEmpty();
        var secId = doc.MusicSections[0].Id;
        var dupId = new InlineId("inl_dup");

        var c1 = new NeumeCluster(
            dupId,
            secId,
            new SignId("neume.ison"),
            lyrics: new LyricsAttachment("   "));

        var c2 = new NeumeCluster(
            dupId,
            new MusicSectionId("sec_missing"),
            new SignId("neume.oligon"));

        var invalidDoc = doc with
        {
            Blocks = [new FlowParagraph(BlockId.New(), new StyleId("para.missing"), inlines: [c1, c2])],
        };

        var diagnostics = DocumentValidator.Validate(invalidDoc, Catalog);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.RefMissingStyle);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.DocWhitespaceLyrics);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.DocDuplicateId);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.RefMissingMusicSection);
    }
}
