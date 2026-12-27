using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Rendering;

/// <summary>
/// Deterministic cache key capturing every input that affects a rendered page's <see cref="SKPicture"/>.
/// </summary>
public sealed record PageRenderCacheKey(
    long DocumentRevision,
    int PageIndex,
    SizePt PageSizePt,
    RectPt ContentBoundsPt,
    string FontProfileFingerprint,
    string PageContentSignature,
    PageRenderOptions RenderOptions,
    string ResourceVersion)
{
    public static PageRenderCacheKey Create(
        LayoutSnapshot snapshot,
        PageLayout page,
        PageRenderOptions options,
        string resourceVersion = "")
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var fontFingerprint = BuildFontProfileFingerprint(snapshot.FontProfileVersions);
        var contentSignature = BuildPageContentSignature(page);

        return new PageRenderCacheKey(
            snapshot.Revision.Value,
            page.PageIndex,
            page.SizePt,
            page.ContentBoundsPt,
            fontFingerprint,
            contentSignature,
            options,
            resourceVersion ?? string.Empty);
    }

    private static string BuildFontProfileFingerprint(ImmutableDictionary<FontProfileId, string> versions)
    {
        if (versions.IsEmpty)
        {
            return string.Empty;
        }

        var ordered = versions
            .OrderBy(static kvp => kvp.Key.Value, StringComparer.Ordinal)
            .ToArray();

        var sb = new StringBuilder(ordered.Length * 32);
        for (var i = 0; i < ordered.Length; i++)
        {
            if (i > 0)
            {
                sb.Append('|');
            }

            sb.Append(ordered[i].Key.Value);
            sb.Append('=');
            sb.Append(ordered[i].Value);
        }

        return sb.ToString();
    }

    private static string BuildPageContentSignature(PageLayout page)
    {
        var sb = new StringBuilder(256);
        sb.Append("L:").Append(page.Lines.Length.ToString(CultureInfo.InvariantCulture))
            .Append("|I:").Append(page.Images.Length.ToString(CultureInfo.InvariantCulture))
            .Append("|F:").Append(page.Fragments.Length.ToString(CultureInfo.InvariantCulture))
            .Append("|A:").Append(page.Anchors.Length.ToString(CultureInfo.InvariantCulture));

        if (!page.Lines.IsEmpty)
        {
            AppendLineSummary(sb, page.Lines[0]);
            if (page.Lines.Length > 1)
            {
                AppendLineSummary(sb, page.Lines[^1]);
            }
        }

        for (var i = 0; i < page.Images.Length; i++)
        {
            var img = page.Images[i];
            sb.Append("|IMG:")
                .Append(img.AssetId.Value)
                .Append(':')
                .Append(img.BoundsPt.X.ToString("R", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(img.BoundsPt.Y.ToString("R", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(img.BoundsPt.Width.ToString("R", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(img.BoundsPt.Height.ToString("R", CultureInfo.InvariantCulture));
        }

        sb.Append("|FN:").Append(page.Furniture.Length.ToString(CultureInfo.InvariantCulture));
        for (var i = 0; i < page.Furniture.Length; i++)
        {
            var fn = page.Furniture[i];
            sb.Append('|')
                .Append(fn.Kind.ToString())
                .Append(':')
                .Append(fn.Text)
                .Append(':')
                .Append(fn.BoundsPt.X.ToString("R", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(fn.BoundsPt.Y.ToString("R", CultureInfo.InvariantCulture));
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static void AppendLineSummary(StringBuilder sb, LineLayout line)
    {
        var glyphCount = 0;
        for (var i = 0; i < line.GlyphRuns.Length; i++)
        {
            glyphCount += line.GlyphRuns[i].Glyphs.Length;
        }

        sb.Append("|LN:")
            .Append(line.LineIndex.ToString(CultureInfo.InvariantCulture))
            .Append(':')
            .Append(line.BoundsPt.X.ToString("R", CultureInfo.InvariantCulture))
            .Append(',')
            .Append(line.BoundsPt.Y.ToString("R", CultureInfo.InvariantCulture))
            .Append(',')
            .Append(line.BoundsPt.Width.ToString("R", CultureInfo.InvariantCulture))
            .Append(',')
            .Append(line.BoundsPt.Height.ToString("R", CultureInfo.InvariantCulture))
            .Append(":G=")
            .Append(glyphCount.ToString(CultureInfo.InvariantCulture));
    }
}

/// <summary>
/// Point-in-time metrics describing <see cref="SkiaPagePictureCache"/> occupancy and reuse.
/// </summary>
public sealed record PageCacheMetrics(
    int MaxCachedPages,
    int CachedPageCount,
    long HitCount,
    long MissCount,
    long EvictionCount);

/// <summary>
/// Bounded thread-safe LRU cache of resolution-independent <see cref="SKPicture"/> page recordings
/// expressed in typographic points (<c>pt</c>).
/// </summary>
public sealed class SkiaPagePictureCache : IDisposable
{
    private readonly SkiaDisplayListRenderer _renderer;
    private readonly int _maxCachedPages;
    private readonly Lock _gate = new();
    private readonly Dictionary<PageRenderCacheKey, LinkedListNode<CacheEntry>> _entries = new();
    private readonly LinkedList<CacheEntry> _lruList = new();
    private long _hitCount;
    private long _missCount;
    private long _evictionCount;
    private bool _disposed;

    public SkiaPagePictureCache(SkiaDisplayListRenderer renderer, int maxCachedPages = 12)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        if (maxCachedPages < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCachedPages), maxCachedPages, "Cache capacity must be at least 1 page.");
        }

        _renderer = renderer;
        _maxCachedPages = maxCachedPages;
    }

    public int MaxCachedPages => _maxCachedPages;

    public Result<Unit, Diagnostic> DrawPage(
        SKCanvas canvas,
        LayoutSnapshot snapshot,
        PageLayout page,
        PageRenderOptions? options = null,
        Func<AssetId, SKImage?>? imageResolver = null,
        string resourceVersion = "")
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        var opts = options ?? new PageRenderOptions();
        var key = PageRenderCacheKey.Create(snapshot, page, opts, resourceVersion);

        lock (_gate)
        {
            ThrowIfDisposed();

            var pictureResult = GetOrRecordPictureLocked(key, page, opts, imageResolver);
            if (pictureResult.IsFailure)
            {
                return Result.Fail<Unit>(pictureResult.Error);
            }

            canvas.DrawPicture(pictureResult.Value);
            return Result.Ok(Unit.Value);
        }
    }

    public Result<Unit, Diagnostic> PreparePage(
        LayoutSnapshot snapshot,
        PageLayout page,
        PageRenderOptions? options = null,
        Func<AssetId, SKImage?>? imageResolver = null,
        string resourceVersion = "")
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(page);

        var opts = options ?? new PageRenderOptions();
        var key = PageRenderCacheKey.Create(snapshot, page, opts, resourceVersion);

        lock (_gate)
        {
            ThrowIfDisposed();

            var pictureResult = GetOrRecordPictureLocked(key, page, opts, imageResolver);
            return pictureResult.IsFailure
                ? Result.Fail<Unit>(pictureResult.Error)
                : Result.Ok(Unit.Value);
        }
    }

    public PageCacheMetrics GetMetrics()
    {
        lock (_gate)
        {
            return new PageCacheMetrics(
                _maxCachedPages,
                _entries.Count,
                _hitCount,
                _missCount,
                _evictionCount);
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

    public int InvalidateRevision(DocumentRevision revision)
    {
        lock (_gate)
        {
            if (_entries.Count == 0)
            {
                return 0;
            }

            var removed = 0;
            var node = _lruList.First;
            while (node is not null)
            {
                var next = node.Next;
                if (node.Value.Key.DocumentRevision == revision.Value)
                {
                    _lruList.Remove(node);
                    _entries.Remove(node.Value.Key);
                    node.Value.Picture.Dispose();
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
            ClearLocked();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            ClearLocked();
            _disposed = true;
        }
    }

    private Result<SKPicture, Diagnostic> GetOrRecordPictureLocked(
        PageRenderCacheKey key,
        PageLayout page,
        PageRenderOptions options,
        Func<AssetId, SKImage?>? imageResolver)
    {
        if (_entries.TryGetValue(key, out var existing))
        {
            _lruList.Remove(existing);
            _lruList.AddFirst(existing);
            _hitCount++;
            return Result.Ok(existing.Value.Picture);
        }

        _missCount++;

        var widthPt = (float)Math.Max(1.0, page.SizePt.Width);
        var heightPt = (float)Math.Max(1.0, page.SizePt.Height);
        var cullRect = SKRect.Create(0f, 0f, widthPt, heightPt);

        using var recorder = new SKPictureRecorder();
        var recordCanvas = recorder.BeginRecording(cullRect);
        var drawResult = _renderer.DrawPage(recordCanvas, page, options, imageResolver);
        if (drawResult.IsFailure)
        {
            return Result.Fail<SKPicture>(drawResult.Error);
        }

        var picture = recorder.EndRecording();
        if (picture is null)
        {
            return Result.Fail<SKPicture>(
                DiagnosticCodes.FontShapingFailed,
                $"Failed to record Skia picture for page {page.PageIndex}.");
        }

        var entry = new CacheEntry(key, picture);
        var node = _lruList.AddFirst(entry);
        _entries[key] = node;

        while (_entries.Count > _maxCachedPages && _lruList.Last is { } tail)
        {
            _lruList.RemoveLast();
            _entries.Remove(tail.Value.Key);
            tail.Value.Picture.Dispose();
            _evictionCount++;
        }

        return Result.Ok(picture);
    }

    private void ClearLocked()
    {
        for (var node = _lruList.First; node is not null; node = node.Next)
        {
            node.Value.Picture.Dispose();
        }

        _lruList.Clear();
        _entries.Clear();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed record CacheEntry(PageRenderCacheKey Key, SKPicture Picture);
}
