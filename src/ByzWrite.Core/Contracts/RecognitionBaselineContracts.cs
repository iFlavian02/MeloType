using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum BaselineRunStatus
{
    Completed = 0,
    CompletedWithFailures = 1,
    BlockedFailClosed = 2,
    Cancelled = 3,
}

public enum BaselineSampleStatus
{
    Succeeded = 0,
    BlockedNotEligible = 1,
    BlockedMissingAuthorization = 2,
    BlockedMissingCredentials = 3,
    BlockedBudgetExceeded = 4,
    BlockedAuditFailed = 5,
    FailedInvalidRequest = 6,
    FailedTransport = 7,
    FailedTimeout = 8,
    FailedCancelled = 9,
    FailedHttpError = 10,
    FailedRateLimited = 11,
    FailedResponseFormat = 12,
    FailedSchemaValidation = 13,
    FailedCatalogValidation = 14,
}

public sealed record BaselineProviderConfigSnapshot(
    string ProviderId,
    OnlineApiProtocol ApiProtocol,
    string EndpointHost,
    string ModelId,
    string PromptVersion,
    string StructuredOutputSchemaVersion,
    string ContractVersion,
    string NotationCatalogVersion,
    double Temperature,
    int MaxOutputTokens,
    double TimeoutSeconds,
    int MaxRetries,
    TokenPricingRate? PricingRate,
    bool OnlineTransferAuthorized,
    string? AuthorizationReference);

public sealed record SequenceErrorMetrics(
    int ReferenceCount,
    int HypothesisCount,
    int Substitutions,
    int Insertions,
    int Deletions,
    double ErrorRate,
    bool ExactMatch);

public sealed record PrecisionRecallF1Metrics(
    int ReferenceCount,
    int HypothesisCount,
    int TruePositives,
    double Precision,
    double Recall,
    double F1);

public sealed record LyricErrorMetrics(
    int ReferenceCharCount,
    int HypothesisCharCount,
    int PrimaryEditDistance,
    double PrimaryCer,
    int DiagnosticFoldedEditDistance,
    double DiagnosticFoldedCer,
    int ReferenceSyllableCount,
    int HypothesisSyllableCount,
    int ExactPrimarySyllableMatches,
    int DiacriticOrCaseOnlySyllableDiffs);

public sealed record SampleCorrectnessMetrics(
    bool GroundTruthAvailable,
    SequenceErrorMetrics? BaseNeumeSequence,
    PrecisionRecallF1Metrics? ComponentAttachments,
    PrecisionRecallF1Metrics? Fthoras,
    PrecisionRecallF1Metrics? Martyrias,
    PrecisionRecallF1Metrics? IsonChanges,
    LyricErrorMetrics? Lyrics,
    bool? FragmentExactMatch);

public sealed record BaselineSampleResult
{
    public BaselineSampleResult(
        string regionId,
        string sourceId,
        CorpusSplit split,
        CorpusModality modality,
        ImmutableArray<string> languages,
        OnlineTransferEligibility onlineEligibility,
        BaselineSampleStatus status,
        bool transferAttempted,
        bool isSchemaValid,
        bool isCatalogValid,
        int schemaErrorCount,
        int catalogErrorCount,
        int attemptCount,
        int retryCount,
        double elapsedMs,
        int? httpStatusCode,
        string? resolvedModelVersion,
        TokenUsageMetrics? tokenUsage,
        decimal? estimatedCostUsd,
        int predictedClusterCount,
        int predictedComponentCount,
        int predictedMartyriaCount,
        int predictedUnknownCount,
        SampleCorrectnessMetrics correctness,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentNullException.ThrowIfNull(correctness);

        RegionId = regionId;
        SourceId = sourceId;
        Split = split;
        Modality = modality;
        Languages = ImmutableArrayEquality.Normalize(languages);
        OnlineEligibility = onlineEligibility;
        Status = status;
        TransferAttempted = transferAttempted;
        IsSchemaValid = isSchemaValid;
        IsCatalogValid = isCatalogValid;
        SchemaErrorCount = schemaErrorCount;
        CatalogErrorCount = catalogErrorCount;
        AttemptCount = attemptCount;
        RetryCount = retryCount;
        ElapsedMs = elapsedMs;
        HttpStatusCode = httpStatusCode;
        ResolvedModelVersion = resolvedModelVersion;
        TokenUsage = tokenUsage;
        EstimatedCostUsd = estimatedCostUsd;
        PredictedClusterCount = predictedClusterCount;
        PredictedComponentCount = predictedComponentCount;
        PredictedMartyriaCount = predictedMartyriaCount;
        PredictedUnknownCount = predictedUnknownCount;
        Correctness = correctness;
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string RegionId { get; init; }

    public string SourceId { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public OnlineTransferEligibility OnlineEligibility { get; init; }

    public BaselineSampleStatus Status { get; init; }

    public bool TransferAttempted { get; init; }

    public bool IsSchemaValid { get; init; }

    public bool IsCatalogValid { get; init; }

    public int SchemaErrorCount { get; init; }

    public int CatalogErrorCount { get; init; }

    public int AttemptCount { get; init; }

    public int RetryCount { get; init; }

    public double ElapsedMs { get; init; }

    public int? HttpStatusCode { get; init; }

    public string? ResolvedModelVersion { get; init; }

    public TokenUsageMetrics? TokenUsage { get; init; }

    public decimal? EstimatedCostUsd { get; init; }

    public int PredictedClusterCount { get; init; }

    public int PredictedComponentCount { get; init; }

    public int PredictedMartyriaCount { get; init; }

    public int PredictedUnknownCount { get; init; }

    public SampleCorrectnessMetrics Correctness { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(BaselineSampleResult? other)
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
            && Status == other.Status
            && TransferAttempted == other.TransferAttempted
            && IsSchemaValid == other.IsSchemaValid
            && IsCatalogValid == other.IsCatalogValid
            && SchemaErrorCount == other.SchemaErrorCount
            && CatalogErrorCount == other.CatalogErrorCount
            && AttemptCount == other.AttemptCount
            && RetryCount == other.RetryCount
            && ElapsedMs.Equals(other.ElapsedMs)
            && HttpStatusCode == other.HttpStatusCode
            && string.Equals(ResolvedModelVersion, other.ResolvedModelVersion, StringComparison.Ordinal)
            && Equals(TokenUsage, other.TokenUsage)
            && EstimatedCostUsd == other.EstimatedCostUsd
            && PredictedClusterCount == other.PredictedClusterCount
            && PredictedComponentCount == other.PredictedComponentCount
            && PredictedMartyriaCount == other.PredictedMartyriaCount
            && PredictedUnknownCount == other.PredictedUnknownCount
            && Equals(Correctness, other.Correctness)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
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
        hash.Add(Status);
        hash.Add(TransferAttempted);
        hash.Add(IsSchemaValid);
        hash.Add(IsCatalogValid);
        hash.Add(SchemaErrorCount);
        hash.Add(CatalogErrorCount);
        hash.Add(AttemptCount);
        hash.Add(RetryCount);
        hash.Add(ElapsedMs);
        hash.Add(HttpStatusCode);
        hash.Add(ResolvedModelVersion, StringComparer.Ordinal);
        hash.Add(TokenUsage);
        hash.Add(EstimatedCostUsd);
        hash.Add(PredictedClusterCount);
        hash.Add(PredictedComponentCount);
        hash.Add(PredictedMartyriaCount);
        hash.Add(PredictedUnknownCount);
        hash.Add(Correctness);
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}

public sealed record BaselineRunSummary(
    int TargetRegionCount,
    int AttemptedCount,
    int BlockedCount,
    int FailedCount,
    int TransportSuccessCount,
    int SchemaValidCount,
    int CatalogValidCount,
    int GroundTruthEvaluatedCount,
    int FragmentExactMatchCount,
    double SchemaValidityRate,
    double CatalogValidityRate,
    double FragmentExactMatchRate,
    SequenceErrorMetrics? AggregateBaseNeumeSequence,
    PrecisionRecallF1Metrics? AggregateComponentAttachments,
    PrecisionRecallF1Metrics? AggregateFthoras,
    PrecisionRecallF1Metrics? AggregateMartyrias,
    PrecisionRecallF1Metrics? AggregateIsonChanges,
    LyricErrorMetrics? AggregateLyrics,
    double TotalElapsedMs,
    double? MeanLatencyMs,
    double? MedianLatencyMs,
    double? P95LatencyMs,
    long TotalPromptTokens,
    long TotalOutputTokens,
    long TotalThinkingTokens,
    long TotalCachedInputTokens,
    long TotalTokens,
    decimal? TotalEstimatedCostUsd,
    decimal? MeanEstimatedCostUsdPerAttempt);

public sealed record RecognitionBaselineRunManifest
{
    public RecognitionBaselineRunManifest(
        string schemaVersion,
        string runId,
        DateTimeOffset startedAtUtc,
        DateTimeOffset completedAtUtc,
        string corpusId,
        string corpusVersion,
        CorpusSplit? targetSplit,
        BaselineRunStatus status,
        BaselineProviderConfigSnapshot providerConfig,
        BaselineRunSummary summary,
        ImmutableArray<BaselineSampleResult> samples = default,
        ImmutableArray<string> limitations = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusVersion);
        ArgumentNullException.ThrowIfNull(providerConfig);
        ArgumentNullException.ThrowIfNull(summary);

        SchemaVersion = schemaVersion;
        RunId = runId;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = completedAtUtc;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        TargetSplit = targetSplit;
        Status = status;
        ProviderConfig = providerConfig;
        Summary = summary;
        Samples = ImmutableArrayEquality.Normalize(samples);
        Limitations = ImmutableArrayEquality.Normalize(limitations);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string SchemaVersion { get; init; }

    public string RunId { get; init; }

    public DateTimeOffset StartedAtUtc { get; init; }

    public DateTimeOffset CompletedAtUtc { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public CorpusSplit? TargetSplit { get; init; }

    public BaselineRunStatus Status { get; init; }

    public BaselineProviderConfigSnapshot ProviderConfig { get; init; }

    public BaselineRunSummary Summary { get; init; }

    public ImmutableArray<BaselineSampleResult> Samples { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(RecognitionBaselineRunManifest? other)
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
            && string.Equals(RunId, other.RunId, StringComparison.Ordinal)
            && StartedAtUtc.Equals(other.StartedAtUtc)
            && CompletedAtUtc.Equals(other.CompletedAtUtc)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && TargetSplit == other.TargetSplit
            && Status == other.Status
            && Equals(ProviderConfig, other.ProviderConfig)
            && Equals(Summary, other.Summary)
            && ImmutableArrayEquality.SequenceEqual(Samples, other.Samples)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(RunId, StringComparer.Ordinal);
        hash.Add(StartedAtUtc);
        hash.Add(CompletedAtUtc);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(TargetSplit);
        hash.Add(Status);
        hash.Add(ProviderConfig);
        hash.Add(Summary);
        hash.Add(ImmutableArrayEquality.GetHashCode(Samples));
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
