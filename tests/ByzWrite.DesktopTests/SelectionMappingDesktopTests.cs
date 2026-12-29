using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class SelectionMappingDesktopTests
{
    [AvaloniaFact]
    public async Task PdfPreview_selection_drag_stays_invariant_across_zoom_and_rotation_and_clears_on_navigation()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "select-test.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateCroppedRotatedTwoPagePdf(), TestContext.Current.CancellationToken);

            using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<PdfPreviewPanel>("PdfPreviewPane");
                var surface = pane?.FindControl<PdfPagePreviewControl>("PdfPreviewSurface");
                Assert.NotNull(pane);
                Assert.NotNull(surface);

                await vm.PdfPreview.OpenFileAsync(pdfPath);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.True(vm.PdfPreview.HasDocument);
                Assert.False(vm.PdfPreview.HasSelection);

                // Drag a passage on the preview surface.
                surface.BeginSelectionDrag(new Point(40, 60));
                surface.UpdateSelectionDrag(new Point(200, 180));
                surface.EndSelectionDrag(new Point(200, 180));

                Assert.True(vm.PdfPreview.HasSelection);
                Assert.NotNull(vm.PdfPreview.CurrentSelectionMapping);
                Assert.NotNull(vm.PdfPreview.SelectionOverlayRectDip);
                var originalPageBox = vm.PdfPreview.CurrentSelectionMapping.PageBoxPt;
                var originalOverlay = vm.PdfPreview.SelectionOverlayRectDip.Value;

                // Zoom in -> PageBoxPt stays identical, overlay scales up.
                await vm.PdfPreview.ZoomInCommand.ExecuteAsync(null);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.True(vm.PdfPreview.HasSelection);
                Assert.Equal(originalPageBox.LeftPt, vm.PdfPreview.CurrentSelectionMapping!.PageBoxPt.LeftPt, precision: 6);
                Assert.Equal(originalPageBox.BottomPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.BottomPt, precision: 6);
                Assert.Equal(originalPageBox.RightPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.RightPt, precision: 6);
                Assert.Equal(originalPageBox.TopPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.TopPt, precision: 6);
                Assert.True(vm.PdfPreview.SelectionOverlayRectDip!.Value.Width > originalOverlay.Width);

                // Rotate clockwise -> PageBoxPt stays identical.
                await vm.PdfPreview.RotateClockwiseCommand.ExecuteAsync(null);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.True(vm.PdfPreview.HasSelection);
                Assert.Equal(90, vm.PdfPreview.ViewRotationDegrees);
                Assert.Equal(originalPageBox.LeftPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.LeftPt, precision: 6);
                Assert.Equal(originalPageBox.BottomPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.BottomPt, precision: 6);
                Assert.Equal(originalPageBox.RightPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.RightPt, precision: 6);
                Assert.Equal(originalPageBox.TopPt, vm.PdfPreview.CurrentSelectionMapping.PageBoxPt.TopPt, precision: 6);

                // Navigating to page 2 clears selection.
                await vm.PdfPreview.NextPageCommand.ExecuteAsync(null);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.False(vm.PdfPreview.HasSelection);
                Assert.Null(vm.PdfPreview.SelectionOverlayRectDip);

                // Single click without drag clears selection.
                surface.BeginSelectionDrag(new Point(40, 60));
                surface.UpdateSelectionDrag(new Point(140, 120));
                surface.EndSelectionDrag(new Point(140, 120));
                Assert.True(vm.PdfPreview.HasSelection);

                surface.BeginSelectionDrag(new Point(50, 50));
                surface.EndSelectionDrag(new Point(50, 50));
                Assert.False(vm.PdfPreview.HasSelection);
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
    public void ImagePreview_selection_drag_preserves_Exif_and_Raw_crops_across_zoom_and_rotation()
    {
        var tempDir = CreateTempDir();
        try
        {
            var jpegBytes = CreateOrientedQuadrantJpeg(60, 100, ImageExifOrientation.RightTop);
            var jpegPath = Path.Combine(tempDir, "exif-select.jpg");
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

                vm.ImagePreview.OpenFile(jpegPath);
                Assert.True(vm.ImagePreview.HasImage);
                Assert.False(vm.ImagePreview.HasSelection);

                surface.BeginSelectionDrag(new Point(6, 10));
                surface.UpdateSelectionDrag(new Point(28, 44));
                surface.EndSelectionDrag(new Point(28, 44));

                Assert.True(vm.ImagePreview.HasSelection);
                Assert.NotNull(vm.ImagePreview.CurrentSelectionMapping);
                var originalExifCrop = vm.ImagePreview.CurrentSelectionMapping.ExifOrientedCropPixels;
                var originalRawCrop = vm.ImagePreview.CurrentSelectionMapping.RawCropPixels;
                var originalOverlay = vm.ImagePreview.SelectionOverlayRectDip!.Value;

                // Zoom in -> EXIF & Raw crop pixels stay invariant, overlay scales.
                vm.ImagePreview.ZoomInCommand.Execute(null);
                Assert.True(vm.ImagePreview.HasSelection);
                Assert.Equal(originalExifCrop, vm.ImagePreview.CurrentSelectionMapping.ExifOrientedCropPixels);
                Assert.Equal(originalRawCrop, vm.ImagePreview.CurrentSelectionMapping.RawCropPixels);
                Assert.True(vm.ImagePreview.SelectionOverlayRectDip!.Value.Width > originalOverlay.Width);

                // Rotate clockwise -> EXIF & Raw crop pixels stay invariant.
                vm.ImagePreview.RotateClockwiseCommand.Execute(null);
                Assert.True(vm.ImagePreview.HasSelection);
                Assert.Equal(90, vm.ImagePreview.CurrentTransform.ViewRotationDegrees);
                Assert.Equal(originalExifCrop, vm.ImagePreview.CurrentSelectionMapping.ExifOrientedCropPixels);
                Assert.Equal(originalRawCrop, vm.ImagePreview.CurrentSelectionMapping.RawCropPixels);

                // Clear selection command resets selection state.
                vm.ImagePreview.ClearSelectionCommand.Execute(null);
                Assert.False(vm.ImagePreview.HasSelection);
                Assert.Null(vm.ImagePreview.SelectionOverlayRectDip);
                Assert.Null(vm.ImagePreview.CurrentSelectionMapping);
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

    private static byte[] GenerateCroppedRotatedTwoPagePdf()
    {
        var sb = new StringBuilder();
        var offsets = new List<int> { 0 };
        sb.Append("%PDF-1.4\n");

        void AddObject(int num, string body)
        {
            offsets.Add(sb.Length);
            sb.Append(num.ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }

        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
        AddObject(2, "<< /Type /Pages /Kids [3 0 R 4 0 R] /Count 2 >>");
        AddObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 0 /Resources << >> >>");
        AddObject(4, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 90 /Resources << >> >>");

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
            canvas.DrawRect(0, 0, halfW, halfH, new SKPaint { Color = new SKColor(220, 24, 24) });
            canvas.DrawRect(halfW, 0, uprightW - halfW, halfH, new SKPaint { Color = new SKColor(24, 200, 32) });
            canvas.DrawRect(0, halfH, halfW, uprightH - halfH, new SKPaint { Color = new SKColor(24, 48, 220) });
            canvas.DrawRect(halfW, halfH, uprightW - halfW, uprightH - halfH, new SKPaint { Color = new SKColor(235, 220, 24) });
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
                rawBitmap.SetPixel(
                    Math.Clamp((int)Math.Floor(rx), 0, rawW - 1),
                    Math.Clamp((int)Math.Floor(ry), 0, rawH - 1),
                    upright.GetPixel(dx, dy));
            }
        }

        using var image = SKImage.FromBitmap(rawBitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        var jpegBytes = encoded.ToArray();
        if (orientation == ImageExifOrientation.TopLeft)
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
            (byte)((ushort)orientation & 0xFF), (byte)(((ushort)orientation >> 8) & 0xFF), 0x00, 0x00,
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

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s103-dt-{Guid.NewGuid():N}");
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
}
