using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Text;

namespace ByzWrite.Layout.HitTesting;

/// <summary>
/// Resolved visual caret location inside a paginated <see cref="LayoutSnapshot"/>.
/// </summary>
public sealed record PagedCaretLocation(
    int PageIndex,
    int LineIndex,
    RectPt CaretRectPt,
    BlockId? BlockId);

/// <summary>
/// Pure cross-page caret resolution and visual-row navigation over a paginated <see cref="LayoutSnapshot"/>.
/// Preserves grapheme affinity, atomic cluster boundaries, and desired vertical X across wrapped rows and pages.
/// </summary>
public static class PagedCaretNavigator
{
    private const double CaretWidthPt = 1.5;
    private const double MinCaretHeightPt = 14.0;
    private const double MinTextCaretHeightPt = 12.0;

    public static PagedCaretLocation? ResolveCaretLocation(LayoutSnapshot snapshot, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(caret);

        if (snapshot.Pages.IsEmpty)
        {
            return null;
        }

        if (caret.InlineId is { } inlineId)
        {
            (int PageIndex, LineFragment Fragment)? fallbackText = null;
            (int PageIndex, LineFragment Fragment)? afterCandidate = null;
            var matches = CollectInlineMatches(snapshot, caret.BlockId, inlineId);

            for (var i = 0; i < matches.Count; i++)
            {
                var (pageIdx, frag) = matches[i];
                if (frag.Kind == LineFragmentKind.TextRun && frag.ShapedText is not null)
                {
                    fallbackText = (pageIdx, frag);
                    afterCandidate = (pageIdx, frag);

                    if (caret.Boundary == InlineBoundary.Before && frag.GraphemeStartOffset > 0)
                    {
                        continue;
                    }

                    if (caret.Boundary == InlineBoundary.After)
                    {
                        continue;
                    }

                    var targetOffset = caret.Boundary == InlineBoundary.Before ? 0 : caret.GraphemeOffset;
                    if (targetOffset < frag.GraphemeStartOffset || targetOffset > frag.GraphemeEndOffset)
                    {
                        continue;
                    }

                    if (caret.Boundary == InlineBoundary.TextOffset &&
                        targetOffset == frag.GraphemeEndOffset &&
                        caret.Affinity == TextAffinity.Leading &&
                        HasContinuationMatch(matches, i + 1, targetOffset))
                    {
                        continue;
                    }

                    var localOffset = Math.Clamp(targetOffset - frag.GraphemeStartOffset, 0, frag.GraphemeLength);
                    var xPt = frag.OriginPt.X + ShapedTextMetrics.GetCaretXPt(frag.ShapedText, localOffset);
                    return new PagedCaretLocation(
                        pageIdx,
                        frag.LineIndex,
                        new RectPt(xPt, frag.BoundsPt.Top, CaretWidthPt, Math.Max(MinTextCaretHeightPt, frag.BoundsPt.Height)),
                        frag.BlockId);
                }

                if (frag.Kind == LineFragmentKind.SoftLineBreak)
                {
                    if (caret.Boundary == InlineBoundary.Before)
                    {
                        return new PagedCaretLocation(
                            pageIdx,
                            frag.LineIndex,
                            new RectPt(frag.CoreBoundsPt.Left, frag.CoreBoundsPt.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, frag.CoreBoundsPt.Height)),
                            frag.BlockId);
                    }

                    return new PagedCaretLocation(
                        pageIdx,
                        frag.LineIndex,
                        new RectPt(frag.OriginPt.X, frag.OriginPt.Y, CaretWidthPt, Math.Max(MinCaretHeightPt, frag.CoreBoundsPt.Height)),
                        frag.BlockId);
                }

                var clusterX = caret.Boundary == InlineBoundary.Before
                    ? frag.CoreBoundsPt.Left
                    : frag.CoreBoundsPt.Right;
                return new PagedCaretLocation(
                    pageIdx,
                    frag.LineIndex,
                    new RectPt(clusterX, frag.CoreBoundsPt.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, frag.CoreBoundsPt.Height)),
                    frag.BlockId);
            }

            var textMatch = caret.Boundary == InlineBoundary.After ? afterCandidate : fallbackText;
            if (textMatch is { Fragment.ShapedText: not null } resolvedText)
            {
                var frag = resolvedText.Fragment;
                var localOffset = caret.Boundary switch
                {
                    InlineBoundary.Before => 0,
                    InlineBoundary.After => frag.GraphemeLength,
                    _ => Math.Clamp(caret.GraphemeOffset - frag.GraphemeStartOffset, 0, frag.GraphemeLength),
                };

                var xPt = frag.OriginPt.X + ShapedTextMetrics.GetCaretXPt(frag.ShapedText, localOffset);
                return new PagedCaretLocation(
                    resolvedText.PageIndex,
                    frag.LineIndex,
                    new RectPt(xPt, frag.BoundsPt.Top, CaretWidthPt, Math.Max(MinTextCaretHeightPt, frag.BoundsPt.Height)),
                    frag.BlockId);
            }
        }

        // Block-level caret (empty paragraph or BlockStart/BlockEnd)
        if (caret.Boundary == InlineBoundary.Before)
        {
            foreach (var page in snapshot.Pages)
            {
                foreach (var frag in page.Fragments)
                {
                    if (frag.BlockId == caret.BlockId)
                    {
                        var rect = frag.Kind == LineFragmentKind.TextRun ? frag.BoundsPt : frag.CoreBoundsPt;
                        return new PagedCaretLocation(
                            page.PageIndex,
                            frag.LineIndex,
                            new RectPt(rect.Left, rect.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, rect.Height)),
                            frag.BlockId);
                    }
                }

                foreach (var anchor in page.Anchors)
                {
                    if (anchor.BlockId == caret.BlockId &&
                        anchor.Kind is PageAnchorKind.Block or PageAnchorKind.Heading)
                    {
                        return new PagedCaretLocation(
                            page.PageIndex,
                            -1,
                            new RectPt(anchor.BoundsPt.Left, anchor.BoundsPt.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, anchor.BoundsPt.Height)),
                            anchor.BlockId);
                    }
                }
            }
        }
        else
        {
            for (var p = snapshot.Pages.Length - 1; p >= 0; p--)
            {
                var page = snapshot.Pages[p];
                for (var f = page.Fragments.Length - 1; f >= 0; f--)
                {
                    var frag = page.Fragments[f];
                    if (frag.BlockId == caret.BlockId)
                    {
                        if (frag.Kind == LineFragmentKind.SoftLineBreak)
                        {
                            return new PagedCaretLocation(
                                page.PageIndex,
                                frag.LineIndex,
                                new RectPt(frag.OriginPt.X, frag.OriginPt.Y, CaretWidthPt, Math.Max(MinCaretHeightPt, frag.CoreBoundsPt.Height)),
                                frag.BlockId);
                        }

                        var rect = frag.Kind == LineFragmentKind.TextRun ? frag.BoundsPt : frag.CoreBoundsPt;
                        return new PagedCaretLocation(
                            page.PageIndex,
                            frag.LineIndex,
                            new RectPt(rect.Right, rect.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, rect.Height)),
                            frag.BlockId);
                    }
                }

                for (var a = page.Anchors.Length - 1; a >= 0; a--)
                {
                    var anchor = page.Anchors[a];
                    if (anchor.BlockId == caret.BlockId &&
                        anchor.Kind is PageAnchorKind.Block or PageAnchorKind.Heading)
                    {
                        return new PagedCaretLocation(
                            page.PageIndex,
                            -1,
                            new RectPt(anchor.BoundsPt.Left, anchor.BoundsPt.Top, CaretWidthPt, Math.Max(MinCaretHeightPt, anchor.BoundsPt.Height)),
                            anchor.BlockId);
                    }
                }
            }
        }

        // Fallback to first page content bounds
        var firstPage = snapshot.Pages[0];
        var fallback = firstPage.ContentBoundsPt.Width > 0.0 || firstPage.ContentBoundsPt.Height > 0.0
            ? firstPage.ContentBoundsPt
            : new RectPt(0.0, 0.0, firstPage.SizePt.Width, firstPage.SizePt.Height);
        return new PagedCaretLocation(
            firstPage.PageIndex,
            -1,
            new RectPt(fallback.Left, fallback.Top, CaretWidthPt, MinCaretHeightPt),
            caret.BlockId);
    }

    public static (int PageIndex, LineFragment Fragment)? FindFragment(
        LayoutSnapshot snapshot,
        BlockId blockId,
        InlineId inlineId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        foreach (var page in snapshot.Pages)
        {
            foreach (var frag in page.Fragments)
            {
                if (frag.BlockId == blockId && frag.InlineId == inlineId)
                {
                    return (page.PageIndex, frag);
                }
            }
        }

        return null;
    }

    public static (int PageIndex, LineFragment Fragment)? FindClusterFragment(
        LayoutSnapshot snapshot,
        InlineId clusterId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        foreach (var page in snapshot.Pages)
        {
            foreach (var frag in page.Fragments)
            {
                if (frag.Kind == LineFragmentKind.NeumeCluster && frag.InlineId == clusterId)
                {
                    return (page.PageIndex, frag);
                }
            }
        }

        return null;
    }

    public static CaretPosition? MoveVertical(
        LayoutSnapshot snapshot,
        CaretPosition caret,
        int lineDelta,
        double desiredXPt)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(caret);

        if (lineDelta == 0 || snapshot.Pages.IsEmpty)
        {
            return null;
        }

        var rows = BuildVisualRows(snapshot);
        if (rows.Count == 0)
        {
            return null;
        }

        var location = ResolveCaretLocation(snapshot, caret);
        if (location is null)
        {
            return null;
        }

        var currentIndex = FindRowIndex(rows, location);
        if (currentIndex < 0)
        {
            return null;
        }

        var targetIndex = currentIndex + lineDelta;
        if (targetIndex < 0)
        {
            return GetRowEdgeCaret(rows[0], toEnd: false);
        }

        if (targetIndex >= rows.Count)
        {
            return GetRowEdgeCaret(rows[^1], toEnd: true);
        }

        return HitTestRowAtX(rows[targetIndex], desiredXPt);
    }

    public static CaretPosition? MovePage(
        LayoutSnapshot snapshot,
        PageViewportIndex viewportIndex,
        CaretPosition caret,
        int pageDirection,
        double viewportHeightPt,
        double desiredXPt)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(viewportIndex);
        ArgumentNullException.ThrowIfNull(caret);

        if (pageDirection == 0 || snapshot.Pages.IsEmpty || viewportIndex.PageCount == 0)
        {
            return null;
        }

        var rows = BuildVisualRows(snapshot);
        if (rows.Count == 0)
        {
            return null;
        }

        var location = ResolveCaretLocation(snapshot, caret);
        if (location is null)
        {
            return null;
        }

        var currentIndex = FindRowIndex(rows, location);
        if (currentIndex < 0)
        {
            return null;
        }

        var stepPt = Math.Max(72.0, viewportHeightPt * 0.9);
        var currentAbsY = GetAbsoluteY(viewportIndex, location.PageIndex, location.CaretRectPt.Top);
        var targetAbsY = pageDirection > 0 ? currentAbsY + stepPt : currentAbsY - stepPt;

        var bestIndex = currentIndex;
        var bestDist = double.PositiveInfinity;

        for (var i = 0; i < rows.Count; i++)
        {
            if (pageDirection > 0 && i <= currentIndex)
            {
                continue;
            }

            if (pageDirection < 0 && i >= currentIndex)
            {
                continue;
            }

            var row = rows[i];
            var rowAbsY = GetAbsoluteY(viewportIndex, row.PageIndex, row.BoundsPt.Top);
            var dist = Math.Abs(rowAbsY - targetAbsY);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIndex = i;
            }
        }

        if (bestIndex == currentIndex)
        {
            return GetRowEdgeCaret(pageDirection > 0 ? rows[^1] : rows[0], toEnd: pageDirection > 0);
        }

        return HitTestRowAtX(rows[bestIndex], desiredXPt);
    }

    public static CaretPosition? MoveToVisualRowEdge(
        LayoutSnapshot snapshot,
        CaretPosition caret,
        bool toEnd)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(caret);

        if (snapshot.Pages.IsEmpty)
        {
            return null;
        }

        var rows = BuildVisualRows(snapshot);
        if (rows.Count == 0)
        {
            return null;
        }

        var location = ResolveCaretLocation(snapshot, caret);
        if (location is null)
        {
            return null;
        }

        var currentIndex = FindRowIndex(rows, location);
        if (currentIndex < 0)
        {
            return null;
        }

        return GetRowEdgeCaret(rows[currentIndex], toEnd);
    }

    private static List<(int PageIndex, LineFragment Fragment)> CollectInlineMatches(
        LayoutSnapshot snapshot,
        BlockId blockId,
        InlineId inlineId)
    {
        var matches = new List<(int PageIndex, LineFragment Fragment)>();
        foreach (var page in snapshot.Pages)
        {
            foreach (var frag in page.Fragments)
            {
                if (frag.BlockId == blockId && frag.InlineId == inlineId)
                {
                    matches.Add((page.PageIndex, frag));
                }
            }
        }

        return matches;
    }

    private static bool HasContinuationMatch(
        List<(int PageIndex, LineFragment Fragment)> matches,
        int startIndex,
        int graphemeOffset)
    {
        for (var i = startIndex; i < matches.Count; i++)
        {
            var frag = matches[i].Fragment;
            if (frag.Kind == LineFragmentKind.TextRun && frag.GraphemeStartOffset == graphemeOffset)
            {
                return true;
            }
        }

        return false;
    }

    private static List<VisualRowEntry> BuildVisualRows(LayoutSnapshot snapshot)
    {
        var rows = new List<VisualRowEntry>();
        foreach (var page in snapshot.Pages)
        {
            var pageRows = new List<VisualRowEntry>(page.Lines.Length + 2);
            var blocksWithFragments = new HashSet<BlockId>();

            foreach (var frag in page.Fragments)
            {
                blocksWithFragments.Add(frag.BlockId);
            }

            for (var l = 0; l < page.Lines.Length; l++)
            {
                var line = page.Lines[l];
                var fragsBuilder = ImmutableArray.CreateBuilder<LineFragment>();

                foreach (var frag in page.Fragments)
                {
                    if (frag.LineIndex == line.LineIndex)
                    {
                        fragsBuilder.Add(frag);
                    }
                    else if (frag.LineIndex < 0 &&
                             frag.BoundsPt.Bottom >= line.BoundsPt.Top - 1.0 &&
                             frag.BoundsPt.Top <= line.BoundsPt.Bottom + 1.0)
                    {
                        fragsBuilder.Add(frag);
                    }
                }

                pageRows.Add(new VisualRowEntry(
                    page.PageIndex,
                    line.LineIndex,
                    line.BoundsPt,
                    fragsBuilder.ToImmutable(),
                    line.BlockId));
            }

            foreach (var anchor in page.Anchors)
            {
                if (anchor.Kind is (PageAnchorKind.Block or PageAnchorKind.Heading) &&
                    !blocksWithFragments.Contains(anchor.BlockId))
                {
                    pageRows.Add(new VisualRowEntry(
                        page.PageIndex,
                        -1,
                        anchor.BoundsPt,
                        ImmutableArray<LineFragment>.Empty,
                        anchor.BlockId));
                }
            }

            pageRows.Sort(static (a, b) =>
            {
                var yCmp = a.BoundsPt.Top.CompareTo(b.BoundsPt.Top);
                return yCmp != 0 ? yCmp : a.LineIndex.CompareTo(b.LineIndex);
            });

            rows.AddRange(pageRows);
        }

        return rows;
    }

    private static int FindRowIndex(List<VisualRowEntry> rows, PagedCaretLocation location)
    {
        var bestIndex = -1;
        var bestDist = double.PositiveInfinity;

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.PageIndex != location.PageIndex)
            {
                continue;
            }

            if (location.LineIndex >= 0 && row.LineIndex == location.LineIndex)
            {
                return i;
            }

            if (location.LineIndex < 0 &&
                location.BlockId.HasValue &&
                row.BlockId == location.BlockId &&
                row.Fragments.IsEmpty)
            {
                return i;
            }

            var midY = (row.BoundsPt.Top + row.BoundsPt.Bottom) * 0.5;
            var caretMidY = (location.CaretRectPt.Top + location.CaretRectPt.Bottom) * 0.5;
            var dist = Math.Abs(midY - caretMidY);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIndex = i;
            }
        }

        return bestIndex >= 0 ? bestIndex : 0;
    }

    private static CaretPosition? HitTestRowAtX(VisualRowEntry row, double desiredXPt)
    {
        if (row.Fragments.IsEmpty)
        {
            return row.BlockId is { } blockId ? CaretPosition.AtBlockStart(blockId) : null;
        }

        var midY = (row.BoundsPt.Top + row.BoundsPt.Bottom) * 0.5;
        var hit = LineHitTester.HitTestRowFragments(row.Fragments, new PointPt(desiredXPt, midY), snapToNearest: true);
        return hit?.CaretPosition;
    }

    private static CaretPosition? GetRowEdgeCaret(VisualRowEntry row, bool toEnd)
    {
        if (row.Fragments.IsEmpty)
        {
            return row.BlockId is { } blockId ? CaretPosition.AtBlockStart(blockId) : null;
        }

        if (!toEnd)
        {
            var first = row.Fragments[0];
            return first.Kind == LineFragmentKind.TextRun
                ? CaretPosition.InText(first.BlockId, first.InlineId, first.GraphemeStartOffset, TextAffinity.Leading)
                : CaretPosition.BeforeInline(first.BlockId, first.InlineId);
        }

        var last = row.Fragments[^1];
        return last.Kind == LineFragmentKind.TextRun
            ? CaretPosition.InText(last.BlockId, last.InlineId, last.GraphemeEndOffset, TextAffinity.Trailing)
            : CaretPosition.AfterInline(last.BlockId, last.InlineId);
    }

    private static double GetAbsoluteY(PageViewportIndex viewportIndex, int pageIndex, double pageLocalY)
    {
        if ((uint)pageIndex < (uint)viewportIndex.Slots.Length)
        {
            return viewportIndex.Slots[pageIndex].TopPt + pageLocalY;
        }

        return pageLocalY;
    }

    private sealed record VisualRowEntry(
        int PageIndex,
        int LineIndex,
        RectPt BoundsPt,
        ImmutableArray<LineFragment> Fragments,
        BlockId? BlockId);
}
