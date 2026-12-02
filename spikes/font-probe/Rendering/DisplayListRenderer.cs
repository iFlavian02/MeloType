using ByzWrite.Spikes.FontProbe.Models;
using SkiaSharp;

namespace ByzWrite.Spikes.FontProbe.Rendering;

public static class DisplayListRenderer
{
    /// <summary>
    /// Single unified rendering entry point consumed identically by Avalonia screen, PNG, and vector PDF export.
    /// Never calls SKCanvas.DrawText(string, ...); consumes only pre-shaped glyph IDs and pt positions.
    /// </summary>
    public static void Draw(SKCanvas canvas, ProbeDisplayList displayList)
    {
        canvas.Clear(SKColors.White);

        using var linePaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke
        };

        foreach (GuideLine guide in displayList.Guides)
        {
            linePaint.Color = guide.Color;
            linePaint.StrokeWidth = guide.StrokeWidthPt;
            canvas.DrawLine(guide.X1Pt, guide.Y1Pt, guide.X2Pt, guide.Y2Pt, linePaint);
        }

        using var textPaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };

        foreach (PositionedGlyphRun run in displayList.Runs)
        {
            if (run.GlyphIds.IsDefaultOrEmpty)
            {
                continue;
            }

            textPaint.Color = run.Color;

            using var skFont = new SKFont(run.Typeface, run.FontSizePt)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias
            };

            using var builder = new SKTextBlobBuilder();
            SKPositionedRunBuffer runBuffer = builder.AllocatePositionedRun(skFont, run.GlyphIds.Length);
            run.GlyphIds.AsSpan().CopyTo(runBuffer.Glyphs);
            run.PositionsPt.AsSpan().CopyTo(runBuffer.Positions);

            using SKTextBlob? blob = builder.Build();
            if (blob is not null)
            {
                canvas.DrawText(blob, 0f, 0f, textPaint);
            }
        }
    }

    public static void ExportPdf(string outputPath, ProbeDisplayList displayList)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        using SKDocument pdf = SKDocument.CreatePdf(outputPath)
            ?? throw new InvalidOperationException($"Failed to create PDF document at '{outputPath}'.");

        using SKCanvas pageCanvas = pdf.BeginPage(displayList.PageWidthPt, displayList.PageHeightPt);
        Draw(pageCanvas, displayList);
        pdf.EndPage();
        pdf.Close();
    }

    public static void ExportPng(string outputPath, ProbeDisplayList displayList, float dpi = 144f)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        float scale = dpi / 72f;
        int widthPx = (int)Math.Ceiling(displayList.PageWidthPt * scale);
        int heightPx = (int)Math.Ceiling(displayList.PageHeightPt * scale);

        var info = new SKImageInfo(widthPx, heightPx, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info)
            ?? throw new InvalidOperationException("Failed to create SKSurface for PNG export.");

        SKCanvas canvas = surface.Canvas;
        canvas.Scale(scale);
        Draw(canvas, displayList);

        using SKImage image = surface.Snapshot();
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream fs = File.Create(outputPath);
        data.SaveTo(fs);
    }
}
