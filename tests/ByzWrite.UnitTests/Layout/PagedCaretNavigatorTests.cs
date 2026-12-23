using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using Xunit;

namespace ByzWrite.UnitTests.Layout;

public sealed class PagedCaretNavigatorTests
{
    private static readonly BlockId P1 = new("blk_p1");
    private static readonly BlockId P2 = new("blk_p2");
    private static readonly InlineId Run1 = new("inl_run1");
    private static readonly InlineId Cluster1 = new("inl_c1");
    private static readonly InlineId Cluster2 = new("inl_c2");

    [Fact]
    public void CaretNavigator_Compare_orders_carets_across_blocks_and_inlines()
    {
        var baseDoc = BookDocument.CreateEmpty("Compare");
        var sec = baseDoc.MusicSections[0].Id;
        var doc = baseDoc with
        {
            Blocks =
            [
                new FlowParagraph(P1, DocumentStyles.BuiltinParagraphStyleId, inlines: [new TextRun(Run1, "ABCD", DocumentStyles.BuiltinTextStyleId)]),
                new FlowParagraph(P2, DocumentStyles.BuiltinParagraphStyleId, inlines: [new NeumeCluster(Cluster1, sec, new SignId("neume.oligon"))]),
            ],
        };

        var cStart = CaretPosition.InText(P1, Run1, 0, TextAffinity.Leading);
        var cMid = CaretPosition.InText(P1, Run1, 2, TextAffinity.Leading);
        var cP2Before = CaretPosition.BeforeInline(P2, Cluster1);
        var cP2After = CaretPosition.AfterInline(P2, Cluster1);

        Assert.True(CaretNavigator.Compare(doc, cStart, cMid) < 0);
        Assert.True(CaretNavigator.Compare(doc, cMid, cP2Before) < 0);
        Assert.True(CaretNavigator.Compare(doc, cP2Before, cP2After) < 0);
        Assert.Equal(0, CaretNavigator.Compare(doc, cMid, cMid));
    }

    [Fact]
    public void Wrapped_TextRun_preserves_Leading_vs_Trailing_grapheme_affinity_across_rows_and_pages()
    {
        var shapedPart1 = CreateShaped("ABC", advancePerGlyph: 10.0);
        var shapedPart2 = CreateShaped("DEF", advancePerGlyph: 10.0);

        var frag0 = new LineFragment(
            LineFragmentKind.TextRun,
            P1,
            Run1,
            new PointPt(72.0, 100.0),
            new RectPt(72.0, 88.0, 30.0, 16.0),
            new RectPt(72.0, 88.0, 30.0, 16.0),
            30.0,
            shapedText: shapedPart1,
            graphemeStartOffset: 0,
            graphemeLength: 3,
            lineIndex: 0);

        var frag1 = new LineFragment(
            LineFragmentKind.TextRun,
            P1,
            Run1,
            new PointPt(72.0, 100.0),
            new RectPt(72.0, 88.0, 30.0, 16.0),
            new RectPt(72.0, 88.0, 30.0, 16.0),
            30.0,
            shapedText: shapedPart2,
            graphemeStartOffset: 3,
            graphemeLength: 3,
            lineIndex: 0);

        var page0 = new PageLayout(
            0,
            new SizePt(595.28, 841.89),
            [new LineLayout(0, frag0.BoundsPt, 100.0, ImmutableArray<DisplayGlyphRun>.Empty, P1)],
            new RectPt(72.0, 72.0, 451.28, 697.89),
            fragments: [frag0]);

        var page1 = new PageLayout(
            1,
            new SizePt(595.28, 841.89),
            [new LineLayout(0, frag1.BoundsPt, 100.0, ImmutableArray<DisplayGlyphRun>.Empty, P1)],
            new RectPt(72.0, 72.0, 451.28, 697.89),
            fragments: [frag1]);

        var snapshot = CreateSnapshot(page0, page1);

        // Same logical offset 3, different affinity -> page 0 end vs page 1 start
        var trailingLoc = PagedCaretNavigator.ResolveCaretLocation(
            snapshot,
            CaretPosition.InText(P1, Run1, 3, TextAffinity.Trailing));
        var leadingLoc = PagedCaretNavigator.ResolveCaretLocation(
            snapshot,
            CaretPosition.InText(P1, Run1, 3, TextAffinity.Leading));

        Assert.NotNull(trailingLoc);
        Assert.NotNull(leadingLoc);
        Assert.Equal(0, trailingLoc.PageIndex);
        Assert.Equal(102.0, trailingLoc.CaretRectPt.Left, 3);
        Assert.Equal(1, leadingLoc.PageIndex);
        Assert.Equal(72.0, leadingLoc.CaretRectPt.Left, 3);

        // Hit-testing end of fragment on page 0 yields Trailing affinity
        var hitEnd = LineHitTester.HitTest(page0, new PointPt(101.0, 96.0));
        Assert.NotNull(hitEnd);
        Assert.Equal(3, hitEnd.CaretPosition.GraphemeOffset);
        Assert.Equal(TextAffinity.Trailing, hitEnd.CaretPosition.Affinity);

        // Hit-testing start of fragment on page 1 yields Leading affinity
        var hitStart = LineHitTester.HitTest(page1, new PointPt(73.0, 96.0));
        Assert.NotNull(hitStart);
        Assert.Equal(3, hitStart.CaretPosition.GraphemeOffset);
        Assert.Equal(TextAffinity.Leading, hitStart.CaretPosition.Affinity);
    }

    [Fact]
    public void MoveVertical_and_MovePage_preserve_desiredX_across_short_rows_clusters_and_pages()
    {
        var row0Frag = new LineFragment(
            LineFragmentKind.TextRun,
            P1,
            Run1,
            new PointPt(72.0, 90.0),
            new RectPt(72.0, 78.0, 100.0, 16.0),
            new RectPt(72.0, 78.0, 100.0, 16.0),
            100.0,
            shapedText: CreateShaped("0123456789", 10.0),
            graphemeStartOffset: 0,
            graphemeLength: 10,
            lineIndex: 0);

        var row1Frag = new LineFragment(
            LineFragmentKind.NeumeCluster,
            P1,
            Cluster1,
            new PointPt(72.0, 130.0),
            new RectPt(72.0, 114.0, 24.0, 24.0),
            new RectPt(72.0, 114.0, 24.0, 24.0),
            24.0,
            baseSignId: new SignId("neume.oligon"),
            lineIndex: 1);

        var page1Frag = new LineFragment(
            LineFragmentKind.TextRun,
            P1,
            Run1,
            new PointPt(72.0, 90.0),
            new RectPt(72.0, 78.0, 100.0, 16.0),
            new RectPt(72.0, 78.0, 100.0, 16.0),
            100.0,
            shapedText: CreateShaped("abcdefghij", 10.0),
            graphemeStartOffset: 10,
            graphemeLength: 10,
            lineIndex: 0);

        var page0 = new PageLayout(
            0,
            new SizePt(595.28, 841.89),
            [
                new LineLayout(0, row0Frag.BoundsPt, 90.0, ImmutableArray<DisplayGlyphRun>.Empty, P1),
                new LineLayout(1, row1Frag.BoundsPt, 130.0, ImmutableArray<DisplayGlyphRun>.Empty, P1),
            ],
            new RectPt(72.0, 72.0, 451.28, 697.89),
            fragments: [row0Frag, row1Frag]);

        var page1 = new PageLayout(
            1,
            new SizePt(595.28, 841.89),
            [new LineLayout(0, page1Frag.BoundsPt, 90.0, ImmutableArray<DisplayGlyphRun>.Empty, P1)],
            new RectPt(72.0, 72.0, 451.28, 697.89),
            fragments: [page1Frag]);

        var snapshot = CreateSnapshot(page0, page1);
        var viewportIndex = PageViewportIndex.Build(snapshot);

        // Start at offset 8 (x = 152pt) on row 0
        var start = CaretPosition.InText(P1, Run1, 8, TextAffinity.Leading);
        var desiredX = 152.0;

        // Down lands on atomic cluster on row 1
        var down1 = PagedCaretNavigator.MoveVertical(snapshot, start, +1, desiredX);
        Assert.NotNull(down1);
        Assert.Equal(Cluster1, down1.InlineId);
        Assert.Equal(InlineBoundary.After, down1.Boundary);

        // Down again crosses to page 1 and restores desiredX (~152pt => offset 18)
        var down2 = PagedCaretNavigator.MoveVertical(snapshot, down1, +1, desiredX);
        Assert.NotNull(down2);
        Assert.Equal(Run1, down2.InlineId);
        Assert.Equal(18, down2.GraphemeOffset);

        // Home/End move to visual row edges on page 1
        var rowStart = PagedCaretNavigator.MoveToVisualRowEdge(snapshot, down2, toEnd: false);
        var rowEnd = PagedCaretNavigator.MoveToVisualRowEdge(snapshot, down2, toEnd: true);
        Assert.Equal(10, rowStart?.GraphemeOffset);
        Assert.Equal(TextAffinity.Leading, rowStart?.Affinity);
        Assert.Equal(20, rowEnd?.GraphemeOffset);
        Assert.Equal(TextAffinity.Trailing, rowEnd?.Affinity);

        // PageUp crosses back to page 0 row 0 preserving desiredX
        var pageUp = PagedCaretNavigator.MovePage(snapshot, viewportIndex, down2, -1, 960.0, desiredX);
        Assert.NotNull(pageUp);
        Assert.Equal(Run1, pageUp.InlineId);
        Assert.Equal(8, pageUp.GraphemeOffset);
    }

    [Fact]
    public void LyricsAnchorResolver_finds_cluster_across_pages()
    {
        var clusterFrag = new LineFragment(
            LineFragmentKind.NeumeCluster,
            P2,
            Cluster2,
            new PointPt(120.0, 140.0),
            new RectPt(120.0, 120.0, 28.0, 24.0),
            new RectPt(120.0, 120.0, 28.0, 24.0),
            28.0,
            baseSignId: new SignId("neume.oligon"),
            lineIndex: 0);

        var page0 = new PageLayout(0, new SizePt(595.28, 841.89), ImmutableArray<LineLayout>.Empty);
        var page1 = new PageLayout(
            1,
            new SizePt(595.28, 841.89),
            [new LineLayout(0, clusterFrag.BoundsPt, 140.0, ImmutableArray<DisplayGlyphRun>.Empty, P2)],
            fragments: [clusterFrag]);

        var snapshot = CreateSnapshot(page0, page1);
        var resolved = LyricsAnchorResolver.ResolveLyricsFieldRectPt(snapshot, Cluster2);
        Assert.NotNull(resolved);
        Assert.Equal(1, resolved.Value.PageIndex);
        Assert.True(resolved.Value.FieldRectPt.Top >= clusterFrag.CoreBoundsPt.Bottom);
    }

    private static LayoutSnapshot CreateSnapshot(params PageLayout[] pages)
        => new(
            new DocumentRevision(1),
            ImmutableDictionary<FontProfileId, string>.Empty,
            [.. pages],
            new HitTestIndex(ImmutableArray<HitTestTarget>.Empty));

    private static ShapedTextResult CreateShaped(string text, double advancePerGlyph)
    {
        var glyphs = ImmutableArray.CreateBuilder<ShapedGlyph>(text.Length);
        var map = ImmutableArray.CreateBuilder<int>(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            glyphs.Add(new ShapedGlyph(
                (uint)(i + 1),
                i,
                advancePerGlyph,
                0.0,
                0.0,
                new RectPt(i * advancePerGlyph, -10.0, advancePerGlyph, 12.0)));
            map.Add(i);
        }

        return new ShapedTextResult(
            glyphs.MoveToImmutable(),
            map.MoveToImmutable(),
            text.Length * advancePerGlyph,
            new RectPt(0.0, -10.0, text.Length * advancePerGlyph, 12.0));
    }
}
