using System.Collections.Immutable;
using ByzWrite.Spikes.FontProbe.Models;
using HarfBuzzSharp;
using SkiaSharp;

namespace ByzWrite.Spikes.FontProbe.Services;

public sealed record ShapedTextResult(
    PositionedGlyphRun Run,
    float TotalAdvancePt);

public static class TextShaper
{
    public static ShapedTextResult ShapeText(
        LoadedFont font,
        string text,
        string runType,
        float originXPt,
        float baselineYPt,
        float fontSizePt,
        SKColor color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new ShapedTextResult(
                new PositionedGlyphRun(
                    runType,
                    font.FontId,
                    font.SkTypeface,
                    fontSizePt,
                    color,
                    ImmutableArray<ushort>.Empty,
                    ImmutableArray<SKPoint>.Empty,
                    new SKRect(originXPt, baselineYPt, originXPt, baselineYPt),
                    0),
                0f);
        }

        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        font.HbFont.Shape(buffer);

        GlyphInfo[] infos = buffer.GlyphInfos;
        GlyphPosition[] positions = buffer.GlyphPositions;

        float scale = font.GetScale(fontSizePt);
        var glyphIds = ImmutableArray.CreateBuilder<ushort>(infos.Length);
        var glyphPositions = ImmutableArray.CreateBuilder<SKPoint>(infos.Length);

        float penX = originXPt;
        float penY = baselineYPt;
        int notdefCount = 0;
        SKRect bounds = SKRect.Empty;
        bool hasInk = false;

        for (int i = 0; i < infos.Length; i++)
        {
            uint gid = infos[i].Codepoint;
            if (gid == 0)
            {
                notdefCount++;
            }

            float gx = penX + positions[i].XOffset * scale;
            float gy = penY - positions[i].YOffset * scale;

            glyphIds.Add((ushort)gid);
            glyphPositions.Add(new SKPoint(gx, gy));

            SKRect gBounds = font.GetGlyphBoundsPt(gid, gx, gy, fontSizePt);
            if (!gBounds.IsEmpty)
            {
                bounds = hasInk ? SKRect.Union(bounds, gBounds) : gBounds;
                hasInk = true;
            }

            penX += positions[i].XAdvance * scale;
            penY -= positions[i].YAdvance * scale;
        }

        if (!hasInk)
        {
            bounds = new SKRect(originXPt, baselineYPt - fontSizePt * 0.7f, Math.Max(originXPt, penX), baselineYPt);
        }

        var run = new PositionedGlyphRun(
            runType,
            font.FontId,
            font.SkTypeface,
            fontSizePt,
            color,
            glyphIds.MoveToImmutable(),
            glyphPositions.MoveToImmutable(),
            bounds,
            notdefCount);

        return new ShapedTextResult(run, penX - originXPt);
    }
}
