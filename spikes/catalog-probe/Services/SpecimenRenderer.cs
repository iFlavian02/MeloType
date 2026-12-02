using System.Collections.Immutable;
using ByzWrite.Spikes.CatalogProbe.Models;
using HarfBuzzSharp;
using SkiaSharp;

namespace ByzWrite.Spikes.CatalogProbe.Services;

public sealed record SpecimenGlyphRun(
    SKTypeface Typeface,
    float FontSizePt,
    SKColor Color,
    ushort[] GlyphIds,
    SKPoint[] PositionsPt,
    int NotdefCount);

public sealed record SpecimenRenderResult(
    string PdfPath,
    ImmutableArray<string> PngPaths,
    int PageCount,
    int TotalGlyphCount,
    int NotdefCount,
    bool PdfIsVectorOnly);

public static class SpecimenRenderer
{
    private const float PageWidthPt = 595.28f;
    private const float PageHeightPt = 841.89f;
    private const float MarginPt = 32f;

    private static readonly SKColor HeadingColor = new(0x0F, 0x17, 0x2A);
    private static readonly SKColor MutedColor = new(0x64, 0x74, 0x8B);
    private static readonly SKColor GhostBaseColor = new(0x94, 0xA3, 0xB8);
    private static readonly SKColor PrimaryInkColor = new(0x18, 0x18, 0x1B);
    private static readonly SKColor RubricRedColor = new(0xB9, 0x1C, 0x1C);
    private static readonly SKColor DividerColor = new(0xCB, 0xD5, 0xE1);

    public static SpecimenRenderResult RenderMinimalSpecimen(
        NotationCatalog catalog,
        NotationFontProfile profile,
        FontLoader fonts,
        string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var minimalSigns = catalog.Signs.Where(s => s.Tier == CatalogTier.MinimalVertical).ToList();

        const int rowsPerPage = 25;
        var pageRunsList = new List<List<SpecimenGlyphRun>>();
        var pageLinesList = new List<List<(float x1, float y1, float x2, float y2)>>();

        int totalGlyphs = 0;
        int totalNotdef = 0;

        int pageCount = (int)Math.Ceiling(minimalSigns.Count / (double)rowsPerPage);
        for (int p = 0; p < pageCount; p++)
        {
            var runs = new List<SpecimenGlyphRun>();
            var lines = new List<(float, float, float, float)>();

            float y = MarginPt + 12f;
            AddTextRun(runs, fonts.TextFont,
                $"ByzWrite — Minimal Vertical Catalog v{catalog.CatalogVersion} (Page {p + 1}/{pageCount}, {minimalSigns.Count} signs)",
                MarginPt, y, 12.0f, HeadingColor, ref totalGlyphs, ref totalNotdef);
            y += 13f;
            AddTextRun(runs, fonts.TextFont,
                $"Profile: {profile.ProfileId} v{profile.ProfileVersion} ({profile.CompositionStrategy}) | Text font: {fonts.TextFont.FamilyName} | Unified HarfBuzz -> Skia Vector PDF",
                MarginPt, y, 8.2f, MutedColor, ref totalGlyphs, ref totalNotdef);
            y += 8f;
            lines.Add((MarginPt, y, PageWidthPt - MarginPt, y));
            y += 14f;

            // Table header
            AddTextRun(runs, fonts.TextFont, "Glyph", MarginPt + 2f, y, 8.0f, MutedColor, ref totalGlyphs, ref totalNotdef);
            AddTextRun(runs, fonts.TextFont, "SignId", MarginPt + 58f, y, 8.0f, MutedColor, ref totalGlyphs, ref totalNotdef);
            AddTextRun(runs, fonts.TextFont, "Romanian / English (Greek)", MarginPt + 205f, y, 8.0f, MutedColor, ref totalGlyphs, ref totalNotdef);
            AddTextRun(runs, fonts.TextFont, "EZ Key", MarginPt + 412f, y, 8.0f, MutedColor, ref totalGlyphs, ref totalNotdef);
            AddTextRun(runs, fonts.TextFont, "Edit / Disp / Aud", MarginPt + 462f, y, 8.0f, MutedColor, ref totalGlyphs, ref totalNotdef);
            y += 6f;
            lines.Add((MarginPt, y, PageWidthPt - MarginPt, y));
            y += 22f;

            int startIdx = p * rowsPerPage;
            int endIdx = Math.Min(minimalSigns.Count, startIdx + rowsPerPage);

            for (int i = startIdx; i < endIdx; i++)
            {
                CatalogSignEntry sign = minimalSigns[i];
                SignMapping mapping = profile.Signs[sign.SignId];

                float glyphBaselineY = y + 10.5f;
                float glyphX = MarginPt + 8f;
                float notationSizePt = 16.5f;

                if (mapping.PlacementMode == PlacementMode.BackstrikeFromBaseEnd)
                {
                    // Draw muted reference base sign so backstrike placement is visible (matches EZ-CharacterTables.pdf)
                    string refSignId = sign.SemanticRole == SemanticRole.MartyriaComponent
                        ? sign.SignId.Replace("_sign", "_note", StringComparison.Ordinal)
                        : "neume.ison";
                    if (profile.Signs.TryGetValue(refSignId, out SignMapping? refMap))
                    {
                        LoadedFont refFont = fonts.GetFont(refMap.DefaultGlyph.SubFontId);
                        uint refGid = fonts.ResolveGlyphId(refMap.DefaultGlyph.SubFontId, refMap.DefaultGlyph);
                        AddSingleGlyphRun(runs, refFont.SkTypeface, notationSizePt, GhostBaseColor, refGid, glyphX, glyphBaselineY, ref totalGlyphs, ref totalNotdef);
                        glyphX += refFont.GetHorizontalAdvancePt(refGid, notationSizePt);
                    }
                }

                LoadedFont signFont = fonts.GetFont(mapping.DefaultGlyph.SubFontId);
                uint signGid = fonts.ResolveGlyphId(mapping.DefaultGlyph.SubFontId, mapping.DefaultGlyph);
                SKColor signColor = mapping.DefaultColorRole == ColorRole.RubricRed ? RubricRedColor : PrimaryInkColor;
                AddSingleGlyphRun(runs, signFont.SkTypeface, notationSizePt, signColor, signGid, glyphX, glyphBaselineY, ref totalGlyphs, ref totalNotdef);

                AddTextRun(runs, fonts.TextFont, sign.SignId, MarginPt + 58f, y, 8.0f, HeadingColor, ref totalGlyphs, ref totalNotdef);

                string names = $"{sign.NameRo} / {sign.NameEn} ({sign.NameEl})";
                if (names.Length > 44)
                {
                    names = names[..43] + "…";
                }
                AddTextRun(runs, fonts.TextFont, names, MarginPt + 205f, y, 7.8f, PrimaryInkColor, ref totalGlyphs, ref totalNotdef);

                string ezKey = sign.EzReference is not null
                    ? $"{ShortFontName(sign.EzReference.SubFontId)} '{sign.EzReference.Char}'"
                    : "-";
                AddTextRun(runs, fonts.TextFont, ezKey, MarginPt + 412f, y, 7.6f, MutedColor, ref totalGlyphs, ref totalNotdef);

                string status = $"{ShortEdit(sign.Status.Editing)}/{ShortDisp(sign.Status.Display)}/{ShortAudio(sign.Status.Playback)}";
                AddTextRun(runs, fonts.TextFont, status, MarginPt + 462f, y, 7.4f, MutedColor, ref totalGlyphs, ref totalNotdef);

                lines.Add((MarginPt, y + 6f, PageWidthPt - MarginPt, y + 6f));
                y += 28.5f;
            }

            pageRunsList.Add(runs);
            pageLinesList.Add(lines);
        }

        string pdfPath = Path.Combine(outputDir, "catalog-minimal-specimen.pdf");
        using (var stream = new SKFileWStream(pdfPath))
        using (SKDocument pdf = SKDocument.CreatePdf(stream))
        {
            for (int p = 0; p < pageCount; p++)
            {
                SKCanvas canvas = pdf.BeginPage(PageWidthPt, PageHeightPt);
                DrawPage(canvas, pageRunsList[p], pageLinesList[p]);
                pdf.EndPage();
            }
            pdf.Close();
        }

        var pngPaths = ImmutableArray.CreateBuilder<string>();
        const float scale = 2.0f; // 144 DPI crisp inspection
        for (int p = 0; p < pageCount; p++)
        {
            string pngPath = Path.Combine(outputDir, $"catalog-minimal-specimen-p{p + 1}.png");
            var info = new SKImageInfo((int)Math.Ceiling(PageWidthPt * scale), (int)Math.Ceiling(PageHeightPt * scale));
            using var surface = SKSurface.Create(info);
            SKCanvas canvas = surface.Canvas;
            canvas.Scale(scale);
            DrawPage(canvas, pageRunsList[p], pageLinesList[p]);
            using SKImage image = surface.Snapshot();
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(pngPath, data.ToArray());
            pngPaths.Add(pngPath);
        }

        string pdfText = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdfPath));
        bool isVectorOnly = pdfText.StartsWith("%PDF-", StringComparison.Ordinal)
            && pdfText.Contains("/Type /Font", StringComparison.Ordinal)
            && !pdfText.Contains("/Subtype /Image", StringComparison.Ordinal);

        return new SpecimenRenderResult(
            pdfPath,
            pngPaths.ToImmutable(),
            pageCount,
            totalGlyphs,
            totalNotdef,
            isVectorOnly);
    }

    private static void DrawPage(
        SKCanvas canvas,
        List<SpecimenGlyphRun> runs,
        List<(float x1, float y1, float x2, float y2)> lines)
    {
        canvas.Clear(SKColors.White);

        using var linePaint = new SKPaint
        {
            Color = DividerColor,
            StrokeWidth = 0.5f,
            IsAntialias = true
        };
        foreach ((float x1, float y1, float x2, float y2) in lines)
        {
            canvas.DrawLine(x1, y1, x2, y2, linePaint);
        }

        using var textPaint = new SKPaint { IsAntialias = true };
        foreach (SpecimenGlyphRun run in runs)
        {
            textPaint.Color = run.Color;
            using var skFont = new SKFont(run.Typeface, run.FontSizePt)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias
            };
            using var builder = new SKTextBlobBuilder();
            var buf = builder.AllocatePositionedRun(skFont, run.GlyphIds.Length);
            run.GlyphIds.CopyTo(buf.Glyphs);
            run.PositionsPt.CopyTo(buf.Positions);
            using SKTextBlob? blob = builder.Build();
            if (blob is not null)
            {
                canvas.DrawText(blob, 0f, 0f, textPaint);
            }
        }
    }

    private static void AddSingleGlyphRun(
        List<SpecimenGlyphRun> runs,
        SKTypeface typeface,
        float fontSizePt,
        SKColor color,
        uint glyphId,
        float xPt,
        float baselineYPt,
        ref int totalGlyphs,
        ref int totalNotdef)
    {
        int notdef = glyphId == 0 ? 1 : 0;
        totalGlyphs++;
        totalNotdef += notdef;
        runs.Add(new SpecimenGlyphRun(
            typeface,
            fontSizePt,
            color,
            new[] { (ushort)glyphId },
            new[] { new SKPoint(xPt, baselineYPt) },
            notdef));
    }

    private static void AddTextRun(
        List<SpecimenGlyphRun> runs,
        LoadedFont textFont,
        string text,
        float xPt,
        float baselineYPt,
        float fontSizePt,
        SKColor color,
        ref int totalGlyphs,
        ref int totalNotdef)
    {
        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        textFont.HbFont.Shape(buffer);

        GlyphInfo[] infos = buffer.GlyphInfos;
        GlyphPosition[] positions = buffer.GlyphPositions;
        var glyphIds = new ushort[infos.Length];
        var pts = new SKPoint[infos.Length];

        float scale = textFont.GetScale(fontSizePt);
        float cursorX = xPt;
        int notdef = 0;

        for (int i = 0; i < infos.Length; i++)
        {
            uint gid = infos[i].Codepoint;
            if (gid == 0)
            {
                notdef++;
            }
            glyphIds[i] = (ushort)gid;
            pts[i] = new SKPoint(
                cursorX + positions[i].XOffset * scale,
                baselineYPt - positions[i].YOffset * scale);
            cursorX += positions[i].XAdvance * scale;
        }

        totalGlyphs += glyphIds.Length;
        totalNotdef += notdef;
        runs.Add(new SpecimenGlyphRun(textFont.SkTypeface, fontSizePt, color, glyphIds, pts, notdef));
    }

    private static string ShortFontName(string subFontId) => subFontId switch
    {
        "ez_psaltica" => "Psa",
        "ez_fthora" => "Fth",
        "ez_special1" => "Sp1",
        "ez_special2" => "Sp2",
        "ez_oxeia" => "Oxe",
        _ => subFontId
    };

    private static string ShortEdit(EditingSupportStatus s) => s switch
    {
        EditingSupportStatus.Supported => "Sup",
        EditingSupportStatus.Planned => "Pln",
        EditingSupportStatus.PendingSpec => "Pnd",
        _ => "Uns"
    };

    private static string ShortDisp(DisplaySupportStatus s) => s switch
    {
        DisplaySupportStatus.Validated => "Val",
        DisplaySupportStatus.MappedUnverified => "Map",
        DisplaySupportStatus.Planned => "Pln",
        _ => "Uns"
    };

    private static string ShortAudio(PlaybackSupportStatus s) => s switch
    {
        PlaybackSupportStatus.MinimalProfile => "Min",
        PlaybackSupportStatus.PlannedS09 => "S09",
        PlaybackSupportStatus.NotApplicable => "N/A",
        _ => "Pnd"
    };
}
