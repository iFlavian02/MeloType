using ByzWrite.Application.Contracts;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Validation;
using Xunit;

namespace ByzWrite.UnitTests.Selection;

public sealed class SourceCropPreparationContractsTests
{
    [Fact]
    public void PerspectiveQuad_validates_identity_and_convex_trapezoid()
    {
        var identity = PerspectiveQuad.Identity;
        Assert.True(identity.IsIdentity);
        Assert.True(identity.Validate().IsSuccess);

        var trapezoid = PerspectiveQuad.CreateTrapezoidInset(topInsetRatio: 0.15, bottomInsetRatio: 0.02, topY: 0.05, bottomY: 0.95);
        Assert.False(trapezoid.IsIdentity);
        Assert.True(trapezoid.Validate().IsSuccess);
    }

    [Fact]
    public void PerspectiveQuad_rejects_invalid_coordinates_edges_and_orientation()
    {
        // Out of [0, 1]
        var outOfRange = new PerspectiveQuad(
            new NormalizedPointD(-0.1, 0.0),
            new NormalizedPointD(1.0, 0.0),
            new NormalizedPointD(1.0, 1.0),
            new NormalizedPointD(0.0, 1.0));
        var outResult = outOfRange.Validate();
        Assert.True(outResult.IsFailure);
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, outResult.Error.Code);

        // Non-finite
        var nonFinite = new PerspectiveQuad(
            new NormalizedPointD(double.NaN, 0.0),
            new NormalizedPointD(1.0, 0.0),
            new NormalizedPointD(1.0, 1.0),
            new NormalizedPointD(0.0, 1.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, nonFinite.Validate().Error.Code);

        // Tiny edge (< 0.01)
        var tinyEdge = new PerspectiveQuad(
            new NormalizedPointD(0.5, 0.0),
            new NormalizedPointD(0.505, 0.0),
            new NormalizedPointD(1.0, 1.0),
            new NormalizedPointD(0.0, 1.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, tinyEdge.Validate().Error.Code);

        // Counter-clockwise / inverted winding
        var ccw = new PerspectiveQuad(
            new NormalizedPointD(0.0, 0.0),
            new NormalizedPointD(0.0, 1.0),
            new NormalizedPointD(1.0, 1.0),
            new NormalizedPointD(1.0, 0.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, ccw.Validate().Error.Code);

        // Concave quad
        var concave = new PerspectiveQuad(
            new NormalizedPointD(0.0, 0.0),
            new NormalizedPointD(1.0, 0.0),
            new NormalizedPointD(0.4, 0.4),
            new NormalizedPointD(0.0, 1.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, concave.Validate().Error.Code);

        // Self-intersecting bowtie
        var bowtie = new PerspectiveQuad(
            new NormalizedPointD(0.0, 0.0),
            new NormalizedPointD(1.0, 1.0),
            new NormalizedPointD(1.0, 0.0),
            new NormalizedPointD(0.0, 1.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, bowtie.Validate().Error.Code);

        // Collinear edge
        var collinear = new PerspectiveQuad(
            new NormalizedPointD(0.0, 0.0),
            new NormalizedPointD(0.5, 0.0),
            new NormalizedPointD(1.0, 0.0),
            new NormalizedPointD(0.0, 1.0));
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, collinear.Validate().Error.Code);
    }

    [Fact]
    public void CropCorrectionParameters_validates_bounds_and_supports_revert()
    {
        var defaults = CropCorrectionParameters.Default;
        Assert.True(defaults.Validate().IsSuccess);
        Assert.False(defaults.HasGeometricCorrections);
        Assert.Equal(CropColorPolicy.PreserveColor, defaults.ColorPolicy);

        var corrected = new CropCorrectionParameters(
            TargetPdfDpi: 360,
            MaxOutputEdgePixels: 1600,
            DeskewAngleDegrees: -4.2,
            PerspectiveQuad: PerspectiveQuad.CreateTrapezoidInset(0.1),
            ColorPolicy: CropColorPolicy.PreserveColor,
            RoundingPolicy: PixelRoundingPolicy.Nearest);
        Assert.True(corrected.Validate().IsSuccess);
        Assert.True(corrected.HasGeometricCorrections);

        var reverted = corrected.WithRevertedCorrections();
        Assert.False(reverted.HasGeometricCorrections);
        Assert.Equal(0.0, reverted.DeskewAngleDegrees);
        Assert.Null(reverted.PerspectiveQuad);
        Assert.Equal(360, reverted.TargetPdfDpi);
        Assert.Equal(1600, reverted.MaxOutputEdgePixels);
        Assert.Equal(CropColorPolicy.PreserveColor, reverted.ColorPolicy);

        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { TargetPdfDpi = 10 }).Validate().Error.Code);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { TargetPdfDpi = 2000 }).Validate().Error.Code);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { MaxOutputEdgePixels = 16 }).Validate().Error.Code);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { MaxOutputEdgePixels = 16000 }).Validate().Error.Code);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { DeskewAngleDegrees = 60.0 }).Validate().Error.Code);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, (defaults with { DeskewAngleDegrees = double.NaN }).Validate().Error.Code);
    }

    [Fact]
    public void ProjectiveHomography2D_maps_quad_corners_accurately_to_target_rectangle()
    {
        var identityResult = ProjectiveHomography2D.FromQuadToRect(PerspectiveQuad.Identity, 400, 300, 400, 300);
        Assert.True(identityResult.IsSuccess);
        var (ix, iy) = identityResult.Value.MapPoint(123.5, 211.25);
        Assert.Equal(123.5, ix, precision: 6);
        Assert.Equal(211.25, iy, precision: 6);

        var quad = new PerspectiveQuad(
            new NormalizedPointD(0.14, 0.08),
            new NormalizedPointD(0.86, 0.05),
            new NormalizedPointD(0.95, 0.94),
            new NormalizedPointD(0.04, 0.92));
        const int srcW = 500;
        const int srcH = 400;
        var (dstW, dstH) = ProjectiveHomography2D.ComputeRectifiedDimensions(quad, srcW, srcH);

        var result = ProjectiveHomography2D.FromQuadToRect(quad, srcW, srcH, dstW, dstH);
        Assert.True(result.IsSuccess);

        var h = result.Value;
        var (tlx, tly) = h.MapPoint(quad.TopLeft.X * srcW, quad.TopLeft.Y * srcH);
        var (trx, try_) = h.MapPoint(quad.TopRight.X * srcW, quad.TopRight.Y * srcH);
        var (brx, bry) = h.MapPoint(quad.BottomRight.X * srcW, quad.BottomRight.Y * srcH);
        var (blx, bly) = h.MapPoint(quad.BottomLeft.X * srcW, quad.BottomLeft.Y * srcH);

        Assert.Equal(0.0, tlx, precision: 6);
        Assert.Equal(0.0, tly, precision: 6);
        Assert.Equal(dstW, trx, precision: 6);
        Assert.Equal(0.0, try_, precision: 6);
        Assert.Equal(dstW, brx, precision: 6);
        Assert.Equal(dstH, bry, precision: 6);
        Assert.Equal(0.0, blx, precision: 6);
        Assert.Equal(dstH, bly, precision: 6);

        var invalid = ProjectiveHomography2D.FromQuadToRect(
            new PerspectiveQuad(
                new NormalizedPointD(0.0, 0.0),
                new NormalizedPointD(0.0, 1.0),
                new NormalizedPointD(1.0, 1.0),
                new NormalizedPointD(1.0, 0.0)),
            srcW, srcH, dstW, dstH);
        Assert.True(invalid.IsFailure);
        Assert.Equal(DiagnosticCodes.CropInvalidPerspective, invalid.Error.Code);
    }

    [Fact]
    public void SourceCropRecipeJsonCodec_round_trips_pdf_and_image_recipes_and_rejects_invalid_json()
    {
        var quad = PerspectiveQuad.CreateTrapezoidInset(0.12, 0.02, 0.04, 0.96);
        var parameters = new CropCorrectionParameters(
            TargetPdfDpi: 300,
            MaxOutputEdgePixels: 1800,
            DeskewAngleDegrees: -3.5,
            PerspectiveQuad: quad,
            ColorPolicy: CropColorPolicy.PreserveColor,
            RoundingPolicy: PixelRoundingPolicy.Nearest);

        var pdfRecipe = new PdfCropPreparationRecipe(
            pageIndex: 2,
            pageBoxPt: new PdfBoxPt(80, 120, 420, 560),
            viewRotationDegrees: 270,
            parameters: parameters);

        var pdfJson = SourceCropRecipeJsonCodec.Serialize(pdfRecipe);
        var pdfDecoded = SourceCropRecipeJsonCodec.DeserializePdfRecipe(pdfJson);
        Assert.True(pdfDecoded.IsSuccess, pdfDecoded.IsFailure ? pdfDecoded.Error.Message : string.Empty);
        Assert.Equal(pdfRecipe, pdfDecoded.Value);

        var imageRecipe = new ImageCropPreparationRecipe(
            originalSha256: "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789",
            sourceTransform: new ImageSourceTransform(ImageExifOrientation.RightTop, 90),
            exifOrientedCropPixels: new PixelCropRect(25, 40, 320, 200),
            parameters: parameters);

        var imageJson = SourceCropRecipeJsonCodec.Serialize(imageRecipe);
        var imageDecoded = SourceCropRecipeJsonCodec.DeserializeImageRecipe(imageJson);
        Assert.True(imageDecoded.IsSuccess, imageDecoded.IsFailure ? imageDecoded.Error.Message : string.Empty);
        Assert.Equal(imageRecipe, imageDecoded.Value);

        // Wrong kind rejected
        var wrongKind = SourceCropRecipeJsonCodec.DeserializeImageRecipe(pdfJson);
        Assert.True(wrongKind.IsFailure);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, wrongKind.Error.Code);

        // Unsupported schema version rejected
        var badVersion = pdfJson.Replace("\"1.0\"", "\"9.9\"", StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, SourceCropRecipeJsonCodec.DeserializePdfRecipe(badVersion).Error.Code);

        // Malformed JSON rejected
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, SourceCropRecipeJsonCodec.DeserializePdfRecipe("{not-json").Error.Code);
    }
}
