using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Recognition;

namespace ByzWrite.RecognitionLab;

internal sealed record OnlineBaselineRunRequest(
    string ManifestPath,
    string CatalogPath,
    string RepoRoot,
    CorpusSplit? TargetSplit,
    ImmutableArray<string> RegionIds,
    bool EligibleOnly,
    bool AuthorizeOnlineTransfer,
    string? AuthorizationReferenceOverride,
    string? ProviderOverride,
    string? ModelOverride,
    string? EnvFilePath,
    double? TimeoutSecondsOverride,
    int? MaxRetriesOverride,
    int? MaxRequestsOverride,
    decimal? MaxCostUsdOverride,
    string? OutMdPath,
    string? OutJsonPath,
    string? ProposalsDir);

internal static class OnlineBaselineRunner
{
    public static async Task<int> RunAsync(
        OnlineBaselineRunRequest request,
        CancellationToken cancellationToken)
    {
        var startedAtUtc = DateTimeOffset.UtcNow;
        var totalSw = Stopwatch.StartNew();
        var runId = $"s11.3_{startedAtUtc:yyyyMMdd_HHmmss}";

        var envPath = request.EnvFilePath ?? Path.Combine(request.RepoRoot, ".env");
        var dotEnv = DotEnvLoader.Load(envPath);

        if (!File.Exists(request.ManifestPath))
        {
            Console.Error.WriteLine($"Manifest file not found: '{request.ManifestPath}'.");
            return 2;
        }

        if (!File.Exists(request.CatalogPath))
        {
            Console.Error.WriteLine($"Catalog file not found: '{request.CatalogPath}'.");
            return 2;
        }

        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(request.CatalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            foreach (var d in catalogResult.Error)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        var catalog = catalogResult.Value;
        var options = BuildProviderOptions(request, dotEnv, out var maxRequests, out var maxCostUsd);
        var configSnapshot = options.ToSanitizedSnapshot(catalog.CatalogVersion);

        var runDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var limitations = ImmutableArray.CreateBuilder<string>();
        var sampleResults = ImmutableArray.CreateBuilder<BaselineSampleResult>();

        var manifestJson = File.ReadAllText(request.ManifestPath, Encoding.UTF8);
        var auditResult = RecognitionCorpusAuditor.ParseAndAudit(
            manifestJson,
            workspaceRootDirectory: request.RepoRoot,
            verifyMaterializedFiles: true);

        if (auditResult.IsFailure)
        {
            runDiagnostics.AddRange(auditResult.Error);
            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                "unknown",
                "unknown",
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(manifestJson);
        var manifest = manifestResult.Value;
        var auditReport = auditResult.Value;

        if (!auditReport.Passed)
        {
            runDiagnostics.AddRange(auditReport.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error));
            runDiagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                "Fail-closed: corpus manifest audit failed; online baseline run aborted before any transfer."));
            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                manifest.CorpusId,
                manifest.CorpusVersion,
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        // S11.3 strictly forbids touching FrozenFinalS14 or blind Test splits.
        if (request.TargetSplit is CorpusSplit.FrozenFinalS14 or CorpusSplit.Test)
        {
            runDiagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusBlindSplitContaminated,
                $"Fail-closed: S11.3 online baseline cannot run on '{request.TargetSplit}' split."));
            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                manifest.CorpusId,
                manifest.CorpusVersion,
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        var sourcesById = manifest.Sources.ToDictionary(static s => s.SourceId, StringComparer.Ordinal);
        var selectedRegions = SelectTargetRegions(manifest, request);
        if (selectedRegions.Count == 0)
        {
            runDiagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "No target corpus regions matched the requested split/region-id filter."));
            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                manifest.CorpusId,
                manifest.CorpusVersion,
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        var eligibleRegions = new List<CorpusRegionRecord>();
        var blockedNonEligibleRegions = new List<(CorpusRegionRecord Region, string Reason)>();

        foreach (var region in selectedRegions)
        {
            if (region.Split is CorpusSplit.FrozenFinalS14 or CorpusSplit.Test)
            {
                blockedNonEligibleRegions.Add((region, $"Region '{region.RegionId}' belongs to protected split '{region.Split}'."));
                continue;
            }

            if (!sourcesById.TryGetValue(region.SourceId, out var source))
            {
                blockedNonEligibleRegions.Add((region, $"Parent source '{region.SourceId}' was not found."));
                continue;
            }

            if (!region.OnlineEligibility.IsOnlineTransferPermitted() || !source.DefaultOnlineEligibility.IsOnlineTransferPermitted())
            {
                blockedNonEligibleRegions.Add((region, $"ADR-004 blocked: region='{region.OnlineEligibility}', source='{source.DefaultOnlineEligibility}'."));
                continue;
            }

            if (region.OnlineEligibility == OnlineTransferEligibility.EligiblePublishedExplicit
                && string.IsNullOrWhiteSpace(source.Provenance.TransferAuthorizationRef))
            {
                blockedNonEligibleRegions.Add((region, $"ADR-004 blocked: EligiblePublishedExplicit source '{source.SourceId}' is missing transferAuthorizationRef."));
                continue;
            }

            eligibleRegions.Add(region);
        }

        foreach (var (blockedRegion, reason) in blockedNonEligibleRegions)
        {
            sampleResults.Add(BuildBlockedSample(
                blockedRegion,
                BaselineSampleStatus.BlockedNotEligible,
                DiagnosticCodes.TranscriptionNotEligibleOnline,
                reason));
        }

        if (blockedNonEligibleRegions.Count > 0 && !request.EligibleOnly)
        {
            runDiagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.TranscriptionNotEligibleOnline,
                $"Fail-closed (ADR-004): {blockedNonEligibleRegions.Count} target region(s) are not eligible for online transfer. Re-run without them or pass --eligible-only."));
            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                manifest.CorpusId,
                manifest.CorpusVersion,
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        // Check authorization and credentials before issuing ANY HTTP call.
        var configDiags = options.ValidateConfiguration();
        if (configDiags.Length > 0)
        {
            var hasAuthError = configDiags.Any(static d => d.Code == DiagnosticCodes.TranscriptionMissingAuthorization);
            var hasCredError = configDiags.Any(static d => d.Code == DiagnosticCodes.TranscriptionMissingCredentials);
            var sampleStatus = hasAuthError
                ? BaselineSampleStatus.BlockedMissingAuthorization
                : hasCredError
                    ? BaselineSampleStatus.BlockedMissingCredentials
                    : BaselineSampleStatus.BlockedAuditFailed;

            foreach (var region in eligibleRegions)
            {
                sampleResults.Add(new BaselineSampleResult(
                    region.RegionId,
                    region.SourceId,
                    region.Split,
                    region.Modality,
                    region.Languages,
                    region.OnlineEligibility,
                    sampleStatus,
                    transferAttempted: false,
                    isSchemaValid: false,
                    isCatalogValid: false,
                    schemaErrorCount: 0,
                    catalogErrorCount: 0,
                    attemptCount: 0,
                    retryCount: 0,
                    elapsedMs: 0.0,
                    httpStatusCode: null,
                    resolvedModelVersion: null,
                    tokenUsage: null,
                    estimatedCostUsd: null,
                    predictedClusterCount: 0,
                    predictedComponentCount: 0,
                    predictedMartyriaCount: 0,
                    predictedUnknownCount: 0,
                    correctness: new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null),
                    diagnostics: configDiags));
            }

            runDiagnostics.AddRange(configDiags);
            if (!eligibleRegions.Any(static r => r.OriginKind != CorpusOriginKind.SyntheticGenerated))
            {
                limitations.Add("0 real author/published score regions are included; all eligible targets are synthetic (REM.1 pending).");
            }

            totalSw.Stop();
            return FinalizeAndWrite(
                request,
                runId,
                startedAtUtc,
                manifest.CorpusId,
                manifest.CorpusVersion,
                BaselineRunStatus.BlockedFailClosed,
                configSnapshot,
                sampleResults.ToImmutable(),
                limitations.ToImmutable(),
                runDiagnostics.ToImmutable(),
                totalSw.Elapsed.TotalMilliseconds);
        }

        if (!eligibleRegions.Any(static r => r.OriginKind != CorpusOriginKind.SyntheticGenerated))
        {
            limitations.Add("0 real author/published score regions were sent; baseline covers synthetic eligible samples only (REM.1 pending).");
        }

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var provider = new OnlineMultimodalTranscriptionProvider(options, catalog, httpClient);

        var executedRequests = 0;
        decimal cumulativeCostUsd = 0m;
        var cancelled = false;

        foreach (var region in eligibleRegions)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                sampleResults.Add(BuildBlockedSample(
                    region,
                    BaselineSampleStatus.FailedCancelled,
                    DiagnosticCodes.TranscriptionCancelled,
                    "Run cancelled before processing this region."));
                continue;
            }

            if (executedRequests >= maxRequests)
            {
                sampleResults.Add(BuildBlockedSample(
                    region,
                    BaselineSampleStatus.BlockedBudgetExceeded,
                    DiagnosticCodes.TranscriptionBudgetExceeded,
                    $"Request cap reached ({maxRequests})."));
                continue;
            }

            if (maxCostUsd is > 0 && cumulativeCostUsd >= maxCostUsd.Value)
            {
                sampleResults.Add(BuildBlockedSample(
                    region,
                    BaselineSampleStatus.BlockedBudgetExceeded,
                    DiagnosticCodes.TranscriptionBudgetExceeded,
                    $"Cumulative spend cap reached (${cumulativeCostUsd:F6} >= ${maxCostUsd.Value:F2})."));
                continue;
            }

            var imgPath = Path.Combine(request.RepoRoot, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
            var imgBytes = await File.ReadAllBytesAsync(imgPath, cancellationToken).ConfigureAwait(false);
            var transcriptionRequest = new TranscriptionRequest(
                requestId: $"req_{region.RegionId}",
                contractVersion: ContractVersions.TranscriptionContractVersion,
                notationCatalogVersion: catalog.CatalogVersion,
                sourcePage: region.PageIndex,
                region: new TranscriptionRegion(0, 0, region.CropPixelWidth, region.CropPixelHeight, 0.0),
                imageMediaType: InferImageMediaType(imgPath),
                imageBase64: Convert.ToBase64String(imgBytes),
                languages: region.Languages,
                hints: new TranscriptionOptions(
                    ExpectPolytonicGreek: region.Languages.Any(static l => l.Equals("el", StringComparison.OrdinalIgnoreCase)),
                    DetectIson: true,
                    DetectMartyria: true));

            executedRequests++;
            var execResult = await provider.RecognizeWithTelemetryAsync(
                transcriptionRequest,
                region.OnlineEligibility,
                cancellationToken).ConfigureAwait(false);

            if (execResult.Metadata.EstimatedCostUsd is { } cost)
            {
                cumulativeCostUsd += cost;
            }

            if (!string.IsNullOrWhiteSpace(request.ProposalsDir) && execResult.Proposal is not null)
            {
                Directory.CreateDirectory(request.ProposalsDir);
                var propPath = Path.Combine(request.ProposalsDir, $"{region.RegionId}.proposal.json");
                await File.WriteAllTextAsync(
                    propPath,
                    TranscriptionJsonCodec.SerializeProposal(execResult.Proposal),
                    new UTF8Encoding(false),
                    cancellationToken).ConfigureAwait(false);
            }

            var correctness = EvaluateAgainstGroundTruth(region, execResult, request.RepoRoot, out var gtDiag);
            if (gtDiag is not null)
            {
                runDiagnostics.Add(gtDiag);
            }

            var sampleStatus = MapExecutionStatus(execResult);
            if (sampleStatus == BaselineSampleStatus.FailedCancelled)
            {
                cancelled = true;
            }

            var schemaErrors = execResult.Metadata.IsSchemaValid
                ? 0
                : execResult.Diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error);
            var catalogErrors = execResult.Metadata.CatalogValidationDiagnostics
                .Count(static d => d.Severity == DiagnosticSeverity.Error);

            sampleResults.Add(new BaselineSampleResult(
                region.RegionId,
                region.SourceId,
                region.Split,
                region.Modality,
                region.Languages,
                region.OnlineEligibility,
                sampleStatus,
                transferAttempted: execResult.Metadata.AttemptCount > 0,
                isSchemaValid: execResult.Metadata.IsSchemaValid,
                isCatalogValid: execResult.Metadata.IsCatalogValid,
                schemaErrorCount: schemaErrors,
                catalogErrorCount: catalogErrors,
                attemptCount: execResult.Metadata.AttemptCount,
                retryCount: execResult.Metadata.RetryCount,
                elapsedMs: execResult.Metadata.ElapsedMs,
                httpStatusCode: execResult.Metadata.HttpStatusCode,
                resolvedModelVersion: execResult.Metadata.ResolvedModelVersion,
                tokenUsage: execResult.Metadata.TokenUsage,
                estimatedCostUsd: execResult.Metadata.EstimatedCostUsd,
                predictedClusterCount: execResult.Proposal?.Lines.Sum(static l => l.Clusters.Length) ?? 0,
                predictedComponentCount: execResult.Proposal?.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)) ?? 0,
                predictedMartyriaCount: execResult.Proposal?.Lines.Sum(static l => l.Martyrias.Length) ?? 0,
                predictedUnknownCount: execResult.Proposal?.Unknowns.Length ?? 0,
                correctness: correctness,
                diagnostics: execResult.Diagnostics));
        }

        totalSw.Stop();

        var finalSamples = sampleResults.ToImmutable();
        var runStatus = cancelled
            ? BaselineRunStatus.Cancelled
            : finalSamples.Any(static s => s.Status != BaselineSampleStatus.Succeeded)
                ? BaselineRunStatus.CompletedWithFailures
                : BaselineRunStatus.Completed;

        return FinalizeAndWrite(
            request,
            runId,
            startedAtUtc,
            manifest.CorpusId,
            manifest.CorpusVersion,
            runStatus,
            configSnapshot,
            finalSamples,
            limitations.ToImmutable(),
            runDiagnostics.ToImmutable(),
            totalSw.Elapsed.TotalMilliseconds);
    }

    public static int EvaluateSavedProposals(
        string manifestPath,
        string catalogPath,
        string proposalsDir,
        string repoRoot,
        CorpusSplit? targetSplit,
        string? outMdPath,
        string? outJsonPath)
    {
        var startedAtUtc = DateTimeOffset.UtcNow;
        var manifestJson = File.ReadAllText(manifestPath, Encoding.UTF8);
        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(manifestJson);
        if (manifestResult.IsFailure)
        {
            foreach (var d in manifestResult.Error)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(catalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            foreach (var d in catalogResult.Error)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        var manifest = manifestResult.Value;
        var catalog = catalogResult.Value;
        var samples = ImmutableArray.CreateBuilder<BaselineSampleResult>();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        foreach (var region in manifest.Regions.Where(r => targetSplit is null || r.Split == targetSplit.Value))
        {
            var proposalPath = Path.Combine(proposalsDir, $"{region.RegionId}.proposal.json");
            if (!File.Exists(proposalPath))
            {
                continue;
            }

            var raw = File.ReadAllText(proposalPath, Encoding.UTF8);
            var parsed = TranscriptionJsonCodec.DeserializeProposal(raw);
            if (parsed.IsFailure)
            {
                samples.Add(BuildBlockedSample(
                    region,
                    BaselineSampleStatus.FailedSchemaValidation,
                    DiagnosticCodes.TranscriptionInvalidStructuredOutput,
                    "Saved proposal failed JSON schema validation."));
                continue;
            }

            var proposal = parsed.Value;
            var catalogDiags = TranscriptionContractValidator.ValidateProposalAgainstCatalog(proposal, catalog);
            var isCatalogValid = catalogDiags.Length == 0;

            var exec = new TranscriptionExecutionResult(
                proposal,
                new TranscriptionExecutionMetadata(
                    proposal.ProviderId,
                    proposal.ModelId,
                    null,
                    null,
                    "offline-eval",
                    ContractVersions.TranscriptionContractVersion,
                    attemptCount: 0,
                    retryCount: 0,
                    elapsedMs: 0.0,
                    httpStatusCode: null,
                    tokenUsage: null,
                    estimatedCostUsd: null,
                    isSchemaValid: true,
                    isCatalogValid: isCatalogValid,
                    catalogValidationDiagnostics: catalogDiags),
                catalogDiags);

            var correctness = EvaluateAgainstGroundTruth(region, exec, repoRoot, out var gtDiag);
            if (gtDiag is not null)
            {
                diagnostics.Add(gtDiag);
            }

            samples.Add(new BaselineSampleResult(
                region.RegionId,
                region.SourceId,
                region.Split,
                region.Modality,
                region.Languages,
                region.OnlineEligibility,
                isCatalogValid ? BaselineSampleStatus.Succeeded : BaselineSampleStatus.FailedCatalogValidation,
                transferAttempted: true,
                isSchemaValid: true,
                isCatalogValid: isCatalogValid,
                schemaErrorCount: 0,
                catalogErrorCount: catalogDiags.Length,
                attemptCount: 0,
                retryCount: 0,
                elapsedMs: 0.0,
                httpStatusCode: null,
                resolvedModelVersion: null,
                tokenUsage: null,
                estimatedCostUsd: null,
                predictedClusterCount: proposal.Lines.Sum(static l => l.Clusters.Length),
                predictedComponentCount: proposal.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)),
                predictedMartyriaCount: proposal.Lines.Sum(static l => l.Martyrias.Length),
                predictedUnknownCount: proposal.Unknowns.Length,
                correctness: correctness,
                diagnostics: catalogDiags));
        }

        var config = new BaselineProviderConfigSnapshot(
            "offline-saved-proposals",
            OnlineApiProtocol.GeminiGenerateContent,
            "local",
            "saved-proposals",
            "offline-eval",
            ContractVersions.TranscriptionContractVersion,
            ContractVersions.TranscriptionContractVersion,
            catalog.CatalogVersion,
            0.0,
            0,
            0.0,
            0,
            null,
            false,
            "offline-re-evaluation");

        var dummyRequest = new OnlineBaselineRunRequest(
            manifestPath, catalogPath, repoRoot, targetSplit, ImmutableArray<string>.Empty,
            true, false, null, null, null, null, null, null, null, null, outMdPath, outJsonPath, proposalsDir);

        return FinalizeAndWrite(
            dummyRequest,
            $"s11.3_eval_{startedAtUtc:yyyyMMdd_HHmmss}",
            startedAtUtc,
            manifest.CorpusId,
            manifest.CorpusVersion,
            samples.Any(static s => s.Status != BaselineSampleStatus.Succeeded) ? BaselineRunStatus.CompletedWithFailures : BaselineRunStatus.Completed,
            config,
            samples.ToImmutable(),
            ["Offline re-evaluation of saved proposal JSON files; latency/cost are 0."],
            diagnostics.ToImmutable(),
            0.0);
    }

    private static OnlineMultimodalProviderOptions BuildProviderOptions(
        OnlineBaselineRunRequest request,
        IReadOnlyDictionary<string, string> dotEnv,
        out int maxRequests,
        out decimal? maxCostUsd)
    {
        var providerName = (request.ProviderOverride ?? DotEnvLoader.GetValue(dotEnv, "BYZWRITE_RECOGNITION_PROVIDER") ?? "gemini").Trim().ToLowerInvariant();
        var isGemini = providerName is "gemini" or "google";
        var protocol = isGemini
            ? OnlineApiProtocol.GeminiGenerateContent
            : OnlineApiProtocol.OpenAiCompatibleChatCompletions;

        var providerId = isGemini ? "google-gemini-baseline" : "openai-compatible-baseline";
        var endpointRaw = isGemini
            ? DotEnvLoader.GetValue(dotEnv, "GEMINI_ENDPOINT_BASE_URL") ?? OnlineMultimodalProviderOptions.DefaultGeminiEndpoint
            : DotEnvLoader.GetValue(dotEnv, "OPENAI_BASE_URL") ?? OnlineMultimodalProviderOptions.DefaultOpenAiEndpoint;
        var modelId = request.ModelOverride
            ?? (isGemini
                ? DotEnvLoader.GetValue(dotEnv, "GEMINI_MODEL") ?? OnlineMultimodalProviderOptions.DefaultGeminiModelId
                : DotEnvLoader.GetValue(dotEnv, "OPENAI_MODEL") ?? "gpt-4o-mini");
        var apiKey = isGemini
            ? DotEnvLoader.GetValue(dotEnv, "GEMINI_API_KEY")
            : DotEnvLoader.GetValue(dotEnv, "OPENAI_API_KEY");

        var envAuth = string.Equals(
            DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_TRANSFER_AUTHORIZED"),
            "true",
            StringComparison.OrdinalIgnoreCase);
        var authorized = request.AuthorizeOnlineTransfer || envAuth;
        var authRef = request.AuthorizationReferenceOverride
            ?? DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_TRANSFER_AUTH_REF");

        var timeoutSec = request.TimeoutSecondsOverride
            ?? ParseDouble(DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_TIMEOUT_SECONDS"))
            ?? 60.0;
        var maxRetries = request.MaxRetriesOverride
            ?? ParseInt(DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_MAX_RETRIES"))
            ?? 2;
        var maxOutputTokens = ParseInt(DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_MAX_OUTPUT_TOKENS"))
            ?? 8192;
        var thinkingLevel = isGemini
            ? DotEnvLoader.GetValue(dotEnv, "GEMINI_THINKING_LEVEL")
            : null;
        maxRequests = request.MaxRequestsOverride
            ?? ParseInt(DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_MAX_REQUESTS"))
            ?? 10;
        maxCostUsd = request.MaxCostUsdOverride
            ?? ParseDecimal(DotEnvLoader.GetValue(dotEnv, "BYZWRITE_ONLINE_MAX_COST_USD"));

        if (!Uri.TryCreate(endpointRaw, UriKind.Absolute, out var endpointUri))
        {
            endpointUri = new Uri(OnlineMultimodalProviderOptions.DefaultGeminiEndpoint);
        }

        return new OnlineMultimodalProviderOptions(
            providerId: providerId,
            apiProtocol: protocol,
            endpointBaseUri: endpointUri,
            modelId: modelId,
            apiKey: apiKey,
            allowOnlineTransfer: authorized,
            authorizationReference: authRef,
            requestTimeout: TimeSpan.FromSeconds(timeoutSec),
            maxRetries: maxRetries,
            temperature: 0.0,
            maxOutputTokens: maxOutputTokens,
            thinkingLevel: thinkingLevel);
    }

    private static List<CorpusRegionRecord> SelectTargetRegions(RecognitionCorpusManifest manifest, OnlineBaselineRunRequest request)
    {
        if (!request.RegionIds.IsDefaultOrEmpty)
        {
            var idSet = new HashSet<string>(request.RegionIds, StringComparer.Ordinal);
            return manifest.Regions.Where(r => idSet.Contains(r.RegionId)).ToList();
        }

        var split = request.TargetSplit ?? CorpusSplit.Validation;
        return manifest.Regions.Where(r => r.Split == split).ToList();
    }

    private static SampleCorrectnessMetrics EvaluateAgainstGroundTruth(
        CorpusRegionRecord region,
        TranscriptionExecutionResult execResult,
        string repoRoot,
        out Diagnostic? gtDiagnostic)
    {
        gtDiagnostic = null;
        if (execResult.Proposal is null || !execResult.Metadata.IsSchemaValid)
        {
            return new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
        }

        if (string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
        {
            return new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
        }

        var gtPath = Path.Combine(repoRoot, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(gtPath))
        {
            gtDiagnostic = Diagnostic.Warning(
                DiagnosticCodes.CorpusMissingGroundTruthFile,
                $"Ground truth file not found for '{region.RegionId}': '{region.GroundTruthRelativePath}'.",
                region.RegionId);
            return new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
        }

        var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
        if (gtResult.IsFailure)
        {
            gtDiagnostic = Diagnostic.Warning(
                DiagnosticCodes.GroundTruthInvalidJson,
                $"Failed to parse ground truth for '{region.RegionId}'.",
                region.RegionId);
            return new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
        }

        return RecognitionProposalEvaluator.Evaluate(execResult.Proposal, gtResult.Value.ReferenceProposal);
    }

    private static BaselineSampleStatus MapExecutionStatus(TranscriptionExecutionResult exec)
    {
        if (exec.IsSuccess)
        {
            return BaselineSampleStatus.Succeeded;
        }

        if (exec.Metadata.IsSchemaValid && !exec.Metadata.IsCatalogValid)
        {
            return BaselineSampleStatus.FailedCatalogValidation;
        }

        var firstCode = exec.Diagnostics.FirstOrDefault()?.Code;
        return firstCode switch
        {
            DiagnosticCodes.TranscriptionNotEligibleOnline => BaselineSampleStatus.BlockedNotEligible,
            DiagnosticCodes.TranscriptionMissingAuthorization => BaselineSampleStatus.BlockedMissingAuthorization,
            DiagnosticCodes.TranscriptionMissingCredentials => BaselineSampleStatus.BlockedMissingCredentials,
            DiagnosticCodes.TranscriptionTimeout => BaselineSampleStatus.FailedTimeout,
            DiagnosticCodes.TranscriptionCancelled => BaselineSampleStatus.FailedCancelled,
            DiagnosticCodes.TranscriptionRateLimited => BaselineSampleStatus.FailedRateLimited,
            DiagnosticCodes.TranscriptionHttpError => BaselineSampleStatus.FailedHttpError,
            DiagnosticCodes.TranscriptionTransportError => BaselineSampleStatus.FailedTransport,
            DiagnosticCodes.TranscriptionBlockedBySafety => BaselineSampleStatus.FailedResponseFormat,
            DiagnosticCodes.TranscriptionResponseTruncated => BaselineSampleStatus.FailedResponseFormat,
            DiagnosticCodes.TranscriptionInvalidStructuredOutput => BaselineSampleStatus.FailedResponseFormat,
            DiagnosticCodes.TranscriptionRequestMetadataMismatch => BaselineSampleStatus.FailedSchemaValidation,
            _ => exec.Metadata.AttemptCount == 0
                ? BaselineSampleStatus.FailedInvalidRequest
                : BaselineSampleStatus.FailedSchemaValidation,
        };
    }

    private static BaselineSampleResult BuildBlockedSample(
        CorpusRegionRecord region,
        BaselineSampleStatus status,
        string diagnosticCode,
        string message)
        => new(
            region.RegionId,
            region.SourceId,
            region.Split,
            region.Modality,
            region.Languages,
            region.OnlineEligibility,
            status,
            transferAttempted: false,
            isSchemaValid: false,
            isCatalogValid: false,
            schemaErrorCount: 0,
            catalogErrorCount: 0,
            attemptCount: 0,
            retryCount: 0,
            elapsedMs: 0.0,
            httpStatusCode: null,
            resolvedModelVersion: null,
            tokenUsage: null,
            estimatedCostUsd: null,
            predictedClusterCount: 0,
            predictedComponentCount: 0,
            predictedMartyriaCount: 0,
            predictedUnknownCount: 0,
            correctness: new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null),
            diagnostics: [Diagnostic.Error(diagnosticCode, LogSanitizer.Sanitize(message), region.RegionId)]);

    private static int FinalizeAndWrite(
        OnlineBaselineRunRequest request,
        string runId,
        DateTimeOffset startedAtUtc,
        string corpusId,
        string corpusVersion,
        BaselineRunStatus status,
        BaselineProviderConfigSnapshot configSnapshot,
        ImmutableArray<BaselineSampleResult> samples,
        ImmutableArray<string> limitations,
        ImmutableArray<Diagnostic> diagnostics,
        double totalElapsedMs)
    {
        var summary = RecognitionProposalEvaluator.ComputeSummary(samples, totalElapsedMs);
        var runManifest = new RecognitionBaselineRunManifest(
            ContractVersions.RecognitionBaselineRunSchemaVersion,
            runId,
            startedAtUtc,
            DateTimeOffset.UtcNow,
            corpusId,
            corpusVersion,
            request.TargetSplit,
            status,
            configSnapshot,
            summary,
            samples,
            limitations,
            diagnostics);

        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        if (!string.IsNullOrWhiteSpace(request.OutJsonPath))
        {
            EnsureParentDir(request.OutJsonPath);
            File.WriteAllText(request.OutJsonPath, RecognitionBaselineRunJsonCodec.SerializeRunManifest(runManifest), utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(request.OutMdPath))
        {
            EnsureParentDir(request.OutMdPath);
            File.WriteAllText(request.OutMdPath, RecognitionBaselineRunJsonCodec.FormatMarkdownReport(runManifest), utf8NoBom);
        }

        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"OnlineBaseline {status} | provider={configSnapshot.ProviderId} model={configSnapshot.ModelId} | target={summary.TargetRegionCount} attempted={summary.AttemptedCount} blocked={summary.BlockedCount} failed={summary.FailedCount} | schemaValid={summary.SchemaValidCount}/{summary.AttemptedCount} catalogValid={summary.CatalogValidCount}/{summary.AttemptedCount} exact={summary.FragmentExactMatchCount}/{summary.GroundTruthEvaluatedCount} | cost={(summary.TotalEstimatedCostUsd is { } c ? $"${c:F6}" : "n/a")}"));

        foreach (var d in diagnostics)
        {
            Console.WriteLine($"  {d.Severity} [{d.Code}] {LogSanitizer.Sanitize(d.Message)}");
        }

        return status == BaselineRunStatus.Completed ? 0 : 1;
    }

    private static string InferImageMediaType(string path)
        => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png",
        };

    private static void EnsureParentDir(string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private static double? ParseDouble(string? raw)
        => double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static int? ParseInt(string? raw)
        => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static decimal? ParseDecimal(string? raw)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;
}
