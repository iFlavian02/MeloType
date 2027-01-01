using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum UtilityConditionKind
{
    ManualEntry = 0,
    ImportAndCorrect = 1,
}

public enum UtilityTrialOrder
{
    ManualFirst = 0,
    ImportFirst = 1,
}

public enum UtilityTrialMeasurementStatus
{
    PendingHumanSession = 0,
    CompletedHumanTimed = 1,
}

public enum UtilityGateOutcome
{
    PendingHumanMeasurement = 0,
    PassedFullTargetScope = 1,
    MissedTargetNarrowedScopeApproved = 2,
    MissedTargetResearchRemaining = 3,
    FailedQualityVerification = 4,
}

public enum AuthorScopeApprovalStatus
{
    PendingAuthorSessionAndDecision = 0,
    ApprovedFullMeasuredScope = 1,
    ApprovedNarrowedScope = 2,
    DeferredResearchRemaining = 3,
}

public sealed record PrototypeWorkflowGap(
    string GapId,
    string PlannedS12Task,
    string PrototypeStep,
    string PlannedS12Workflow,
    string ExpectedTimingImpact);

public sealed record UtilityQualityVerification(
    bool IsVerified,
    bool IsDocumentCatalogValid,
    bool StrictLineExactMatch,
    bool MusicalStreamExactMatch,
    double BaseNeumeSer,
    double ComponentF1,
    double FthoraF1,
    double MartyriaF1,
    double IsonF1,
    double PrimaryLyricCer,
    double FoldedLyricCer,
    int TotalEditOperationsToGroundTruth,
    int UnresolvedUnknownCount,
    bool QualityGatePassed,
    string? FailureSummary);

public sealed record UtilityConditionMeasurement(
    UtilityConditionKind Condition,
    UtilityTrialMeasurementStatus Status,
    string WorkspacePsbookRelativePath,
    string? FinalPsbookSha256,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    double? ProviderLatencySeconds,
    double? AuthorActiveSeconds,
    double? TotalElapsedSeconds,
    int? ImportedNodeCount,
    int? ImportedUnknownCount,
    bool? RequiresDestinationContext,
    int? PreCorrectionEditOperations,
    UtilityQualityVerification? FinalQuality,
    string? ParticipantId,
    string? Notes);

public sealed record UtilityTrialPairRecord
{
    public UtilityTrialPairRecord(
        string pairId,
        string manualRegionId,
        string importRegionId,
        CorpusSplit split,
        CorpusModality modality,
        ImmutableArray<string> languages,
        UtilityTrialOrder assignedOrder,
        int referenceClusterCount,
        int referenceSyllableCount,
        UtilityConditionMeasurement manual,
        UtilityConditionMeasurement importAndCorrect)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pairId);
        ArgumentException.ThrowIfNullOrWhiteSpace(manualRegionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(importRegionId);
        ArgumentNullException.ThrowIfNull(manual);
        ArgumentNullException.ThrowIfNull(importAndCorrect);

        PairId = pairId;
        ManualRegionId = manualRegionId;
        ImportRegionId = importRegionId;
        Split = split;
        Modality = modality;
        Languages = ImmutableArrayEquality.Normalize(languages);
        AssignedOrder = assignedOrder;
        ReferenceClusterCount = referenceClusterCount;
        ReferenceSyllableCount = referenceSyllableCount;
        Manual = manual;
        ImportAndCorrect = importAndCorrect;
    }

    public string PairId { get; init; }

    public string ManualRegionId { get; init; }

    public string ImportRegionId { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public UtilityTrialOrder AssignedOrder { get; init; }

    public int ReferenceClusterCount { get; init; }

    public int ReferenceSyllableCount { get; init; }

    public UtilityConditionMeasurement Manual { get; init; }

    public UtilityConditionMeasurement ImportAndCorrect { get; init; }

    public bool Equals(UtilityTrialPairRecord? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(PairId, other.PairId, StringComparison.Ordinal)
            && string.Equals(ManualRegionId, other.ManualRegionId, StringComparison.Ordinal)
            && string.Equals(ImportRegionId, other.ImportRegionId, StringComparison.Ordinal)
            && Split == other.Split
            && Modality == other.Modality
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && AssignedOrder == other.AssignedOrder
            && ReferenceClusterCount == other.ReferenceClusterCount
            && ReferenceSyllableCount == other.ReferenceSyllableCount
            && Equals(Manual, other.Manual)
            && Equals(ImportAndCorrect, other.ImportAndCorrect);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(PairId, StringComparer.Ordinal);
        hash.Add(ManualRegionId, StringComparer.Ordinal);
        hash.Add(ImportRegionId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(Modality);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(AssignedOrder);
        hash.Add(ReferenceClusterCount);
        hash.Add(ReferenceSyllableCount);
        hash.Add(Manual);
        hash.Add(ImportAndCorrect);
        return hash.ToHashCode();
    }
}

public sealed record AuthorScopeDecision(
    AuthorScopeApprovalStatus Status,
    string? ApprovedScopeSummary,
    string? AuthorRationale,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc);

public sealed record UtilitySessionLog
{
    public UtilitySessionLog(
        string schemaVersion,
        string sessionId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        string corpusId,
        string corpusVersion,
        string notationCatalogVersion,
        string providerId,
        string modelId,
        CorpusSplit split,
        double targetMedianSavedTimePercent,
        ImmutableArray<PrototypeWorkflowGap> prototypeWorkflowGaps,
        ImmutableArray<UtilityTrialPairRecord> pairs,
        AuthorScopeDecision authorDecision,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authorDecision);

        SchemaVersion = schemaVersion;
        SessionId = sessionId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        NotationCatalogVersion = notationCatalogVersion;
        ProviderId = providerId;
        ModelId = modelId;
        Split = split;
        TargetMedianSavedTimePercent = targetMedianSavedTimePercent;
        PrototypeWorkflowGaps = ImmutableArrayEquality.Normalize(prototypeWorkflowGaps);
        Pairs = ImmutableArrayEquality.Normalize(pairs);
        AuthorDecision = authorDecision;
        Notes = notes;
    }

    public string SchemaVersion { get; init; }

    public string SessionId { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public string ProviderId { get; init; }

    public string ModelId { get; init; }

    public CorpusSplit Split { get; init; }

    public double TargetMedianSavedTimePercent { get; init; }

    public ImmutableArray<PrototypeWorkflowGap> PrototypeWorkflowGaps { get; init; }

    public ImmutableArray<UtilityTrialPairRecord> Pairs { get; init; }

    public AuthorScopeDecision AuthorDecision { get; init; }

    public string? Notes { get; init; }

    public bool Equals(UtilitySessionLog? other)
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
            && string.Equals(SessionId, other.SessionId, StringComparison.Ordinal)
            && CreatedAtUtc.Equals(other.CreatedAtUtc)
            && UpdatedAtUtc.Equals(other.UpdatedAtUtc)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && string.Equals(ProviderId, other.ProviderId, StringComparison.Ordinal)
            && string.Equals(ModelId, other.ModelId, StringComparison.Ordinal)
            && Split == other.Split
            && TargetMedianSavedTimePercent.Equals(other.TargetMedianSavedTimePercent)
            && ImmutableArrayEquality.SequenceEqual(PrototypeWorkflowGaps, other.PrototypeWorkflowGaps)
            && ImmutableArrayEquality.SequenceEqual(Pairs, other.Pairs)
            && Equals(AuthorDecision, other.AuthorDecision)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(SessionId, StringComparer.Ordinal);
        hash.Add(CreatedAtUtc);
        hash.Add(UpdatedAtUtc);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(ProviderId, StringComparer.Ordinal);
        hash.Add(ModelId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(TargetMedianSavedTimePercent);
        hash.Add(ImmutableArrayEquality.GetHashCode(PrototypeWorkflowGaps));
        hash.Add(ImmutableArrayEquality.GetHashCode(Pairs));
        hash.Add(AuthorDecision);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record UtilityPairComparisonResult
{
    public UtilityPairComparisonResult(
        string pairId,
        string manualRegionId,
        string importRegionId,
        UtilityTrialOrder assignedOrder,
        CorpusModality modality,
        ImmutableArray<string> languages,
        bool isPairCompleted,
        double? manualTotalSeconds,
        double? importProviderLatencySeconds,
        double? importCorrectionSeconds,
        double? importTotalSeconds,
        double? savedSeconds,
        double? savedTimePercent,
        bool? manualQualityPassed,
        bool? importQualityPassed,
        bool? noQualityDegradation,
        int? preCorrectionEditOperations,
        string? statusNote)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pairId);
        ArgumentException.ThrowIfNullOrWhiteSpace(manualRegionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(importRegionId);

        PairId = pairId;
        ManualRegionId = manualRegionId;
        ImportRegionId = importRegionId;
        AssignedOrder = assignedOrder;
        Modality = modality;
        Languages = ImmutableArrayEquality.Normalize(languages);
        IsPairCompleted = isPairCompleted;
        ManualTotalSeconds = manualTotalSeconds;
        ImportProviderLatencySeconds = importProviderLatencySeconds;
        ImportCorrectionSeconds = importCorrectionSeconds;
        ImportTotalSeconds = importTotalSeconds;
        SavedSeconds = savedSeconds;
        SavedTimePercent = savedTimePercent;
        ManualQualityPassed = manualQualityPassed;
        ImportQualityPassed = importQualityPassed;
        NoQualityDegradation = noQualityDegradation;
        PreCorrectionEditOperations = preCorrectionEditOperations;
        StatusNote = statusNote;
    }

    public string PairId { get; init; }

    public string ManualRegionId { get; init; }

    public string ImportRegionId { get; init; }

    public UtilityTrialOrder AssignedOrder { get; init; }

    public CorpusModality Modality { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public bool IsPairCompleted { get; init; }

    public double? ManualTotalSeconds { get; init; }

    public double? ImportProviderLatencySeconds { get; init; }

    public double? ImportCorrectionSeconds { get; init; }

    public double? ImportTotalSeconds { get; init; }

    public double? SavedSeconds { get; init; }

    public double? SavedTimePercent { get; init; }

    public bool? ManualQualityPassed { get; init; }

    public bool? ImportQualityPassed { get; init; }

    public bool? NoQualityDegradation { get; init; }

    public int? PreCorrectionEditOperations { get; init; }

    public string? StatusNote { get; init; }

    public bool Equals(UtilityPairComparisonResult? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(PairId, other.PairId, StringComparison.Ordinal)
            && string.Equals(ManualRegionId, other.ManualRegionId, StringComparison.Ordinal)
            && string.Equals(ImportRegionId, other.ImportRegionId, StringComparison.Ordinal)
            && AssignedOrder == other.AssignedOrder
            && Modality == other.Modality
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && IsPairCompleted == other.IsPairCompleted
            && Nullable.Equals(ManualTotalSeconds, other.ManualTotalSeconds)
            && Nullable.Equals(ImportProviderLatencySeconds, other.ImportProviderLatencySeconds)
            && Nullable.Equals(ImportCorrectionSeconds, other.ImportCorrectionSeconds)
            && Nullable.Equals(ImportTotalSeconds, other.ImportTotalSeconds)
            && Nullable.Equals(SavedSeconds, other.SavedSeconds)
            && Nullable.Equals(SavedTimePercent, other.SavedTimePercent)
            && ManualQualityPassed == other.ManualQualityPassed
            && ImportQualityPassed == other.ImportQualityPassed
            && NoQualityDegradation == other.NoQualityDegradation
            && PreCorrectionEditOperations == other.PreCorrectionEditOperations
            && string.Equals(StatusNote, other.StatusNote, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(PairId, StringComparer.Ordinal);
        hash.Add(ManualRegionId, StringComparer.Ordinal);
        hash.Add(ImportRegionId, StringComparer.Ordinal);
        hash.Add(AssignedOrder);
        hash.Add(Modality);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(IsPairCompleted);
        hash.Add(ManualTotalSeconds);
        hash.Add(ImportProviderLatencySeconds);
        hash.Add(ImportCorrectionSeconds);
        hash.Add(ImportTotalSeconds);
        hash.Add(SavedSeconds);
        hash.Add(SavedTimePercent);
        hash.Add(ManualQualityPassed);
        hash.Add(ImportQualityPassed);
        hash.Add(NoQualityDegradation);
        hash.Add(PreCorrectionEditOperations);
        hash.Add(StatusNote, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record UtilityAggregateMetrics(
    int PlannedPairCount,
    int CompletedPairCount,
    int ManualFirstPlannedCount,
    int ImportFirstPlannedCount,
    int ManualFirstCompletedCount,
    int ImportFirstCompletedCount,
    bool AlternatingOrderValid,
    bool OrderBalanced,
    int VerifiedQualityPassCount,
    bool AllCompletedPairsQualityVerified,
    double TargetMedianSavedTimePercent,
    double? MedianManualSeconds,
    double? MeanManualSeconds,
    double? MedianImportTotalSeconds,
    double? MeanImportTotalSeconds,
    double? MedianImportCorrectionSeconds,
    double? MedianImportProviderLatencySeconds,
    double? MedianSavedSeconds,
    double? MedianSavedTimePercent,
    double? MeanSavedTimePercent,
    double? MinSavedTimePercent,
    double? MaxSavedTimePercent,
    double? ManualFirstMedianSavedPercent,
    double? ImportFirstMedianSavedPercent);

public sealed record HarnessSelfVerificationEntry(
    string RegionId,
    bool ProviderSucceeded,
    double ProviderElapsedMs,
    bool ImporterSucceeded,
    int ImportedNodeCount,
    int ImportedUnknownCount,
    bool RequiresDestinationContext,
    bool PsbookRoundTripValid,
    bool GroundTruthProjectionExactMatch,
    int PreCorrectionEditOperations);

public sealed record RecognitionUtilityStudyReport
{
    public RecognitionUtilityStudyReport(
        string schemaVersion,
        string reportId,
        DateTimeOffset generatedAtUtc,
        string sessionId,
        string corpusId,
        string corpusVersion,
        string notationCatalogVersion,
        string providerId,
        string modelId,
        CorpusSplit split,
        UtilityGateOutcome outcome,
        bool gatePassed,
        string s12AdoptionGateStatus,
        UtilityAggregateMetrics aggregateMetrics,
        ImmutableArray<UtilityPairComparisonResult> pairResults,
        ImmutableArray<HarnessSelfVerificationEntry> harnessSelfVerification,
        ImmutableArray<PrototypeWorkflowGap> prototypeWorkflowGaps,
        AuthorScopeDecision authorDecision,
        ImmutableArray<string> limitations = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(reportId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(s12AdoptionGateStatus);
        ArgumentNullException.ThrowIfNull(aggregateMetrics);
        ArgumentNullException.ThrowIfNull(authorDecision);

        SchemaVersion = schemaVersion;
        ReportId = reportId;
        GeneratedAtUtc = generatedAtUtc;
        SessionId = sessionId;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        NotationCatalogVersion = notationCatalogVersion;
        ProviderId = providerId;
        ModelId = modelId;
        Split = split;
        Outcome = outcome;
        GatePassed = gatePassed;
        S12AdoptionGateStatus = s12AdoptionGateStatus;
        AggregateMetrics = aggregateMetrics;
        PairResults = ImmutableArrayEquality.Normalize(pairResults);
        HarnessSelfVerification = ImmutableArrayEquality.Normalize(harnessSelfVerification);
        PrototypeWorkflowGaps = ImmutableArrayEquality.Normalize(prototypeWorkflowGaps);
        AuthorDecision = authorDecision;
        Limitations = ImmutableArrayEquality.Normalize(limitations);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string SchemaVersion { get; init; }

    public string ReportId { get; init; }

    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string SessionId { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public string ProviderId { get; init; }

    public string ModelId { get; init; }

    public CorpusSplit Split { get; init; }

    public UtilityGateOutcome Outcome { get; init; }

    public bool GatePassed { get; init; }

    public string S12AdoptionGateStatus { get; init; }

    public UtilityAggregateMetrics AggregateMetrics { get; init; }

    public ImmutableArray<UtilityPairComparisonResult> PairResults { get; init; }

    public ImmutableArray<HarnessSelfVerificationEntry> HarnessSelfVerification { get; init; }

    public ImmutableArray<PrototypeWorkflowGap> PrototypeWorkflowGaps { get; init; }

    public AuthorScopeDecision AuthorDecision { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(RecognitionUtilityStudyReport? other)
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
            && string.Equals(SessionId, other.SessionId, StringComparison.Ordinal)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && string.Equals(ProviderId, other.ProviderId, StringComparison.Ordinal)
            && string.Equals(ModelId, other.ModelId, StringComparison.Ordinal)
            && Split == other.Split
            && Outcome == other.Outcome
            && GatePassed == other.GatePassed
            && string.Equals(S12AdoptionGateStatus, other.S12AdoptionGateStatus, StringComparison.Ordinal)
            && Equals(AggregateMetrics, other.AggregateMetrics)
            && ImmutableArrayEquality.SequenceEqual(PairResults, other.PairResults)
            && ImmutableArrayEquality.SequenceEqual(HarnessSelfVerification, other.HarnessSelfVerification)
            && ImmutableArrayEquality.SequenceEqual(PrototypeWorkflowGaps, other.PrototypeWorkflowGaps)
            && Equals(AuthorDecision, other.AuthorDecision)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(ReportId, StringComparer.Ordinal);
        hash.Add(GeneratedAtUtc);
        hash.Add(SessionId, StringComparer.Ordinal);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(ProviderId, StringComparer.Ordinal);
        hash.Add(ModelId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(Outcome);
        hash.Add(GatePassed);
        hash.Add(S12AdoptionGateStatus, StringComparer.Ordinal);
        hash.Add(AggregateMetrics);
        hash.Add(ImmutableArrayEquality.GetHashCode(PairResults));
        hash.Add(ImmutableArrayEquality.GetHashCode(HarnessSelfVerification));
        hash.Add(ImmutableArrayEquality.GetHashCode(PrototypeWorkflowGaps));
        hash.Add(AuthorDecision);
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
