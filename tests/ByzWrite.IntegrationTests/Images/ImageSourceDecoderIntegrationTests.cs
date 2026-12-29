using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Images;
using ByzWrite.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Images;

public sealed class ImageSourceDecoderIntegrationTests
{
    private const int UprightWidth = 48;
    private const int UprightHeight = 80;

    private static readonly SKColor TopLeftRed = new(220, 24, 24);
    private static readonly SKColor TopRightGreen = new(24, 200, 32);
    private static readonly SKColor BottomLeftBlue = new(24, 48, 220);
    private static readonly SKColor BottomRightYellow = new(235, 220, 24);

    [Fact]
    public void CompositionRoot_registers_SkiaImageSourceDecoder_and_preserves_SkiaImageAssetLoader()
    {
        using var provider = CompositionRoot.BuildServiceProvider();

        var decoder = provider.GetRequiredService<IImageSourceDecoder>();
        var assetLoader = provider.GetRequiredService<IImageAssetLoader>();

        Assert.IsType<SkiaImageSourceDecoder>(decoder);
        Assert.IsType<SkiaImageAssetLoader>(assetLoader);
    }

    [Theory]
    [InlineData(ImageExifOrientation.TopLeft)]
    [InlineData(ImageExifOrientation.TopRight)]
    [InlineData(ImageExifOrientation.BottomRight)]
    [InlineData(ImageExifOrientation.BottomLeft)]
    [InlineData(ImageExifOrientation.LeftTop)]
    [InlineData(ImageExifOrientation.RightTop)]
    [InlineData(ImageExifOrientation.RightBottom)]
    [InlineData(ImageExifOrientation.LeftBottom)]
    public void Rotated_jpeg_displays_with_exact_exif_orientation_and_preserves_red_ink_and_original_bytes(
        ImageExifOrientation orientation)
    {
        var tempDir = CreateTempDir();
        try
        {
            var jpegBytes = CreateOrientedQuadrantJpeg(UprightWidth, UprightHeight, orientation);
            var jpegPath = Path.Combine(tempDir, $"oriented_{(int)orientation}.jpg");
            File.WriteAllBytes(jpegPath, jpegBytes);

            var decoder = new SkiaImageSourceDecoder();
            var result = decoder.LoadFromFile(jpegPath);

            Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);
            var decoded = result.Value;

            Assert.Equal(orientation, decoded.Transform.ExifOrientation);
            Assert.Equal(0, decoded.Transform.ViewRotationDegrees);
            Assert.Equal(UprightWidth, decoded.DisplayedPixelWidth);
            Assert.Equal(UprightHeight, decoded.DisplayedPixelHeight);

            var expectedSwapped = decoded.Transform.SwapsDimensionsFromExif;
            Assert.Equal(expectedSwapped ? UprightHeight : UprightWidth, decoded.Original.RawPixelWidth);
            Assert.Equal(expectedSwapped ? UprightWidth : UprightHeight, decoded.Original.RawPixelHeight);
            Assert.Equal("image/jpeg", decoded.Original.MediaType);
            Assert.Equal(SourceImageOrigin.File, decoded.Original.Origin);
            Assert.True(decoded.Original.OriginalBytes.AsSpan().SequenceEqual(jpegBytes));

            using var displayed = SKBitmap.Decode(decoded.DisplayPngBytes.AsSpan());
            Assert.NotNull(displayed);
            Assert.Equal(UprightWidth, displayed.Width);
            Assert.Equal(UprightHeight, displayed.Height);

            AssertColorClose(TopLeftRed, displayed.GetPixel(UprightWidth / 4, UprightHeight / 4), "TopLeft Red");
            AssertColorClose(TopRightGreen, displayed.GetPixel((UprightWidth * 3) / 4, UprightHeight / 4), "TopRight Green");
            AssertColorClose(BottomLeftBlue, displayed.GetPixel(UprightWidth / 4, (UprightHeight * 3) / 4), "BottomLeft Blue");
            AssertColorClose(BottomRightYellow, displayed.GetPixel((UprightWidth * 3) / 4, (UprightHeight * 3) / 4), "BottomRight Yellow");
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public void Png_file_and_clipboard_bytes_decode_and_round_trip_original_bytes_and_transform()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pngBytes = CreateUprightQuadrantPng(UprightWidth, UprightHeight);
            var pngPath = Path.Combine(tempDir, "snippet.png");
            File.WriteAllBytes(pngPath, pngBytes);

            var decoder = new SkiaImageSourceDecoder();

            var fileResult = decoder.LoadFromFile(pngPath);
            Assert.True(fileResult.IsSuccess);
            Assert.Equal(SourceImageOrigin.File, fileResult.Value.Original.Origin);
            Assert.Equal("image/png", fileResult.Value.Original.MediaType);
            Assert.True(fileResult.Value.Original.OriginalBytes.AsSpan().SequenceEqual(pngBytes));

            var clipResult = decoder.LoadFromBytes(pngBytes, "clipboard-snippet.png", SourceImageOrigin.Clipboard);
            Assert.True(clipResult.IsSuccess);
            Assert.Equal(SourceImageOrigin.Clipboard, clipResult.Value.Original.Origin);
            Assert.Equal(UprightWidth, clipResult.Value.DisplayedPixelWidth);
            Assert.Equal(UprightHeight, clipResult.Value.DisplayedPixelHeight);
            Assert.True(clipResult.Value.Original.OriginalBytes.AsSpan().SequenceEqual(pngBytes));

            // Round-trip a rotated JPEG + non-zero view rotation through JSON serialization and RenderTransformed.
            var rotatedJpegBytes = CreateOrientedQuadrantJpeg(UprightWidth, UprightHeight, ImageExifOrientation.RightTop);
            var loaded = decoder.LoadFromBytes(rotatedJpegBytes, "photo.jpg", SourceImageOrigin.Clipboard, viewRotationDegrees: 90);
            Assert.True(loaded.IsSuccess);
            Assert.Equal(ImageExifOrientation.RightTop, loaded.Value.Transform.ExifOrientation);
            Assert.Equal(90, loaded.Value.Transform.ViewRotationDegrees);
            Assert.Equal(UprightHeight, loaded.Value.DisplayedPixelWidth);
            Assert.Equal(UprightWidth, loaded.Value.DisplayedPixelHeight);

            var transformJson = JsonSerializer.Serialize(loaded.Value.Transform);
            var restoredTransform = JsonSerializer.Deserialize<ImageSourceTransform>(transformJson);
            Assert.NotNull(restoredTransform);
            Assert.Equal(loaded.Value.Transform, restoredTransform);

            var restoredPayload = new OriginalImagePayload(
                loaded.Value.Original.SourceName,
                loaded.Value.Original.Origin,
                loaded.Value.Original.MediaType,
                loaded.Value.Original.RawPixelWidth,
                loaded.Value.Original.RawPixelHeight,
                ImmutableArray.Create(loaded.Value.Original.OriginalBytes.ToArray()));

            var replayed = decoder.RenderTransformed(restoredPayload, restoredTransform);
            Assert.True(replayed.IsSuccess);
            Assert.Equal(loaded.Value.Original.Sha256, replayed.Value.Original.Sha256);
            Assert.True(replayed.Value.Original.OriginalBytes.AsSpan().SequenceEqual(rotatedJpegBytes));
            Assert.Equal(loaded.Value.Transform, replayed.Value.Transform);
            Assert.True(replayed.Value.DisplayPngBytes.AsSpan().SequenceEqual(loaded.Value.DisplayPngBytes.AsSpan()));
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public void Invalid_missing_empty_oversized_and_unsupported_images_return_expected_diagnostics()
    {
        var tempDir = CreateTempDir();
        try
        {
            var decoder = new SkiaImageSourceDecoder();

            var missing = decoder.LoadFromFile(Path.Combine(tempDir, "missing.png"));
            Assert.True(missing.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageFileNotFound, missing.Error.Code);

            var emptyBytes = decoder.LoadFromBytes([], "empty.png");
            Assert.True(emptyBytes.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageDecodeFailed, emptyBytes.Error.Code);

            var corrupt = decoder.LoadFromBytes(Encoding.ASCII.GetBytes("not an image"), "corrupt.jpg");
            Assert.True(corrupt.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageUnsupportedFormat, corrupt.Error.Code);

            var bmpBytes = CreateBmpBytes(16, 16);
            var bmpResult = decoder.LoadFromBytes(bmpBytes, "unsupported.bmp");
            Assert.True(bmpResult.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageUnsupportedFormat, bmpResult.Error.Code);

            var pngBytes = CreateUprightQuadrantPng(16, 16);
            var oversized = decoder.LoadFromBytes(pngBytes, "big.png", maxBytes: 8);
            Assert.True(oversized.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageTooLarge, oversized.Error.Code);

            var badRotation = decoder.LoadFromBytes(pngBytes, "bad.png", viewRotationDegrees: 45);
            Assert.True(badRotation.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageDecodeFailed, badRotation.Error.Code);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public void Decorative_image_asset_loader_flow_remains_available_alongside_source_decoder()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pngPath = Path.Combine(tempDir, "ornament.png");
            File.WriteAllBytes(pngPath, CreateUprightQuadrantPng(32, 32));

            using var provider = CompositionRoot.BuildServiceProvider();
            var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;
            var assetLoader = provider.GetRequiredService<IImageAssetLoader>();
            var decoder = provider.GetRequiredService<IImageSourceDecoder>();

            using var workspace = ProjectDocumentWorkspace.CreateNew("Test", catalog);

            var sourceResult = decoder.LoadFromFile(pngPath);
            Assert.True(sourceResult.IsSuccess);

            var decorativeResult = workspace.ImportImageFromFile(pngPath, assetLoader, insertAsDecorationBlock: true);
            Assert.True(decorativeResult.IsSuccess);
            Assert.Single(workspace.PackageAssets);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    internal static byte[] CreateUprightQuadrantPng(int width, int height)
    {
        using var bitmap = CreateUprightQuadrantBitmap(width, height);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    internal static byte[] CreateOrientedQuadrantJpeg(int uprightWidth, int uprightHeight, ImageExifOrientation orientation)
    {
        using var upright = CreateUprightQuadrantBitmap(uprightWidth, uprightHeight);
        var transform = new ImageSourceTransform(orientation, 0);
        var (rawWidth, rawHeight) = transform.GetExifOrientedSize(uprightWidth, uprightHeight);

        using var raw = new SKBitmap(new SKImageInfo(rawWidth, rawHeight, SKColorType.Rgba8888, SKAlphaType.Premul));
        for (var ry = 0; ry < rawHeight; ry++)
        {
            for (var rx = 0; rx < rawWidth; rx++)
            {
                var (ux, uy) = transform.MapRawPointToDisplayed(rx + 0.5, ry + 0.5, rawWidth, rawHeight);
                var sx = Math.Clamp((int)Math.Floor(ux), 0, uprightWidth - 1);
                var sy = Math.Clamp((int)Math.Floor(uy), 0, uprightHeight - 1);
                raw.SetPixel(rx, ry, upright.GetPixel(sx, sy));
            }
        }

        using var image = SKImage.FromBitmap(raw);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        return InjectExifOrientation(encoded.ToArray(), orientation);
    }

    private static SKBitmap CreateUprightQuadrantBitmap(int width, int height)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        var midX = width / 2f;
        var midY = height / 2f;

        using var red = new SKPaint { Color = TopLeftRed };
        using var green = new SKPaint { Color = TopRightGreen };
        using var blue = new SKPaint { Color = BottomLeftBlue };
        using var yellow = new SKPaint { Color = BottomRightYellow };

        canvas.DrawRect(0, 0, midX, midY, red);
        canvas.DrawRect(midX, 0, width - midX, midY, green);
        canvas.DrawRect(0, midY, midX, height - midY, blue);
        canvas.DrawRect(midX, midY, width - midX, height - midY, yellow);
        canvas.Flush();
        return bitmap;
    }

    private static byte[] InjectExifOrientation(byte[] jpegBytes, ImageExifOrientation orientation)
    {
        Assert.True(jpegBytes.Length >= 2 && jpegBytes[0] == 0xFF && jpegBytes[1] == 0xD8);

        // APP1 segment: FF E1 <len=0x0022 (34 bytes)> "Exif\0\0" + little-endian TIFF header + 1 IFD0 entry (tag 0x0112).
        byte[] app1 =
        [
            0xFF, 0xE1, 0x00, 0x22,
            0x45, 0x78, 0x69, 0x66, 0x00, 0x00,
            0x49, 0x49, 0x2A, 0x00,
            0x08, 0x00, 0x00, 0x00,
            0x01, 0x00,
            0x12, 0x01,
            0x03, 0x00,
            0x01, 0x00, 0x00, 0x00,
            (byte)orientation, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];

        var output = new byte[jpegBytes.Length + app1.Length];
        output[0] = jpegBytes[0];
        output[1] = jpegBytes[1];
        Buffer.BlockCopy(app1, 0, output, 2, app1.Length);
        Buffer.BlockCopy(jpegBytes, 2, output, 2 + app1.Length, jpegBytes.Length - 2);
        return output;
    }

    private static byte[] CreateBmpBytes(int width, int height)
    {
        var rowStride = ((width * 3) + 3) & ~3;
        var pixelBytes = rowStride * height;
        var fileSize = 54 + pixelBytes;
        var bytes = new byte[fileSize];
        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        BitConverter.GetBytes(fileSize).CopyTo(bytes, 2);
        BitConverter.GetBytes(54).CopyTo(bytes, 10);
        BitConverter.GetBytes(40).CopyTo(bytes, 14);
        BitConverter.GetBytes(width).CopyTo(bytes, 18);
        BitConverter.GetBytes(height).CopyTo(bytes, 22);
        BitConverter.GetBytes((short)1).CopyTo(bytes, 26);
        BitConverter.GetBytes((short)24).CopyTo(bytes, 28);
        return bytes;
    }

    private static void AssertColorClose(SKColor expected, SKColor actual, string label, int tolerance = 25)
    {
        var dr = Math.Abs(expected.Red - actual.Red);
        var dg = Math.Abs(expected.Green - actual.Green);
        var db = Math.Abs(expected.Blue - actual.Blue);
        Assert.True(
            dr <= tolerance && dg <= tolerance && db <= tolerance,
            $"{label}: expected RGB({expected.Red},{expected.Green},{expected.Blue}) but got RGB({actual.Red},{actual.Green},{actual.Blue}).");
    }

    private static string CreateTempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), $"byzwrite-s10-2-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDir(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}
