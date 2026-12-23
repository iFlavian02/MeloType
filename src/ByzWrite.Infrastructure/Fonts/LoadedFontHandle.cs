using System.Runtime.InteropServices;
using System.Text;
using ByzWrite.Core.Fonts;
using ByzWrite.Layout.Contracts;
using HarfBuzzSharp;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Owns a synchronized pair of <see cref="SKTypeface"/> and <see cref="HarfBuzzSharp.Font"/>
/// backed by the exact same font binary bytes.
/// </summary>
public sealed class LoadedFontHandle : IDisposable
{
    private GCHandle _pinnedBytes;
    private readonly Blob _blob;
    private bool _disposed;

    public LoadedFontHandle(
        FontIdentity identity,
        byte[] fontBytes,
        int ttcIndex,
        SKTypeface skTypeface,
        CmapMode cmapMode,
        double scaleFactor)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(fontBytes);
        ArgumentNullException.ThrowIfNull(skTypeface);
        ArgumentOutOfRangeException.ThrowIfNegative(ttcIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scaleFactor);

        Identity = identity;
        TtcIndex = ttcIndex;
        SkTypeface = skTypeface;
        CmapMode = cmapMode;
        ScaleFactor = scaleFactor;
        CacheKey = $"{identity.Sha256Hex}:{ttcIndex}";

        _pinnedBytes = GCHandle.Alloc(fontBytes, GCHandleType.Pinned);
        try
        {
            _blob = new Blob(
                _pinnedBytes.AddrOfPinnedObject(),
                fontBytes.Length,
                MemoryMode.ReadOnly,
                () =>
                {
                    if (_pinnedBytes.IsAllocated)
                    {
                        _pinnedBytes.Free();
                    }
                });
            HbFace = new Face(_blob, ttcIndex);
            HbFont = new Font(HbFace);
            HbFont.SetScale(identity.UnitsPerEm, identity.UnitsPerEm);
        }
        catch
        {
            if (_pinnedBytes.IsAllocated)
            {
                _pinnedBytes.Free();
            }

            throw;
        }
    }

    public FontIdentity Identity { get; }

    public int TtcIndex { get; }

    public SKTypeface SkTypeface { get; }

    public Face HbFace { get; }

    public Font HbFont { get; }

    public CmapMode CmapMode { get; }

    public double ScaleFactor { get; }

    public string CacheKey { get; }

    public System.Threading.Lock SyncLock { get; } = new();

    public bool IsDisposed => Volatile.Read(ref _disposed);

    public bool TryResolveNotationGlyphId(GlyphRef glyphRef, out uint glyphId)
    {
        ArgumentNullException.ThrowIfNull(glyphRef);

        if (glyphRef.GlyphId.HasValue)
        {
            lock (SyncLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                glyphId = (uint)glyphRef.GlyphId.Value;
                return glyphId != 0;
            }
        }

        if (glyphRef.CharCode.HasValue)
        {
            var cp = (uint)glyphRef.CharCode.Value;
            lock (SyncLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (HbFont.TryGetGlyph(cp, out glyphId) && glyphId != 0)
                {
                    return true;
                }

                // Windows Symbol cmap (platformID=3, platEncID=0) maps 0x00..0xFF under 0xF000..0xF0FF.
                if ((CmapMode == CmapMode.SymbolPua || cp <= 0xFF)
                    && HbFont.TryGetGlyph(0xF000u + cp, out glyphId)
                    && glyphId != 0)
                {
                    return true;
                }
            }
        }

        lock (SyncLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        glyphId = 0;
        return false;
    }

    public bool CoversUnicodeSample(string sample)
    {
        ArgumentNullException.ThrowIfNull(sample);

        lock (SyncLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            foreach (var rune in sample.EnumerateRunes())
            {
                if (!HbFont.TryGetGlyph((uint)rune.Value, out var gid) || gid == 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void Dispose()
    {
        lock (SyncLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            HbFont.Dispose();
            HbFace.Dispose();
            _blob.Dispose();
            SkTypeface.Dispose();
        }
    }
}
