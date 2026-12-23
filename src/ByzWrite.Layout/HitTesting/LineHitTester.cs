using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Text;

namespace ByzWrite.Layout.HitTesting;

public enum HitTestKind
{
    None = 0,
    TextRun = 1,
    NeumeCluster = 2,
    NeumeComponent = 3,
    Ison = 4,
    Lyrics = 5,
    Martyria = 6,
    InlineImage = 7,
}

public sealed record LineHitTestResult(
    HitTestKind Kind,
    BlockId BlockId,
    InlineId InlineId,
    CaretPosition CaretPosition,
    RectPt HitBoundsPt,
    ComponentId? ComponentId = null,
    SignId? SignId = null,
    int? GraphemeIndex = null);

/// <summary>
/// Pure hit-tester over <see cref="SingleLineLayoutResult"/> operating in typographic points (<c>pt</c>).
/// </summary>
public static class LineHitTester
{
    public static LineHitTestResult? HitTest(
        SingleLineLayoutResult layout,
        PointPt pointPt,
        bool snapToNearest = false)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return HitTestFragments(layout.Fragments, pointPt, snapToNearest);
    }

    public static LineHitTestResult? HitTest(
        PageLayout page,
        PointPt pagePointPt,
        bool snapToNearest = false)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (!page.Fragments.IsEmpty)
        {
            return HitTestFragments(page.Fragments, pagePointPt, snapToNearest);
        }

        if (!snapToNearest || page.Anchors.IsEmpty)
        {
            return null;
        }

        PageAnchor? bestAnchor = null;
        var bestDist = double.PositiveInfinity;
        foreach (var anchor in page.Anchors)
        {
            if (anchor.Kind is not (PageAnchorKind.Block or PageAnchorKind.Heading))
            {
                continue;
            }

            var dist = Math.Abs(pagePointPt.Y - ((anchor.BoundsPt.Top + anchor.BoundsPt.Bottom) * 0.5));
            if (dist < bestDist)
            {
                bestDist = dist;
                bestAnchor = anchor;
            }
        }

        bestAnchor ??= page.Anchors[0];
        return new LineHitTestResult(
            HitTestKind.None,
            bestAnchor.BlockId,
            default,
            CaretPosition.AtBlockStart(bestAnchor.BlockId),
            bestAnchor.BoundsPt);
    }

    internal static LineHitTestResult? HitTestRowFragments(
        ImmutableArray<LineFragment> rowFragments,
        PointPt pointPt,
        bool snapToNearest)
        => HitTestFragments(rowFragments, pointPt, snapToNearest);

    /// <summary>
    /// Resolves the visual caret rectangle in typographic points (<c>pt</c>) for a logical <see cref="CaretPosition"/>.
    /// </summary>
    public static RectPt ResolveCaretRectPt(SingleLineLayoutResult layout, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(caret);
        return ResolveCaretRectFromFragments(layout.Fragments, layout.Line.BoundsPt, caret);
    }

    /// <summary>
    /// Resolves the visual caret rectangle in page-local typographic points (<c>pt</c>) for a logical <see cref="CaretPosition"/>.
    /// </summary>
    public static RectPt ResolveCaretRectPt(PageLayout page, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(caret);

        var fallback = page.ContentBoundsPt.Width > 0.0 || page.ContentBoundsPt.Height > 0.0
            ? page.ContentBoundsPt
            : new RectPt(0.0, 0.0, page.SizePt.Width, page.SizePt.Height);
        return ResolveCaretRectFromFragments(page.Fragments, fallback, caret);
    }

    private static LineHitTestResult? HitTestFragments(
        ImmutableArray<LineFragment> fragments,
        PointPt pointPt,
        bool snapToNearest)
    {
        if (fragments.IsEmpty)
        {
            return null;
        }

        foreach (var fragment in fragments)
        {
            if (fragment.Kind is LineFragmentKind.NeumeCluster or LineFragmentKind.Martyria)
            {
                var clusterHit = HitTestClusterFragment(fragment, pointPt);
                if (clusterHit is not null)
                {
                    return clusterHit;
                }
            }
            else if (fragment.Kind == LineFragmentKind.TextRun && fragment.BoundsPt.Contains(pointPt))
            {
                return HitTestTextFragment(fragment, pointPt);
            }
            else if (fragment.Kind == LineFragmentKind.InlineImage && fragment.BoundsPt.Contains(pointPt))
            {
                return HitTestInlineImageFragment(fragment, pointPt);
            }
        }

        if (!snapToNearest)
        {
            return null;
        }

        var nearest = FindNearestFragment(fragments, pointPt);
        if (nearest.Kind == LineFragmentKind.TextRun)
        {
            return HitTestTextFragment(nearest, pointPt);
        }

        if (nearest.Kind == LineFragmentKind.InlineImage)
        {
            return HitTestInlineImageFragment(nearest, pointPt);
        }

        if (nearest.Kind == LineFragmentKind.SoftLineBreak)
        {
            return new LineHitTestResult(
                HitTestKind.None,
                nearest.BlockId,
                nearest.InlineId,
                CaretPosition.AfterInline(nearest.BlockId, nearest.InlineId),
                nearest.BoundsPt);
        }

        var boundary = pointPt.X < (nearest.CoreBoundsPt.Left + nearest.CoreBoundsPt.Right) * 0.5
            ? CaretPosition.BeforeInline(nearest.BlockId, nearest.InlineId)
            : CaretPosition.AfterInline(nearest.BlockId, nearest.InlineId);

        var kind = nearest.Kind == LineFragmentKind.Martyria
            ? HitTestKind.Martyria
            : HitTestKind.NeumeCluster;

        return new LineHitTestResult(
            kind,
            nearest.BlockId,
            nearest.InlineId,
            boundary,
            nearest.BoundsPt,
            SignId: nearest.BaseSignId);
    }

    private static RectPt ResolveCaretRectFromFragments(
        ImmutableArray<LineFragment> fragments,
        RectPt fallbackBoundsPt,
        CaretPosition caret)
    {
        const double caretWidthPt = 1.5;

        if (fragments.IsEmpty)
        {
            return new RectPt(
                fallbackBoundsPt.Left,
                fallbackBoundsPt.Top,
                caretWidthPt,
                Math.Max(14.0, fallbackBoundsPt.Height));
        }

        if (caret.InlineId is { } inlineId)
        {
            LineFragment? fallbackTextFragment = null;

            for (var i = 0; i < fragments.Length; i++)
            {
                var fragment = fragments[i];
                if (fragment.BlockId == caret.BlockId && fragment.InlineId == inlineId)
                {
                    if (fragment.Kind == LineFragmentKind.TextRun && fragment.ShapedText is not null)
                    {
                        fallbackTextFragment = fragment;
                        if (caret.Boundary == InlineBoundary.Before && fragment.GraphemeStartOffset > 0)
                        {
                            continue;
                        }

                        if (caret.Boundary == InlineBoundary.After)
                        {
                            continue;
                        }

                        var targetOffset = caret.Boundary == InlineBoundary.Before
                            ? 0
                            : caret.GraphemeOffset;

                        if (targetOffset < fragment.GraphemeStartOffset || targetOffset > fragment.GraphemeEndOffset)
                        {
                            continue;
                        }

                        if (caret.Boundary == InlineBoundary.TextOffset &&
                            targetOffset == fragment.GraphemeEndOffset &&
                            caret.Affinity == TextAffinity.Leading &&
                            HasContinuationTextFragment(fragments, i + 1, caret.BlockId, inlineId, targetOffset))
                        {
                            continue;
                        }

                        var localOffset = Math.Clamp(targetOffset - fragment.GraphemeStartOffset, 0, fragment.GraphemeLength);
                        var xPt = fragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fragment.ShapedText, localOffset);
                        return new RectPt(
                            xPt,
                            fragment.BoundsPt.Top,
                            caretWidthPt,
                            Math.Max(12.0, fragment.BoundsPt.Height));
                    }

                    if (fragment.Kind == LineFragmentKind.SoftLineBreak)
                    {
                        if (caret.Boundary == InlineBoundary.Before)
                        {
                            return new RectPt(
                                fragment.CoreBoundsPt.Left,
                                fragment.CoreBoundsPt.Top,
                                caretWidthPt,
                                Math.Max(14.0, fragment.CoreBoundsPt.Height));
                        }

                        return new RectPt(
                            fragment.OriginPt.X,
                            fragment.OriginPt.Y,
                            caretWidthPt,
                            Math.Max(14.0, fragment.CoreBoundsPt.Height));
                    }

                    var clusterXPt = caret.Boundary == InlineBoundary.Before
                        ? fragment.CoreBoundsPt.Left
                        : fragment.CoreBoundsPt.Right;
                    return new RectPt(
                        clusterXPt,
                        fragment.CoreBoundsPt.Top,
                        caretWidthPt,
                        Math.Max(14.0, fragment.CoreBoundsPt.Height));
                }
            }

            if (fallbackTextFragment is { ShapedText: not null })
            {
                var localOffset = caret.Boundary switch
                {
                    InlineBoundary.Before => 0,
                    InlineBoundary.After => fallbackTextFragment.GraphemeLength,
                    _ => Math.Clamp(caret.GraphemeOffset - fallbackTextFragment.GraphemeStartOffset, 0, fallbackTextFragment.GraphemeLength),
                };

                var xPt = fallbackTextFragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fallbackTextFragment.ShapedText, localOffset);
                return new RectPt(
                    xPt,
                    fallbackTextFragment.BoundsPt.Top,
                    caretWidthPt,
                    Math.Max(12.0, fallbackTextFragment.BoundsPt.Height));
            }
        }

        LineFragment? blockMatch = null;
        if (caret.Boundary == InlineBoundary.Before)
        {
            foreach (var fragment in fragments)
            {
                if (fragment.BlockId == caret.BlockId)
                {
                    blockMatch = fragment;
                    break;
                }
            }

            var target = blockMatch ?? fragments[0];
            var xPt = target.Kind == LineFragmentKind.TextRun ? target.BoundsPt.Left : target.CoreBoundsPt.Left;
            var rect = target.Kind == LineFragmentKind.TextRun ? target.BoundsPt : target.CoreBoundsPt;
            return new RectPt(xPt, rect.Top, caretWidthPt, Math.Max(14.0, rect.Height));
        }

        for (var i = fragments.Length - 1; i >= 0; i--)
        {
            if (fragments[i].BlockId == caret.BlockId)
            {
                blockMatch = fragments[i];
                break;
            }
        }

        var endTarget = blockMatch ?? fragments[^1];
        if (endTarget.Kind == LineFragmentKind.SoftLineBreak)
        {
            return new RectPt(
                endTarget.OriginPt.X,
                endTarget.OriginPt.Y,
                caretWidthPt,
                Math.Max(14.0, endTarget.CoreBoundsPt.Height));
        }

        var endXPt = endTarget.Kind == LineFragmentKind.TextRun ? endTarget.BoundsPt.Right : endTarget.CoreBoundsPt.Right;
        var endRect = endTarget.Kind == LineFragmentKind.TextRun ? endTarget.BoundsPt : endTarget.CoreBoundsPt;
        return new RectPt(endXPt, endRect.Top, caretWidthPt, Math.Max(14.0, endRect.Height));
    }

    private static LineHitTestResult? HitTestClusterFragment(LineFragment fragment, PointPt pointPt)
    {
        // Prioritize attached components in reverse order (topmost drawn last).
        for (var i = fragment.Components.Length - 1; i >= 0; i--)
        {
            var comp = fragment.Components[i];
            if (comp.BoundsPt.Contains(pointPt))
            {
                return new LineHitTestResult(
                    HitTestKind.NeumeComponent,
                    fragment.BlockId,
                    fragment.InlineId,
                    CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId),
                    comp.BoundsPt,
                    ComponentId: comp.ComponentId,
                    SignId: comp.SignId);
            }
        }

        if (fragment.IsonBoundsPt is { } isonBounds && isonBounds.Contains(pointPt))
        {
            return new LineHitTestResult(
                HitTestKind.Ison,
                fragment.BlockId,
                fragment.InlineId,
                CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId),
                isonBounds,
                SignId: fragment.IsonSignId);
        }

        if (fragment.LyricsBoundsPt is { } lyricsBounds && lyricsBounds.Contains(pointPt))
        {
            return new LineHitTestResult(
                HitTestKind.Lyrics,
                fragment.BlockId,
                fragment.InlineId,
                CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId),
                lyricsBounds,
                SignId: fragment.BaseSignId);
        }

        if (fragment.CoreBoundsPt.Contains(pointPt) || fragment.BoundsPt.Contains(pointPt))
        {
            var caret = pointPt.X < (fragment.CoreBoundsPt.Left + fragment.CoreBoundsPt.Right) * 0.5
                ? CaretPosition.BeforeInline(fragment.BlockId, fragment.InlineId)
                : CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId);

            var kind = fragment.Kind == LineFragmentKind.Martyria
                ? HitTestKind.Martyria
                : HitTestKind.NeumeCluster;

            return new LineHitTestResult(
                kind,
                fragment.BlockId,
                fragment.InlineId,
                caret,
                fragment.CoreBoundsPt,
                SignId: fragment.BaseSignId);
        }

        return null;
    }

    private static bool HasContinuationTextFragment(
        ImmutableArray<LineFragment> fragments,
        int startIndex,
        BlockId blockId,
        InlineId inlineId,
        int graphemeOffset)
    {
        for (var i = startIndex; i < fragments.Length; i++)
        {
            var candidate = fragments[i];
            if (candidate.BlockId == blockId &&
                candidate.InlineId == inlineId &&
                candidate.Kind == LineFragmentKind.TextRun &&
                candidate.GraphemeStartOffset == graphemeOffset)
            {
                return true;
            }
        }

        return false;
    }

    private static LineHitTestResult HitTestTextFragment(LineFragment fragment, PointPt pointPt)
    {
        var localIndex = 0;
        if (fragment.ShapedText is not null)
        {
            var localX = pointPt.X - fragment.OriginPt.X;
            localIndex = ShapedTextMetrics.HitTestGraphemeIndex(fragment.ShapedText, localX);
        }

        var graphemeIndex = fragment.GraphemeStartOffset + localIndex;
        var affinity = fragment.GraphemeLength > 0 && localIndex == fragment.GraphemeLength
            ? TextAffinity.Trailing
            : TextAffinity.Leading;

        var caret = CaretPosition.InText(fragment.BlockId, fragment.InlineId, graphemeIndex, affinity);
        return new LineHitTestResult(
            HitTestKind.TextRun,
            fragment.BlockId,
            fragment.InlineId,
            caret,
            fragment.BoundsPt,
            GraphemeIndex: graphemeIndex);
    }

    private static LineHitTestResult HitTestInlineImageFragment(LineFragment fragment, PointPt pointPt)
    {
        var caret = pointPt.X < (fragment.BoundsPt.Left + fragment.BoundsPt.Right) * 0.5
            ? CaretPosition.BeforeInline(fragment.BlockId, fragment.InlineId)
            : CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId);

        return new LineHitTestResult(
            HitTestKind.InlineImage,
            fragment.BlockId,
            fragment.InlineId,
            caret,
            fragment.BoundsPt);
    }

    private static LineFragment FindNearestFragment(
        IReadOnlyList<LineFragment> fragments,
        PointPt pointPt)
    {
        LineFragment? best = null;
        var bestDist = double.PositiveInfinity;

        for (var i = 0; i < fragments.Count; i++)
        {
            var candidate = fragments[i];
            if (candidate.Kind == LineFragmentKind.SoftLineBreak)
            {
                continue;
            }

            var dist = DistanceToRect(candidate.BoundsPt, pointPt);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = candidate;
            }
        }

        return best ?? fragments[0];
    }

    private static double DistanceToRect(RectPt rect, PointPt pointPt)
    {
        var dx = 0.0;
        if (pointPt.X < rect.Left)
        {
            dx = rect.Left - pointPt.X;
        }
        else if (pointPt.X > rect.Right)
        {
            dx = pointPt.X - rect.Right;
        }

        var dy = 0.0;
        if (pointPt.Y < rect.Top)
        {
            dy = rect.Top - pointPt.Y;
        }
        else if (pointPt.Y > rect.Bottom)
        {
            dy = pointPt.Y - rect.Bottom;
        }

        // Prioritize same visual row (dy == 0) over horizontal proximity.
        return (dy * 1000.0) + dx;
    }
}
