using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Text;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class CaretNavigatorTests
{
    [Fact]
    public void Caret_never_enters_middle_of_grapheme_cluster_for_polytonic_greek_combining_ro_or_surrogate_pairs()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];

        // "α\u0313\u0301ω" = 4 UTF-16 chars, 2 graphemes
        // "s\u0326a" = 3 UTF-16 chars, 2 graphemes
        // "\U0001D000a" = 3 UTF-16 chars (surrogate pair + 'a'), 2 graphemes
        var runGreek = new TextRun(new InlineId("inl_greek"), "α\u0313\u0301ω", DocumentStyles.BuiltinTextStyleId);
        var runRo = new TextRun(new InlineId("inl_ro"), "s\u0326a", DocumentStyles.BuiltinTextStyleId);
        var runSurrogate = new TextRun(new InlineId("inl_sur"), "\U0001D000a", DocumentStyles.BuiltinTextStyleId);

        doc = doc with
        {
            Blocks =
            [
                para with { Inlines = [runGreek] },
                new FlowParagraph(new BlockId("blk_ro"), DocumentStyles.BuiltinParagraphStyleId, inlines: [runRo]),
                new FlowParagraph(new BlockId("blk_sur"), DocumentStyles.BuiltinParagraphStyleId, inlines: [runSurrogate]),
            ],
        };

        // Polytonic Greek: FromUtf16Offset for every UTF-16 index 0..4 lands on grapheme 0, 1, or 2
        Assert.Equal(0, CaretNavigator.FromUtf16Offset(doc, para.Id, runGreek.Id, 0).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, para.Id, runGreek.Id, 1).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, para.Id, runGreek.Id, 2).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, para.Id, runGreek.Id, 3).GraphemeOffset);
        Assert.Equal(2, CaretNavigator.FromUtf16Offset(doc, para.Id, runGreek.Id, 4).GraphemeOffset);

        // MoveRight / MoveLeft take exactly 2 steps across the Greek run
        var c0 = CaretPosition.InText(para.Id, runGreek.Id, 0);
        var c1 = CaretNavigator.MoveRight(doc, c0);
        var c2 = CaretNavigator.MoveRight(doc, c1);
        Assert.Equal(1, c1.GraphemeOffset);
        Assert.Equal(2, c2.GraphemeOffset);
        Assert.Equal(1, CaretNavigator.MoveLeft(doc, c2).GraphemeOffset);
        Assert.Equal(0, CaretNavigator.MoveLeft(doc, c1).GraphemeOffset);

        // Romanian combining comma-below: 3 UTF-16 chars -> 2 graphemes
        var roBlockId = new BlockId("blk_ro");
        Assert.Equal(0, CaretNavigator.FromUtf16Offset(doc, roBlockId, runRo.Id, 0).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, roBlockId, runRo.Id, 1).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, roBlockId, runRo.Id, 2).GraphemeOffset);
        Assert.Equal(2, CaretNavigator.FromUtf16Offset(doc, roBlockId, runRo.Id, 3).GraphemeOffset);

        // Surrogate pair: 3 UTF-16 chars -> 2 graphemes
        var surBlockId = new BlockId("blk_sur");
        Assert.Equal(0, CaretNavigator.FromUtf16Offset(doc, surBlockId, runSurrogate.Id, 0).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, surBlockId, runSurrogate.Id, 1).GraphemeOffset);
        Assert.Equal(1, CaretNavigator.FromUtf16Offset(doc, surBlockId, runSurrogate.Id, 2).GraphemeOffset);
        Assert.Equal(2, CaretNavigator.FromUtf16Offset(doc, surBlockId, runSurrogate.Id, 3).GraphemeOffset);
    }

    [Fact]
    public void Mixed_inline_paragraph_has_no_duplicate_boundary_stops_and_is_symmetric()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var nc1 = new NeumeCluster(new InlineId("inl_nc1"), sec, new SignId("neume.ison"));
        var tr = new TextRun(new InlineId("inl_tr"), "ab", DocumentStyles.BuiltinTextStyleId);
        var nc2 = new NeumeCluster(new InlineId("inl_nc2"), sec, new SignId("neume.oligon"));

        doc = doc with { Blocks = [para with { Inlines = [nc1, tr, nc2] }] };

        // Stops: [start, after nc1, tr@1, tr@2, after nc2] -> 5 stops, 4 right moves
        var stops = new List<CaretPosition> { CaretNavigator.MoveToParagraphStart(doc, CaretPosition.AtBlockStart(para.Id)) };
        for (var i = 0; i < 4; i++)
        {
            stops.Add(CaretNavigator.MoveRight(doc, stops[^1]));
        }

        Assert.Equal(CaretPosition.AtBlockStart(para.Id), stops[0]);
        Assert.Equal(CaretPosition.AfterInline(para.Id, nc1.Id), stops[1]);
        Assert.Equal(1, stops[2].GraphemeOffset);
        Assert.Equal(2, stops[3].GraphemeOffset);
        Assert.Equal(CaretPosition.AfterInline(para.Id, nc2.Id), stops[4]);

        // Clamp at end
        Assert.True(CaretNavigator.AreLogicallyEquivalent(doc, stops[4], CaretNavigator.MoveRight(doc, stops[4])));

        // Symmetric MoveLeft back to start
        var back = stops[4];
        for (var i = 3; i >= 0; i--)
        {
            back = CaretNavigator.MoveLeft(doc, back);
            Assert.True(CaretNavigator.AreLogicallyEquivalent(doc, stops[i], back));
        }
    }

    [Fact]
    public void Multi_block_navigation_steps_over_page_break_and_normalizes_out_of_range_offsets()
    {
        var doc = BookDocument.CreateEmpty();
        var p1 = (FlowParagraph)doc.Blocks[0];
        var r1 = new TextRun(new InlineId("inl_r1"), "Hi", DocumentStyles.BuiltinTextStyleId);
        var pb = new PageBreakBlock(new BlockId("blk_pb"));
        var r2 = new TextRun(new InlineId("inl_r2"), "Go", DocumentStyles.BuiltinTextStyleId);
        var p2 = new FlowParagraph(new BlockId("blk_p2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [r2]);

        doc = doc with { Blocks = [p1 with { Inlines = [r1] }, pb, p2] };

        var p1End = CaretNavigator.MoveToParagraphEnd(doc, CaretPosition.AtBlockStart(p1.Id));
        var crossed = CaretNavigator.MoveRight(doc, p1End);
        Assert.Equal(p2.Id, crossed.BlockId);
        Assert.Equal(0, crossed.GraphemeOffset);

        var backToP1 = CaretNavigator.MoveLeft(doc, crossed);
        Assert.Equal(p1.Id, backToP1.BlockId);
        Assert.Equal(2, backToP1.GraphemeOffset);

        var clamped = CaretNavigator.Normalize(doc, CaretPosition.InText(p1.Id, r1.Id, 999));
        Assert.Equal(2, clamped.GraphemeOffset);

        var missingInline = CaretNavigator.Normalize(doc, CaretPosition.AfterInline(p1.Id, new InlineId("inl_missing")));
        Assert.Equal(CaretPosition.AtBlockStart(p1.Id), missingInline);

        Assert.Equal(p1.Id, CaretNavigator.MoveToDocumentStart(doc).BlockId);
        Assert.Equal(p2.Id, CaretNavigator.MoveToDocumentEnd(doc).BlockId);
    }

    [Fact]
    public void ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster()
    {
        var blockId = new BlockId("blk_1");
        var ncId = new InlineId("inl_nc");
        var trId = new InlineId("inl_tr");

        var shaped = new ShapedTextResult(
            [
                new ShapedGlyph(1, 0, 10.0, 0, 0, new RectPt(0, -10, 10, 12)),
                new ShapedGlyph(2, 1, 12.0, 0, 0, new RectPt(10, -10, 12, 12)),
            ],
            [0, 1],
            22.0,
            new RectPt(0, -10, 22, 14));

        var clusterFrag = new LineFragment(
            LineFragmentKind.NeumeCluster,
            blockId,
            ncId,
            new PointPt(10, 20),
            new RectPt(10, 8, 16, 20),
            new RectPt(10, 10, 16, 14),
            18.0,
            baseSignId: new SignId("neume.oligon"));

        var textFrag = new LineFragment(
            LineFragmentKind.TextRun,
            blockId,
            trId,
            new PointPt(32, 20),
            new RectPt(32, 8, 22, 14),
            new RectPt(32, 8, 22, 14),
            22.0,
            shapedText: shaped,
            graphemeLength: 2);

        var layout = new SingleLineLayoutResult(
            new LineLayout(0, new RectPt(10, 8, 44, 20), 20.0, []),
            [clusterFrag, textFrag],
            new HitTestIndex([]));

        var beforeCluster = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.BeforeInline(blockId, ncId));
        var afterCluster = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.AfterInline(blockId, ncId));
        var text0 = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.InText(blockId, trId, 0));
        var text1 = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.InText(blockId, trId, 1));
        var text2 = LineHitTester.ResolveCaretRectPt(layout, CaretPosition.InText(blockId, trId, 2));

        Assert.Equal(10.0, beforeCluster.Left);
        Assert.Equal(26.0, afterCluster.Left);
        Assert.Equal(32.0, text0.Left);
        Assert.Equal(42.0, text1.Left);
        Assert.Equal(54.0, text2.Left);
    }
}
