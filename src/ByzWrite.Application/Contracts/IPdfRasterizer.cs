using System.Collections.Immutable;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// Immutable PDF coordinate rectangle in typographic points (<c>1 pt = 1/72 in</c>).
/// PDF coordinates use a bottom-left origin (<see cref="LeftPt"/>, <see cref="BottomPt"/>) to
/// (<see cref="RightPt"/>, <see cref="TopPt"/>).
/// </summary>
public sealed record PdfBoxPt(
    double LeftPt,
    double BottomPt,
    double RightPt,
    double TopPt)
{
    public double WidthPt => Math.Max(0.0, RightPt - LeftPt);

    public double HeightPt => Math.Max(0.0, TopPt - BottomPt);

    public PdfBoxPt Normalized()
    {
        var left = Math.Min(LeftPt, RightPt);
        var right = Math.Max(LeftPt, RightPt);
        var bottom = Math.Min(BottomPt, TopPt);
        var top = Math.Max(BottomPt, TopPt);
        return new PdfBoxPt(left, bottom, right, top);
    }

    public PdfBoxPt Intersect(PdfBoxPt other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var a = Normalized();
        var b = other.Normalized();

        var left = Math.Max(a.LeftPt, b.LeftPt);
        var bottom = Math.Max(a.BottomPt, b.BottomPt);
        var right = Math.Min(a.RightPt, b.RightPt);
        var top = Math.Min(a.TopPt, b.TopPt);

        if (right <= left || top <= bottom)
        {
            return new PdfBoxPt(0.0, 0.0, 0.0, 0.0);
        }

        return new PdfBoxPt(left, bottom, right, top);
    }
}

/// <summary>
/// Immutable page geometry and rotation metadata for a single PDF page.
/// Provides MediaBox, CropBox, and intrinsic <c>/Rotate</c> required by S10.3 coordinate mapping.
/// </summary>
public sealed record PdfPageMetrics(
    int PageIndex,
    PdfBoxPt MediaBoxPt,
    PdfBoxPt CropBoxPt,
    int IntrinsicRotationDegrees,
    double DisplayedWidthPt,
    double DisplayedHeightPt,
    bool HasExplicitCropBox)
{
    public PdfBoxPt EffectiveCropBoxPt
    {
        get
        {
            var media = MediaBoxPt.Normalized();
            var clipped = CropBoxPt.Normalized().Intersect(media);
            return clipped.WidthPt > 0.0 && clipped.HeightPt > 0.0 ? clipped : media;
        }
    }

    public int GetEffectiveRotationDegrees(int viewRotationDegrees = 0)
    {
        if (viewRotationDegrees % 90 != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(viewRotationDegrees),
                viewRotationDegrees,
                "View rotation must be a multiple of 90 degrees.");
        }

        return (((IntrinsicRotationDegrees + viewRotationDegrees) % 360) + 360) % 360;
    }

    public (double WidthPt, double HeightPt) GetViewedSizePt(int viewRotationDegrees = 0)
    {
        var effectiveCrop = EffectiveCropBoxPt;
        var effectiveRot = GetEffectiveRotationDegrees(viewRotationDegrees);
        return effectiveRot is 90 or 270
            ? (effectiveCrop.HeightPt, effectiveCrop.WidthPt)
            : (effectiveCrop.WidthPt, effectiveCrop.HeightPt);
    }

    public (int WidthPx, int HeightPx) GetExpectedPixelSize(int dpi, int viewRotationDegrees = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dpi);

        var (widthPt, heightPt) = GetViewedSizePt(viewRotationDegrees);
        var scale = dpi / 72.0;
        var widthPx = Math.Max(1, (int)Math.Round(widthPt * scale, MidpointRounding.AwayFromZero));
        var heightPx = Math.Max(1, (int)Math.Round(heightPt * scale, MidpointRounding.AwayFromZero));
        return (widthPx, heightPx);
    }
}

/// <summary>
/// Lightweight PDF document metadata returned without rasterizing page bitmaps.
/// </summary>
public sealed record PdfDocumentInfo(
    string FilePath,
    int PageCount,
    ImmutableArray<PdfPageMetrics> Pages);

public sealed record RasterizedPageResult(
    ImmutableArray<byte> PngBytes,
    int PixelWidth,
    int PixelHeight,
    int Dpi,
    int RotationDegrees,
    PdfPageMetrics? PageMetrics = null);

public interface IPdfRasterizer
{
    Task<Result<PdfDocumentInfo, Diagnostic>> InspectDocumentAsync(
        string pdfFilePath,
        string? password = null,
        CancellationToken cancellationToken = default);

    Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
        string pdfFilePath,
        int pageIndex,
        int dpi = 150,
        int rotationDegrees = 0,
        string? password = null,
        CancellationToken cancellationToken = default);
}
