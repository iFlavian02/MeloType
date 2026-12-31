using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Per-sample ADR-004 online transfer eligibility classification.
/// Fails closed: only <see cref="EligibleSynthetic"/> and <see cref="EligiblePublishedExplicit"/>
/// permit sending a sample to an external/online recognition provider.
/// </summary>
public enum OnlineTransferEligibility
{
    LocalOnlyPrivate = 0,
    LocalOnlyRestricted = 1,
    EligibleSynthetic = 2,
    EligiblePublishedExplicit = 3,
}

public static class OnlineTransferEligibilityExtensions
{
    public static bool IsOnlineTransferPermitted(this OnlineTransferEligibility eligibility)
        => eligibility is OnlineTransferEligibility.EligibleSynthetic
            or OnlineTransferEligibility.EligiblePublishedExplicit;

    public static int GetPermissivenessRank(this OnlineTransferEligibility eligibility)
        => eligibility switch
        {
            OnlineTransferEligibility.LocalOnlyPrivate => 0,
            OnlineTransferEligibility.LocalOnlyRestricted => 1,
            OnlineTransferEligibility.EligibleSynthetic => 2,
            OnlineTransferEligibility.EligiblePublishedExplicit => 3,
            _ => -1,
        };
}

public sealed record BoundingBox(double X, double Y, double Width, double Height);

public sealed record TranscriptionRegion(
    double X,
    double Y,
    double Width,
    double Height,
    double RotationDegrees = 0.0);

public sealed record TranscriptionOptions(
    bool ExpectPolytonicGreek = false,
    bool DetectIson = true,
    bool DetectMartyria = true);

public sealed record TranscriptionRequest
{
    public TranscriptionRequest(
        string requestId,
        string contractVersion,
        string notationCatalogVersion,
        int sourcePage,
        TranscriptionRegion region,
        string imageMediaType,
        string imageBase64,
        ImmutableArray<string> languages,
        TranscriptionOptions? hints = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(contractVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);
        ArgumentNullException.ThrowIfNull(region);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageMediaType);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageBase64);

        RequestId = requestId;
        ContractVersion = contractVersion;
        NotationCatalogVersion = notationCatalogVersion;
        SourcePage = sourcePage;
        Region = region;
        ImageMediaType = imageMediaType;
        ImageBase64 = imageBase64;
        Languages = ImmutableArrayEquality.Normalize(languages);
        Hints = hints;
    }

    public string RequestId { get; init; }

    public string ContractVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public int SourcePage { get; init; }

    public TranscriptionRegion Region { get; init; }

    public string ImageMediaType { get; init; }

    public string ImageBase64 { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public TranscriptionOptions? Hints { get; init; }

    public static string CreateRequestId() => $"req_{Guid.NewGuid():N}";

    public bool Equals(TranscriptionRequest? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(RequestId, other.RequestId, StringComparison.Ordinal)
            && string.Equals(ContractVersion, other.ContractVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && SourcePage == other.SourcePage
            && Equals(Region, other.Region)
            && string.Equals(ImageMediaType, other.ImageMediaType, StringComparison.Ordinal)
            && string.Equals(ImageBase64, other.ImageBase64, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && Equals(Hints, other.Hints);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(RequestId, StringComparer.Ordinal);
        hash.Add(ContractVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(SourcePage);
        hash.Add(Region);
        hash.Add(ImageMediaType, StringComparer.Ordinal);
        hash.Add(ImageBase64, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(Hints);
        return hash.ToHashCode();
    }
}

public sealed record TranscriptionComponentProposal(
    SignId SignId,
    SemanticRole SemanticRole,
    AnchorRole AnchorRole,
    BoundingBox? Bounds = null);

public sealed record TranscriptionClusterProposal
{
    public TranscriptionClusterProposal(
        int orderIndex,
        SignId baseSignId,
        ImmutableArray<TranscriptionComponentProposal> components = default,
        string? lyrics = null,
        IsonChange? isonChange = null,
        BoundingBox? bounds = null,
        double? confidence = null)
    {
        OrderIndex = orderIndex;
        BaseSignId = baseSignId;
        Components = ImmutableArrayEquality.Normalize(components);
        Lyrics = lyrics;
        IsonChange = isonChange;
        Bounds = bounds;
        Confidence = confidence;
    }

    public int OrderIndex { get; init; }

    public SignId BaseSignId { get; init; }

    public ImmutableArray<TranscriptionComponentProposal> Components { get; init; }

    public string? Lyrics { get; init; }

    public IsonChange? IsonChange { get; init; }

    public BoundingBox? Bounds { get; init; }

    public double? Confidence { get; init; }

    public bool Equals(TranscriptionClusterProposal? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return OrderIndex == other.OrderIndex
            && BaseSignId == other.BaseSignId
            && ImmutableArrayEquality.SequenceEqual(Components, other.Components)
            && string.Equals(Lyrics, other.Lyrics, StringComparison.Ordinal)
            && Equals(IsonChange, other.IsonChange)
            && Equals(Bounds, other.Bounds)
            && Nullable.Equals(Confidence, other.Confidence);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(OrderIndex);
        hash.Add(BaseSignId);
        hash.Add(ImmutableArrayEquality.GetHashCode(Components));
        hash.Add(Lyrics, StringComparer.Ordinal);
        hash.Add(IsonChange);
        hash.Add(Bounds);
        hash.Add(Confidence);
        return hash.ToHashCode();
    }
}

public sealed record TranscriptionMartyriaProposal(
    int OrderIndex,
    SignId NoteSignId,
    SignId? ModeSignId,
    PitchDescriptor TargetPitch,
    MartyriaRole MusicalRole,
    BoundingBox? Bounds = null);

public sealed record TranscriptionUnknown(
    string Reason,
    BoundingBox Bounds,
    string? CandidateText = null);

public sealed record TranscriptionLineProposal
{
    public TranscriptionLineProposal(
        int lineIndex,
        ImmutableArray<TranscriptionClusterProposal> clusters = default,
        ImmutableArray<TranscriptionMartyriaProposal> martyrias = default)
    {
        LineIndex = lineIndex;
        Clusters = ImmutableArrayEquality.Normalize(clusters);
        Martyrias = ImmutableArrayEquality.Normalize(martyrias);
    }

    public int LineIndex { get; init; }

    public ImmutableArray<TranscriptionClusterProposal> Clusters { get; init; }

    public ImmutableArray<TranscriptionMartyriaProposal> Martyrias { get; init; }

    public bool Equals(TranscriptionLineProposal? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return LineIndex == other.LineIndex
            && ImmutableArrayEquality.SequenceEqual(Clusters, other.Clusters)
            && ImmutableArrayEquality.SequenceEqual(Martyrias, other.Martyrias);
    }

    public override int GetHashCode()
        => HashCode.Combine(
            LineIndex,
            ImmutableArrayEquality.GetHashCode(Clusters),
            ImmutableArrayEquality.GetHashCode(Martyrias));
}

public sealed record TranscriptionProposal
{
    public TranscriptionProposal(
        string requestId,
        string contractVersion,
        string notationCatalogVersion,
        string providerId,
        string modelId,
        bool hasLeadingContext,
        ImmutableArray<TranscriptionLineProposal> lines,
        ImmutableArray<TranscriptionUnknown> unknowns = default,
        ImmutableArray<Diagnostic> diagnostics = default,
        double? confidence = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(contractVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);

        RequestId = requestId;
        ContractVersion = contractVersion;
        NotationCatalogVersion = notationCatalogVersion;
        ProviderId = providerId;
        ModelId = modelId;
        HasLeadingContext = hasLeadingContext;
        Lines = ImmutableArrayEquality.Normalize(lines);
        Unknowns = ImmutableArrayEquality.Normalize(unknowns);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
        Confidence = confidence;
    }

    public string RequestId { get; init; }

    public string ContractVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public string ProviderId { get; init; }

    public string ModelId { get; init; }

    public bool HasLeadingContext { get; init; }

    public ImmutableArray<TranscriptionLineProposal> Lines { get; init; }

    public ImmutableArray<TranscriptionUnknown> Unknowns { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public double? Confidence { get; init; }

    public bool Equals(TranscriptionProposal? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(RequestId, other.RequestId, StringComparison.Ordinal)
            && string.Equals(ContractVersion, other.ContractVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && string.Equals(ProviderId, other.ProviderId, StringComparison.Ordinal)
            && string.Equals(ModelId, other.ModelId, StringComparison.Ordinal)
            && HasLeadingContext == other.HasLeadingContext
            && ImmutableArrayEquality.SequenceEqual(Lines, other.Lines)
            && ImmutableArrayEquality.SequenceEqual(Unknowns, other.Unknowns)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics)
            && Nullable.Equals(Confidence, other.Confidence);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(RequestId, StringComparer.Ordinal);
        hash.Add(ContractVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(ProviderId, StringComparer.Ordinal);
        hash.Add(ModelId, StringComparer.Ordinal);
        hash.Add(HasLeadingContext);
        hash.Add(ImmutableArrayEquality.GetHashCode(Lines));
        hash.Add(ImmutableArrayEquality.GetHashCode(Unknowns));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        hash.Add(Confidence);
        return hash.ToHashCode();
    }
}

public enum OnlineApiProtocol
{
    GeminiGenerateContent = 0,
    OpenAiCompatibleChatCompletions = 1,
}

public sealed record TokenUsageMetrics(
    int? PromptTokens,
    int? OutputTokens,
    int? ThinkingTokens,
    int? CachedInputTokens,
    int? TotalTokens);

public sealed record TokenPricingRate(
    decimal InputUsdPerMillionTokens,
    decimal OutputUsdPerMillionTokens,
    decimal? CachedInputUsdPerMillionTokens = null,
    string PricingSource = "configured");

public sealed record TranscriptionExecutionMetadata
{
    public TranscriptionExecutionMetadata(
        string providerId,
        string modelId,
        string? resolvedModelVersion,
        string? providerResponseId,
        string promptVersion,
        string structuredOutputSchemaVersion,
        int attemptCount,
        int retryCount,
        double elapsedMs,
        int? httpStatusCode,
        TokenUsageMetrics? tokenUsage,
        decimal? estimatedCostUsd,
        bool isSchemaValid,
        bool isCatalogValid,
        ImmutableArray<Diagnostic> catalogValidationDiagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(promptVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(structuredOutputSchemaVersion);

        ProviderId = providerId;
        ModelId = modelId;
        ResolvedModelVersion = resolvedModelVersion;
        ProviderResponseId = providerResponseId;
        PromptVersion = promptVersion;
        StructuredOutputSchemaVersion = structuredOutputSchemaVersion;
        AttemptCount = attemptCount;
        RetryCount = retryCount;
        ElapsedMs = elapsedMs;
        HttpStatusCode = httpStatusCode;
        TokenUsage = tokenUsage;
        EstimatedCostUsd = estimatedCostUsd;
        IsSchemaValid = isSchemaValid;
        IsCatalogValid = isCatalogValid;
        CatalogValidationDiagnostics = ImmutableArrayEquality.Normalize(catalogValidationDiagnostics);
    }

    public string ProviderId { get; init; }

    public string ModelId { get; init; }

    public string? ResolvedModelVersion { get; init; }

    public string? ProviderResponseId { get; init; }

    public string PromptVersion { get; init; }

    public string StructuredOutputSchemaVersion { get; init; }

    public int AttemptCount { get; init; }

    public int RetryCount { get; init; }

    public double ElapsedMs { get; init; }

    public int? HttpStatusCode { get; init; }

    public TokenUsageMetrics? TokenUsage { get; init; }

    public decimal? EstimatedCostUsd { get; init; }

    public bool IsSchemaValid { get; init; }

    public bool IsCatalogValid { get; init; }

    public ImmutableArray<Diagnostic> CatalogValidationDiagnostics { get; init; }

    public bool Equals(TranscriptionExecutionMetadata? other)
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
            && string.Equals(ModelId, other.ModelId, StringComparison.Ordinal)
            && string.Equals(ResolvedModelVersion, other.ResolvedModelVersion, StringComparison.Ordinal)
            && string.Equals(ProviderResponseId, other.ProviderResponseId, StringComparison.Ordinal)
            && string.Equals(PromptVersion, other.PromptVersion, StringComparison.Ordinal)
            && string.Equals(StructuredOutputSchemaVersion, other.StructuredOutputSchemaVersion, StringComparison.Ordinal)
            && AttemptCount == other.AttemptCount
            && RetryCount == other.RetryCount
            && ElapsedMs.Equals(other.ElapsedMs)
            && HttpStatusCode == other.HttpStatusCode
            && Equals(TokenUsage, other.TokenUsage)
            && EstimatedCostUsd == other.EstimatedCostUsd
            && IsSchemaValid == other.IsSchemaValid
            && IsCatalogValid == other.IsCatalogValid
            && ImmutableArrayEquality.SequenceEqual(CatalogValidationDiagnostics, other.CatalogValidationDiagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ProviderId, StringComparer.Ordinal);
        hash.Add(ModelId, StringComparer.Ordinal);
        hash.Add(ResolvedModelVersion, StringComparer.Ordinal);
        hash.Add(ProviderResponseId, StringComparer.Ordinal);
        hash.Add(PromptVersion, StringComparer.Ordinal);
        hash.Add(StructuredOutputSchemaVersion, StringComparer.Ordinal);
        hash.Add(AttemptCount);
        hash.Add(RetryCount);
        hash.Add(ElapsedMs);
        hash.Add(HttpStatusCode);
        hash.Add(TokenUsage);
        hash.Add(EstimatedCostUsd);
        hash.Add(IsSchemaValid);
        hash.Add(IsCatalogValid);
        hash.Add(ImmutableArrayEquality.GetHashCode(CatalogValidationDiagnostics));
        return hash.ToHashCode();
    }
}

public sealed record TranscriptionExecutionResult
{
    public TranscriptionExecutionResult(
        TranscriptionProposal? proposal,
        TranscriptionExecutionMetadata metadata,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        Proposal = proposal;
        Metadata = metadata;
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public TranscriptionProposal? Proposal { get; init; }

    public TranscriptionExecutionMetadata Metadata { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool IsSuccess
        => Proposal is not null
           && Metadata.IsSchemaValid
           && Metadata.IsCatalogValid
           && !Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);

    public bool Equals(TranscriptionExecutionResult? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Equals(Proposal, other.Proposal)
            && Equals(Metadata, other.Metadata)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
        => HashCode.Combine(Proposal, Metadata, ImmutableArrayEquality.GetHashCode(Diagnostics));
}
