using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum SpecializedExperimentDecision
{
    EvaluatedWarranted = 0,
    SkippedBaselineSufficient = 1,
}

public sealed record SpecializedPipelineConfigSnapshot(
    string PipelineId,
    string ModelId,
    string RuntimeKind,
    string FontProfileId,
    string TextFontFamily,
    string ContractVersion,
    string NotationCatalogVersion,
    bool EnableColorSeparation,
    bool EnableAttachmentStage,
    bool EnableLyricOcr,
    bool EnableStructureConstraints,
    double UnknownConfidenceThreshold);

public sealed record OverlappingBaselineComparisonRow
{
    public OverlappingBaselineComparisonRow(
        string candidateId,
        string displayName,
        string sourceReportPath,
        ImmutableArray<string> overlappingRegionIds,
        BaselineRunSummary summary,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(candidateId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceReportPath);
        ArgumentNullException.ThrowIfNull(summary);

        CandidateId = candidateId;
        DisplayName = displayName;
        SourceReportPath = sourceReportPath;
        OverlappingRegionIds = ImmutableArrayEquality.Normalize(overlappingRegionIds);
        Summary = summary;
        Notes = notes;
    }

    public string CandidateId { get; init; }

    public string DisplayName { get; init; }

    public string SourceReportPath { get; init; }

    public ImmutableArray<string> OverlappingRegionIds { get; init; }

    public BaselineRunSummary Summary { get; init; }

    public string? Notes { get; init; }

    public bool Equals(OverlappingBaselineComparisonRow? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(CandidateId, other.CandidateId, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && string.Equals(SourceReportPath, other.SourceReportPath, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(OverlappingRegionIds, other.OverlappingRegionIds)
            && Equals(Summary, other.Summary)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CandidateId, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(SourceReportPath, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(OverlappingRegionIds));
        hash.Add(Summary);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record AblationVariantSummary(
    string VariantId,
    string DisplayName,
    string DisabledComponent,
    string Description,
    SpecializedPipelineConfigSnapshot Config,
    BaselineRunSummary Summary,
    double? DeltaBaseNeumeSer,
    double? DeltaComponentAttachmentF1,
    double? DeltaFthoraF1,
    double? DeltaMartyriaF1,
    double? DeltaIsonF1,
    double? DeltaPrimaryLyricCer,
    double? DeltaFragmentExactMatchRate,
    double? DeltaMeanLatencyMs);

public sealed record PrivateLocalProbeSample
{
    public PrivateLocalProbeSample(
        string sampleKey,
        string sourceId,
        CorpusSplit split,
        CorpusModality modality,
        OnlineTransferEligibility onlineEligibility,
        string musicFontFamily,
        bool hasReviewedGroundTruth,
        bool localExecutionSucceeded,
        bool isSchemaValid,
        bool isCatalogValid,
        int segmentedLineCount,
        int detectedClusterCount,
        int detectedComponentCount,
        int detectedMartyriaCount,
        int detectedIsonCount,
        int emittedUnknownCount,
        double? meanClusterConfidence,
        double elapsedMs,
        SampleCorrectnessMetrics? correctness = null,
        ImmutableArray<string> sanitizedObservations = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sampleKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(musicFontFamily);

        SampleKey = sampleKey;
        SourceId = sourceId;
        Split = split;
        Modality = modality;
        OnlineEligibility = onlineEligibility;
        MusicFontFamily = musicFontFamily;
        HasReviewedGroundTruth = hasReviewedGroundTruth;
        LocalExecutionSucceeded = localExecutionSucceeded;
        IsSchemaValid = isSchemaValid;
        IsCatalogValid = isCatalogValid;
        SegmentedLineCount = segmentedLineCount;
        DetectedClusterCount = detectedClusterCount;
        DetectedComponentCount = detectedComponentCount;
        DetectedMartyriaCount = detectedMartyriaCount;
        DetectedIsonCount = detectedIsonCount;
        EmittedUnknownCount = emittedUnknownCount;
        MeanClusterConfidence = meanClusterConfidence;
        ElapsedMs = elapsedMs;
        Correctness = correctness;
        SanitizedObservations = ImmutableArrayEquality.Normalize(sanitizedObservations);
    }

    public string SampleKey { get; init; }

    public string SourceId { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public OnlineTransferEligibility OnlineEligibility { get; init; }

    public string MusicFontFamily { get; init; }

    public bool HasReviewedGroundTruth { get; init; }

    public bool LocalExecutionSucceeded { get; init; }

    public bool IsSchemaValid { get; init; }

    public bool IsCatalogValid { get; init; }

    public int SegmentedLineCount { get; init; }

    public int DetectedClusterCount { get; init; }

    public int DetectedComponentCount { get; init; }

    public int DetectedMartyriaCount { get; init; }

    public int DetectedIsonCount { get; init; }

    public int EmittedUnknownCount { get; init; }

    public double? MeanClusterConfidence { get; init; }

    public double ElapsedMs { get; init; }

    public SampleCorrectnessMetrics? Correctness { get; init; }

    public ImmutableArray<string> SanitizedObservations { get; init; }

    public bool Equals(PrivateLocalProbeSample? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SampleKey, other.SampleKey, StringComparison.Ordinal)
            && string.Equals(SourceId, other.SourceId, StringComparison.Ordinal)
            && Split == other.Split
            && Modality == other.Modality
            && OnlineEligibility == other.OnlineEligibility
            && string.Equals(MusicFontFamily, other.MusicFontFamily, StringComparison.Ordinal)
            && HasReviewedGroundTruth == other.HasReviewedGroundTruth
            && LocalExecutionSucceeded == other.LocalExecutionSucceeded
            && IsSchemaValid == other.IsSchemaValid
            && IsCatalogValid == other.IsCatalogValid
            && SegmentedLineCount == other.SegmentedLineCount
            && DetectedClusterCount == other.DetectedClusterCount
            && DetectedComponentCount == other.DetectedComponentCount
            && DetectedMartyriaCount == other.DetectedMartyriaCount
            && DetectedIsonCount == other.DetectedIsonCount
            && EmittedUnknownCount == other.EmittedUnknownCount
            && Nullable.Equals(MeanClusterConfidence, other.MeanClusterConfidence)
            && ElapsedMs.Equals(other.ElapsedMs)
            && Equals(Correctness, other.Correctness)
            && ImmutableArrayEquality.SequenceEqual(SanitizedObservations, other.SanitizedObservations);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SampleKey, StringComparer.Ordinal);
        hash.Add(SourceId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(Modality);
        hash.Add(OnlineEligibility);
        hash.Add(MusicFontFamily, StringComparer.Ordinal);
        hash.Add(HasReviewedGroundTruth);
        hash.Add(LocalExecutionSucceeded);
        hash.Add(IsSchemaValid);
        hash.Add(IsCatalogValid);
        hash.Add(SegmentedLineCount);
        hash.Add(DetectedClusterCount);
        hash.Add(DetectedComponentCount);
        hash.Add(DetectedMartyriaCount);
        hash.Add(DetectedIsonCount);
        hash.Add(EmittedUnknownCount);
        hash.Add(MeanClusterConfidence);
        hash.Add(ElapsedMs);
        hash.Add(Correctness);
        hash.Add(ImmutableArrayEquality.GetHashCode(SanitizedObservations));
        return hash.ToHashCode();
    }
}

public sealed record PrivateLocalStratumReport
{
    public PrivateLocalStratumReport(
        string onlineBaselineStatus,
        string specializedLocalStatus,
        int reviewedRealGroundTruthCount,
        int unlabeledPrivateProbeCount,
        string labelSufficiencyAssessment,
        ImmutableArray<PrivateLocalProbeSample> samples = default,
        BaselineRunSummary? aggregateReviewedSummary = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(onlineBaselineStatus);
        ArgumentException.ThrowIfNullOrWhiteSpace(specializedLocalStatus);
        ArgumentException.ThrowIfNullOrWhiteSpace(labelSufficiencyAssessment);

        OnlineBaselineStatus = onlineBaselineStatus;
        SpecializedLocalStatus = specializedLocalStatus;
        ReviewedRealGroundTruthCount = reviewedRealGroundTruthCount;
        UnlabeledPrivateProbeCount = unlabeledPrivateProbeCount;
        LabelSufficiencyAssessment = labelSufficiencyAssessment;
        Samples = ImmutableArrayEquality.Normalize(samples);
        AggregateReviewedSummary = aggregateReviewedSummary;
    }

    public string OnlineBaselineStatus { get; init; }

    public string SpecializedLocalStatus { get; init; }

    public int ReviewedRealGroundTruthCount { get; init; }

    public int UnlabeledPrivateProbeCount { get; init; }

    public string LabelSufficiencyAssessment { get; init; }

    public ImmutableArray<PrivateLocalProbeSample> Samples { get; init; }

    public BaselineRunSummary? AggregateReviewedSummary { get; init; }

    public bool Equals(PrivateLocalStratumReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(OnlineBaselineStatus, other.OnlineBaselineStatus, StringComparison.Ordinal)
            && string.Equals(SpecializedLocalStatus, other.SpecializedLocalStatus, StringComparison.Ordinal)
            && ReviewedRealGroundTruthCount == other.ReviewedRealGroundTruthCount
            && UnlabeledPrivateProbeCount == other.UnlabeledPrivateProbeCount
            && string.Equals(LabelSufficiencyAssessment, other.LabelSufficiencyAssessment, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Samples, other.Samples)
            && Equals(AggregateReviewedSummary, other.AggregateReviewedSummary);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(OnlineBaselineStatus, StringComparer.Ordinal);
        hash.Add(SpecializedLocalStatus, StringComparer.Ordinal);
        hash.Add(ReviewedRealGroundTruthCount);
        hash.Add(UnlabeledPrivateProbeCount);
        hash.Add(LabelSufficiencyAssessment, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Samples));
        hash.Add(AggregateReviewedSummary);
        return hash.ToHashCode();
    }
}

public sealed record RecognitionSpecializedExperimentReport
{
    public RecognitionSpecializedExperimentReport(
        string schemaVersion,
        string experimentId,
        DateTimeOffset generatedAtUtc,
        string corpusId,
        string corpusVersion,
        SpecializedExperimentDecision decision,
        ImmutableArray<string> warrantRationale,
        CorpusSplit targetSplit,
        ImmutableArray<string> overlappingEligibleRegionIds,
        ImmutableArray<OverlappingBaselineComparisonRow> overlappingComparisons,
        RecognitionBaselineRunManifest specializedFullRun,
        ImmutableArray<AblationVariantSummary> ablations,
        RecognitionBaselineRunManifest? devDiagnosticRun,
        PrivateLocalStratumReport privateLocalStratum,
        ImmutableArray<string> labelLimitsAndTrainingGate,
        ImmutableArray<string> limitations = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(experimentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusVersion);
        ArgumentNullException.ThrowIfNull(specializedFullRun);
        ArgumentNullException.ThrowIfNull(privateLocalStratum);

        SchemaVersion = schemaVersion;
        ExperimentId = experimentId;
        GeneratedAtUtc = generatedAtUtc;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        Decision = decision;
        WarrantRationale = ImmutableArrayEquality.Normalize(warrantRationale);
        TargetSplit = targetSplit;
        OverlappingEligibleRegionIds = ImmutableArrayEquality.Normalize(overlappingEligibleRegionIds);
        OverlappingComparisons = ImmutableArrayEquality.Normalize(overlappingComparisons);
        SpecializedFullRun = specializedFullRun;
        Ablations = ImmutableArrayEquality.Normalize(ablations);
        DevDiagnosticRun = devDiagnosticRun;
        PrivateLocalStratum = privateLocalStratum;
        LabelLimitsAndTrainingGate = ImmutableArrayEquality.Normalize(labelLimitsAndTrainingGate);
        Limitations = ImmutableArrayEquality.Normalize(limitations);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string SchemaVersion { get; init; }

    public string ExperimentId { get; init; }

    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public SpecializedExperimentDecision Decision { get; init; }

    public ImmutableArray<string> WarrantRationale { get; init; }

    public CorpusSplit TargetSplit { get; init; }

    public ImmutableArray<string> OverlappingEligibleRegionIds { get; init; }

    public ImmutableArray<OverlappingBaselineComparisonRow> OverlappingComparisons { get; init; }

    public RecognitionBaselineRunManifest SpecializedFullRun { get; init; }

    public ImmutableArray<AblationVariantSummary> Ablations { get; init; }

    public RecognitionBaselineRunManifest? DevDiagnosticRun { get; init; }

    public PrivateLocalStratumReport PrivateLocalStratum { get; init; }

    public ImmutableArray<string> LabelLimitsAndTrainingGate { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(RecognitionSpecializedExperimentReport? other)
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
            && string.Equals(ExperimentId, other.ExperimentId, StringComparison.Ordinal)
            && GeneratedAtUtc.Equals(other.GeneratedAtUtc)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && Decision == other.Decision
            && ImmutableArrayEquality.SequenceEqual(WarrantRationale, other.WarrantRationale)
            && TargetSplit == other.TargetSplit
            && ImmutableArrayEquality.SequenceEqual(OverlappingEligibleRegionIds, other.OverlappingEligibleRegionIds)
            && ImmutableArrayEquality.SequenceEqual(OverlappingComparisons, other.OverlappingComparisons)
            && Equals(SpecializedFullRun, other.SpecializedFullRun)
            && ImmutableArrayEquality.SequenceEqual(Ablations, other.Ablations)
            && Equals(DevDiagnosticRun, other.DevDiagnosticRun)
            && Equals(PrivateLocalStratum, other.PrivateLocalStratum)
            && ImmutableArrayEquality.SequenceEqual(LabelLimitsAndTrainingGate, other.LabelLimitsAndTrainingGate)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(ExperimentId, StringComparer.Ordinal);
        hash.Add(GeneratedAtUtc);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(Decision);
        hash.Add(ImmutableArrayEquality.GetHashCode(WarrantRationale));
        hash.Add(TargetSplit);
        hash.Add(ImmutableArrayEquality.GetHashCode(OverlappingEligibleRegionIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(OverlappingComparisons));
        hash.Add(SpecializedFullRun);
        hash.Add(ImmutableArrayEquality.GetHashCode(Ablations));
        hash.Add(DevDiagnosticRun);
        hash.Add(PrivateLocalStratum);
        hash.Add(ImmutableArrayEquality.GetHashCode(LabelLimitsAndTrainingGate));
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
