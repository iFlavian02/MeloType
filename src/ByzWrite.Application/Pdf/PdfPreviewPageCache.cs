using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Pdf;

/// <summary>
/// Immutable cache key for a rasterized PDF preview page.
/// Includes file length and last-write timestamp so replaced files are not served stale.
/// </summary>
public sealed record PdfPageCacheKey(
    string NormalizedFilePath,
    long FileLength,
    long FileLastWriteUtcTicks,
    int PageIndex,
    int Dpi,
    int RotationDegrees);

/// <summary>
/// Point-in-time metrics describing <see cref="PdfPreviewPageCache"/> occupancy and reuse.
/// </summary>
public sealed record PdfPageCacheMetrics(
    int MaxCachedPages,
    long MaxTotalBytes,
    int CachedPageCount,
    long CachedBytes,
    long HitCount,
    long MissCount,
    long EvictionCount,
    long RenderCount);

/// <summary>
/// Thread-safe bounded lazy LRU cache of rasterized PDF preview pages backed by <see cref="IPdfRasterizer"/>.
/// Renders only explicitly requested pages and never caches failures or canceled work.
/// </summary>
public sealed class PdfPreviewPageCache
{
    public const int DefaultMaxCachedPages = 12;
    public const long DefaultMaxTotalBytes = 64L * 1024 * 1024;

    private readonly IPdfRasterizer _rasterizer;
    private readonly int _maxCachedPages;
    private readonly long _maxTotalBytes;
    private readonly Lock _gate = new();
    private readonly Dictionary<PdfPageCacheKey, LinkedListNode<CacheEntry>> _entries = new();
    private readonly LinkedList<CacheEntry> _lruList = new();
    private long _cachedBytes;
    private long _hitCount;
    private long _missCount;
    private long _evictionCount;
    private long _renderCount;

    public PdfPreviewPageCache(
        IPdfRasterizer rasterizer,
        int maxCachedPages = DefaultMaxCachedPages,
        long maxTotalBytes = DefaultMaxTotalBytes)
    {
        ArgumentNullException.ThrowIfNull(rasterizer);
        if (maxCachedPages < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCachedPages), maxCachedPages, "Cache capacity must be at least 1 page.");
        }

        if (maxTotalBytes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTotalBytes), maxTotalBytes, "Cache byte budget must be at least 1 byte.");
        }

        _rasterizer = rasterizer;
        _maxCachedPages = maxCachedPages;
        _maxTotalBytes = maxTotalBytes;
    }

    public int MaxCachedPages => _maxCachedPages;

    public long MaxTotalBytes => _maxTotalBytes;

    public async Task<Result<RasterizedPageResult, Diagnostic>> GetOrRenderPageAsync(
        string pdfFilePath,
        int pageIndex,
        int dpi = 150,
        int rotationDegrees = 0,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfFilePath);
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedRotation = NormalizeRotation(rotationDegrees);
        var key = BuildCacheKey(pdfFilePath, pageIndex, dpi, normalizedRotation);

        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var existing))
            {
                _lruList.Remove(existing);
                _lruList.AddFirst(existing);
                _hitCount++;
                return Result.Ok(existing.Value.Result);
            }

            _missCount++;
            _renderCount++;
        }

        var renderResult = await _rasterizer
            .RasterizePageAsync(pdfFilePath, pageIndex, dpi, normalizedRotation, password, cancellationToken)
            .ConfigureAwait(false);

        if (renderResult.IsFailure)
        {
            return renderResult;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var pageResult = renderResult.Value;
        var entryBytes = pageResult.PngBytes.Length;

        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var raced))
            {
                _lruList.Remove(raced);
                _lruList.AddFirst(raced);
                return Result.Ok(raced.Value.Result);
            }

            var node = _lruList.AddFirst(new CacheEntry(key, pageResult, entryBytes));
            _entries[key] = node;
            _cachedBytes += entryBytes;

            while ((_entries.Count > _maxCachedPages || (_cachedBytes > _maxTotalBytes && _entries.Count > 1)) &&
                   _lruList.Last is { } tail)
            {
                _lruList.RemoveLast();
                _entries.Remove(tail.Value.Key);
                _cachedBytes -= tail.Value.ByteSize;
                _evictionCount++;
            }
        }

        return renderResult;
    }

    public PdfPageCacheMetrics GetMetrics()
    {
        lock (_gate)
        {
            return new PdfPageCacheMetrics(
                _maxCachedPages,
                _maxTotalBytes,
                _entries.Count,
                _cachedBytes,
                _hitCount,
                _missCount,
                _evictionCount,
                _renderCount);
        }
    }

    public ImmutableArray<int> GetCachedPageIndices()
    {
        lock (_gate)
        {
            if (_lruList.Count == 0)
            {
                return ImmutableArray<int>.Empty;
            }

            var builder = ImmutableArray.CreateBuilder<int>(_lruList.Count);
            for (var node = _lruList.First; node is not null; node = node.Next)
            {
                builder.Add(node.Value.Key.PageIndex);
            }

            return builder.MoveToImmutable();
        }
    }

    public int InvalidateDocument(string pdfFilePath)
    {
        if (string.IsNullOrWhiteSpace(pdfFilePath))
        {
            return 0;
        }

        var normalizedPath = NormalizePath(pdfFilePath);
        lock (_gate)
        {
            if (_lruList.Count == 0)
            {
                return 0;
            }

            var removed = 0;
            var node = _lruList.First;
            while (node is not null)
            {
                var next = node.Next;
                if (string.Equals(node.Value.Key.NormalizedFilePath, normalizedPath, GetPathComparison()))
                {
                    _lruList.Remove(node);
                    _entries.Remove(node.Value.Key);
                    _cachedBytes -= node.Value.ByteSize;
                    removed++;
                }

                node = next;
            }

            return removed;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _lruList.Clear();
            _entries.Clear();
            _cachedBytes = 0;
        }
    }

    private static PdfPageCacheKey BuildCacheKey(string pdfFilePath, int pageIndex, int dpi, int rotationDegrees)
    {
        var normalizedPath = NormalizePath(pdfFilePath);
        long length = 0;
        long lastWriteUtcTicks = 0;

        try
        {
            if (File.Exists(pdfFilePath))
            {
                var info = new FileInfo(pdfFilePath);
                length = info.Length;
                lastWriteUtcTicks = info.LastWriteTimeUtc.Ticks;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            length = 0;
            lastWriteUtcTicks = 0;
        }

        return new PdfPageCacheKey(normalizedPath, length, lastWriteUtcTicks, pageIndex, dpi, rotationDegrees);
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path;
        }
    }

    private static StringComparison GetPathComparison()
        => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static int NormalizeRotation(int rotationDegrees)
    {
        if (rotationDegrees % 90 != 0)
        {
            return rotationDegrees;
        }

        var normalized = ((rotationDegrees % 360) + 360) % 360;
        return normalized;
    }

    private sealed record CacheEntry(PdfPageCacheKey Key, RasterizedPageResult Result, long ByteSize);
}
