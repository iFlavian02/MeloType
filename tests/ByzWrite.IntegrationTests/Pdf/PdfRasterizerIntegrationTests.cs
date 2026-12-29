using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Pdf;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Pdf;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Pdf;

public sealed class PdfRasterizerIntegrationTests
{
    [Fact]
    public void CompositionRoot_registers_PdfToImageRasterizer_as_IPdfRasterizer()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var rasterizer = provider.GetRequiredService<IPdfRasterizer>();
        Assert.IsType<PdfToImageRasterizer>(rasterizer);
    }

    [Fact]
    public async Task Two_hundred_page_pdf_inspects_without_rendering_and_only_renders_requested_pages()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "book-200.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateMultiPagePdf(200), TestContext.Current.CancellationToken);

            var inner = new PdfToImageRasterizer(new NoOpOperationLogger());
            var spy = new CountingPdfRasterizerDecorator(inner);
            var cache = new PdfPreviewPageCache(spy, maxCachedPages: 4);

            var infoResult = await spy.InspectDocumentAsync(pdfPath, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(infoResult.IsSuccess, infoResult.IsFailure ? $"{infoResult.Error.Code}: {infoResult.Error.Message}" : string.Empty);
            Assert.Equal(200, infoResult.Value.PageCount);
            Assert.Equal(200, infoResult.Value.Pages.Length);
            Assert.Empty(spy.RenderedPageIndices);

            int[] sequence = [0, 199, 100, 42, 199, 150, 175];
            foreach (var page in sequence)
            {
                var pageResult = await cache.GetOrRenderPageAsync(pdfPath, page, dpi: 72, cancellationToken: TestContext.Current.CancellationToken);
                Assert.True(pageResult.IsSuccess, pageResult.IsFailure ? $"{pageResult.Error.Code}: {pageResult.Error.Message}" : string.Empty);
                Assert.False(pageResult.Value.PngBytes.IsEmpty);
                Assert.True(pageResult.Value.PixelWidth > 0);
                Assert.True(pageResult.Value.PixelHeight > 0);
                Assert.NotNull(pageResult.Value.PageMetrics);
                Assert.Equal(page, pageResult.Value.PageMetrics.PageIndex);
            }

            // Page 199 was requested twice -> only 6 distinct pages rendered.
            Assert.Equal([0, 199, 100, 42, 150, 175], spy.RenderedPageIndices);
            Assert.True(cache.GetMetrics().CachedPageCount <= 4);
            Assert.Equal(1, cache.GetMetrics().HitCount);
            Assert.Equal(6, cache.GetMetrics().RenderCount);
            Assert.Equal(2, cache.GetMetrics().EvictionCount);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Page_metrics_and_pixels_reflect_translated_CropBox_intrinsic_Rotate_and_view_rotation()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "cropped-rotated.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateCroppedRotatedPdf(), TestContext.Current.CancellationToken);

            var rasterizer = new PdfToImageRasterizer(new NoOpOperationLogger());
            var infoResult = await rasterizer.InspectDocumentAsync(pdfPath, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(infoResult.IsSuccess, infoResult.IsFailure ? $"{infoResult.Error.Code}: {infoResult.Error.Message}" : string.Empty);
            Assert.Equal(3, infoResult.Value.PageCount);

            // Page 0: MediaBox [0 0 600 800], CropBox [50 100 450 700] -> 400x600 pt, Rotate 0.
            var p0 = infoResult.Value.Pages[0];
            Assert.Equal(new PdfBoxPt(0, 0, 600, 800), p0.MediaBoxPt);
            Assert.Equal(new PdfBoxPt(50, 100, 450, 700), p0.CropBoxPt);
            Assert.True(p0.HasExplicitCropBox);
            Assert.Equal(0, p0.IntrinsicRotationDegrees);
            Assert.InRange(p0.DisplayedWidthPt, 399, 401);
            Assert.InRange(p0.DisplayedHeightPt, 599, 601);

            // Page 1: MediaBox [0 0 600 800], CropBox [50 100 450 700], Rotate 90 -> displayed 600x400 pt.
            var p1 = infoResult.Value.Pages[1];
            Assert.Equal(90, p1.IntrinsicRotationDegrees);
            Assert.True(p1.HasExplicitCropBox);
            Assert.InRange(p1.DisplayedWidthPt, 599, 601);
            Assert.InRange(p1.DisplayedHeightPt, 399, 401);

            // Page 2: MediaBox [0 0 500 700], no CropBox, Rotate 180 -> displayed 500x700 pt.
            var p2 = infoResult.Value.Pages[2];
            Assert.Equal(180, p2.IntrinsicRotationDegrees);
            Assert.False(p2.HasExplicitCropBox);
            Assert.InRange(p2.DisplayedWidthPt, 499, 501);
            Assert.InRange(p2.DisplayedHeightPt, 699, 701);

            // Rasterize page 0 at 72 DPI (rot 0 -> 400x600 px) and 144 DPI (rot 90 -> 1200x800 px).
            var r0 = await rasterizer.RasterizePageAsync(pdfPath, 0, dpi: 72, rotationDegrees: 0, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(r0.IsSuccess);
            Assert.InRange(r0.Value.PixelWidth, 398, 402);
            Assert.InRange(r0.Value.PixelHeight, 598, 602);
            using (var bmp = SKBitmap.Decode(r0.Value.PngBytes.ToArray()))
            {
                Assert.NotNull(bmp);
                Assert.Equal(r0.Value.PixelWidth, bmp.Width);
                Assert.Equal(r0.Value.PixelHeight, bmp.Height);
            }

            var r0Rot = await rasterizer.RasterizePageAsync(pdfPath, 0, dpi: 144, rotationDegrees: 90, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(r0Rot.IsSuccess);
            Assert.InRange(r0Rot.Value.PixelWidth, 1196, 1204);
            Assert.InRange(r0Rot.Value.PixelHeight, 796, 804);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Invalid_encrypted_missing_directory_and_out_of_range_pdfs_return_expected_diagnostics()
    {
        var tempDir = CreateTempDir();
        try
        {
            var rasterizer = new PdfToImageRasterizer(new NoOpOperationLogger());

            // Missing file
            var missing = await rasterizer.InspectDocumentAsync(Path.Combine(tempDir, "does-not-exist.pdf"), cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(missing.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfFileNotFound, missing.Error.Code);

            // Directory path instead of file
            var dirResult = await rasterizer.InspectDocumentAsync(tempDir, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(dirResult.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfAccessDenied, dirResult.Error.Code);

            // Invalid / corrupt PDF
            var corruptPath = Path.Combine(tempDir, "corrupt.pdf");
            await File.WriteAllBytesAsync(corruptPath, Encoding.ASCII.GetBytes("this is not a valid pdf document"), TestContext.Current.CancellationToken);
            var corrupt = await rasterizer.InspectDocumentAsync(corruptPath, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(corrupt.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfInvalidFormat, corrupt.Error.Code);

            // Password-protected / encrypted PDF
            var encryptedPath = Path.Combine(tempDir, "protected.pdf");
            await File.WriteAllBytesAsync(encryptedPath, GenerateEncryptedPdf(), TestContext.Current.CancellationToken);
            var protectedInspect = await rasterizer.InspectDocumentAsync(encryptedPath, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(protectedInspect.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfPasswordProtected, protectedInspect.Error.Code);

            // Valid 2-page PDF with out-of-range page and invalid render options
            var validPath = Path.Combine(tempDir, "two-pages.pdf");
            await File.WriteAllBytesAsync(validPath, GenerateMultiPagePdf(2), TestContext.Current.CancellationToken);

            var pageTooHigh = await rasterizer.RasterizePageAsync(validPath, pageIndex: 5, dpi: 72, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(pageTooHigh.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfPageOutOfRange, pageTooHigh.Error.Code);

            var negPage = await rasterizer.RasterizePageAsync(validPath, pageIndex: -1, dpi: 72, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(negPage.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfPageOutOfRange, negPage.Error.Code);

            var badDpi = await rasterizer.RasterizePageAsync(validPath, pageIndex: 0, dpi: 5, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(badDpi.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfInvalidRenderOptions, badDpi.Error.Code);

            var badRot = await rasterizer.RasterizePageAsync(validPath, pageIndex: 0, dpi: 72, rotationDegrees: 45, cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(badRot.IsFailure);
            Assert.Equal(DiagnosticCodes.PdfInvalidRenderOptions, badRot.Error.Code);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Pre_canceled_token_throws_without_rendering()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "cancel.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateMultiPagePdf(3), TestContext.Current.CancellationToken);

            var inner = new PdfToImageRasterizer(new NoOpOperationLogger());
            var spy = new CountingPdfRasterizerDecorator(inner);
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => spy.InspectDocumentAsync(pdfPath, cancellationToken: cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => spy.RasterizePageAsync(pdfPath, 0, dpi: 72, cancellationToken: cts.Token));

            Assert.Empty(spy.RenderedPageIndices);
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    private static byte[] GenerateMultiPagePdf(int pageCount)
    {
        var sb = new StringBuilder();
        var offsets = new List<int> { 0 };
        sb.Append("%PDF-1.4\n");

        void AddObject(int num, string body)
        {
            offsets.Add(sb.Length);
            sb.Append(num.ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }

        // Object 1: Catalog, Object 2: Pages, Objects 3..(2+pageCount): Page, Objects (3+pageCount)..: Content streams
        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");

        var kids = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{3 + i} 0 R"));
        AddObject(2, $"<< /Type /Pages /Kids [{kids}] /Count {pageCount} /MediaBox [0 0 595 842] >>");

        for (var i = 0; i < pageCount; i++)
        {
            var contentObjNum = 3 + pageCount + i;
            AddObject(3 + i, $"<< /Type /Page /Parent 2 0 R /Contents {contentObjNum} 0 R /Resources << >> >>");
        }

        for (var i = 0; i < pageCount; i++)
        {
            var x = 40 + (i % 10) * 30;
            var y = 60 + (i % 20) * 25;
            var streamBody = $"0.2 0.2 0.8 rg {x} {y} 120 40 re f\n";
            AddObject(
                3 + pageCount + i,
                $"<< /Length {streamBody.Length} >>\nstream\n{streamBody}endstream");
        }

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

    private static byte[] GenerateCroppedRotatedPdf()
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
        AddObject(2, "<< /Type /Pages /Kids [3 0 R 4 0 R 5 0 R] /Count 3 >>");
        AddObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 0 /Resources << >> >>");
        AddObject(4, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /CropBox [50 100 450 700] /Rotate 90 /Resources << >> >>");
        AddObject(5, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 500 700] /Rotate 180 /Resources << >> >>");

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

    private static byte[] GenerateEncryptedPdf()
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
        AddObject(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 /MediaBox [0 0 612 792] >>");
        AddObject(3, "<< /Type /Page /Parent 2 0 R /Resources << >> >>");
        AddObject(4, "<< /Filter /Standard /V 1 /R 2 /O <00112233445566778899AABBCCDDEEFF00112233445566778899AABBCCDDEEFF> /U <112233445566778899AABBCCDDEEFF00112233445566778899AABBCCDDEEFF00> /P -4 >>");

        var xrefOffset = sb.Length;
        sb.Append("xref\n0 ").Append(offsets.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
        sb.Append("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            sb.Append(offsets[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        }

        sb.Append("trailer\n<< /Size ").Append(offsets.Count.ToString(CultureInfo.InvariantCulture))
            .Append(" /Root 1 0 R /Encrypt 4 0 R /ID [<0123456789ABCDEF0123456789ABCDEF> <0123456789ABCDEF0123456789ABCDEF>] >>\n");
        sb.Append("startxref\n").Append(xrefOffset.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s101-int-{Guid.NewGuid():N}");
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

    private sealed class CountingPdfRasterizerDecorator(IPdfRasterizer inner) : IPdfRasterizer
    {
        public List<int> RenderedPageIndices { get; } = [];

        public Task<Result<PdfDocumentInfo, Diagnostic>> InspectDocumentAsync(
            string pdfFilePath,
            string? password = null,
            CancellationToken cancellationToken = default)
            => inner.InspectDocumentAsync(pdfFilePath, password, cancellationToken);

        public Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
            string pdfFilePath,
            int pageIndex,
            int dpi = 150,
            int rotationDegrees = 0,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RenderedPageIndices.Add(pageIndex);
            return inner.RasterizePageAsync(pdfFilePath, pageIndex, dpi, rotationDegrees, password, cancellationToken);
        }
    }
}
