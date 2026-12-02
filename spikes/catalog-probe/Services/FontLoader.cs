using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using ByzWrite.Spikes.CatalogProbe.Models;
using HarfBuzzSharp;
using SkiaSharp;

namespace ByzWrite.Spikes.CatalogProbe.Services;

public sealed class LoadedFont : IDisposable
{
    private readonly GCHandle _pinnedBytes;
    private readonly Blob _blob;

    public string FontId { get; }
    public string FilePath { get; }
    public string FamilyName { get; }
    public int UnitsPerEm { get; }
    public float ScaleFactor { get; }
    public CmapMode CmapMode { get; }
    public string ActualSha256 { get; }
    public SKTypeface SkTypeface { get; }
    public Face HbFace { get; }
    public Font HbFont { get; }

    public LoadedFont(
        string fontId,
        string filePath,
        string familyName,
        int unitsPerEm,
        float scaleFactor,
        CmapMode cmapMode,
        byte[] fontBytes)
    {
        FontId = fontId;
        FilePath = filePath;
        FamilyName = familyName;
        UnitsPerEm = unitsPerEm;
        ScaleFactor = scaleFactor;
        CmapMode = cmapMode;
        ActualSha256 = Convert.ToHexStringLower(SHA256.HashData(fontBytes));

        using var skData = SKData.CreateCopy(fontBytes);
        SkTypeface = SKTypeface.FromData(skData)
            ?? throw new InvalidOperationException($"SkiaSharp failed to load font '{filePath}'.");

        _pinnedBytes = GCHandle.Alloc(fontBytes, GCHandleType.Pinned);
        _blob = new Blob(_pinnedBytes.AddrOfPinnedObject(), fontBytes.Length, MemoryMode.ReadOnly, () =>
        {
            if (_pinnedBytes.IsAllocated)
            {
                _pinnedBytes.Free();
            }
        });
        HbFace = new Face(_blob, 0);
        HbFont = new Font(HbFace);
        HbFont.SetScale(unitsPerEm, unitsPerEm);
    }

    public float GetScale(float fontSizePt) => (fontSizePt * ScaleFactor) / UnitsPerEm;

    public float GetHorizontalAdvancePt(uint glyphId, float fontSizePt)
    {
        int advUnits = HbFont.GetHorizontalGlyphAdvance(glyphId);
        return advUnits * GetScale(fontSizePt);
    }

    public void Dispose()
    {
        HbFont.Dispose();
        HbFace.Dispose();
        _blob.Dispose();
        SkTypeface.Dispose();
    }
}

public sealed class FontLoader : IDisposable
{
    public const string TextFontId = "system_unicode_text";

    private readonly Dictionary<string, LoadedFont> _fonts;
    public LoadedFont TextFont { get; }

    private FontLoader(Dictionary<string, LoadedFont> fonts, LoadedFont textFont)
    {
        _fonts = fonts;
        TextFont = textFont;
    }

    public static FontLoader Load(NotationFontProfile profile, string repoRoot)
    {
        string fontsDir = Path.Combine(repoRoot, "Assets", "fonts");
        if (!Directory.Exists(fontsDir))
        {
            throw new DirectoryNotFoundException($"Assets/fonts directory not found at '{fontsDir}'.");
        }

        var loaded = new Dictionary<string, LoadedFont>(StringComparer.Ordinal);
        try
        {
            foreach (SubFontDescriptor sf in profile.SubFonts)
            {
                string path = Path.Combine(fontsDir, sf.FileName);
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Sub-font file missing: '{path}'.");
                }

                byte[] bytes = File.ReadAllBytes(path);
                loaded[sf.SubFontId] = new LoadedFont(
                    sf.SubFontId,
                    path,
                    sf.FamilyName,
                    sf.UnitsPerEm,
                    sf.ScaleFactor,
                    sf.CmapMode,
                    bytes);
            }

            LoadedFont textFont = LoadUnicodeTextFont();
            loaded[TextFontId] = textFont;
            return new FontLoader(loaded, textFont);
        }
        catch
        {
            foreach (LoadedFont font in loaded.Values)
            {
                font.Dispose();
            }
            throw;
        }
    }

    public LoadedFont GetFont(string subFontId)
    {
        if (_fonts.TryGetValue(subFontId, out LoadedFont? font))
        {
            return font;
        }
        throw new KeyNotFoundException($"SubFont '{subFontId}' is not loaded.");
    }

    public bool TryResolveGlyphId(string subFontId, int charCode, out uint glyphId)
    {
        LoadedFont font = GetFont(subFontId);
        uint cp = (uint)charCode;
        if (font.HbFont.TryGetGlyph(cp, out glyphId) && glyphId != 0)
        {
            return true;
        }

        if ((font.CmapMode == CmapMode.SymbolPua || cp <= 0xFF)
            && font.HbFont.TryGetGlyph(0xF000u + cp, out glyphId)
            && glyphId != 0)
        {
            return true;
        }

        glyphId = 0;
        return false;
    }

    public uint ResolveGlyphId(string subFontId, GlyphRef glyphRef)
    {
        if (glyphRef.GlyphId.HasValue)
        {
            return (uint)glyphRef.GlyphId.Value;
        }

        if (glyphRef.CharCode.HasValue && TryResolveGlyphId(subFontId, glyphRef.CharCode.Value, out uint gid))
        {
            return gid;
        }

        throw new InvalidOperationException(
            $"Glyph resolution failed in '{subFontId}' for charCode={glyphRef.CharCode}.");
    }

    private static LoadedFont LoadUnicodeTextFont()
    {
        string[] candidates = OperatingSystem.IsWindows()
            ? new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "times.ttf"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "pala.ttf"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"),
            }
            : OperatingSystem.IsMacOS()
            ? new[]
            {
                "/System/Library/Fonts/Supplemental/Times New Roman.ttf",
                "/System/Library/Fonts/Supplemental/Palatino.ttc",
                "/System/Library/Fonts/Supplemental/Arial.ttf",
                "/Library/Fonts/Arial.ttf",
            }
            : new[]
            {
                "/usr/share/fonts/truetype/noto/NotoSerif-Regular.ttf",
                "/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSerif-Regular.ttf",
            };

        const string requiredChars = "ăâîșțĂÂÎȘȚἼσονὈλίγονΚλάσμαΦθορὰΜαρτυρία";

        foreach (string candidatePath in candidates)
        {
            if (!File.Exists(candidatePath))
            {
                continue;
            }

            byte[] bytes = File.ReadAllBytes(candidatePath);
            using var skData = SKData.CreateCopy(bytes);
            using SKTypeface? tf = SKTypeface.FromData(skData);
            if (tf is null)
            {
                continue;
            }

            var font = new LoadedFont(
                TextFontId,
                candidatePath,
                tf.FamilyName,
                tf.UnitsPerEm > 0 ? tf.UnitsPerEm : 2048,
                1.0f,
                CmapMode.Unicode,
                bytes);

            bool coversAll = true;
            foreach (Rune rune in requiredChars.EnumerateRunes())
            {
                if (!font.HbFont.TryGetGlyph((uint)rune.Value, out uint gid) || gid == 0)
                {
                    coversAll = false;
                    break;
                }
            }

            if (coversAll)
            {
                return font;
            }

            font.Dispose();
        }

        throw new InvalidOperationException(
            "No system Unicode font with Romanian (ș/ț) and Greek polytonic coverage was found.");
    }

    public static string FindRepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir, "ByzWrite.csproj"))
                && Directory.Exists(Path.Combine(dir, "Assets", "notation")))
            {
                return dir;
            }
            dir = Directory.GetParent(dir)?.FullName;
        }

        string cwd = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(cwd, "ByzWrite.csproj")))
        {
            return cwd;
        }

        throw new DirectoryNotFoundException("Could not locate ByzWrite repository root containing Assets/notation.");
    }

    public void Dispose()
    {
        foreach (LoadedFont font in _fonts.Values)
        {
            font.Dispose();
        }
        _fonts.Clear();
    }
}
