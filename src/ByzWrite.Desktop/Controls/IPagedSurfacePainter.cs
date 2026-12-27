using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using SkiaSharp;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Immutable snapshot of bounded page picture cache metrics exposed to desktop surfaces and tests.
/// </summary>
public sealed record PagedSurfaceCacheMetrics(
    int MaxCachedPages,
    int CachedPageCount,
    long HitCount,
    long MissCount,
    long EvictionCount);

/// <summary>
/// Abstraction decoupling <see cref="PagedDocumentSurfaceControl"/> from concrete Skia infrastructure rendering.
/// </summary>
public interface IPagedSurfacePainter
{
    PagedSurfaceCacheMetrics GetCacheMetrics();

    void SetPackageAssets(ImmutableArray<ProjectAssetPayload> assets);

    void PaintPage(SKCanvas canvas, LayoutSnapshot snapshot, PageLayout page);

    void PreparePage(LayoutSnapshot snapshot, PageLayout page);

    Result<byte[], Diagnostic> RenderPageToPng(
        LayoutSnapshot snapshot,
        PageLayout page,
        double dpi = 144.0);

    Result<byte[], Diagnostic> RenderViewportToPng(
        LayoutSnapshot snapshot,
        PageViewportIndex viewportIndex,
        ViewportRectDip viewportDip,
        double surfaceWidthDip,
        double zoomFactor = 1.0,
        double dpi = 96.0,
        int overscanPages = 1,
        string backdropColorHex = "#E2E8F0");
}
