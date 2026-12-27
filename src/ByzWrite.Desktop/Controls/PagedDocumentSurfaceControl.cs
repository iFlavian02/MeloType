using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.VisualTree;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using SkiaSharp;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Virtualized Skia-backed document surface rendering only viewport-visible pages plus bounded overscan.
/// Uses a <see cref="PageViewportIndex"/> and a single custom draw operation with zero child controls.
/// </summary>
public sealed class PagedDocumentSurfaceControl : Control
{
    public static readonly DirectProperty<PagedDocumentSurfaceControl, LayoutSnapshot?> LayoutSnapshotProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, LayoutSnapshot?>(
            nameof(LayoutSnapshot),
            o => o.LayoutSnapshot,
            (o, v) => o.LayoutSnapshot = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, IPagedSurfacePainter?> PainterProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, IPagedSurfacePainter?>(
            nameof(Painter),
            o => o.Painter,
            (o, v) => o.Painter = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, double> ZoomFactorProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, double>(
            nameof(ZoomFactor),
            o => o.ZoomFactor,
            (o, v) => o.ZoomFactor = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, double> PageGapPtProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, double>(
            nameof(PageGapPt),
            o => o.PageGapPt,
            (o, v) => o.PageGapPt = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, double> ViewportPaddingPtProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, double>(
            nameof(ViewportPaddingPt),
            o => o.ViewportPaddingPt,
            (o, v) => o.ViewportPaddingPt = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, int> OverscanPagesProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, int>(
            nameof(OverscanPages),
            o => o.OverscanPages,
            (o, v) => o.OverscanPages = v);

    public static readonly DirectProperty<PagedDocumentSurfaceControl, Rect?> ExplicitViewportDipProperty =
        AvaloniaProperty.RegisterDirect<PagedDocumentSurfaceControl, Rect?>(
            nameof(ExplicitViewportDip),
            o => o.ExplicitViewportDip,
            (o, v) => o.ExplicitViewportDip = v);

    private const int MaxOverscanPages = 4;

    private LayoutSnapshot? _layoutSnapshot;
    private IPagedSurfacePainter? _painter;
    private PageViewportIndex _viewportIndex = PageViewportIndex.Empty;
    private ScrollViewer? _hostScrollViewer;
    private double _zoomFactor = 1.0;
    private double _pageGapPt = 16.0;
    private double _viewportPaddingPt = 20.0;
    private int _overscanPages = 1;
    private Rect? _explicitViewportDip;

    public PagedDocumentSurfaceControl()
    {
        ClipToBounds = true;
    }

    public LayoutSnapshot? LayoutSnapshot
    {
        get => _layoutSnapshot;
        set
        {
            if (ReferenceEquals(_layoutSnapshot, value))
            {
                return;
            }

            _layoutSnapshot = value;
            RebuildViewportIndex();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public IPagedSurfacePainter? Painter
    {
        get => _painter;
        set
        {
            if (ReferenceEquals(_painter, value))
            {
                return;
            }

            _painter = value;
            InvalidateVisual();
        }
    }

    public double ZoomFactor
    {
        get => _zoomFactor;
        set
        {
            if (!double.IsFinite(value) || value <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "ZoomFactor must be a finite positive number.");
            }

            if (_zoomFactor.Equals(value))
            {
                return;
            }

            _zoomFactor = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public double PageGapPt
    {
        get => _pageGapPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "PageGapPt must be a finite non-negative number.");
            }

            if (_pageGapPt.Equals(value))
            {
                return;
            }

            _pageGapPt = value;
            RebuildViewportIndex();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public double ViewportPaddingPt
    {
        get => _viewportPaddingPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "ViewportPaddingPt must be a finite non-negative number.");
            }

            if (_viewportPaddingPt.Equals(value))
            {
                return;
            }

            _viewportPaddingPt = value;
            RebuildViewportIndex();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public int OverscanPages
    {
        get => _overscanPages;
        set
        {
            if (value is < 0 or > MaxOverscanPages)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"OverscanPages must be between 0 and {MaxOverscanPages}.");
            }

            if (_overscanPages == value)
            {
                return;
            }

            _overscanPages = value;
            InvalidateVisual();
        }
    }

    public Rect? ExplicitViewportDip
    {
        get => _explicitViewportDip;
        set
        {
            if (_explicitViewportDip == value)
            {
                return;
            }

            _explicitViewportDip = value;
            InvalidateVisual();
        }
    }

    public PageViewportIndex ViewportIndex => _viewportIndex;

    public VisiblePageRange LastVisibleRange { get; private set; } = VisiblePageRange.Empty;

    public ImmutableArray<int> LastPaintedPageIndices { get; private set; } = ImmutableArray<int>.Empty;

    public int LastPaintedPageCount => LastPaintedPageIndices.Length;

    public long RenderPassCount { get; private set; }

    public PagedSurfaceCacheMetrics? CurrentCacheMetrics => _painter?.GetCacheMetrics();

    public PagedHitTestResult? HitTestDip(Point dipPoint, bool snapToNearest = false)
    {
        if (_layoutSnapshot is null)
        {
            return null;
        }

        return _viewportIndex.HitTestDip(
            _layoutSnapshot,
            dipPoint.X,
            dipPoint.Y,
            _zoomFactor,
            ResolveSurfaceWidthDip(),
            snapToNearest);
    }

    public PagedHitTestResult? HitTestPhysicalPixel(
        double pxX,
        double pxY,
        double dpiScale,
        bool snapToNearest = false)
    {
        if (_layoutSnapshot is null)
        {
            return null;
        }

        if (!double.IsFinite(dpiScale) || dpiScale <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(dpiScale), dpiScale, "DPI scale must be a finite positive number.");
        }

        return _viewportIndex.HitTestDip(
            _layoutSnapshot,
            pxX / dpiScale,
            pxY / dpiScale,
            _zoomFactor,
            ResolveSurfaceWidthDip(),
            snapToNearest);
    }

    public Rect? GetPageRectDip(int pageIndex)
    {
        if ((uint)pageIndex >= (uint)_viewportIndex.PageCount)
        {
            return null;
        }

        var rect = _viewportIndex.GetPageRectDip(pageIndex, _zoomFactor, ResolveSurfaceWidthDip());
        return new Rect(rect.X, rect.Y, rect.Width, rect.Height);
    }

    public Point? GetScrollOffsetForPage(int pageIndex)
    {
        if ((uint)pageIndex >= (uint)_viewportIndex.PageCount)
        {
            return null;
        }

        var rect = _viewportIndex.GetPageRectDip(pageIndex, _zoomFactor, ResolveSurfaceWidthDip());
        return new Point(0.0, rect.Top);
    }

    public Result<byte[], Diagnostic> RenderCurrentViewportToPng(double dpi = 96.0)
    {
        if (_layoutSnapshot is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                "Cannot render viewport PNG without an active LayoutSnapshot.");
        }

        if (_painter is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                "Cannot render viewport PNG without an active IPagedSurfacePainter.");
        }

        var viewport = ResolveCurrentViewportDip();
        var viewportDip = new ViewportRectDip(viewport.X, viewport.Y, viewport.Width, viewport.Height);
        return _painter.RenderViewportToPng(
            _layoutSnapshot,
            _viewportIndex,
            viewportDip,
            ResolveSurfaceWidthDip(),
            _zoomFactor,
            dpi,
            _overscanPages);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        DetachScrollViewer();

        _hostScrollViewer = this.FindAncestorOfType<ScrollViewer>();
        if (_hostScrollViewer is not null)
        {
            _hostScrollViewer.ScrollChanged += OnHostScrollChanged;
            _hostScrollViewer.PropertyChanged += OnHostScrollViewerPropertyChanged;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        DetachScrollViewer();
        base.OnDetachedFromVisualTree(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        if (_layoutSnapshot is null || _viewportIndex.PageCount == 0)
        {
            return new Size(320.0 * scale, 240.0 * scale);
        }

        var contentWidthDip = _viewportIndex.GetContentWidthDip(_zoomFactor);
        var totalHeightDip = _viewportIndex.GetTotalHeightDip(_zoomFactor);
        var measuredWidth = double.IsFinite(availableSize.Width)
            ? Math.Max(contentWidthDip, availableSize.Width)
            : contentWidthDip;

        return new Size(measuredWidth, totalHeightDip);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        ArgumentNullException.ThrowIfNull(context);

        RenderPassCount++;

        if (_layoutSnapshot is null || _viewportIndex.PageCount == 0)
        {
            LastVisibleRange = VisiblePageRange.Empty;
            LastPaintedPageIndices = ImmutableArray<int>.Empty;
            return;
        }

        var viewport = ResolveCurrentViewportDip();
        var surfaceWidthDip = ResolveSurfaceWidthDip();
        var range = _viewportIndex.GetVisiblePageRange(viewport.Top, viewport.Bottom, _zoomFactor, _overscanPages);

        LastVisibleRange = range;
        LastPaintedPageIndices = range.ToRenderIndices();

        if (range.IsEmpty)
        {
            return;
        }

        var slices = ImmutableArray.CreateBuilder<PageDrawSlice>(range.RenderCount);
        for (var i = 0; i < LastPaintedPageIndices.Length; i++)
        {
            var pageIndex = LastPaintedPageIndices[i];
            if ((uint)pageIndex >= (uint)_layoutSnapshot.Pages.Length)
            {
                continue;
            }

            var page = _layoutSnapshot.Pages[pageIndex];
            var pageRectDip = _viewportIndex.GetPageRectDip(pageIndex, _zoomFactor, surfaceWidthDip);
            slices.Add(new PageDrawSlice(page, pageRectDip));
        }

        var sliceArray = slices.ToImmutable();
        if (_painter is null || sliceArray.IsEmpty)
        {
            return;
        }

        for (var i = 0; i < sliceArray.Length; i++)
        {
            _painter.PreparePage(_layoutSnapshot, sliceArray[i].Page);
        }

        context.Custom(new PagedSurfaceDrawOp(
            new Rect(Bounds.Size),
            _layoutSnapshot,
            sliceArray,
            _painter,
            _zoomFactor));
    }

    private void RebuildViewportIndex()
    {
        var options = new PageViewportLayoutOptions(_pageGapPt, _viewportPaddingPt);
        _viewportIndex = _layoutSnapshot is null
            ? PageViewportIndex.Empty
            : PageViewportIndex.Build(_layoutSnapshot, options);
    }

    private void DetachScrollViewer()
    {
        if (_hostScrollViewer is null)
        {
            return;
        }

        _hostScrollViewer.ScrollChanged -= OnHostScrollChanged;
        _hostScrollViewer.PropertyChanged -= OnHostScrollViewerPropertyChanged;
        _hostScrollViewer = null;
    }

    private void OnHostScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        InvalidateVisual();
    }

    private void OnHostScrollViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.OffsetProperty || e.Property == ScrollViewer.ViewportProperty)
        {
            InvalidateVisual();
        }
    }

    private double ResolveSurfaceWidthDip()
    {
        if (Bounds.Width > 0.0)
        {
            return Bounds.Width;
        }

        if (DesiredSize.Width > 0.0)
        {
            return DesiredSize.Width;
        }

        return _viewportIndex.GetContentWidthDip(_zoomFactor);
    }

    private Rect ResolveCurrentViewportDip()
    {
        if (_explicitViewportDip is { } explicitViewport)
        {
            return explicitViewport;
        }

        if (_hostScrollViewer is { } scrollViewer &&
            scrollViewer.Viewport.Width > 0.0 &&
            scrollViewer.Viewport.Height > 0.0)
        {
            var topLeft = scrollViewer.TranslatePoint(new Point(0.0, 0.0), this);
            if (topLeft is { } mapped)
            {
                return new Rect(mapped.X, mapped.Y, scrollViewer.Viewport.Width, scrollViewer.Viewport.Height);
            }

            return new Rect(
                scrollViewer.Offset.X,
                scrollViewer.Offset.Y,
                scrollViewer.Viewport.Width,
                scrollViewer.Viewport.Height);
        }

        return new Rect(0.0, 0.0, Bounds.Width, Bounds.Height);
    }

    internal sealed record PageDrawSlice(PageLayout Page, ViewportRectDip PageRectDip);

    internal sealed class PagedSurfaceDrawOp(
        Rect bounds,
        LayoutSnapshot snapshot,
        ImmutableArray<PageDrawSlice> slices,
        IPagedSurfacePainter painter,
        double zoomFactor) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;

        private LayoutSnapshot Snapshot { get; } = snapshot;

        private ImmutableArray<PageDrawSlice> Slices { get; } = slices;

        private IPagedSurfacePainter Painter { get; } = painter;

        private double ZoomFactor { get; } = zoomFactor;

        public void Dispose()
        {
        }

        public bool Equals(ICustomDrawOperation? other)
            => other is PagedSurfaceDrawOp op
                && ReferenceEquals(op.Snapshot, Snapshot)
                && ReferenceEquals(op.Painter, Painter)
                && op.ZoomFactor.Equals(ZoomFactor)
                && op.Bounds == Bounds
                && SlicesEqual(op.Slices, Slices);

        public bool HitTest(Point p) => Bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null)
            {
                return;
            }

            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;
            var ptScale = (float)(ViewportCoordinateTransform.DipPerPt * ZoomFactor);

            using var shadowSoftPaint = new SKPaint
            {
                Color = SKColors.White,
                IsAntialias = true,
                ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 10f, 14f, 14f, new SKColor(0, 0, 0, 15)),
            };
            using var shadowCrispPaint = new SKPaint
            {
                Color = SKColors.White,
                IsAntialias = true,
                ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 2f, 4f, 4f, new SKColor(0, 0, 0, 15)),
            };

            for (var i = 0; i < Slices.Length; i++)
            {
                var slice = Slices[i];
                var shadowRect = SKRect.Create(
                    (float)slice.PageRectDip.X,
                    (float)slice.PageRectDip.Y,
                    (float)slice.PageRectDip.Width,
                    (float)slice.PageRectDip.Height);
                canvas.DrawRect(shadowRect, shadowSoftPaint);
                canvas.DrawRect(shadowRect, shadowCrispPaint);

                canvas.Save();
                canvas.Translate((float)slice.PageRectDip.X, (float)slice.PageRectDip.Y);
                canvas.Scale(ptScale);
                Painter.PaintPage(canvas, Snapshot, slice.Page);
                canvas.Restore();
            }
        }

        private static bool SlicesEqual(ImmutableArray<PageDrawSlice> left, ImmutableArray<PageDrawSlice> right)
        {
            if (left.Length != right.Length)
            {
                return false;
            }

            for (var i = 0; i < left.Length; i++)
            {
                if (left[i].Page.PageIndex != right[i].Page.PageIndex ||
                    left[i].PageRectDip != right[i].PageRectDip)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
