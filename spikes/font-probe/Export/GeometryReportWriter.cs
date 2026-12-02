using System.Text.Json;
using ByzWrite.Spikes.FontProbe.Models;

namespace ByzWrite.Spikes.FontProbe.Export;

public static class GeometryReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void Write(string outputPath, ProbeDisplayList displayList)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        var payload = new
        {
            schemaVersion = "1.0.0",
            profileId = displayList.Summary.ProfileId,
            compositionStrategy = displayList.Summary.CompositionStrategy,
            textFontFamily = displayList.Summary.TextFontFamily,
            textFontFile = displayList.Summary.TextFontFile,
            screenAndPdfUseSameDisplayList = displayList.Summary.ScreenAndPdfUseSameDisplayList,
            combinationCount = displayList.Summary.CombinationCount,
            totalGlyphCount = displayList.Summary.TotalGlyphCount,
            notdefCount = displayList.Summary.NotdefCount,
            zeroAdvanceBackstrikeDriftPt = displayList.Summary.ZeroAdvanceBackstrikeDriftPt,
            mixedLineCollisionCount = displayList.Summary.MixedLineCollisionCount,
            pageSizePt = new { width = displayList.PageWidthPt, height = displayList.PageHeightPt },
            mixedLineItems = displayList.MixedLineItems.Select(item => new
            {
                kind = item.Kind,
                label = item.Label,
                boundsPt = new
                {
                    left = MathF.Round(item.BoundsPt.Left, 3),
                    top = MathF.Round(item.BoundsPt.Top, 3),
                    right = MathF.Round(item.BoundsPt.Right, 3),
                    bottom = MathF.Round(item.BoundsPt.Bottom, 3)
                }
            }),
            runs = displayList.Runs.Select(run => new
            {
                runType = run.RunType,
                subFontId = run.SubFontId,
                fontSizePt = run.FontSizePt,
                notdefCount = run.NotdefCount,
                boundsPt = new
                {
                    left = MathF.Round(run.BoundsPt.Left, 3),
                    top = MathF.Round(run.BoundsPt.Top, 3),
                    right = MathF.Round(run.BoundsPt.Right, 3),
                    bottom = MathF.Round(run.BoundsPt.Bottom, 3)
                },
                glyphs = run.GlyphIds.Select((gid, idx) => new
                {
                    glyphId = gid,
                    xPt = MathF.Round(run.PositionsPt[idx].X, 3),
                    yPt = MathF.Round(run.PositionsPt[idx].Y, 3)
                })
            })
        };

        string json = JsonSerializer.Serialize(payload, JsonOptions);
        File.WriteAllText(outputPath, json + Environment.NewLine);
    }
}
