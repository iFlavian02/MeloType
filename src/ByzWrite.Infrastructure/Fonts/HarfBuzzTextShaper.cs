using System.Collections.Immutable;
using System.Globalization;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using HarfBuzzSharp;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// HarfBuzz-backed implementation of <see cref="ITextShaper"/> with grapheme-cluster mapping
/// and a bounded LRU shaping cache. Uses <see cref="ILoadedFontProvider"/> so shaping and
/// rendering share the exact same effective font binary.
/// </summary>
public sealed class HarfBuzzTextShaper : ITextShaper
{
    private readonly ILoadedFontProvider _fontProvider;
    private readonly TextShaperOptions _options;
    private readonly Dictionary<ShapingCacheKey, LinkedListNode<CacheEntry>> _cacheMap = [];
    private readonly LinkedList<CacheEntry> _lruList = new();
    private readonly System.Threading.Lock _cacheLock = new();
    private long _hits;
    private long _misses;
    private long _evictions;

    public HarfBuzzTextShaper(
        ILoadedFontProvider fontProvider,
        TextShaperOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(fontProvider);

        _fontProvider = fontProvider;
        _options = options ?? new TextShaperOptions();
    }

    public Result<ShapedTextResult, Diagnostic> Shape(
        string text,
        ResolvedFontRef font,
        string? language = null)
    {
        if (text is null)
        {
            return Result.Fail<ShapedTextResult>(
                DiagnosticCodes.FontShapingFailed,
                "Text to shape cannot be null.");
        }

        if (font is null)
        {
            return Result.Fail<ShapedTextResult>(
                DiagnosticCodes.FontShapingFailed,
                "ResolvedFontRef cannot be null.");
        }

        if (!double.IsFinite(font.FontSizePt) || font.FontSizePt <= 0.0)
        {
            return Result.Fail<ShapedTextResult>(
                DiagnosticCodes.FontShapingFailed,
                $"FontSizePt '{font.FontSizePt}' must be a finite positive number.");
        }

        var handleResult = _fontProvider.ResolveLoadedFont(font);
        if (handleResult.IsFailure)
        {
            return Result.Fail<ShapedTextResult>(handleResult.Error);
        }

        var handle = handleResult.Value;

        if (text.Length == 0)
        {
            return Result.Ok(new ShapedTextResult(
                ImmutableArray<ShapedGlyph>.Empty,
                ImmutableArray<int>.Empty,
                0.0,
                new RectPt(0.0, 0.0, 0.0, 0.0)));
        }

        var normalizedLanguage = string.IsNullOrWhiteSpace(language) ? string.Empty : language.Trim();
        var cacheKey = new ShapingCacheKey(
            text,
            handle.CacheKey,
            font.FontSizePt,
            font.IsBold,
            font.IsItalic,
            normalizedLanguage);

        if (_options.MaxCacheEntries > 0 && TryGetCached(cacheKey, out var cached))
        {
            return Result.Ok(cached);
        }

        var shaped = ShapeUncached(text, font.FontSizePt, normalizedLanguage, handle);

        if (_options.MaxCacheEntries > 0)
        {
            InsertIntoCache(cacheKey, shaped);
        }

        return Result.Ok(shaped);
    }

    public ShapingCacheStatistics GetCacheStatistics()
    {
        lock (_cacheLock)
        {
            return new ShapingCacheStatistics(
                Count: _cacheMap.Count,
                Capacity: _options.MaxCacheEntries,
                Hits: _hits,
                Misses: _misses,
                Evictions: _evictions);
        }
    }

    public void ClearCache()
    {
        lock (_cacheLock)
        {
            _cacheMap.Clear();
            _lruList.Clear();
        }
    }

    private bool TryGetCached(ShapingCacheKey key, out ShapedTextResult result)
    {
        lock (_cacheLock)
        {
            if (_cacheMap.TryGetValue(key, out var node))
            {
                _lruList.Remove(node);
                _lruList.AddFirst(node);
                _hits++;
                result = node.Value.Result;
                return true;
            }

            _misses++;
            result = null!;
            return false;
        }
    }

    private void InsertIntoCache(ShapingCacheKey key, ShapedTextResult result)
    {
        lock (_cacheLock)
        {
            if (_cacheMap.TryGetValue(key, out var existing))
            {
                existing.Value = new CacheEntry(key, result);
                _lruList.Remove(existing);
                _lruList.AddFirst(existing);
                return;
            }

            while (_cacheMap.Count >= _options.MaxCacheEntries)
            {
                var oldest = _lruList.Last;
                if (oldest is null)
                {
                    break;
                }

                _lruList.RemoveLast();
                _cacheMap.Remove(oldest.Value.Key);
                _evictions++;
            }

            var node = new LinkedListNode<CacheEntry>(new CacheEntry(key, result));
            _lruList.AddFirst(node);
            _cacheMap[key] = node;
        }
    }

    private static ShapedTextResult ShapeUncached(
        string text,
        double fontSizePt,
        string normalizedLanguage,
        LoadedFontHandle handle)
    {
        var (utf16ToGrapheme, graphemeCount) = BuildGraphemeMap(text);

        GlyphInfo[] infos;
        GlyphPosition[] positions;

        lock (handle.SyncLock)
        {
            ObjectDisposedException.ThrowIf(handle.IsDisposed, handle);
            using var buffer = new HarfBuzzSharp.Buffer();
            buffer.AddUtf16(text);
            buffer.ClusterLevel = ClusterLevel.MonotoneGraphemes;
            if (normalizedLanguage.Length > 0)
            {
                buffer.Language = new Language(normalizedLanguage);
            }

            buffer.GuessSegmentProperties();
            if (buffer.Direction == Direction.Invalid)
            {
                buffer.Direction = Direction.LeftToRight;
            }

            handle.HbFont.Shape(buffer);
            infos = buffer.GlyphInfos;
            positions = buffer.GlyphPositions;
        }

        var scale = (fontSizePt * handle.ScaleFactor) / handle.Identity.UnitsPerEm;
        var glyphsBuilder = ImmutableArray.CreateBuilder<ShapedGlyph>(infos.Length);
        var graphemeToFirstGlyph = new int[graphemeCount];
        Array.Fill(graphemeToFirstGlyph, -1);

        var penX = 0.0;
        var penY = 0.0;
        var hasInk = false;
        var runBounds = default(RectPt);

        lock (handle.SyncLock)
        {
            ObjectDisposedException.ThrowIf(handle.IsDisposed, handle);
            for (var i = 0; i < infos.Length; i++)
            {
                var glyphId = infos[i].Codepoint;
                var clusterUtf16 = Math.Clamp((int)infos[i].Cluster, 0, text.Length - 1);
                var graphemeIndex = utf16ToGrapheme[clusterUtf16];

                if (graphemeToFirstGlyph[graphemeIndex] < 0)
                {
                    graphemeToFirstGlyph[graphemeIndex] = i;
                }

                var advX = positions[i].XAdvance * scale;
                var offX = positions[i].XOffset * scale;
                var offY = -positions[i].YOffset * scale;

                var gx = penX + offX;
                var gy = penY + offY;

                RectPt glyphBounds;
                if (handle.HbFont.TryGetGlyphExtents(glyphId, out var ext) &&
                    (ext.Width != 0 || ext.Height != 0))
                {
                    var x1 = gx + ext.XBearing * scale;
                    var x2 = gx + (ext.XBearing + ext.Width) * scale;
                    var y1 = gy - ext.YBearing * scale;
                    var y2 = gy - (ext.YBearing + ext.Height) * scale;

                    var left = Math.Min(x1, x2);
                    var top = Math.Min(y1, y2);
                    var width = Math.Abs(x2 - x1);
                    var height = Math.Abs(y2 - y1);
                    glyphBounds = new RectPt(left, top, width, height);

                    runBounds = hasInk ? UnionRect(runBounds, glyphBounds) : glyphBounds;
                    hasInk = true;
                }
                else
                {
                    glyphBounds = new RectPt(gx, gy, 0.0, 0.0);
                }

                glyphsBuilder.Add(new ShapedGlyph(
                    GlyphId: glyphId,
                    GraphemeClusterIndex: graphemeIndex,
                    AdvanceXPt: advX,
                    OffsetXPt: offX,
                    OffsetYPt: offY,
                    BoundsPt: glyphBounds));

                penX += advX;
                penY -= positions[i].YAdvance * scale;
            }
        }

        FillMissingGraphemeMappings(graphemeToFirstGlyph);

        if (!hasInk)
        {
            var ascenderPt = handle.Identity.AscenderUnits * scale;
            var descenderAbsPt = Math.Abs(handle.Identity.DescenderUnits) * scale;
            runBounds = new RectPt(0.0, -ascenderPt, Math.Max(0.0, penX), ascenderPt + descenderAbsPt);
        }

        return new ShapedTextResult(
            glyphsBuilder.MoveToImmutable(),
            [.. graphemeToFirstGlyph],
            penX,
            runBounds);
    }

    private static (int[] Utf16ToGrapheme, int GraphemeCount) BuildGraphemeMap(string text)
    {
        var map = new int[text.Length];
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        var graphemeIndex = 0;

        while (enumerator.MoveNext())
        {
            var start = enumerator.ElementIndex;
            var elementLen = enumerator.GetTextElement().Length;
            var end = Math.Min(start + elementLen, text.Length);

            for (var i = start; i < end; i++)
            {
                map[i] = graphemeIndex;
            }

            graphemeIndex++;
        }

        return (map, graphemeIndex);
    }

    private static void FillMissingGraphemeMappings(int[] graphemeToFirstGlyph)
    {
        if (graphemeToFirstGlyph.Length == 0)
        {
            return;
        }

        var lastValid = -1;
        for (var i = 0; i < graphemeToFirstGlyph.Length; i++)
        {
            if (graphemeToFirstGlyph[i] >= 0)
            {
                lastValid = graphemeToFirstGlyph[i];
            }
            else if (lastValid >= 0)
            {
                graphemeToFirstGlyph[i] = lastValid;
            }
        }

        var nextValid = 0;
        for (var i = graphemeToFirstGlyph.Length - 1; i >= 0; i--)
        {
            if (graphemeToFirstGlyph[i] >= 0)
            {
                nextValid = graphemeToFirstGlyph[i];
            }
            else
            {
                graphemeToFirstGlyph[i] = nextValid;
            }
        }
    }

    private static RectPt UnionRect(RectPt a, RectPt b)
    {
        var left = Math.Min(a.Left, b.Left);
        var top = Math.Min(a.Top, b.Top);
        var right = Math.Max(a.Right, b.Right);
        var bottom = Math.Max(a.Bottom, b.Bottom);
        return new RectPt(left, top, right - left, bottom - top);
    }

    private readonly record struct ShapingCacheKey(
        string Text,
        string EffectiveFontKey,
        double FontSizePt,
        bool IsBold,
        bool IsItalic,
        string Language);

    private sealed record CacheEntry(ShapingCacheKey Key, ShapedTextResult Result);
}
