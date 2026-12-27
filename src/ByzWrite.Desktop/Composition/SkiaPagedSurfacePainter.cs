using System.Collections.Immutable;
using System.Text;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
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
/// to the DI-managed <see cref="SkiaPagePictureCache"/> with bounded package image decoding.
/// </summary>
public sealed class SkiaPagedSurfacePainter : IPagedSurfacePainter, IDisposable
{
    private const int MaxDecodedImages = 64;

    private static readonly PageRenderOptions DefaultPageRenderOptions = new(
        ClearBackground: true,
        BackgroundColorHex: "#FFFFFF",
        DrawPageBorder: true,
        PageBorderColorHex: "#CBD5E1",
        PageBorderThicknessPt: 0.75);

    private readonly SkiaPagePictureCache _cache;
    private readonly PageRenderOptions _renderOptions;
    private readonly Lock _assetsGate = new();
    private readonly Dictionary<AssetId, ProjectAssetPayload> _assetPayloads = new();
    private readonly Dictionary<AssetId, LinkedListNode<DecodedImageEntry>> _decodedImages = new();
    private readonly LinkedList<DecodedImageEntry> _imageLru = new();
    private string _assetResourceVersion = string.Empty;
    private bool _disposed;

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

    public void SetPackageAssets(ImmutableArray<ProjectAssetPayload> assets)
    {
        lock (_assetsGate)
        {
            if (_disposed)
            {
                return;
            }

            var incoming = new Dictionary<AssetId, ProjectAssetPayload>();
            if (!assets.IsDefaultOrEmpty)
            {
                foreach (var payload in assets)
                {
                    if (payload.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    {
                        incoming[payload.AssetId] = payload;
                    }
                }
            }

            // Dispose decoded images that were removed or whose SHA-256 changed.
            var node = _imageLru.First;
            while (node is not null)
            {
                var next = node.Next;
                if (!incoming.TryGetValue(node.Value.AssetId, out var updated) ||
                    !string.Equals(updated.Sha256, node.Value.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    _imageLru.Remove(node);
                    _decodedImages.Remove(node.Value.AssetId);
                    node.Value.Image.Dispose();
                }

                node = next;
            }

            _assetPayloads.Clear();
            foreach (var kvp in incoming)
            {
                _assetPayloads[kvp.Key] = kvp.Value;
            }

            _assetResourceVersion = BuildAssetResourceVersion(incoming);
        }
    }

    public void PaintPage(SKCanvas canvas, LayoutSnapshot snapshot, PageLayout page)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        var resourceVersion = GetAssetResourceVersion();
        _ = _cache.DrawPage(canvas, snapshot, page, _renderOptions, ResolveAssetImage, resourceVersion);
    }

    public void PreparePage(LayoutSnapshot snapshot, PageLayout page)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        var resourceVersion = GetAssetResourceVersion();
        _ = _cache.PreparePage(snapshot, page, _renderOptions, ResolveAssetImage, resourceVersion);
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

        var resourceVersion = GetAssetResourceVersion();
        var drawResult = _cache.DrawPage(canvas, snapshot, page, _renderOptions, ResolveAssetImage, resourceVersion);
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

        var resourceVersion = GetAssetResourceVersion();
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

                var drawResult = _cache.DrawPage(canvas, snapshot, page, _renderOptions, ResolveAssetImage, resourceVersion);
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

    public void Dispose()
    {
        lock (_assetsGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            for (var node = _imageLru.First; node is not null; node = node.Next)
            {
                node.Value.Image.Dispose();
            }

            _imageLru.Clear();
            _decodedImages.Clear();
            _assetPayloads.Clear();
            _assetResourceVersion = string.Empty;
        }
    }

    private string GetAssetResourceVersion()
    {
        lock (_assetsGate)
        {
            return _assetResourceVersion;
        }
    }

    private SKImage? ResolveAssetImage(AssetId assetId)
    {
        lock (_assetsGate)
        {
            if (_disposed || !_assetPayloads.TryGetValue(assetId, out var payload))
            {
                return null;
            }

            if (_decodedImages.TryGetValue(assetId, out var existing) &&
                string.Equals(existing.Value.Sha256, payload.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                _imageLru.Remove(existing);
                _imageLru.AddFirst(existing);
                return existing.Value.Image;
            }

            using var data = SKData.CreateCopy(payload.Content.AsSpan());
            var image = SKImage.FromEncodedData(data);
            if (image is null)
            {
                return null;
            }

            if (existing is not null)
            {
                _imageLru.Remove(existing);
                _decodedImages.Remove(assetId);
                existing.Value.Image.Dispose();
            }

            var entry = new DecodedImageEntry(assetId, payload.Sha256, image);
            var node = _imageLru.AddFirst(entry);
            _decodedImages[assetId] = node;

            while (_decodedImages.Count > MaxDecodedImages && _imageLru.Last is { } tail)
            {
                _imageLru.RemoveLast();
                _decodedImages.Remove(tail.Value.AssetId);
                tail.Value.Image.Dispose();
            }

            return image;
        }
    }

    private static string BuildAssetResourceVersion(Dictionary<AssetId, ProjectAssetPayload> assets)
    {
        if (assets.Count == 0)
        {
            return string.Empty;
        }

        var ordered = assets.Values
            .OrderBy(static a => a.AssetId.Value, StringComparer.Ordinal)
            .ToArray();
        var sb = new StringBuilder(ordered.Length * 40);
        for (var i = 0; i < ordered.Length; i++)
        {
            if (i > 0)
            {
                sb.Append('|');
            }

            sb.Append(ordered[i].AssetId.Value).Append('=').Append(ordered[i].Sha256);
        }

        return sb.ToString();
    }

    private sealed record DecodedImageEntry(AssetId AssetId, string Sha256, SKImage Image);
}
