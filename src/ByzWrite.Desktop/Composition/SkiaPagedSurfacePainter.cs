using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Controls;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using SkiaSharp;

namespace ByzWrite.Desktop.Composition;

/// <summary>
/// Skia-backed <see cref="IPagedSurfacePainter"/> delegating page rendering and caching
/// to the DI-managed <see cref="SkiaPagePictureCache"/>.
/// </summary>
public sealed class SkiaPagedSurfacePainter : IPagedSurfacePainter
{
    private static readonly PageRenderOptions DefaultPageRenderOptions = new(
        ClearBackground: true,
        BackgroundColorHex: "#FFFFFF",
        DrawPageBorder: true,
        PageBorderColorHex: "#CBD5E1",
        PageBorderThicknessPt: 0.75);

    private readonly SkiaPagePictureCache _cache;
    private readonly PageRenderOptions _renderOptions;

    public SkiaPagedSurfacePainter(
        SkiaPagePictureCache cache,
        PageRenderOptions? renderOptions = null)
    {
        ArgumentNullException.ThrowIfNull(cache);
        _cache = cache;
        _renderOptions = renderOptions ?? DefaultPageRenderOptions;
    }

    public PagedSurfaceCacheMetrics GetCacheMetrics()
    {
        var metrics = _cache.GetMetrics();
        return new PagedSurfaceCacheMetrics(
            metrics.MaxCachedPages,
            metrics.CachedPageCount,
            metrics.HitCount,
            metrics.MissCount,
            metrics.EvictionCount);
    }

    public void PaintPage(SKCanvas canvas, LayoutSnapshot snapshot, PageLayout page)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        _ = _cache.DrawPage(canvas, snapshot, page, _renderOptions);
    }

    public void PreparePage(LayoutSnapshot snapshot, PageLayout page)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        _ = _cache.PreparePage(snapshot, page, _renderOptions);
    }

    public Result<byte[], Diagnostic> RenderPageToPng(
        LayoutSnapshot snapshot,
        PageLayout page,
        double dpi = 144.0)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        if (!double.IsFinite(dpi) || dpi <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"DPI '{dpi}' must be a finite positive number.");
        }

        if (!double.IsFinite(page.SizePt.Width) || page.SizePt.Width <= 0.0 ||
            !double.IsFinite(page.SizePt.Height) || page.SizePt.Height <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page {page.PageIndex} dimensions ({page.SizePt.Width}x{page.SizePt.Height}pt) must be finite positive numbers.");
        }

        var scale = dpi / 72.0;
        var widthPx = Math.Max(1, (int)Math.Ceiling(page.SizePt.Width * scale));
        var heightPx = Math.Max(1, (int)Math.Ceiling(page.SizePt.Height * scale));

        var info = new SKImageInfo(widthPx, heightPx, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        if (surface is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"Failed to create Skia surface for page {page.PageIndex} PNG rendering.");
        }

        var canvas = surface.Canvas;
        canvas.Clear(SKColor.TryParse(_renderOptions.BackgroundColorHex, out var bg) ? bg : SKColors.White);
        canvas.Save();
        canvas.Scale((float)scale);

        var drawResult = _cache.DrawPage(canvas, snapshot, page, _renderOptions);
        canvas.Restore();

        if (drawResult.IsFailure)
        {
            return Result.Fail<byte[]>(drawResult.Error);
        }

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return Result.Ok(encoded.ToArray());
    }

    public Result<byte[], Diagnostic> RenderViewportToPng(
        LayoutSnapshot snapshot,
        PageViewportIndex viewportIndex,
        ViewportRectDip viewportDip,
        double surfaceWidthDip,
        double zoomFactor = 1.0,
        double dpi = 96.0,
        int overscanPages = 1,
        string backdropColorHex = "#E2E8F0")
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(viewportIndex);

        if (!double.IsFinite(dpi) || dpi <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"DPI '{dpi}' must be a finite positive number.");
        }

        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"Zoom factor '{zoomFactor}' must be a finite positive number.");
        }

        if (overscanPages < 0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"Overscan pages '{overscanPages}' must be non-negative.");
        }

        var dipScale = dpi / 96.0;
        var ptScale = (dpi / 72.0) * zoomFactor;
        var widthPx = Math.Max(1, (int)Math.Ceiling(Math.Max(1.0, viewportDip.Width) * dipScale));
        var heightPx = Math.Max(1, (int)Math.Ceiling(Math.Max(1.0, viewportDip.Height) * dipScale));

        var info = new SKImageInfo(widthPx, heightPx, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        if (surface is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                "Failed to create Skia surface for viewport PNG rendering.");
        }

        var canvas = surface.Canvas;
        var backdrop = SKColor.TryParse(backdropColorHex, out var parsed) ? parsed : new SKColor(0xE2, 0xE8, 0xF0);
        canvas.Clear(backdrop);

        var range = viewportIndex.GetVisiblePageRange(viewportDip.Top, viewportDip.Bottom, zoomFactor, overscanPages);
        if (!range.IsEmpty)
        {
            for (var pageIndex = range.FirstRenderPageIndex; pageIndex <= range.LastRenderPageIndex; pageIndex++)
            {
                if ((uint)pageIndex >= (uint)snapshot.Pages.Length)
                {
                    continue;
                }

                var page = snapshot.Pages[pageIndex];
                var pageRectDip = viewportIndex.GetPageRectDip(pageIndex, zoomFactor, surfaceWidthDip);

                canvas.Save();
                canvas.Translate(
                    (float)((pageRectDip.X - viewportDip.X) * dipScale),
                    (float)((pageRectDip.Y - viewportDip.Y) * dipScale));
                canvas.Scale((float)ptScale);

                var drawResult = _cache.DrawPage(canvas, snapshot, page, _renderOptions);
                canvas.Restore();

                if (drawResult.IsFailure)
                {
                    return Result.Fail<byte[]>(drawResult.Error);
                }
            }
        }

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return Result.Ok(encoded.ToArray());
    }
}
