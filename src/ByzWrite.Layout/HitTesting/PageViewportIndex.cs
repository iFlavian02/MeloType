using System.Collections.Immutable;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.HitTesting;

/// <summary>
/// Configuration controlling vertical spacing and outer padding of paged document viewports.
/// </summary>
public sealed record PageViewportLayoutOptions
{
    public PageViewportLayoutOptions(double pageGapPt = 16.0, double viewportPaddingPt = 20.0)
    {
        if (!double.IsFinite(pageGapPt) || pageGapPt < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageGapPt), pageGapPt, "Page gap must be a finite non-negative number.");
        }

        if (!double.IsFinite(viewportPaddingPt) || viewportPaddingPt < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(viewportPaddingPt), viewportPaddingPt, "Viewport padding must be a finite non-negative number.");
        }

        PageGapPt = pageGapPt;
        ViewportPaddingPt = viewportPaddingPt;
    }

    public double PageGapPt { get; init; }

    public double ViewportPaddingPt { get; init; }
}

/// <summary>
/// 2D point expressed in Avalonia device-independent pixels (<c>1 DIP = 1/96 in</c>).
/// </summary>
public readonly record struct ViewportPointDip(double X, double Y);

/// <summary>
/// Axis-aligned rectangle expressed in Avalonia device-independent pixels (<c>1 DIP = 1/96 in</c>).
/// </summary>
public readonly record struct ViewportRectDip(double X, double Y, double Width, double Height)
{
    public double Left => X;

    public double Top => Y;

    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool Contains(ViewportPointDip point)
        => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;

    public bool Intersects(ViewportRectDip other)
        => Left < other.Right && Right > other.Left && Top < other.Bottom && Bottom > other.Top;
}

/// <summary>
/// Immutable vertical placement record for a single page inside a scrolled viewport stack.
/// </summary>
public sealed record PageViewportSlot(
    int PageIndex,
    double TopPt,
    SizePt SizePt)
{
    public double BottomPt => TopPt + SizePt.Height;
}

/// <summary>
/// Contiguous inclusive ranges of visible pages and overscanned render pages.
/// </summary>
public sealed record VisiblePageRange(
    int FirstVisiblePageIndex,
    int LastVisiblePageIndex,
    int FirstRenderPageIndex,
    int LastRenderPageIndex)
{
    public static VisiblePageRange Empty { get; } = new(-1, -1, -1, -1);

    public bool IsEmpty => FirstRenderPageIndex < 0 || LastRenderPageIndex < FirstRenderPageIndex;

    public int VisibleCount => FirstVisiblePageIndex < 0 || LastVisiblePageIndex < FirstVisiblePageIndex
        ? 0
        : (LastVisiblePageIndex - FirstVisiblePageIndex) + 1;

    public int RenderCount => IsEmpty
        ? 0
        : (LastRenderPageIndex - FirstRenderPageIndex) + 1;

    public ImmutableArray<int> ToRenderIndices()
    {
        if (IsEmpty)
        {
            return ImmutableArray<int>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<int>(RenderCount);
        for (var i = FirstRenderPageIndex; i <= LastRenderPageIndex; i++)
        {
            builder.Add(i);
        }

        return builder.MoveToImmutable();
    }
}

/// <summary>
/// Resolved page index and page-local typographic point for a viewport coordinate.
/// </summary>
public sealed record PagePointHit(
    int PageIndex,
    PointPt PagePointPt,
    bool IsInsidePageBounds);

/// <summary>
/// Result of hit-testing a viewport DIP coordinate against a paginated <see cref="LayoutSnapshot"/>.
/// </summary>
public sealed record PagedHitTestResult(
    int PageIndex,
    PointPt PagePointPt,
    LineHitTestResult LineHit);

/// <summary>
/// Pure immutable spatial index mapping paginated <see cref="PageLayout"/> geometry in points (<c>pt</c>)
/// to scrolled viewport coordinates in DIPs with <c>O(log N)</c> visible-range lookup.
/// </summary>
public sealed class PageViewportIndex
{
    public PageViewportIndex(
        ImmutableArray<PageViewportSlot> slots,
        double maxPageWidthPt,
        double totalHeightPt,
        PageViewportLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        Slots = slots.IsDefault ? ImmutableArray<PageViewportSlot>.Empty : slots;
        MaxPageWidthPt = maxPageWidthPt;
        TotalHeightPt = totalHeightPt;
        Options = options;
    }

    public static PageViewportIndex Empty { get; } = new(
        ImmutableArray<PageViewportSlot>.Empty,
        0.0,
        0.0,
        new PageViewportLayoutOptions());

    public ImmutableArray<PageViewportSlot> Slots { get; }

    public int PageCount => Slots.Length;

    public double MaxPageWidthPt { get; }

    public double TotalHeightPt { get; }

    public PageViewportLayoutOptions Options { get; }

    public static PageViewportIndex Build(
        LayoutSnapshot snapshot,
        PageViewportLayoutOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return Build(snapshot.Pages, options);
    }

    public static PageViewportIndex Build(
        ImmutableArray<PageLayout> pages,
        PageViewportLayoutOptions? options = null)
    {
        var effectiveOptions = options ?? new PageViewportLayoutOptions();
        if (pages.IsDefaultOrEmpty)
        {
            return new PageViewportIndex(
                ImmutableArray<PageViewportSlot>.Empty,
                0.0,
                effectiveOptions.ViewportPaddingPt * 2.0,
                effectiveOptions);
        }

        var slots = ImmutableArray.CreateBuilder<PageViewportSlot>(pages.Length);
        var cursorY = effectiveOptions.ViewportPaddingPt;
        var maxWidthPt = 0.0;

        for (var i = 0; i < pages.Length; i++)
        {
            var sizePt = pages[i].SizePt;
            if (sizePt.Width > maxWidthPt)
            {
                maxWidthPt = sizePt.Width;
            }

            slots.Add(new PageViewportSlot(i, cursorY, sizePt));
            cursorY += sizePt.Height;
            if (i + 1 < pages.Length)
            {
                cursorY += effectiveOptions.PageGapPt;
            }
        }

        var totalHeightPt = cursorY + effectiveOptions.ViewportPaddingPt;
        return new PageViewportIndex(slots.MoveToImmutable(), maxWidthPt, totalHeightPt, effectiveOptions);
    }

    public double GetContentWidthDip(double zoomFactor = 1.0)
    {
        ValidatePositiveZoom(zoomFactor);
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        return (MaxPageWidthPt + (Options.ViewportPaddingPt * 2.0)) * scale;
    }

    public double GetTotalHeightDip(double zoomFactor = 1.0)
    {
        ValidatePositiveZoom(zoomFactor);
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        return TotalHeightPt * scale;
    }

    public ViewportRectDip GetPageRectDip(int pageIndex, double zoomFactor, double surfaceWidthDip)
    {
        ValidatePositiveZoom(zoomFactor);
        if ((uint)pageIndex >= (uint)Slots.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex), pageIndex, $"Page index must be between 0 and {Math.Max(0, Slots.Length - 1)}.");
        }

        var slot = Slots[pageIndex];
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        var widthDip = slot.SizePt.Width * scale;
        var heightDip = slot.SizePt.Height * scale;
        var minLeftDip = Options.ViewportPaddingPt * scale;
        var safeSurfaceWidth = double.IsFinite(surfaceWidthDip) ? surfaceWidthDip : 0.0;
        var leftDip = Math.Max(minLeftDip, (safeSurfaceWidth - widthDip) * 0.5);
        var topDip = slot.TopPt * scale;

        return new ViewportRectDip(leftDip, topDip, widthDip, heightDip);
    }

    public VisiblePageRange GetVisiblePageRange(
        double viewportTopDip,
        double viewportBottomDip,
        double zoomFactor = 1.0,
        int overscanPages = 1)
    {
        ValidatePositiveZoom(zoomFactor);
        if (overscanPages < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(overscanPages), overscanPages, "Overscan page count must be non-negative.");
        }

        if (Slots.IsEmpty || !double.IsFinite(viewportTopDip) || !double.IsFinite(viewportBottomDip))
        {
            return VisiblePageRange.Empty;
        }

        var topDip = Math.Min(viewportTopDip, viewportBottomDip);
        var bottomDip = Math.Max(viewportTopDip, viewportBottomDip);
        if (bottomDip <= topDip)
        {
            return VisiblePageRange.Empty;
        }

        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        var topPt = topDip / scale;
        var bottomPt = bottomDip / scale;

        if (bottomPt <= 0.0 || topPt >= TotalHeightPt)
        {
            return VisiblePageRange.Empty;
        }

        var firstVisible = FindFirstIndexWithBottomGreaterThan(topPt);
        var lastVisible = FindLastIndexWithTopLessThan(bottomPt);

        if (firstVisible >= Slots.Length || lastVisible < 0 || firstVisible > lastVisible)
        {
            // Viewport sits entirely inside outer padding or an inter-page gap within [0, TotalHeightPt].
            var midPt = (topPt + bottomPt) * 0.5;
            var nearest = FindNearestPageIndexPt(midPt);
            var clampedStart = Math.Max(0, nearest - overscanPages);
            var clampedEnd = Math.Min(Slots.Length - 1, nearest + overscanPages);
            return new VisiblePageRange(nearest, nearest, clampedStart, clampedEnd);
        }

        var renderStart = Math.Max(0, firstVisible - overscanPages);
        var renderEnd = Math.Min(Slots.Length - 1, lastVisible + overscanPages);
        return new VisiblePageRange(firstVisible, lastVisible, renderStart, renderEnd);
    }

    public int? FindPageAtYDip(double dipY, double zoomFactor = 1.0, bool snapToNearest = false)
    {
        ValidatePositiveZoom(zoomFactor);
        if (Slots.IsEmpty || !double.IsFinite(dipY))
        {
            return null;
        }

        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        var yPt = dipY / scale;

        var candidate = FindLastIndexWithTopLessThanOrEqual(yPt);
        if (candidate >= 0 && yPt <= Slots[candidate].BottomPt)
        {
            return candidate;
        }

        return snapToNearest ? FindNearestPageIndexPt(yPt) : null;
    }

    public PagePointHit? DipToPagePointPt(
        double dipX,
        double dipY,
        double zoomFactor,
        double surfaceWidthDip,
        bool snapToNearestPage = false)
    {
        ValidatePositiveZoom(zoomFactor);
        if (Slots.IsEmpty || !double.IsFinite(dipX) || !double.IsFinite(dipY))
        {
            return null;
        }

        var pageIndex = FindPageAtYDip(dipY, zoomFactor, snapToNearestPage);
        if (pageIndex is not { } idx)
        {
            return null;
        }

        var pageRectDip = GetPageRectDip(idx, zoomFactor, surfaceWidthDip);
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        var pagePtX = (dipX - pageRectDip.Left) / scale;
        var pagePtY = (dipY - pageRectDip.Top) / scale;
        var sizePt = Slots[idx].SizePt;
        var isInside = pagePtX >= 0.0 && pagePtX <= sizePt.Width && pagePtY >= 0.0 && pagePtY <= sizePt.Height;

        return new PagePointHit(idx, new PointPt(pagePtX, pagePtY), isInside);
    }

    public ViewportPointDip PagePointPtToDip(
        int pageIndex,
        PointPt pagePointPt,
        double zoomFactor,
        double surfaceWidthDip)
    {
        var pageRectDip = GetPageRectDip(pageIndex, zoomFactor, surfaceWidthDip);
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        return new ViewportPointDip(
            pageRectDip.Left + (pagePointPt.X * scale),
            pageRectDip.Top + (pagePointPt.Y * scale));
    }

    public ViewportRectDip PageRectPtToDip(
        int pageIndex,
        RectPt pageRectPt,
        double zoomFactor,
        double surfaceWidthDip)
    {
        var pageRectDip = GetPageRectDip(pageIndex, zoomFactor, surfaceWidthDip);
        var scale = ViewportCoordinateTransform.DipPerPt * zoomFactor;
        return new ViewportRectDip(
            pageRectDip.Left + (pageRectPt.X * scale),
            pageRectDip.Top + (pageRectPt.Y * scale),
            pageRectPt.Width * scale,
            pageRectPt.Height * scale);
    }

    public PagedHitTestResult? HitTestDip(
        LayoutSnapshot snapshot,
        double dipX,
        double dipY,
        double zoomFactor,
        double surfaceWidthDip,
        bool snapToNearest = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var pageHit = DipToPagePointPt(dipX, dipY, zoomFactor, surfaceWidthDip, snapToNearest);
        if (pageHit is null || (uint)pageHit.PageIndex >= (uint)snapshot.Pages.Length)
        {
            return null;
        }

        if (!snapToNearest && !pageHit.IsInsidePageBounds)
        {
            return null;
        }

        var page = snapshot.Pages[pageHit.PageIndex];
        var lineHit = LineHitTester.HitTest(page, pageHit.PagePointPt, snapToNearest);
        return lineHit is null
            ? null
            : new PagedHitTestResult(pageHit.PageIndex, pageHit.PagePointPt, lineHit);
    }

    private int FindFirstIndexWithBottomGreaterThan(double yPt)
    {
        var low = 0;
        var high = Slots.Length;
        while (low < high)
        {
            var mid = low + ((high - low) / 2);
            if (Slots[mid].BottomPt <= yPt)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private int FindLastIndexWithTopLessThan(double yPt)
    {
        var low = 0;
        var high = Slots.Length - 1;
        var result = -1;
        while (low <= high)
        {
            var mid = low + ((high - low) / 2);
            if (Slots[mid].TopPt < yPt)
            {
                result = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return result;
    }

    private int FindLastIndexWithTopLessThanOrEqual(double yPt)
    {
        var low = 0;
        var high = Slots.Length - 1;
        var result = -1;
        while (low <= high)
        {
            var mid = low + ((high - low) / 2);
            if (Slots[mid].TopPt <= yPt)
            {
                result = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return result;
    }

    private int FindNearestPageIndexPt(double yPt)
    {
        var upper = FindFirstIndexWithBottomGreaterThan(yPt);
        if (upper <= 0)
        {
            return 0;
        }

        if (upper >= Slots.Length)
        {
            return Slots.Length - 1;
        }

        var prev = Slots[upper - 1];
        var next = Slots[upper];
        var distPrev = Math.Abs(yPt - prev.BottomPt);
        var distNext = Math.Abs(next.TopPt - yPt);
        return distPrev <= distNext ? upper - 1 : upper;
    }

    private static void ValidatePositiveZoom(double zoomFactor)
    {
        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoomFactor), zoomFactor, "Zoom factor must be a finite positive number.");
        }
    }
}
