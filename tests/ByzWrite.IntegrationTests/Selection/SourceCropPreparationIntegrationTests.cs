using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Images;
using ByzWrite.Infrastructure.Pdf;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Selection;

public sealed class SourceCropPreparationIntegrationTests
{
    private static readonly SKColor ByzantineRed = new(210, 28, 36);
    private static readonly SKColor NeumeBlack = new(20, 20, 20);
    private static readonly SKColor PaperWhite = new(255, 255, 255);
    private static readonly SKColor MarkerBlue = new(28, 56, 210);
    private static readonly SKColor MarkerGreen = new(24, 180, 48);

    [Fact]
    public void Image_crop_replays_identically_from_original_and_saved_json_recipe_and_preserves_original_sha()
    {
        var decoder = new SkiaImageSourceDecoder();
        var preparer = new SkiaSourceCropPreparer(new PdfToImageRasterizer(new NoOpOperationLogger()), new NoOpOperationLogger());

        var jpegBytes = CreateNotationJpegWithExif(360, 240, ImageExifOrientation.RightTop, skewDegrees: 0.0);
        var loaded = decoder.LoadFromBytes(jpegBytes, "exif-notation.jpg", SourceImageOrigin.File);
        Assert.True(loaded.IsSuccess);

        var original = loaded.Value.Original;
        var originalBytesSnapshot = original.OriginalBytes.ToArray();

        var recipe = new ImageCropPreparationRecipe(
            original.Sha256,
            loaded.Value.Transform.WithViewRotationClockwise(),
            new PixelCropRect(20, 30, 180, 260),
            new CropCorrectionParameters(
                MaxOutputEdgePixels: 320,
                DeskewAngleDegrees: -3.5,
                PerspectiveQuad: PerspectiveQuad.CreateTrapezoidInset(0.06, 0.0, 0.02, 0.98),
                ColorPolicy: CropColorPolicy.PreserveColor,
                RoundingPolicy: PixelRoundingPolicy.Outward));

        var first = preparer.PrepareImageCrop(original, recipe);
        Assert.True(first.IsSuccess, first.IsFailure ? first.Error.Message : string.Empty);
        Assert.True(first.Value.AppliedDeskew);
        Assert.True(first.Value.AppliedPerspectiveCorrection);
        Assert.Equal(CropColorPolicy.PreserveColor, first.Value.ColorPolicy);

        // Save and reload recipe via JSON codec, then replay from original bytes.
        var json = SourceCropRecipeJsonCodec.Serialize(recipe);
        var rehydrated = SourceCropRecipeJsonCodec.DeserializeImageRecipe(json);
        Assert.True(rehydrated.IsSuccess);

        var replay = preparer.PrepareImageCrop(original, rehydrated.Value);
        Assert.True(replay.IsSuccess);
        Assert.Equal(first.Value.Sha256, replay.Value.Sha256);
        Assert.True(first.Value.PngBytes.AsSpan().SequenceEqual(replay.Value.PngBytes.AsSpan()));
        Assert.Equal(originalBytesSnapshot, original.OriginalBytes.ToArray());

        // Mismatched original SHA must fail loudly.
        var mismatched = rehydrated.Value with { OriginalSha256 = new string('0', 64) };
        var mismatchResult = preparer.PrepareImageCrop(original, mismatched);
        Assert.True(mismatchResult.IsFailure);
        Assert.Equal(DiagnosticCodes.CropInvalidParameters, mismatchResult.Error.Code);
    }

    [Fact]
    public async Task Pdf_crop_replays_identically_from_original_and_saved_json_recipe_with_controlled_resolution()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "crop-prep-fixture.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateNotationPdf(skewDegrees: 0.0), TestContext.Current.CancellationToken);

            var logger = new NoOpOperationLogger();
            var rasterizer = new PdfToImageRasterizer(logger);
            var preparer = new SkiaSourceCropPreparer(rasterizer, logger);

            var targetBox = new PdfBoxPt(80, 320, 380, 620); // 300 x 300 pt inside CropBox(50, 100, 450, 700)
            var recipe = new PdfCropPreparationRecipe(
                pageIndex: 1, // intrinsic /Rotate 90
                pageBoxPt: targetBox,
                viewRotationDegrees: 0,
                parameters: new CropCorrectionParameters(
                    TargetPdfDpi: 300,
                    MaxOutputEdgePixels: 2048,
                    DeskewAngleDegrees: 2.5,
                    PerspectiveQuad: PerspectiveQuad.CreateTrapezoidInset(0.04, 0.0, 0.0, 1.0),
                    ColorPolicy: CropColorPolicy.PreserveColor));

            var first = await preparer.PreparePdfCropAsync(pdfPath, recipe, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(first.IsSuccess, first.IsFailure ? first.Error.Message : string.Empty);
            Assert.Equal(300, first.Value.EffectivePdfDpi);
            Assert.True(first.Value.AppliedDeskew);
            Assert.True(first.Value.AppliedPerspectiveCorrection);
            Assert.Equal(CropColorPolicy.PreserveColor, first.Value.ColorPolicy);

            var json = SourceCropRecipeJsonCodec.Serialize(recipe);
            var rehydrated = SourceCropRecipeJsonCodec.DeserializePdfRecipe(json);
            Assert.True(rehydrated.IsSuccess);

            var replay = await preparer.PreparePdfCropAsync(pdfPath, rehydrated.Value, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(replay.IsSuccess);
            Assert.Equal(first.Value.Sha256, replay.Value.Sha256);
            Assert.Equal(first.Value.PixelWidth, replay.Value.PixelWidth);
            Assert.Equal(first.Value.PixelHeight, replay.Value.PixelHeight);
            Assert.Equal(first.Value.EffectivePdfDpi, replay.Value.EffectivePdfDpi);
            Assert.True(first.Value.PngBytes.AsSpan().SequenceEqual(replay.Value.PngBytes.AsSpan()));

            // Verify MaxOutputEdgePixels clamps effective PDF resolution.
            var clampedRecipe = recipe with
            {
                Parameters = recipe.Parameters with { TargetPdfDpi = 300, MaxOutputEdgePixels = 400, DeskewAngleDegrees = 0.0, PerspectiveQuad = null },
            };
            var clamped = await preparer.PreparePdfCropAsync(pdfPath, clampedRecipe, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(clamped.IsSuccess);
            Assert.True(clamped.Value.WasResolutionClamped);
            Assert.True(Math.Max(clamped.Value.PixelWidth, clamped.Value.PixelHeight) <= 400);
            Assert.True(clamped.Value.EffectivePdfDpi < 300);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Theory]
    [InlineData(6.0)]
    [InlineData(-7.5)]
    public void Auto_deskew_estimates_and_straightens_tilted_byzantine_notation_photo(double injectedTiltDegrees)
    {
        var decoder = new SkiaImageSourceDecoder();
        var preparer = new SkiaSourceCropPreparer(new PdfToImageRasterizer(new NoOpOperationLogger()), new NoOpOperationLogger());

        var pngBytes = CreateTiltedNotationPng(420, 260, injectedTiltDegrees);
        var loaded = decoder.LoadFromBytes(pngBytes, "tilted.png", SourceImageOrigin.Clipboard);
        Assert.True(loaded.IsSuccess);

        var baselineRecipe = new ImageCropPreparationRecipe(
            loaded.Value.Original.Sha256,
            loaded.Value.Transform,
            new PixelCropRect(0, 0, loaded.Value.DisplayedPixelWidth, loaded.Value.DisplayedPixelHeight),
            new CropCorrectionParameters(MaxOutputEdgePixels: 1024));

        var estimate = preparer.EstimateImageCropDeskew(loaded.Value.Original, baselineRecipe, maxSearchAngleDegrees: 15.0);
        Assert.True(estimate.IsSuccess);
        Assert.True(estimate.Value.IsCorrectionRecommended);
        Assert.InRange(estimate.Value.EstimatedAngleDegrees, -injectedTiltDegrees - 1.2, -injectedTiltDegrees + 1.2);

        var baselineCrop = preparer.PrepareImageCrop(loaded.Value.Original, baselineRecipe);
        Assert.True(baselineCrop.IsSuccess);

        var deskewedRecipe = baselineRecipe with
        {
            Parameters = baselineRecipe.Parameters with { DeskewAngleDegrees = estimate.Value.EstimatedAngleDegrees },
        };
        var deskewedCrop = preparer.PrepareImageCrop(loaded.Value.Original, deskewedRecipe);
        Assert.True(deskewedCrop.IsSuccess);
        Assert.True(deskewedCrop.Value.AppliedDeskew);

        using var beforeBmp = SKBitmap.Decode(baselineCrop.Value.PngBytes.AsSpan());
        using var afterBmp = SKBitmap.Decode(deskewedCrop.Value.PngBytes.AsSpan());
        Assert.NotNull(beforeBmp);
        Assert.NotNull(afterBmp);

        var beforeSharpness = ComputeHorizontalInkConcentration(beforeBmp);
        var afterSharpness = ComputeHorizontalInkConcentration(afterBmp);
        Assert.True(
            afterSharpness > beforeSharpness * 1.15,
            $"Expected deskewed row concentration ({afterSharpness:F5}) to exceed tilted ({beforeSharpness:F5}).");
    }

    [Fact]
    public async Task Auto_deskew_estimates_tilted_pdf_passage()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "tilted.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateNotationPdf(skewDegrees: 6.5), TestContext.Current.CancellationToken);

            var logger = new NoOpOperationLogger();
            var preparer = new SkiaSourceCropPreparer(new PdfToImageRasterizer(logger), logger);

            var recipe = new PdfCropPreparationRecipe(
                pageIndex: 0,
                pageBoxPt: new PdfBoxPt(80, 260, 420, 560),
                viewRotationDegrees: 0,
                parameters: new CropCorrectionParameters(TargetPdfDpi: 150, MaxOutputEdgePixels: 1024));

            var estimate = await preparer.EstimatePdfCropDeskewAsync(
                pdfPath,
                recipe,
                maxSearchAngleDegrees: 15.0,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(estimate.IsSuccess, estimate.IsFailure ? estimate.Error.Message : string.Empty);
            Assert.True(estimate.Value.IsCorrectionRecommended);
            // In PDF bottom-left coordinates, a +6.5° CCW tilt appears as -6.5° clockwise in top-left screen coords,
            // so the corrective clockwise deskew angle is approximately +6.5°.
            Assert.InRange(estimate.Value.EstimatedAngleDegrees, 5.0, 8.0);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public void Perspective_correction_rectifies_trapezoid_and_maps_corners_accurately()
    {
        var decoder = new SkiaImageSourceDecoder();
        var preparer = new SkiaSourceCropPreparer(new PdfToImageRasterizer(new NoOpOperationLogger()), new NoOpOperationLogger());

        const int w = 400;
        const int h = 300;
        var quad = PerspectiveQuad.CreateTrapezoidInset(topInsetRatio: 0.20, bottomInsetRatio: 0.0, topY: 0.05, bottomY: 0.95);
        var pngBytes = CreateKeystoneCornerPng(w, h, quad);

        var loaded = decoder.LoadFromBytes(pngBytes, "keystone.png", SourceImageOrigin.File);
        Assert.True(loaded.IsSuccess);

        var recipe = new ImageCropPreparationRecipe(
            loaded.Value.Original.Sha256,
            loaded.Value.Transform,
            new PixelCropRect(0, 0, w, h),
            new CropCorrectionParameters(
                MaxOutputEdgePixels: 1024,
                PerspectiveQuad: quad,
                ColorPolicy: CropColorPolicy.PreserveColor));

        var result = preparer.PrepareImageCrop(loaded.Value.Original, recipe);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);
        Assert.True(result.Value.AppliedPerspectiveCorrection);

        var (expectedW, expectedH) = ProjectiveHomography2D.ComputeRectifiedDimensions(quad, w, h);
        Assert.Equal(expectedW, result.Value.PixelWidth);
        Assert.Equal(expectedH, result.Value.PixelHeight);

        using var rectified = SKBitmap.Decode(result.Value.PngBytes.AsSpan());
        Assert.NotNull(rectified);

        AssertColorClose(ByzantineRed, rectified.GetPixel(12, 12), "Top-left corner");
        AssertColorClose(ByzantineRed, rectified.GetPixel(rectified.Width - 12, 12), "Top-right corner");
        AssertColorClose(MarkerBlue, rectified.GetPixel(12, rectified.Height - 12), "Bottom-left corner");
        AssertColorClose(MarkerGreen, rectified.GetPixel(rectified.Width - 12, rectified.Height - 12), "Bottom-right corner");
    }

    [Fact]
    public void Revert_restores_exact_unmodified_crop_and_color_is_preserved_for_red_byzantine_signs()
    {
        var decoder = new SkiaImageSourceDecoder();
        var preparer = new SkiaSourceCropPreparer(new PdfToImageRasterizer(new NoOpOperationLogger()), new NoOpOperationLogger());

        var pngBytes = CreateTiltedNotationPng(360, 220, tiltDegrees: 0.0);
        var loaded = decoder.LoadFromBytes(pngBytes, "red-black-snippet.png", SourceImageOrigin.Clipboard);
        Assert.True(loaded.IsSuccess);

        var baselineRecipe = new ImageCropPreparationRecipe(
            loaded.Value.Original.Sha256,
            loaded.Value.Transform,
            new PixelCropRect(10, 10, 340, 200),
            new CropCorrectionParameters(MaxOutputEdgePixels: 1024));

        var baseline = preparer.PrepareImageCrop(loaded.Value.Original, baselineRecipe);
        Assert.True(baseline.IsSuccess);

        var correctedRecipe = baselineRecipe with
        {
            Parameters = baselineRecipe.Parameters with
            {
                DeskewAngleDegrees = 5.0,
                PerspectiveQuad = PerspectiveQuad.CreateTrapezoidInset(0.08),
            },
        };
        var corrected = preparer.PrepareImageCrop(loaded.Value.Original, correctedRecipe);
        Assert.True(corrected.IsSuccess);
        Assert.NotEqual(baseline.Value.Sha256, corrected.Value.Sha256);

        var reverted = preparer.PrepareImageCrop(loaded.Value.Original, correctedRecipe.WithRevertedCorrections());
        Assert.True(reverted.IsSuccess);
        Assert.Equal(baseline.Value.Sha256, reverted.Value.Sha256);
        Assert.True(baseline.Value.PngBytes.AsSpan().SequenceEqual(reverted.Value.PngBytes.AsSpan()));

        // Verify red Byzantine marks remain strongly red, black strokes remain dark, and paper stays light.
        foreach (var candidate in new[] { baseline.Value, corrected.Value })
        {
            Assert.Equal(CropColorPolicy.PreserveColor, candidate.ColorPolicy);
            using var bmp = SKBitmap.Decode(candidate.PngBytes.AsSpan());
            Assert.NotNull(bmp);

            var redPixels = 0;
            var blackPixels = 0;
            var whitePixels = 0;

            for (var y = 0; y < bmp.Height; y++)
            {
                for (var x = 0; x < bmp.Width; x++)
                {
                    var p = bmp.GetPixel(x, y);
                    if (p.Red > 160 && p.Green < 90 && p.Blue < 90 && (p.Red - Math.Max(p.Green, p.Blue)) > 100)
                    {
                        redPixels++;
                    }
                    else if (p.Red < 60 && p.Green < 60 && p.Blue < 60)
                    {
                        blackPixels++;
                    }
                    else if (p.Red > 220 && p.Green > 220 && p.Blue > 220)
                    {
                        whitePixels++;
                    }
                }
            }

            Assert.True(redPixels > 200, $"Expected preserved Byzantine red pixels > 200, got {redPixels}.");
            Assert.True(blackPixels > 200, $"Expected preserved black neume pixels > 200, got {blackPixels}.");
            Assert.True(whitePixels > 1000, $"Expected light paper pixels > 1000, got {whitePixels}.");
        }
    }

    private static byte[] CreateTiltedNotationPng(int width, int height, double tiltDegrees)
    {
        using var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(PaperWhite);
            canvas.Translate(width / 2f, height / 2f);
            canvas.RotateDegrees((float)tiltDegrees);
            canvas.Translate(-width / 2f, -height / 2f);

            using var blackPaint = new SKPaint { Color = NeumeBlack, IsAntialias = true, Style = SKPaintStyle.Fill };
            using var redPaint = new SKPaint { Color = ByzantineRed, IsAntialias = true, Style = SKPaintStyle.Fill };

            // 3 horizontal chant lines alternating black neumes and red Byzantine signs.
            int[] rowYs = [height / 4, height / 2, (height * 3) / 4];
            foreach (var y in rowYs)
            {
                canvas.DrawRect(new SKRect(30, y - 5, width - 30, y + 5), blackPaint);
                for (var x = 55; x < width - 55; x += 64)
                {
                    canvas.DrawRect(new SKRect(x, y - 12, x + 22, y - 6), redPaint);
                }
            }

            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] CreateKeystoneCornerPng(int width, int height, PerspectiveQuad quad)
    {
        using var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(new SKColor(180, 180, 180));

            using var path = new SKPath();
            path.MoveTo((float)(quad.TopLeft.X * width), (float)(quad.TopLeft.Y * height));
            path.LineTo((float)(quad.TopRight.X * width), (float)(quad.TopRight.Y * height));
            path.LineTo((float)(quad.BottomRight.X * width), (float)(quad.BottomRight.Y * height));
            path.LineTo((float)(quad.BottomLeft.X * width), (float)(quad.BottomLeft.Y * height));
            path.Close();

            using var whitePaint = new SKPaint { Color = PaperWhite, Style = SKPaintStyle.Fill, IsAntialias = false };
            canvas.DrawPath(path, whitePaint);
            canvas.ClipPath(path);

            using var redPaint = new SKPaint { Color = ByzantineRed, Style = SKPaintStyle.Fill, IsAntialias = false };
            using var bluePaint = new SKPaint { Color = MarkerBlue, Style = SKPaintStyle.Fill, IsAntialias = false };
            using var greenPaint = new SKPaint { Color = MarkerGreen, Style = SKPaintStyle.Fill, IsAntialias = false };

            const float r = 42f;
            canvas.DrawCircle((float)(quad.TopLeft.X * width), (float)(quad.TopLeft.Y * height), r, redPaint);
            canvas.DrawCircle((float)(quad.TopRight.X * width), (float)(quad.TopRight.Y * height), r, redPaint);
            canvas.DrawCircle((float)(quad.BottomLeft.X * width), (float)(quad.BottomLeft.Y * height), r, bluePaint);
            canvas.DrawCircle((float)(quad.BottomRight.X * width), (float)(quad.BottomRight.Y * height), r, greenPaint);

            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] CreateNotationJpegWithExif(int width, int height, ImageExifOrientation orientation, double skewDegrees)
    {
        using var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(PaperWhite);
            canvas.Translate(width / 2f, height / 2f);
            canvas.RotateDegrees((float)skewDegrees);
            canvas.Translate(-width / 2f, -height / 2f);

            using var blackPaint = new SKPaint { Color = NeumeBlack, Style = SKPaintStyle.Fill, IsAntialias = false };
            using var redPaint = new SKPaint { Color = ByzantineRed, Style = SKPaintStyle.Fill, IsAntialias = false };

            canvas.DrawRect(new SKRect(30, 60, width - 30, 82), blackPaint);
            canvas.DrawRect(new SKRect(30, 110, width - 30, 134), redPaint);
            canvas.DrawRect(new SKRect(30, 160, width - 30, 182), blackPaint);
            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(bmp);
        using var encoded = img.Encode(SKEncodedImageFormat.Jpeg, 95);
        return InjectExifOrientation(encoded.ToArray(), orientation);
    }

    private static byte[] InjectExifOrientation(byte[] jpegBytes, ImageExifOrientation orientation)
    {
        var exifPayload = new byte[6 + 26];
        exifPayload[0] = (byte)'E';
        exifPayload[1] = (byte)'x';
        exifPayload[2] = (byte)'i';
        exifPayload[3] = (byte)'f';
        exifPayload[4] = 0x00;
        exifPayload[5] = 0x00;
        exifPayload[6] = (byte)'I';
        exifPayload[7] = (byte)'I';
        exifPayload[8] = 0x2A;
        exifPayload[9] = 0x00;
        exifPayload[10] = 0x08;
        exifPayload[11] = 0x00;
        exifPayload[12] = 0x00;
        exifPayload[13] = 0x00;
        exifPayload[14] = 0x01;
        exifPayload[15] = 0x00;
        exifPayload[16] = 0x12;
        exifPayload[17] = 0x01;
        exifPayload[18] = 0x03;
        exifPayload[19] = 0x00;
        exifPayload[20] = 0x01;
        exifPayload[21] = 0x00;
        exifPayload[22] = 0x00;
        exifPayload[23] = 0x00;
        exifPayload[24] = (byte)orientation;
        exifPayload[25] = 0x00;
        exifPayload[26] = 0x00;
        exifPayload[27] = 0x00;
        exifPayload[28] = 0x00;
        exifPayload[29] = 0x00;
        exifPayload[30] = 0x00;
        exifPayload[31] = 0x00;

        var segmentLength = exifPayload.Length + 2;
        using var output = new MemoryStream(jpegBytes.Length + segmentLength + 2);
        output.Write(jpegBytes, 0, 2);
        output.WriteByte(0xFF);
        output.WriteByte(0xE1);
        output.WriteByte((byte)(segmentLength >> 8));
        output.WriteByte((byte)(segmentLength & 0xFF));
        output.Write(exifPayload, 0, exifPayload.Length);
        output.Write(jpegBytes, 2, jpegBytes.Length - 2);
        return output.ToArray();
    }

    private static double ComputeHorizontalInkConcentration(SKBitmap bitmap)
    {
        var rowEnergy = new double[bitmap.Height];
        var total = 0.0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            var rowSum = 0.0;
            for (var x = 0; x < bitmap.Width; x++)
            {
                var p = bitmap.GetPixel(x, y);
                var minChannel = Math.Min(p.Red, Math.Min(p.Green, p.Blue));
                var ink = 255 - minChannel;
                if (ink > 40)
                {
                    rowSum += ink / 255.0;
                }
            }

            rowEnergy[y] = rowSum;
            total += rowSum;
        }

        if (total <= 0.0)
        {
            return 0.0;
        }

        var sumSquares = 0.0;
        for (var y = 0; y < rowEnergy.Length; y++)
        {
            var n = rowEnergy[y] / total;
            sumSquares += n * n;
        }

        return sumSquares;
    }

    private static byte[] GenerateNotationPdf(double skewDegrees)
    {
        var radians = skewDegrees * (Math.PI / 180.0);
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        const double cx = 250.0;
        const double cy = 410.0;
        var tx = cx - (cx * cos) + (cy * sin);
        var ty = cy - (cx * sin) - (cy * cos);

        var streamSb = new StringBuilder();
        streamSb.AppendLine(CultureInfo.InvariantCulture, $"q {cos:F6} {sin:F6} {-sin:F6} {cos:F6} {tx:F4} {ty:F4} cm");
        streamSb.AppendLine("0.08 0.08 0.08 rg");
        streamSb.AppendLine("100 460 300 10 re f");
        streamSb.AppendLine("100 405 300 10 re f");
        streamSb.AppendLine("100 350 300 10 re f");
        streamSb.AppendLine("0.824 0.110 0.141 rg");
        streamSb.AppendLine("120 474 40 8 re f");
        streamSb.AppendLine("230 419 40 8 re f");
        streamSb.AppendLine("310 364 40 8 re f");
        streamSb.AppendLine("Q");
        var content = streamSb.ToString();

        var objects = new List<string>
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R 4 0 R] /Count 2 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 0 /Contents 5 0 R >>\nendobj\n",
            "4 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 90 /Contents 5 0 R >>\nendobj\n",
            $"5 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream\nendobj\n",
        };

        var sb = new StringBuilder();
        sb.Append("%PDF-1.4\n");
        var offsets = new int[objects.Count + 1];
        for (var i = 0; i < objects.Count; i++)
        {
            offsets[i + 1] = sb.Length;
            sb.Append(objects[i]);
        }

        var xrefStart = sb.Length;
        sb.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Count + 1}\n");
        sb.Append("0000000000 65535 f \n");
        for (var i = 1; i <= objects.Count; i++)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{offsets[i]:D10} 00000 n \n");
        }

        sb.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static void AssertColorClose(SKColor expected, SKColor actual, string label)
    {
        const int tolerance = 28;
        Assert.True(
            Math.Abs(expected.Red - actual.Red) <= tolerance &&
            Math.Abs(expected.Green - actual.Green) <= tolerance &&
            Math.Abs(expected.Blue - actual.Blue) <= tolerance,
            $"{label}: expected {expected} but got {actual}.");
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s104-{Guid.NewGuid():N}");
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
