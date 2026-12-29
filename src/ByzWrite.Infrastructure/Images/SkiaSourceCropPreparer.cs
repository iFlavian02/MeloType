using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Pdf;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Images;

/// <summary>
/// Controlled-resolution, color-preserving <see cref="ISourceCropPreparer"/> adapter backed by
/// <see cref="IPdfRasterizer"/> and <see cref="SkiaSharp"/>.
/// Replays every crop deterministically from untouched original PDF/image sources.
/// </summary>
public sealed class SkiaSourceCropPreparer : ISourceCropPreparer
{
    private const int DeskewEstimateTargetEdgePx = 240;
    private const int DeskewEstimateMaxCropEdgePx = 512;
    private const int DeskewEstimateMaxPdfDpi = 150;
    private const int DeskewInkThreshold = 36;
    private const int DeskewMinInkSamples = 20;
    private const double DeskewCoarseStepDegrees = 0.5;
    private const double DeskewFineStepDegrees = 0.1;
    private const double DeskewFineHalfWindowDegrees = 1.0;
    private const double DeskewRecommendMinAngleDegrees = 0.25;
    private const double DeskewRecommendMinRatio = 1.01;

    private static readonly SKSamplingOptions NearestSampling = new(SKFilterMode.Nearest, SKMipmapMode.None);
    private static readonly SKSamplingOptions LinearSampling = new(SKFilterMode.Linear, SKMipmapMode.None);
    private static readonly SKSamplingOptions CubicSampling = new(SKCubicResampler.Mitchell);

    private readonly IPdfRasterizer _pdfRasterizer;
    private readonly IOperationLogger _logger;

    public SkiaSourceCropPreparer(IPdfRasterizer pdfRasterizer, IOperationLogger logger)
    {
        ArgumentNullException.ThrowIfNull(pdfRasterizer);
        ArgumentNullException.ThrowIfNull(logger);
        _pdfRasterizer = pdfRasterizer;
        _logger = logger;
    }

    public async Task<Result<PreparedCropResult, Diagnostic>> PreparePdfCropAsync(
        string pdfFilePath,
        PdfCropPreparationRecipe recipe,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(pdfFilePath))
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.PdfFileNotFound,
                "PDF file path cannot be empty.");
        }

        if (recipe is null)
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.CropInvalidParameters,
                "PDF crop preparation recipe is required.");
        }

        var paramsValidation = recipe.Parameters.Validate();
        if (paramsValidation.IsFailure)
        {
            return Result.Fail<PreparedCropResult>(paramsValidation.Error);
        }

        if (recipe.PageBoxPt.WidthPt <= 0.0 || recipe.PageBoxPt.HeightPt <= 0.0)
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.SelectionEmpty,
                "PDF crop selection box must have positive width and height.");
        }

        var opId = _logger.BeginOperation("Crop.PreparePdf");
        try
        {
            var docResult = await _pdfRasterizer
                .InspectDocumentAsync(pdfFilePath, password, cancellationToken)
                .ConfigureAwait(false);
            if (docResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", docResult.Error);
                return Result.Fail<PreparedCropResult>(docResult.Error);
            }

            var doc = docResult.Value;
            if (recipe.PageIndex < 0 || recipe.PageIndex >= doc.PageCount)
            {
                var error = Diagnostic.Error(
                    DiagnosticCodes.PdfPageOutOfRange,
                    $"Requested page index {recipe.PageIndex} is out of range for a {doc.PageCount}-page PDF.");
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", error);
                return Result.Fail<PreparedCropResult>(error);
            }

            var metrics = doc.Pages[recipe.PageIndex];
            var previewProjection = SourceSelectionCoordinateMapper.MapPdfPageBoxToCropPixels(
                recipe.PageBoxPt,
                metrics,
                recipe.Parameters.TargetPdfDpi,
                recipe.ViewRotationDegrees,
                roundingPolicy: recipe.Parameters.RoundingPolicy);

            if (previewProjection.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", previewProjection.Error);
                return Result.Fail<PreparedCropResult>(previewProjection.Error);
            }

            var effectiveDpi = recipe.Parameters.TargetPdfDpi;
            var dpiClamped = false;
            var projectedMaxDim = Math.Max(
                previewProjection.Value.CropPixels.Width,
                previewProjection.Value.CropPixels.Height);

            if (recipe.Parameters.MaxOutputEdgePixels is { } maxEdge && projectedMaxDim > maxEdge)
            {
                var scaledDpi = (int)Math.Floor(recipe.Parameters.TargetPdfDpi * (maxEdge / (double)projectedMaxDim));
                effectiveDpi = Math.Clamp(scaledDpi, PdfToImageRasterizer.MinDpi, recipe.Parameters.TargetPdfDpi);
                dpiClamped = effectiveDpi < recipe.Parameters.TargetPdfDpi;
            }

            var renderResult = await _pdfRasterizer
                .RasterizePageAsync(
                    pdfFilePath,
                    recipe.PageIndex,
                    effectiveDpi,
                    recipe.ViewRotationDegrees,
                    password,
                    cancellationToken)
                .ConfigureAwait(false);

            if (renderResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", renderResult.Error);
                return Result.Fail<PreparedCropResult>(renderResult.Error);
            }

            var rendered = renderResult.Value;
            var pageMetrics = rendered.PageMetrics ?? metrics;
            var actualProjection = SourceSelectionCoordinateMapper.MapPdfPageBoxToCropPixels(
                recipe.PageBoxPt,
                pageMetrics,
                effectiveDpi,
                recipe.ViewRotationDegrees,
                rendered.PixelWidth,
                rendered.PixelHeight,
                recipe.Parameters.RoundingPolicy);

            if (actualProjection.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", actualProjection.Error);
                return Result.Fail<PreparedCropResult>(actualProjection.Error);
            }

            var decodeResult = DecodeRgbaBitmap(rendered.PngBytes.AsSpan(), "PDF page render");
            if (decodeResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", decodeResult.Error);
                return Result.Fail<PreparedCropResult>(decodeResult.Error);
            }

            using var pageBitmap = decodeResult.Value;
            var croppedBitmap = CopyCropSubBitmap(pageBitmap, actualProjection.Value.CropPixels);
            var prepareResult = ApplyCorrectionsAndEncode(
                croppedBitmap,
                recipe.Parameters,
                effectivePdfDpi: effectiveDpi,
                preClamped: dpiClamped,
                pdfRecipe: recipe,
                imageRecipe: null);

            if (prepareResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PreparePdf", prepareResult.Error);
                return prepareResult;
            }

            _logger.CompleteOperation(opId, "Crop.PreparePdf");
            return prepareResult;
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, "Crop.PreparePdf");
            throw;
        }
        catch (Exception ex)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.CropPreparationFailed,
                $"Unexpected error preparing PDF crop: {ex.Message}");
            _logger.LogDiagnostic(opId, "Crop.PreparePdf", error);
            return Result.Fail<PreparedCropResult>(error);
        }
    }

    public Result<PreparedCropResult, Diagnostic> PrepareImageCrop(
        OriginalImagePayload original,
        ImageCropPreparationRecipe recipe)
    {
        if (original is null)
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.CropInvalidParameters,
                "Original image payload is required.");
        }

        if (recipe is null)
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop preparation recipe is required.");
        }

        var paramsValidation = recipe.Parameters.Validate();
        if (paramsValidation.IsFailure)
        {
            return Result.Fail<PreparedCropResult>(paramsValidation.Error);
        }

        if (!string.Equals(original.Sha256, recipe.OriginalSha256, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop recipe SHA-256 does not match the provided original image payload.");
        }

        if (recipe.ExifOrientedCropPixels.IsEmpty)
        {
            return Result.Fail<PreparedCropResult>(
                DiagnosticCodes.SelectionEmpty,
                "Image crop rectangle has zero width or height.");
        }

        var opId = _logger.BeginOperation("Crop.PrepareImage");
        try
        {
            var cropResult = ExtractUprightImageCropBitmap(original, recipe);
            if (cropResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PrepareImage", cropResult.Error);
                return Result.Fail<PreparedCropResult>(cropResult.Error);
            }

            var prepareResult = ApplyCorrectionsAndEncode(
                cropResult.Value,
                recipe.Parameters,
                effectivePdfDpi: null,
                preClamped: false,
                pdfRecipe: null,
                imageRecipe: recipe);

            if (prepareResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Crop.PrepareImage", prepareResult.Error);
                return prepareResult;
            }

            _logger.CompleteOperation(opId, "Crop.PrepareImage");
            return prepareResult;
        }
        catch (Exception ex)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.CropPreparationFailed,
                $"Unexpected error preparing image crop: {ex.Message}");
            _logger.LogDiagnostic(opId, "Crop.PrepareImage", error);
            return Result.Fail<PreparedCropResult>(error);
        }
    }

    public async Task<Result<DeskewEstimateResult, Diagnostic>> EstimatePdfCropDeskewAsync(
        string pdfFilePath,
        PdfCropPreparationRecipe recipe,
        double maxSearchAngleDegrees = 15.0,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        if (!double.IsFinite(maxSearchAngleDegrees) ||
            maxSearchAngleDegrees <= 0.0 ||
            maxSearchAngleDegrees > CropCorrectionParameters.MaxDeskewAngleDegrees)
        {
            return Result.Fail<DeskewEstimateResult>(
                DiagnosticCodes.CropInvalidParameters,
                $"Max deskew search angle ({maxSearchAngleDegrees}) must be between 0 and {CropCorrectionParameters.MaxDeskewAngleDegrees} degrees.");
        }

        if (recipe is null)
        {
            return Result.Fail<DeskewEstimateResult>(
                DiagnosticCodes.CropInvalidParameters,
                "PDF crop preparation recipe is required.");
        }

        var estimateRecipe = recipe with
        {
            Parameters = recipe.Parameters with
            {
                TargetPdfDpi = Math.Min(recipe.Parameters.TargetPdfDpi, DeskewEstimateMaxPdfDpi),
                MaxOutputEdgePixels = DeskewEstimateMaxCropEdgePx,
                DeskewAngleDegrees = 0.0,
            },
        };

        var prepared = await PreparePdfCropAsync(pdfFilePath, estimateRecipe, password, cancellationToken)
            .ConfigureAwait(false);
        if (prepared.IsFailure)
        {
            return Result.Fail<DeskewEstimateResult>(prepared.Error);
        }

        var decodeResult = DecodeRgbaBitmap(prepared.Value.PngBytes.AsSpan(), "PDF deskew probe");
        if (decodeResult.IsFailure)
        {
            return Result.Fail<DeskewEstimateResult>(decodeResult.Error);
        }

        using var bitmap = decodeResult.Value;
        return Result.Ok(EstimateDeskewFromBitmap(bitmap, maxSearchAngleDegrees));
    }

    public Result<DeskewEstimateResult, Diagnostic> EstimateImageCropDeskew(
        OriginalImagePayload original,
        ImageCropPreparationRecipe recipe,
        double maxSearchAngleDegrees = 15.0)
    {
        if (!double.IsFinite(maxSearchAngleDegrees) ||
            maxSearchAngleDegrees <= 0.0 ||
            maxSearchAngleDegrees > CropCorrectionParameters.MaxDeskewAngleDegrees)
        {
            return Result.Fail<DeskewEstimateResult>(
                DiagnosticCodes.CropInvalidParameters,
                $"Max deskew search angle ({maxSearchAngleDegrees}) must be between 0 and {CropCorrectionParameters.MaxDeskewAngleDegrees} degrees.");
        }

        if (recipe is null)
        {
            return Result.Fail<DeskewEstimateResult>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop preparation recipe is required.");
        }

        var estimateRecipe = recipe with
        {
            Parameters = recipe.Parameters with
            {
                MaxOutputEdgePixels = DeskewEstimateMaxCropEdgePx,
                DeskewAngleDegrees = 0.0,
            },
        };

        var prepared = PrepareImageCrop(original, estimateRecipe);
        if (prepared.IsFailure)
        {
            return Result.Fail<DeskewEstimateResult>(prepared.Error);
        }

        var decodeResult = DecodeRgbaBitmap(prepared.Value.PngBytes.AsSpan(), "image deskew probe");
        if (decodeResult.IsFailure)
        {
            return Result.Fail<DeskewEstimateResult>(decodeResult.Error);
        }

        using var bitmap = decodeResult.Value;
        return Result.Ok(EstimateDeskewFromBitmap(bitmap, maxSearchAngleDegrees));
    }

    private static Result<SKBitmap, Diagnostic> ExtractUprightImageCropBitmap(
        OriginalImagePayload original,
        ImageCropPreparationRecipe recipe)
    {
        var rawBytes = original.OriginalBytes.ToArray();
        using var memoryStream = new SKMemoryStream(rawBytes);
        using var codec = SKCodec.Create(memoryStream);
        if (codec is null)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"Original image '{original.SourceName}' is not a valid PNG/JPEG image.",
                original.SourceName);
        }

        if (SkiaImageSourceDecoder.MapSupportedMediaType(codec.EncodedFormat) is null)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"Image format '{codec.EncodedFormat}' in '{original.SourceName}' is not supported. Supported formats: PNG, JPEG.",
                original.SourceName);
        }

        var rawWidth = codec.Info.Width;
        var rawHeight = codec.Info.Height;
        if (rawWidth != original.RawPixelWidth || rawHeight != original.RawPixelHeight)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Decoded dimensions ({rawWidth}x{rawHeight}) do not match payload dimensions ({original.RawPixelWidth}x{original.RawPixelHeight}).",
                original.SourceName);
        }

        if ((long)rawWidth * rawHeight > SkiaImageSourceDecoder.MaxDecodedPixelCount)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Image '{original.SourceName}' exceeds maximum decoded pixel limit ({SkiaImageSourceDecoder.MaxDecodedPixelCount}).",
                original.SourceName);
        }

        var rawInfo = new SKImageInfo(rawWidth, rawHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var rawBitmap = new SKBitmap(rawInfo);
        var codecResult = codec.GetPixels(rawInfo, rawBitmap.GetPixels());
        if (codecResult != SKCodecResult.Success)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to decode pixels for '{original.SourceName}' ({codecResult}).",
                original.SourceName);
        }

        var (exifWidth, exifHeight) = recipe.SourceTransform.GetExifOrientedSize(rawWidth, rawHeight);
        var crop = recipe.ExifOrientedCropPixels;
        if (crop.Right > exifWidth || crop.Bottom > exifHeight)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.SelectionOutOfBounds,
                $"Crop rectangle ({crop.X},{crop.Y} {crop.Width}x{crop.Height}) exceeds EXIF-oriented image bounds ({exifWidth}x{exifHeight}).",
                original.SourceName);
        }

        using var exifBitmap = new SKBitmap(new SKImageInfo(exifWidth, exifHeight, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(exifBitmap))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.SetMatrix(SkiaImageSourceDecoder.BuildExifMatrix(recipe.SourceTransform.ExifOrientation, rawWidth, rawHeight));
            canvas.DrawBitmap(rawBitmap, 0, 0);
            canvas.Flush();
        }

        var exifCropBitmap = CopyCropSubBitmap(exifBitmap, crop);
        if (recipe.SourceTransform.ViewRotationDegrees == 0)
        {
            return Result.Ok(exifCropBitmap);
        }

        try
        {
            var (rotatedW, rotatedH) = recipe.SourceTransform.SwapsDimensionsFromViewRotation
                ? (exifCropBitmap.Height, exifCropBitmap.Width)
                : (exifCropBitmap.Width, exifCropBitmap.Height);

            var rotatedBitmap = new SKBitmap(new SKImageInfo(rotatedW, rotatedH, SKColorType.Rgba8888, SKAlphaType.Premul));
            using (var canvas = new SKCanvas(rotatedBitmap))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.SetMatrix(SkiaImageSourceDecoder.BuildViewRotationMatrix(
                    recipe.SourceTransform.ViewRotationDegrees,
                    exifCropBitmap.Width,
                    exifCropBitmap.Height));
                canvas.DrawBitmap(exifCropBitmap, 0, 0);
                canvas.Flush();
            }

            return Result.Ok(rotatedBitmap);
        }
        finally
        {
            exifCropBitmap.Dispose();
        }
    }

    private static Result<SKBitmap, Diagnostic> DecodeRgbaBitmap(ReadOnlySpan<byte> encodedBytes, string label)
    {
        using var stream = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(stream);
        if (codec is null)
        {
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.CropPreparationFailed,
                $"Failed to decode {label} image bytes.");
        }

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels());
        if (result != SKCodecResult.Success)
        {
            bitmap.Dispose();
            return Result.Fail<SKBitmap>(
                DiagnosticCodes.CropPreparationFailed,
                $"Failed to decode pixels for {label} ({result}).");
        }

        return Result.Ok(bitmap);
    }

    private static SKBitmap CopyCropSubBitmap(SKBitmap source, PixelCropRect crop)
    {
        var destination = new SKBitmap(new SKImageInfo(crop.Width, crop.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var srcImage = SKImage.FromBitmap(source);
        using var canvas = new SKCanvas(destination);
        canvas.Clear(SKColors.Transparent);
        var srcRect = new SKRect(crop.X, crop.Y, crop.Right, crop.Bottom);
        var dstRect = new SKRect(0, 0, crop.Width, crop.Height);
        canvas.DrawImage(srcImage, srcRect, dstRect, NearestSampling);
        canvas.Flush();
        return destination;
    }

    private static Result<PreparedCropResult, Diagnostic> ApplyCorrectionsAndEncode(
        SKBitmap initialBitmap,
        CropCorrectionParameters parameters,
        int? effectivePdfDpi,
        bool preClamped,
        PdfCropPreparationRecipe? pdfRecipe,
        ImageCropPreparationRecipe? imageRecipe)
    {
        var current = initialBitmap;
        var sourceCropWidth = initialBitmap.Width;
        var sourceCropHeight = initialBitmap.Height;
        var appliedPerspective = false;
        var appliedDeskew = false;
        var wasClamped = preClamped;
        var appliedScale = 1.0;

        try
        {
            // Step A: Optional perspective correction (projective warp onto canonical rectangle).
            if (parameters.PerspectiveQuad is { IsIdentity: false } quad)
            {
                var (dstW, dstH) = ProjectiveHomography2D.ComputeRectifiedDimensions(quad, current.Width, current.Height);
                if ((long)dstW * dstH > SkiaImageSourceDecoder.MaxDecodedPixelCount)
                {
                    return Result.Fail<PreparedCropResult>(
                        DiagnosticCodes.CropInvalidPerspective,
                        $"Perspective-rectified dimensions ({dstW}x{dstH}) exceed maximum pixel limit.");
                }

                var homographyResult = ProjectiveHomography2D.FromQuadToRect(quad, current.Width, current.Height, dstW, dstH);
                if (homographyResult.IsFailure)
                {
                    return Result.Fail<PreparedCropResult>(homographyResult.Error);
                }

                var h = homographyResult.Value;
                var skMatrix = new SKMatrix(
                    (float)h.M00, (float)h.M01, (float)h.M02,
                    (float)h.M10, (float)h.M11, (float)h.M12,
                    (float)h.M20, (float)h.M21, (float)h.M22);

                if (!skMatrix.TryInvert(out _))
                {
                    return Result.Fail<PreparedCropResult>(
                        DiagnosticCodes.CropInvalidPerspective,
                        "Perspective transform matrix is not invertible.");
                }

                var warped = new SKBitmap(new SKImageInfo(dstW, dstH, SKColorType.Rgba8888, SKAlphaType.Premul));
                using (var srcImage = SKImage.FromBitmap(current))
                using (var canvas = new SKCanvas(warped))
                {
                    canvas.Clear(SKColors.White);
                    canvas.SetMatrix(skMatrix);
                    canvas.DrawImage(srcImage, 0, 0, LinearSampling);
                    canvas.Flush();
                }

                current.Dispose();
                current = warped;
                appliedPerspective = true;
            }

            // Step B: Optional deskew rotation with expanded canvas so no strokes are clipped.
            if (Math.Abs(parameters.DeskewAngleDegrees) >= 1e-6)
            {
                var w = current.Width;
                var h = current.Height;
                var radians = parameters.DeskewAngleDegrees * (Math.PI / 180.0);
                var cos = Math.Abs(Math.Cos(radians));
                var sin = Math.Abs(Math.Sin(radians));
                var outW = Math.Max(1, (int)Math.Ceiling((w * cos) + (h * sin)));
                var outH = Math.Max(1, (int)Math.Ceiling((w * sin) + (h * cos)));

                if ((long)outW * outH > SkiaImageSourceDecoder.MaxDecodedPixelCount)
                {
                    return Result.Fail<PreparedCropResult>(
                        DiagnosticCodes.CropInvalidParameters,
                        $"Deskewed dimensions ({outW}x{outH}) exceed maximum pixel limit.");
                }

                var deskewed = new SKBitmap(new SKImageInfo(outW, outH, SKColorType.Rgba8888, SKAlphaType.Premul));
                using (var srcImage = SKImage.FromBitmap(current))
                using (var canvas = new SKCanvas(deskewed))
                {
                    canvas.Clear(SKColors.White);
                    canvas.Translate(outW / 2f, outH / 2f);
                    canvas.RotateDegrees((float)parameters.DeskewAngleDegrees);
                    canvas.Translate(-w / 2f, -h / 2f);
                    canvas.DrawImage(srcImage, 0, 0, LinearSampling);
                    canvas.Flush();
                }

                current.Dispose();
                current = deskewed;
                appliedDeskew = true;
            }

            // Step C: Controlled-resolution max edge cap (color-preserving Mitchell cubic resampling).
            if (parameters.MaxOutputEdgePixels is { } maxEdge)
            {
                var maxDim = Math.Max(current.Width, current.Height);
                if (maxDim > maxEdge)
                {
                    appliedScale = maxEdge / (double)maxDim;
                    var scaledW = Math.Clamp(
                        (int)Math.Round(current.Width * appliedScale, MidpointRounding.AwayFromZero),
                        1,
                        maxEdge);
                    var scaledH = Math.Clamp(
                        (int)Math.Round(current.Height * appliedScale, MidpointRounding.AwayFromZero),
                        1,
                        maxEdge);

                    var resized = new SKBitmap(new SKImageInfo(scaledW, scaledH, SKColorType.Rgba8888, SKAlphaType.Premul));
                    using (var srcImage = SKImage.FromBitmap(current))
                    using (var canvas = new SKCanvas(resized))
                    {
                        canvas.Clear(SKColors.Transparent);
                        canvas.DrawImage(srcImage, new SKRect(0, 0, scaledW, scaledH), CubicSampling);
                        canvas.Flush();
                    }

                    current.Dispose();
                    current = resized;
                    wasClamped = true;
                }
            }

            // Step D: Color-preserving PNG encode (full RGBA8888 preserved).
            using var image = SKImage.FromBitmap(current);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            if (encoded is null || encoded.Size <= 0)
            {
                return Result.Fail<PreparedCropResult>(
                    DiagnosticCodes.CropPreparationFailed,
                    "Failed to encode prepared crop to PNG.");
            }

            return Result.Ok(new PreparedCropResult(
                ImmutableArray.Create(encoded.ToArray()),
                current.Width,
                current.Height,
                sourceCropWidth,
                sourceCropHeight,
                effectivePdfDpi,
                appliedScale,
                parameters.ColorPolicy,
                appliedDeskew,
                appliedPerspective,
                wasClamped,
                pdfRecipe,
                imageRecipe));
        }
        finally
        {
            current.Dispose();
        }
    }

    private static DeskewEstimateResult EstimateDeskewFromBitmap(SKBitmap source, double maxSearchAngleDegrees)
    {
        SKBitmap work = source;
        var ownsWork = false;
        var maxDim = Math.Max(source.Width, source.Height);
        if (maxDim > DeskewEstimateTargetEdgePx)
        {
            var scale = DeskewEstimateTargetEdgePx / (double)maxDim;
            var w = Math.Max(1, (int)Math.Round(source.Width * scale, MidpointRounding.AwayFromZero));
            var h = Math.Max(1, (int)Math.Round(source.Height * scale, MidpointRounding.AwayFromZero));
            work = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
            ownsWork = true;
            using var srcImg = SKImage.FromBitmap(source);
            using var canvas = new SKCanvas(work);
            canvas.Clear(SKColors.White);
            canvas.DrawImage(srcImg, new SKRect(0, 0, w, h), LinearSampling);
            canvas.Flush();
        }

        try
        {
            var width = work.Width;
            var height = work.Height;
            var cx = width * 0.5;
            var cy = height * 0.5;
            var samples = new List<(double Dx, double Dy, double Weight)>();
            var totalWeight = 0.0;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var px = work.GetPixel(x, y);
                    if (px.Alpha < 128)
                    {
                        continue;
                    }

                    // Using min(R, G, B) ensures both black neumes and Byzantine red signs
                    // contribute full ink weight to horizontal row projection.
                    var minChannel = Math.Min(px.Red, Math.Min(px.Green, px.Blue));
                    var ink = 255 - minChannel;
                    if (ink <= DeskewInkThreshold)
                    {
                        continue;
                    }

                    var w = ink / 255.0;
                    samples.Add((x - cx, y - cy, w));
                    totalWeight += w;
                }
            }

            if (samples.Count < DeskewMinInkSamples || totalWeight <= 0.0)
            {
                return new DeskewEstimateResult(0.0, 0.0, false);
            }

            var diagonal = Math.Ceiling(Math.Sqrt((width * width) + (height * height)));
            var binCount = Math.Max(8, ((int)diagonal * 2) + 4);
            var bins = new double[binCount];
            var binOffset = binCount * 0.5;

            var scoreZero = EvaluateProjectionScore(samples, totalWeight, 0.0, bins, binOffset);
            var bestAngle = 0.0;
            var bestScore = scoreZero;

            for (var angle = -maxSearchAngleDegrees; angle <= maxSearchAngleDegrees + 1e-9; angle += DeskewCoarseStepDegrees)
            {
                var clamped = Math.Clamp(angle, -maxSearchAngleDegrees, maxSearchAngleDegrees);
                var score = EvaluateProjectionScore(samples, totalWeight, clamped, bins, binOffset);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestAngle = clamped;
                }
            }

            var fineStart = Math.Max(-maxSearchAngleDegrees, bestAngle - DeskewFineHalfWindowDegrees);
            var fineEnd = Math.Min(maxSearchAngleDegrees, bestAngle + DeskewFineHalfWindowDegrees);
            for (var angle = fineStart; angle <= fineEnd + 1e-9; angle += DeskewFineStepDegrees)
            {
                var clamped = Math.Clamp(angle, -maxSearchAngleDegrees, maxSearchAngleDegrees);
                var score = EvaluateProjectionScore(samples, totalWeight, clamped, bins, binOffset);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestAngle = clamped;
                }
            }

            var roundedAngle = Math.Round(bestAngle, 1, MidpointRounding.AwayFromZero);
            var confidence = scoreZero > 0.0
                ? Math.Clamp((bestScore - scoreZero) / scoreZero, 0.0, 1.0)
                : 0.0;

            var recommend = Math.Abs(roundedAngle) >= DeskewRecommendMinAngleDegrees &&
                            bestScore > scoreZero * DeskewRecommendMinRatio;

            if (!recommend && Math.Abs(roundedAngle) < DeskewRecommendMinAngleDegrees)
            {
                return new DeskewEstimateResult(0.0, confidence, false);
            }

            return new DeskewEstimateResult(roundedAngle, confidence, recommend);
        }
        finally
        {
            if (ownsWork)
            {
                work.Dispose();
            }
        }
    }

    private static double EvaluateProjectionScore(
        List<(double Dx, double Dy, double Weight)> samples,
        double totalWeight,
        double angleDegrees,
        double[] bins,
        double binOffset)
    {
        Array.Clear(bins);
        var radians = angleDegrees * (Math.PI / 180.0);
        var sin = Math.Sin(radians);
        var cos = Math.Cos(radians);
        var maxIndex = bins.Length - 2;

        for (var i = 0; i < samples.Count; i++)
        {
            var s = samples[i];
            var projectedY = (s.Dx * sin) + (s.Dy * cos) + binOffset;
            var low = (int)Math.Floor(projectedY);
            if (low < 0 || low > maxIndex)
            {
                continue;
            }

            var frac = projectedY - low;
            bins[low] += s.Weight * (1.0 - frac);
            bins[low + 1] += s.Weight * frac;
        }

        var sumSquares = 0.0;
        var invTotal = 1.0 / totalWeight;
        for (var i = 0; i < bins.Length; i++)
        {
            var normalized = bins[i] * invTotal;
            sumSquares += normalized * normalized;
        }

        return sumSquares;
    }
}
