using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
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

public sealed record PageRenderOptions(
    bool ClearBackground = true,
    string BackgroundColorHex = "#FFFFFF",
    bool DrawPageBorder = false,
    string PageBorderColorHex = "#CBD5E1",
    double PageBorderThicknessPt = 0.75,
    bool DrawContentMarginGuide = false,
    bool DrawBaselineGuides = false,
    bool FailOnMissingImage = false);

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
        LineRenderOptions? options = null,
        Func<ResolvedFontRef, PdfFontExportPolicy>? fontPolicyResolver = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(line);

        cancellationToken.ThrowIfCancellationRequested();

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
            cancellationToken.ThrowIfCancellationRequested();

            if (run.Glyphs.IsEmpty)
            {
                continue;
            }

            var policy = fontPolicyResolver?.Invoke(run.Font) ?? PdfFontExportPolicy.EmbedFont;
            if (policy == PdfFontExportPolicy.Forbidden)
            {
                var identifier = string.IsNullOrWhiteSpace(run.Font.SubFontId)
                    ? run.Font.FontFamily
                    : $"{run.Font.SubFontId} ({run.Font.FontFamily})";
                return Result.Fail<Unit>(
                    DiagnosticCodes.ExportBlockedForbiddenFont,
                    $"Font '{identifier}' is forbidden from PDF embedding and outlines are not authorized.",
                    identifier);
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

            if (policy == PdfFontExportPolicy.VectorOutlines)
            {
                for (var i = 0; i < run.Glyphs.Length; i++)
                {
                    var g = run.Glyphs[i];
                    using var glyphPath = skFont.GetGlyphPath((ushort)g.GlyphId);
                    if (glyphPath is not null && !glyphPath.IsEmpty)
                    {
                        glyphPath.Offset((float)g.PositionPt.X, (float)g.PositionPt.Y);
                        canvas.DrawPath(glyphPath, textPaint);
                    }
                }

                continue;
            }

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

    public Result<Unit, Diagnostic> DrawPage(
        SKCanvas canvas,
        PageLayout page,
        PageRenderOptions? options = null,
        Func<AssetId, SKImage?>? imageResolver = null,
        Func<ResolvedFontRef, PdfFontExportPolicy>? fontPolicyResolver = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(page);

        cancellationToken.ThrowIfCancellationRequested();

        var opts = options ?? new PageRenderOptions();
        var pageRect = SKRect.Create(
            0f,
            0f,
            (float)Math.Max(0.0, page.SizePt.Width),
            (float)Math.Max(0.0, page.SizePt.Height));

        if (opts.ClearBackground)
        {
            using var bgPaint = new SKPaint
            {
                Color = ParseColor(opts.BackgroundColorHex, SKColors.White),
                Style = SKPaintStyle.Fill,
                IsAntialias = false,
            };
            canvas.DrawRect(pageRect, bgPaint);
        }

        if (opts.DrawContentMarginGuide &&
            page.ContentBoundsPt.Width > 0.0 &&
            page.ContentBoundsPt.Height > 0.0)
        {
            using var marginPaint = new SKPaint
            {
                Color = new SKColor(0xE2, 0xE8, 0xF0),
                StrokeWidth = 0.5f,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
            };
            var contentRect = SKRect.Create(
                (float)page.ContentBoundsPt.X,
                (float)page.ContentBoundsPt.Y,
                (float)page.ContentBoundsPt.Width,
                (float)page.ContentBoundsPt.Height);
            canvas.DrawRect(contentRect, marginPaint);
        }

        if (!page.Images.IsEmpty)
        {
            var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
            using var placeholderFill = new SKPaint
            {
                Color = new SKColor(0xF8, 0xFA, 0xFC),
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
            };
            using var placeholderStroke = new SKPaint
            {
                Color = new SKColor(0x94, 0xA3, 0xB8),
                StrokeWidth = 0.75f,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
            };

            for (var i = 0; i < page.Images.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var img = page.Images[i];
                var destRect = SKRect.Create(
                    (float)img.BoundsPt.X,
                    (float)img.BoundsPt.Y,
                    (float)Math.Max(0.0, img.BoundsPt.Width),
                    (float)Math.Max(0.0, img.BoundsPt.Height));

                var skImage = imageResolver?.Invoke(img.AssetId);
                if (skImage is not null)
                {
                    canvas.DrawImage(skImage, destRect, sampling);
                }
                else if (opts.FailOnMissingImage)
                {
                    return Result.Fail<Unit>(
                        DiagnosticCodes.ExportBlockedMissingAsset,
                        $"Required image asset '{img.AssetId.Value}' could not be resolved for rendering.",
                        img.AssetId.Value);
                }
                else
                {
                    canvas.DrawRect(destRect, placeholderFill);
                    canvas.DrawRect(destRect, placeholderStroke);
                }
            }
        }

        var lineOptions = new LineRenderOptions(
            ClearBackground: false,
            DrawBaselineGuide: opts.DrawBaselineGuides);

        for (var i = 0; i < page.Lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var drawResult = DrawLine(canvas, page.Lines[i], lineOptions, fontPolicyResolver, cancellationToken);
            if (drawResult.IsFailure)
            {
                return Result.Fail<Unit>(drawResult.Error);
            }
        }

        if (!page.Furniture.IsEmpty)
        {
            var furnitureOptions = new LineRenderOptions(ClearBackground: false, DrawBaselineGuide: false);
            for (var i = 0; i < page.Furniture.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var drawResult = DrawLine(canvas, page.Furniture[i].Line, furnitureOptions, fontPolicyResolver, cancellationToken);
                if (drawResult.IsFailure)
                {
                    return Result.Fail<Unit>(drawResult.Error);
                }
            }
        }

        if (opts.DrawPageBorder && opts.PageBorderThicknessPt > 0.0)
        {
            var strokeWidth = (float)opts.PageBorderThicknessPt;
            var halfStroke = strokeWidth * 0.5f;
            var borderRect = SKRect.Create(
                pageRect.Left + halfStroke,
                pageRect.Top + halfStroke,
                Math.Max(0f, pageRect.Width - strokeWidth),
                Math.Max(0f, pageRect.Height - strokeWidth));

            using var borderPaint = new SKPaint
            {
                Color = ParseColor(opts.PageBorderColorHex, new SKColor(0xCB, 0xD5, 0xE1)),
                StrokeWidth = strokeWidth,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
            };
            canvas.DrawRect(borderRect, borderPaint);
        }

        return Result.Ok(Unit.Value);
    }

    public Result<byte[], Diagnostic> RenderPageToPng(
        PageLayout page,
        double dpi = 144.0,
        PageRenderOptions? options = null,
        Func<AssetId, SKImage?>? imageResolver = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!double.IsFinite(dpi) || dpi <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"DPI '{dpi}' must be a finite positive number.");
        }

        if (!double.IsFinite(page.SizePt.Width) || page.SizePt.Width <= 0.0 ||
            !double.IsFinite(page.SizePt.Height) || page.SizePt.Height <= 0.0)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page {page.PageIndex} dimensions ({page.SizePt.Width}x{page.SizePt.Height}pt) must be finite positive numbers.");
        }

        var scale = dpi / 72.0;
        var widthPx = Math.Max(1, (int)Math.Ceiling(page.SizePt.Width * scale));
        var heightPx = Math.Max(1, (int)Math.Ceiling(page.SizePt.Height * scale));

        var info = new SKImageInfo(widthPx, heightPx, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        if (surface is null)
        {
            return Result.Fail<byte[]>(
                DiagnosticCodes.FontShapingFailed,
                $"Failed to create Skia surface for page {page.PageIndex} PNG rendering.");
        }

        var canvas = surface.Canvas;
        var opts = options ?? new PageRenderOptions();
        if (opts.ClearBackground)
        {
            canvas.Clear(ParseColor(opts.BackgroundColorHex, SKColors.White));
        }

        canvas.Save();
        canvas.Scale((float)scale);

        var drawResult = DrawPage(canvas, page, opts with { ClearBackground = false }, imageResolver);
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
