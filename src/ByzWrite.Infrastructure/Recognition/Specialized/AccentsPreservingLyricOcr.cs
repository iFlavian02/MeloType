using System.Collections.Immutable;
using System.Text;
using ByzWrite.Core.Contracts;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Stage 4: Accents-preserving RO/EL syllable OCR using bundled Unicode font templates
/// with relative baseline metrics and per-syllable script coherence (Greek vs Latin).
/// Strictly normalizes output via <see cref="RecognitionTextNormalizer.NormalizePrimary"/>.
/// </summary>
internal sealed class AccentsPreservingLyricOcr
{
    private readonly SyntheticGlyphTemplateBank _bank;

    public AccentsPreservingLyricOcr(SyntheticGlyphTemplateBank bank)
    {
        ArgumentNullException.ThrowIfNull(bank);
        _bank = bank;
    }

    public ImmutableArray<ResolvedClusterCandidate> AssignLyricsToClusters(
        PixelMask mask,
        SegmentedChantLine line,
        ImmutableArray<ResolvedClusterCandidate> clusters,
        ImmutableArray<string> languages)
    {
        if (clusters.IsEmpty || line.LyricComponents.IsEmpty || _bank.TextTemplates.IsEmpty)
        {
            return clusters;
        }

        var baselineY = line.LyricBaselineY ?? (line.LyricBandBounds?.MaxY ?? 0);
        var capHeightPx = Math.Max(8.0, line.LyricCapHeightPx ?? 16.0);

        var allowRo = languages.IsDefaultOrEmpty || languages.Any(static l => l.StartsWith("ro", StringComparison.OrdinalIgnoreCase));
        var allowEl = languages.IsDefaultOrEmpty || languages.Any(static l => l.StartsWith("el", StringComparison.OrdinalIgnoreCase));

        var syllables = GroupIntoSyllables(line.LyricComponents, capHeightPx);
        var assigned = new string?[clusters.Length];

        foreach (var syllable in syllables)
        {
            var text = RecognizeSyllable(mask, syllable, baselineY, capHeightPx, allowRo, allowEl);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var syllableBounds = ComputeUnion(syllable);
            var bestIdx = -1;
            var bestDist = double.PositiveInfinity;
            for (var i = 0; i < clusters.Length; i++)
            {
                var cx = clusters[i].Bounds.X + (clusters[i].Bounds.Width * 0.5);
                var dist = Math.Abs(syllableBounds.CenterX - cx);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestIdx = i;
                }
            }

            if (bestIdx >= 0 && bestDist <= 90.0)
            {
                assigned[bestIdx] = assigned[bestIdx] is null
                    ? text
                    : RecognitionTextNormalizer.NormalizePrimary($"{assigned[bestIdx]} {text}");
            }
        }

        var builder = ImmutableArray.CreateBuilder<ResolvedClusterCandidate>(clusters.Length);
        for (var i = 0; i < clusters.Length; i++)
        {
            builder.Add(clusters[i] with { Lyrics = assigned[i] });
        }

        return builder.ToImmutable();
    }

    private string RecognizeSyllable(
        PixelMask mask,
        List<ConnectedComponent> components,
        double baselineY,
        double capHeightPx,
        bool allowRo,
        bool allowEl)
    {
        var columns = GroupIntoGraphemeColumns(components);
        if (columns.Count == 0)
        {
            return string.Empty;
        }

        if (allowRo && allowEl)
        {
            // Score whole syllable under Latin vs Greek script coherence to avoid mixing confusable letters ('a'/'α', 'o'/'ο').
            var (latText, latScore) = DecodeColumns(mask, columns, baselineY, capHeightPx, preferGreek: false);
            var (grkText, grkScore) = DecodeColumns(mask, columns, baselineY, capHeightPx, preferGreek: true);
            return grkScore > latScore ? grkText : latText;
        }

        var (text, _) = DecodeColumns(mask, columns, baselineY, capHeightPx, preferGreek: allowEl && !allowRo);
        return text;
    }

    private (string Text, double MeanScore) DecodeColumns(
        PixelMask mask,
        List<List<ConnectedComponent>> columns,
        double baselineY,
        double capHeightPx,
        bool preferGreek)
    {
        var sb = new StringBuilder(columns.Count);
        var scoreSum = 0.0;
        var count = 0;

        foreach (var col in columns)
        {
            var rect = ComputeUnion(col);
            var indices = col.SelectMany(static c => c.PixelIndices).ToArray();
            var feat = SyntheticGlyphTemplateBank.RasterizeNormalized24x24(mask.Ink, mask.Width, mask.Height, rect, indices);
            if (feat is null)
            {
                continue;
            }

            var (norm, binary, _, w, h) = feat.Value;
            var aspect = w / (double)Math.Max(1, h);
            var topRel = (rect.MinY - baselineY) / capHeightPx;
            var botRel = (rect.MaxY + 1 - baselineY) / capHeightPx;
            var widthRatio = w / capHeightPx;
            var heightRatio = h / capHeightPx;

            TextGlyphTemplate? best = null;
            var bestScore = double.NegativeInfinity;

            foreach (var tmpl in _bank.TextTemplates)
            {
                if (!tmpl.IsPunctuationOrHyphen)
                {
                    if (preferGreek && !tmpl.IsGreek)
                    {
                        continue;
                    }

                    if (!preferGreek && !tmpl.IsLatin)
                    {
                        continue;
                    }
                }

                var score = ScoreTextTemplate(norm, binary, aspect, topRel, botRel, widthRatio, heightRatio, tmpl);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = tmpl;
                }
            }

            if (best is not null && bestScore > 0.20)
            {
                sb.Append(best.Grapheme);
                scoreSum += bestScore;
                count++;
            }
        }

        var normalized = RecognitionTextNormalizer.NormalizePrimary(sb.ToString());
        return (normalized, count > 0 ? scoreSum / count : 0.0);
    }

    private static double ScoreTextTemplate(
        float[] norm,
        bool[] binary,
        double aspect,
        double topRel,
        double botRel,
        double widthRatio,
        double heightRatio,
        TextGlyphTemplate tmpl)
    {
        double dot = 0.0;
        var intersection = 0;
        var union = 0;
        for (var i = 0; i < norm.Length; i++)
        {
            dot += norm[i] * tmpl.Normalized24x24[i];
            var sb = binary[i];
            var tb = tmpl.Binary24x24[i];
            if (sb && tb)
            {
                intersection++;
                union++;
            }
            else if (sb || tb)
            {
                union++;
            }
        }

        var zncc = Math.Clamp(dot, 0.0, 1.0);
        var iou = union > 0 ? intersection / (double)union : 0.0;

        var logAspect = Math.Log(Math.Max(0.05, aspect) / Math.Max(0.05, tmpl.AspectRatio));
        var aspectSim = Math.Exp(-(logAspect * logAspect) / (2.0 * 0.55 * 0.55));

        var posDiff = ((topRel - tmpl.TopRelToBaseline) * (topRel - tmpl.TopRelToBaseline))
            + ((botRel - tmpl.BottomRelToBaseline) * (botRel - tmpl.BottomRelToBaseline));
        var posSim = Math.Exp(-posDiff / (2.0 * 0.35 * 0.35));

        var dimDiff = ((widthRatio - tmpl.WidthRatioToCap) * (widthRatio - tmpl.WidthRatioToCap))
            + ((heightRatio - tmpl.HeightRatioToCap) * (heightRatio - tmpl.HeightRatioToCap));
        var dimSim = Math.Exp(-dimDiff / (2.0 * 0.40 * 0.40));

        return (0.42 * zncc) + (0.20 * iou) + (0.14 * aspectSim) + (0.14 * posSim) + (0.10 * dimSim);
    }

    private static List<List<ConnectedComponent>> GroupIntoSyllables(
        ImmutableArray<ConnectedComponent> lyricComponents,
        double capHeightPx)
    {
        var sorted = lyricComponents.OrderBy(static c => c.Bounds.MinX).ToList();
        var syllables = new List<List<ConnectedComponent>>();
        var maxIntraGap = Math.Max(6.0, capHeightPx * 0.58);

        foreach (var comp in sorted)
        {
            if (syllables.Count == 0)
            {
                syllables.Add([comp]);
                continue;
            }

            var current = syllables[^1];
            var currentMaxX = current.Max(static c => c.Bounds.MaxX);
            if (comp.Bounds.MinX - currentMaxX <= maxIntraGap)
            {
                current.Add(comp);
            }
            else
            {
                syllables.Add([comp]);
            }
        }

        return syllables;
    }

    private static List<List<ConnectedComponent>> GroupIntoGraphemeColumns(List<ConnectedComponent> syllable)
    {
        var sorted = syllable.OrderBy(static c => c.Bounds.MinX).ToList();
        var columns = new List<List<ConnectedComponent>>();

        foreach (var comp in sorted)
        {
            var merged = false;
            for (var i = columns.Count - 1; i >= 0; i--)
            {
                var colRect = ComputeUnion(columns[i]);
                var overlapX = Math.Min(colRect.MaxX, comp.Bounds.MaxX) - Math.Max(colRect.MinX, comp.Bounds.MinX) + 1;
                var minW = Math.Min(colRect.Width, comp.Bounds.Width);
                var isSmallDiacritic = comp.Bounds.Height <= 8 && comp.Bounds.Width <= 12;

                // Merge vertically aligned diacritics/comma-below/dots, or upper-left Greek breathing marks next to a capital letter.
                var verticallyAligned = overlapX >= Math.Max(1, minW * 0.25);
                var isGreekCapLeadingMark = isSmallDiacritic
                    && comp.Bounds.MaxY < colRect.CenterY
                    && colRect.Height >= 11
                    && Math.Abs(comp.Bounds.MaxX - colRect.MinX) <= 5;
                var isPreviousLeadingMark = columns[i].All(static c => c.Bounds.Height <= 8 && c.Bounds.Width <= 12)
                    && comp.Bounds.Height >= 11
                    && Math.Abs(colRect.MaxX - comp.Bounds.MinX) <= 5;

                if (verticallyAligned || isGreekCapLeadingMark || isPreviousLeadingMark)
                {
                    columns[i].Add(comp);
                    merged = true;
                    break;
                }
            }

            if (!merged)
            {
                columns.Add([comp]);
            }
        }

        return columns
            .OrderBy(static c => ComputeUnion(c).MinX)
            .ToList();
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
}
