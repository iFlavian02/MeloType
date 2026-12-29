using ByzWrite.Core.Contracts;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// Explicit rounding strategy used when converting fractional crop bounds into integer pixel coordinates.
/// </summary>
public enum PixelRoundingPolicy
{
    Outward = 0,
    Nearest = 1,
    Inward = 2,
}

/// <summary>
/// Immutable floating-point axis-aligned rectangle used in viewport DIP, page pt, and fractional pixel spaces.
/// </summary>
public sealed record SelectionRectD(
    double X,
    double Y,
    double Width,
    double Height)
{
    public double Left => X;

    public double Top => Y;

    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool IsFinite =>
        double.IsFinite(X) &&
        double.IsFinite(Y) &&
        double.IsFinite(Width) &&
        double.IsFinite(Height);

    public bool IsEmpty => !IsFinite || Width <= 0.0 || Height <= 0.0;

    public SelectionRectD Normalized()
    {
        if (!IsFinite)
        {
            return this;
        }

        var left = Width >= 0.0 ? X : X + Width;
        var top = Height >= 0.0 ? Y : Y + Height;
        return new SelectionRectD(left, top, Math.Abs(Width), Math.Abs(Height));
    }

    public static SelectionRectD FromCorners(double x1, double y1, double x2, double y2)
        => new(
            Math.Min(x1, x2),
            Math.Min(y1, y2),
            Math.Abs(x2 - x1),
            Math.Abs(y2 - y1));
}

/// <summary>
/// Immutable integer crop rectangle in top-left-origin pixel coordinates.
/// </summary>
public sealed record PixelCropRect
{
    public PixelCropRect(int x, int y, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public int X { get; init; }

    public int Y { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public int Left => X;

    public int Top => Y;

    public int Right => X + Width;

    public int Bottom => Y + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;
}

/// <summary>
/// Immutable viewport geometry context describing the displayed content bounds, zoom factor,
/// display render scale (DPI scaling), and pixel rounding policy.
/// </summary>
public sealed record ViewportMappingContext
{
    public const double DipPerPt = 96.0 / 72.0;

    public ViewportMappingContext(
        SelectionRectD contentBoundsDip,
        double zoomFactor = 1.0,
        double renderScale = 1.0,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        ArgumentNullException.ThrowIfNull(contentBoundsDip);

        var normalizedBounds = contentBoundsDip.Normalized();
        if (!normalizedBounds.IsFinite || normalizedBounds.Width <= 0.0 || normalizedBounds.Height <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(contentBoundsDip),
                contentBoundsDip,
                "Content bounds must be finite with positive width and height.");
        }

        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(zoomFactor),
                zoomFactor,
                "Zoom factor must be a finite positive number.");
        }

        if (!double.IsFinite(renderScale) || renderScale <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(renderScale),
                renderScale,
                "Render scale must be a finite positive number.");
        }

        if (!Enum.IsDefined(roundingPolicy))
        {
            throw new ArgumentOutOfRangeException(
                nameof(roundingPolicy),
                roundingPolicy,
                "Unsupported pixel rounding policy.");
        }

        ContentBoundsDip = normalizedBounds;
        ZoomFactor = zoomFactor;
        RenderScale = renderScale;
        RoundingPolicy = roundingPolicy;
    }

    public SelectionRectD ContentBoundsDip { get; init; }

    public double ZoomFactor { get; init; }

    public double RenderScale { get; init; }

    public PixelRoundingPolicy RoundingPolicy { get; init; }

    public static ViewportMappingContext ForPdfPage(
        PdfPageMetrics pageMetrics,
        int viewRotationDegrees = 0,
        double zoomFactor = 1.0,
        double originXDip = 0.0,
        double originYDip = 0.0,
        double renderScale = 1.0,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        ArgumentNullException.ThrowIfNull(pageMetrics);

        var (viewedWidthPt, viewedHeightPt) = pageMetrics.GetViewedSizePt(viewRotationDegrees);
        var scale = DipPerPt * zoomFactor;
        var bounds = new SelectionRectD(
            originXDip,
            originYDip,
            viewedWidthPt * scale,
            viewedHeightPt * scale);

        return new ViewportMappingContext(bounds, zoomFactor, renderScale, roundingPolicy);
    }

    public static ViewportMappingContext ForSourceImage(
        int displayedPixelWidth,
        int displayedPixelHeight,
        double zoomFactor = 1.0,
        double originXDip = 0.0,
        double originYDip = 0.0,
        double renderScale = 1.0,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayedPixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayedPixelHeight);

        var bounds = new SelectionRectD(
            originXDip,
            originYDip,
            displayedPixelWidth * zoomFactor,
            displayedPixelHeight * zoomFactor);

        return new ViewportMappingContext(bounds, zoomFactor, renderScale, roundingPolicy);
    }
}

/// <summary>
/// Projection of a canonical PDF page box onto a specific target rasterization DPI and view rotation.
/// </summary>
public sealed record PdfPixelProjection(
    int TargetDpi,
    int TargetViewRotationDegrees,
    int EffectiveRotationDegrees,
    int TargetPixelWidth,
    int TargetPixelHeight,
    SelectionRectD ViewedPageRectPt,
    SelectionRectD FractionalCropPixels,
    PixelCropRect CropPixels,
    PixelRoundingPolicy RoundingPolicy);

/// <summary>
/// Immutable mapping metadata from a viewport selection on a PDF page to canonical PDF page coordinates
/// and target raster crop pixels.
/// </summary>
public sealed record PdfSelectionMapping(
    int PageIndex,
    PdfPageMetrics PageMetrics,
    int ViewRotationDegrees,
    int EffectiveRotationDegrees,
    double ZoomFactor,
    double ViewportRenderScale,
    SelectionRectD InputViewportRectDip,
    SelectionRectD ClippedViewportRectDip,
    SelectionRectD ViewportContentBoundsDip,
    bool WasClipped,
    SelectionRectD ViewedPageRectPt,
    SelectionRectD IntrinsicDisplayedRectPt,
    SelectionRectD CropBoxLocalRectPt,
    PdfBoxPt PageBoxPt,
    PdfPixelProjection TargetPixels)
{
    public PixelCropRect CropPixels => TargetPixels.CropPixels;

    public int TargetDpi => TargetPixels.TargetDpi;

    public int TargetPixelWidth => TargetPixels.TargetPixelWidth;

    public int TargetPixelHeight => TargetPixels.TargetPixelHeight;

    public PixelRoundingPolicy RoundingPolicy => TargetPixels.RoundingPolicy;

    public TranscriptionRegion ToCropPixelTranscriptionRegion()
        => new(
            TargetPixels.CropPixels.X,
            TargetPixels.CropPixels.Y,
            TargetPixels.CropPixels.Width,
            TargetPixels.CropPixels.Height,
            TargetPixels.EffectiveRotationDegrees);
}

/// <summary>
/// Immutable mapping metadata from a viewport selection on a photo or clipboard image to displayed,
/// EXIF-oriented (canonical upright), and raw stored pixel coordinates.
/// </summary>
public sealed record ImageSelectionMapping(
    int RawPixelWidth,
    int RawPixelHeight,
    int ExifOrientedPixelWidth,
    int ExifOrientedPixelHeight,
    int DisplayedPixelWidth,
    int DisplayedPixelHeight,
    ImageSourceTransform Transform,
    double ZoomFactor,
    double ViewportRenderScale,
    SelectionRectD InputViewportRectDip,
    SelectionRectD ClippedViewportRectDip,
    SelectionRectD ViewportContentBoundsDip,
    bool WasClipped,
    SelectionRectD FractionalDisplayedPixels,
    PixelCropRect DisplayedCropPixels,
    SelectionRectD FractionalExifOrientedPixels,
    PixelCropRect ExifOrientedCropPixels,
    SelectionRectD FractionalRawPixels,
    PixelCropRect RawCropPixels,
    PixelRoundingPolicy RoundingPolicy)
{
    public TranscriptionRegion ToExifOrientedTranscriptionRegion()
        => new(
            ExifOrientedCropPixels.X,
            ExifOrientedCropPixels.Y,
            ExifOrientedCropPixels.Width,
            ExifOrientedCropPixels.Height,
            Transform.ViewRotationDegrees);
}
