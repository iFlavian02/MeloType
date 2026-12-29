using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Images;

/// <summary>
/// Decodes PNG and JPEG source images via <see cref="SKCodec"/> with explicit EXIF orientation
/// and user view rotation transforms, retaining original encoded bytes untouched.
/// </summary>
public sealed class SkiaImageSourceDecoder : IImageSourceDecoder
{
    public const long DefaultMaxBytes = ProjectArchiveLimits.DefaultMaxSingleAssetBytes;
    public const long MaxDecodedPixelCount = 100_000_000L;

    public Result<DecodedSourceImage, Diagnostic> LoadFromFile(string filePath, long? maxBytes = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageFileNotFound,
                "Image file path cannot be empty.");
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(filePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Invalid image file path: {ex.Message}");
        }

        if (Directory.Exists(fullPath))
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Path '{fullPath}' is a directory, not an image file.",
                fullPath);
        }

        if (!File.Exists(fullPath))
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageFileNotFound,
                $"Image file not found: '{fullPath}'.",
                fullPath);
        }

        var effectiveLimit = maxBytes ?? DefaultMaxBytes;
        try
        {
            var info = new FileInfo(fullPath);
            if (info.Length <= 0)
            {
                return Result.Fail<DecodedSourceImage>(
                    DiagnosticCodes.ImageDecodeFailed,
                    $"Image file '{fullPath}' is empty.",
                    fullPath);
            }

            if (info.Length > effectiveLimit)
            {
                return Result.Fail<DecodedSourceImage>(
                    DiagnosticCodes.ImageTooLarge,
                    $"Image file '{fullPath}' ({info.Length} bytes) exceeds maximum allowed size ({effectiveLimit} bytes).",
                    fullPath);
            }

            var bytes = File.ReadAllBytes(fullPath);
            return LoadFromBytes(
                bytes,
                Path.GetFileName(fullPath),
                SourceImageOrigin.File,
                fullPath,
                viewRotationDegrees: 0,
                maxBytes: effectiveLimit);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageAccessDenied,
                $"Access denied reading image file '{fullPath}': {ex.Message}",
                fullPath);
        }
        catch (IOException ex)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to read image file '{fullPath}': {ex.Message}",
                fullPath);
        }
        catch (NotSupportedException ex)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Unsupported image path '{fullPath}': {ex.Message}",
                fullPath);
        }
    }

    public Result<DecodedSourceImage, Diagnostic> LoadFromBytes(
        ReadOnlySpan<byte> originalBytes,
        string sourceName,
        SourceImageOrigin origin = SourceImageOrigin.File,
        string? sourceFilePath = null,
        int viewRotationDegrees = 0,
        long? maxBytes = null)
    {
        var effectiveName = string.IsNullOrWhiteSpace(sourceName) ? "image" : Path.GetFileName(sourceName.Trim());
        var effectiveLimit = maxBytes ?? DefaultMaxBytes;

        if (viewRotationDegrees % 90 != 0)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"View rotation ({viewRotationDegrees}) must be a multiple of 90 degrees.",
                effectiveName);
        }

        if (originalBytes.IsEmpty)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Image '{effectiveName}' cannot be empty.",
                effectiveName);
        }

        if (originalBytes.Length > effectiveLimit)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageTooLarge,
                $"Image '{effectiveName}' ({originalBytes.Length} bytes) exceeds maximum allowed size ({effectiveLimit} bytes).",
                effectiveName);
        }

        var rawBytes = originalBytes.ToArray();
        using var memoryStream = new SKMemoryStream(rawBytes);
        using var codec = SKCodec.Create(memoryStream);
        if (codec is null)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"File '{effectiveName}' is not a supported or valid PNG/JPEG image.",
                effectiveName);
        }

        var mediaType = MapSupportedMediaType(codec.EncodedFormat);
        if (mediaType is null)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"Image format '{codec.EncodedFormat}' in '{effectiveName}' is not supported. Supported formats: PNG, JPEG.",
                effectiveName);
        }

        var rawWidth = codec.Info.Width;
        var rawHeight = codec.Info.Height;
        if (rawWidth <= 0 || rawHeight <= 0)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Image '{effectiveName}' has invalid dimensions ({rawWidth}x{rawHeight}).",
                effectiveName);
        }

        if ((long)rawWidth * rawHeight > MaxDecodedPixelCount)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Image '{effectiveName}' ({rawWidth}x{rawHeight}) exceeds maximum decoded pixel limit ({MaxDecodedPixelCount}).",
                effectiveName);
        }

        var exifOrientation = MapExifOrientation(codec.EncodedOrigin);
        var transform = new ImageSourceTransform(exifOrientation, viewRotationDegrees);
        var payload = new OriginalImagePayload(
            effectiveName,
            origin,
            mediaType,
            rawWidth,
            rawHeight,
            ImmutableArray.Create(rawBytes),
            sourceFilePath);

        return RenderWithCodec(codec, payload, transform, effectiveName);
    }

    public Result<DecodedSourceImage, Diagnostic> RenderTransformed(
        OriginalImagePayload original,
        ImageSourceTransform transform)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(transform);

        var rawBytes = original.OriginalBytes.ToArray();
        using var memoryStream = new SKMemoryStream(rawBytes);
        using var codec = SKCodec.Create(memoryStream);
        if (codec is null)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"Original image '{original.SourceName}' is not a valid PNG/JPEG image.",
                original.SourceName);
        }

        var mediaType = MapSupportedMediaType(codec.EncodedFormat);
        if (mediaType is null)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageUnsupportedFormat,
                $"Image format '{codec.EncodedFormat}' in '{original.SourceName}' is not supported. Supported formats: PNG, JPEG.",
                original.SourceName);
        }

        if (codec.Info.Width != original.RawPixelWidth || codec.Info.Height != original.RawPixelHeight)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Decoded dimensions ({codec.Info.Width}x{codec.Info.Height}) do not match payload dimensions ({original.RawPixelWidth}x{original.RawPixelHeight}).",
                original.SourceName);
        }

        if ((long)codec.Info.Width * codec.Info.Height > MaxDecodedPixelCount)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Image '{original.SourceName}' exceeds maximum decoded pixel limit ({MaxDecodedPixelCount}).",
                original.SourceName);
        }

        return RenderWithCodec(codec, original, transform, original.SourceName);
    }

    private static Result<DecodedSourceImage, Diagnostic> RenderWithCodec(
        SKCodec codec,
        OriginalImagePayload payload,
        ImageSourceTransform transform,
        string sourceName)
    {
        var rawWidth = codec.Info.Width;
        var rawHeight = codec.Info.Height;
        var decodeInfo = new SKImageInfo(rawWidth, rawHeight, SKColorType.Rgba8888, SKAlphaType.Premul);

        using var rawBitmap = new SKBitmap(decodeInfo);
        var codecResult = codec.GetPixels(decodeInfo, rawBitmap.GetPixels());
        if (codecResult != SKCodecResult.Success)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to decode pixels for '{sourceName}' ({codecResult}).",
                sourceName);
        }

        var (exifWidth, exifHeight) = transform.GetExifOrientedSize(rawWidth, rawHeight);
        var (displayWidth, displayHeight) = transform.GetDisplayedSize(rawWidth, rawHeight);

        var exifMatrix = BuildExifMatrix(transform.ExifOrientation, rawWidth, rawHeight);
        var viewMatrix = BuildViewRotationMatrix(transform.ViewRotationDegrees, exifWidth, exifHeight);
        var combined = SKMatrix.Concat(viewMatrix, exifMatrix);

        var displayInfo = new SKImageInfo(displayWidth, displayHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var displayBitmap = new SKBitmap(displayInfo);
        using (var canvas = new SKCanvas(displayBitmap))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.SetMatrix(combined);
            canvas.DrawBitmap(rawBitmap, 0, 0);
            canvas.Flush();
        }

        using var image = SKImage.FromBitmap(displayBitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        if (encoded is null || encoded.Size <= 0)
        {
            return Result.Fail<DecodedSourceImage>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to encode display preview PNG for '{sourceName}'.",
                sourceName);
        }

        return Result.Ok(new DecodedSourceImage(
            payload,
            transform,
            ImmutableArray.Create(encoded.ToArray()),
            displayWidth,
            displayHeight));
    }

    internal static string? MapSupportedMediaType(SKEncodedImageFormat format)
        => format switch
        {
            SKEncodedImageFormat.Png => "image/png",
            SKEncodedImageFormat.Jpeg => "image/jpeg",
            _ => null,
        };

    private static ImageExifOrientation MapExifOrientation(SKEncodedOrigin origin)
        => origin switch
        {
            SKEncodedOrigin.TopLeft => ImageExifOrientation.TopLeft,
            SKEncodedOrigin.TopRight => ImageExifOrientation.TopRight,
            SKEncodedOrigin.BottomRight => ImageExifOrientation.BottomRight,
            SKEncodedOrigin.BottomLeft => ImageExifOrientation.BottomLeft,
            SKEncodedOrigin.LeftTop => ImageExifOrientation.LeftTop,
            SKEncodedOrigin.RightTop => ImageExifOrientation.RightTop,
            SKEncodedOrigin.RightBottom => ImageExifOrientation.RightBottom,
            SKEncodedOrigin.LeftBottom => ImageExifOrientation.LeftBottom,
            _ => ImageExifOrientation.TopLeft,
        };

    internal static SKMatrix BuildExifMatrix(ImageExifOrientation orientation, int width, int height)
        => orientation switch
        {
            ImageExifOrientation.TopLeft => new SKMatrix(1, 0, 0, 0, 1, 0, 0, 0, 1),
            ImageExifOrientation.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            ImageExifOrientation.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            ImageExifOrientation.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            ImageExifOrientation.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            ImageExifOrientation.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
            ImageExifOrientation.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
            ImageExifOrientation.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, null),
        };

    internal static SKMatrix BuildViewRotationMatrix(int viewRotationDegrees, int exifWidth, int exifHeight)
        => viewRotationDegrees switch
        {
            0 => new SKMatrix(1, 0, 0, 0, 1, 0, 0, 0, 1),
            90 => new SKMatrix(0, -1, exifHeight, 1, 0, 0, 0, 0, 1),
            180 => new SKMatrix(-1, 0, exifWidth, 0, -1, exifHeight, 0, 0, 1),
            270 => new SKMatrix(0, 1, 0, -1, 0, exifWidth, 0, 0, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(viewRotationDegrees), viewRotationDegrees, null),
        };
}
