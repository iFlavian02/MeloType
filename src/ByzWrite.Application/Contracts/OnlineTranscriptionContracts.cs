using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// Strictly immutable configuration for an online multimodal recognition provider.
/// Never serialize <see cref="ApiKey"/> into run manifests, logs, or documents; use <see cref="ToSanitizedSnapshot"/>.
/// </summary>
public sealed record OnlineMultimodalProviderOptions
{
    public const string DefaultPromptVersion = "s11.3-v1.0.0";
    public const string DefaultStructuredOutputSchemaVersion = "1.0.0";
    public const string DefaultGeminiModelId = "gemini-2.5-flash";
    public const string DefaultGeminiEndpoint = "https://generativelanguage.googleapis.com";
    public const string DefaultOpenAiEndpoint = "https://api.openai.com";

    private static readonly string[] PlaceholderKeyMarkers =
    [
        "YOUR_API_KEY",
        "CHANGE_ME",
        "<api-key>",
        "REPLACE_ME",
        "TODO",
    ];

    public OnlineMultimodalProviderOptions(
        string providerId,
        OnlineApiProtocol apiProtocol,
        Uri endpointBaseUri,
        string modelId,
        string? apiKey,
        bool allowOnlineTransfer = false,
        string? authorizationReference = null,
        TimeSpan? requestTimeout = null,
        int maxRetries = 2,
        TimeSpan? initialRetryDelay = null,
        double temperature = 0.0,
        int maxOutputTokens = 8192,
        string promptVersion = DefaultPromptVersion,
        string structuredOutputSchemaVersion = DefaultStructuredOutputSchemaVersion,
        TokenPricingRate? pricingRate = null,
        string? thinkingLevel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentNullException.ThrowIfNull(endpointBaseUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(promptVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(structuredOutputSchemaVersion);

        ProviderId = providerId.Trim();
        ApiProtocol = apiProtocol;
        EndpointBaseUri = endpointBaseUri;
        ModelId = modelId?.Trim() ?? string.Empty;
        ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
        AllowOnlineTransfer = allowOnlineTransfer;
        AuthorizationReference = string.IsNullOrWhiteSpace(authorizationReference) ? null : authorizationReference.Trim();
        RequestTimeout = requestTimeout ?? TimeSpan.FromSeconds(60);
        MaxRetries = maxRetries;
        InitialRetryDelay = initialRetryDelay ?? TimeSpan.FromMilliseconds(500);
        Temperature = temperature;
        MaxOutputTokens = maxOutputTokens;
        PromptVersion = promptVersion.Trim();
        StructuredOutputSchemaVersion = structuredOutputSchemaVersion.Trim();
        PricingRate = pricingRate;
        ThinkingLevel = string.IsNullOrWhiteSpace(thinkingLevel) ? null : thinkingLevel.Trim().ToUpperInvariant();
    }

    public string ProviderId { get; init; }

    public OnlineApiProtocol ApiProtocol { get; init; }

    public Uri EndpointBaseUri { get; init; }

    public string ModelId { get; init; }

    public string? ApiKey { get; init; }

    public bool AllowOnlineTransfer { get; init; }

    public string? AuthorizationReference { get; init; }

    public TimeSpan RequestTimeout { get; init; }

    public int MaxRetries { get; init; }

    public TimeSpan InitialRetryDelay { get; init; }

    public double Temperature { get; init; }

    public int MaxOutputTokens { get; init; }

    public string PromptVersion { get; init; }

    public string StructuredOutputSchemaVersion { get; init; }

    public TokenPricingRate? PricingRate { get; init; }

    public string? ThinkingLevel { get; init; }

    public ImmutableArray<Diagnostic> ValidateConfiguration()
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (!AllowOnlineTransfer || string.IsNullOrWhiteSpace(AuthorizationReference))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionMissingAuthorization,
                "Online transfer is disabled or missing an explicit ADR-004 authorization reference.",
                ProviderId));
        }

        if (string.IsNullOrWhiteSpace(ApiKey) || IsPlaceholderApiKey(ApiKey))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionMissingCredentials,
                "Online recognition API credentials are missing or still set to a placeholder value.",
                ProviderId));
        }

        if (!IsAllowedEndpointUri(EndpointBaseUri))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"Endpoint base URI must use HTTPS (or HTTP only for localhost/127.0.0.1). Host: '{EndpointBaseUri.Host}'.",
                ProviderId));
        }

        if (string.IsNullOrWhiteSpace(ModelId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                "ModelId cannot be empty.",
                ProviderId));
        }

        if (RequestTimeout <= TimeSpan.Zero || RequestTimeout > TimeSpan.FromSeconds(600))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"RequestTimeout must be between 0 and 600 seconds (got {RequestTimeout.TotalSeconds:F1}s).",
                ProviderId));
        }

        if (MaxRetries is < 0 or > 5)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"MaxRetries must be between 0 and 5 (got {MaxRetries}).",
                ProviderId));
        }

        if (InitialRetryDelay < TimeSpan.Zero || InitialRetryDelay > TimeSpan.FromSeconds(30))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"InitialRetryDelay must be between 0 and 30 seconds (got {InitialRetryDelay.TotalSeconds:F1}s).",
                ProviderId));
        }

        if (!double.IsFinite(Temperature) || Temperature < 0.0 || Temperature > 2.0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"Temperature must be a finite number in [0.0, 2.0] (got {Temperature}).",
                ProviderId));
        }

        if (MaxOutputTokens is < 256 or > 65536)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionInvalidConfig,
                $"MaxOutputTokens must be between 256 and 65536 (got {MaxOutputTokens}).",
                ProviderId));
        }

        return diagnostics.ToImmutable();
    }

    public BaselineProviderConfigSnapshot ToSanitizedSnapshot(string notationCatalogVersion)
        => new(
            ProviderId: ProviderId,
            ApiProtocol: ApiProtocol,
            EndpointHost: EndpointBaseUri.IsAbsoluteUri ? EndpointBaseUri.Host : "invalid-host",
            ModelId: ModelId,
            PromptVersion: PromptVersion,
            StructuredOutputSchemaVersion: StructuredOutputSchemaVersion,
            ContractVersion: ContractVersions.TranscriptionContractVersion,
            NotationCatalogVersion: notationCatalogVersion,
            Temperature: Temperature,
            MaxOutputTokens: MaxOutputTokens,
            TimeoutSeconds: RequestTimeout.TotalSeconds,
            MaxRetries: MaxRetries,
            PricingRate: PricingRate ?? OnlinePricingCatalog.TryGetDefaultRate(ApiProtocol, ModelId),
            OnlineTransferAuthorized: AllowOnlineTransfer,
            AuthorizationReference: AuthorizationReference);

    public override string ToString()
        => $"OnlineMultimodalProviderOptions {{ ProviderId = {ProviderId}, ApiProtocol = {ApiProtocol}, Host = {EndpointBaseUri.Host}, ModelId = {ModelId}, Authorized = {AllowOnlineTransfer}, HasApiKey = {!string.IsNullOrWhiteSpace(ApiKey)} }}";

    private static bool IsPlaceholderApiKey(string apiKey)
        => PlaceholderKeyMarkers.Any(marker => apiKey.Contains(marker, StringComparison.OrdinalIgnoreCase));

    private static bool IsAllowedEndpointUri(Uri uri)
    {
        if (!uri.IsAbsoluteUri)
        {
            return false;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}

/// <summary>
/// Published token pricing lookup and deterministic USD cost estimation.
/// Returns <c>null</c> for unknown models rather than fabricating pricing.
/// </summary>
public static class OnlinePricingCatalog
{
    public static TokenPricingRate? TryGetDefaultRate(OnlineApiProtocol protocol, string modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return null;
        }

        var normalized = modelId.Trim().ToLowerInvariant();
        if (protocol != OnlineApiProtocol.GeminiGenerateContent)
        {
            return null;
        }

        return normalized switch
        {
            "gemini-2.5-flash" => new TokenPricingRate(0.30m, 2.50m, 0.075m, "gemini-published-reference"),
            "gemini-2.5-pro" => new TokenPricingRate(1.25m, 10.00m, 0.3125m, "gemini-published-reference"),
            "gemini-3.5-flash-lite" => new TokenPricingRate(0.30m, 2.50m, 0.03m, "gemini-published-docs"),
            "gemini-3.6-flash" => new TokenPricingRate(0.75m, 3.75m, 0.075m, "gemini-published-reference"),
            "gemini-3.8-flash" => new TokenPricingRate(1.50m, 7.50m, 0.15m, "gemini-published-docs"),
            "gemini-4-hydrogen" => new TokenPricingRate(1.50m, 7.50m, 0.15m, "gemini-published-docs"),
            "gemini-4-carbon" => new TokenPricingRate(2.00m, 10.00m, 0.20m, "gemini-published-docs"),
            "gemini-4-neon" => new TokenPricingRate(3.00m, 15.00m, 0.30m, "gemini-published-docs"),
            _ => null,
        };
    }

    public static decimal? EstimateCostUsd(TokenUsageMetrics? usage, TokenPricingRate? rate)
    {
        if (usage is null || rate is null)
        {
            return null;
        }

        var prompt = Math.Max(0, usage.PromptTokens ?? 0);
        var cached = Math.Clamp(usage.CachedInputTokens ?? 0, 0, prompt);
        var uncachedPrompt = prompt - cached;
        var output = Math.Max(0, usage.OutputTokens ?? 0);
        var thinking = Math.Max(0, usage.ThinkingTokens ?? 0);

        var cachedRate = rate.CachedInputUsdPerMillionTokens ?? rate.InputUsdPerMillionTokens;
        var cost = (uncachedPrompt / 1_000_000m) * rate.InputUsdPerMillionTokens
                   + (cached / 1_000_000m) * cachedRate
                   + ((output + thinking) / 1_000_000m) * rate.OutputUsdPerMillionTokens;

        return decimal.Round(cost, 8, MidpointRounding.AwayFromZero);
    }
}
