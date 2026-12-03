using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Rendering;

public sealed record LineRenderOptions(
    bool ClearBackground = true,
    string BackgroundColorHex = "#FFFFFF",
    bool DrawBaselineGuide = false);

/// <summary>
/// Unified Skia renderer that draws pre-shaped <see cref="LineLayout"/> display lists
/// exclusively via <see cref="SKTextBlobBuilder.AllocatePositionedRun"/> using the exact
/// <see cref="SKTypeface"/> resolved by <see cref="ILoadedFontProvider"/>.
/// </summary>
public sealed class SkiaDisplayListRenderer
{
    private readonly ILoadedFontProvider _fontProvider;

    public SkiaDisplayListRenderer(ILoadedFontProvider fontProvider)
    {
        ArgumentNullException.ThrowIfNull(fontProvider);
        _fontProvider = fontProvider;
    }

    public Result<Unit, Diagnostic> DrawLine(
        SKCanvas canvas,
        LineLayout line,
        LineRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(line);

        var opts = options ?? new LineRenderOptions();

        if (opts.ClearBackground)
        {
            canvas.Clear(ParseColor(opts.BackgroundColorHex, SKColors.White));
        }

        if (opts.DrawBaselineGuide)
        {
            using var guidePaint = new SKPaint
            {
                Color = new SKColor(0xE5, 0xE7, 0xEB),
                StrokeWidth = 0.5f,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
            };
            canvas.DrawLine(
                (float)line.BoundsPt.Left,
                (float)line.BaselineYPt,
                (float)line.BoundsPt.Right,
                (float)line.BaselineYPt,
                guidePaint);
        }

        using var textPaint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
        };

        foreach (var run in line.GlyphRuns)
        {
            if (run.Glyphs.IsEmpty)
            {
                continue;
            }

            var handleResult = _fontProvider.ResolveLoadedFont(run.Font);
            if (handleResult.IsFailure)
            {
                return Result.Fail<Unit>(handleResult.Error);
            }

            var handle = handleResult.Value;
            textPaint.Color = ParseColor(run.ColorHex, SKColors.Black);

            using var skFont = new SKFont(handle.SkTypeface, (float)(run.Font.FontSizePt * handle.ScaleFactor))
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias,
            };

            var glyphIds = new ushort[run.Glyphs.Length];
            var positions = new SKPoint[run.Glyphs.Length];
            for (var i = 0; i < run.Glyphs.Length; i++)
            {
                var g = run.Glyphs[i];
                glyphIds[i] = (ushort)g.GlyphId;
                positions[i] = new SKPoint((float)g.PositionPt.X, (float)g.PositionPt.Y);
            }

            using var builder = new SKTextBlobBuilder();
            var buffer = builder.AllocatePositionedRun(skFont, run.Glyphs.Length);
            glyphIds.AsSpan().CopyTo(buffer.Glyphs);
            positions.AsSpan().CopyTo(buffer.Positions);

            using var blob = builder.Build();
            if (blob is not null)
            {
                canvas.DrawText(blob, 0f, 0f, textPaint);
            }
        }

        return Result.Ok(Unit.Value);
    }

    public Result<byte[], Diagnostic> RenderLineToPng(
        LineLayout line,
        double dpi = 144.0,
        double paddingPt = 8.0,
        LineRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (!double.IsFinite(dpi) || dpi <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"DPI '{dpi}' must be a finite positive number.");
        }

        var scale = dpi / 72.0;
        var widthPt = Math.Max(1.0, line.BoundsPt.Width + (paddingPt * 2.0));
        var heightPt = Math.Max(1.0, line.BoundsPt.Height + (paddingPt * 2.0));

        var widthPx = Math.Max(1, (int)Math.Ceiling(widthPt * scale));
        var heightPx = Math.Max(1, (int)Math.Ceiling(heightPt * scale));

        var info = new SKImageInfo(widthPx, heightPx, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        if (surface is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                "Failed to create Skia surface for headless PNG rendering.");
        }

        var canvas = surface.Canvas;
        var opts = options ?? new LineRenderOptions();
        if (opts.ClearBackground)
        {
            canvas.Clear(ParseColor(opts.BackgroundColorHex, SKColors.White));
        }

        canvas.Save();
        canvas.Scale((float)scale);
        canvas.Translate((float)(paddingPt - line.BoundsPt.Left), (float)(paddingPt - line.BoundsPt.Top));

        var drawResult = DrawLine(canvas, line, opts with { ClearBackground = false });
        canvas.Restore();

        if (drawResult.IsFailure)
        {
            return Result.Fail<byte[]>(drawResult.Error);
        }

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return Result.Ok(encoded.ToArray());
    }

    private static SKColor ParseColor(string hex, SKColor fallback)
        => SKColor.TryParse(hex, out var parsed) ? parsed : fallback;
}
