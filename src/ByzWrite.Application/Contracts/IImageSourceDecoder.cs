using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// EXIF TIFF orientation tag (<c>0x0112</c>) values describing how raw stored pixels
/// relate to the upright visible image.
/// </summary>
public enum ImageExifOrientation
{
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 3,
    BottomLeft = 4,
    LeftTop = 5,
    RightTop = 6,
    RightBottom = 7,
    LeftBottom = 8,
}

/// <summary>
/// Origin from which a source image snippet was imported for preview and transcription.
/// </summary>
public enum SourceImageOrigin
{
    File = 0,
    Clipboard = 1,
}

/// <summary>
/// Immutable display and crop transform kept separate from <see cref="OriginalImagePayload"/>
/// so EXIF orientation and user view rotation can always be replayed reproducibly from original bytes.
/// </summary>
public sealed record ImageSourceTransform
{
    public ImageSourceTransform(
        ImageExifOrientation exifOrientation = ImageExifOrientation.TopLeft,
        int viewRotationDegrees = 0)
    {
        if (!Enum.IsDefined(exifOrientation))
        {
            throw new ArgumentOutOfRangeException(
                nameof(exifOrientation),
                exifOrientation,
                "Unsupported EXIF orientation value.");
        }

        if (viewRotationDegrees % 90 != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(viewRotationDegrees),
                viewRotationDegrees,
                "View rotation must be a multiple of 90 degrees.");
        }

        ExifOrientation = exifOrientation;
        ViewRotationDegrees = ((viewRotationDegrees % 360) + 360) % 360;
    }

    public static ImageSourceTransform Default { get; } = new(ImageExifOrientation.TopLeft, 0);

    public ImageExifOrientation ExifOrientation { get; init; }

    public int ViewRotationDegrees { get; init; }

    public bool SwapsDimensionsFromExif => ExifOrientation is
        ImageExifOrientation.LeftTop or
        ImageExifOrientation.RightTop or
        ImageExifOrientation.RightBottom or
        ImageExifOrientation.LeftBottom;

    public bool SwapsDimensionsFromViewRotation => ViewRotationDegrees is 90 or 270;

    public bool SwapsRawDimensions => SwapsDimensionsFromExif ^ SwapsDimensionsFromViewRotation;

    public bool IsIdentity => ExifOrientation == ImageExifOrientation.TopLeft && ViewRotationDegrees == 0;

    public (int Width, int Height) GetExifOrientedSize(int rawWidth, int rawHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawHeight);

        return SwapsDimensionsFromExif ? (rawHeight, rawWidth) : (rawWidth, rawHeight);
    }

    public (int Width, int Height) GetDisplayedSize(int rawWidth, int rawHeight)
    {
        var (exifWidth, exifHeight) = GetExifOrientedSize(rawWidth, rawHeight);
        return SwapsDimensionsFromViewRotation ? (exifHeight, exifWidth) : (exifWidth, exifHeight);
    }

    public (double X, double Y) MapRawPointToDisplayed(double rawX, double rawY, int rawWidth, int rawHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawHeight);

        var (ex, ey) = ExifOrientation switch
        {
            ImageExifOrientation.TopLeft => (rawX, rawY),
            ImageExifOrientation.TopRight => (rawWidth - rawX, rawY),
            ImageExifOrientation.BottomRight => (rawWidth - rawX, rawHeight - rawY),
            ImageExifOrientation.BottomLeft => (rawX, rawHeight - rawY),
            ImageExifOrientation.LeftTop => (rawY, rawX),
            ImageExifOrientation.RightTop => (rawHeight - rawY, rawX),
            ImageExifOrientation.RightBottom => (rawHeight - rawY, rawWidth - rawX),
            ImageExifOrientation.LeftBottom => (rawY, rawWidth - rawX),
            _ => throw new InvalidOperationException($"Unsupported EXIF orientation: {ExifOrientation}."),
        };

        var (exifWidth, exifHeight) = GetExifOrientedSize(rawWidth, rawHeight);
        return ViewRotationDegrees switch
        {
            0 => (ex, ey),
            90 => (exifHeight - ey, ex),
            180 => (exifWidth - ex, exifHeight - ey),
            270 => (ey, exifWidth - ex),
            _ => throw new InvalidOperationException($"Unsupported view rotation: {ViewRotationDegrees}."),
        };
    }

    public (double X, double Y) MapDisplayedPointToRaw(double displayX, double displayY, int rawWidth, int rawHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawHeight);

        var (exifWidth, exifHeight) = GetExifOrientedSize(rawWidth, rawHeight);
        var (ex, ey) = ViewRotationDegrees switch
        {
            0 => (displayX, displayY),
            90 => (displayY, exifHeight - displayX),
            180 => (exifWidth - displayX, exifHeight - displayY),
            270 => (exifWidth - displayY, displayX),
            _ => throw new InvalidOperationException($"Unsupported view rotation: {ViewRotationDegrees}."),
        };

        return ExifOrientation switch
        {
            ImageExifOrientation.TopLeft => (ex, ey),
            ImageExifOrientation.TopRight => (rawWidth - ex, ey),
            ImageExifOrientation.BottomRight => (rawWidth - ex, rawHeight - ey),
            ImageExifOrientation.BottomLeft => (ex, rawHeight - ey),
            ImageExifOrientation.LeftTop => (ey, ex),
            ImageExifOrientation.RightTop => (ey, rawHeight - ex),
            ImageExifOrientation.RightBottom => (rawWidth - ey, rawHeight - ex),
            ImageExifOrientation.LeftBottom => (rawWidth - ey, ex),
            _ => throw new InvalidOperationException($"Unsupported EXIF orientation: {ExifOrientation}."),
        };
    }

    public ImageSourceTransform WithViewRotationClockwise()
        => new(ExifOrientation, (ViewRotationDegrees + 90) % 360);

    public ImageSourceTransform WithResetViewRotation()
        => new(ExifOrientation, 0);
}

/// <summary>
/// Immutable original encoded bytes and raw pixel dimensions of an imported photo or clipboard image.
/// Retained untouched alongside <see cref="ImageSourceTransform"/> for reproducible crops.
/// </summary>
public sealed record OriginalImagePayload
{
    public OriginalImagePayload(
        string sourceName,
        SourceImageOrigin origin,
        string mediaType,
        int rawPixelWidth,
        int rawPixelHeight,
        ImmutableArray<byte> originalBytes,
        string? sourceFilePath = null,
        string? sha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawPixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rawPixelHeight);

        var normalizedBytes = originalBytes.IsDefault ? ImmutableArray<byte>.Empty : originalBytes;
        if (normalizedBytes.IsEmpty)
        {
            throw new ArgumentException("Original image bytes cannot be empty.", nameof(originalBytes));
        }

        SourceName = sourceName.Trim();
        SourceFilePath = string.IsNullOrWhiteSpace(sourceFilePath) ? null : sourceFilePath.Trim();
        Origin = origin;
        MediaType = mediaType.Trim().ToLowerInvariant();
        RawPixelWidth = rawPixelWidth;
        RawPixelHeight = rawPixelHeight;
        OriginalBytes = normalizedBytes;
        Sha256 = string.IsNullOrWhiteSpace(sha256)
            ? ProjectAssetPayload.ComputeSha256Hex(normalizedBytes.AsSpan())
            : sha256.Trim().ToLowerInvariant();
    }

    public string SourceName { get; init; }

    public string? SourceFilePath { get; init; }

    public SourceImageOrigin Origin { get; init; }

    public string MediaType { get; init; }

    public int RawPixelWidth { get; init; }

    public int RawPixelHeight { get; init; }

    public ImmutableArray<byte> OriginalBytes { get; init; }

    public string Sha256 { get; init; }

    public bool Equals(OriginalImagePayload? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SourceName, other.SourceName, StringComparison.Ordinal)
            && string.Equals(SourceFilePath, other.SourceFilePath, StringComparison.Ordinal)
            && Origin == other.Origin
            && string.Equals(MediaType, other.MediaType, StringComparison.Ordinal)
            && RawPixelWidth == other.RawPixelWidth
            && RawPixelHeight == other.RawPixelHeight
            && string.Equals(Sha256, other.Sha256, StringComparison.Ordinal)
            && OriginalBytes.AsSpan().SequenceEqual(other.OriginalBytes.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SourceName, StringComparer.Ordinal);
        hash.Add(SourceFilePath, StringComparer.Ordinal);
        hash.Add(Origin);
        hash.Add(MediaType, StringComparer.Ordinal);
        hash.Add(RawPixelWidth);
        hash.Add(RawPixelHeight);
        hash.Add(Sha256, StringComparer.Ordinal);
        hash.AddBytes(OriginalBytes.AsSpan());
        return hash.ToHashCode();
    }
}

/// <summary>
/// Immutable result of decoding and orienting a source image for preview while keeping
/// the untouched <see cref="Original"/> payload and <see cref="Transform"/> separate.
/// </summary>
public sealed record DecodedSourceImage
{
    public DecodedSourceImage(
        OriginalImagePayload original,
        ImageSourceTransform transform,
        ImmutableArray<byte> displayPngBytes,
        int displayedPixelWidth,
        int displayedPixelHeight)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(transform);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayedPixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayedPixelHeight);

        var normalizedPng = displayPngBytes.IsDefault ? ImmutableArray<byte>.Empty : displayPngBytes;
        if (normalizedPng.IsEmpty)
        {
            throw new ArgumentException("Display PNG bytes cannot be empty.", nameof(displayPngBytes));
        }

        Original = original;
        Transform = transform;
        DisplayPngBytes = normalizedPng;
        DisplayedPixelWidth = displayedPixelWidth;
        DisplayedPixelHeight = displayedPixelHeight;
    }

    public OriginalImagePayload Original { get; init; }

    public ImageSourceTransform Transform { get; init; }

    public ImmutableArray<byte> DisplayPngBytes { get; init; }

    public int DisplayedPixelWidth { get; init; }

    public int DisplayedPixelHeight { get; init; }

    public bool Equals(DecodedSourceImage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Equals(Original, other.Original)
            && Equals(Transform, other.Transform)
            && DisplayedPixelWidth == other.DisplayedPixelWidth
            && DisplayedPixelHeight == other.DisplayedPixelHeight
            && DisplayPngBytes.AsSpan().SequenceEqual(other.DisplayPngBytes.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Original);
        hash.Add(Transform);
        hash.Add(DisplayedPixelWidth);
        hash.Add(DisplayedPixelHeight);
        hash.AddBytes(DisplayPngBytes.AsSpan());
        return hash.ToHashCode();
    }
}

/// <summary>
/// Decodes PNG/JPEG photos and clipboard snippets with EXIF-correct orientation while preserving
/// original encoded bytes and transform metadata separately for reproducible crops.
/// </summary>
public interface IImageSourceDecoder
{
    Result<DecodedSourceImage, Diagnostic> LoadFromFile(string filePath, long? maxBytes = null);

    Result<DecodedSourceImage, Diagnostic> LoadFromBytes(
        ReadOnlySpan<byte> originalBytes,
        string sourceName,
        SourceImageOrigin origin = SourceImageOrigin.File,
        string? sourceFilePath = null,
        int viewRotationDegrees = 0,
        long? maxBytes = null);

    Result<DecodedSourceImage, Diagnostic> RenderTransformed(
        OriginalImagePayload original,
        ImageSourceTransform transform);
}
