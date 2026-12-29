using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Selection;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class CropPreparationDesktopTests
{
    [AvaloniaFact]
    public void ImagePreview_prepares_deskews_reverts_and_replays_crop_with_color_preserved()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pngPath = Path.Combine(tempDir, "tilted-snippet.png");
            File.WriteAllBytes(pngPath, CreateTiltedNotationPng(320, 200, 6.0));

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
                Assert.NotNull(pane.FindControl<Button>("ImagePreviewPrepareCropButton"));
                Assert.NotNull(pane.FindControl<Button>("ImagePreviewAutoDeskewButton"));
                Assert.NotNull(pane.FindControl<Button>("ImagePreviewRevertCorrectionsButton"));

                vm.ImagePreview.OpenFile(pngPath);
                Assert.True(vm.ImagePreview.HasImage);

                surface.BeginSelectionDrag(new Point(10, 10));
                surface.UpdateSelectionDrag(new Point(310, 190));
                surface.EndSelectionDrag(new Point(310, 190));
                Assert.True(vm.ImagePreview.HasSelection);

                // Baseline crop preparation.
                vm.ImagePreview.PrepareCropCommand.Execute(null);
                Assert.True(vm.ImagePreview.HasPreparedCrop);
                Assert.NotNull(vm.ImagePreview.PreparedCropBitmap);
                Assert.NotNull(vm.ImagePreview.CurrentPreparedCrop);
                Assert.NotNull(vm.ImagePreview.CurrentCropRecipe);
                Assert.Equal(CropColorPolicy.PreserveColor, vm.ImagePreview.CurrentPreparedCrop.ColorPolicy);
                var baselineSha = vm.ImagePreview.CurrentPreparedCrop.Sha256;

                // Apply auto-deskew + optional perspective quad.
                vm.ImagePreview.ActivePerspectiveQuad = PerspectiveQuad.CreateTrapezoidInset(0.05);
                vm.ImagePreview.AutoDeskewCommand.Execute(null);
                Assert.True(vm.ImagePreview.HasActiveCorrections);
                Assert.True(vm.ImagePreview.CurrentPreparedCrop.AppliedPerspectiveCorrection);
                var correctedRecipe = vm.ImagePreview.CurrentCropRecipe!;
                var correctedSha = vm.ImagePreview.CurrentPreparedCrop.Sha256;
                Assert.NotEqual(baselineSha, correctedSha);

                // Revert restores exact unmodified baseline crop.
                vm.ImagePreview.RevertCorrectionsCommand.Execute(null);
                Assert.False(vm.ImagePreview.HasActiveCorrections);
                Assert.Equal(baselineSha, vm.ImagePreview.CurrentPreparedCrop.Sha256);

                // Replay saved recipe reproduces the corrected crop byte-for-byte.
                var replay = vm.ImagePreview.ReplayCropFromRecipe(correctedRecipe);
                Assert.True(replay.IsSuccess);
                Assert.Equal(correctedSha, replay.Value.Sha256);
                Assert.True(vm.ImagePreview.HasActiveCorrections);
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
    public async Task PdfPreview_prepares_controlled_dpi_crop_applies_deskew_reverts_and_replays_recipe()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "prep.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateCroppedRotatedPdf(), TestContext.Current.CancellationToken);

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
                Assert.NotNull(pane.FindControl<Button>("PdfPreviewPrepareCropButton"));
                Assert.NotNull(pane.FindControl<Button>("PdfPreviewAutoDeskewButton"));
                Assert.NotNull(pane.FindControl<Button>("PdfPreviewRevertCorrectionsButton"));

                await vm.PdfPreview.OpenFileAsync(pdfPath);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.True(vm.PdfPreview.HasDocument);

                surface.BeginSelectionDrag(new Point(40, 60));
                surface.UpdateSelectionDrag(new Point(240, 220));
                surface.EndSelectionDrag(new Point(240, 220));
                Assert.True(vm.PdfPreview.HasSelection);

                await vm.PdfPreview.PrepareCropCommand.ExecuteAsync(null);
                Assert.True(vm.PdfPreview.HasPreparedCrop);
                Assert.NotNull(vm.PdfPreview.PreparedCropBitmap);
                Assert.NotNull(vm.PdfPreview.CurrentPreparedCrop);
                Assert.Equal(300, vm.PdfPreview.CurrentPreparedCrop.EffectivePdfDpi);
                Assert.Equal(CropColorPolicy.PreserveColor, vm.PdfPreview.CurrentPreparedCrop.ColorPolicy);
                var baselineSha = vm.PdfPreview.CurrentPreparedCrop.Sha256;

                vm.PdfPreview.DeskewAngleDegrees = 3.5;
                await vm.PdfPreview.PrepareCropCommand.ExecuteAsync(null);
                Assert.True(vm.PdfPreview.HasActiveCorrections);
                Assert.True(vm.PdfPreview.CurrentPreparedCrop.AppliedDeskew);
                var skewedRecipe = vm.PdfPreview.CurrentCropRecipe!;
                var skewedSha = vm.PdfPreview.CurrentPreparedCrop.Sha256;
                Assert.NotEqual(baselineSha, skewedSha);

                await vm.PdfPreview.RevertCorrectionsCommand.ExecuteAsync(null);
                Assert.False(vm.PdfPreview.HasActiveCorrections);
                Assert.Equal(baselineSha, vm.PdfPreview.CurrentPreparedCrop.Sha256);

                var replay = await vm.PdfPreview.ReplayCropFromRecipeAsync(skewedRecipe, TestContext.Current.CancellationToken);
                Assert.True(replay.IsSuccess);
                Assert.Equal(skewedSha, replay.Value.Sha256);
                Assert.True(vm.PdfPreview.HasActiveCorrections);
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

    private static byte[] CreateTiltedNotationPng(int width, int height, double tiltDegrees)
    {
        using var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(SKColors.White);
            canvas.Translate(width / 2f, height / 2f);
            canvas.RotateDegrees((float)tiltDegrees);
            canvas.Translate(-width / 2f, -height / 2f);

            using var blackPaint = new SKPaint { Color = new SKColor(20, 20, 20), Style = SKPaintStyle.Fill };
            using var redPaint = new SKPaint { Color = new SKColor(210, 28, 36), Style = SKPaintStyle.Fill };

            canvas.DrawRect(new SKRect(25, 60, width - 25, 70), blackPaint);
            canvas.DrawRect(new SKRect(25, 100, width - 25, 110), redPaint);
            canvas.DrawRect(new SKRect(25, 140, width - 25, 150), blackPaint);
            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(bmp);
        using var encoded = img.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static byte[] GenerateCroppedRotatedPdf()
    {
        const string content =
            "0.08 0.08 0.08 rg\n" +
            "80 420 280 14 re f\n" +
            "0.824 0.110 0.141 rg\n" +
            "80 450 180 12 re f\n";

        var objects = new List<string>
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 90 /Contents 4 0 R >>\nendobj\n",
            $"4 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream\nendobj\n",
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

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s104-ui-{Guid.NewGuid():N}");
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
