using System.Text.Json;
using System.Text.Json.Serialization;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Selection;

/// <summary>
/// Versioned JSON codec for saving and replaying <see cref="PdfCropPreparationRecipe"/>
/// and <see cref="ImageCropPreparationRecipe"/> deterministically.
/// </summary>
public static class SourceCropRecipeJsonCodec
{
    public const string RecipeSchemaVersion = "1.0";

    private const string PdfKind = "pdf";
    private const string ImageKind = "image";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(PdfCropPreparationRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var dto = new PdfRecipeDto
        {
            SchemaVersion = RecipeSchemaVersion,
            Kind = PdfKind,
            PageIndex = recipe.PageIndex,
            PageBoxPt = new PdfBoxDto
            {
                LeftPt = recipe.PageBoxPt.LeftPt,
                BottomPt = recipe.PageBoxPt.BottomPt,
                RightPt = recipe.PageBoxPt.RightPt,
                TopPt = recipe.PageBoxPt.TopPt,
            },
            ViewRotationDegrees = recipe.ViewRotationDegrees,
            Parameters = ToParametersDto(recipe.Parameters),
        };

        return JsonSerializer.Serialize(dto, SerializerOptions);
    }

    public static Result<PdfCropPreparationRecipe, Diagnostic> DeserializePdfRecipe(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Crop recipe JSON cannot be empty.");
        }

        PdfRecipeDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<PdfRecipeDto>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Invalid PDF crop recipe JSON: {ex.Message}");
        }

        if (dto is null)
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "PDF crop recipe JSON deserialized to null.");
        }

        if (!string.Equals(dto.SchemaVersion, RecipeSchemaVersion, StringComparison.Ordinal))
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Unsupported crop recipe schema version '{dto.SchemaVersion}'. Expected '{RecipeSchemaVersion}'.");
        }

        if (!string.Equals(dto.Kind, PdfKind, StringComparison.Ordinal))
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Crop recipe kind '{dto.Kind}' does not match expected '{PdfKind}'.");
        }

        if (dto.PageIndex < 0)
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"PDF crop recipe page index ({dto.PageIndex}) cannot be negative.");
        }

        if (dto.ViewRotationDegrees % 90 != 0)
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"PDF crop recipe view rotation ({dto.ViewRotationDegrees}) must be a multiple of 90 degrees.");
        }

        if (dto.PageBoxPt is null ||
            !double.IsFinite(dto.PageBoxPt.LeftPt) ||
            !double.IsFinite(dto.PageBoxPt.BottomPt) ||
            !double.IsFinite(dto.PageBoxPt.RightPt) ||
            !double.IsFinite(dto.PageBoxPt.TopPt))
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "PDF crop recipe page box coordinates must be present and finite.");
        }

        var box = new PdfBoxPt(
            dto.PageBoxPt.LeftPt,
            dto.PageBoxPt.BottomPt,
            dto.PageBoxPt.RightPt,
            dto.PageBoxPt.TopPt).Normalized();

        if (box.WidthPt <= 0.0 || box.HeightPt <= 0.0)
        {
            return Result.Fail<PdfCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "PDF crop recipe page box must have positive width and height.");
        }

        var parametersResult = FromParametersDto(dto.Parameters);
        if (parametersResult.IsFailure)
        {
            return Result.Fail<PdfCropPreparationRecipe>(parametersResult.Error);
        }

        return Result.Ok(new PdfCropPreparationRecipe(
            dto.PageIndex,
            box,
            dto.ViewRotationDegrees,
            parametersResult.Value));
    }

    public static string Serialize(ImageCropPreparationRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var dto = new ImageRecipeDto
        {
            SchemaVersion = RecipeSchemaVersion,
            Kind = ImageKind,
            OriginalSha256 = recipe.OriginalSha256,
            SourceTransform = new ImageTransformDto
            {
                ExifOrientation = recipe.SourceTransform.ExifOrientation,
                ViewRotationDegrees = recipe.SourceTransform.ViewRotationDegrees,
            },
            ExifOrientedCropPixels = new PixelCropDto
            {
                X = recipe.ExifOrientedCropPixels.X,
                Y = recipe.ExifOrientedCropPixels.Y,
                Width = recipe.ExifOrientedCropPixels.Width,
                Height = recipe.ExifOrientedCropPixels.Height,
            },
            Parameters = ToParametersDto(recipe.Parameters),
        };

        return JsonSerializer.Serialize(dto, SerializerOptions);
    }

    public static Result<ImageCropPreparationRecipe, Diagnostic> DeserializeImageRecipe(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Crop recipe JSON cannot be empty.");
        }

        ImageRecipeDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ImageRecipeDto>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Invalid image crop recipe JSON: {ex.Message}");
        }

        if (dto is null)
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop recipe JSON deserialized to null.");
        }

        if (!string.Equals(dto.SchemaVersion, RecipeSchemaVersion, StringComparison.Ordinal))
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Unsupported crop recipe schema version '{dto.SchemaVersion}'. Expected '{RecipeSchemaVersion}'.");
        }

        if (!string.Equals(dto.Kind, ImageKind, StringComparison.Ordinal))
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                $"Crop recipe kind '{dto.Kind}' does not match expected '{ImageKind}'.");
        }

        if (string.IsNullOrWhiteSpace(dto.OriginalSha256))
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop recipe must include originalSha256.");
        }

        if (dto.SourceTransform is null ||
            !Enum.IsDefined(dto.SourceTransform.ExifOrientation) ||
            dto.SourceTransform.ViewRotationDegrees % 90 != 0)
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop recipe sourceTransform is invalid.");
        }

        if (dto.ExifOrientedCropPixels is null ||
            dto.ExifOrientedCropPixels.X < 0 ||
            dto.ExifOrientedCropPixels.Y < 0 ||
            dto.ExifOrientedCropPixels.Width <= 0 ||
            dto.ExifOrientedCropPixels.Height <= 0)
        {
            return Result.Fail<ImageCropPreparationRecipe>(
                DiagnosticCodes.CropInvalidParameters,
                "Image crop recipe exifOrientedCropPixels must have non-negative origin and positive dimensions.");
        }

        var parametersResult = FromParametersDto(dto.Parameters);
        if (parametersResult.IsFailure)
        {
            return Result.Fail<ImageCropPreparationRecipe>(parametersResult.Error);
        }

        return Result.Ok(new ImageCropPreparationRecipe(
            dto.OriginalSha256,
            new ImageSourceTransform(dto.SourceTransform.ExifOrientation, dto.SourceTransform.ViewRotationDegrees),
            new PixelCropRect(
                dto.ExifOrientedCropPixels.X,
                dto.ExifOrientedCropPixels.Y,
                dto.ExifOrientedCropPixels.Width,
                dto.ExifOrientedCropPixels.Height),
            parametersResult.Value));
    }

    private static ParametersDto ToParametersDto(CropCorrectionParameters parameters)
        => new()
        {
            TargetPdfDpi = parameters.TargetPdfDpi,
            MaxOutputEdgePixels = parameters.MaxOutputEdgePixels,
            DeskewAngleDegrees = parameters.DeskewAngleDegrees,
            PerspectiveQuad = parameters.PerspectiveQuad is { } q
                ? new PerspectiveQuadDto
                {
                    TopLeft = new PointDto { X = q.TopLeft.X, Y = q.TopLeft.Y },
                    TopRight = new PointDto { X = q.TopRight.X, Y = q.TopRight.Y },
                    BottomRight = new PointDto { X = q.BottomRight.X, Y = q.BottomRight.Y },
                    BottomLeft = new PointDto { X = q.BottomLeft.X, Y = q.BottomLeft.Y },
                }
                : null,
            ColorPolicy = parameters.ColorPolicy,
            RoundingPolicy = parameters.RoundingPolicy,
        };

    private static Result<CropCorrectionParameters, Diagnostic> FromParametersDto(ParametersDto? dto)
    {
        if (dto is null)
        {
            return Result.Fail<CropCorrectionParameters>(
                DiagnosticCodes.CropInvalidParameters,
                "Crop recipe must include parameters.");
        }

        PerspectiveQuad? quad = null;
        if (dto.PerspectiveQuad is { } q)
        {
            if (q.TopLeft is null || q.TopRight is null || q.BottomRight is null || q.BottomLeft is null)
            {
                return Result.Fail<CropCorrectionParameters>(
                    DiagnosticCodes.CropInvalidPerspective,
                    "Perspective quad in crop recipe must specify all four corners.");
            }

            quad = new PerspectiveQuad(
                new NormalizedPointD(q.TopLeft.X, q.TopLeft.Y),
                new NormalizedPointD(q.TopRight.X, q.TopRight.Y),
                new NormalizedPointD(q.BottomRight.X, q.BottomRight.Y),
                new NormalizedPointD(q.BottomLeft.X, q.BottomLeft.Y));
        }

        var parameters = new CropCorrectionParameters(
            TargetPdfDpi: dto.TargetPdfDpi,
            MaxOutputEdgePixels: dto.MaxOutputEdgePixels,
            DeskewAngleDegrees: dto.DeskewAngleDegrees,
            PerspectiveQuad: quad,
            ColorPolicy: dto.ColorPolicy,
            RoundingPolicy: dto.RoundingPolicy);

        return parameters.Validate();
    }

    private sealed class PdfRecipeDto
    {
        public string? SchemaVersion { get; set; }
        public string? Kind { get; set; }
        public int PageIndex { get; set; }
        public PdfBoxDto? PageBoxPt { get; set; }
        public int ViewRotationDegrees { get; set; }
        public ParametersDto? Parameters { get; set; }
    }

    private sealed class ImageRecipeDto
    {
        public string? SchemaVersion { get; set; }
        public string? Kind { get; set; }
        public string? OriginalSha256 { get; set; }
        public ImageTransformDto? SourceTransform { get; set; }
        public PixelCropDto? ExifOrientedCropPixels { get; set; }
        public ParametersDto? Parameters { get; set; }
    }

    private sealed class PdfBoxDto
    {
        public double LeftPt { get; set; }
        public double BottomPt { get; set; }
        public double RightPt { get; set; }
        public double TopPt { get; set; }
    }

    private sealed class ImageTransformDto
    {
        public ImageExifOrientation ExifOrientation { get; set; }
        public int ViewRotationDegrees { get; set; }
    }

    private sealed class PixelCropDto
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }

    private sealed class PointDto
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    private sealed class PerspectiveQuadDto
    {
        public PointDto? TopLeft { get; set; }
        public PointDto? TopRight { get; set; }
        public PointDto? BottomRight { get; set; }
        public PointDto? BottomLeft { get; set; }
    }

    private sealed class ParametersDto
    {
        public int TargetPdfDpi { get; set; } = CropCorrectionParameters.DefaultPdfTargetDpi;
        public int? MaxOutputEdgePixels { get; set; } = CropCorrectionParameters.DefaultMaxOutputEdgePixels;
        public double DeskewAngleDegrees { get; set; }
        public PerspectiveQuadDto? PerspectiveQuad { get; set; }
        public CropColorPolicy ColorPolicy { get; set; } = CropColorPolicy.PreserveColor;
        public PixelRoundingPolicy RoundingPolicy { get; set; } = PixelRoundingPolicy.Outward;
    }
}
