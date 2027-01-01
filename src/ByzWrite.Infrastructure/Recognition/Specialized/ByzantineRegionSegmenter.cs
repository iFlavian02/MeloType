using System.Collections.Immutable;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Stage 1: Color separation (black vs rubric red ink), connected-component extraction,
/// chant line/band segmentation, inline rubric filtering, and multi-CC mark grouping.
/// </summary>
internal static class ByzantineRegionSegmenter
{
    private const float InkThreshold = 0.12f;
    private const int MinComponentPixels = 4;

    public static PixelMask? DecodeMask(byte[] imageBytes, bool enableColorSeparation)
    {
        using var bmp = SKBitmap.Decode(imageBytes);
        if (bmp is null || bmp.Width <= 0 || bmp.Height <= 0)
        {
            return null;
        }

        var w = bmp.Width;
        var h = bmp.Height;
        var ink = new float[w * h];
        var isRed = new bool[w * h];

        var pixels = bmp.Pixels;
        for (var i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            if (c.Alpha < 16)
            {
                ink[i] = 0f;
                isRed[i] = false;
                continue;
            }

            // Blend over white background in case input PNG is transparent.
            var alpha = c.Alpha / 255.0f;
            var r = (c.Red * alpha) + (255.0f * (1.0f - alpha));
            var g = (c.Green * alpha) + (255.0f * (1.0f - alpha));
            var b = (c.Blue * alpha) + (255.0f * (1.0f - alpha));

            var lum = ((0.299f * r) + (0.587f * g) + (0.114f * b)) / 255.0f;
            var val = Math.Clamp(1.0f - lum, 0.0f, 1.0f);
            ink[i] = val;

            if (enableColorSeparation && val > InkThreshold)
            {
                isRed[i] = r > 100f && (r - g) > 35f && (r - b) > 35f;
            }
        }

        return new PixelMask(w, h, ink, isRed);
    }

    public static ImmutableArray<SegmentedChantLine> SegmentLines(
        PixelMask mask,
        bool enableColorSeparation,
        bool enableStructureConstraints,
        int maxDetectedLines,
        int maxComponentsPerImage)
    {
        var components = ExtractConnectedComponents(mask, enableColorSeparation, maxComponentsPerImage);
        if (components.IsEmpty)
        {
            return ImmutableArray<SegmentedChantLine>.Empty;
        }

        var strips = BuildHorizontalStrips(components, gapThresholdPx: 3);
        if (strips.Count == 0)
        {
            return ImmutableArray<SegmentedChantLine>.Empty;
        }

        // Split any music strip that accidentally swallowed a lower lyric row because a tall red martyria
        // bridged the vertical gap between the music line and the lyric baseline.
        strips = SplitBridgedMusicAndLyricStrips(strips, enableColorSeparation);

        // Classify each horizontal strip as IsonTop (red-only small band), Lyric (black-only narrow text band), or Music.
        var stripKinds = new StripKind[strips.Count];
        for (var i = 0; i < strips.Count; i++)
        {
            stripKinds[i] = ClassifyStrip(strips[i], enableColorSeparation);
        }

        // Group strips into chant lines: optional IsonTop + Music + optional Lyric.
        var lines = ImmutableArray.CreateBuilder<SegmentedChantLine>();
        var idx = 0;
        var lineIndex = 0;

        while (idx < strips.Count && lines.Count < maxDetectedLines)
        {
            var isonComps = new List<ConnectedComponent>();
            var musicComps = new List<ConnectedComponent>();
            var lyricComps = new List<ConnectedComponent>();

            if (stripKinds[idx] == StripKind.IsonTop && idx + 1 < strips.Count && stripKinds[idx + 1] == StripKind.Music)
            {
                isonComps.AddRange(strips[idx].Components);
                idx++;
            }

            if (stripKinds[idx] == StripKind.Music)
            {
                musicComps.AddRange(strips[idx].Components);
                var musicBounds = strips[idx].Bounds;
                idx++;

                // Pull in any adjacent thin top/bottom red/small component strips that are clearly part of the same music line
                // (e.g. a slightly detached korona/fthora or lower diacritic dot strip) when close vertically.
                while (idx < strips.Count
                       && stripKinds[idx] == StripKind.Music
                       && strips[idx].Bounds.MinY - musicBounds.MaxY <= 6
                       && strips[idx].Bounds.Height <= 14)
                {
                    musicComps.AddRange(strips[idx].Components);
                    musicBounds = PixelRect.Union(musicBounds, strips[idx].Bounds);
                    idx++;
                }

                // Pair the immediately following Lyric strip if present and reasonably close.
                if (idx < strips.Count
                    && stripKinds[idx] == StripKind.Lyric
                    && strips[idx].Bounds.MinY - musicBounds.MaxY <= Math.Max(48, musicBounds.Height * 1.4))
                {
                    lyricComps.AddRange(strips[idx].Components);
                    idx++;

                    // Include detached lower punctuation/diacritics (comma-below, iota subscript) directly under lyrics.
                    while (idx < strips.Count
                           && stripKinds[idx] == StripKind.Lyric
                           && strips[idx].Bounds.Height <= 10
                           && strips[idx].Bounds.MinY - ComputeUnion(lyricComps).MaxY <= 6)
                    {
                        lyricComps.AddRange(strips[idx].Components);
                        idx++;
                    }
                }
            }
            else if (stripKinds[idx] == StripKind.IsonTop)
            {
                // Standalone red strip with no following music strip — treat as music so we don't drop martyrias.
                musicComps.AddRange(strips[idx].Components);
                idx++;
            }
            else
            {
                // Standalone lyric strip (e.g. text-only region) — still expose as a line with lyric components.
                lyricComps.AddRange(strips[idx].Components);
                idx++;
            }

            if (musicComps.Count == 0 && isonComps.Count == 0 && lyricComps.Count == 0)
            {
                continue;
            }

            var musicUnion = musicComps.Count > 0 ? ComputeUnion(musicComps) : ComputeUnion(isonComps.Count > 0 ? isonComps : lyricComps);
            PixelRect? lyricUnion = lyricComps.Count > 0 ? ComputeUnion(lyricComps) : null;

            var blackMusic = musicComps.Where(static c => !c.IsRed).ToList();
            var redMusic = musicComps.Where(static c => c.IsRed).ToList();
            var redIson = isonComps.Where(static c => c.IsRed).ToList();

            // When color separation is enabled, detect small red-only `(X)` ison indicators sitting high in the upper part of the music band
            // (in case their Y-extent barely touched the tallest neume/martyria, preventing a separate horizontal strip split).
            if (enableColorSeparation && blackMusic.Count > 0 && redMusic.Count > 0)
            {
                var blackMedianCenterY = Median(blackMusic.Select(static c => c.CentroidY));
                var remainingRed = new List<ConnectedComponent>();
                foreach (var rc in redMusic)
                {
                    if (rc.Bounds.MaxY < blackMedianCenterY - 14 && rc.Bounds.Height <= 22)
                    {
                        redIson.Add(rc);
                    }
                    else
                    {
                        remainingRed.Add(rc);
                    }
                }

                redMusic = remainingRed;
            }

            var suppressedRubrics = ImmutableArray.CreateBuilder<PixelRect>();
            if (enableStructureConstraints && blackMusic.Count >= 4)
            {
                var (filteredBlack, rubricRects) = FilterInlineRubricRuns(blackMusic, lyricComps);
                blackMusic = filteredBlack;
                suppressedRubrics.AddRange(rubricRects);
            }

            // Group red IsonZone CCs horizontally into unified `(X)` indicator candidates.
            var groupedIson = MergeHorizontalGroups(redIson, maxGapX: 10, maxVerticalOverlapGap: 8);

            // Group red MusicZone martyria pairs (red CCs NOT sitting directly above/below a black base neume)
            // so `Δ` + `ö` or stacked `π` + `q` are classified together.
            var groupedRedMusic = enableStructureConstraints
                ? GroupRedMartyriaCandidates(redMusic, blackMusic)
                : redMusic;

            // Group tiny black horizontal dot-pairs (e.g. `time.dipli` or `kentemata` double strokes).
            var groupedBlackMusic = enableStructureConstraints
                ? MergeSmallBlackMarkPairs(blackMusic)
                : blackMusic;

            var baselineY = blackMusic.Count > 0
                ? Median(blackMusic.Select(static c => c.CentroidY))
                : musicUnion.CenterY;

            var musicScalePx = EstimateMusicScalePx(blackMusic, musicUnion);

            double? lyricBaselineY = null;
            double? lyricCapHeightPx = null;
            if (lyricComps.Count > 0 && lyricUnion is { } lu)
            {
                var tallest = lyricComps.OrderByDescending(static c => c.Bounds.Height).Take(Math.Max(1, lyricComps.Count / 3)).ToList();
                lyricCapHeightPx = Math.Max(8.0, Median(tallest.Select(static c => (double)c.Bounds.Height)));
                lyricBaselineY = Percentile(lyricComps.Select(static c => (double)(c.Bounds.MaxY + 1)).ToList(), 0.78);
                if (lyricBaselineY > lu.MaxY + 1)
                {
                    lyricBaselineY = lu.MaxY + 1;
                }
            }

            var isonZoneMaxY = groupedIson.Count > 0
                ? groupedIson.Max(static c => c.Bounds.MaxY) + 2
                : musicUnion.MinY;

            lines.Add(new SegmentedChantLine(
                lineIndex++,
                musicUnion,
                lyricUnion,
                isonZoneMaxY,
                baselineY,
                musicScalePx,
                lyricBaselineY,
                lyricCapHeightPx,
                groupedBlackMusic.OrderBy(static c => c.Bounds.MinX).ToImmutableArray(),
                groupedRedMusic.OrderBy(static c => c.Bounds.MinX).ToImmutableArray(),
                groupedIson.OrderBy(static c => c.Bounds.MinX).ToImmutableArray(),
                lyricComps.OrderBy(static c => c.Bounds.MinX).ToImmutableArray(),
                suppressedRubrics.ToImmutable()));
        }

        return lines.ToImmutable();
    }

    private static ImmutableArray<ConnectedComponent> ExtractConnectedComponents(
        PixelMask mask,
        bool enableColorSeparation,
        int maxComponentsPerImage)
    {
        var w = mask.Width;
        var h = mask.Height;
        var visited = new bool[w * h];
        var queue = new int[w * h];
        var result = new List<ConnectedComponent>();
        var nextId = 0;

        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var start = (y * w) + x;
                if (visited[start] || mask.Ink[start] <= InkThreshold)
                {
                    continue;
                }

                var targetRed = enableColorSeparation && mask.IsRed[start];
                var head = 0;
                var tail = 0;
                queue[tail++] = start;
                visited[start] = true;

                var minX = x;
                var minY = y;
                var maxX = x;
                var maxY = y;
                double sumX = 0;
                double sumY = 0;
                var indices = new List<int>(64);

                while (head < tail)
                {
                    var cur = queue[head++];
                    var cx = cur % w;
                    var cy = cur / w;
                    indices.Add(cur);
                    sumX += cx;
                    sumY += cy;
                    if (cx < minX)
                    {
                        minX = cx;
                    }

                    if (cy < minY)
                    {
                        minY = cy;
                    }

                    if (cx > maxX)
                    {
                        maxX = cx;
                    }

                    if (cy > maxY)
                    {
                        maxY = cy;
                    }

                    for (var dy = -1; dy <= 1; dy++)
                    {
                        var ny = cy + dy;
                        if ((uint)ny >= (uint)h)
                        {
                            continue;
                        }

                        for (var dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0)
                            {
                                continue;
                            }

                            var nx = cx + dx;
                            if ((uint)nx >= (uint)w)
                            {
                                continue;
                            }

                            var nIdx = (ny * w) + nx;
                            if (visited[nIdx] || mask.Ink[nIdx] <= InkThreshold)
                            {
                                continue;
                            }

                            if (enableColorSeparation && mask.IsRed[nIdx] != targetRed)
                            {
                                continue;
                            }

                            visited[nIdx] = true;
                            queue[tail++] = nIdx;
                        }
                    }
                }

                if (indices.Count < MinComponentPixels)
                {
                    continue;
                }

                result.Add(new ConnectedComponent(
                    nextId++,
                    new PixelRect(minX, minY, maxX, maxY),
                    targetRed,
                    indices.Count,
                    [.. indices],
                    sumX / indices.Count,
                    sumY / indices.Count));
            }
        }

        if (result.Count > maxComponentsPerImage)
        {
            result = result
                .OrderByDescending(static c => c.PixelCount)
                .Take(maxComponentsPerImage)
                .ToList();
        }

        return [.. result];
    }

    private sealed record HorizontalStrip(PixelRect Bounds, List<ConnectedComponent> Components);

    private enum StripKind
    {
        IsonTop = 0,
        Music = 1,
        Lyric = 2,
    }

    private static List<HorizontalStrip> BuildHorizontalStrips(ImmutableArray<ConnectedComponent> components, int gapThresholdPx)
    {
        var sorted = components.OrderBy(static c => c.Bounds.MinY).ToList();
        var strips = new List<HorizontalStrip>();

        foreach (var comp in sorted)
        {
            if (strips.Count == 0 || comp.Bounds.MinY - strips[^1].Bounds.MaxY > gapThresholdPx)
            {
                strips.Add(new HorizontalStrip(comp.Bounds, [comp]));
            }
            else
            {
                var last = strips[^1];
                last.Components.Add(comp);
                strips[^1] = new HorizontalStrip(PixelRect.Union(last.Bounds, comp.Bounds), last.Components);
            }
        }

        return strips;
    }

    private static List<HorizontalStrip> SplitBridgedMusicAndLyricStrips(
        List<HorizontalStrip> strips,
        bool enableColorSeparation)
    {
        if (!enableColorSeparation)
        {
            return strips;
        }

        var output = new List<HorizontalStrip>(strips.Count);
        foreach (var strip in strips)
        {
            // Only inspect strips containing both black and red ink that are tall enough to hold music + lyrics.
            if (strip.Bounds.Height < 70 || !strip.Components.Any(static c => c.IsRed))
            {
                output.Add(strip);
                continue;
            }

            // Compute horizontal strips using ONLY black components inside this band.
            var blackComps = strip.Components.Where(static c => !c.IsRed).ToImmutableArray();
            if (blackComps.Length < 4)
            {
                output.Add(strip);
                continue;
            }

            var blackStrips = BuildHorizontalStrips(blackComps, gapThresholdPx: 4);
            if (blackStrips.Count < 2)
            {
                output.Add(strip);
                continue;
            }

            var lastBlack = blackStrips[^1];
            if (ClassifyStrip(lastBlack, enableColorSeparation) != StripKind.Lyric)
            {
                output.Add(strip);
                continue;
            }

            // Separate the lower black lyric strip from the upper music + red components.
            var lyricIds = lastBlack.Components.Select(static c => c.Id).ToHashSet();
            var upperComps = strip.Components.Where(c => !lyricIds.Contains(c.Id)).ToList();
            if (upperComps.Count == 0)
            {
                output.Add(strip);
                continue;
            }

            output.Add(new HorizontalStrip(ComputeUnion(upperComps), upperComps));
            output.Add(lastBlack);
        }

        return output;
    }

    private static StripKind ClassifyStrip(HorizontalStrip strip, bool enableColorSeparation)
    {
        var hasBlack = strip.Components.Any(static c => !c.IsRed);
        var hasRed = strip.Components.Any(static c => c.IsRed);

        if (enableColorSeparation && hasRed && !hasBlack && strip.Bounds.Height <= 24)
        {
            return StripKind.IsonTop;
        }

        if (!hasRed && strip.Components.Count >= 2)
        {
            var medianW = Median(strip.Components.Select(static c => (double)c.Bounds.Width));
            var medianH = Median(strip.Components.Select(static c => (double)c.Bounds.Height));
            var wideRatio = strip.Components.Count(static c => c.Bounds.Width >= 34 && c.Bounds.Width / (double)c.Bounds.Height >= 2.2) / (double)strip.Components.Count;
            if (wideRatio < 0.25 && medianW <= 20.0 && medianH <= 26.0)
            {
                return StripKind.Lyric;
            }
        }

        return StripKind.Music;
    }

    private static (List<ConnectedComponent> Filtered, List<PixelRect> Rubrics) FilterInlineRubricRuns(
        List<ConnectedComponent> blackMusic,
        List<ConnectedComponent> lyricComps)
    {
        var sorted = blackMusic.OrderBy(static c => c.Bounds.MinX).ToList();
        var toRemove = new HashSet<int>();
        var rubrics = new List<PixelRect>();

        var run = new List<ConnectedComponent>();
        void FlushRun()
        {
            if (run.Count >= 4)
            {
                var union = ComputeUnion(run);
                var hasLyricBelow = lyricComps.Any(l => l.Bounds.MaxX >= union.MinX && l.Bounds.MinX <= union.MaxX);
                var maxW = run.Max(static c => c.Bounds.Width);
                var medH = Median(run.Select(static c => (double)c.Bounds.Height));
                if (!hasLyricBelow && maxW <= 22 && medH <= 26)
                {
                    foreach (var c in run)
                    {
                        toRemove.Add(c.Id);
                    }

                    rubrics.Add(union);
                }
            }

            run.Clear();
        }

        foreach (var c in sorted)
        {
            var isTextSized = c.Bounds.Width <= 20 && c.Bounds.Height <= 24 && (c.Bounds.Width / (double)c.Bounds.Height) < 2.2;
            if (!isTextSized)
            {
                FlushRun();
                continue;
            }

            if (run.Count == 0 || c.Bounds.MinX - run[^1].Bounds.MaxX <= 10)
            {
                run.Add(c);
            }
            else
            {
                FlushRun();
                run.Add(c);
            }
        }

        FlushRun();
        var filtered = blackMusic.Where(c => !toRemove.Contains(c.Id)).ToList();
        return (filtered, rubrics);
    }

    private static List<ConnectedComponent> GroupRedMartyriaCandidates(
        List<ConnectedComponent> redMusic,
        List<ConnectedComponent> blackMusic)
    {
        if (redMusic.Count <= 1)
        {
            return redMusic;
        }

        // Red marks sitting directly overlapping horizontally with a black base neume are attached components (fthora/korona), not martyrias.
        var attached = new List<ConnectedComponent>();
        var standaloneRed = new List<ConnectedComponent>();

        foreach (var rc in redMusic)
        {
            var overlapsBlack = blackMusic.Any(bc =>
                rc.Bounds.CenterX >= bc.Bounds.MinX - 8
                && rc.Bounds.CenterX <= bc.Bounds.MaxX + 8
                && rc.Bounds.MaxY <= bc.Bounds.MaxY + 20);

            if (overlapsBlack)
            {
                attached.Add(rc);
            }
            else
            {
                standaloneRed.Add(rc);
            }
        }

        var mergedMartyrias = MergeHorizontalGroups(standaloneRed, maxGapX: 20, maxVerticalOverlapGap: 36);
        mergedMartyrias.AddRange(attached);
        return mergedMartyrias;
    }

    private static List<ConnectedComponent> MergeSmallBlackMarkPairs(List<ConnectedComponent> blackMusic)
    {
        var tiny = blackMusic.Where(static c => c.Bounds.Width <= 12 && c.Bounds.Height <= 12).OrderBy(static c => c.Bounds.MinX).ToList();
        if (tiny.Count < 2)
        {
            return blackMusic;
        }

        var mergedIds = new HashSet<int>();
        var additions = new List<ConnectedComponent>();

        for (var i = 0; i < tiny.Count - 1; i++)
        {
            var a = tiny[i];
            if (mergedIds.Contains(a.Id))
            {
                continue;
            }

            var b = tiny[i + 1];
            if (mergedIds.Contains(b.Id))
            {
                continue;
            }

            var gapX = b.Bounds.MinX - a.Bounds.MaxX;
            var dy = Math.Abs(a.CentroidY - b.CentroidY);
            if (gapX is >= -2 and <= 10 && dy <= 5.0)
            {
                mergedIds.Add(a.Id);
                mergedIds.Add(b.Id);
                additions.Add(MergeComponents(a, b));
            }
        }

        if (additions.Count == 0)
        {
            return blackMusic;
        }

        var output = blackMusic.Where(c => !mergedIds.Contains(c.Id)).ToList();
        output.AddRange(additions);
        return output;
    }

    private static List<ConnectedComponent> MergeHorizontalGroups(
        List<ConnectedComponent> items,
        int maxGapX,
        int maxVerticalOverlapGap)
    {
        if (items.Count <= 1)
        {
            return [.. items];
        }

        var sorted = items.OrderBy(static c => c.Bounds.MinX).ToList();
        var result = new List<ConnectedComponent>();
        var current = sorted[0];

        for (var i = 1; i < sorted.Count; i++)
        {
            var next = sorted[i];
            var gapX = next.Bounds.MinX - current.Bounds.MaxX;
            var gapY = Math.Max(0, Math.Max(current.Bounds.MinY, next.Bounds.MinY) - Math.Min(current.Bounds.MaxY, next.Bounds.MaxY));
            if (gapX <= maxGapX && gapY <= maxVerticalOverlapGap)
            {
                current = MergeComponents(current, next);
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }

        result.Add(current);
        return result;
    }

    private static ConnectedComponent MergeComponents(ConnectedComponent a, ConnectedComponent b)
    {
        var totalPixels = a.PixelCount + b.PixelCount;
        var indices = new int[a.PixelIndices.Length + b.PixelIndices.Length];
        a.PixelIndices.CopyTo(indices, 0);
        b.PixelIndices.CopyTo(indices, a.PixelIndices.Length);

        return new ConnectedComponent(
            a.Id,
            PixelRect.Union(a.Bounds, b.Bounds),
            a.IsRed && b.IsRed,
            totalPixels,
            indices,
            ((a.CentroidX * a.PixelCount) + (b.CentroidX * b.PixelCount)) / totalPixels,
            ((a.CentroidY * a.PixelCount) + (b.CentroidY * b.PixelCount)) / totalPixels);
    }

    private static double EstimateMusicScalePx(List<ConnectedComponent> blackMusic, PixelRect musicUnion)
    {
        if (blackMusic.Count == 0)
        {
            return Math.Clamp(musicUnion.Height, 24.0, 72.0);
        }

        var widest = blackMusic.Select(static c => (double)c.Bounds.Width).OrderByDescending(static x => x).Take(Math.Max(1, blackMusic.Count / 2)).ToList();
        return Math.Clamp(Median(widest), 32.0, 80.0);
    }

    private static PixelRect ComputeUnion(List<ConnectedComponent> items)
    {
        var u = items[0].Bounds;
        for (var i = 1; i < items.Count; i++)
        {
            u = PixelRect.Union(u, items[i].Bounds);
        }

        return u;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(static x => x).ToList();
        if (sorted.Count == 0)
        {
            return 0.0;
        }

        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) * 0.5;
    }

    private static double Percentile(List<double> values, double p)
    {
        if (values.Count == 0)
        {
            return 0.0;
        }

        values.Sort();
        var idx = Math.Clamp((int)Math.Round((values.Count - 1) * p), 0, values.Count - 1);
        return values[idx];
    }
}
