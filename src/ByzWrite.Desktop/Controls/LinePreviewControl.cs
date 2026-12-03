using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using SkiaSharp;

namespace ByzWrite.Desktop.Controls;

public interface ILinePreviewPainter
{
    void Paint(SKCanvas canvas, LineLayout line);
}

public sealed class LinePreviewControl : Control
{
    private SingleLineLayoutResult? _layoutResult;
    private ILinePreviewPainter? _painter;
    private double _zoomFactor = 1.0;
    private double _paddingPt = 8.0;

    public event EventHandler<LineHitTestResult?>? HitTested;

    public SingleLineLayoutResult? LayoutResult
    {
        get => _layoutResult;
        set
        {
            _layoutResult = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public ILinePreviewPainter? Painter
    {
        get => _painter;
        set
        {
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
                throw new ArgumentOutOfRangeException(nameof(value), value, "ZoomFactor must be positive.");
            }

            _zoomFactor = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public double PaddingPt
    {
        get => _paddingPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "PaddingPt must be non-negative.");
            }

            _paddingPt = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public LineHitTestResult? LastHitResult { get; private set; }

    public LineHitTestResult? HitTestDip(Point dipPoint, bool snapToNearest = false)
    {
        if (_layoutResult is null)
        {
            LastHitResult = null;
            return null;
        }

        var originOffset = new PointPt(
            _paddingPt - _layoutResult.Line.BoundsPt.Left,
            _paddingPt - _layoutResult.Line.BoundsPt.Top);

        var pointPt = ViewportCoordinateTransform.DipToPointPt(
            dipPoint.X,
            dipPoint.Y,
            _zoomFactor,
            originOffset);

        LastHitResult = LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest);
        return LastHitResult;
    }

    public LineHitTestResult? HitTestPhysicalPixel(double pxX, double pxY, double dpiScale, bool snapToNearest = false)
    {
        if (_layoutResult is null)
        {
            LastHitResult = null;
            return null;
        }

        var originOffset = new PointPt(
            _paddingPt - _layoutResult.Line.BoundsPt.Left,
            _paddingPt - _layoutResult.Line.BoundsPt.Top);

        var pointPt = ViewportCoordinateTransform.PhysicalPixelsToPointPt(
            pxX,
            pxY,
            _zoomFactor,
            96.0 * dpiScale,
            originOffset);

        LastHitResult = LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest);
        return LastHitResult;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        if (_layoutResult is null)
        {
            return new Size(320.0 * scale, 64.0 * scale);
        }

        var widthPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Width + (_paddingPt * 2.0));
        var heightPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Height + (_paddingPt * 2.0));
        return new Size(widthPt * scale, heightPt * scale);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_layoutResult is null || _painter is null)
        {
            return;
        }

        context.Custom(new LinePreviewDrawOp(
            new Rect(Bounds.Size),
            _layoutResult.Line,
            _painter,
            _zoomFactor,
            _paddingPt));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        ArgumentNullException.ThrowIfNull(e);

        var hit = HitTestDip(e.GetPosition(this));
        HitTested?.Invoke(this, hit);
    }

    private sealed class LinePreviewDrawOp(
        Rect bounds,
        LineLayout line,
        ILinePreviewPainter painter,
        double zoomFactor,
        double paddingPt) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;

        public void Dispose()
        {
        }

        public bool Equals(ICustomDrawOperation? other)
            => other is LinePreviewDrawOp op
                && ReferenceEquals(op.Line, Line)
                && ReferenceEquals(op.Painter, Painter)
                && op.ZoomFactor.Equals(ZoomFactor)
                && op.PaddingPt.Equals(PaddingPt)
                && op.Bounds == Bounds;

        private LineLayout Line { get; } = line;

        private ILinePreviewPainter Painter { get; } = painter;

        private double ZoomFactor { get; } = zoomFactor;

        private double PaddingPt { get; } = paddingPt;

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
            canvas.Save();

            var scale = (float)(ViewportCoordinateTransform.DipPerPt * ZoomFactor);
            canvas.Scale(scale);
            canvas.Translate(
                (float)(PaddingPt - Line.BoundsPt.Left),
                (float)(PaddingPt - Line.BoundsPt.Top));

            Painter.Paint(canvas, Line);
            canvas.Restore();
        }
    }
}
