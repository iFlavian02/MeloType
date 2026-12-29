using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Results;
using ByzWrite.Infrastructure.Images;
using ByzWrite.Infrastructure.Pdf;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Selection;

public sealed class SourceSelectionPixelIntegrationTests
{
    private static readonly PdfBoxPt MediaBox = new(0, 0, 600, 800);
    private static readonly PdfBoxPt CropBox = new(50, 100, 450, 700); // 400 x 600 pt

    // Asymmetric colored markers inside CropBox (PDF user-space bottom-left origin).
    private static readonly PdfBoxPt RedTargetBox = new(90, 470, 210, 610);     // upper-left quadrant
    private static readonly PdfBoxPt GreenMarkerBox = new(290, 470, 410, 610);  // upper-right
    private static readonly PdfBoxPt BlueMarkerBox = new(90, 170, 210, 310);    // lower-left
    private static readonly PdfBoxPt YellowMarkerBox = new(290, 170, 410, 310); // lower-right

    private static readonly SKColor ByzantineRed = new(210, 28, 36);
    private static readonly SKColor MarkerGreen = new(24, 180, 48);
    private static readonly SKColor MarkerBlue = new(28, 56, 210);
    private static readonly SKColor MarkerYellow = new(235, 215, 24);

    [Fact]
    public async Task Pdf_crop_pixels_extract_identical_red_passage_across_zooms_dpis_CropBox_and_all_rotations()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "selection-fixture.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateFixturePdf(), TestContext.Current.CancellationToken);

            var rasterizer = new PdfToImageRasterizer(new NoOpOperationLogger());
            var infoResult = await rasterizer.InspectDocumentAsync(pdfPath, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(infoResult.IsSuccess, infoResult.IsFailure ? infoResult.Error.Message : string.Empty);
            Assert.Equal(4, infoResult.Value.PageCount);

            // Check multi-zoom, multi-DPI, multi-render-scale on page 0 (intrinsic Rotate 0).
            var page0 = infoResult.Value.Pages[0];
            foreach (var dpi in new[] { 72, 144, 216, 300 })
            {
                var rendered = await rasterizer.RasterizePageAsync(pdfPath, 0, dpi: dpi, rotationDegrees: 0, cancellationToken: TestContext.Current.CancellationToken);
                Assert.True(rendered.IsSuccess);
                using var bitmap = SKBitmap.Decode(rendered.Value.PngBytes.AsSpan());
                Assert.NotNull(bitmap);

                foreach (var zoom in new[] { 0.5, 1.0, 1.5, 2.5 })
                {
                    var context = ViewportMappingContext.ForPdfPage(page0, viewRotationDegrees: 0, zoomFactor: zoom, renderScale: 1.5);
                    var targetDip = SourceSelectionCoordinateMapper.MapPdfPageBoxToViewportDip(RedTargetBox, page0, 0, context);
                    Assert.True(targetDip.IsSuccess);

                    var mapping = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
                        targetDip.Value,
                        page0,
                        context,
                        viewRotationDegrees: 0,
                        targetDpi: dpi,
                        targetViewRotationDegrees: 0,
                        targetPixelWidth: bitmap.Width,
                        targetPixelHeight: bitmap.Height);
                    Assert.True(mapping.IsSuccess);

                    Assert.Equal(RedTargetBox.LeftPt, mapping.Value.PageBoxPt.LeftPt, precision: 5);
                    Assert.Equal(RedTargetBox.BottomPt, mapping.Value.PageBoxPt.BottomPt, precision: 5);
                    Assert.Equal(RedTargetBox.RightPt, mapping.Value.PageBoxPt.RightPt, precision: 5);
                    Assert.Equal(RedTargetBox.TopPt, mapping.Value.PageBoxPt.TopPt, precision: 5);

                    using var cropped = CropBitmap(bitmap, mapping.Value.CropPixels);
                    Assert.Equal(mapping.Value.CropPixels.Width, cropped.Width);
                    Assert.Equal(mapping.Value.CropPixels.Height, cropped.Height);
                    AssertColorClose(ByzantineRed, cropped.GetPixel(cropped.Width / 2, cropped.Height / 2), $"p0 dpi={dpi} zoom={zoom} center");
                    AssertColorClose(ByzantineRed, cropped.GetPixel(cropped.Width / 6, cropped.Height / 6), $"p0 dpi={dpi} zoom={zoom} inner");
                }
            }

            // Check all 16 combinations of intrinsic /Rotate (pages 0..3) x view rotation (0, 90, 180, 270).
            int[] rotations = [0, 90, 180, 270];
            for (var pageIndex = 0; pageIndex < 4; pageIndex++)
            {
                var metrics = infoResult.Value.Pages[pageIndex];
                Assert.Equal(rotations[pageIndex], metrics.IntrinsicRotationDegrees);

                foreach (var viewRot in rotations)
                {
                    var rendered = await rasterizer.RasterizePageAsync(
                        pdfPath,
                        pageIndex,
                        dpi: 144,
                        rotationDegrees: viewRot,
                        cancellationToken: TestContext.Current.CancellationToken);
                    Assert.True(rendered.IsSuccess);

                    using var bitmap = SKBitmap.Decode(rendered.Value.PngBytes.AsSpan());
                    Assert.NotNull(bitmap);

                    var context = ViewportMappingContext.ForPdfPage(metrics, viewRot, zoomFactor: 1.25, renderScale: 1.0);
                    var targetDip = SourceSelectionCoordinateMapper.MapPdfPageBoxToViewportDip(RedTargetBox, metrics, viewRot, context);
                    Assert.True(targetDip.IsSuccess);

                    var mapping = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
                        targetDip.Value,
                        metrics,
                        context,
                        viewRotationDegrees: viewRot,
                        targetDpi: 144,
                        targetViewRotationDegrees: viewRot,
                        targetPixelWidth: bitmap.Width,
                        targetPixelHeight: bitmap.Height);
                    Assert.True(mapping.IsSuccess);

                    Assert.Equal(RedTargetBox.LeftPt, mapping.Value.PageBoxPt.LeftPt, precision: 5);
                    Assert.Equal(RedTargetBox.BottomPt, mapping.Value.PageBoxPt.BottomPt, precision: 5);
                    Assert.Equal(RedTargetBox.RightPt, mapping.Value.PageBoxPt.RightPt, precision: 5);
                    Assert.Equal(RedTargetBox.TopPt, mapping.Value.PageBoxPt.TopPt, precision: 5);

                    using var cropped = CropBitmap(bitmap, mapping.Value.CropPixels);
                    AssertColorClose(ByzantineRed, cropped.GetPixel(cropped.Width / 2, cropped.Height / 2),
                        $"page={pageIndex} intrinsic={metrics.IntrinsicRotationDegrees} view={viewRot}");
                }
            }

            // Full CropBox edge selection must not overflow bitmap bounds.
            var fullContext = ViewportMappingContext.ForPdfPage(page0, 0, zoomFactor: 1.0);
            var fullRender = await rasterizer.RasterizePageAsync(pdfPath, 0, dpi: 72, rotationDegrees: 0, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(fullRender.IsSuccess);
            using var fullBitmap = SKBitmap.Decode(fullRender.Value.PngBytes.AsSpan());
            Assert.NotNull(fullBitmap);
            var fullMap = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
                new SelectionRectD(-20, -20, fullContext.ContentBoundsDip.Width + 40, fullContext.ContentBoundsDip.Height + 40),
                page0,
                fullContext,
                viewRotationDegrees: 0,
                targetDpi: 72,
                targetPixelWidth: fullBitmap.Width,
                targetPixelHeight: fullBitmap.Height);
            Assert.True(fullMap.IsSuccess);
            Assert.True(fullMap.Value.WasClipped);
            using var fullCrop = CropBitmap(fullBitmap, fullMap.Value.CropPixels);
            Assert.Equal(fullBitmap.Width, fullCrop.Width);
            Assert.Equal(fullBitmap.Height, fullCrop.Height);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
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
    public void Exif_photo_crop_pixels_extract_identical_red_region_across_all_orientations_and_view_rotations(
        ImageExifOrientation exifOrientation)
    {
        const int uprightW = 80;
        const int uprightH = 120;
        // Target sits in the top-left red quadrant (offset away from edges to avoid JPEG ringing).
        var targetExifRect = new SelectionRectD(8, 12, 24, 36);

        var jpegBytes = CreateOrientedQuadrantJpeg(uprightW, uprightH, exifOrientation);
        var decoder = new SkiaImageSourceDecoder();
        var loaded = decoder.LoadFromBytes(jpegBytes, "exif-test.jpg", SourceImageOrigin.File);
        Assert.True(loaded.IsSuccess);

        var original = loaded.Value.Original;
        PixelCropRect? expectedExifCrop = null;
        PixelCropRect? expectedRawCrop = null;

        foreach (var viewRot in new[] { 0, 90, 180, 270 })
        {
            var transform = new ImageSourceTransform(exifOrientation, viewRot);
            var rendered = decoder.RenderTransformed(original, transform);
            Assert.True(rendered.IsSuccess);

            using var displayedBitmap = SKBitmap.Decode(rendered.Value.DisplayPngBytes.AsSpan());
            Assert.NotNull(displayedBitmap);

            foreach (var zoom in new[] { 0.5, 1.0, 2.0 })
            {
                var context = ViewportMappingContext.ForSourceImage(
                    rendered.Value.DisplayedPixelWidth,
                    rendered.Value.DisplayedPixelHeight,
                    zoomFactor: zoom,
                    renderScale: 1.5);

                var dipRect = SourceSelectionCoordinateMapper.MapImageExifRectToViewportDip(
                    targetExifRect,
                    original.RawPixelWidth,
                    original.RawPixelHeight,
                    transform,
                    context);
                Assert.True(dipRect.IsSuccess);

                var mapped = SourceSelectionCoordinateMapper.MapImageViewportSelection(
                    dipRect.Value,
                    original.RawPixelWidth,
                    original.RawPixelHeight,
                    transform,
                    context);
                Assert.True(mapped.IsSuccess);

                expectedExifCrop ??= mapped.Value.ExifOrientedCropPixels;
                expectedRawCrop ??= mapped.Value.RawCropPixels;
                Assert.Equal(expectedExifCrop, mapped.Value.ExifOrientedCropPixels);
                Assert.Equal(expectedRawCrop, mapped.Value.RawCropPixels);

                using var cropped = CropBitmap(displayedBitmap, mapped.Value.DisplayedCropPixels);
                Assert.Equal(mapped.Value.DisplayedCropPixels.Width, cropped.Width);
                Assert.Equal(mapped.Value.DisplayedCropPixels.Height, cropped.Height);
                AssertColorClose(ByzantineRed, cropped.GetPixel(cropped.Width / 2, cropped.Height / 2),
                    $"exif={exifOrientation} view={viewRot} zoom={zoom}");
            }
        }
    }

    private static SKBitmap CropBitmap(SKBitmap source, PixelCropRect crop)
    {
        var cropped = new SKBitmap(crop.Width, crop.Height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(cropped);
        canvas.DrawBitmap(
            source,
            new SKRect(crop.Left, crop.Top, crop.Right, crop.Bottom),
            new SKRect(0, 0, crop.Width, crop.Height));
        canvas.Flush();
        return cropped;
    }

    private static byte[] GenerateFixturePdf()
    {
        var sb = new StringBuilder();
        var offsets = new List<int> { 0 };
        sb.Append("%PDF-1.4\n");

        void AddObject(int num, string body)
        {
            offsets.Add(sb.Length);
            sb.Append(num.ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }

        string FillRect(PdfBoxPt box, SKColor color)
            => FormattableString.Invariant(
                $"{color.Red / 255.0:F4} {color.Green / 255.0:F4} {color.Blue / 255.0:F4} rg {box.LeftPt:F1} {box.BottomPt:F1} {box.WidthPt:F1} {box.HeightPt:F1} re f\n");

        var contentStream =
            "1 1 1 rg 0 0 600 800 re f\n" +
            FillRect(RedTargetBox, ByzantineRed) +
            FillRect(GreenMarkerBox, MarkerGreen) +
            FillRect(BlueMarkerBox, MarkerBlue) +
            FillRect(YellowMarkerBox, MarkerYellow);

        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
        AddObject(2, "<< /Type /Pages /Kids [3 0 R 4 0 R 5 0 R 6 0 R] /Count 4 >>");
        AddObject(3, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {MediaBox.RightPt} {MediaBox.TopPt}] /CropBox [{CropBox.LeftPt} {CropBox.BottomPt} {CropBox.RightPt} {CropBox.TopPt}] /Rotate 0 /Contents 7 0 R /Resources << >> >>");
        AddObject(4, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {MediaBox.RightPt} {MediaBox.TopPt}] /CropBox [{CropBox.LeftPt} {CropBox.BottomPt} {CropBox.RightPt} {CropBox.TopPt}] /Rotate 90 /Contents 7 0 R /Resources << >> >>");
        AddObject(5, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {MediaBox.RightPt} {MediaBox.TopPt}] /CropBox [{CropBox.LeftPt} {CropBox.BottomPt} {CropBox.RightPt} {CropBox.TopPt}] /Rotate 180 /Contents 7 0 R /Resources << >> >>");
        AddObject(6, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {MediaBox.RightPt} {MediaBox.TopPt}] /CropBox [{CropBox.LeftPt} {CropBox.BottomPt} {CropBox.RightPt} {CropBox.TopPt}] /Rotate 270 /Contents 7 0 R /Resources << >> >>");
        AddObject(7, $"<< /Length {contentStream.Length} >>\nstream\n{contentStream}endstream");

        var xrefOffset = sb.Length;
        sb.Append("xref\n0 ").Append(offsets.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
        sb.Append("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            sb.Append(offsets[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        }

        sb.Append("trailer\n<< /Size ").Append(offsets.Count.ToString(CultureInfo.InvariantCulture)).Append(" /Root 1 0 R >>\n");
        sb.Append("startxref\n").Append(xrefOffset.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static byte[] CreateOrientedQuadrantJpeg(int uprightW, int uprightH, ImageExifOrientation orientation)
    {
        using var upright = new SKBitmap(new SKImageInfo(uprightW, uprightH, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(upright))
        {
            var halfW = uprightW / 2;
            var halfH = uprightH / 2;
            canvas.DrawRect(0, 0, halfW, halfH, new SKPaint { Color = ByzantineRed });
            canvas.DrawRect(halfW, 0, uprightW - halfW, halfH, new SKPaint { Color = MarkerGreen });
            canvas.DrawRect(0, halfH, halfW, uprightH - halfH, new SKPaint { Color = MarkerBlue });
            canvas.DrawRect(halfW, halfH, uprightW - halfW, uprightH - halfH, new SKPaint { Color = MarkerYellow });
            canvas.Flush();
        }

        var transform = new ImageSourceTransform(orientation, 0);
        var (rawW, rawH) = transform.GetExifOrientedSize(uprightW, uprightH);
        using var rawBitmap = new SKBitmap(new SKImageInfo(rawW, rawH, SKColorType.Rgba8888, SKAlphaType.Premul));
        for (var dy = 0; dy < uprightH; dy++)
        {
            for (var dx = 0; dx < uprightW; dx++)
            {
                var (rx, ry) = transform.MapDisplayedPointToRaw(dx + 0.5, dy + 0.5, rawW, rawH);
                var ix = Math.Clamp((int)Math.Floor(rx), 0, rawW - 1);
                var iy = Math.Clamp((int)Math.Floor(ry), 0, rawH - 1);
                rawBitmap.SetPixel(ix, iy, upright.GetPixel(dx, dy));
            }
        }

        using var image = SKImage.FromBitmap(rawBitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        return InjectExifOrientationIntoJpeg(encoded.ToArray(), (ushort)orientation);
    }

    private static byte[] InjectExifOrientationIntoJpeg(byte[] jpegBytes, ushort orientation)
    {
        if (orientation == 1)
        {
            return jpegBytes;
        }

        byte[] app1Payload =
        [
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
            (byte)'I', (byte)'I', 0x2A, 0x00,
            0x08, 0x00, 0x00, 0x00,
            0x01, 0x00,
            0x12, 0x01,
            0x03, 0x00,
            0x01, 0x00, 0x00, 0x00,
            (byte)(orientation & 0xFF), (byte)((orientation >> 8) & 0xFF), 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];

        var segmentLength = app1Payload.Length + 2;
        var output = new byte[jpegBytes.Length + 2 + 2 + app1Payload.Length];
        output[0] = jpegBytes[0];
        output[1] = jpegBytes[1];
        output[2] = 0xFF;
        output[3] = 0xE1;
        output[4] = (byte)((segmentLength >> 8) & 0xFF);
        output[5] = (byte)(segmentLength & 0xFF);
        Array.Copy(app1Payload, 0, output, 6, app1Payload.Length);
        Array.Copy(jpegBytes, 2, output, 6 + app1Payload.Length, jpegBytes.Length - 2);
        return output;
    }

    private static void AssertColorClose(SKColor expected, SKColor actual, string label)
    {
        Assert.True(
            Math.Abs(expected.Red - actual.Red) <= 20 &&
            Math.Abs(expected.Green - actual.Green) <= 20 &&
            Math.Abs(expected.Blue - actual.Blue) <= 20,
            $"{label}: expected RGB({expected.Red},{expected.Green},{expected.Blue}) got RGB({actual.Red},{actual.Green},{actual.Blue}).");
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s103-int-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteTempDir(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class NoOpOperationLogger : IOperationLogger
    {
        public OperationId BeginOperation(string operationName) => OperationId.New();

        public void CompleteOperation(OperationId operationId, string operationName)
        {
        }

        public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
        {
        }

        public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
        {
        }
    }
}
