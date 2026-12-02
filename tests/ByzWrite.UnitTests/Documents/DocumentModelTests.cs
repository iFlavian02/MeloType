using ByzWrite.Core.Documents;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Documents;

public sealed class DocumentModelTests
{
    [Fact]
    public void Mixed_paragraph_supports_neume_text_neume_without_page_coordinates()
    {
        var doc = MixedDocumentFixture.Create();

        Assert.Equal(2, doc.MusicSections.Length);

        var mixedParagraph = doc.Blocks.OfType<FlowParagraph>()
            .Single(p => p.Id == new BlockId("blk_para_mixed"));

        Assert.IsType<NeumeCluster>(mixedParagraph.Inlines[0]);
        Assert.IsType<TextRun>(mixedParagraph.Inlines[1]);
        Assert.IsType<NeumeCluster>(mixedParagraph.Inlines[2]);
        Assert.IsType<SoftLineBreak>(mixedParagraph.Inlines[3]);
        Assert.IsType<NeumeCluster>(mixedParagraph.Inlines[4]);
        Assert.IsType<InlineImage>(mixedParagraph.Inlines[5]);

        var firstCluster = (NeumeCluster)mixedParagraph.Inlines[0];
        Assert.Equal("Κύ", firstCluster.Lyrics?.Text);
        Assert.Equal(IsonChangeKind.Set, firstCluster.IsonChange?.Kind);
        Assert.Equal(new OffsetEm(0.0, -0.05), firstCluster.VisualOverrides.LyricsOffsetEm);
    }

    [Fact]
    public void BookDocument_structural_equality_works_across_independent_instances()
    {
        var first = MixedDocumentFixture.Create();
        var second = MixedDocumentFixture.Create();

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());

        var modified = first with { Metadata = first.Metadata with { Title = "Changed" } };
        Assert.NotEqual(first, modified);
    }

    [Fact]
    public void CreateEmpty_initializes_valid_single_section_and_paragraph()
    {
        var empty = BookDocument.CreateEmpty("Test Book");
        var snapshot = DocumentSnapshot.CreateInitial(empty);

        Assert.Equal(BookDocument.CurrentSchemaVersion, empty.SchemaVersion);
        Assert.Equal(DocumentRevision.Initial, snapshot.Revision);
        Assert.Single(empty.MusicSections);
        Assert.Single(empty.Blocks);
        Assert.IsType<FlowParagraph>(empty.Blocks[0]);
    }
}
