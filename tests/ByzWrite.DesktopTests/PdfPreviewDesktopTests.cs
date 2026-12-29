using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PdfPreviewDesktopTests
{
    [AvaloniaFact]
    public async Task PdfPreview_opens_200_page_pdf_and_renders_only_requested_pages_across_navigation_zoom_and_rotation()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "desktop-200.pdf");
            await File.WriteAllBytesAsync(pdfPath, GenerateMultiPagePdf(200), TestContext.Current.CancellationToken);

            CountingRasterizerDecorator? spy = null;
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                var innerDescriptor = services.Last(static d => d.ServiceType == typeof(IPdfRasterizer));
                var innerFactory = innerDescriptor.ImplementationType!;
                services.AddSingleton<IPdfRasterizer>(sp =>
                {
                    var real = (IPdfRasterizer)ActivatorUtilities.CreateInstance(sp, innerFactory);
                    spy = new CountingRasterizerDecorator(real);
                    return spy;
                });
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<PdfPreviewPanel>("PdfPreviewPane");
                Assert.NotNull(pane);
                Assert.False(pane.IsVisible);

                await vm.PdfPreview.OpenFileAsync(pdfPath);
                await vm.PdfPreview.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.True(pane.IsVisible);
                Assert.True(vm.PdfPreview.HasDocument);
                Assert.Equal(200, vm.PdfPreview.PageCount);
                Assert.Equal(0, vm.PdfPreview.CurrentPageIndex);
                Assert.NotNull(vm.PdfPreview.CurrentPageBitmap);
                Assert.NotNull(vm.PdfPreview.CurrentPageMetrics);
                Assert.Equal([0], spy!.RenderedPages);

                // Navigate to last page (200 / index 199)
                await vm.PdfPreview.LastPageCommand.ExecuteAsync(null);
                Assert.Equal(199, vm.PdfPreview.CurrentPageIndex);
                Assert.Equal("200", vm.PdfPreview.PageIndexInputText);

                // Previous -> 198
                await vm.PdfPreview.PreviousPageCommand.ExecuteAsync(null);
                Assert.Equal(198, vm.PdfPreview.CurrentPageIndex);

                // Jump back to page 1 (index 0) -> cache hit!
                await vm.PdfPreview.FirstPageCommand.ExecuteAsync(null);
                Assert.Equal(0, vm.PdfPreview.CurrentPageIndex);
                Assert.Equal([0, 199, 198], spy.RenderedPages);
                Assert.True(vm.PdfPreview.CacheMetrics!.HitCount >= 1);

                // Zoom in -> re-renders page 0 at higher DPI
                var initialDpi = vm.PdfPreview.CurrentRasterDpi;
                await vm.PdfPreview.ZoomInCommand.ExecuteAsync(null);
                Assert.True(vm.PdfPreview.CurrentRasterDpi > initialDpi);
                Assert.Equal(125.0, vm.PdfPreview.ZoomPercent);

                // Rotate 90° -> updates view rotation and re-renders
                await vm.PdfPreview.RotateClockwiseCommand.ExecuteAsync(null);
                Assert.Equal(90, vm.PdfPreview.ViewRotationDegrees);
                Assert.NotNull(vm.PdfPreview.CurrentPageBitmap);
                Assert.True(vm.PdfPreview.CacheMetrics!.CachedPageCount <= vm.PdfPreview.CacheMetrics.MaxCachedPages);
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
    public async Task PdfPreview_surfaces_invalid_encrypted_and_missing_pdf_diagnostics()
    {
        var tempDir = CreateTempDir();
        try
        {
            var corruptPath = Path.Combine(tempDir, "corrupt.pdf");
            await File.WriteAllBytesAsync(corruptPath, Encoding.ASCII.GetBytes("not a pdf"), TestContext.Current.CancellationToken);

            var encryptedPath = Path.Combine(tempDir, "protected.pdf");
            await File.WriteAllBytesAsync(encryptedPath, GenerateEncryptedPdf(), TestContext.Current.CancellationToken);

            using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var pane = window.FindControl<PdfPreviewPanel>("PdfPreviewPane");
                Assert.NotNull(pane);
                var errorBanner = pane.FindControl<Border>("PdfPreviewErrorBanner");
                var passwordPanel = pane.FindControl<StackPanel>("PdfPreviewPasswordPanel");
                Assert.NotNull(errorBanner);
                Assert.NotNull(passwordPanel);

                // Missing file
                await vm.PdfPreview.OpenFileAsync(Path.Combine(tempDir, "missing.pdf"));
                Assert.True(vm.PdfPreview.HasError);
                Assert.True(errorBanner.IsVisible);
                Assert.Equal(DiagnosticCodes.PdfFileNotFound, vm.PdfPreview.LastDiagnostic?.Code);
                Assert.False(vm.PdfPreview.RequiresPassword);

                // Invalid / corrupt PDF
                await vm.PdfPreview.OpenFileAsync(corruptPath);
                Assert.True(vm.PdfPreview.HasError);
                Assert.Equal(DiagnosticCodes.PdfInvalidFormat, vm.PdfPreview.LastDiagnostic?.Code);
                Assert.False(vm.PdfPreview.RequiresPassword);

                // Password-protected PDF
                await vm.PdfPreview.OpenFileAsync(encryptedPath);
                Assert.True(vm.PdfPreview.HasError);
                Assert.Equal(DiagnosticCodes.PdfPasswordProtected, vm.PdfPreview.LastDiagnostic?.Code);
                Assert.True(vm.PdfPreview.RequiresPassword);
                Assert.True(passwordPanel.IsVisible);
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
    public async Task PdfPreview_cancels_obsolete_page_render_and_publishes_only_latest_page()
    {
        var controllable = new ControllableAsyncRasterizer(pageCount: 200);
        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IPdfRasterizer>(controllable);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            await vm.PdfPreview.OpenFileAsync("virtual-200.pdf");
            Assert.Equal(0, vm.PdfPreview.CurrentPageIndex);

            // Block page 10 render.
            var page10Started = controllable.ExpectPageRender(10);
            var page10Task = vm.PdfPreview.GoToPageIndexAsync(10);
            await page10Started.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            var page10Token = controllable.LastTokenForPage(10);
            Assert.False(page10Token.IsCancellationRequested);

            // Immediately navigate to page 150 -> must cancel page 10!
            controllable.ReleasePageImmediately(150);
            await vm.PdfPreview.GoToPageIndexAsync(150);
            await page10Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            Assert.True(page10Token.IsCancellationRequested);
            Assert.Equal(150, vm.PdfPreview.CurrentPageIndex);
            Assert.Equal("151", vm.PdfPreview.PageIndexInputText);
            Assert.False(vm.PdfPreview.IsLoading);

            // Test ClosePreviewCommand hides pane and clears state.
            vm.PdfPreview.ClosePreviewCommand.Execute(null);
            Assert.False(vm.PdfPreview.IsOpen);
            Assert.False(vm.PdfPreview.HasDocument);
            Assert.Null(vm.PdfPreview.CurrentPageBitmap);
        }
        finally
        {
            window.Close();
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

        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
        var kids = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{3 + i} 0 R"));
        AddObject(2, $"<< /Type /Pages /Kids [{kids}] /Count {pageCount} /MediaBox [0 0 595 842] >>");

        for (var i = 0; i < pageCount; i++)
        {
            AddObject(3 + i, "<< /Type /Page /Parent 2 0 R /Resources << >> >>");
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
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s101-desk-{Guid.NewGuid():N}");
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

    private sealed class CountingRasterizerDecorator(IPdfRasterizer inner) : IPdfRasterizer
    {
        public List<int> RenderedPages { get; } = [];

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
            RenderedPages.Add(pageIndex);
            return inner.RasterizePageAsync(pdfFilePath, pageIndex, dpi, rotationDegrees, password, cancellationToken);
        }
    }

    private sealed class ControllableAsyncRasterizer(int pageCount) : IPdfRasterizer
    {
        private readonly Dictionary<int, TaskCompletionSource> _startedSignals = [];
        private readonly Dictionary<int, CancellationToken> _tokens = [];
        private readonly HashSet<int> _blockedPages = [];

        public Task ExpectPageRender(int pageIndex)
        {
            _blockedPages.Add(pageIndex);
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _startedSignals[pageIndex] = tcs;
            return tcs.Task;
        }

        public void ReleasePageImmediately(int pageIndex) => _blockedPages.Remove(pageIndex);

        public CancellationToken LastTokenForPage(int pageIndex) => _tokens[pageIndex];

        public Task<Result<PdfDocumentInfo, Diagnostic>> InspectDocumentAsync(
            string pdfFilePath,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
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

        public async Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
            string pdfFilePath,
            int pageIndex,
            int dpi = 150,
            int rotationDegrees = 0,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            _tokens[pageIndex] = cancellationToken;
            if (_startedSignals.TryGetValue(pageIndex, out var started))
            {
                started.TrySetResult();
            }

            if (_blockedPages.Contains(pageIndex))
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            var metrics = new PdfPageMetrics(
                pageIndex,
                new PdfBoxPt(0, 0, 595, 842),
                new PdfBoxPt(0, 0, 595, 842),
                0,
                595,
                842,
                false);
            return Result.Ok(new RasterizedPageResult(ImmutableArray<byte>.Empty, 595, 842, dpi, rotationDegrees, metrics));
        }
    }
}
