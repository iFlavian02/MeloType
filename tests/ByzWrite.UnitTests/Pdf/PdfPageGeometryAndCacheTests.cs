using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Pdf;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Pdf;
using Xunit;

namespace ByzWrite.UnitTests.Pdf;

public sealed class PdfPageGeometryAndCacheTests
{
    [Fact]
    public void Parser_extracts_inherited_MediaBox_CropBox_Rotate_and_child_overrides()
    {
        var pdf = BuildMinimalPdf(
            parentMediaBox: "[0 0 600 800]",
            parentCropBox: null,
            parentRotate: 90,
            pages:
            [
                // Inherits MediaBox and Rotate=90 from parent.
                (null, null, null),
                // Overrides with translated CropBox and Rotate=180.
                (null, "[50 100 450 700]", 180),
                // Overrides with CropBox extending outside MediaBox (must be clipped to MediaBox).
                ("[0 0 500 700]", "[-40 -20 620 820]", -90),
            ]);

        var parsed = PdfPageGeometryParser.TryParse(pdf);
        Assert.NotNull(parsed);
        Assert.Equal(3, parsed.Value.Length);

        var p0 = parsed.Value[0];
        Assert.Equal(new PdfBoxPt(0, 0, 600, 800), p0.MediaBoxPt);
        Assert.Equal(new PdfBoxPt(0, 0, 600, 800), p0.CropBoxPt);
        Assert.False(p0.HasExplicitCropBox);
        Assert.Equal(90, p0.IntrinsicRotationDegrees);

        var p1 = parsed.Value[1];
        Assert.Equal(new PdfBoxPt(0, 0, 600, 800), p1.MediaBoxPt);
        Assert.Equal(new PdfBoxPt(50, 100, 450, 700), p1.CropBoxPt);
        Assert.True(p1.HasExplicitCropBox);
        Assert.Equal(180, p1.IntrinsicRotationDegrees);

        var p2 = parsed.Value[2];
        Assert.Equal(new PdfBoxPt(0, 0, 500, 700), p2.MediaBoxPt);
        Assert.Equal(new PdfBoxPt(0, 0, 500, 700), p2.CropBoxPt);
        Assert.True(p2.HasExplicitCropBox);
        Assert.Equal(270, p2.IntrinsicRotationDegrees);
    }

    [Fact]
    public void Parser_handles_200_page_pdf_and_indirect_boxes()
    {
        var pages = Enumerable.Range(0, 200)
            .Select(i => ((string?)null, i == 199 ? "[20 30 580 810]" : (string?)null, i % 4 == 0 ? 90 : (int?)null))
            .ToArray();

        var pdf = BuildMinimalPdf("[0 0 595 842]", null, null, pages);
        var parsed = PdfPageGeometryParser.TryParse(pdf);

        Assert.NotNull(parsed);
        Assert.Equal(200, parsed.Value.Length);
        Assert.Equal(90, parsed.Value[0].IntrinsicRotationDegrees);
        Assert.Equal(0, parsed.Value[1].IntrinsicRotationDegrees);
        Assert.True(parsed.Value[199].HasExplicitCropBox);
        Assert.Equal(new PdfBoxPt(20, 30, 580, 810), parsed.Value[199].CropBoxPt);
    }

    [Fact]
    public void Parser_returns_null_for_invalid_bytes()
    {
        Assert.Null(PdfPageGeometryParser.TryParse(Encoding.ASCII.GetBytes("not a pdf")));
        Assert.Null(PdfPageGeometryParser.TryParse([]));
    }

    [Fact]
    public async Task Cache_renders_lazily_reuses_hits_and_evicts_by_page_count()
    {
        var fake = new CountingFakeRasterizer(pageCount: 200, pngSizeBytes: 128);
        var cache = new PdfPreviewPageCache(fake, maxCachedPages: 3, maxTotalBytes: 1024 * 1024);

        // Request pages 0, 199, 100 -> 3 renders, 0 evictions.
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 0, dpi: 144, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 199, dpi: 144, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 100, dpi: 144, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal([0, 199, 100], fake.RenderedPages);

        // Revisit page 0 -> cache hit, promotes 0 to MRU (order: 0, 100, 199).
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 0, dpi: 144, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal(3, fake.RenderedPages.Count);

        // Request page 50 -> evicts LRU page 199.
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 50, dpi: 144, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        var metrics = cache.GetMetrics();
        Assert.Equal(3, metrics.CachedPageCount);
        Assert.Equal(1, metrics.HitCount);
        Assert.Equal(4, metrics.MissCount);
        Assert.Equal(1, metrics.EvictionCount);
        Assert.DoesNotContain(199, cache.GetCachedPageIndices());
        Assert.Contains(0, cache.GetCachedPageIndices());
        Assert.Contains(100, cache.GetCachedPageIndices());
        Assert.Contains(50, cache.GetCachedPageIndices());
    }

    [Fact]
    public async Task Cache_evicts_by_byte_budget_and_separates_dpi_and_rotation_keys()
    {
        var fake = new CountingFakeRasterizer(pageCount: 10, pngSizeBytes: 500);
        var cache = new PdfPreviewPageCache(fake, maxCachedPages: 10, maxTotalBytes: 1000);

        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 0, dpi: 144, rotationDegrees: 0, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 0, dpi: 200, rotationDegrees: 0, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal(2, cache.GetMetrics().CachedPageCount);
        Assert.Equal(1000, cache.GetMetrics().CachedBytes);

        // Rotation 360 normalizes to 0 -> hits existing (page 0, dpi 144, rot 0).
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 0, dpi: 144, rotationDegrees: 360, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal(1, cache.GetMetrics().HitCount);

        // Adding a 3rd entry exceeds byte budget (1500 > 1000) -> evicts LRU.
        Assert.True((await cache.GetOrRenderPageAsync("book.pdf", 1, dpi: 144, rotationDegrees: 90, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True(cache.GetMetrics().CachedBytes <= 1000);
        Assert.Equal(1, cache.GetMetrics().EvictionCount);
    }

    [Fact]
    public async Task Cache_does_not_cache_failures_or_cancellations()
    {
        var fake = new CountingFakeRasterizer(pageCount: 5, pngSizeBytes: 64) { FailNext = true };
        var cache = new PdfPreviewPageCache(fake, maxCachedPages: 4);

        var failResult = await cache.GetOrRenderPageAsync("book.pdf", 2, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(failResult.IsFailure);
        Assert.Equal(0, cache.GetMetrics().CachedPageCount);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cache.GetOrRenderPageAsync("book.pdf", 3, cancellationToken: cts.Token));
        Assert.Equal(0, cache.GetMetrics().CachedPageCount);

        fake.FailNext = false;
        var okResult = await cache.GetOrRenderPageAsync("book.pdf", 2, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(okResult.IsSuccess);
        Assert.Equal(1, cache.GetMetrics().CachedPageCount);
    }

    private static byte[] BuildMinimalPdf(
        string parentMediaBox,
        string? parentCropBox,
        int? parentRotate,
        (string? MediaBox, string? CropBox, int? Rotate)[] pages)
    {
        var sb = new StringBuilder();
        var offsets = new List<int> { 0 };
        sb.Append("%PDF-1.4\n");

        void AddObject(int num, string body)
        {
            offsets.Add(sb.Length);
            sb.Append(num.ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }

        var kidsRefs = string.Join(" ", Enumerable.Range(0, pages.Length).Select(i => $"{3 + i} 0 R"));
        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");

        var pagesDict = new StringBuilder($"<< /Type /Pages /Kids [{kidsRefs}] /Count {pages.Length} /MediaBox {parentMediaBox}");
        if (parentCropBox is not null)
        {
            pagesDict.Append(" /CropBox ").Append(parentCropBox);
        }

        if (parentRotate is { } pr)
        {
            pagesDict.Append(" /Rotate ").Append(pr.ToString(CultureInfo.InvariantCulture));
        }

        pagesDict.Append(" >>");
        AddObject(2, pagesDict.ToString());

        for (var i = 0; i < pages.Length; i++)
        {
            var (media, crop, rot) = pages[i];
            var pageDict = new StringBuilder("<< /Type /Page /Parent 2 0 R");
            if (media is not null)
            {
                pageDict.Append(" /MediaBox ").Append(media);
            }

            if (crop is not null)
            {
                pageDict.Append(" /CropBox ").Append(crop);
            }

            if (rot is { } r)
            {
                pageDict.Append(" /Rotate ").Append(r.ToString(CultureInfo.InvariantCulture));
            }

            pageDict.Append(" >>");
            AddObject(3 + i, pageDict.ToString());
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

    private sealed class CountingFakeRasterizer(int pageCount, int pngSizeBytes) : IPdfRasterizer
    {
        public List<int> RenderedPages { get; } = [];

        public bool FailNext { get; set; }

        public Task<Result<PdfDocumentInfo, Diagnostic>> InspectDocumentAsync(
            string pdfFilePath,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pages = Enumerable.Range(0, pageCount)
                .Select(i => new PdfPageMetrics(
                    i,
                    new PdfBoxPt(0, 0, 595, 842),
                    new PdfBoxPt(0, 0, 595, 842),
                    0,
                    595,
                    842,
                    false))
                .ToImmutableArray();
            return Task.FromResult(Result.Ok(new PdfDocumentInfo(pdfFilePath, pageCount, pages)));
        }

        public Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
            string pdfFilePath,
            int pageIndex,
            int dpi = 150,
            int rotationDegrees = 0,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (FailNext)
            {
                return Task.FromResult(Result.Fail<RasterizedPageResult>(
                    DiagnosticCodes.PdfRasterizationFailed,
                    "Simulated render failure."));
            }

            RenderedPages.Add(pageIndex);
            var bytes = ImmutableArray.Create(new byte[pngSizeBytes]);
            return Task.FromResult(Result.Ok(new RasterizedPageResult(bytes, 100, 140, dpi, rotationDegrees)));
        }
    }
}
