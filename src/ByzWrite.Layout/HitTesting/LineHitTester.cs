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

        if (layout.Fragments.IsEmpty)
        {
            return null;
        }

        foreach (var fragment in layout.Fragments)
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
        }

        if (!snapToNearest)
        {
            return null;
        }

        var nearest = FindNearestFragment(layout.Fragments, pointPt.X);
        if (nearest.Kind == LineFragmentKind.TextRun)
        {
            return HitTestTextFragment(nearest, pointPt);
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

    private static LineHitTestResult HitTestTextFragment(LineFragment fragment, PointPt pointPt)
    {
        var graphemeIndex = 0;
        if (fragment.ShapedText is not null)
        {
            var localX = pointPt.X - fragment.OriginPt.X;
            graphemeIndex = ShapedTextMetrics.HitTestGraphemeIndex(fragment.ShapedText, localX);
        }

        var caret = CaretPosition.InText(fragment.BlockId, fragment.InlineId, graphemeIndex);
        return new LineHitTestResult(
            HitTestKind.TextRun,
            fragment.BlockId,
            fragment.InlineId,
            caret,
            fragment.BoundsPt,
            GraphemeIndex: graphemeIndex);
    }

    private static LineFragment FindNearestFragment(
        IReadOnlyList<LineFragment> fragments,
        double xPt)
    {
        var best = fragments[0];
        var bestDist = HorizontalDistanceToRect(best.BoundsPt, xPt);

        for (var i = 1; i < fragments.Count; i++)
        {
            var dist = HorizontalDistanceToRect(fragments[i].BoundsPt, xPt);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = fragments[i];
            }
        }

        return best;
    }

    private static double HorizontalDistanceToRect(RectPt rect, double x)
    {
        if (x < rect.Left)
        {
            return rect.Left - x;
        }

        if (x > rect.Right)
        {
            return x - rect.Right;
        }

        return 0.0;
    }
}
