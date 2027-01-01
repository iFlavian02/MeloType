using System.Collections.Immutable;
using ByzWrite.Core.Catalog;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Stage 2: Template-based detection and classification combining ZNCC, soft-IoU,
/// aspect-ratio similarity, and scale similarity against editor-derived synthetic templates.
/// </summary>
internal sealed class ByzantineSymbolClassifier
{
    private readonly SyntheticGlyphTemplateBank _bank;

    public ByzantineSymbolClassifier(SyntheticGlyphTemplateBank bank)
    {
        ArgumentNullException.ThrowIfNull(bank);
        _bank = bank;
    }

    public ClassifiedSymbol Classify(
        PixelMask mask,
        ConnectedComponent component,
        TemplateDomain[] allowedDomains,
        bool enableColorSeparation,
        double unknownConfidenceThreshold,
        double? referenceScaleWidthPx = null)
    {
        var feat = SyntheticGlyphTemplateBank.RasterizeNormalized24x24(
            mask.Ink,
            mask.Width,
            mask.Height,
            component.Bounds,
            component.PixelIndices);

        if (feat is null)
        {
            return new ClassifiedSymbol(component, null, 0.0, 0.0, true, "empty-or-blank-component");
        }

        var (norm, binary, _, w, h) = feat.Value;
        var aspect = w / (double)Math.Max(1, h);

        GlyphTemplate? best = null;
        var bestScore = double.NegativeInfinity;
        var secondScore = double.NegativeInfinity;

        foreach (var template in _bank.NotationTemplates)
        {
            if (Array.IndexOf(allowedDomains, template.Domain) < 0)
            {
                continue;
            }

            if (enableColorSeparation)
            {
                if (component.IsRed && !template.IsRubricRed)
                {
                    continue;
                }

                if (!component.IsRed && template.IsRubricRed && template.Domain is TemplateDomain.Martyria or TemplateDomain.IsonIndicator)
                {
                    continue;
                }
            }

            var score = ScoreTemplate(norm, binary, aspect, w, h, template, referenceScaleWidthPx);
            if (score > bestScore)
            {
                if (best is null || best.SignId != template.SignId || best.SecondarySignId != template.SecondarySignId)
                {
                    secondScore = bestScore;
                }

                bestScore = score;
                best = template;
            }
            else if ((best is null || best.SignId != template.SignId || best.SecondarySignId != template.SecondarySignId)
                     && score > secondScore)
            {
                secondScore = score;
            }
        }

        if (best is null || bestScore <= 0.0)
        {
            return new ClassifiedSymbol(component, null, 0.0, 0.0, true, "no-matching-template");
        }

        var confidence = Math.Clamp(bestScore, 0.0, 1.0);
        var margin = double.IsFinite(secondScore) ? Math.Max(0.0, confidence - Math.Clamp(secondScore, 0.0, 1.0)) : confidence;
        var isUnknown = confidence < unknownConfidenceThreshold;

        return new ClassifiedSymbol(
            component,
            best,
            confidence,
            margin,
            isUnknown,
            isUnknown ? "low-confidence-below-threshold" : null);
    }

    public ClassifiedSymbol? TryMatchCompoundRect(
        PixelMask mask,
        PixelRect combinedBounds,
        int[] combinedIndices,
        bool enableColorSeparation,
        double minConfidence)
    {
        var feat = SyntheticGlyphTemplateBank.RasterizeNormalized24x24(
            mask.Ink,
            mask.Width,
            mask.Height,
            combinedBounds,
            combinedIndices);
        if (feat is null)
        {
            return null;
        }

        var (norm, binary, _, w, h) = feat.Value;
        var aspect = w / (double)Math.Max(1, h);

        GlyphTemplate? best = null;
        var bestScore = double.NegativeInfinity;
        var secondScore = double.NegativeInfinity;

        foreach (var template in _bank.NotationTemplates)
        {
            if (template.Domain != TemplateDomain.BaseNeume || template.Category != SignCategory.IntervalCompound)
            {
                continue;
            }

            if (enableColorSeparation && template.IsRubricRed)
            {
                continue;
            }

            var score = ScoreTemplate(norm, binary, aspect, w, h, template, referenceScaleWidthPx: null);
            if (score > bestScore)
            {
                if (best is null || best.SignId != template.SignId)
                {
                    secondScore = bestScore;
                }

                bestScore = score;
                best = template;
            }
            else if ((best is null || best.SignId != template.SignId) && score > secondScore)
            {
                secondScore = score;
            }
        }

        if (best is null || bestScore < minConfidence)
        {
            return null;
        }

        var fakeComp = new ConnectedComponent(
            -1,
            combinedBounds,
            IsRed: false,
            combinedIndices.Length,
            combinedIndices,
            combinedBounds.CenterX,
            combinedBounds.CenterY);

        var conf = Math.Clamp(bestScore, 0.0, 1.0);
        var margin = double.IsFinite(secondScore) ? Math.Max(0.0, conf - Math.Clamp(secondScore, 0.0, 1.0)) : conf;
        return new ClassifiedSymbol(fakeComp, best, conf, margin, false, null);
    }

    private static double ScoreTemplate(
        float[] sampleNorm,
        bool[] sampleBin,
        double sampleAspect,
        int sampleW,
        int sampleH,
        GlyphTemplate template,
        double? referenceScaleWidthPx)
    {
        // Zero-mean normalized cross-correlation (already unit-norm vectors -> dot product in [-1, 1]).
        double dot = 0.0;
        var intersection = 0;
        var union = 0;
        var tNorm = template.Normalized24x24;
        var tBin = template.Binary24x24;

        for (var i = 0; i < sampleNorm.Length; i++)
        {
            dot += sampleNorm[i] * tNorm[i];
            var sb = sampleBin[i];
            var tb = tBin[i];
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

        // Aspect ratio similarity (log-space Gaussian so 2:1 vs 1:2 is penalized cleanly).
        var logAspectDiff = Math.Log(Math.Max(0.05, sampleAspect) / Math.Max(0.05, template.AspectRatio));
        var aspectSim = Math.Exp(-(logAspectDiff * logAspectDiff) / (2.0 * 0.65 * 0.65));

        // Mild scale similarity against canonical template dimensions.
        var scaleFactor = referenceScaleWidthPx is > 16.0 ? Math.Clamp(referenceScaleWidthPx.Value / 58.0, 0.65, 1.65) : 1.0;
        var expectedW = template.CanonicalWidthPx * scaleFactor;
        var expectedH = template.CanonicalHeightPx * scaleFactor;
        var logW = Math.Log(Math.Max(1.0, sampleW) / Math.Max(1.0, expectedW));
        var logH = Math.Log(Math.Max(1.0, sampleH) / Math.Max(1.0, expectedH));
        var sizeSim = Math.Exp(-((logW * logW) + (logH * logH)) / (2.0 * 0.9 * 0.9));

        return (0.50 * zncc) + (0.28 * iou) + (0.14 * aspectSim) + (0.08 * sizeSim);
    }
}
