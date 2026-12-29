using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ByzWrite.Application.Contracts;
using ByzWrite.Layout.HitTesting;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Renders a rasterized PDF page at controlled zoom and rotation with interactive rectangular
/// selection overlay whose bounds stay aligned to <see cref="PdfPageMetrics"/> for S10.3 mapping.
/// </summary>
public sealed class PdfPagePreviewControl : SelectablePreviewControlBase
{
    public static readonly StyledProperty<Bitmap?> SourceBitmapProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, Bitmap?>(nameof(SourceBitmap));

    public static readonly StyledProperty<PdfPageMetrics?> PageMetricsProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, PdfPageMetrics?>(nameof(PageMetrics));

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, double>(nameof(ZoomFactor), defaultValue: 1.0);

    public static readonly StyledProperty<int> ViewRotationDegreesProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, int>(nameof(ViewRotationDegrees));

    public static readonly StyledProperty<double> FallbackDisplayWidthDipProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, double>(nameof(FallbackDisplayWidthDip));

    public static readonly StyledProperty<double> FallbackDisplayHeightDipProperty =
        AvaloniaProperty.Register<PdfPagePreviewControl, double>(nameof(FallbackDisplayHeightDip));

    static PdfPagePreviewControl()
    {
        AffectsMeasure<PdfPagePreviewControl>(
            SourceBitmapProperty,
            PageMetricsProperty,
            ZoomFactorProperty,
            ViewRotationDegreesProperty,
            FallbackDisplayWidthDipProperty,
            FallbackDisplayHeightDipProperty);

        AffectsRender<PdfPagePreviewControl>(
            SourceBitmapProperty,
            PageMetricsProperty,
            ZoomFactorProperty,
            ViewRotationDegreesProperty,
            FallbackDisplayWidthDipProperty,
            FallbackDisplayHeightDipProperty);
    }

    public Bitmap? SourceBitmap
    {
        get => GetValue(SourceBitmapProperty);
        set => SetValue(SourceBitmapProperty, value);
    }

    public PdfPageMetrics? PageMetrics
    {
        get => GetValue(PageMetricsProperty);
        set => SetValue(PageMetricsProperty, value);
    }

    public double ZoomFactor
    {
        get => GetValue(ZoomFactorProperty);
        set => SetValue(ZoomFactorProperty, value);
    }

    public int ViewRotationDegrees
    {
        get => GetValue(ViewRotationDegreesProperty);
        set => SetValue(ViewRotationDegreesProperty, value);
    }

    public double FallbackDisplayWidthDip
    {
        get => GetValue(FallbackDisplayWidthDipProperty);
        set => SetValue(FallbackDisplayWidthDipProperty, value);
    }

    public double FallbackDisplayHeightDip
    {
        get => GetValue(FallbackDisplayHeightDipProperty);
        set => SetValue(FallbackDisplayHeightDipProperty, value);
    }

    public Size DisplayedSizeDip
    {
        get
        {
            var effectiveZoom = double.IsFinite(ZoomFactor) && ZoomFactor > 0.0 ? ZoomFactor : 1.0;

            if (PageMetrics is { } metrics)
            {
                var (widthPt, heightPt) = metrics.GetViewedSizePt(ViewRotationDegrees);
                if (widthPt > 0.0 && heightPt > 0.0)
                {
                    var scale = ViewportCoordinateTransform.DipPerPt * effectiveZoom;
                    return new Size(widthPt * scale, heightPt * scale);
                }
            }

            if (FallbackDisplayWidthDip > 0.0 && FallbackDisplayHeightDip > 0.0)
            {
                return new Size(FallbackDisplayWidthDip, FallbackDisplayHeightDip);
            }

            if (SourceBitmap is { } bitmap)
            {
                return new Size(bitmap.PixelSize.Width, bitmap.PixelSize.Height);
            }

            return default;
        }
    }

    public Rect DisplayedPageRectDip => new(default, DisplayedSizeDip);

    public override Rect DisplayedContentRectDip => DisplayedPageRectDip;

    public ViewportMappingContext BuildViewportMappingContext(
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        var rect = DisplayedPageRectDip;
        var effectiveZoom = double.IsFinite(ZoomFactor) && ZoomFactor > 0.0 ? ZoomFactor : 1.0;
        return new ViewportMappingContext(
            new SelectionRectD(rect.X, rect.Y, rect.Width, rect.Height),
            effectiveZoom,
            EffectiveRenderScale,
            roundingPolicy);
    }

    protected override Size MeasureOverride(Size availableSize)
        => DisplayedSizeDip;

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bitmap = SourceBitmap;
        var destRect = DisplayedPageRectDip;
        if (bitmap is not null && destRect.Width > 0.0 && destRect.Height > 0.0)
        {
            var sourceRect = new Rect(0.0, 0.0, bitmap.PixelSize.Width, bitmap.PixelSize.Height);
            context.DrawImage(bitmap, sourceRect, destRect);
        }

        RenderSelectionOverlay(context, destRect);
    }
}
