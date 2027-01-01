using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Deterministic, catalog-aware S11.5 comparison evaluator for per-category F1, relation F1,
/// ison/martyria/fthora coverage, correction effort burden, and stratified modality/language breakdowns.
/// </summary>
public static class RecognitionComparisonEvaluator
{
    public const string RelationComponentAttachment = "ComponentAttachment";
    public const string RelationClusterIsonBinding = "ClusterIsonBinding";
    public const string RelationClusterLyricAlignment = "ClusterLyricAlignment";
    public const string RelationMartyriaLinePlacement = "MartyriaLinePlacement";
    public const string RelationAll = "AllRelations";

    // Transparent analytical correction-time proxy weights (seconds per edit operation),
    // explicitly marked AnalyticalEditProxyPendingS116 until measured human timings arrive in S11.6.
    public const double ProxySecondsPerBaseNeumeEdit = 2.5;
    public const double ProxySecondsPerComponentEdit = 1.5;
    public const double ProxySecondsPerMartyriaEdit = 3.0;
    public const double ProxySecondsPerIsonEdit = 2.0;
    public const double ProxySecondsPerLyricSyllableEdit = 2.0;
    public const double ProxySecondsPerUnknownReviewItem = 3.5;

    private static readonly SignCategory[] AllSignCategories = Enum.GetValues<SignCategory>();

    private static readonly CorpusModality[] FixedModalityOrder =
    [
        CorpusModality.PdfDigital,
        CorpusModality.PdfScanned,
        CorpusModality.Photo,
        CorpusModality.ClipboardSnippet,
        CorpusModality.SyntheticRender,
    ];

    private static readonly string[] FixedLanguageStrataOrder = ["ro", "el", "ro+el"];

    public static ImmutableArray<Diagnostic> ValidateComparableSplit(
        CorpusSplit split,
        ImmutableArray<string> expectedRegionIds,
        ImmutableArray<string> candidateRegionIds)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (split is CorpusSplit.Test or CorpusSplit.FrozenFinalS14)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusBlindSplitContaminated,
                $"Fail-closed: provider comparison cannot run on protected blind/frozen split '{split}'.",
                split.ToString()));
            return diagnostics.ToImmutable();
        }

        var expected = expectedRegionIds.IsDefault ? ImmutableArray<string>.Empty : expectedRegionIds;
        var candidate = candidateRegionIds.IsDefault ? ImmutableArray<string>.Empty : candidateRegionIds;

        var expectedSet = new HashSet<string>(expected, StringComparer.Ordinal);
        var candidateSet = new HashSet<string>(candidate, StringComparer.Ordinal);

        if (!expectedSet.SetEquals(candidateSet))
        {
            var missing = expectedSet.Except(candidateSet, StringComparer.Ordinal).OrderBy(static x => x, StringComparer.Ordinal).ToList();
            var extra = candidateSet.Except(expectedSet, StringComparer.Ordinal).OrderBy(static x => x, StringComparer.Ordinal).ToList();
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ComparisonNonComparableSplit,
                $"Non-comparable region sets for split '{split}'. Missing: [{string.Join(", ", missing)}]; Extra: [{string.Join(", ", extra)}].",
                split.ToString()));
        }

        return diagnostics.ToImmutable();
    }

    public static DetailedSampleEvaluation EvaluateDetailedSample(
        string regionId,
        string sourceId,
        CorpusSplit split,
        CorpusModality modality,
        ImmutableArray<string> languages,
        OnlineTransferEligibility onlineEligibility,
        string musicFontFamily,
        BaselineSampleStatus status,
        bool transferAttempted,
        bool isSchemaValid,
        bool isCatalogValid,
        double elapsedMs,
        decimal? estimatedCostUsd,
        TranscriptionProposal? predicted,
        TranscriptionProposal? reference,
        NotationCatalog catalog,
        double? measuredHumanSeconds = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var normalizedLanguages = ImmutableArrayEquality.Normalize(languages);

        if (predicted is null || !isSchemaValid || !isCatalogValid || reference is null)
        {
            var unusableCorrectness = new SampleCorrectnessMetrics(
                GroundTruthAvailable: false,
                BaseNeumeSequence: null,
                ComponentAttachments: null,
                Fthoras: null,
                Martyrias: null,
                IsonChanges: null,
                Lyrics: null,
                FragmentExactMatch: null);

            var timeSource = measuredHumanSeconds.HasValue
                ? CorrectionTimeSource.MeasuredHumanTiming
                : CorrectionTimeSource.NoneUnusableProposal;

            return new DetailedSampleEvaluation(
                regionId,
                sourceId,
                split,
                modality,
                normalizedLanguages,
                onlineEligibility,
                musicFontFamily,
                status,
                transferAttempted,
                isSchemaValid,
                isCatalogValid,
                elapsedMs,
                estimatedCostUsd,
                predictedUnknownCount: predicted?.Unknowns.Length ?? 0,
                unusableCorrectness,
                categoryMetrics: [],
                relationMetrics: [],
                new CorrectionEffortBreakdown(
                    BaseNeumeSubstitutions: 0,
                    BaseNeumeInsertions: 0,
                    BaseNeumeDeletions: 0,
                    ComponentEdits: 0,
                    MartyriaEdits: 0,
                    IsonEdits: 0,
                    LyricSyllableEdits: 0,
                    LyricPrimaryCharEdits: 0,
                    UnknownReviewItems: predicted?.Unknowns.Length ?? 0,
                    TotalEditOperations: 0,
                    TimeSource: timeSource,
                    EstimatedCorrectionTimeProxySeconds: null,
                    MeasuredHumanCorrectionTimeSeconds: measuredHumanSeconds));
        }

        var correctness = RecognitionProposalEvaluator.Evaluate(predicted, reference);
        var refLines = reference.Lines.OrderBy(static l => l.LineIndex).ToList();
        var hypLines = predicted.Lines.OrderBy(static l => l.LineIndex).ToList();
        var refClusters = refLines.SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex)).ToList();
        var hypClusters = hypLines.SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex)).ToList();

        var alignedPairs = AlignClusters(
            refClusters.Select(static c => c.BaseSignId.Value).ToList(),
            hypClusters.Select(static c => c.BaseSignId.Value).ToList());

        var categoryMetrics = ComputeCategoryMetrics(refLines, hypLines, catalog);
        var relationMetrics = ComputeRelationMetrics(refLines, hypLines, refClusters, hypClusters, alignedPairs);

        var baseSeq = correctness.BaseNeumeSequence!;
        var compRel = relationMetrics.First(static r => r.RelationKind == RelationComponentAttachment);
        var isonRel = relationMetrics.First(static r => r.RelationKind == RelationClusterIsonBinding);
        var lyricRel = relationMetrics.First(static r => r.RelationKind == RelationClusterLyricAlignment);
        var martRel = relationMetrics.First(static r => r.RelationKind == RelationMartyriaLinePlacement);

        var compEdits = (compRel.ReferenceCount - compRel.TruePositives) + (compRel.HypothesisCount - compRel.TruePositives);
        var martEdits = (martRel.ReferenceCount - martRel.TruePositives) + (martRel.HypothesisCount - martRel.TruePositives);
        var isonEdits = (isonRel.ReferenceCount - isonRel.TruePositives) + (isonRel.HypothesisCount - isonRel.TruePositives);
        var lyricSyllableEdits = (lyricRel.ReferenceCount - lyricRel.TruePositives) + (lyricRel.HypothesisCount - lyricRel.TruePositives);
        var lyricCharEdits = correctness.Lyrics?.PrimaryEditDistance ?? 0;
        var unknownItems = predicted.Unknowns.Length;

        var totalEdits = baseSeq.Substitutions + baseSeq.Insertions + baseSeq.Deletions
            + compEdits + martEdits + isonEdits + lyricSyllableEdits + unknownItems;

        var proxySeconds =
            ((baseSeq.Substitutions + baseSeq.Insertions + baseSeq.Deletions) * ProxySecondsPerBaseNeumeEdit)
            + (compEdits * ProxySecondsPerComponentEdit)
            + (martEdits * ProxySecondsPerMartyriaEdit)
            + (isonEdits * ProxySecondsPerIsonEdit)
            + (lyricSyllableEdits * ProxySecondsPerLyricSyllableEdit)
            + (unknownItems * ProxySecondsPerUnknownReviewItem);

        var effortSource = measuredHumanSeconds.HasValue
            ? CorrectionTimeSource.MeasuredHumanTiming
            : CorrectionTimeSource.AnalyticalEditProxyPendingS116;

        return new DetailedSampleEvaluation(
            regionId,
            sourceId,
            split,
            modality,
            normalizedLanguages,
            onlineEligibility,
            musicFontFamily,
            status,
            transferAttempted,
            isSchemaValid,
            isCatalogValid,
            elapsedMs,
            estimatedCostUsd,
            unknownItems,
            correctness,
            categoryMetrics,
            relationMetrics,
            new CorrectionEffortBreakdown(
                BaseNeumeSubstitutions: baseSeq.Substitutions,
                BaseNeumeInsertions: baseSeq.Insertions,
                BaseNeumeDeletions: baseSeq.Deletions,
                ComponentEdits: compEdits,
                MartyriaEdits: martEdits,
                IsonEdits: isonEdits,
                LyricSyllableEdits: lyricSyllableEdits,
                LyricPrimaryCharEdits: lyricCharEdits,
                UnknownReviewItems: unknownItems,
                TotalEditOperations: totalEdits,
                TimeSource: effortSource,
                EstimatedCorrectionTimeProxySeconds: proxySeconds,
                MeasuredHumanCorrectionTimeSeconds: measuredHumanSeconds));
    }

    public static ImmutableArray<SignCategoryMetrics> AggregateCategoryMetrics(
        ImmutableArray<DetailedSampleEvaluation> samples)
    {
        var evaluated = samples.IsDefault
            ? []
            : samples.Where(static s => s.Correctness.GroundTruthAvailable).ToList();

        var builder = ImmutableArray.CreateBuilder<SignCategoryMetrics>(AllSignCategories.Length);
        foreach (var cat in AllSignCategories)
        {
            int refCount = 0, hypCount = 0, tp = 0;
            foreach (var sample in evaluated)
            {
                var row = sample.CategoryMetrics.FirstOrDefault(m => m.Category == cat);
                if (row is null)
                {
                    continue;
                }

                refCount += row.ReferenceCount;
                hypCount += row.HypothesisCount;
                tp += row.TruePositives;
            }

            builder.Add(BuildCategoryMetrics(cat, refCount, hypCount, tp));
        }

        return builder.ToImmutable();
    }

    public static ImmutableArray<RelationMetrics> AggregateRelationMetrics(
        ImmutableArray<DetailedSampleEvaluation> samples)
    {
        var evaluated = samples.IsDefault
            ? []
            : samples.Where(static s => s.Correctness.GroundTruthAvailable).ToList();

        string[] kinds =
        [
            RelationComponentAttachment,
            RelationClusterIsonBinding,
            RelationClusterLyricAlignment,
            RelationMartyriaLinePlacement,
        ];

        var builder = ImmutableArray.CreateBuilder<RelationMetrics>(kinds.Length + 1);
        int allRef = 0, allHyp = 0, allTp = 0;

        foreach (var kind in kinds)
        {
            int refCount = 0, hypCount = 0, tp = 0;
            foreach (var sample in evaluated)
            {
                var row = sample.RelationMetrics.FirstOrDefault(r => string.Equals(r.RelationKind, kind, StringComparison.Ordinal));
                if (row is null)
                {
                    continue;
                }

                refCount += row.ReferenceCount;
                hypCount += row.HypothesisCount;
                tp += row.TruePositives;
            }

            allRef += refCount;
            allHyp += hypCount;
            allTp += tp;
            builder.Add(BuildRelationMetrics(kind, refCount, hypCount, tp));
        }

        builder.Add(BuildRelationMetrics(RelationAll, allRef, allHyp, allTp));
        return builder.ToImmutable();
    }

    public static ImmutableArray<SpecialFeatureCoverageMetrics> ComputeSpecialFeatureCoverage(
        ImmutableArray<DetailedSampleEvaluation> samples,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var evaluated = samples.IsDefault
            ? []
            : samples.Where(static s => s.Correctness.GroundTruthAvailable).ToList();

        return
        [
            BuildFeatureCoverage(
                "Ison",
                evaluated,
                static s => s.Correctness.IsonChanges,
                SignCategory.IsonIndicator,
                catalog),
            BuildFeatureCoverage(
                "Martyria",
                evaluated,
                static s => s.Correctness.Martyrias,
                SignCategory.Martyria,
                catalog),
            BuildFeatureCoverage(
                "Fthora",
                evaluated,
                static s => s.Correctness.Fthoras,
                SignCategory.Fthora,
                catalog),
        ];
    }

    public static CorrectionEffortBreakdown AggregateCorrectionEffort(
        ImmutableArray<DetailedSampleEvaluation> samples)
    {
        var evaluated = samples.IsDefault
            ? []
            : samples.Where(static s => s.Correctness.GroundTruthAvailable).ToList();

        if (evaluated.Count == 0)
        {
            return new CorrectionEffortBreakdown(
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                CorrectionTimeSource.NoneUnusableProposal,
                EstimatedCorrectionTimeProxySeconds: null,
                MeasuredHumanCorrectionTimeSeconds: null);
        }

        int sub = 0, ins = 0, del = 0, comp = 0, mart = 0, ison = 0, lyrSyl = 0, lyrChr = 0, unk = 0, total = 0;
        double proxySum = 0.0;
        var hasMeasuredAll = true;
        double measuredSum = 0.0;

        foreach (var sample in evaluated)
        {
            var e = sample.CorrectionEffort;
            sub += e.BaseNeumeSubstitutions;
            ins += e.BaseNeumeInsertions;
            del += e.BaseNeumeDeletions;
            comp += e.ComponentEdits;
            mart += e.MartyriaEdits;
            ison += e.IsonEdits;
            lyrSyl += e.LyricSyllableEdits;
            lyrChr += e.LyricPrimaryCharEdits;
            unk += e.UnknownReviewItems;
            total += e.TotalEditOperations;
            proxySum += e.EstimatedCorrectionTimeProxySeconds ?? 0.0;

            if (e.MeasuredHumanCorrectionTimeSeconds.HasValue)
            {
                measuredSum += e.MeasuredHumanCorrectionTimeSeconds.Value;
            }
            else
            {
                hasMeasuredAll = false;
            }
        }

        return new CorrectionEffortBreakdown(
            sub, ins, del, comp, mart, ison, lyrSyl, lyrChr, unk, total,
            hasMeasuredAll ? CorrectionTimeSource.MeasuredHumanTiming : CorrectionTimeSource.AnalyticalEditProxyPendingS116,
            proxySum,
            hasMeasuredAll ? measuredSum : null);
    }

    public static ImmutableArray<StratumBreakdownRow> BuildModalityStrata(
        ImmutableArray<DetailedSampleEvaluation> samples,
        ImmutableArray<CorpusRegionRecord> corpusRegions)
    {
        var normalizedSamples = samples.IsDefault ? ImmutableArray<DetailedSampleEvaluation>.Empty : samples;
        var normalizedCorpus = corpusRegions.IsDefault ? ImmutableArray<CorpusRegionRecord>.Empty : corpusRegions;
        var builder = ImmutableArray.CreateBuilder<StratumBreakdownRow>(FixedModalityOrder.Length);

        foreach (var modality in FixedModalityOrder)
        {
            var corpusCount = normalizedCorpus.Count(r => r.Modality == modality);
            var subset = normalizedSamples.Where(s => s.Modality == modality).ToImmutableArray();
            builder.Add(BuildStratumRow("Modality", modality.ToString(), corpusCount, subset));
        }

        return builder.ToImmutable();
    }

    public static ImmutableArray<StratumBreakdownRow> BuildLanguageStrata(
        ImmutableArray<DetailedSampleEvaluation> samples,
        ImmutableArray<CorpusRegionRecord> corpusRegions)
    {
        var normalizedSamples = samples.IsDefault ? ImmutableArray<DetailedSampleEvaluation>.Empty : samples;
        var normalizedCorpus = corpusRegions.IsDefault ? ImmutableArray<CorpusRegionRecord>.Empty : corpusRegions;
        var builder = ImmutableArray.CreateBuilder<StratumBreakdownRow>(FixedLanguageStrataOrder.Length);

        foreach (var key in FixedLanguageStrataOrder)
        {
            var corpusCount = normalizedCorpus.Count(r => string.Equals(ClassifyLanguageStratum(r.Languages), key, StringComparison.Ordinal));
            var subset = normalizedSamples
                .Where(s => string.Equals(ClassifyLanguageStratum(s.Languages), key, StringComparison.Ordinal))
                .ToImmutableArray();
            builder.Add(BuildStratumRow("Language", key, corpusCount, subset));
        }

        return builder.ToImmutable();
    }

    public static ImmutableArray<StratumBreakdownRow> BuildCorpusStrataOverview(
        ImmutableArray<CorpusRegionRecord> corpusRegions)
    {
        var normalized = corpusRegions.IsDefault ? ImmutableArray<CorpusRegionRecord>.Empty : corpusRegions;
        var builder = ImmutableArray.CreateBuilder<StratumBreakdownRow>();

        foreach (var split in Enum.GetValues<CorpusSplit>())
        {
            var count = normalized.Count(r => r.Split == split);
            builder.Add(BuildCountOnlyRow("Split", split.ToString(), count));
        }

        foreach (var modality in FixedModalityOrder)
        {
            var count = normalized.Count(r => r.Modality == modality);
            builder.Add(BuildCountOnlyRow("Modality", modality.ToString(), count));
        }

        foreach (var key in FixedLanguageStrataOrder)
        {
            var count = normalized.Count(r => string.Equals(ClassifyLanguageStratum(r.Languages), key, StringComparison.Ordinal));
            builder.Add(BuildCountOnlyRow("Language", key, count));
        }

        var otherLangCount = normalized.Count(r => string.Equals(ClassifyLanguageStratum(r.Languages), "other", StringComparison.Ordinal));
        if (otherLangCount > 0)
        {
            builder.Add(BuildCountOnlyRow("Language", "other", otherLangCount));
        }

        var onlineEligible = normalized.Count(static r => r.OnlineEligibility.IsOnlineTransferPermitted());
        var localPrivate = normalized.Count(static r => r.OnlineEligibility == OnlineTransferEligibility.LocalOnlyPrivate);
        var localRestricted = normalized.Count(static r => r.OnlineEligibility == OnlineTransferEligibility.LocalOnlyRestricted);
        builder.Add(BuildCountOnlyRow("Eligibility", "OnlineEligible", onlineEligible));
        builder.Add(BuildCountOnlyRow("Eligibility", "LocalOnlyPrivate", localPrivate));
        builder.Add(BuildCountOnlyRow("Eligibility", "LocalOnlyRestricted", localRestricted));

        return builder.ToImmutable();
    }

    public static string ClassifyLanguageStratum(ImmutableArray<string> languages)
    {
        if (languages.IsDefaultOrEmpty)
        {
            return "other";
        }

        var hasRo = languages.Any(static l => string.Equals(l, "ro", StringComparison.OrdinalIgnoreCase));
        var hasEl = languages.Any(static l => string.Equals(l, "el", StringComparison.OrdinalIgnoreCase));

        if (hasRo && hasEl)
        {
            return "ro+el";
        }

        if (hasRo)
        {
            return "ro";
        }

        if (hasEl)
        {
            return "el";
        }

        return "other";
    }

    public static ProviderComparisonEntry BuildProviderEntry(
        string providerId,
        string displayName,
        string runtimeMode,
        string sourceReportPath,
        string modelId,
        BaselineRunSummary overallSummary,
        ImmutableArray<DetailedSampleEvaluation> samples,
        ImmutableArray<CorpusRegionRecord> corpusRegions,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(overallSummary);
        ArgumentNullException.ThrowIfNull(catalog);

        var normalizedSamples = samples.IsDefault ? ImmutableArray<DetailedSampleEvaluation>.Empty : samples;
        var evaluated = normalizedSamples.Where(static s => s.Correctness.GroundTruthAvailable).ToList();

        var catMetrics = AggregateCategoryMetrics(normalizedSamples);
        var relMetrics = AggregateRelationMetrics(normalizedSamples);
        var featureCoverage = ComputeSpecialFeatureCoverage(normalizedSamples, catalog);
        var aggEffort = AggregateCorrectionEffort(normalizedSamples);

        double? meanEdits = null;
        double? meanProxySec = null;
        double? medianProxySec = null;
        double? meanTotalTurnaroundSec = null;
        double? measuredHumanSec = null;

        if (evaluated.Count > 0)
        {
            meanEdits = evaluated.Average(static s => s.CorrectionEffort.TotalEditOperations);
            var proxyValues = evaluated
                .Where(static s => s.CorrectionEffort.EstimatedCorrectionTimeProxySeconds.HasValue)
                .Select(static s => s.CorrectionEffort.EstimatedCorrectionTimeProxySeconds!.Value)
                .OrderBy(static x => x)
                .ToList();

            if (proxyValues.Count > 0)
            {
                meanProxySec = proxyValues.Average();
                medianProxySec = ComputePercentile(proxyValues, 0.50);
                var meanLatSec = evaluated.Average(static s => s.ElapsedMs) / 1000.0;
                meanTotalTurnaroundSec = meanLatSec + meanProxySec.Value;
            }

            if (evaluated.All(static s => s.CorrectionEffort.MeasuredHumanCorrectionTimeSeconds.HasValue))
            {
                measuredHumanSec = evaluated.Sum(static s => s.CorrectionEffort.MeasuredHumanCorrectionTimeSeconds!.Value);
            }
        }

        return new ProviderComparisonEntry(
            providerId,
            displayName,
            runtimeMode,
            sourceReportPath,
            modelId,
            overallSummary,
            catMetrics,
            relMetrics,
            featureCoverage,
            aggEffort,
            meanEdits,
            meanProxySec,
            medianProxySec,
            meanTotalTurnaroundSec,
            measuredHumanSec,
            BuildModalityStrata(normalizedSamples, corpusRegions),
            BuildLanguageStrata(normalizedSamples, corpusRegions),
            normalizedSamples);
    }

    private static StratumBreakdownRow BuildCountOnlyRow(string dimension, string key, int corpusCount)
        => new(
            Dimension: dimension,
            StratumKey: key,
            CorpusRegionCount: corpusCount,
            SplitTargetRegionCount: 0,
            AttemptedCount: 0,
            SchemaValidCount: 0,
            CatalogValidCount: 0,
            GroundTruthEvaluatedCount: 0,
            FragmentExactMatchCount: 0,
            BaseNeumeSequence: null,
            ComponentAttachments: null,
            Fthoras: null,
            Martyrias: null,
            IsonChanges: null,
            AllRelations: null,
            Lyrics: null,
            MeanLatencyMs: null,
            MedianLatencyMs: null,
            P95LatencyMs: null,
            TotalCorrectionEditOperations: null,
            MeanCorrectionEditOperations: null,
            MeanEstimatedCorrectionProxySeconds: null,
            MeasuredHumanCorrectionSeconds: null,
            StatusNote: corpusCount == 0 ? "ZeroSamplesInCorpus" : null);

    private static StratumBreakdownRow BuildStratumRow(
        string dimension,
        string key,
        int corpusCount,
        ImmutableArray<DetailedSampleEvaluation> subset)
    {
        if (subset.IsEmpty)
        {
            return new StratumBreakdownRow(
                Dimension: dimension,
                StratumKey: key,
                CorpusRegionCount: corpusCount,
                SplitTargetRegionCount: 0,
                AttemptedCount: 0,
                SchemaValidCount: 0,
                CatalogValidCount: 0,
                GroundTruthEvaluatedCount: 0,
                FragmentExactMatchCount: 0,
                BaseNeumeSequence: null,
                ComponentAttachments: null,
                Fthoras: null,
                Martyrias: null,
                IsonChanges: null,
                AllRelations: null,
                Lyrics: null,
                MeanLatencyMs: null,
                MedianLatencyMs: null,
                P95LatencyMs: null,
                TotalCorrectionEditOperations: null,
                MeanCorrectionEditOperations: null,
                MeanEstimatedCorrectionProxySeconds: null,
                MeasuredHumanCorrectionSeconds: null,
                StatusNote: "NotMeasured_ZeroSamplesInSplit");
        }

        var attempted = subset.Where(static s => s.TransferAttempted).ToList();
        var schemaValid = subset.Count(static s => s.IsSchemaValid);
        var catalogValid = subset.Count(static s => s.IsCatalogValid);
        var evaluated = subset.Where(static s => s.Correctness.GroundTruthAvailable).ToList();
        var exact = evaluated.Count(static s => s.Correctness.FragmentExactMatch == true);

        SequenceErrorMetrics? aggBase = null;
        PrecisionRecallF1Metrics? aggComp = null;
        PrecisionRecallF1Metrics? aggFthora = null;
        PrecisionRecallF1Metrics? aggMartyria = null;
        PrecisionRecallF1Metrics? aggIson = null;
        RelationMetrics? allRelations = null;
        LyricErrorMetrics? aggLyrics = null;
        int? totalEdits = null;
        double? meanEdits = null;
        double? meanProxySec = null;
        double? measuredHumanSec = null;

        if (evaluated.Count > 0)
        {
            aggBase = AggregateSequence(evaluated.Select(static s => s.Correctness.BaseNeumeSequence));
            aggComp = AggregateF1(evaluated.Select(static s => s.Correctness.ComponentAttachments));
            aggFthora = AggregateF1(evaluated.Select(static s => s.Correctness.Fthoras));
            aggMartyria = AggregateF1(evaluated.Select(static s => s.Correctness.Martyrias));
            aggIson = AggregateF1(evaluated.Select(static s => s.Correctness.IsonChanges));
            allRelations = AggregateRelationMetrics(subset).First(static r => r.RelationKind == RelationAll);
            aggLyrics = AggregateLyrics(evaluated.Select(static s => s.Correctness.Lyrics));
            totalEdits = evaluated.Sum(static s => s.CorrectionEffort.TotalEditOperations);
            meanEdits = evaluated.Average(static s => s.CorrectionEffort.TotalEditOperations);
            meanProxySec = evaluated
                .Where(static s => s.CorrectionEffort.EstimatedCorrectionTimeProxySeconds.HasValue)
                .Select(static s => s.CorrectionEffort.EstimatedCorrectionTimeProxySeconds!.Value)
                .DefaultIfEmpty()
                .Average();

            if (evaluated.All(static s => s.CorrectionEffort.MeasuredHumanCorrectionTimeSeconds.HasValue))
            {
                measuredHumanSec = evaluated.Sum(static s => s.CorrectionEffort.MeasuredHumanCorrectionTimeSeconds!.Value);
            }
        }

        double? meanLat = null;
        double? medLat = null;
        double? p95Lat = null;
        if (attempted.Count > 0)
        {
            var sorted = attempted.Select(static s => s.ElapsedMs).OrderBy(static x => x).ToList();
            meanLat = sorted.Average();
            medLat = ComputePercentile(sorted, 0.50);
            p95Lat = ComputePercentile(sorted, 0.95);
        }

        var note = evaluated.Count == 0
            ? "NoUsableProposalsEvaluated"
            : null;

        return new StratumBreakdownRow(
            Dimension: dimension,
            StratumKey: key,
            CorpusRegionCount: corpusCount,
            SplitTargetRegionCount: subset.Length,
            AttemptedCount: attempted.Count,
            SchemaValidCount: schemaValid,
            CatalogValidCount: catalogValid,
            GroundTruthEvaluatedCount: evaluated.Count,
            FragmentExactMatchCount: exact,
            BaseNeumeSequence: aggBase,
            ComponentAttachments: aggComp,
            Fthoras: aggFthora,
            Martyrias: aggMartyria,
            IsonChanges: aggIson,
            AllRelations: allRelations,
            Lyrics: aggLyrics,
            MeanLatencyMs: meanLat,
            MedianLatencyMs: medLat,
            P95LatencyMs: p95Lat,
            TotalCorrectionEditOperations: totalEdits,
            MeanCorrectionEditOperations: meanEdits,
            MeanEstimatedCorrectionProxySeconds: meanProxySec,
            MeasuredHumanCorrectionSeconds: measuredHumanSec,
            StatusNote: note);
    }

    private static SpecialFeatureCoverageMetrics BuildFeatureCoverage(
        string featureName,
        List<DetailedSampleEvaluation> evaluated,
        Func<DetailedSampleEvaluation, PrecisionRecallF1Metrics?> selector,
        SignCategory category,
        NotationCatalog catalog)
    {
        var catalogSigns = catalog.Signs.Where(s => s.Category == category).ToList();
        var catalogTargetV1 = catalogSigns.Count(static s => s.Status.Ai == AiSupportStatus.TargetV1);

        int regionsWithFeature = 0, refCount = 0, hypCount = 0, tp = 0;
        foreach (var sample in evaluated)
        {
            var m = selector(sample);
            if (m is null)
            {
                continue;
            }

            if (m.ReferenceCount > 0)
            {
                regionsWithFeature++;
            }

            refCount += m.ReferenceCount;
            hypCount += m.HypothesisCount;
            tp += m.TruePositives;
        }

        double? recall = refCount > 0 ? tp / (double)refCount : null;
        double? precision = hypCount > 0 ? tp / (double)hypCount : (refCount == 0 ? null : 0.0);
        double? f1 = (precision.HasValue && recall.HasValue)
            ? ((precision.Value + recall.Value) == 0.0 ? 0.0 : (2.0 * precision.Value * recall.Value) / (precision.Value + recall.Value))
            : null;

        return new SpecialFeatureCoverageMetrics(
            FeatureName: featureName,
            RegionsContainingFeature: regionsWithFeature,
            ReferenceCount: refCount,
            HypothesisCount: hypCount,
            TruePositives: tp,
            RecallCoverage: recall,
            Precision: precision,
            F1: f1,
            CatalogSignCount: catalogSigns.Count,
            CatalogTargetV1Count: catalogTargetV1);
    }

    private static ImmutableArray<SignCategoryMetrics> ComputeCategoryMetrics(
        List<TranscriptionLineProposal> refLines,
        List<TranscriptionLineProposal> hypLines,
        NotationCatalog catalog)
    {
        var refByCat = CollectSignsByCategory(refLines, catalog);
        var hypByCat = CollectSignsByCategory(hypLines, catalog);

        var builder = ImmutableArray.CreateBuilder<SignCategoryMetrics>(AllSignCategories.Length);
        foreach (var cat in AllSignCategories)
        {
            var rList = refByCat.GetValueOrDefault(cat) ?? [];
            var hList = hypByCat.GetValueOrDefault(cat) ?? [];
            var tp = CountMultisetIntersection(rList, hList);
            builder.Add(BuildCategoryMetrics(cat, rList.Count, hList.Count, tp));
        }

        return builder.ToImmutable();
    }

    private static Dictionary<SignCategory, List<string>> CollectSignsByCategory(
        List<TranscriptionLineProposal> lines,
        NotationCatalog catalog)
    {
        var map = new Dictionary<SignCategory, List<string>>();

        void AddSign(SignId? signId)
        {
            if (signId is null || !catalog.TryGetSign(signId.Value, out var entry) || entry is null)
            {
                return;
            }

            if (!map.TryGetValue(entry.Category, out var list))
            {
                list = [];
                map[entry.Category] = list;
            }

            list.Add(signId.Value.Value);
        }

        foreach (var line in lines)
        {
            foreach (var cluster in line.Clusters)
            {
                AddSign(cluster.BaseSignId);
                foreach (var comp in cluster.Components)
                {
                    AddSign(comp.SignId);
                }

                if (cluster.IsonChange?.SignId is { } isonSign)
                {
                    AddSign(isonSign);
                }
            }

            foreach (var martyria in line.Martyrias)
            {
                AddSign(martyria.NoteSignId);
                if (martyria.ModeSignId is { } modeSign)
                {
                    AddSign(modeSign);
                }
            }
        }

        return map;
    }

    private static ImmutableArray<RelationMetrics> ComputeRelationMetrics(
        List<TranscriptionLineProposal> refLines,
        List<TranscriptionLineProposal> hypLines,
        List<TranscriptionClusterProposal> refClusters,
        List<TranscriptionClusterProposal> hypClusters,
        List<(int RefIdx, int HypIdx)> alignedPairs)
    {
        int compRef = 0, compHyp = 0, compTp = 0;
        int isonRef = 0, isonHyp = 0, isonTp = 0;
        int lyrRef = 0, lyrHyp = 0, lyrTp = 0;

        foreach (var rc in refClusters)
        {
            compRef += rc.Components.Length;
            if (rc.IsonChange is not null)
            {
                isonRef++;
            }

            if (rc.Lyrics is not null)
            {
                lyrRef++;
            }
        }

        foreach (var hc in hypClusters)
        {
            compHyp += hc.Components.Length;
            if (hc.IsonChange is not null)
            {
                isonHyp++;
            }

            if (hc.Lyrics is not null)
            {
                lyrHyp++;
            }
        }

        foreach (var (refIdx, hypIdx) in alignedPairs)
        {
            var rc = refClusters[refIdx];
            var hc = hypClusters[hypIdx];

            var rComps = rc.Components.Select(static c => $"{c.SignId.Value}|{c.SemanticRole}|{c.AnchorRole}").ToList();
            var hComps = hc.Components.Select(static c => $"{c.SignId.Value}|{c.SemanticRole}|{c.AnchorRole}").ToList();
            compTp += CountMultisetIntersection(rComps, hComps);

            if (rc.IsonChange is not null && hc.IsonChange is not null
                && string.Equals(BuildIsonKey(rc.IsonChange), BuildIsonKey(hc.IsonChange), StringComparison.Ordinal))
            {
                isonTp++;
            }

            if (rc.Lyrics is not null && hc.Lyrics is not null
                && RecognitionTextNormalizer.ArePrimaryEquivalent(rc.Lyrics, hc.Lyrics))
            {
                lyrTp++;
            }
        }

        var refMartyrias = refLines
            .SelectMany(static l => l.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => BuildMartyriaKey(l.LineIndex, m)))
            .ToList();
        var hypMartyrias = hypLines
            .SelectMany(static l => l.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => BuildMartyriaKey(l.LineIndex, m)))
            .ToList();
        var martTp = CountMultisetIntersection(refMartyrias, hypMartyrias);

        var allRef = compRef + isonRef + lyrRef + refMartyrias.Count;
        var allHyp = compHyp + isonHyp + lyrHyp + hypMartyrias.Count;
        var allTp = compTp + isonTp + lyrTp + martTp;

        return
        [
            BuildRelationMetrics(RelationComponentAttachment, compRef, compHyp, compTp),
            BuildRelationMetrics(RelationClusterIsonBinding, isonRef, isonHyp, isonTp),
            BuildRelationMetrics(RelationClusterLyricAlignment, lyrRef, lyrHyp, lyrTp),
            BuildRelationMetrics(RelationMartyriaLinePlacement, refMartyrias.Count, hypMartyrias.Count, martTp),
            BuildRelationMetrics(RelationAll, allRef, allHyp, allTp),
        ];
    }

    private static List<(int RefIdx, int HypIdx)> AlignClusters(List<string> reference, List<string> hypothesis)
    {
        var n = reference.Count;
        var m = hypothesis.Count;
        var dp = new int[n + 1, m + 1];

        for (var i = 0; i <= n; i++)
        {
            dp[i, 0] = i;
        }

        for (var j = 0; j <= m; j++)
        {
            dp[0, j] = j;
        }

        for (var i = 1; i <= n; i++)
        {
            for (var j = 1; j <= m; j++)
            {
                var cost = string.Equals(reference[i - 1], hypothesis[j - 1], StringComparison.Ordinal) ? 0 : 1;
                dp[i, j] = Math.Min(dp[i - 1, j - 1] + cost, Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1));
            }
        }

        var pairs = new List<(int RefIdx, int HypIdx)>();
        var r = n;
        var c = m;
        while (r > 0 || c > 0)
        {
            if (r > 0 && c > 0)
            {
                var cost = string.Equals(reference[r - 1], hypothesis[c - 1], StringComparison.Ordinal) ? 0 : 1;
                if (dp[r, c] == dp[r - 1, c - 1] + cost)
                {
                    pairs.Add((r - 1, c - 1));
                    r--;
                    c--;
                    continue;
                }
            }

            if (r > 0 && dp[r, c] == dp[r - 1, c] + 1)
            {
                r--;
            }
            else
            {
                c--;
            }
        }

        pairs.Reverse();
        return pairs;
    }

    private static SignCategoryMetrics BuildCategoryMetrics(SignCategory cat, int refCount, int hypCount, int tp)
    {
        var (p, r, f1, observed) = ComputePrf(refCount, hypCount, tp);
        return new SignCategoryMetrics(cat, cat.ToString(), refCount, hypCount, tp, p, r, f1, observed);
    }

    private static RelationMetrics BuildRelationMetrics(string kind, int refCount, int hypCount, int tp)
    {
        var (p, r, f1, observed) = ComputePrf(refCount, hypCount, tp);
        return new RelationMetrics(kind, refCount, hypCount, tp, p, r, f1, observed);
    }

    private static (double Precision, double Recall, double F1, bool Observed) ComputePrf(int refCount, int hypCount, int tp)
    {
        if (refCount == 0 && hypCount == 0)
        {
            return (0.0, 0.0, 0.0, false);
        }

        var precision = hypCount == 0 ? 0.0 : tp / (double)hypCount;
        var recall = refCount == 0 ? 0.0 : tp / (double)refCount;
        var f1 = (precision + recall) == 0.0 ? 0.0 : (2.0 * precision * recall) / (precision + recall);
        return (precision, recall, f1, true);
    }

    private static int CountMultisetIntersection(List<string> reference, List<string> hypothesis)
    {
        if (reference.Count == 0 || hypothesis.Count == 0)
        {
            return 0;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in reference)
        {
            counts[item] = counts.GetValueOrDefault(item) + 1;
        }

        var matches = 0;
        foreach (var item in hypothesis)
        {
            if (counts.TryGetValue(item, out var remaining) && remaining > 0)
            {
                matches++;
                counts[item] = remaining - 1;
            }
        }

        return matches;
    }

    private static SequenceErrorMetrics AggregateSequence(IEnumerable<SequenceErrorMetrics?> items)
    {
        int refCount = 0, hypCount = 0, subs = 0, ins = 0, del = 0;
        var allExact = true;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refCount += item.ReferenceCount;
            hypCount += item.HypothesisCount;
            subs += item.Substitutions;
            ins += item.Insertions;
            del += item.Deletions;
            allExact &= item.ExactMatch;
        }

        var totalEdits = subs + ins + del;
        var er = refCount == 0 ? (hypCount == 0 ? 0.0 : 1.0) : totalEdits / (double)refCount;
        return new SequenceErrorMetrics(refCount, hypCount, subs, ins, del, er, allExact && totalEdits == 0);
    }

    private static PrecisionRecallF1Metrics AggregateF1(IEnumerable<PrecisionRecallF1Metrics?> items)
    {
        int refCount = 0, hypCount = 0, tp = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refCount += item.ReferenceCount;
            hypCount += item.HypothesisCount;
            tp += item.TruePositives;
        }

        if (refCount == 0 && hypCount == 0)
        {
            return new PrecisionRecallF1Metrics(0, 0, 0, 1.0, 1.0, 1.0);
        }

        var p = hypCount == 0 ? 0.0 : tp / (double)hypCount;
        var r = refCount == 0 ? 0.0 : tp / (double)refCount;
        var f1 = (p + r) == 0.0 ? 0.0 : (2.0 * p * r) / (p + r);
        return new PrecisionRecallF1Metrics(refCount, hypCount, tp, p, r, f1);
    }

    private static LyricErrorMetrics AggregateLyrics(IEnumerable<LyricErrorMetrics?> items)
    {
        int refChars = 0, hypChars = 0, pDist = 0, fDist = 0;
        int refSyll = 0, hypSyll = 0, exact = 0, diacOnly = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refChars += item.ReferenceCharCount;
            hypChars += item.HypothesisCharCount;
            pDist += item.PrimaryEditDistance;
            fDist += item.DiagnosticFoldedEditDistance;
            refSyll += item.ReferenceSyllableCount;
            hypSyll += item.HypothesisSyllableCount;
            exact += item.ExactPrimarySyllableMatches;
            diacOnly += item.DiacriticOrCaseOnlySyllableDiffs;
        }

        var pCer = refChars == 0 ? (hypChars == 0 ? 0.0 : 1.0) : pDist / (double)refChars;
        var fCer = refChars == 0 ? (hypChars == 0 ? 0.0 : 1.0) : fDist / (double)refChars;
        return new LyricErrorMetrics(refChars, hypChars, pDist, pCer, fDist, fCer, refSyll, hypSyll, exact, diacOnly);
    }

    private static double ComputePercentile(List<double> sortedValues, double percentile)
    {
        if (sortedValues.Count == 0)
        {
            return 0.0;
        }

        if (sortedValues.Count == 1)
        {
            return sortedValues[0];
        }

        var index = (int)Math.Ceiling(percentile * sortedValues.Count) - 1;
        return sortedValues[Math.Clamp(index, 0, sortedValues.Count - 1)];
    }

    private static string BuildMartyriaKey(int lineIndex, TranscriptionMartyriaProposal m)
        => $"{lineIndex}|{m.NoteSignId.Value}|{m.ModeSignId?.Value ?? string.Empty}|{m.TargetPitch.StepName}|{m.TargetPitch.OctaveOffset}|{m.MusicalRole}";

    private static string BuildIsonKey(IsonChange ison)
        => $"{ison.Kind}|{ison.Pitch?.StepName ?? string.Empty}|{ison.Pitch?.OctaveOffset ?? 0}|{ison.SignId?.Value ?? string.Empty}";
}
