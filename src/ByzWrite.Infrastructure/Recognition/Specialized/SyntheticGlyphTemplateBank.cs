using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Builds zero-leakage synthetic glyph templates directly from the notation catalog,
/// notation font profile (<c>glyphId</c> positioned runs), and bundled Unicode text font.
/// Never reads ground truth or corpus labels.
/// </summary>
internal sealed class SyntheticGlyphTemplateBank
{
    public const int GridSize = 24;
    private const float NotationRenderFontSizePt = 22.0f;
    private const float RenderScale = 2.0f; // 44 px per em, matches standard synthetic/PDF crops
    private const float TextRenderFontSizePx = 36.0f;

    public required ImmutableArray<GlyphTemplate> NotationTemplates { get; init; }

    public required ImmutableArray<TextGlyphTemplate> TextTemplates { get; init; }

    public required double ReferenceTextCapHeightPx { get; init; }

    public static SyntheticGlyphTemplateBank Build(
        NotationCatalog catalog,
        NotationFontProfile profile,
        ILoadedFontProvider fontProvider,
        string textFontFamily)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(fontProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(textFontFamily);

        var notationBuilder = ImmutableArray.CreateBuilder<GlyphTemplate>();
        var renderSizePx = (float)(profile.Metrics.DefaultFontSizePt > 0 ? profile.Metrics.DefaultFontSizePt : NotationRenderFontSizePt) * RenderScale;

        foreach (var sign in catalog.Signs)
        {
            if (!profile.TryGetSign(sign.SignId, out var mapping) || mapping is null)
            {
                continue;
            }

            var domain = ClassifyDomain(sign);
            if (domain == TemplateDomain.Martyria && sign.SemanticRole != SemanticRole.MartyriaBase)
            {
                continue;
            }

            var isRed = mapping.DefaultColorRole == NotationColorRole.RubricRed
                || domain is TemplateDomain.Martyria or TemplateDomain.IsonIndicator
                || sign.Category is SignCategory.Fthora or SignCategory.Accidental;
            var pitchHint = ParsePitchHint(sign.MinimalPlaybackHint?.IsonPitch);

            TryAddGlyphTemplate(
                notationBuilder,
                fontProvider,
                profile.ProfileId,
                mapping.DefaultGlyph,
                sign,
                secondarySignId: null,
                domain,
                isRed,
                renderSizePx,
                pitchHint,
                variantNote: "default");

            // Include contextual variants so alternate glyph shapes (e.g. klasma/gorgon/vareia/fthora) match cleanly.
            var seenGlyphKeys = new HashSet<string>(StringComparer.Ordinal)
            {
                $"{mapping.DefaultGlyph.SubFontId}:{mapping.DefaultGlyph.GlyphId}:{mapping.DefaultGlyph.CharCode}",
            };

            foreach (var variant in mapping.ContextualVariants)
            {
                var key = $"{variant.Glyph.SubFontId}:{variant.Glyph.GlyphId}:{variant.Glyph.CharCode}";
                if (!seenGlyphKeys.Add(key))
                {
                    continue;
                }

                TryAddGlyphTemplate(
                    notationBuilder,
                    fontProvider,
                    profile.ProfileId,
                    variant.Glyph,
                    sign,
                    secondarySignId: null,
                    domain,
                    isRed,
                    renderSizePx,
                    pitchHint,
                    variantNote: variant.Description ?? "variant");
            }
        }

        // Add composite martyria note+mode templates (vertical stack & horizontal pair) for standard pitches.
        AddCompositeMartyriaTemplates(notationBuilder, catalog, profile, fontProvider, renderSizePx);

        // Build RO/EL accents-preserving text glyph templates from bundled Unicode text font.
        var (textTemplates, capHeightPx) = BuildTextTemplates(fontProvider, textFontFamily);

        return new SyntheticGlyphTemplateBank
        {
            NotationTemplates = notationBuilder.ToImmutable(),
            TextTemplates = textTemplates,
            ReferenceTextCapHeightPx = capHeightPx,
        };
    }

    public static (float[] Normalized, bool[] Binary, float InkDensity, int Width, int Height)? RasterizeNormalized24x24(
        float[] sourceInk,
        int srcWidth,
        int srcHeight,
        PixelRect rect,
        int[]? filterIndices = null)
    {
        var w = rect.Width;
        var h = rect.Height;
        if (w <= 0 || h <= 0)
        {
            return null;
        }

        var local = new float[w * h];
        if (filterIndices is not null)
        {
            foreach (var idx in filterIndices)
            {
                var gx = idx % srcWidth;
                var gy = idx / srcWidth;
                var lx = gx - rect.MinX;
                var ly = gy - rect.MinY;
                if ((uint)lx < (uint)w && (uint)ly < (uint)h)
                {
                    local[(ly * w) + lx] = sourceInk[idx];
                }
            }
        }
        else
        {
            for (var ly = 0; ly < h; ly++)
            {
                var gy = rect.MinY + ly;
                if ((uint)gy >= (uint)srcHeight)
                {
                    continue;
                }

                for (var lx = 0; lx < w; lx++)
                {
                    var gx = rect.MinX + lx;
                    if ((uint)gx < (uint)srcWidth)
                    {
                        local[(ly * w) + lx] = sourceInk[(gy * srcWidth) + gx];
                    }
                }
            }
        }

        // Preserve aspect ratio with 1px inner border inside GridSize x GridSize.
        var targetInner = GridSize - 2;
        var scale = Math.Min(targetInner / (float)w, targetInner / (float)h);
        var drawW = Math.Max(1, (int)Math.Round(w * scale));
        var drawH = Math.Max(1, (int)Math.Round(h * scale));
        var offX = (GridSize - drawW) * 0.5f;
        var offY = (GridSize - drawH) * 0.5f;

        var raw = new float[GridSize * GridSize];
        var binary = new bool[GridSize * GridSize];
        var inkSum = 0.0f;

        for (var dy = 0; dy < GridSize; dy++)
        {
            for (var dx = 0; dx < GridSize; dx++)
            {
                var sx = (dx - offX) / scale;
                var sy = (dy - offY) / scale;
                if (sx < -0.5f || sy < -0.5f || sx >= w - 0.5f || sy >= h - 0.5f)
                {
                    continue;
                }

                var val = SampleBilinear(local, w, h, Math.Clamp(sx, 0, w - 1), Math.Clamp(sy, 0, h - 1));
                var outIdx = (dy * GridSize) + dx;
                raw[outIdx] = val;
                binary[outIdx] = val >= 0.25f;
                inkSum += val;
            }
        }

        var count = raw.Length;
        var mean = inkSum / count;
        var variance = 0.0f;
        var normalized = new float[count];
        for (var i = 0; i < count; i++)
        {
            var centered = raw[i] - mean;
            normalized[i] = centered;
            variance += centered * centered;
        }

        var norm = MathF.Sqrt(variance);
        if (norm < 1e-4f)
        {
            return null;
        }

        for (var i = 0; i < count; i++)
        {
            normalized[i] /= norm;
        }

        return (normalized, binary, inkSum / count, w, h);
    }

    private static float SampleBilinear(float[] img, int w, int h, float x, float y)
    {
        var x0 = (int)MathF.Floor(x);
        var y0 = (int)MathF.Floor(y);
        var x1 = Math.Min(x0 + 1, w - 1);
        var y1 = Math.Min(y0 + 1, h - 1);
        var fx = x - x0;
        var fy = y - y0;

        var v00 = img[(y0 * w) + x0];
        var v10 = img[(y0 * w) + x1];
        var v01 = img[(y1 * w) + x0];
        var v11 = img[(y1 * w) + x1];

        var top = v00 + ((v10 - v00) * fx);
        var bot = v01 + ((v11 - v01) * fx);
        return top + ((bot - top) * fy);
    }

    private static TemplateDomain ClassifyDomain(CatalogSignEntry sign)
    {
        if (sign.Category == SignCategory.Martyria)
        {
            return TemplateDomain.Martyria;
        }

        if (sign.Category == SignCategory.IsonIndicator)
        {
            return TemplateDomain.IsonIndicator;
        }

        if (sign.Compatibility.CanBeClusterBase && !sign.Compatibility.CanBeComponent)
        {
            return TemplateDomain.BaseNeume;
        }

        return TemplateDomain.AttachedComponent;
    }

    private static PitchDescriptor? ParsePitchHint(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "ni" => PitchDescriptor.Ni,
            "pa" => PitchDescriptor.Pa,
            "vu" => PitchDescriptor.Vu,
            "ga" => PitchDescriptor.Ga,
            "di" => PitchDescriptor.Di,
            "ke" => PitchDescriptor.Ke,
            "zo" => PitchDescriptor.Zo,
            _ => null,
        };
    }

    private static void TryAddGlyphTemplate(
        ImmutableArray<GlyphTemplate>.Builder builder,
        ILoadedFontProvider fontProvider,
        FontProfileId profileId,
        GlyphRef glyphRef,
        CatalogSignEntry sign,
        SignId? secondarySignId,
        TemplateDomain domain,
        bool isRed,
        float renderSizePx,
        PitchDescriptor? pitchHint,
        string variantNote)
    {
        var handleRes = fontProvider.ResolveLoadedSubFont(profileId, glyphRef.SubFontId);
        if (handleRes.IsFailure)
        {
            return;
        }

        var handle = handleRes.Value;
        var glyphId = ResolveGlyphId(handle.SkTypeface, glyphRef);
        if (glyphId is null or 0)
        {
            return;
        }

        var rendered = RenderSingleGlyph(handle.SkTypeface, glyphId.Value, (float)(renderSizePx * handle.ScaleFactor));
        if (rendered is null)
        {
            return;
        }

        var (ink, width, height, tightRect) = rendered.Value;
        var feat = RasterizeNormalized24x24(ink, width, height, tightRect);
        if (feat is null)
        {
            return;
        }

        builder.Add(new GlyphTemplate(
            $"{sign.SignId.Value}#{variantNote}#{glyphRef.SubFontId}:{glyphId.Value}",
            sign.SignId,
            secondarySignId,
            domain,
            sign.SemanticRole,
            sign.Category,
            isRed,
            feat.Value.Width,
            feat.Value.Height,
            feat.Value.Width / (double)Math.Max(1, feat.Value.Height),
            feat.Value.Normalized,
            feat.Value.Binary,
            feat.Value.InkDensity,
            pitchHint,
            variantNote));
    }

    private static void AddCompositeMartyriaTemplates(
        ImmutableArray<GlyphTemplate>.Builder builder,
        NotationCatalog catalog,
        NotationFontProfile profile,
        ILoadedFontProvider fontProvider,
        float renderSizePx)
    {
        string[] steps = ["ni", "pa", "vu", "ga", "di", "ke", "zo"];
        foreach (var step in steps)
        {
            var noteId = new SignId($"martyria.{step}_note");
            var modeId = new SignId($"martyria.{step}_sign");
            if (!catalog.TryGetSign(noteId, out var noteEntry) || noteEntry is null
                || !catalog.TryGetSign(modeId, out _)
                || !profile.TryGetSign(noteId, out var noteMap) || noteMap is null
                || !profile.TryGetSign(modeId, out var modeMap) || modeMap is null)
            {
                continue;
            }

            var noteHandleRes = fontProvider.ResolveLoadedSubFont(profile.ProfileId, noteMap.DefaultGlyph.SubFontId);
            var modeHandleRes = fontProvider.ResolveLoadedSubFont(profile.ProfileId, modeMap.DefaultGlyph.SubFontId);
            if (noteHandleRes.IsFailure || modeHandleRes.IsFailure)
            {
                continue;
            }

            var noteGid = ResolveGlyphId(noteHandleRes.Value.SkTypeface, noteMap.DefaultGlyph);
            var modeGid = ResolveGlyphId(modeHandleRes.Value.SkTypeface, modeMap.DefaultGlyph);
            if (noteGid is null or 0 || modeGid is null or 0)
            {
                continue;
            }

            var pitch = ParsePitchHint(step);

            // Layout A: side-by-side (used by verification/cadence martyrias in ByzWrite layout).
            AddCompositePairTemplate(
                builder,
                noteEntry,
                modeId,
                noteHandleRes.Value.SkTypeface,
                noteGid.Value,
                modeHandleRes.Value.SkTypeface,
                modeGid.Value,
                renderSizePx,
                pitch,
                verticalStack: false);

            // Layout B: vertically stacked (note above mode, common in opening martyrias).
            AddCompositePairTemplate(
                builder,
                noteEntry,
                modeId,
                noteHandleRes.Value.SkTypeface,
                noteGid.Value,
                modeHandleRes.Value.SkTypeface,
                modeGid.Value,
                renderSizePx,
                pitch,
                verticalStack: true);
        }
    }

    private static void AddCompositePairTemplate(
        ImmutableArray<GlyphTemplate>.Builder builder,
        CatalogSignEntry noteEntry,
        SignId modeId,
        SKTypeface noteFace,
        ushort noteGid,
        SKTypeface modeFace,
        ushort modeGid,
        float renderSizePx,
        PitchDescriptor? pitchHint,
        bool verticalStack)
    {
        const int canvasW = 192;
        const int canvasH = 192;
        var info = new SKImageInfo(canvasW, canvasH, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var noteFont = new SKFont(noteFace, renderSizePx) { Subpixel = true, Edging = SKFontEdging.Antialias };
        using var modeFont = new SKFont(modeFace, renderSizePx) { Subpixel = true, Edging = SKFontEdging.Antialias };

        DrawPositionedGlyph(canvas, noteFont, noteGid, 48, 110, paint);
        if (verticalStack)
        {
            DrawPositionedGlyph(canvas, modeFont, modeGid, 48, 140, paint);
        }
        else
        {
            DrawPositionedGlyph(canvas, modeFont, modeGid, 92, 110, paint);
        }

        var extracted = ExtractInkAndTightBounds(surface);
        if (extracted is null)
        {
            return;
        }

        var (ink, w, h, rect) = extracted.Value;
        var feat = RasterizeNormalized24x24(ink, w, h, rect);
        if (feat is null)
        {
            return;
        }

        var layoutName = verticalStack ? "vstack" : "hstack";
        builder.Add(new GlyphTemplate(
            $"{noteEntry.SignId.Value}+{modeId.Value}#{layoutName}",
            noteEntry.SignId,
            modeId,
            TemplateDomain.Martyria,
            SemanticRole.MartyriaBase,
            SignCategory.Martyria,
            IsRubricRed: true,
            feat.Value.Width,
            feat.Value.Height,
            feat.Value.Width / (double)Math.Max(1, feat.Value.Height),
            feat.Value.Normalized,
            feat.Value.Binary,
            feat.Value.InkDensity,
            pitchHint,
            layoutName));
    }

    private static (ImmutableArray<TextGlyphTemplate> Templates, double CapHeightPx) BuildTextTemplates(
        ILoadedFontProvider fontProvider,
        string textFontFamily)
    {
        var fontRef = new ResolvedFontRef(
            FontFamily: textFontFamily,
            FontSizePt: 11.0);

        var handleRes = fontProvider.ResolveLoadedFont(fontRef);
        if (handleRes.IsFailure)
        {
            return (ImmutableArray<TextGlyphTemplate>.Empty, TextRenderFontSizePx * 0.7);
        }

        var face = handleRes.Value.SkTypeface;
        using var font = new SKFont(face, TextRenderFontSizePx) { Subpixel = true, Edging = SKFontEdging.Antialias };

        // Measure reference cap height using Latin 'H'.
        var capHeightPx = (double)(TextRenderFontSizePx * 0.7);
        var hRender = RenderTextString(font, "H");
        if (hRender is not null)
        {
            capHeightPx = Math.Max(8.0, hRender.Value.Rect.Height);
        }

        var chars = CollectTargetCharacters(face);
        var builder = ImmutableArray.CreateBuilder<TextGlyphTemplate>(chars.Count);

        foreach (var ch in chars)
        {
            var s = ch.ToString();
            var normalized = RecognitionTextNormalizer.NormalizePrimary(s);
            if (normalized.Length == 0)
            {
                continue;
            }

            var rendered = RenderTextString(font, normalized);
            if (rendered is null)
            {
                continue;
            }

            var (ink, w, h, rect, baselineY) = rendered.Value;
            var feat = RasterizeNormalized24x24(ink, w, h, rect);
            if (feat is null)
            {
                continue;
            }

            var topRel = (rect.MinY - baselineY) / capHeightPx;
            var botRel = (rect.MaxY + 1 - baselineY) / capHeightPx;
            var isGreek = IsGreekChar(normalized[0]);
            var isLatin = IsLatinChar(normalized[0]);
            var isPunct = !isGreek && !isLatin;

            builder.Add(new TextGlyphTemplate(
                normalized,
                isGreek,
                isLatin,
                isPunct,
                topRel,
                botRel,
                feat.Value.Width / (double)Math.Max(1, feat.Value.Height),
                feat.Value.Width / capHeightPx,
                feat.Value.Height / capHeightPx,
                feat.Value.Normalized,
                feat.Value.Binary));
        }

        return (builder.ToImmutable(), capHeightPx);
    }

    private static List<char> CollectTargetCharacters(SKTypeface face)
    {
        var seen = new HashSet<char>();
        var list = new List<char>();

        void AddIfSupported(char c)
        {
            if (seen.Contains(c))
            {
                return;
            }

            var gid = face.GetGlyph(c);
            if (gid != 0)
            {
                seen.Add(c);
                list.Add(c);
            }
        }

        // ASCII letters + lyric punctuation
        for (var c = 'a'; c <= 'z'; c++)
        {
            AddIfSupported(c);
        }

        for (var c = 'A'; c <= 'Z'; c++)
        {
            AddIfSupported(c);
        }

        foreach (var c in "-,.;:'")
        {
            AddIfSupported(c);
        }

        // Romanian diacritics (comma-below standard)
        foreach (var c in "ăâîșțĂÂÎȘȚ")
        {
            AddIfSupported(c);
        }

        // Greek basic + monotonic + polytonic precomposed NFC characters
        for (var cp = 0x0386; cp <= 0x03CE; cp++)
        {
            AddIfSupported((char)cp);
        }
        for (var cp = 0x1F00; cp <= 0x1FFF; cp++)
        {
            var ch = (char)cp;
            var nfc = ch.ToString().Normalize(NormalizationForm.FormC);
            if (nfc.Length == 1 && char.IsLetter(nfc[0]))
            {
                AddIfSupported(nfc[0]);
            }
        }

        return list;
    }

    private static bool IsGreekChar(char c)
        => c is (>= '\u0370' and <= '\u03FF') or (>= '\u1F00' and <= '\u1FFF');

    private static bool IsLatinChar(char c)
        => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z')
            or 'ă' or 'â' or 'î' or 'ș' or 'ț' or 'Ă' or 'Â' or 'Î' or 'Ș' or 'Ț';

    private static ushort? ResolveGlyphId(SKTypeface typeface, GlyphRef glyphRef)
    {
        if (glyphRef.GlyphId is { } gid and > 0 and <= ushort.MaxValue)
        {
            return (ushort)gid;
        }

        if (glyphRef.CharCode is { } cc and > 0)
        {
            var resolved = typeface.GetGlyph(cc);
            return resolved != 0 ? resolved : null;
        }

        return null;
    }

    private static (float[] Ink, int Width, int Height, PixelRect Rect)? RenderSingleGlyph(
        SKTypeface typeface,
        ushort glyphId,
        float fontSizePx)
    {
        const int canvasSize = 192;
        var info = new SKImageInfo(canvasSize, canvasSize, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var font = new SKFont(typeface, fontSizePx) { Subpixel = true, Edging = SKFontEdging.Antialias };
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };

        DrawPositionedGlyph(canvas, font, glyphId, 64f, 128f, paint);
        return ExtractInkAndTightBounds(surface);
    }

    private static (float[] Ink, int Width, int Height, PixelRect Rect, float BaselineY)? RenderTextString(
        SKFont font,
        string text)
    {
        const int canvasW = 96;
        const int canvasH = 96;
        const float baselineY = 62f;

        var info = new SKImageInfo(canvasW, canvasH, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        var gid = font.Typeface.GetGlyph(text[0]);
        if (gid == 0)
        {
            return null;
        }

        DrawPositionedGlyph(canvas, font, gid, 24f, baselineY, paint);
        var extracted = ExtractInkAndTightBounds(surface);
        return extracted is null ? null : (extracted.Value.Ink, extracted.Value.Width, extracted.Value.Height, extracted.Value.Rect, baselineY);
    }

    private static void DrawPositionedGlyph(
        SKCanvas canvas,
        SKFont font,
        ushort glyphId,
        float x,
        float y,
        SKPaint paint)
    {
        using var builder = new SKTextBlobBuilder();
        var run = builder.AllocatePositionedRun(font, 1);
        run.Glyphs[0] = glyphId;
        run.Positions[0] = new SKPoint(x, y);
        using var blob = builder.Build();
        if (blob is not null)
        {
            canvas.DrawText(blob, 0f, 0f, paint);
        }
    }

    private static (float[] Ink, int Width, int Height, PixelRect Rect)? ExtractInkAndTightBounds(SKSurface surface)
    {
        using var img = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(img);
        var w = bmp.Width;
        var h = bmp.Height;
        var ink = new float[w * h];

        var minX = w;
        var minY = h;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var c = bmp.GetPixel(x, y);
                var lum = ((0.299f * c.Red) + (0.587f * c.Green) + (0.114f * c.Blue)) / 255.0f;
                var val = Math.Clamp(1.0f - lum, 0.0f, 1.0f);
                ink[(y * w) + x] = val;
                if (val > 0.12f)
                {
                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }
                }
            }
        }

        if (maxX < minX || maxY < minY)
        {
            return null;
        }

        return (ink, w, h, new PixelRect(minX, minY, maxX, maxY));
    }
}
