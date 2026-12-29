using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.HitTesting;

/// <summary>
/// Deterministic conversions between typographic points (<c>1 pt = 1/72 in</c>),
/// Avalonia device-independent pixels (<c>1 DIP = 1/96 in</c>), and physical pixels.
/// </summary>
public static class ViewportCoordinateTransform
{
    public const double DipPerPt = 96.0 / 72.0;

    public static PointPt PointPtToDip(
        PointPt pointPt,
        double zoomFactor = 1.0,
        PointPt paddingOffsetPt = default)
    {
        ValidatePositiveZoom(zoomFactor);
        var scale = DipPerPt * zoomFactor;
        return new PointPt(
            (pointPt.X + paddingOffsetPt.X) * scale,
            (pointPt.Y + paddingOffsetPt.Y) * scale);
    }

    public static PointPt DipToPointPt(
        double dipX,
        double dipY,
        double zoomFactor = 1.0,
        PointPt paddingOffsetPt = default)
    {
        ValidatePositiveZoom(zoomFactor);
        var scale = DipPerPt * zoomFactor;
        return new PointPt(
            (dipX / scale) - paddingOffsetPt.X,
            (dipY / scale) - paddingOffsetPt.Y);
    }

    public static PointPt PointPtToPhysicalPixels(
        PointPt pointPt,
        double zoomFactor = 1.0,
        double dpi = 96.0,
        PointPt paddingOffsetPt = default)
    {
        ValidatePositiveZoom(zoomFactor);
        ValidatePositiveDpi(dpi);
        var scale = (dpi / 72.0) * zoomFactor;
        return new PointPt(
            (pointPt.X + paddingOffsetPt.X) * scale,
            (pointPt.Y + paddingOffsetPt.Y) * scale);
    }

    public static PointPt PhysicalPixelsToPointPt(
        double pxX,
        double pxY,
        double zoomFactor = 1.0,
        double dpi = 96.0,
        PointPt paddingOffsetPt = default)
    {
        ValidatePositiveZoom(zoomFactor);
        ValidatePositiveDpi(dpi);
        var scale = (dpi / 72.0) * zoomFactor;
        return new PointPt(
            (pxX / scale) - paddingOffsetPt.X,
            (pxY / scale) - paddingOffsetPt.Y);
    }

    public static PointPt DipToPhysicalPixels(
        double dipX,
        double dipY,
        double renderScale = 1.0)
    {
        ValidatePositiveRenderScale(renderScale);
        return new PointPt(dipX * renderScale, dipY * renderScale);
    }

    public static ViewportPointDip PhysicalPixelsToDip(
        double pxX,
        double pxY,
        double renderScale = 1.0)
    {
        ValidatePositiveRenderScale(renderScale);
        return new ViewportPointDip(pxX / renderScale, pxY / renderScale);
    }

    public static ViewportRectDip PhysicalRectToViewportRectDip(
        double pxX,
        double pxY,
        double pxWidth,
        double pxHeight,
        double renderScale = 1.0)
    {
        ValidatePositiveRenderScale(renderScale);
        var left = pxWidth >= 0.0 ? pxX : pxX + pxWidth;
        var top = pxHeight >= 0.0 ? pxY : pxY + pxHeight;
        var width = Math.Abs(pxWidth);
        var height = Math.Abs(pxHeight);
        return new ViewportRectDip(
            left / renderScale,
            top / renderScale,
            width / renderScale,
            height / renderScale);
    }

    public static RectPt ViewportRectDipToPageRectPt(
        ViewportRectDip viewportRectDip,
        ViewportPointDip contentOriginDip = default,
        double zoomFactor = 1.0)
    {
        ValidatePositiveZoom(zoomFactor);
        var normalized = NormalizeRect(viewportRectDip);
        var scale = DipPerPt * zoomFactor;
        return new RectPt(
            (normalized.X - contentOriginDip.X) / scale,
            (normalized.Y - contentOriginDip.Y) / scale,
            normalized.Width / scale,
            normalized.Height / scale);
    }

    public static ViewportRectDip PageRectPtToViewportRectDip(
        RectPt pageRectPt,
        ViewportPointDip contentOriginDip = default,
        double zoomFactor = 1.0)
    {
        ValidatePositiveZoom(zoomFactor);
        var left = pageRectPt.Width >= 0.0 ? pageRectPt.X : pageRectPt.X + pageRectPt.Width;
        var top = pageRectPt.Height >= 0.0 ? pageRectPt.Y : pageRectPt.Y + pageRectPt.Height;
        var width = Math.Abs(pageRectPt.Width);
        var height = Math.Abs(pageRectPt.Height);
        var scale = DipPerPt * zoomFactor;
        return new ViewportRectDip(
            contentOriginDip.X + (left * scale),
            contentOriginDip.Y + (top * scale),
            width * scale,
            height * scale);
    }

    public static ViewportRectDip NormalizeAndClipRect(
        ViewportRectDip rect,
        ViewportRectDip bounds,
        out bool wasClipped)
    {
        const double clipEpsilon = 1e-9;

        var normRect = NormalizeRect(rect);
        var normBounds = NormalizeRect(bounds);

        if (!double.IsFinite(normRect.X) || !double.IsFinite(normRect.Y) ||
            !double.IsFinite(normRect.Width) || !double.IsFinite(normRect.Height) ||
            !double.IsFinite(normBounds.X) || !double.IsFinite(normBounds.Y) ||
            !double.IsFinite(normBounds.Width) || !double.IsFinite(normBounds.Height))
        {
            wasClipped = false;
            return new ViewportRectDip(0.0, 0.0, 0.0, 0.0);
        }

        var left = Math.Max(normRect.Left, normBounds.Left);
        var top = Math.Max(normRect.Top, normBounds.Top);
        var right = Math.Min(normRect.Right, normBounds.Right);
        var bottom = Math.Min(normRect.Bottom, normBounds.Bottom);

        if (right <= left || bottom <= top)
        {
            wasClipped = normRect.Width > 0.0 && normRect.Height > 0.0;
            return new ViewportRectDip(0.0, 0.0, 0.0, 0.0);
        }

        var clipped = new ViewportRectDip(left, top, right - left, bottom - top);
        wasClipped =
            Math.Abs(clipped.X - normRect.X) > clipEpsilon ||
            Math.Abs(clipped.Y - normRect.Y) > clipEpsilon ||
            Math.Abs(clipped.Width - normRect.Width) > clipEpsilon ||
            Math.Abs(clipped.Height - normRect.Height) > clipEpsilon;

        return clipped;
    }

    private static ViewportRectDip NormalizeRect(ViewportRectDip rect)
    {
        var left = rect.Width >= 0.0 ? rect.X : rect.X + rect.Width;
        var top = rect.Height >= 0.0 ? rect.Y : rect.Y + rect.Height;
        return new ViewportRectDip(left, top, Math.Abs(rect.Width), Math.Abs(rect.Height));
    }

    private static void ValidatePositiveZoom(double zoomFactor)
    {
        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoomFactor), zoomFactor, "Zoom factor must be a finite positive number.");
        }
    }

    private static void ValidatePositiveDpi(double dpi)
    {
        if (!double.IsFinite(dpi) || dpi <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(dpi), dpi, "DPI must be a finite positive number.");
        }
    }

    private static void ValidatePositiveRenderScale(double renderScale)
    {
        if (!double.IsFinite(renderScale) || renderScale <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderScale), renderScale, "Render scale must be a finite positive number.");
        }
    }
}
