using ByzWrite.Core.Documents;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;

namespace ByzWrite.Layout.HitTesting;

/// <summary>
/// Pure typographic-point (<c>pt</c>) geometry helper that resolves the anchor rectangle
/// for the interactive Lyrics Mode syllable field directly beneath a target <see cref="NeumeCluster"/>.
/// </summary>
public static class LyricsAnchorResolver
{
    public const double DefaultMinFieldWidthPt = 44.0;
    public const double DefaultFieldHeightPt = 16.0;
    public const double DefaultHorizontalPaddingPt = 8.0;
    public const double DefaultVerticalClearancePt = 4.0;

    /// <summary>
    /// Computes the anchored syllable editing box rectangle in typographic points (<c>pt</c>)
    /// centered horizontally under the target <see cref="NeumeCluster"/>.
    /// Returns <see langword="null"/> if the cluster is not present in <paramref name="layout"/>.
    /// </summary>
    public static RectPt? ResolveLyricsFieldRectPt(
        SingleLineLayoutResult layout,
        InlineId clusterId,
        double minWidthPt = DefaultMinFieldWidthPt,
        double minHeightPt = DefaultFieldHeightPt)
    {
        ArgumentNullException.ThrowIfNull(layout);

        foreach (var fragment in layout.Fragments)
        {
            if (fragment.Kind == LineFragmentKind.NeumeCluster && fragment.InlineId == clusterId)
            {
                return ComputeFieldRectForFragment(fragment, minWidthPt, minHeightPt);
            }
        }

        return null;
    }

    /// <summary>
    /// Computes the page index and page-local anchored syllable editing box rectangle in typographic points (<c>pt</c>)
    /// for a target <see cref="NeumeCluster"/> in a paginated <see cref="LayoutSnapshot"/>.
    /// </summary>
    public static (int PageIndex, RectPt FieldRectPt)? ResolveLyricsFieldRectPt(
        LayoutSnapshot layout,
        InlineId clusterId,
        double minWidthPt = DefaultMinFieldWidthPt,
        double minHeightPt = DefaultFieldHeightPt)
    {
        ArgumentNullException.ThrowIfNull(layout);

        foreach (var page in layout.Pages)
        {
            foreach (var fragment in page.Fragments)
            {
                if (fragment.Kind == LineFragmentKind.NeumeCluster && fragment.InlineId == clusterId)
                {
                    return (page.PageIndex, ComputeFieldRectForFragment(fragment, minWidthPt, minHeightPt));
                }
            }
        }

        return null;
    }

    private static RectPt ComputeFieldRectForFragment(
        LineFragment fragment,
        double minWidthPt,
        double minHeightPt)
    {
        var centerX = (fragment.CoreBoundsPt.Left + fragment.CoreBoundsPt.Right) * 0.5;

        double topPt;
        double widthPt;
        double heightPt;

        if (fragment.LyricsBoundsPt is { } existingLyrics)
        {
            topPt = Math.Max(fragment.CoreBoundsPt.Bottom + 2.0, existingLyrics.Top - 2.0);
            widthPt = Math.Max(minWidthPt, existingLyrics.Width + (DefaultHorizontalPaddingPt * 2.0));
            heightPt = Math.Max(minHeightPt, existingLyrics.Height + 4.0);
        }
        else
        {
            topPt = fragment.CoreBoundsPt.Bottom + DefaultVerticalClearancePt;
            widthPt = Math.Max(minWidthPt, fragment.CoreBoundsPt.Width + (DefaultHorizontalPaddingPt * 2.0));
            heightPt = minHeightPt;
        }

        return new RectPt(centerX - (widthPt * 0.5), topPt, widthPt, heightPt);
    }
}
