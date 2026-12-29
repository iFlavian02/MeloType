using System.Collections.Immutable;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class ImagePreviewDesktopTests
{
    private const int UprightWidth = 48;
    private const int UprightHeight = 80;

    private static readonly SKColor TopLeftRed = new(220, 24, 24);
    private static readonly SKColor TopRightGreen = new(24, 200, 32);
    private static readonly SKColor BottomLeftBlue = new(24, 48, 220);
    private static readonly SKColor BottomRightYellow = new(235, 220, 24);

    [AvaloniaFact]
    public void ImagePreview_displays_rotated_jpeg_upright_zooms_rotates_and_round_trips_original_and_transform()
    {
        var tempDir = CreateTempDir();
        try
        {
            var jpegBytes = CreateOrientedQuadrantJpeg(UprightWidth, UprightHeight, ImageExifOrientation.RightTop);
            var jpegPath = Path.Combine(tempDir, "rotated-photo.jpg");
            File.WriteAllBytes(jpegPath, jpegBytes);

            using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<ImagePreviewPanel>("ImagePreviewPane");
                var surface = pane?.FindControl<SourceImagePreviewControl>("ImagePreviewSurface");
                Assert.NotNull(pane);
                Assert.NotNull(surface);
                Assert.False(pane.IsVisible);

                vm.ImagePreview.OpenFile(jpegPath);

                Assert.True(pane.IsVisible);
                Assert.True(vm.IsImportPreviewOpen);
                Assert.True(vm.ImagePreview.HasImage);
                Assert.NotNull(vm.ImagePreview.CurrentDisplayBitmap);
                Assert.NotNull(vm.ImagePreview.OriginalPayload);
                Assert.NotNull(vm.ImagePreview.CurrentDecodedImage);

                Assert.Equal(ImageExifOrientation.RightTop, vm.ImagePreview.CurrentTransform.ExifOrientation);
                Assert.Equal(0, vm.ImagePreview.CurrentTransform.ViewRotationDegrees);
                Assert.Equal(UprightWidth, vm.ImagePreview.DisplayedPixelWidth);
                Assert.Equal(UprightHeight, vm.ImagePreview.DisplayedPixelHeight);
                Assert.Equal(UprightWidth, surface.DisplayedSizeDip.Width, precision: 6);
                Assert.Equal(UprightHeight, surface.DisplayedSizeDip.Height, precision: 6);
                Assert.Equal(UprightHeight, vm.ImagePreview.OriginalPayload.RawPixelWidth);
                Assert.Equal(UprightWidth, vm.ImagePreview.OriginalPayload.RawPixelHeight);
                Assert.True(vm.ImagePreview.OriginalPayload.OriginalBytes.AsSpan().SequenceEqual(jpegBytes));

                // Verify visible pixel orientation from rendered display PNG.
                using (var displayed = SKBitmap.Decode(vm.ImagePreview.CurrentDecodedImage.DisplayPngBytes.AsSpan()))
                {
                    Assert.NotNull(displayed);
                    AssertColorClose(TopLeftRed, displayed.GetPixel(UprightWidth / 4, UprightHeight / 4));
                    AssertColorClose(TopRightGreen, displayed.GetPixel((UprightWidth * 3) / 4, UprightHeight / 4));
                    AssertColorClose(BottomLeftBlue, displayed.GetPixel(UprightWidth / 4, (UprightHeight * 3) / 4));
                    AssertColorClose(BottomRightYellow, displayed.GetPixel((UprightWidth * 3) / 4, (UprightHeight * 3) / 4));
                }

                var originalSha = vm.ImagePreview.OriginalPayload.Sha256;

                // Zoom in / out / reset updates displayed DIP dimensions without mutating original bytes.
                vm.ImagePreview.ZoomInCommand.Execute(null);
                Assert.Equal(125.0, vm.ImagePreview.ZoomPercent);
                Assert.Equal(UprightWidth * 1.25, vm.ImagePreview.RenderedDisplayWidthDip, precision: 6);
                Assert.Equal(UprightHeight * 1.25, vm.ImagePreview.RenderedDisplayHeightDip, precision: 6);
                Assert.Equal(UprightWidth * 1.25, surface.DisplayedSizeDip.Width, precision: 6);
                Assert.Equal(UprightHeight * 1.25, surface.DisplayedSizeDip.Height, precision: 6);

                vm.ImagePreview.ResetZoomCommand.Execute(null);
                Assert.Equal(100.0, vm.ImagePreview.ZoomPercent);

                // Rotate clockwise -> swaps displayed dims, preserves original bytes & SHA-256.
                vm.ImagePreview.RotateClockwiseCommand.Execute(null);
                Assert.Equal(90, vm.ImagePreview.CurrentTransform.ViewRotationDegrees);
                Assert.Equal(UprightHeight, vm.ImagePreview.DisplayedPixelWidth);
                Assert.Equal(UprightWidth, vm.ImagePreview.DisplayedPixelHeight);
                Assert.Equal(originalSha, vm.ImagePreview.OriginalPayload.Sha256);
                Assert.True(vm.ImagePreview.OriginalPayload.OriginalBytes.AsSpan().SequenceEqual(jpegBytes));

                // Round-trip saved original payload + JSON-serialized transform after closing preview.
                var savedOriginal = vm.ImagePreview.OriginalPayload;
                var savedTransformJson = JsonSerializer.Serialize(vm.ImagePreview.CurrentTransform);
                var savedDisplayBytes = vm.ImagePreview.CurrentDecodedImage.DisplayPngBytes;

                vm.ImagePreview.ClosePreviewCommand.Execute(null);
                Assert.False(vm.ImagePreview.IsOpen);
                Assert.False(vm.ImagePreview.HasImage);
                Assert.Null(vm.ImagePreview.CurrentDisplayBitmap);

                var restoredTransform = JsonSerializer.Deserialize<ImageSourceTransform>(savedTransformJson);
                Assert.NotNull(restoredTransform);
                vm.ImagePreview.LoadFromOriginalAndTransform(savedOriginal, restoredTransform);

                Assert.True(vm.ImagePreview.HasImage);
                Assert.Equal(savedOriginal.Sha256, vm.ImagePreview.OriginalPayload!.Sha256);
                Assert.Equal(restoredTransform, vm.ImagePreview.CurrentTransform);
                Assert.Equal(UprightHeight, vm.ImagePreview.DisplayedPixelWidth);
                Assert.Equal(UprightWidth, vm.ImagePreview.DisplayedPixelHeight);
                Assert.True(vm.ImagePreview.CurrentDecodedImage!.DisplayPngBytes.AsSpan().SequenceEqual(savedDisplayBytes.AsSpan()));
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public async Task ImagePreview_imports_png_from_dialog_and_handles_clipboard_images_and_empty_clipboard()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pngBytes = CreateUprightQuadrantPng(40, 24);
            var pngPath = Path.Combine(tempDir, "import.png");
            await File.WriteAllBytesAsync(pngPath, pngBytes, TestContext.Current.CancellationToken);

            var rotatedJpegBytes = CreateOrientedQuadrantJpeg(UprightWidth, UprightHeight, ImageExifOrientation.RightTop);
            var fakeDialog = new StubFileDialogService(pngPath);
            var fakeClipboard = new StubClipboardImageService();

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(fakeDialog);
                services.AddSingleton<IClipboardImageService>(fakeClipboard);
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<ImagePreviewPanel>("ImagePreviewPane");
                var errorBanner = pane?.FindControl<Border>("ImagePreviewErrorBanner");
                Assert.NotNull(pane);
                Assert.NotNull(errorBanner);

                // PNG file via OpenImageCommand
                await vm.ImagePreview.OpenImageCommand.ExecuteAsync(null);
                Assert.True(vm.ImagePreview.HasImage);
                Assert.Equal(SourceImageOrigin.File, vm.ImagePreview.SourceOrigin);
                Assert.Equal("image/png", vm.ImagePreview.OriginalPayload!.MediaType);
                Assert.Equal(40, vm.ImagePreview.DisplayedPixelWidth);
                Assert.Equal(24, vm.ImagePreview.DisplayedPixelHeight);
                Assert.True(vm.ImagePreview.OriginalPayload.OriginalBytes.AsSpan().SequenceEqual(pngBytes));

                // Clipboard PNG snippet
                fakeClipboard.NextResult = Result.Ok(new ClipboardImageData(ImmutableArray.Create(pngBytes), "snip.png"));
                await vm.ImagePreview.PasteFromClipboardCommand.ExecuteAsync(null);
                Assert.True(vm.ImagePreview.HasImage);
                Assert.Equal(SourceImageOrigin.Clipboard, vm.ImagePreview.SourceOrigin);
                Assert.Equal("snip.png", vm.ImagePreview.SourceName);
                Assert.True(vm.ImagePreview.OriginalPayload.OriginalBytes.AsSpan().SequenceEqual(pngBytes));

                // Clipboard rotated JPEG snippet
                fakeClipboard.NextResult = Result.Ok(new ClipboardImageData(ImmutableArray.Create(rotatedJpegBytes), "photo-snip.jpg"));
                await vm.ImagePreview.PasteFromClipboardCommand.ExecuteAsync(null);
                Assert.True(vm.ImagePreview.HasImage);
                Assert.Equal(SourceImageOrigin.Clipboard, vm.ImagePreview.SourceOrigin);
                Assert.Equal(ImageExifOrientation.RightTop, vm.ImagePreview.CurrentTransform.ExifOrientation);
                Assert.Equal(UprightWidth, vm.ImagePreview.DisplayedPixelWidth);
                Assert.Equal(UprightHeight, vm.ImagePreview.DisplayedPixelHeight);
                Assert.True(vm.ImagePreview.OriginalPayload.OriginalBytes.AsSpan().SequenceEqual(rotatedJpegBytes));

                // Empty clipboard diagnostic banner
                fakeClipboard.NextResult = Result.Fail<ClipboardImageData>(DiagnosticCodes.ImageClipboardEmpty, "No image.");
                await vm.ImagePreview.PasteFromClipboardCommand.ExecuteAsync(null);
                Assert.True(vm.ImagePreview.HasError);
                Assert.Equal(DiagnosticCodes.ImageClipboardEmpty, vm.ImagePreview.LastDiagnostic?.Code);
                Assert.True(errorBanner.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public async Task AvaloniaClipboardImageService_returns_empty_diagnostic_on_empty_headless_clipboard()
    {
        var window = new Window();
        window.Show();
        try
        {
            var service = new AvaloniaClipboardImageService();
            service.AttachTopLevel(window);

            var result = await service.TryReadImageAsync(TestContext.Current.CancellationToken);
            Assert.True(result.IsFailure);
            Assert.Equal(DiagnosticCodes.ImageClipboardEmpty, result.Error.Code);

            service.DetachTopLevel(window);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ImagePreview_and_PdfPreview_are_mutually_exclusive_and_decorative_image_flow_stays_available()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pngPath = Path.Combine(tempDir, "decor.png");
            File.WriteAllBytes(pngPath, CreateUprightQuadrantPng(32, 32));

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(new StubFileDialogService(pngPath));
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pdfPane = window.FindControl<PdfPreviewPanel>("PdfPreviewPane");
                var imagePane = window.FindControl<ImagePreviewPanel>("ImagePreviewPane");
                var insertImageItem = window.FindControl<MenuItem>("MenuToolsInsertImageItem");
                var insertDecorItem = window.FindControl<MenuItem>("MenuToolsInsertDecorationItem");
                Assert.NotNull(pdfPane);
                Assert.NotNull(imagePane);
                Assert.NotNull(insertImageItem);
                Assert.NotNull(insertDecorItem);

                // Mutual exclusivity
                vm.PdfPreview.IsOpen = true;
                Assert.True(pdfPane.IsVisible);
                Assert.False(imagePane.IsVisible);

                vm.ImagePreview.OpenFile(pngPath);
                Assert.False(vm.PdfPreview.IsOpen);
                Assert.True(vm.ImagePreview.IsOpen);
                Assert.False(pdfPane.IsVisible);
                Assert.True(imagePane.IsVisible);

                vm.PdfPreview.IsOpen = true;
                Assert.True(vm.PdfPreview.IsOpen);
                Assert.False(vm.ImagePreview.IsOpen);

                // Existing decorative image flow remains available and works on open document.
                vm.NewDocumentCommand.Execute(null);
                Assert.True(insertImageItem.IsEnabled);
                Assert.True(insertDecorItem.IsEnabled);

                vm.InsertDecorationCommand.Execute(null);
                Assert.NotNull(vm.ActiveWorkspace);
                Assert.NotEmpty(vm.ActiveWorkspace.PackageAssets);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    private static byte[] CreateUprightQuadrantPng(int width, int height)
    {
        using var bitmap = CreateUprightQuadrantBitmap(width, height);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] CreateOrientedQuadrantJpeg(int uprightWidth, int uprightHeight, ImageExifOrientation orientation)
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
        var jpegBytes = encoded.ToArray();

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

    private static void AssertColorClose(SKColor expected, SKColor actual, int tolerance = 25)
    {
        var dr = Math.Abs(expected.Red - actual.Red);
        var dg = Math.Abs(expected.Green - actual.Green);
        var db = Math.Abs(expected.Blue - actual.Blue);
        Assert.True(
            dr <= tolerance && dg <= tolerance && db <= tolerance,
            $"Expected RGB({expected.Red},{expected.Green},{expected.Blue}) but got RGB({actual.Red},{actual.Green},{actual.Blue}).");
    }

    private static string CreateTempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), $"byzwrite-s10-2-dt-{Guid.NewGuid():N}");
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

    private sealed class StubFileDialogService(string imagePath) : IProjectFileDialogService
    {
        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<string?> PickOpenImageFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(imagePath);
    }

    private sealed class StubClipboardImageService : IClipboardImageService
    {
        public Result<ClipboardImageData, Diagnostic> NextResult { get; set; } =
            Result.Fail<ClipboardImageData>(DiagnosticCodes.ImageClipboardEmpty, "Empty");

        public Task<Result<ClipboardImageData, Diagnostic>> TryReadImageAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(NextResult);
    }
}
