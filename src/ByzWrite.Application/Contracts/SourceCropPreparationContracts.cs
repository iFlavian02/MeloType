using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// Color handling policy for prepared recognition crops.
/// Full color is explicitly preserved until evaluation evidence establishes impact on red Byzantine signs.
/// </summary>
public enum CropColorPolicy
{
    PreserveColor = 0,
}

/// <summary>
/// Immutable 2D coordinate normalized to the unit square <c>[0, 1] x [0, 1]</c> of a source crop rectangle.
/// </summary>
public sealed record NormalizedPointD(double X, double Y)
{
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);

    public bool IsInUnitSquare => IsFinite && X >= 0.0 && X <= 1.0 && Y >= 0.0 && Y <= 1.0;
}

/// <summary>
/// Immutable clockwise source quadrilateral in normalized crop coordinates (<c>[0, 1]^2</c>)
/// used for optional projective keystone/perspective rectification.
/// </summary>
public sealed record PerspectiveQuad(
    NormalizedPointD TopLeft,
    NormalizedPointD TopRight,
    NormalizedPointD BottomRight,
    NormalizedPointD BottomLeft)
{
    private const double IdentityTolerance = 1e-6;
    private const double MinEdgeLength = 0.01;
    private const double MinConvexCrossProduct = 1e-4;

    public static PerspectiveQuad Identity { get; } = new(
        new NormalizedPointD(0.0, 0.0),
        new NormalizedPointD(1.0, 0.0),
        new NormalizedPointD(1.0, 1.0),
        new NormalizedPointD(0.0, 1.0));

    public bool IsIdentity =>
        IsClose(TopLeft, 0.0, 0.0) &&
        IsClose(TopRight, 1.0, 0.0) &&
        IsClose(BottomRight, 1.0, 1.0) &&
        IsClose(BottomLeft, 0.0, 1.0);

    public static PerspectiveQuad CreateTrapezoidInset(
        double topInsetRatio,
        double bottomInsetRatio = 0.0,
        double topY = 0.0,
        double bottomY = 1.0)
        => new(
            new NormalizedPointD(topInsetRatio, topY),
            new NormalizedPointD(1.0 - topInsetRatio, topY),
            new NormalizedPointD(1.0 - bottomInsetRatio, bottomY),
            new NormalizedPointD(bottomInsetRatio, bottomY));

    public Result<PerspectiveQuad, Diagnostic> Validate()
    {
        if (TopLeft is null || TopRight is null || BottomRight is null || BottomLeft is null)
        {
            return Result.Fail<PerspectiveQuad>(
                DiagnosticCodes.CropInvalidPerspective,
                "All four perspective quad corners are required.");
        }

        NormalizedPointD[] corners = [TopLeft, TopRight, BottomRight, BottomLeft];
        for (var i = 0; i < corners.Length; i++)
        {
            if (!corners[i].IsFinite)
            {
                return Result.Fail<PerspectiveQuad>(
                    DiagnosticCodes.CropInvalidPerspective,
                    "Perspective quad coordinates must be finite numbers.");
            }

            if (!corners[i].IsInUnitSquare)
            {
                return Result.Fail<PerspectiveQuad>(
                    DiagnosticCodes.CropInvalidPerspective,
                    "Perspective quad corners must lie within normalized range [0, 1].");
            }
        }

        for (var i = 0; i < corners.Length; i++)
        {
            var a = corners[i];
            var b = corners[(i + 1) % corners.Length];
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length < MinEdgeLength)
            {
                return Result.Fail<PerspectiveQuad>(
                    DiagnosticCodes.CropInvalidPerspective,
                    "Perspective quad edges must be at least 1% of crop dimensions.");
            }
        }

        // In top-left-origin screen coordinates (+X right, +Y down), a clockwise convex quad
        // has strictly positive 2D cross product e_k x e_{k+1} at every corner.
        for (var i = 0; i < corners.Length; i++)
        {
            var prev = corners[i];
            var curr = corners[(i + 1) % corners.Length];
            var next = corners[(i + 2) % corners.Length];

            var e1x = curr.X - prev.X;
            var e1y = curr.Y - prev.Y;
            var e2x = next.X - curr.X;
            var e2y = next.Y - curr.Y;
            var cross = (e1x * e2y) - (e1y * e2x);

            if (cross <= MinConvexCrossProduct)
            {
                return Result.Fail<PerspectiveQuad>(
                    DiagnosticCodes.CropInvalidPerspective,
                    "Perspective quad must be strictly convex and ordered clockwise (top-left, top-right, bottom-right, bottom-left).");
            }
        }

        return Result.Ok(this);
    }

    private static bool IsClose(NormalizedPointD? point, double expectedX, double expectedY)
        => point is not null &&
           Math.Abs(point.X - expectedX) <= IdentityTolerance &&
           Math.Abs(point.Y - expectedY) <= IdentityTolerance;
}

/// <summary>
/// Immutable parameters controlling resolution, deskew, optional perspective correction,
/// pixel rounding, and color policy for reproducible crop preparation.
/// </summary>
public sealed record CropCorrectionParameters(
    int TargetPdfDpi = CropCorrectionParameters.DefaultPdfTargetDpi,
    int? MaxOutputEdgePixels = CropCorrectionParameters.DefaultMaxOutputEdgePixels,
    double DeskewAngleDegrees = 0.0,
    PerspectiveQuad? PerspectiveQuad = null,
    CropColorPolicy ColorPolicy = CropColorPolicy.PreserveColor,
    PixelRoundingPolicy RoundingPolicy = PixelRoundingPolicy.Outward)
{
    public const double MinDeskewAngleDegrees = -45.0;
    public const double MaxDeskewAngleDegrees = 45.0;
    public const int MinPdfTargetDpi = 18;
    public const int MaxPdfTargetDpi = 1200;
    public const int DefaultPdfTargetDpi = 300;
    public const int DefaultMaxOutputEdgePixels = 2048;
    public const int MinMaxOutputEdgePixels = 32;
    public const int MaxAllowedOutputEdgePixels = 8192;

    public static CropCorrectionParameters Default { get; } = new();

    public bool HasGeometricCorrections =>
        Math.Abs(DeskewAngleDegrees) >= 1e-6 ||
        PerspectiveQuad is { IsIdentity: false };

    public CropCorrectionParameters WithRevertedCorrections()
        => this with
        {
            DeskewAngleDegrees = 0.0,
            PerspectiveQuad = null,
        };

    public Result<CropCorrectionParameters, Diagnostic> Validate()
    {
        if (TargetPdfDpi < MinPdfTargetDpi || TargetPdfDpi > MaxPdfTargetDpi)
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                $"Target PDF DPI ({TargetPdfDpi}) must be between {MinPdfTargetDpi} and {MaxPdfTargetDpi}.");
        }

        if (MaxOutputEdgePixels is { } maxEdge &&
            (maxEdge < MinMaxOutputEdgePixels || maxEdge > MaxAllowedOutputEdgePixels))
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                $"Max output edge ({maxEdge} px) must be between {MinMaxOutputEdgePixels} and {MaxAllowedOutputEdgePixels} pixels.");
        }

        if (!double.IsFinite(DeskewAngleDegrees) ||
            DeskewAngleDegrees < MinDeskewAngleDegrees ||
            DeskewAngleDegrees > MaxDeskewAngleDegrees)
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                $"Deskew angle ({DeskewAngleDegrees}) must be a finite value between {MinDeskewAngleDegrees} and {MaxDeskewAngleDegrees} degrees.");
        }

        if (!Enum.IsDefined(ColorPolicy))
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                $"Unsupported crop color policy: {ColorPolicy}.");
        }

        if (!Enum.IsDefined(RoundingPolicy))
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                $"Unsupported pixel rounding policy: {RoundingPolicy}.");
        }

        if (PerspectiveQuad is not null)
        {
            var quadValidation = PerspectiveQuad.Validate();
            if (quadValidation.IsFailure)
            {
                return Result.Fail<CropCorrectionParameters>(quadValidation.Error);
            }
        }

        return Result.Ok(this);
    }
}

/// <summary>
/// Immutable, serializable recipe for reproducibly preparing a PDF passage crop from the original PDF file.
/// </summary>
public sealed record PdfCropPreparationRecipe
{
    public PdfCropPreparationRecipe(
        int pageIndex,
        PdfBoxPt pageBoxPt,
        int viewRotationDegrees,
        CropCorrectionParameters parameters)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageIndex);
        ArgumentNullException.ThrowIfNull(pageBoxPt);
        ArgumentNullException.ThrowIfNull(parameters);

        if (viewRotationDegrees % 90 != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(viewRotationDegrees),
                viewRotationDegrees,
                "View rotation must be a multiple of 90 degrees.");
        }

        PageIndex = pageIndex;
        PageBoxPt = pageBoxPt.Normalized();
        ViewRotationDegrees = ((viewRotationDegrees % 360) + 360) % 360;
        Parameters = parameters;
    }

    public int PageIndex { get; init; }

    public PdfBoxPt PageBoxPt { get; init; }

    public int ViewRotationDegrees { get; init; }

    public CropCorrectionParameters Parameters { get; init; }

    public PdfCropPreparationRecipe WithRevertedCorrections()
        => this with { Parameters = Parameters.WithRevertedCorrections() };

    public static PdfCropPreparationRecipe FromSelectionMapping(
        PdfSelectionMapping mapping,
        CropCorrectionParameters? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        var resolvedParams = parameters ?? new CropCorrectionParameters(
            TargetPdfDpi: CropCorrectionParameters.DefaultPdfTargetDpi,
            RoundingPolicy: mapping.RoundingPolicy);

        return new PdfCropPreparationRecipe(
            mapping.PageIndex,
            mapping.PageBoxPt,
            mapping.ViewRotationDegrees,
            resolvedParams);
    }
}

/// <summary>
/// Immutable, serializable recipe for reproducibly preparing a photo/clipboard crop
/// from the untouched <see cref="OriginalImagePayload"/> bytes.
/// </summary>
public sealed record ImageCropPreparationRecipe
{
    public ImageCropPreparationRecipe(
        string originalSha256,
        ImageSourceTransform sourceTransform,
        PixelCropRect exifOrientedCropPixels,
        CropCorrectionParameters parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalSha256);
        ArgumentNullException.ThrowIfNull(sourceTransform);
        ArgumentNullException.ThrowIfNull(exifOrientedCropPixels);
        ArgumentNullException.ThrowIfNull(parameters);

        OriginalSha256 = originalSha256.Trim().ToLowerInvariant();
        SourceTransform = sourceTransform;
        ExifOrientedCropPixels = exifOrientedCropPixels;
        Parameters = parameters;
    }

    public string OriginalSha256 { get; init; }

    public ImageSourceTransform SourceTransform { get; init; }

    public PixelCropRect ExifOrientedCropPixels { get; init; }

    public CropCorrectionParameters Parameters { get; init; }

    public ImageCropPreparationRecipe WithRevertedCorrections()
        => this with { Parameters = Parameters.WithRevertedCorrections() };

    public static ImageCropPreparationRecipe FromSelectionMapping(
        OriginalImagePayload original,
        ImageSelectionMapping mapping,
        CropCorrectionParameters? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(mapping);

        var resolvedParams = parameters ?? new CropCorrectionParameters(
            RoundingPolicy: mapping.RoundingPolicy);

        return new ImageCropPreparationRecipe(
            original.Sha256,
            mapping.Transform,
            mapping.ExifOrientedCropPixels,
            resolvedParams);
    }
}

/// <summary>
/// Immutable result of preparing a crop (controlled resolution, optional deskew/perspective, preserved color)
/// together with the exact recipe needed to replay it from the original source.
/// </summary>
public sealed record PreparedCropResult
{
    public PreparedCropResult(
        ImmutableArray<byte> pngBytes,
        int pixelWidth,
        int pixelHeight,
        int sourceCropPixelWidth,
        int sourceCropPixelHeight,
        int? effectivePdfDpi,
        double appliedScaleFactor,
        CropColorPolicy colorPolicy,
        bool appliedDeskew,
        bool appliedPerspectiveCorrection,
        bool wasResolutionClamped,
        PdfCropPreparationRecipe? pdfRecipe = null,
        ImageCropPreparationRecipe? imageRecipe = null,
        string mediaType = "image/png",
        string? sha256 = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceCropPixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceCropPixelHeight);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);

        var normalizedBytes = pngBytes.IsDefault ? ImmutableArray<byte>.Empty : pngBytes;
        if (normalizedBytes.IsEmpty)
        {
            throw new ArgumentException("Prepared crop PNG bytes cannot be empty.", nameof(pngBytes));
        }

        PngBytes = normalizedBytes;
        MediaType = mediaType.Trim().ToLowerInvariant();
        Sha256 = string.IsNullOrWhiteSpace(sha256)
            ? ProjectAssetPayload.ComputeSha256Hex(normalizedBytes.AsSpan())
            : sha256.Trim().ToLowerInvariant();
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        SourceCropPixelWidth = sourceCropPixelWidth;
        SourceCropPixelHeight = sourceCropPixelHeight;
        EffectivePdfDpi = effectivePdfDpi;
        AppliedScaleFactor = appliedScaleFactor;
        ColorPolicy = colorPolicy;
        AppliedDeskew = appliedDeskew;
        AppliedPerspectiveCorrection = appliedPerspectiveCorrection;
        WasResolutionClamped = wasResolutionClamped;
        PdfRecipe = pdfRecipe;
        ImageRecipe = imageRecipe;
    }

    public ImmutableArray<byte> PngBytes { get; init; }

    public string MediaType { get; init; }

    public string Sha256 { get; init; }

    public int PixelWidth { get; init; }

    public int PixelHeight { get; init; }

    public int SourceCropPixelWidth { get; init; }

    public int SourceCropPixelHeight { get; init; }

    public int? EffectivePdfDpi { get; init; }

    public double AppliedScaleFactor { get; init; }

    public CropColorPolicy ColorPolicy { get; init; }

    public bool AppliedDeskew { get; init; }

    public bool AppliedPerspectiveCorrection { get; init; }

    public bool WasResolutionClamped { get; init; }

    public PdfCropPreparationRecipe? PdfRecipe { get; init; }

    public ImageCropPreparationRecipe? ImageRecipe { get; init; }

    public CropCorrectionParameters Parameters =>
        PdfRecipe?.Parameters ?? ImageRecipe?.Parameters ?? CropCorrectionParameters.Default;

    public TranscriptionRegion ToTranscriptionRegion()
        => new(0, 0, PixelWidth, PixelHeight, Parameters.DeskewAngleDegrees);

    public bool Equals(PreparedCropResult? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(MediaType, other.MediaType, StringComparison.Ordinal)
            && string.Equals(Sha256, other.Sha256, StringComparison.Ordinal)
            && PixelWidth == other.PixelWidth
            && PixelHeight == other.PixelHeight
            && SourceCropPixelWidth == other.SourceCropPixelWidth
            && SourceCropPixelHeight == other.SourceCropPixelHeight
            && EffectivePdfDpi == other.EffectivePdfDpi
            && AppliedScaleFactor.Equals(other.AppliedScaleFactor)
            && ColorPolicy == other.ColorPolicy
            && AppliedDeskew == other.AppliedDeskew
            && AppliedPerspectiveCorrection == other.AppliedPerspectiveCorrection
            && WasResolutionClamped == other.WasResolutionClamped
            && Equals(PdfRecipe, other.PdfRecipe)
            && Equals(ImageRecipe, other.ImageRecipe)
            && PngBytes.AsSpan().SequenceEqual(other.PngBytes.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(MediaType, StringComparer.Ordinal);
        hash.Add(Sha256, StringComparer.Ordinal);
        hash.Add(PixelWidth);
        hash.Add(PixelHeight);
        hash.Add(SourceCropPixelWidth);
        hash.Add(SourceCropPixelHeight);
        hash.Add(EffectivePdfDpi);
        hash.Add(AppliedScaleFactor);
        hash.Add(ColorPolicy);
        hash.Add(AppliedDeskew);
        hash.Add(AppliedPerspectiveCorrection);
        hash.Add(WasResolutionClamped);
        hash.Add(PdfRecipe);
        hash.Add(ImageRecipe);
        hash.AddBytes(PngBytes.AsSpan());
        return hash.ToHashCode();
    }
}

/// <summary>
/// Deterministic skew estimate returned by horizontal-projection analysis on a selected crop.
/// </summary>
public sealed record DeskewEstimateResult(
    double EstimatedAngleDegrees,
    double ConfidenceScore,
    bool IsCorrectionRecommended);

/// <summary>
/// Port for preparing controlled-resolution, color-preserving, reproducibly transformed crops
/// from original PDF pages or untouched source image bytes.
/// </summary>
public interface ISourceCropPreparer
{
    Task<Result<PreparedCropResult, Diagnostic>> PreparePdfCropAsync(
        string pdfFilePath,
        PdfCropPreparationRecipe recipe,
        string? password = null,
        CancellationToken cancellationToken = default);

    Result<PreparedCropResult, Diagnostic> PrepareImageCrop(
        OriginalImagePayload original,
        ImageCropPreparationRecipe recipe);

    Task<Result<DeskewEstimateResult, Diagnostic>> EstimatePdfCropDeskewAsync(
        string pdfFilePath,
        PdfCropPreparationRecipe recipe,
        double maxSearchAngleDegrees = 15.0,
        string? password = null,
        CancellationToken cancellationToken = default);

    Result<DeskewEstimateResult, Diagnostic> EstimateImageCropDeskew(
        OriginalImagePayload original,
        ImageCropPreparationRecipe recipe,
        double maxSearchAngleDegrees = 15.0);
}
