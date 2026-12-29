using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class TranscriptionRequestAndBookmarkDesktopTests
{
    private sealed class FakeCapturingTranscriptionProvider : ITranscriptionProvider
    {
        public List<TranscriptionRequest> ReceivedRequests { get; } = [];

        public Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
            TranscriptionRequest request,
            CancellationToken cancellationToken = default)
        {
            ReceivedRequests.Add(request);
            return Task.FromResult(Result.Ok(new TranscriptionProposal(
                request.RequestId,
                ContractVersions.TranscriptionContractVersion,
                request.NotationCatalogVersion,
                "fake-desktop-provider",
                "fake-v0",
                hasLeadingContext: false,
                lines: ImmutableArray<TranscriptionLineProposal>.Empty)));
        }
    }

    private sealed class FakeClipboardImageService : IClipboardImageService
    {
        private readonly byte[] _pngBytes;

        public FakeClipboardImageService(byte[] pngBytes) => _pngBytes = pngBytes;

        public Task<Result<ClipboardImageData, Diagnostic>> TryReadImageAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Ok(new ClipboardImageData(
                _pngBytes.ToImmutableArray(),
                "image/png",
                "clipboard-snippet.png")));
    }

    [AvaloniaFact]
    public async Task PdfPreview_captures_region_only_request_and_keeps_bookmark_fixed_after_caret_motion()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "two-page-cropped-rotated.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateTwoPageCroppedRotatedPdf(), TestContext.Current.CancellationToken);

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
                Assert.NotNull(pane.FindControl<Button>("PdfPreviewCaptureRequestButton"));

                // Prepare two clusters in the editor and place caret between them.
                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;
                var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
                var para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
                var clusterA = new NeumeCluster(new InlineId("inl_pdf_a"), sectionId, new SignId("neume.oligon"));
                var clusterB = new NeumeCluster(new InlineId("inl_pdf_b"), sectionId, new SignId("neume.ison"));
                var tx = new ByzWrite.Core.Editing.EditTransaction(
                    "Seed clusters",
                    [new ByzWrite.Core.Editing.InsertInlinesAtCaretOperation(CaretPosition.AtBlockStart(para.Id), [clusterA, clusterB])],
                    session.Selection);
                Assert.True(session.ApplyTransaction(tx).IsSuccess);
                session.MoveCaret(CaretPosition.AfterInline(para.Id, clusterA.Id));

                // Open 2-page PDF and navigate to page 2 (index 1).
                await vm.PdfPreview.OpenFileAsync(pdfPath);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);
                await vm.PdfPreview.NextPageAsync();
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.Equal(1, vm.PdfPreview.CurrentPageIndex);

                // Select a central region containing red+black ink while excluding the outer blue marker.
                surface.BeginSelectionDrag(new Point(80, 120));
                surface.UpdateSelectionDrag(new Point(280, 260));
                surface.EndSelectionDrag(new Point(280, 260));
                Assert.True(vm.PdfPreview.HasSelection);

                var boxAt100 = vm.PdfPreview.CurrentSelectionMapping!.PageBoxPt;
                await vm.PdfPreview.ZoomInAsync();
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);
                var boxAt125 = vm.PdfPreview.CurrentSelectionMapping!.PageBoxPt;
                Assert.Equal(boxAt100.LeftPt, boxAt125.LeftPt, precision: 3);
                Assert.Equal(boxAt100.WidthPt, boxAt125.WidthPt, precision: 3);

                // Capture region-only request + insertion bookmark.
                var captureResult = await vm.CapturePdfTranscriptionRequestAsync(
                    new TranscriptionRequestCaptureOptions(languages: ["ro", "el"]),
                    TestContext.Current.CancellationToken);
                Assert.True(captureResult.IsSuccess);
                var submission = captureResult.Value;

                Assert.True(vm.HasCapturedTranscriptionSubmission);
                Assert.True(vm.PdfPreview.HasCapturedSubmission);
                Assert.Equal(TranscriptionSourceKind.PdfPage, submission.SourceKind);
                Assert.Equal(1, submission.Request.SourcePage);
                Assert.Equal(ContractVersions.TranscriptionContractVersion, submission.Request.ContractVersion);
                Assert.Equal(session.Catalog.CatalogVersion, submission.Request.NotationCatalogVersion);
                Assert.Equal(["ro", "el"], submission.Request.Languages);
                Assert.Equal(clusterA.Id, submission.InsertionBookmark.LeftInlineId);
                Assert.Equal(clusterB.Id, submission.InsertionBookmark.RightInlineId);

                // Pass to fake ITranscriptionProvider and inspect decoded pixels ONLY.
                var fakeProvider = new FakeCapturingTranscriptionProvider();
                Assert.True((await fakeProvider.RecognizeAsync(submission.Request, TestContext.Current.CancellationToken)).IsSuccess);
                var received = Assert.Single(fakeProvider.ReceivedRequests);

                var croppedBytes = Convert.FromBase64String(received.ImageBase64);
                using (var croppedBmp = SKBitmap.Decode(croppedBytes))
                {
                    Assert.NotNull(croppedBmp);
                    Assert.Equal(submission.CropPixelWidth, croppedBmp.Width);
                    Assert.Equal(submission.CropPixelHeight, croppedBmp.Height);
                    Assert.True(HasColor(croppedBmp, isRed: true), "Expected red inside-crop marker to be preserved.");
                    Assert.False(HasColor(croppedBmp, isRed: false), "Outer blue marker must NOT appear in cropped request.");
                }

                // Move editor caret elsewhere and switch modes; stored bookmark stays fixed.
                session.SwitchMode(EditorMode.FreeText);
                session.MoveCaretToDocumentEnd();
                session.SwitchMode(EditorMode.Lyrics);
                session.MoveCaretToDocumentStart();

                var capturedBookmark = vm.LastCapturedTranscriptionSubmission!.InsertionBookmark;
                Assert.Equal(clusterA.Id, capturedBookmark.LeftInlineId);
                Assert.Equal(clusterB.Id, capturedBookmark.RightInlineId);
                var resolved = vm.ResolveCapturedSubmissionBookmark();
                Assert.NotNull(resolved);
                Assert.True(resolved.IsResolved);
                Assert.Equal(CaretPosition.AfterInline(para.Id, clusterA.Id), resolved.ResolvedCaret);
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
    public void RotatedPhoto_and_ClipboardSnippet_capture_region_only_requests_with_fixed_bookmarks()
    {
        var tempDir = CreateTempDir();
        try
        {
            // Photo with EXIF RightTop orientation: red band inside crop, blue band outside crop.
            var jpegPath = Path.Combine(tempDir, "exif-rotated.jpg");
            File.WriteAllBytes(jpegPath, CreateExifRightTopJpegWithMarkers(240, 180));

            var snippetPng = CreateMarkerPng(200, 140);
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IClipboardImageService>(new FakeClipboardImageService(snippetPng));
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<ImagePreviewPanel>("ImagePreviewPane");
                var surface = pane?.FindControl<SourceImagePreviewControl>("ImagePreviewSurface");
                Assert.NotNull(pane);
                Assert.NotNull(surface);
                Assert.NotNull(pane.FindControl<Button>("ImagePreviewCaptureRequestButton"));

                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;
                var sectionId = session.CurrentSnapshot.Document.MusicSections[0].Id;
                var para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
                var cluster1 = new NeumeCluster(new InlineId("inl_img_1"), sectionId, new SignId("neume.oligon"));
                var cluster2 = new NeumeCluster(new InlineId("inl_img_2"), sectionId, new SignId("neume.ison"));
                var tx = new ByzWrite.Core.Editing.EditTransaction(
                    "Seed clusters",
                    [new ByzWrite.Core.Editing.InsertInlinesAtCaretOperation(CaretPosition.AtBlockStart(para.Id), [cluster1, cluster2])],
                    session.Selection);
                Assert.True(session.ApplyTransaction(tx).IsSuccess);
                session.MoveCaret(CaretPosition.BeforeInline(para.Id, cluster2.Id));

                // 1. Rotated photo
                vm.ImagePreview.OpenFile(jpegPath);
                surface.BeginSelectionDrag(new Point(60, 50));
                surface.UpdateSelectionDrag(new Point(180, 130));
                surface.EndSelectionDrag(new Point(180, 130));
                Assert.True(vm.ImagePreview.HasSelection);

                var exifCropAt100 = vm.ImagePreview.CurrentSelectionMapping!.ExifOrientedCropPixels;
                vm.ImagePreview.RotateClockwiseCommand.Execute(null);
                var exifCropAt90 = vm.ImagePreview.CurrentSelectionMapping!.ExifOrientedCropPixels;
                Assert.Equal(exifCropAt100, exifCropAt90);

                var photoResult = vm.CaptureImageTranscriptionRequest();
                Assert.True(photoResult.IsSuccess);
                var photoSub = photoResult.Value;
                Assert.Equal(TranscriptionSourceKind.ImageFile, photoSub.SourceKind);
                Assert.Equal(0, photoSub.Request.SourcePage);
                Assert.Equal(90.0, photoSub.Request.Region.RotationDegrees, precision: 6);

                using (var photoBmp = SKBitmap.Decode(Convert.FromBase64String(photoSub.Request.ImageBase64)))
                {
                    Assert.NotNull(photoBmp);
                    Assert.True(photoBmp.Width < 240 && photoBmp.Height < 180);
                    Assert.True(HasColor(photoBmp, isRed: true));
                    Assert.False(HasColor(photoBmp, isRed: false));
                }

                // Move caret after capture; bookmark remains fixed.
                session.MoveCaretToDocumentEnd();
                Assert.Equal(CaretPosition.BeforeInline(para.Id, cluster2.Id), vm.ResolveCapturedSubmissionBookmark()?.ResolvedCaret);

                // 2. Clipboard snippet
                vm.ImagePreview.PasteFromClipboardCommand.Execute(null);
                Assert.True(vm.ImagePreview.HasImage);
                surface.BeginSelectionDrag(new Point(40, 30));
                surface.UpdateSelectionDrag(new Point(160, 110));
                surface.EndSelectionDrag(new Point(160, 110));

                var clipResult = vm.CaptureImageTranscriptionRequest();
                Assert.True(clipResult.IsSuccess);
                var clipSub = clipResult.Value;
                Assert.Equal(TranscriptionSourceKind.ClipboardImage, clipSub.SourceKind);
                var roundTrip = TranscriptionContractValidator.ParseAndValidateRequest(
                    TranscriptionJsonCodec.SerializeRequest(clipSub.Request));
                Assert.True(roundTrip.IsSuccess);

                using (var clipBmp = SKBitmap.Decode(Convert.FromBase64String(clipSub.Request.ImageBase64)))
                {
                    Assert.NotNull(clipBmp);
                    Assert.True(clipBmp.Width < 200 && clipBmp.Height < 140);
                    Assert.True(HasColor(clipBmp, isRed: true));
                    Assert.False(HasColor(clipBmp, isRed: false));
                }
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

    private static bool HasColor(SKBitmap bmp, bool isRed)
    {
        for (var y = 0; y < bmp.Height; y++)
        {
            for (var x = 0; x < bmp.Width; x++)
            {
                var p = bmp.GetPixel(x, y);
                if (isRed && p.Red > 170 && p.Green < 80 && p.Blue < 80)
                {
                    return true;
                }

                if (!isRed && p.Blue > 170 && p.Red < 80 && p.Green < 80)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static byte[] CreateMarkerPng(int width, int height)
    {
        using var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(SKColors.White);
            using var blue = new SKPaint { Color = new SKColor(20, 40, 220), Style = SKPaintStyle.Fill };
            using var red = new SKPaint { Color = new SKColor(220, 28, 36), Style = SKPaintStyle.Fill };
            // Blue border marker strictly outside center crop
            canvas.DrawRect(new SKRect(0, 0, width, 16), blue);
            // Red marker strictly inside center crop
            canvas.DrawRect(new SKRect(70, 55, 130, 85), red);
            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(bmp);
        using var encoded = img.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static byte[] CreateExifRightTopJpegWithMarkers(int uprightWidth, int uprightHeight)
    {
        // Build raw pixels rotated 90 deg CCW so EXIF RightTop (90 deg CW) displays upright.
        using var raw = new SKBitmap(new SKImageInfo(uprightHeight, uprightWidth, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(raw))
        {
            canvas.Clear(SKColors.White);
            canvas.Translate(0, uprightWidth);
            canvas.RotateDegrees(-90);
            using var blue = new SKPaint { Color = new SKColor(20, 40, 220), Style = SKPaintStyle.Fill };
            using var red = new SKPaint { Color = new SKColor(220, 28, 36), Style = SKPaintStyle.Fill };
            canvas.DrawRect(new SKRect(0, 0, uprightWidth, 18), blue);
            canvas.DrawRect(new SKRect(90, 75, 150, 105), red);
            canvas.Flush();
        }

        using var img = SKImage.FromBitmap(raw);
        using var encoded = img.Encode(SKEncodedImageFormat.Jpeg, 95);
        return InjectExifOrientation(encoded.ToArray(), 6); // 6 = RightTop
    }

    private static byte[] InjectExifOrientation(byte[] jpegBytes, ushort orientation)
    {
        // Minimal TIFF/EXIF APP1 segment (little-endian) containing only tag 0x0112 (Orientation).
        byte[] app1Payload =
        [
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
            (byte)'I', (byte)'I', 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
            0x01, 0x00,
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00,
            (byte)(orientation & 0xFF), (byte)(orientation >> 8), 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];
        var segmentLen = app1Payload.Length + 2;
        using var ms = new MemoryStream(jpegBytes.Length + segmentLen + 2);
        ms.Write(jpegBytes, 0, 2); // SOI
        ms.WriteByte(0xFF);
        ms.WriteByte(0xE1); // APP1
        ms.WriteByte((byte)(segmentLen >> 8));
        ms.WriteByte((byte)(segmentLen & 0xFF));
        ms.Write(app1Payload, 0, app1Payload.Length);
        ms.Write(jpegBytes, 2, jpegBytes.Length - 2);
        return ms.ToArray();
    }

    private static byte[] GenerateTwoPageCroppedRotatedPdf()
    {
        // Page 1 is minimal; Page 2 has /MediaBox [0 0 600 800], /CropBox [50 100 450 700], /Rotate 90.
        // Viewed page 2 is 600x400 pt (800x533 DIP at 100%).
        // Place outer blue bar near top edge (outside viewport rect 80..280, 120..260) and red+black inside.
        const string page1Content = "0.2 0.2 0.2 rg\n100 100 50 50 re f\n";
        const string page2Content =
            "0.08 0.16 0.86 rg\n" +
            "60 120 20 560 re f\n" +
            "0.86 0.11 0.14 rg\n" +
            "200 220 120 60 re f\n" +
            "0.08 0.08 0.08 rg\n" +
            "200 300 120 20 re f\n";

        var objects = new List<string>
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R 5 0 R] /Count 2 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /Contents 4 0 R >>\nendobj\n",
            $"4 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(page1Content)} >>\nstream\n{page1Content}endstream\nendobj\n",
            "5 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 90 /Contents 6 0 R >>\nendobj\n",
            $"6 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(page2Content)} >>\nstream\n{page2Content}endstream\nendobj\n",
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
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s105-ui-{Guid.NewGuid():N}");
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
