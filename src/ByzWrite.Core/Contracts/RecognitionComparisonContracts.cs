using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum CorrectionTimeSource
{
    NoneUnusableProposal = 0,
    AnalyticalEditProxyPendingS116 = 1,
    MeasuredHumanTiming = 2,
}

public sealed record SignCategoryMetrics(
    SignCategory Category,
    string CategoryName,
    int ReferenceCount,
    int HypothesisCount,
    int TruePositives,
    double Precision,
    double Recall,
    double F1,
    bool IsObserved);

public sealed record RelationMetrics(
    string RelationKind,
    int ReferenceCount,
    int HypothesisCount,
    int TruePositives,
    double Precision,
    double Recall,
    double F1,
    bool IsObserved);

public sealed record SpecialFeatureCoverageMetrics(
    string FeatureName,
    int RegionsContainingFeature,
    int ReferenceCount,
    int HypothesisCount,
    int TruePositives,
    double? RecallCoverage,
    double? Precision,
    double? F1,
    int CatalogSignCount,
    int CatalogTargetV1Count);

public sealed record CorrectionEffortBreakdown(
    int BaseNeumeSubstitutions,
    int BaseNeumeInsertions,
    int BaseNeumeDeletions,
    int ComponentEdits,
    int MartyriaEdits,
    int IsonEdits,
    int LyricSyllableEdits,
    int LyricPrimaryCharEdits,
    int UnknownReviewItems,
    int TotalEditOperations,
    CorrectionTimeSource TimeSource,
    double? EstimatedCorrectionTimeProxySeconds,
    double? MeasuredHumanCorrectionTimeSeconds);

public sealed record DetailedSampleEvaluation
{
    public DetailedSampleEvaluation(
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
        int predictedUnknownCount,
        SampleCorrectnessMetrics correctness,
        ImmutableArray<SignCategoryMetrics> categoryMetrics,
        ImmutableArray<RelationMetrics> relationMetrics,
        CorrectionEffortBreakdown correctionEffort)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(musicFontFamily);
        ArgumentNullException.ThrowIfNull(correctness);
        ArgumentNullException.ThrowIfNull(correctionEffort);

        RegionId = regionId;
        SourceId = sourceId;
        Split = split;
        Modality = modality;
        Languages = ImmutableArrayEquality.Normalize(languages);
        OnlineEligibility = onlineEligibility;
        MusicFontFamily = musicFontFamily;
        Status = status;
        TransferAttempted = transferAttempted;
        IsSchemaValid = isSchemaValid;
        IsCatalogValid = isCatalogValid;
        ElapsedMs = elapsedMs;
        EstimatedCostUsd = estimatedCostUsd;
        PredictedUnknownCount = predictedUnknownCount;
        Correctness = correctness;
        CategoryMetrics = ImmutableArrayEquality.Normalize(categoryMetrics);
        RelationMetrics = ImmutableArrayEquality.Normalize(relationMetrics);
        CorrectionEffort = correctionEffort;
    }

    public string RegionId { get; init; }

    public string SourceId { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public OnlineTransferEligibility OnlineEligibility { get; init; }

    public string MusicFontFamily { get; init; }

    public BaselineSampleStatus Status { get; init; }

    public bool TransferAttempted { get; init; }

    public bool IsSchemaValid { get; init; }

    public bool IsCatalogValid { get; init; }

    public double ElapsedMs { get; init; }

    public decimal? EstimatedCostUsd { get; init; }

    public int PredictedUnknownCount { get; init; }

    public SampleCorrectnessMetrics Correctness { get; init; }

    public ImmutableArray<SignCategoryMetrics> CategoryMetrics { get; init; }

    public ImmutableArray<RelationMetrics> RelationMetrics { get; init; }

    public CorrectionEffortBreakdown CorrectionEffort { get; init; }

    public bool Equals(DetailedSampleEvaluation? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(RegionId, other.RegionId, StringComparison.Ordinal)
            && string.Equals(SourceId, other.SourceId, StringComparison.Ordinal)
            && Split == other.Split
            && Modality == other.Modality
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && OnlineEligibility == other.OnlineEligibility
            && string.Equals(MusicFontFamily, other.MusicFontFamily, StringComparison.Ordinal)
            && Status == other.Status
            && TransferAttempted == other.TransferAttempted
            && IsSchemaValid == other.IsSchemaValid
            && IsCatalogValid == other.IsCatalogValid
            && ElapsedMs.Equals(other.ElapsedMs)
            && EstimatedCostUsd == other.EstimatedCostUsd
            && PredictedUnknownCount == other.PredictedUnknownCount
            && Equals(Correctness, other.Correctness)
            && ImmutableArrayEquality.SequenceEqual(CategoryMetrics, other.CategoryMetrics)
            && ImmutableArrayEquality.SequenceEqual(RelationMetrics, other.RelationMetrics)
            && Equals(CorrectionEffort, other.CorrectionEffort);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(RegionId, StringComparer.Ordinal);
        hash.Add(SourceId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(Modality);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(OnlineEligibility);
        hash.Add(MusicFontFamily, StringComparer.Ordinal);
        hash.Add(Status);
        hash.Add(TransferAttempted);
        hash.Add(IsSchemaValid);
        hash.Add(IsCatalogValid);
        hash.Add(ElapsedMs);
        hash.Add(EstimatedCostUsd);
        hash.Add(PredictedUnknownCount);
        hash.Add(Correctness);
        hash.Add(ImmutableArrayEquality.GetHashCode(CategoryMetrics));
        hash.Add(ImmutableArrayEquality.GetHashCode(RelationMetrics));
        hash.Add(CorrectionEffort);
        return hash.ToHashCode();
    }
}

public sealed record StratumBreakdownRow(
    string Dimension,
    string StratumKey,
    int CorpusRegionCount,
    int SplitTargetRegionCount,
    int AttemptedCount,
    int SchemaValidCount,
    int CatalogValidCount,
    int GroundTruthEvaluatedCount,
    int FragmentExactMatchCount,
    SequenceErrorMetrics? BaseNeumeSequence,
    PrecisionRecallF1Metrics? ComponentAttachments,
    PrecisionRecallF1Metrics? Fthoras,
    PrecisionRecallF1Metrics? Martyrias,
    PrecisionRecallF1Metrics? IsonChanges,
    RelationMetrics? AllRelations,
    LyricErrorMetrics? Lyrics,
    double? MeanLatencyMs,
    double? MedianLatencyMs,
    double? P95LatencyMs,
    int? TotalCorrectionEditOperations,
    double? MeanCorrectionEditOperations,
    double? MeanEstimatedCorrectionProxySeconds,
    double? MeasuredHumanCorrectionSeconds,
    string? StatusNote);

public sealed record ProviderComparisonEntry
{
    public ProviderComparisonEntry(
        string providerId,
        string displayName,
        string runtimeMode,
        string sourceReportPath,
        string modelId,
        BaselineRunSummary overallSummary,
        ImmutableArray<SignCategoryMetrics> categoryMetrics,
        ImmutableArray<RelationMetrics> relationMetrics,
        ImmutableArray<SpecialFeatureCoverageMetrics> specialFeatureCoverage,
        CorrectionEffortBreakdown aggregateCorrectionEffort,
        double? meanCorrectionEditsPerEvaluatedSample,
        double? meanEstimatedCorrectionProxySeconds,
        double? medianEstimatedCorrectionProxySeconds,
        double? meanTotalTurnaroundProxySeconds,
        double? measuredHumanCorrectionTimeSeconds,
        ImmutableArray<StratumBreakdownRow> modalityStrata,
        ImmutableArray<StratumBreakdownRow> languageStrata,
        ImmutableArray<DetailedSampleEvaluation> samples)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(runtimeMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceReportPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(overallSummary);
        ArgumentNullException.ThrowIfNull(aggregateCorrectionEffort);

        ProviderId = providerId;
        DisplayName = displayName;
        RuntimeMode = runtimeMode;
        SourceReportPath = sourceReportPath;
        ModelId = modelId;
        OverallSummary = overallSummary;
        CategoryMetrics = ImmutableArrayEquality.Normalize(categoryMetrics);
        RelationMetrics = ImmutableArrayEquality.Normalize(relationMetrics);
        SpecialFeatureCoverage = ImmutableArrayEquality.Normalize(specialFeatureCoverage);
        AggregateCorrectionEffort = aggregateCorrectionEffort;
        MeanCorrectionEditsPerEvaluatedSample = meanCorrectionEditsPerEvaluatedSample;
        MeanEstimatedCorrectionProxySeconds = meanEstimatedCorrectionProxySeconds;
        MedianEstimatedCorrectionProxySeconds = medianEstimatedCorrectionProxySeconds;
        MeanTotalTurnaroundProxySeconds = meanTotalTurnaroundProxySeconds;
        MeasuredHumanCorrectionTimeSeconds = measuredHumanCorrectionTimeSeconds;
        ModalityStrata = ImmutableArrayEquality.Normalize(modalityStrata);
        LanguageStrata = ImmutableArrayEquality.Normalize(languageStrata);
        Samples = ImmutableArrayEquality.Normalize(samples);
    }

    public string ProviderId { get; init; }

    public string DisplayName { get; init; }

    public string RuntimeMode { get; init; }

    public string SourceReportPath { get; init; }

    public string ModelId { get; init; }

    public BaselineRunSummary OverallSummary { get; init; }

    public ImmutableArray<SignCategoryMetrics> CategoryMetrics { get; init; }

    public ImmutableArray<RelationMetrics> RelationMetrics { get; init; }

    public ImmutableArray<SpecialFeatureCoverageMetrics> SpecialFeatureCoverage { get; init; }

    public CorrectionEffortBreakdown AggregateCorrectionEffort { get; init; }

    public double? MeanCorrectionEditsPerEvaluatedSample { get; init; }

    public double? MeanEstimatedCorrectionProxySeconds { get; init; }

    public double? MedianEstimatedCorrectionProxySeconds { get; init; }

    public double? MeanTotalTurnaroundProxySeconds { get; init; }

    public double? MeasuredHumanCorrectionTimeSeconds { get; init; }

    public ImmutableArray<StratumBreakdownRow> ModalityStrata { get; init; }

    public ImmutableArray<StratumBreakdownRow> LanguageStrata { get; init; }

    public ImmutableArray<DetailedSampleEvaluation> Samples { get; init; }

    public bool Equals(ProviderComparisonEntry? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(ProviderId, other.ProviderId, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && string.Equals(RuntimeMode, other.RuntimeMode, StringComparison.Ordinal)
            && string.Equals(SourceReportPath, other.SourceReportPath, StringComparison.Ordinal)
            && string.Equals(ModelId, other.ModelId, StringComparison.Ordinal)
            && Equals(OverallSummary, other.OverallSummary)
            && ImmutableArrayEquality.SequenceEqual(CategoryMetrics, other.CategoryMetrics)
            && ImmutableArrayEquality.SequenceEqual(RelationMetrics, other.RelationMetrics)
            && ImmutableArrayEquality.SequenceEqual(SpecialFeatureCoverage, other.SpecialFeatureCoverage)
            && Equals(AggregateCorrectionEffort, other.AggregateCorrectionEffort)
            && Nullable.Equals(MeanCorrectionEditsPerEvaluatedSample, other.MeanCorrectionEditsPerEvaluatedSample)
            && Nullable.Equals(MeanEstimatedCorrectionProxySeconds, other.MeanEstimatedCorrectionProxySeconds)
            && Nullable.Equals(MedianEstimatedCorrectionProxySeconds, other.MedianEstimatedCorrectionProxySeconds)
            && Nullable.Equals(MeanTotalTurnaroundProxySeconds, other.MeanTotalTurnaroundProxySeconds)
            && Nullable.Equals(MeasuredHumanCorrectionTimeSeconds, other.MeasuredHumanCorrectionTimeSeconds)
            && ImmutableArrayEquality.SequenceEqual(ModalityStrata, other.ModalityStrata)
            && ImmutableArrayEquality.SequenceEqual(LanguageStrata, other.LanguageStrata)
            && ImmutableArrayEquality.SequenceEqual(Samples, other.Samples);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ProviderId, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(RuntimeMode, StringComparer.Ordinal);
        hash.Add(SourceReportPath, StringComparer.Ordinal);
        hash.Add(ModelId, StringComparer.Ordinal);
        hash.Add(OverallSummary);
        hash.Add(ImmutableArrayEquality.GetHashCode(CategoryMetrics));
        hash.Add(ImmutableArrayEquality.GetHashCode(RelationMetrics));
        hash.Add(ImmutableArrayEquality.GetHashCode(SpecialFeatureCoverage));
        hash.Add(AggregateCorrectionEffort);
        hash.Add(MeanCorrectionEditsPerEvaluatedSample);
        hash.Add(MeanEstimatedCorrectionProxySeconds);
        hash.Add(MedianEstimatedCorrectionProxySeconds);
        hash.Add(MeanTotalTurnaroundProxySeconds);
        hash.Add(MeasuredHumanCorrectionTimeSeconds);
        hash.Add(ImmutableArrayEquality.GetHashCode(ModalityStrata));
        hash.Add(ImmutableArrayEquality.GetHashCode(LanguageStrata));
        hash.Add(ImmutableArrayEquality.GetHashCode(Samples));
        return hash.ToHashCode();
    }
}

public sealed record ComparableSplitComparison
{
    public ComparableSplitComparison(
        string comparisonId,
        string displayName,
        CorpusSplit split,
        bool isFullSplit,
        string? caveatNote,
        ImmutableArray<string> comparableRegionIds,
        ImmutableArray<ProviderComparisonEntry> providers)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(comparisonId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        ComparisonId = comparisonId;
        DisplayName = displayName;
        Split = split;
        IsFullSplit = isFullSplit;
        CaveatNote = caveatNote;
        ComparableRegionIds = ImmutableArrayEquality.Normalize(comparableRegionIds);
        Providers = ImmutableArrayEquality.Normalize(providers);
    }

    public string ComparisonId { get; init; }

    public string DisplayName { get; init; }

    public CorpusSplit Split { get; init; }

    public bool IsFullSplit { get; init; }

    public string? CaveatNote { get; init; }

    public ImmutableArray<string> ComparableRegionIds { get; init; }

    public ImmutableArray<ProviderComparisonEntry> Providers { get; init; }

    public bool Equals(ComparableSplitComparison? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(ComparisonId, other.ComparisonId, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && Split == other.Split
            && IsFullSplit == other.IsFullSplit
            && string.Equals(CaveatNote, other.CaveatNote, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(ComparableRegionIds, other.ComparableRegionIds)
            && ImmutableArrayEquality.SequenceEqual(Providers, other.Providers);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ComparisonId, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(IsFullSplit);
        hash.Add(CaveatNote, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(ComparableRegionIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(Providers));
        return hash.ToHashCode();
    }
}

public sealed record EligibilityStratumComparison(
    string EligibilityGroup,
    int MaterializedRegionCount,
    int ReviewedGroundTruthCount,
    int UnlabeledProbeCount,
    string OnlineProviderStatus,
    string LocalProviderStatus,
    string SummaryObservation);

public sealed record UnsupportedCaseEntry(
    string CaseId,
    string Category,
    int ObservedSampleCount,
    string AffectedProviders,
    string Rationale,
    string MitigationOrNextStep);

public sealed record OperatingTradeoffRow(
    string ProviderId,
    string DisplayName,
    string OfflineCapability,
    string Adr004PrivateCoverage,
    string CostModel,
    string PackagingFootprint,
    string ReliabilityRisk,
    string CurrentRecommendationRole);

public sealed record ProviderDecisionSummary
{
    public ProviderDecisionSummary(
        string adrPath,
        string decisionStatus,
        string recommendedDefaultCandidate,
        string optionalSecondaryCandidate,
        string deferredCandidate,
        ImmutableArray<string> rationale,
        ImmutableArray<string> conditionsForS116AndS12)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adrPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(decisionStatus);
        ArgumentException.ThrowIfNullOrWhiteSpace(recommendedDefaultCandidate);
        ArgumentException.ThrowIfNullOrWhiteSpace(optionalSecondaryCandidate);
        ArgumentException.ThrowIfNullOrWhiteSpace(deferredCandidate);

        AdrPath = adrPath;
        DecisionStatus = decisionStatus;
        RecommendedDefaultCandidate = recommendedDefaultCandidate;
        OptionalSecondaryCandidate = optionalSecondaryCandidate;
        DeferredCandidate = deferredCandidate;
        Rationale = ImmutableArrayEquality.Normalize(rationale);
        ConditionsForS116AndS12 = ImmutableArrayEquality.Normalize(conditionsForS116AndS12);
    }

    public string AdrPath { get; init; }

    public string DecisionStatus { get; init; }

    public string RecommendedDefaultCandidate { get; init; }

    public string OptionalSecondaryCandidate { get; init; }

    public string DeferredCandidate { get; init; }

    public ImmutableArray<string> Rationale { get; init; }

    public ImmutableArray<string> ConditionsForS116AndS12 { get; init; }

    public bool Equals(ProviderDecisionSummary? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(AdrPath, other.AdrPath, StringComparison.Ordinal)
            && string.Equals(DecisionStatus, other.DecisionStatus, StringComparison.Ordinal)
            && string.Equals(RecommendedDefaultCandidate, other.RecommendedDefaultCandidate, StringComparison.Ordinal)
            && string.Equals(OptionalSecondaryCandidate, other.OptionalSecondaryCandidate, StringComparison.Ordinal)
            && string.Equals(DeferredCandidate, other.DeferredCandidate, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Rationale, other.Rationale)
            && ImmutableArrayEquality.SequenceEqual(ConditionsForS116AndS12, other.ConditionsForS116AndS12);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(AdrPath, StringComparer.Ordinal);
        hash.Add(DecisionStatus, StringComparer.Ordinal);
        hash.Add(RecommendedDefaultCandidate, StringComparer.Ordinal);
        hash.Add(OptionalSecondaryCandidate, StringComparer.Ordinal);
        hash.Add(DeferredCandidate, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Rationale));
        hash.Add(ImmutableArrayEquality.GetHashCode(ConditionsForS116AndS12));
        return hash.ToHashCode();
    }
}

public sealed record RecognitionComparisonReport
{
    public RecognitionComparisonReport(
        string schemaVersion,
        string reportId,
        DateTimeOffset generatedAtUtc,
        string corpusId,
        string corpusVersion,
        string notationCatalogVersion,
        ImmutableArray<StratumBreakdownRow> corpusStrataOverview,
        ImmutableArray<ComparableSplitComparison> comparableComparisons,
        ImmutableArray<EligibilityStratumComparison> eligibilityStrata,
        PrivateLocalStratumReport privateLocalStratum,
        ImmutableArray<UnsupportedCaseEntry> unsupportedCases,
        ImmutableArray<OperatingTradeoffRow> operatingTradeoffs,
        ProviderDecisionSummary decisionSummary,
        ImmutableArray<string> limitations = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(reportId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);
        ArgumentNullException.ThrowIfNull(privateLocalStratum);
        ArgumentNullException.ThrowIfNull(decisionSummary);

        SchemaVersion = schemaVersion;
        ReportId = reportId;
        GeneratedAtUtc = generatedAtUtc;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        NotationCatalogVersion = notationCatalogVersion;
        CorpusStrataOverview = ImmutableArrayEquality.Normalize(corpusStrataOverview);
        ComparableComparisons = ImmutableArrayEquality.Normalize(comparableComparisons);
        EligibilityStrata = ImmutableArrayEquality.Normalize(eligibilityStrata);
        PrivateLocalStratum = privateLocalStratum;
        UnsupportedCases = ImmutableArrayEquality.Normalize(unsupportedCases);
        OperatingTradeoffs = ImmutableArrayEquality.Normalize(operatingTradeoffs);
        DecisionSummary = decisionSummary;
        Limitations = ImmutableArrayEquality.Normalize(limitations);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string SchemaVersion { get; init; }

    public string ReportId { get; init; }

    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public ImmutableArray<StratumBreakdownRow> CorpusStrataOverview { get; init; }

    public ImmutableArray<ComparableSplitComparison> ComparableComparisons { get; init; }

    public ImmutableArray<EligibilityStratumComparison> EligibilityStrata { get; init; }

    public PrivateLocalStratumReport PrivateLocalStratum { get; init; }

    public ImmutableArray<UnsupportedCaseEntry> UnsupportedCases { get; init; }

    public ImmutableArray<OperatingTradeoffRow> OperatingTradeoffs { get; init; }

    public ProviderDecisionSummary DecisionSummary { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(RecognitionComparisonReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
            && string.Equals(ReportId, other.ReportId, StringComparison.Ordinal)
            && GeneratedAtUtc.Equals(other.GeneratedAtUtc)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(CorpusStrataOverview, other.CorpusStrataOverview)
            && ImmutableArrayEquality.SequenceEqual(ComparableComparisons, other.ComparableComparisons)
            && ImmutableArrayEquality.SequenceEqual(EligibilityStrata, other.EligibilityStrata)
            && Equals(PrivateLocalStratum, other.PrivateLocalStratum)
            && ImmutableArrayEquality.SequenceEqual(UnsupportedCases, other.UnsupportedCases)
            && ImmutableArrayEquality.SequenceEqual(OperatingTradeoffs, other.OperatingTradeoffs)
            && Equals(DecisionSummary, other.DecisionSummary)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(ReportId, StringComparer.Ordinal);
        hash.Add(GeneratedAtUtc);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(CorpusStrataOverview));
        hash.Add(ImmutableArrayEquality.GetHashCode(ComparableComparisons));
        hash.Add(ImmutableArrayEquality.GetHashCode(EligibilityStrata));
        hash.Add(PrivateLocalStratum);
        hash.Add(ImmutableArrayEquality.GetHashCode(UnsupportedCases));
        hash.Add(ImmutableArrayEquality.GetHashCode(OperatingTradeoffs));
        hash.Add(DecisionSummary);
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
