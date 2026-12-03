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
}
