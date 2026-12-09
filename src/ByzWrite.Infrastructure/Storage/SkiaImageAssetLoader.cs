using System.Collections.Immutable;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Decodes and validates image files (<c>PNG</c>, <c>JPEG</c>, <c>WEBP</c>, <c>BMP</c>, <c>GIF</c>)
/// using <see cref="SKCodec"/> for portable embedding inside <c>.psbook</c> packages.
/// </summary>
public sealed class SkiaImageAssetLoader : IImageAssetLoader
{
    public Result<ImageAssetImportData, Diagnostic> LoadFromFile(string filePath, long? maxBytes = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                "Image file path cannot be empty.");
        }

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Image file not found: '{fullPath}'.",
                fullPath);
        }

        var effectiveLimit = maxBytes ?? ProjectArchiveLimits.Default.MaxSingleAssetBytes;
        try
        {
            var info = new FileInfo(fullPath);
            if (info.Length <= 0)
            {
                return Result.Fail<ImageAssetImportData>(
                    DiagnosticCodes.AssetImageLoadFailed,
                    $"Image file '{fullPath}' is empty.",
                    fullPath);
            }

            if (info.Length > effectiveLimit)
            {
                return Result.Fail<ImageAssetImportData>(
                    DiagnosticCodes.PackageResourceLimitExceeded,
                    $"Image file '{fullPath}' ({info.Length} bytes) exceeds maximum allowed asset size ({effectiveLimit} bytes).",
                    fullPath);
            }

            var bytes = File.ReadAllBytes(fullPath);
            return LoadFromBytes(bytes, Path.GetFileName(fullPath), effectiveLimit);
        }
        catch (IOException ex)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Failed to read image file '{fullPath}': {ex.Message}",
                fullPath);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Access denied reading image file '{fullPath}': {ex.Message}",
                fullPath);
        }
        catch (NotSupportedException ex)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Unsupported image path '{fullPath}': {ex.Message}",
                fullPath);
        }
    }

    public Result<ImageAssetImportData, Diagnostic> LoadFromBytes(
        ReadOnlySpan<byte> bytes,
        string fileName,
        long? maxBytes = null)
    {
        var effectiveName = string.IsNullOrWhiteSpace(fileName) ? "image" : Path.GetFileName(fileName.Trim());
        var effectiveLimit = maxBytes ?? ProjectArchiveLimits.Default.MaxSingleAssetBytes;

        if (bytes.IsEmpty)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Image '{effectiveName}' cannot be empty.",
                effectiveName);
        }

        if (bytes.Length > effectiveLimit)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.PackageResourceLimitExceeded,
                $"Image '{effectiveName}' ({bytes.Length} bytes) exceeds maximum allowed asset size ({effectiveLimit} bytes).",
                effectiveName);
        }

        var byteArray = bytes.ToArray();
        using var memoryStream = new SKMemoryStream(byteArray);
        using var codec = SKCodec.Create(memoryStream);
        if (codec is null)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetUnsupportedImageFormat,
                $"File '{effectiveName}' is not a supported or valid image format.",
                effectiveName);
        }

        var mediaType = MapMediaType(codec.EncodedFormat);
        if (mediaType is null)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetUnsupportedImageFormat,
                $"Image format '{codec.EncodedFormat}' in '{effectiveName}' is not supported. Supported formats: PNG, JPEG, WEBP, BMP, GIF.",
                effectiveName);
        }

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0)
        {
            return Result.Fail<ImageAssetImportData>(
                DiagnosticCodes.AssetImageLoadFailed,
                $"Image '{effectiveName}' has invalid dimensions ({info.Width}x{info.Height}).",
                effectiveName);
        }

        var (widthPt, heightPt) = ImageAssetImportData.ComputeFittedDimensionsPt(
            info.Width,
            info.Height,
            maxWidthPt: 240.0,
            maxHeightPt: 240.0);

        return Result.Ok(new ImageAssetImportData(
            effectiveName,
            mediaType,
            info.Width,
            info.Height,
            widthPt,
            heightPt,
            ImmutableArray.Create(byteArray)));
    }

    private static string? MapMediaType(SKEncodedImageFormat format)
        => format switch
        {
            SKEncodedImageFormat.Png => "image/png",
            SKEncodedImageFormat.Jpeg => "image/jpeg",
            SKEncodedImageFormat.Webp => "image/webp",
            SKEncodedImageFormat.Bmp => "image/bmp",
            SKEncodedImageFormat.Gif => "image/gif",
            _ => null,
        };
}
