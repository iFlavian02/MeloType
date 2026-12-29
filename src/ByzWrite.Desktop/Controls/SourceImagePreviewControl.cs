using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ByzWrite.Application.Contracts;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Renders an EXIF-oriented source photo or clipboard snippet at controlled zoom while keeping
/// the displayed dimensions and transform metadata explicit for S10.3 selection mapping.
/// </summary>
public sealed class SourceImagePreviewControl : SelectablePreviewControlBase
{
    public static readonly StyledProperty<Bitmap?> SourceBitmapProperty =
        AvaloniaProperty.Register<SourceImagePreviewControl, Bitmap?>(nameof(SourceBitmap));

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<SourceImagePreviewControl, double>(nameof(ZoomFactor), defaultValue: 1.0);

    public static readonly StyledProperty<int> DisplayedPixelWidthProperty =
        AvaloniaProperty.Register<SourceImagePreviewControl, int>(nameof(DisplayedPixelWidth));

    public static readonly StyledProperty<int> DisplayedPixelHeightProperty =
        AvaloniaProperty.Register<SourceImagePreviewControl, int>(nameof(DisplayedPixelHeight));

    public static readonly StyledProperty<ImageSourceTransform?> SourceTransformProperty =
        AvaloniaProperty.Register<SourceImagePreviewControl, ImageSourceTransform?>(nameof(SourceTransform));

    static SourceImagePreviewControl()
    {
        AffectsMeasure<SourceImagePreviewControl>(
            SourceBitmapProperty,
            ZoomFactorProperty,
            DisplayedPixelWidthProperty,
            DisplayedPixelHeightProperty);

        AffectsRender<SourceImagePreviewControl>(
            SourceBitmapProperty,
            ZoomFactorProperty,
            DisplayedPixelWidthProperty,
            DisplayedPixelHeightProperty,
            SourceTransformProperty);
    }

    public Bitmap? SourceBitmap
    {
        get => GetValue(SourceBitmapProperty);
        set => SetValue(SourceBitmapProperty, value);
    }

    public double ZoomFactor
    {
        get => GetValue(ZoomFactorProperty);
        set => SetValue(ZoomFactorProperty, value);
    }

    public int DisplayedPixelWidth
    {
        get => GetValue(DisplayedPixelWidthProperty);
        set => SetValue(DisplayedPixelWidthProperty, value);
    }

    public int DisplayedPixelHeight
    {
        get => GetValue(DisplayedPixelHeightProperty);
        set => SetValue(DisplayedPixelHeightProperty, value);
    }

    public ImageSourceTransform? SourceTransform
    {
        get => GetValue(SourceTransformProperty);
        set => SetValue(SourceTransformProperty, value);
    }

    public Size DisplayedSizeDip
    {
        get
        {
            var widthPx = DisplayedPixelWidth > 0
                ? DisplayedPixelWidth
                : SourceBitmap?.PixelSize.Width ?? 0;
            var heightPx = DisplayedPixelHeight > 0
                ? DisplayedPixelHeight
                : SourceBitmap?.PixelSize.Height ?? 0;

            if (widthPx <= 0 || heightPx <= 0)
            {
                return default;
            }

            var effectiveZoom = double.IsFinite(ZoomFactor) && ZoomFactor > 0.0 ? ZoomFactor : 1.0;
            return new Size(widthPx * effectiveZoom, heightPx * effectiveZoom);
        }
    }

    public Rect DisplayedImageRectDip => new(default, DisplayedSizeDip);

    public override Rect DisplayedContentRectDip => DisplayedImageRectDip;

    public ViewportMappingContext BuildViewportMappingContext(
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        var rect = DisplayedImageRectDip;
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
        var destRect = DisplayedImageRectDip;
        if (bitmap is not null && destRect.Width > 0.0 && destRect.Height > 0.0)
        {
            var sourceRect = new Rect(0.0, 0.0, bitmap.PixelSize.Width, bitmap.PixelSize.Height);
            context.DrawImage(bitmap, sourceRect, destRect);
        }

        RenderSelectionOverlay(context, destRect);
    }
}
