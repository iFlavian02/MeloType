using System.Collections.Immutable;
using System.Net;
using System.Text;
using System.Text.Json;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Recognition;
using Xunit;

namespace ByzWrite.UnitTests.Recognition;

public sealed class OnlineMultimodalProviderTests
{
    private static readonly NotationCatalog Catalog = LoadRepoCatalog();

    [Theory]
    [InlineData(OnlineTransferEligibility.LocalOnlyPrivate)]
    [InlineData(OnlineTransferEligibility.LocalOnlyRestricted)]
    public async Task Fails_closed_before_http_on_non_eligible_sample(OnlineTransferEligibility eligibility)
    {
        var handler = new StubHttpMessageHandler((_, _) => throw new InvalidOperationException("HTTP must not be called."));
        using var http = new HttpClient(handler);
        var provider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), eligibility, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, handler.CallCount);
        Assert.Equal(0, result.Metadata.AttemptCount);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionNotEligibleOnline);
    }

    [Fact]
    public async Task ITranscriptionProvider_RecognizeAsync_fails_closed_without_explicit_eligibility()
    {
        var handler = new StubHttpMessageHandler((_, _) => throw new InvalidOperationException("HTTP must not be called."));
        using var http = new HttpClient(handler);
        var provider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, http, InstantDelay);

        var result = await ((ITranscriptionProvider)provider).RecognizeAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(0, handler.CallCount);
        Assert.Equal(DiagnosticCodes.TranscriptionNotEligibleOnline, result.Error.Code);
    }

    [Theory]
    [InlineData(false, "ADR-004:ok")]
    [InlineData(true, null)]
    [InlineData(true, "   ")]
    public async Task Fails_closed_before_http_when_authorization_missing(bool allow, string? authRef)
    {
        var handler = new StubHttpMessageHandler((_, _) => throw new InvalidOperationException("HTTP must not be called."));
        using var http = new HttpClient(handler);
        var options = CreateGeminiOptions() with { AllowOnlineTransfer = allow, AuthorizationReference = authRef };
        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, handler.CallCount);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionMissingAuthorization);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("YOUR_API_KEY")]
    [InlineData("CHANGE_ME")]
    public async Task Fails_closed_before_http_when_credentials_missing_or_placeholder(string? apiKey)
    {
        var handler = new StubHttpMessageHandler((_, _) => throw new InvalidOperationException("HTTP must not be called."));
        using var http = new HttpClient(handler);
        var options = CreateGeminiOptions() with { ApiKey = apiKey };
        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, handler.CallCount);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionMissingCredentials);
    }

    [Fact]
    public async Task Gemini_happy_path_sends_header_key_flat_schema_skips_thoughts_and_computes_cost()
    {
        var request = CreateRequest();
        var proposalJson = TranscriptionJsonCodec.SerializeProposal(CreateValidProposal(request, "gemini-baseline", "gemini-2.5-flash"));
        string? capturedUri = null;
        string? capturedKeyHeader = null;
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedUri = req.RequestUri?.AbsoluteUri;
            capturedKeyHeader = req.Headers.TryGetValues("x-goog-api-key", out var vals) ? string.Join(",", vals) : null;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);

            var envelope = JsonSerializer.Serialize(new
            {
                modelVersion = "gemini-2.5-flash-001",
                responseId = "resp_123",
                candidates = new[]
                {
                    new
                    {
                        finishReason = "STOP",
                        content = new
                        {
                            parts = new object[]
                            {
                                new { text = "{\"ignored\":true}", thought = true },
                                new { text = proposalJson },
                            },
                        },
                    },
                },
                usageMetadata = new
                {
                    promptTokenCount = 1000,
                    candidatesTokenCount = 500,
                    thoughtsTokenCount = 200,
                    cachedContentTokenCount = 0,
                    totalTokenCount = 1700,
                },
            });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(envelope, Encoding.UTF8, "application/json"),
            };
        });

        using var http = new HttpClient(handler);
        var provider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(request, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(result.Metadata.IsSchemaValid);
        Assert.True(result.Metadata.IsCatalogValid);
        Assert.Equal("gemini-2.5-flash-001", result.Metadata.ResolvedModelVersion);
        Assert.Equal("resp_123", result.Metadata.ProviderResponseId);
        Assert.Equal(1, result.Metadata.AttemptCount);
        Assert.Equal(0, result.Metadata.RetryCount);
        Assert.NotNull(capturedUri);
        Assert.DoesNotContain("AIza", capturedUri, StringComparison.Ordinal);
        Assert.Equal("AIzaTestSecretKey1234567890", capturedKeyHeader);

        Assert.NotNull(capturedBody);
        Assert.Contains("\"responseMimeType\":\"application/json\"", capturedBody, StringComparison.Ordinal);
        Assert.Contains("\"responseJsonSchema\"", capturedBody, StringComparison.Ordinal);
        Assert.DoesNotContain("\"$defs\"", capturedBody, StringComparison.Ordinal);
        Assert.DoesNotContain("\"$ref\"", capturedBody, StringComparison.Ordinal);
        Assert.DoesNotContain("\"oneOf\"", capturedBody, StringComparison.Ordinal);

        // 1000 * $0.30/M + (500 + 200) * $2.50/M = 0.0003 + 0.00175 = 0.00205
        Assert.Equal(0.00205m, result.Metadata.EstimatedCostUsd);
    }

    [Fact]
    public async Task OpenAi_compatible_happy_path_parses_structured_output()
    {
        var request = CreateRequest();
        var proposalJson = TranscriptionJsonCodec.SerializeProposal(CreateValidProposal(request, "openai-baseline", "gpt-4o-mini"));
        string? capturedAuth = null;
        string? capturedUri = null;

        var handler = new StubHttpMessageHandler((req, _) =>
        {
            capturedUri = req.RequestUri?.AbsoluteUri;
            capturedAuth = req.Headers.Authorization?.ToString();

            var envelope = JsonSerializer.Serialize(new
            {
                id = "chatcmpl_1",
                model = "gpt-4o-mini-2024",
                choices = new[]
                {
                    new
                    {
                        finish_reason = "stop",
                        message = new { content = proposalJson },
                    },
                },
                usage = new
                {
                    prompt_tokens = 800,
                    completion_tokens = 400,
                    total_tokens = 1200,
                },
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(envelope, Encoding.UTF8, "application/json"),
            });
        });

        using var http = new HttpClient(handler);
        var options = new OnlineMultimodalProviderOptions(
            providerId: "openai-baseline",
            apiProtocol: OnlineApiProtocol.OpenAiCompatibleChatCompletions,
            endpointBaseUri: new Uri("https://api.openai.com"),
            modelId: "gpt-4o-mini",
            apiKey: "sk-test-1234567890",
            allowOnlineTransfer: true,
            authorizationReference: "ADR-004:unit-test");

        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);
        var result = await provider.RecognizeWithTelemetryAsync(request, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("https://api.openai.com/v1/chat/completions", capturedUri);
        Assert.Equal("Bearer sk-test-1234567890", capturedAuth);
        Assert.Equal("gpt-4o-mini-2024", result.Metadata.ResolvedModelVersion);
        Assert.Null(result.Metadata.EstimatedCostUsd); // unknown model pricing must remain null
    }

    [Fact]
    public async Task Schema_valid_but_catalog_invalid_proposal_keeps_flags_distinct()
    {
        var request = CreateRequest();
        var badProposal = new TranscriptionProposal(
            request.RequestId,
            ContractVersions.TranscriptionContractVersion,
            Catalog.CatalogVersion,
            "gemini-baseline",
            "gemini-2.5-flash",
            hasLeadingContext: true,
            lines:
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            0,
                            new SignId("neume.invented_by_model"),
                            lyrics: "Doam-"),
                    ]),
            ]);

        var envelope = WrapGeminiText(TranscriptionJsonCodec.SerializeProposal(badProposal));
        using var http = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(envelope, Encoding.UTF8, "application/json"),
            })));
        var provider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(request, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.True(result.Metadata.IsSchemaValid);
        Assert.False(result.Metadata.IsCatalogValid);
        Assert.NotNull(result.Proposal);
        Assert.Contains(result.Metadata.CatalogValidationDiagnostics, d => d.Code == DiagnosticCodes.CatUnknownSignId);
    }

    [Fact]
    public async Task Retries_transient_429_and_503_up_to_cap_then_stops()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("{\"error\":\"rate limited\"}", Encoding.UTF8, "application/json"),
            }));

        using var http = new HttpClient(handler);
        var options = CreateGeminiOptions() with { MaxRetries = 2 };
        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(3, handler.CallCount);
        Assert.Equal(3, result.Metadata.AttemptCount);
        Assert.Equal(2, result.Metadata.RetryCount);
        Assert.Equal(429, result.Metadata.HttpStatusCode);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionRateLimited);
    }

    [Fact]
    public async Task Non_retryable_401_stops_after_one_attempt_and_sanitizes_leaked_key()
    {
        var leakedKey = "AIzaLeakedKeyShouldNeverAppear12345";
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent($"Invalid key: {leakedKey}", Encoding.UTF8, "text/plain"),
            }));

        using var http = new HttpClient(handler);
        var provider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(1, handler.CallCount);
        Assert.Equal(401, result.Metadata.HttpStatusCode);
        Assert.All(result.Diagnostics, d => Assert.DoesNotContain(leakedKey, d.Message, StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("[REDACTED]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Per_attempt_timeout_returns_timeout_diagnostic()
    {
        var handler = new StubHttpMessageHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var http = new HttpClient(handler);
        var options = CreateGeminiOptions() with { RequestTimeout = TimeSpan.FromMilliseconds(40), MaxRetries = 0 };
        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(1, result.Metadata.AttemptCount);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionTimeout);
    }

    [Fact]
    public async Task Caller_cancellation_stops_immediately_without_retries()
    {
        using var cts = new CancellationTokenSource();
        var handler = new StubHttpMessageHandler((_, _) =>
        {
            cts.Cancel();
            throw new OperationCanceledException(cts.Token);
        });

        using var http = new HttpClient(handler);
        var options = CreateGeminiOptions() with { MaxRetries = 3 };
        var provider = new OnlineMultimodalTranscriptionProvider(options, Catalog, http, InstantDelay);

        var result = await provider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, cts.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal(1, handler.CallCount);
        Assert.Equal(0, result.Metadata.RetryCount);
        Assert.Contains(result.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionCancelled);
    }

    [Fact]
    public async Task Gemini_safety_block_and_max_tokens_report_specific_diagnostics()
    {
        var safetyEnvelope = JsonSerializer.Serialize(new
        {
            promptFeedback = new { blockReason = "SAFETY" },
        });
        var truncatedEnvelope = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { finishReason = "MAX_TOKENS", content = new { parts = new[] { new { text = "{\"partial\":" } } } },
            },
        });

        using var safetyHttp = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(safetyEnvelope, Encoding.UTF8, "application/json"),
            })));
        var safetyProvider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, safetyHttp, InstantDelay);
        var safetyRes = await safetyProvider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        Assert.Contains(safetyRes.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionBlockedBySafety);

        using var truncHttp = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(truncatedEnvelope, Encoding.UTF8, "application/json"),
            })));
        var truncProvider = new OnlineMultimodalTranscriptionProvider(CreateGeminiOptions(), Catalog, truncHttp, InstantDelay);
        var truncRes = await truncProvider.RecognizeWithTelemetryAsync(CreateRequest(), OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        Assert.Contains(truncRes.Diagnostics, d => d.Code == DiagnosticCodes.TranscriptionResponseTruncated);
    }

    private static string WrapGeminiText(string text)
        => JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    finishReason = "STOP",
                    content = new { parts = new[] { new { text } } },
                },
            },
        });

    private static OnlineMultimodalProviderOptions CreateGeminiOptions()
        => new(
            providerId: "gemini-baseline",
            apiProtocol: OnlineApiProtocol.GeminiGenerateContent,
            endpointBaseUri: new Uri("https://generativelanguage.googleapis.com"),
            modelId: "gemini-2.5-flash",
            apiKey: "AIzaTestSecretKey1234567890",
            allowOnlineTransfer: true,
            authorizationReference: "ADR-004:unit-test");

    private static TranscriptionRequest CreateRequest()
        => new(
            requestId: "req_unit_01",
            contractVersion: ContractVersions.TranscriptionContractVersion,
            notationCatalogVersion: Catalog.CatalogVersion,
            sourcePage: 0,
            region: new TranscriptionRegion(0, 0, 200, 100),
            imageMediaType: "image/png",
            imageBase64: Convert.ToBase64String([137, 80, 78, 71, 13, 10, 26, 10]),
            languages: ["ro"],
            hints: new TranscriptionOptions(ExpectPolytonicGreek: false, DetectIson: true, DetectMartyria: true));

    private static TranscriptionProposal CreateValidProposal(TranscriptionRequest request, string providerId, string modelId)
        => new(
            request.RequestId,
            ContractVersions.TranscriptionContractVersion,
            Catalog.CatalogVersion,
            providerId,
            modelId,
            hasLeadingContext: true,
            lines:
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            orderIndex: 0,
                            baseSignId: new SignId("neume.ison"),
                            components: [],
                            lyrics: "Mă-",
                            isonChange: new IsonChange(IsonChangeKind.Set, new PitchDescriptor("Pa", 0), new SignId("ison.pa")),
                            bounds: new BoundingBox(10, 10, 30, 20),
                            confidence: 0.9),
                    ]),
            ]);

    private static Task InstantDelay(TimeSpan _, CancellationToken __) => Task.CompletedTask;

    private static NotationCatalog LoadRepoCatalog()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "catalog-v1.json");
        var json = File.ReadAllText(path, Encoding.UTF8);
        var loaded = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(loaded.IsSuccess);
        return loaded.Value;
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        private int _callCount;

        public int CallCount => _callCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            return responder(request, cancellationToken);
        }
    }
}
