using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using SkiaSharp;

namespace ByzWrite.RecognitionLab;

internal static class GroundTruthOverlayRenderer
{
    private static readonly SKColor ClusterColor = new(0x1D, 0x4E, 0xD8, 0xDD);    // blue
    private static readonly SKColor ComponentColor = new(0xDC, 0x26, 0x26, 0xCC);  // red
    private static readonly SKColor MartyriaColor = new(0x7C, 0x3A, 0xED, 0xDD);   // purple
    private static readonly SKColor LyricsColor = new(0x05, 0x96, 0x69, 0xCC);     // green
    private static readonly SKColor IsonColor = new(0xD9, 0x77, 0x06, 0xDD);       // amber
    private static readonly SKColor FreeTextColor = new(0x02, 0x84, 0xC7, 0xCC);   // cyan
    private static readonly SKColor UnknownColor = new(0xBE, 0x12, 0x3C, 0xEE);    // rose

    public static void RenderOverlay(string imagePath, RecognitionGroundTruthRecord gt, string outputPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        ArgumentNullException.ThrowIfNull(gt);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        using var sourceBitmap = SKBitmap.Decode(imagePath)
            ?? throw new InvalidOperationException($"Failed to decode image '{imagePath}'.");

        var info = new SKImageInfo(sourceBitmap.Width, sourceBitmap.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.DrawBitmap(sourceBitmap, 0, 0);

        using var strokePaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            IsAntialias = true,
        };
        using var bgPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true,
        };
        using var textPaint = new SKPaint
        {
            Color = SKColors.White,
            IsAntialias = true,
        };
        using var typeface = SKTypeface.Default;
        using var font = new SKFont(typeface, 9.5f);

        foreach (var line in gt.ReferenceProposal.Lines)
        {
            foreach (var c in line.Clusters)
            {
                if (c.Bounds is not null)
                {
                    DrawBox(canvas, c.Bounds, ClusterColor, $"C{line.LineIndex}.{c.OrderIndex}:{ShortSign(c.BaseSignId.Value)}", strokePaint, bgPaint, textPaint, font, labelAbove: true);
                }

                foreach (var comp in c.Components)
                {
                    if (comp.Bounds is not null)
                    {
                        DrawBox(canvas, comp.Bounds, ComponentColor, ShortSign(comp.SignId.Value), strokePaint, bgPaint, textPaint, font, labelAbove: false);
                    }
                }
            }

            foreach (var m in line.Martyrias)
            {
                if (m.Bounds is not null)
                {
                    DrawBox(canvas, m.Bounds, MartyriaColor, $"M{line.LineIndex}.{m.OrderIndex}:{ShortSign(m.NoteSignId.Value)}", strokePaint, bgPaint, textPaint, font, labelAbove: true);
                }
            }
        }

        foreach (var aux in gt.AuxiliaryBounds)
        {
            var color = aux.Kind switch
            {
                GroundTruthAuxiliaryKind.Lyrics => LyricsColor,
                GroundTruthAuxiliaryKind.IsonIndicator => IsonColor,
                _ => FreeTextColor,
            };
            var label = aux.Kind switch
            {
                GroundTruthAuxiliaryKind.Lyrics => aux.Text ?? "lyr",
                GroundTruthAuxiliaryKind.IsonIndicator => $"ison:{aux.Text ?? "?"}",
                _ => aux.Text ?? "txt",
            };
            DrawBox(canvas, aux.Bounds, color, label, strokePaint, bgPaint, textPaint, font, labelAbove: false);
        }

        foreach (var u in gt.ReferenceProposal.Unknowns)
        {
            DrawBox(canvas, u.Bounds, UnknownColor, $"UNK:{u.Reason}", strokePaint, bgPaint, textPaint, font, labelAbove: true);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(outputPath, data.ToArray());
    }

    public static ImmutableArray<Diagnostic> VerifyBoundingBoxInk(string imagePath, RecognitionGroundTruthRecord gt)
    {
        using var bmp = SKBitmap.Decode(imagePath);
        if (bmp is null)
        {
            return [Diagnostic.Error("GT_IMAGE_DECODE_FAILED", $"Could not decode image '{imagePath}' for ink check.", gt.RegionId)];
        }

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        void CheckBox(BoundingBox? box, string label)
        {
            if (box is null)
            {
                return;
            }

            var x0 = Math.Clamp((int)Math.Floor(box.X) - 2, 0, bmp.Width - 1);
            var y0 = Math.Clamp((int)Math.Floor(box.Y) - 2, 0, bmp.Height - 1);
            var x1 = Math.Clamp((int)Math.Ceiling(box.X + box.Width) + 2, 0, bmp.Width - 1);
            var y1 = Math.Clamp((int)Math.Ceiling(box.Y + box.Height) + 2, 0, bmp.Height - 1);

            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var px = bmp.GetPixel(x, y);
                    if (px.Red < 245 || px.Green < 245 || px.Blue < 245)
                    {
                        return;
                    }
                }
            }

            diagnostics.Add(Diagnostic.Error(
                "GT_BOX_NO_INK",
                $"Bounding box for {label} in '{gt.RegionId}' contains no visible ink pixels.",
                gt.RegionId));
        }

        foreach (var line in gt.ReferenceProposal.Lines)
        {
            foreach (var c in line.Clusters)
            {
                CheckBox(c.Bounds, $"cluster ({line.LineIndex},{c.OrderIndex})");
                foreach (var comp in c.Components)
                {
                    CheckBox(comp.Bounds, $"component '{comp.SignId.Value}' in ({line.LineIndex},{c.OrderIndex})");
                }
            }

            foreach (var m in line.Martyrias)
            {
                CheckBox(m.Bounds, $"martyria ({line.LineIndex},{m.OrderIndex})");
            }
        }

        foreach (var aux in gt.AuxiliaryBounds)
        {
            CheckBox(aux.Bounds, $"auxiliary {aux.Kind} (line {aux.LineIndex}, order {aux.OrderIndex?.ToString(CultureInfo.InvariantCulture) ?? "-"})");
        }

        foreach (var u in gt.ReferenceProposal.Unknowns)
        {
            CheckBox(u.Bounds, $"unknown '{u.Reason}'");
        }

        return diagnostics.ToImmutable();
    }

    private static void DrawBox(
        SKCanvas canvas,
        BoundingBox box,
        SKColor color,
        string label,
        SKPaint strokePaint,
        SKPaint bgPaint,
        SKPaint textPaint,
        SKFont font,
        bool labelAbove)
    {
        var rect = SKRect.Create((float)box.X, (float)box.Y, (float)box.Width, (float)box.Height);
        strokePaint.Color = color;
        canvas.DrawRect(rect, strokePaint);

        if (string.IsNullOrEmpty(label))
        {
            return;
        }

        var textWidth = font.MeasureText(label);
        var lx = Math.Max(0f, rect.Left);
        var ly = labelAbove ? Math.Max(11f, rect.Top - 2f) : Math.Min(canvas.DeviceClipBounds.Height - 2f, rect.Bottom + 10f);
        bgPaint.Color = color;
        canvas.DrawRect(SKRect.Create(lx, ly - 9f, textWidth + 3f, 11f), bgPaint);
        canvas.DrawText(label, lx + 1.5f, ly, SKTextAlign.Left, font, textPaint);
    }

    private static string ShortSign(string signId)
    {
        var dot = signId.IndexOf('.', StringComparison.Ordinal);
        return dot >= 0 && dot + 1 < signId.Length ? signId[(dot + 1)..] : signId;
    }
}
