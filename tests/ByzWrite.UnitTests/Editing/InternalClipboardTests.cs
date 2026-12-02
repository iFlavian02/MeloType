using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class InternalClipboardTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Copy_and_paste_neumes_with_lyrics_ison_overrides_and_text_twice_produces_no_duplicate_ids()
    {
        var doc = MixedDocumentFixture.Create();
        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var firstCluster = (NeumeCluster)mixedPara.Inlines[0];
        var midText = (TextRun)mixedPara.Inlines[1];

        using var session = new EditorSession(doc, Catalog);
        var clipboard = new InMemoryClipboard();

        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(mixedPara.Id, firstCluster.Id),
            CaretPosition.AfterInline(mixedPara.Id, midText.Id)));

        var copyRes = session.Copy(clipboard);
        Assert.True(copyRes.IsSuccess);
        Assert.NotNull(copyRes.Value.SemanticFragment);

        // Paste twice at end of mixedPara
        var lastInline = mixedPara.Inlines[^1];
        session.MoveCaret(CaretPosition.AfterInline(mixedPara.Id, lastInline.Id));
        var paste1 = session.Paste(clipboard);
        Assert.True(paste1.IsSuccess, paste1.IsFailure ? paste1.Error.Message : string.Empty);

        var paste2 = session.Paste(clipboard);
        Assert.True(paste2.IsSuccess, paste2.IsFailure ? paste2.Error.Message : string.Empty);

        var finalDoc = session.CurrentSnapshot.Document;
        Assert.Empty(DocumentValidator.Validate(finalDoc, Catalog));

        // Verify all InlineIds and ComponentIds are globally unique and ComponentVisualOverride IDs were remapped
        var allInlineIds = finalDoc.Blocks.OfType<FlowParagraph>().SelectMany(p => p.Inlines).Select(i => i.Id).ToList();
        Assert.Equal(allInlineIds.Count, allInlineIds.Distinct().Count());

        var allClusters = finalDoc.Blocks.OfType<FlowParagraph>().SelectMany(p => p.Inlines).OfType<NeumeCluster>().ToList();
        var allCompIds = allClusters.SelectMany(c => c.Components).Select(c => c.Id).ToList();
        Assert.Equal(allCompIds.Count, allCompIds.Distinct().Count());

        foreach (var cluster in allClusters)
        {
            var compSet = cluster.Components.Select(c => c.Id).ToHashSet();
            foreach (var co in cluster.VisualOverrides.ComponentOverrides)
            {
                Assert.Contains(co.ComponentId, compSet);
            }
        }
    }

    [Fact]
    public void EC08_and_EC09_paste_neume_from_section_B_into_mid_TextRun_in_section_A_splits_run_and_remaps_section()
    {
        var doc = MixedDocumentFixture.Create();
        var secA = doc.MusicSections[0].Id;
        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var midText = (TextRun)mixedPara.Inlines[1];

        var sec2Para = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_sec2"));
        var sec2Cluster = sec2Para.Inlines.OfType<NeumeCluster>().Single();

        using var session = new EditorSession(doc, Catalog);
        var clipboard = new InMemoryClipboard();

        // Copy NeumeCluster from Section B
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(sec2Para.Id, sec2Cluster.Id),
            CaretPosition.AfterInline(sec2Para.Id, sec2Cluster.Id)));
        Assert.True(session.Copy(clipboard).IsSuccess);

        // Paste in the middle of midText (" (încet) ") inside Section A
        session.MoveCaret(CaretPosition.InText(mixedPara.Id, midText.Id, 4));
        var pasteRes = session.Paste(clipboard);

        Assert.True(pasteRes.IsSuccess, pasteRes.IsFailure ? pasteRes.Error.Message : string.Empty);
        var updatedPara = session.CurrentSnapshot.Document.Blocks.OfType<FlowParagraph>().Single(p => p.Id == mixedPara.Id);

        // Verify TextRun was split and pasted cluster was remapped to Section A (no A -> B -> A)
        var pastedCluster = updatedPara.Inlines.OfType<NeumeCluster>().FirstOrDefault(c => c.BaseSignId == new SignId("neume.ison"));
        Assert.NotNull(pastedCluster);
        Assert.Equal(secA, pastedCluster.MusicSectionId);
        Assert.NotEqual(sec2Cluster.Id, pastedCluster.Id);
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));
    }

    [Fact]
    public void Cut_and_Paste_are_single_Undo_steps_and_plain_text_fallback_works()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var run = new TextRun(new InlineId("inl_1"), "HelloWorld", DocumentStyles.BuiltinTextStyleId);
        doc = doc with { Blocks = [para with { Inlines = [run] }] };

        using var session = new EditorSession(doc, Catalog);
        var clipboard = new InMemoryClipboard();

        // Cut "World"
        session.SetSelection(new DocumentSelection(
            CaretPosition.InText(para.Id, run.Id, 5),
            CaretPosition.InText(para.Id, run.Id, 10)));
        var cutRes = session.Cut(clipboard);
        Assert.True(cutRes.IsSuccess);
        Assert.Equal("Hello", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);
        Assert.Equal("World", clipboard.CurrentPayload?.PlainText);

        // Undo Cut in 1 step
        Assert.True(session.Undo().IsSuccess);
        Assert.Equal("HelloWorld", ((TextRun)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).Text);

        // Plain-text fallback paste
        clipboard.SetPayload(ClipboardPayload.FromPlainText("!\nNextLine"));
        session.MoveCaret(CaretPosition.InText(para.Id, run.Id, 10));
        var plainPaste = session.Paste(clipboard);
        Assert.True(plainPaste.IsSuccess, plainPaste.IsFailure ? plainPaste.Error.Message : string.Empty);
        Assert.Equal(2, session.CurrentSnapshot.Document.Blocks.Length);
    }

    [Fact]
    public void ClipboardCodec_round_trips_semantic_fragment_and_rejects_unsupported_version()
    {
        var doc = MixedDocumentFixture.Create();
        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(p => p.Id == new BlockId("blk_para_mixed"));
        var selection = new DocumentSelection(
            CaretPosition.BeforeInline(mixedPara.Id, mixedPara.Inlines[0].Id),
            CaretPosition.AfterInline(mixedPara.Id, mixedPara.Inlines[2].Id));

        var payload = ClipboardPlanner.ExtractFragment(doc, selection).Value;
        var json = ClipboardCodec.Serialize(payload.SemanticFragment!);
        var decoded = ClipboardCodec.Deserialize(json);

        Assert.True(decoded.IsSuccess, decoded.IsFailure ? decoded.Error.Message : string.Empty);
        Assert.Equal(payload.SemanticFragment, decoded.Value);

        var badVersionJson = """{"formatVersion":"9.0.0","plainTextFallback":"","payload":{}}""";
        var badRes = ClipboardCodec.Deserialize(badVersionJson);
        Assert.True(badRes.IsFailure);
        Assert.Equal(DiagnosticCodes.ClipUnsupportedVersion, badRes.Error.Code);
    }
}
