using System.Collections.Immutable;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Infrastructure.Recognition;

/// <summary>
/// Online multimodal recognition provider supporting Google Gemini <c>generateContent</c>
/// and OpenAI-compatible Chat Completions with versioned structured output, per-attempt timeout,
/// cancellation, retry cap, ADR-004 fail-closed transfer gating, and sanitized telemetry.
/// </summary>
public sealed class OnlineMultimodalTranscriptionProvider : IInstrumentedTranscriptionProvider
{
    private const int MaxErrorSnippetChars = 400;

    private readonly OnlineMultimodalProviderOptions _options;
    private readonly NotationCatalog _catalog;
    private readonly HttpClient _httpClient;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly TokenPricingRate? _effectivePricingRate;
    private readonly string _systemInstruction;
    private readonly JsonObject _responseJsonSchema;

    public OnlineMultimodalTranscriptionProvider(
        OnlineMultimodalProviderOptions options,
        NotationCatalog catalog,
        HttpClient httpClient,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(httpClient);

        _options = options;
        _catalog = catalog;
        _httpClient = httpClient;
        _delayAsync = delayAsync ?? Task.Delay;
        _effectivePricingRate = options.PricingRate
            ?? OnlinePricingCatalog.TryGetDefaultRate(options.ApiProtocol, options.ModelId);
        _systemInstruction = TranscriptionStructuredOutputBuilder.BuildSystemInstruction(catalog);
        _responseJsonSchema = TranscriptionStructuredOutputBuilder.BuildProposalResponseJsonSchema();
    }

    public Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
        TranscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var diagnostic = Diagnostic.Error(
            DiagnosticCodes.TranscriptionNotEligibleOnline,
            "Fail-closed (ADR-004): call RecognizeWithTelemetryAsync with explicit per-sample OnlineTransferEligibility.",
            _options.ProviderId);

        return Task.FromResult(Result.Fail<TranscriptionProposal>(diagnostic));
    }

    public async Task<TranscriptionExecutionResult> RecognizeWithTelemetryAsync(
        TranscriptionRequest request,
        OnlineTransferEligibility transferEligibility,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sw = Stopwatch.StartNew();

        var requestDiags = TranscriptionContractValidator.ValidateRequest(request);
        if (requestDiags.Length > 0)
        {
            sw.Stop();
            return BuildFailureResult(requestDiags, attemptCount: 0, retryCount: 0, sw.Elapsed.TotalMilliseconds, null, null, null, null);
        }

        if (!transferEligibility.IsOnlineTransferPermitted())
        {
            sw.Stop();
            return BuildFailureResult(
                [Diagnostic.Error(
                    DiagnosticCodes.TranscriptionNotEligibleOnline,
                    $"Fail-closed (ADR-004): sample eligibility '{transferEligibility}' does not permit online provider transfer.",
                    _options.ProviderId)],
                attemptCount: 0,
                retryCount: 0,
                sw.Elapsed.TotalMilliseconds,
                null,
                null,
                null,
                null);
        }

        var configDiags = _options.ValidateConfiguration();
        if (configDiags.Length > 0)
        {
            sw.Stop();
            return BuildFailureResult(configDiags, attemptCount: 0, retryCount: 0, sw.Elapsed.TotalMilliseconds, null, null, null, null);
        }

        var maxAttempts = 1 + _options.MaxRetries;
        var attemptCount = 0;
        var retryCount = 0;
        int? lastHttpStatus = null;
        var lastDiagnostics = ImmutableArray<Diagnostic>.Empty;

        var userPrompt = TranscriptionStructuredOutputBuilder.BuildUserPrompt(request, _options.ProviderId, _options.ModelId);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            attemptCount = attempt;
            if (cancellationToken.IsCancellationRequested)
            {
                sw.Stop();
                return BuildFailureResult(
                    [Diagnostic.Error(DiagnosticCodes.TranscriptionCancelled, "Online transcription request was cancelled.", _options.ProviderId)],
                    attemptCount,
                    retryCount,
                    sw.Elapsed.TotalMilliseconds,
                    lastHttpStatus,
                    null,
                    null,
                    null);
            }

            using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCts.CancelAfter(_options.RequestTimeout);

            try
            {
                using var httpRequest = BuildHttpRequest(request, userPrompt);
                using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseContentRead, attemptCts.Token).ConfigureAwait(false);
                lastHttpStatus = (int)response.StatusCode;
                var body = await response.Content.ReadAsStringAsync(attemptCts.Token).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    sw.Stop();
                    return ProcessSuccessResponse(request, body, lastHttpStatus.Value, attemptCount, retryCount, sw.Elapsed.TotalMilliseconds);
                }

                var isTransient = IsTransientStatusCode(response.StatusCode);
                var errorCode = response.StatusCode == HttpStatusCode.TooManyRequests
                    ? DiagnosticCodes.TranscriptionRateLimited
                    : DiagnosticCodes.TranscriptionHttpError;
                var snippet = SanitizeAndTruncate(body);
                lastDiagnostics =
                [
                    Diagnostic.Error(
                        errorCode,
                        $"Provider returned HTTP {lastHttpStatus.Value} ({response.ReasonPhrase}). {snippet}".Trim(),
                        _options.ProviderId),
                ];

                if (!isTransient || attempt >= maxAttempts)
                {
                    sw.Stop();
                    return BuildFailureResult(lastDiagnostics, attemptCount, retryCount, sw.Elapsed.TotalMilliseconds, lastHttpStatus, null, null, null);
                }

                retryCount++;
                var delay = ComputeRetryDelay(attempt, response.Headers.RetryAfter);
                await _delayAsync(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                sw.Stop();
                return BuildFailureResult(
                    [Diagnostic.Error(DiagnosticCodes.TranscriptionCancelled, "Online transcription request was cancelled by caller.", _options.ProviderId)],
                    attemptCount,
                    retryCount,
                    sw.Elapsed.TotalMilliseconds,
                    lastHttpStatus,
                    null,
                    null,
                    null);
            }
            catch (OperationCanceledException)
            {
                lastDiagnostics =
                [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionTimeout,
                        $"Online transcription attempt {attempt} timed out after {_options.RequestTimeout.TotalSeconds:F1}s.",
                        _options.ProviderId),
                ];

                if (attempt >= maxAttempts)
                {
                    sw.Stop();
                    return BuildFailureResult(lastDiagnostics, attemptCount, retryCount, sw.Elapsed.TotalMilliseconds, lastHttpStatus, null, null, null);
                }

                retryCount++;
                await _delayAsync(ComputeRetryDelay(attempt, null), cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                lastDiagnostics =
                [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionTransportError,
                        $"Transport error on attempt {attempt}: {SanitizeAndTruncate(ex.Message)}",
                        _options.ProviderId),
                ];

                if (attempt >= maxAttempts)
                {
                    sw.Stop();
                    return BuildFailureResult(lastDiagnostics, attemptCount, retryCount, sw.Elapsed.TotalMilliseconds, lastHttpStatus, null, null, null);
                }

                retryCount++;
                await _delayAsync(ComputeRetryDelay(attempt, null), cancellationToken).ConfigureAwait(false);
            }
        }

        sw.Stop();
        return BuildFailureResult(lastDiagnostics, attemptCount, retryCount, sw.Elapsed.TotalMilliseconds, lastHttpStatus, null, null, null);
    }

    private HttpRequestMessage BuildHttpRequest(TranscriptionRequest request, string userPrompt)
    {
        return _options.ApiProtocol switch
        {
            OnlineApiProtocol.GeminiGenerateContent => BuildGeminiRequest(request, userPrompt),
            OnlineApiProtocol.OpenAiCompatibleChatCompletions => BuildOpenAiRequest(request, userPrompt),
            _ => throw new InvalidOperationException($"Unsupported OnlineApiProtocol: {_options.ApiProtocol}."),
        };
    }

    private HttpRequestMessage BuildGeminiRequest(TranscriptionRequest request, string userPrompt)
    {
        var baseUrl = _options.EndpointBaseUri.AbsoluteUri.TrimEnd('/');
        var uri = new Uri($"{baseUrl}/v1beta/models/{Uri.EscapeDataString(_options.ModelId)}:generateContent");

        var generationConfig = new JsonObject
        {
            ["temperature"] = _options.Temperature,
            ["maxOutputTokens"] = _options.MaxOutputTokens,
            ["responseMimeType"] = "application/json",
            ["responseJsonSchema"] = _responseJsonSchema.DeepClone(),
        };
        if (!string.IsNullOrWhiteSpace(_options.ThinkingLevel))
        {
            generationConfig["thinkingConfig"] = new JsonObject
            {
                ["thinkingLevel"] = _options.ThinkingLevel,
            };
        }

        var payload = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray(new JsonObject { ["text"] = _systemInstruction }),
            },
            ["contents"] = new JsonArray(
                new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray(
                        new JsonObject { ["text"] = userPrompt },
                        new JsonObject
                        {
                            ["inlineData"] = new JsonObject
                            {
                                ["mimeType"] = request.ImageMediaType,
                                ["data"] = request.ImageBase64,
                            },
                        }),
                }),
            ["generationConfig"] = generationConfig,
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        httpRequest.Headers.Add("x-goog-api-key", _options.ApiKey!);
        return httpRequest;
    }

    private HttpRequestMessage BuildOpenAiRequest(TranscriptionRequest request, string userPrompt)
    {
        var baseUrl = _options.EndpointBaseUri.AbsoluteUri.TrimEnd('/');
        var uri = new Uri($"{baseUrl}/v1/chat/completions");

        var dataUri = $"data:{request.ImageMediaType};base64,{request.ImageBase64}";
        var payload = new JsonObject
        {
            ["model"] = _options.ModelId,
            ["temperature"] = _options.Temperature,
            ["max_tokens"] = _options.MaxOutputTokens,
            ["messages"] = new JsonArray(
                new JsonObject
                {
                    ["role"] = "system",
                    ["content"] = _systemInstruction,
                },
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = new JsonArray(
                        new JsonObject { ["type"] = "text", ["text"] = userPrompt },
                        new JsonObject
                        {
                            ["type"] = "image_url",
                            ["image_url"] = new JsonObject { ["url"] = dataUri },
                        }),
                }),
            ["response_format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["json_schema"] = new JsonObject
                {
                    ["name"] = "byzwrite_transcription_proposal_v1",
                    ["strict"] = true,
                    ["schema"] = _responseJsonSchema.DeepClone(),
                },
            },
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey!);
        return httpRequest;
    }

    private TranscriptionExecutionResult ProcessSuccessResponse(
        TranscriptionRequest request,
        string responseBody,
        int httpStatusCode,
        int attemptCount,
        int retryCount,
        double elapsedMs)
    {
        string? rawText;
        string? resolvedModelVersion;
        string? responseId;
        TokenUsageMetrics? tokenUsage;
        ImmutableArray<Diagnostic> extractDiags;

        if (_options.ApiProtocol == OnlineApiProtocol.GeminiGenerateContent)
        {
            (rawText, resolvedModelVersion, responseId, tokenUsage, extractDiags) = ParseGeminiResponse(responseBody);
        }
        else
        {
            (rawText, resolvedModelVersion, responseId, tokenUsage, extractDiags) = ParseOpenAiResponse(responseBody);
        }

        var costUsd = OnlinePricingCatalog.EstimateCostUsd(tokenUsage, _effectivePricingRate);

        if (extractDiags.Length > 0 || string.IsNullOrWhiteSpace(rawText))
        {
            var diags = extractDiags.Length > 0
                ? extractDiags
                : [Diagnostic.Error(DiagnosticCodes.TranscriptionInvalidStructuredOutput, "Provider returned empty structured output text.", _options.ProviderId)];
            return BuildFailureResult(diags, attemptCount, retryCount, elapsedMs, httpStatusCode, resolvedModelVersion, responseId, tokenUsage, costUsd);
        }

        var cleanedJson = StripMarkdownJsonFence(rawText);
        var parsed = TranscriptionJsonCodec.DeserializeProposal(cleanedJson);
        if (parsed.IsFailure)
        {
            var sanitized = parsed.Error.Select(static d => new Diagnostic(d.Code, LogSanitizer.Sanitize(d.Message), d.Severity, d.SourceId)).ToImmutableArray();
            return BuildFailureResult(sanitized, attemptCount, retryCount, elapsedMs, httpStatusCode, resolvedModelVersion, responseId, tokenUsage, costUsd);
        }

        var proposal = parsed.Value;
        var metadataErrors = ValidateResponseMetadata(request, proposal);
        if (metadataErrors.Length > 0)
        {
            return new TranscriptionExecutionResult(
                proposal,
                new TranscriptionExecutionMetadata(
                    _options.ProviderId,
                    _options.ModelId,
                    resolvedModelVersion,
                    responseId,
                    _options.PromptVersion,
                    _options.StructuredOutputSchemaVersion,
                    attemptCount,
                    retryCount,
                    elapsedMs,
                    httpStatusCode,
                    tokenUsage,
                    costUsd,
                    isSchemaValid: false,
                    isCatalogValid: false),
                metadataErrors);
        }

        var catalogDiags = TranscriptionContractValidator.ValidateProposalAgainstCatalog(proposal, _catalog)
            .Select(static d => new Diagnostic(d.Code, LogSanitizer.Sanitize(d.Message), d.Severity, d.SourceId))
            .ToImmutableArray();

        var isCatalogValid = catalogDiags.Length == 0;

        return new TranscriptionExecutionResult(
            proposal,
            new TranscriptionExecutionMetadata(
                _options.ProviderId,
                _options.ModelId,
                resolvedModelVersion,
                responseId,
                _options.PromptVersion,
                _options.StructuredOutputSchemaVersion,
                attemptCount,
                retryCount,
                elapsedMs,
                httpStatusCode,
                tokenUsage,
                costUsd,
                isSchemaValid: true,
                isCatalogValid: isCatalogValid,
                catalogValidationDiagnostics: catalogDiags),
            catalogDiags);
    }

    private (string? Text, string? ModelVersion, string? ResponseId, TokenUsageMetrics? Usage, ImmutableArray<Diagnostic> Diagnostics)
        ParseGeminiResponse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            var modelVersion = root.TryGetProperty("modelVersion", out var mvEl) && mvEl.ValueKind == JsonValueKind.String
                ? mvEl.GetString()
                : null;
            var responseId = root.TryGetProperty("responseId", out var ridEl) && ridEl.ValueKind == JsonValueKind.String
                ? ridEl.GetString()
                : null;

            TokenUsageMetrics? usage = null;
            if (root.TryGetProperty("usageMetadata", out var umEl) && umEl.ValueKind == JsonValueKind.Object)
            {
                usage = new TokenUsageMetrics(
                    PromptTokens: ReadOptionalInt(umEl, "promptTokenCount"),
                    OutputTokens: ReadOptionalInt(umEl, "candidatesTokenCount"),
                    ThinkingTokens: ReadOptionalInt(umEl, "thoughtsTokenCount"),
                    CachedInputTokens: ReadOptionalInt(umEl, "cachedContentTokenCount"),
                    TotalTokens: ReadOptionalInt(umEl, "totalTokenCount"));
            }

            if (root.TryGetProperty("promptFeedback", out var pfEl)
                && pfEl.ValueKind == JsonValueKind.Object
                && pfEl.TryGetProperty("blockReason", out var brEl)
                && brEl.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(brEl.GetString()))
            {
                return (null, modelVersion, responseId, usage, [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionBlockedBySafety,
                        $"Gemini blocked the prompt (blockReason: {brEl.GetString()}).",
                        _options.ProviderId),
                ]);
            }

            if (!root.TryGetProperty("candidates", out var candArr)
                || candArr.ValueKind != JsonValueKind.Array
                || candArr.GetArrayLength() == 0)
            {
                return (null, modelVersion, responseId, usage, [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionInvalidStructuredOutput,
                        "Gemini response contained no candidates.",
                        _options.ProviderId),
                ]);
            }

            var candidate = candArr[0];
            if (candidate.TryGetProperty("finishReason", out var frEl) && frEl.ValueKind == JsonValueKind.String)
            {
                var finishReason = frEl.GetString();
                if (string.Equals(finishReason, "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
                {
                    return (null, modelVersion, responseId, usage, [
                        Diagnostic.Error(
                            DiagnosticCodes.TranscriptionResponseTruncated,
                            "Gemini response was truncated (finishReason: MAX_TOKENS).",
                            _options.ProviderId),
                    ]);
                }

                if (finishReason is not null
                    && (finishReason.Contains("SAFETY", StringComparison.OrdinalIgnoreCase)
                        || finishReason.Contains("RECITATION", StringComparison.OrdinalIgnoreCase)
                        || finishReason.Contains("PROHIBITED", StringComparison.OrdinalIgnoreCase)
                        || finishReason.Contains("BLOCKLIST", StringComparison.OrdinalIgnoreCase)))
                {
                    return (null, modelVersion, responseId, usage, [
                        Diagnostic.Error(
                            DiagnosticCodes.TranscriptionBlockedBySafety,
                            $"Gemini blocked the candidate (finishReason: {finishReason}).",
                            _options.ProviderId),
                    ]);
                }
            }

            var textBuilder = new StringBuilder();
            if (candidate.TryGetProperty("content", out var contentEl)
                && contentEl.ValueKind == JsonValueKind.Object
                && contentEl.TryGetProperty("parts", out var partsArr)
                && partsArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var part in partsArr.EnumerateArray())
                {
                    if (part.TryGetProperty("thought", out var thoughtEl) && thoughtEl.ValueKind == JsonValueKind.True)
                    {
                        continue;
                    }

                    if (part.TryGetProperty("text", out var textEl) && textEl.ValueKind == JsonValueKind.String)
                    {
                        textBuilder.Append(textEl.GetString());
                    }
                }
            }

            return (textBuilder.ToString(), modelVersion, responseId, usage, ImmutableArray<Diagnostic>.Empty);
        }
        catch (JsonException ex)
        {
            return (null, null, null, null, [
                Diagnostic.Error(
                    DiagnosticCodes.TranscriptionInvalidStructuredOutput,
                    $"Failed to parse Gemini JSON envelope: {SanitizeAndTruncate(ex.Message)}",
                    _options.ProviderId),
            ]);
        }
    }

    private (string? Text, string? ModelVersion, string? ResponseId, TokenUsageMetrics? Usage, ImmutableArray<Diagnostic> Diagnostics)
        ParseOpenAiResponse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            var modelVersion = root.TryGetProperty("model", out var mvEl) && mvEl.ValueKind == JsonValueKind.String
                ? mvEl.GetString()
                : null;
            var responseId = root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String
                ? idEl.GetString()
                : null;

            TokenUsageMetrics? usage = null;
            if (root.TryGetProperty("usage", out var umEl) && umEl.ValueKind == JsonValueKind.Object)
            {
                var cached = umEl.TryGetProperty("prompt_tokens_details", out var ptd) && ptd.ValueKind == JsonValueKind.Object
                    ? ReadOptionalInt(ptd, "cached_tokens")
                    : null;
                var reasoning = umEl.TryGetProperty("completion_tokens_details", out var ctd) && ctd.ValueKind == JsonValueKind.Object
                    ? ReadOptionalInt(ctd, "reasoning_tokens")
                    : null;
                usage = new TokenUsageMetrics(
                    PromptTokens: ReadOptionalInt(umEl, "prompt_tokens"),
                    OutputTokens: ReadOptionalInt(umEl, "completion_tokens"),
                    ThinkingTokens: reasoning,
                    CachedInputTokens: cached,
                    TotalTokens: ReadOptionalInt(umEl, "total_tokens"));
            }

            if (!root.TryGetProperty("choices", out var choicesArr)
                || choicesArr.ValueKind != JsonValueKind.Array
                || choicesArr.GetArrayLength() == 0)
            {
                return (null, modelVersion, responseId, usage, [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionInvalidStructuredOutput,
                        "OpenAI-compatible response contained no choices.",
                        _options.ProviderId),
                ]);
            }

            var choice = choicesArr[0];
            if (choice.TryGetProperty("finish_reason", out var frEl)
                && frEl.ValueKind == JsonValueKind.String
                && string.Equals(frEl.GetString(), "length", StringComparison.OrdinalIgnoreCase))
            {
                return (null, modelVersion, responseId, usage, [
                    Diagnostic.Error(
                        DiagnosticCodes.TranscriptionResponseTruncated,
                        "OpenAI-compatible response was truncated (finish_reason: length).",
                        _options.ProviderId),
                ]);
            }

            string? text = null;
            if (choice.TryGetProperty("message", out var msgEl)
                && msgEl.ValueKind == JsonValueKind.Object
                && msgEl.TryGetProperty("content", out var cEl)
                && cEl.ValueKind == JsonValueKind.String)
            {
                text = cEl.GetString();
            }

            return (text, modelVersion, responseId, usage, ImmutableArray<Diagnostic>.Empty);
        }
        catch (JsonException ex)
        {
            return (null, null, null, null, [
                Diagnostic.Error(
                    DiagnosticCodes.TranscriptionInvalidStructuredOutput,
                    $"Failed to parse OpenAI-compatible JSON envelope: {SanitizeAndTruncate(ex.Message)}",
                    _options.ProviderId),
            ]);
        }
    }

    private ImmutableArray<Diagnostic> ValidateResponseMetadata(TranscriptionRequest request, TranscriptionProposal proposal)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (!string.Equals(proposal.RequestId, request.RequestId, StringComparison.Ordinal))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionRequestMetadataMismatch,
                $"Proposal requestId '{proposal.RequestId}' does not match request '{request.RequestId}'.",
                _options.ProviderId));
        }

        if (!ContractVersions.IsMajorSupported(proposal.ContractVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionRequestMetadataMismatch,
                $"Proposal contractVersion '{proposal.ContractVersion}' is not supported (expected 1.x.y).",
                _options.ProviderId));
        }

        if (!string.Equals(proposal.NotationCatalogVersion, request.NotationCatalogVersion, StringComparison.Ordinal))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionRequestMetadataMismatch,
                $"Proposal notationCatalogVersion '{proposal.NotationCatalogVersion}' does not match request '{request.NotationCatalogVersion}'.",
                _options.ProviderId));
        }

        return diagnostics.ToImmutable();
    }

    private TranscriptionExecutionResult BuildFailureResult(
        ImmutableArray<Diagnostic> diagnostics,
        int attemptCount,
        int retryCount,
        double elapsedMs,
        int? httpStatusCode,
        string? resolvedModelVersion,
        string? providerResponseId,
        TokenUsageMetrics? tokenUsage,
        decimal? estimatedCostUsd = null)
        => new(
            proposal: null,
            metadata: new TranscriptionExecutionMetadata(
                _options.ProviderId,
                _options.ModelId,
                resolvedModelVersion,
                providerResponseId,
                _options.PromptVersion,
                _options.StructuredOutputSchemaVersion,
                attemptCount,
                retryCount,
                elapsedMs,
                httpStatusCode,
                tokenUsage,
                estimatedCostUsd,
                isSchemaValid: false,
                isCatalogValid: false),
            diagnostics: diagnostics);

    private TimeSpan ComputeRetryDelay(int attemptNumber, RetryConditionHeaderValue? retryAfter)
    {
        if (retryAfter?.Delta is { } delta && delta > TimeSpan.Zero)
        {
            return delta < _options.RequestTimeout ? delta : _options.RequestTimeout;
        }

        var scale = Math.Pow(2.0, Math.Max(0, attemptNumber - 1));
        var computed = TimeSpan.FromMilliseconds(_options.InitialRetryDelay.TotalMilliseconds * scale);
        return computed < _options.RequestTimeout ? computed : _options.RequestTimeout;
    }

    private static bool IsTransientStatusCode(HttpStatusCode statusCode)
        => statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static string StripMarkdownJsonFence(string rawText)
    {
        var trimmed = rawText.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var firstNewLine = trimmed.IndexOf('\n', StringComparison.Ordinal);
        if (firstNewLine < 0)
        {
            return trimmed;
        }

        var withoutOpening = trimmed[(firstNewLine + 1)..];
        var closingFence = withoutOpening.LastIndexOf("```", StringComparison.Ordinal);
        return closingFence >= 0 ? withoutOpening[..closingFence].Trim() : withoutOpening.Trim();
    }

    private static string SanitizeAndTruncate(string? value)
    {
        var sanitized = LogSanitizer.Sanitize(value).ReplaceLineEndings(" ").Trim();
        if (sanitized.Length <= MaxErrorSnippetChars)
        {
            return sanitized;
        }

        return sanitized[..MaxErrorSnippetChars] + "...";
    }

    private static int? ReadOptionalInt(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var val)
            ? val
            : null;
}
