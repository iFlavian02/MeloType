using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionBaselineRunJsonCodec
{
    public static string SerializeRunManifest(RecognitionBaselineRunManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("schemaVersion", manifest.SchemaVersion);
            w.WriteString("runId", manifest.RunId);
            w.WriteString("startedAtUtc", manifest.StartedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            w.WriteString("completedAtUtc", manifest.CompletedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            w.WriteString("corpusId", manifest.CorpusId);
            w.WriteString("corpusVersion", manifest.CorpusVersion);
            WriteOptionalString(w, "targetSplit", manifest.TargetSplit?.ToString());
            w.WriteString("status", manifest.Status.ToString());

            WriteProviderConfig(w, manifest.ProviderConfig);
            WriteSummary(w, manifest.Summary);

            w.WritePropertyName("samples");
            w.WriteStartArray();
            foreach (var s in manifest.Samples)
            {
                WriteSample(w, s);
            }

            w.WriteEndArray();

            w.WritePropertyName("limitations");
            w.WriteStartArray();
            foreach (var lim in manifest.Limitations)
            {
                w.WriteStringValue(lim);
            }

            w.WriteEndArray();

            WriteDiagnostics(w, "diagnostics", manifest.Diagnostics);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<RecognitionBaselineRunManifest, ImmutableArray<Diagnostic>> DeserializeRunManifest(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<RecognitionBaselineRunManifest>([
                Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidJson, "Baseline run manifest JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

            if (root.ValueKind != JsonValueKind.Object)
            {
                return Result.FailMulti<RecognitionBaselineRunManifest>([
                    Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidJson, "Baseline run manifest root must be a JSON object."),
                ]);
            }

            var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
            if (schemaVersion is not null && ContractVersions.ClassifyRecognitionBaselineRunVersion(schemaVersion) != SchemaVersionClassification.Supported)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.BaselineRunUnsupportedVersion,
                    $"Unsupported baseline run manifest schemaVersion '{schemaVersion}'. Expected 1.0.x."));
            }

            var runId = ReadRequiredString(root, "runId", diagnostics);
            var startedRaw = ReadRequiredString(root, "startedAtUtc", diagnostics);
            var completedRaw = ReadRequiredString(root, "completedAtUtc", diagnostics);
            var corpusId = ReadRequiredString(root, "corpusId", diagnostics);
            var corpusVersion = ReadRequiredString(root, "corpusVersion", diagnostics);
            var targetSplit = ReadOptionalEnum<CorpusSplit>(root, "targetSplit", diagnostics);
            var status = ReadRequiredEnum<BaselineRunStatus>(root, "status", diagnostics);

            DateTimeOffset startedAt = default;
            if (startedRaw is not null && !DateTimeOffset.TryParse(startedRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out startedAt))
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Invalid startedAtUtc '{startedRaw}'."));
            }

            DateTimeOffset completedAt = default;
            if (completedRaw is not null && !DateTimeOffset.TryParse(completedRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out completedAt))
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Invalid completedAtUtc '{completedRaw}'."));
            }

            var providerConfig = ReadProviderConfig(root, diagnostics);
            var summary = ReadSummary(root, diagnostics);
            var samples = ReadSamples(root, diagnostics);
            var limitations = ReadStringArray(root, "limitations", diagnostics);
            var runDiags = ReadDiagnostics(root, "diagnostics", diagnostics);

            if (diagnostics.Count > 0
                || schemaVersion is null
                || runId is null
                || corpusId is null
                || corpusVersion is null
                || status is null
                || providerConfig is null
                || summary is null)
            {
                return Result.FailMulti<RecognitionBaselineRunManifest>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(new RecognitionBaselineRunManifest(
                schemaVersion,
                runId,
                startedAt,
                completedAt,
                corpusId,
                corpusVersion,
                targetSplit,
                status.Value,
                providerConfig,
                summary,
                samples,
                limitations,
                runDiags));
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<RecognitionBaselineRunManifest>([
                Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidJson, $"Invalid baseline run manifest JSON: {ex.Message}"),
            ]);
        }
    }

    public static string FormatMarkdownReport(RecognitionBaselineRunManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var sb = new StringBuilder();
        var s = manifest.Summary;
        var cfg = manifest.ProviderConfig;

        sb.AppendLine(CultureInfo.InvariantCulture, $"# Online Multimodal Baseline Report — `{manifest.RunId}`");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Schema version:** `{manifest.SchemaVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Status:** `{manifest.Status}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Corpus:** `{manifest.CorpusId}` v{manifest.CorpusVersion} (split: `{manifest.TargetSplit?.ToString() ?? "Custom"}`)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Provider / protocol:** `{cfg.ProviderId}` (`{cfg.ApiProtocol}`, host: `{cfg.EndpointHost}`)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Model:** `{cfg.ModelId}` | prompt `{cfg.PromptVersion}` | output schema `{cfg.StructuredOutputSchemaVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Contract / catalog:** `{cfg.ContractVersion}` / `{cfg.NotationCatalogVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Timeout / retry cap / temp / max tokens:** {cfg.TimeoutSeconds:F0}s / {cfg.MaxRetries} / {cfg.Temperature:F2} / {cfg.MaxOutputTokens}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **ADR-004 online authorization:** `{(cfg.OnlineTransferAuthorized ? "Authorized" : "NOT Authorized")}` (`{cfg.AuthorizationReference ?? "none"}`)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Started / completed (UTC):** `{manifest.StartedAtUtc:O}` / `{manifest.CompletedAtUtc:O}`");
        sb.AppendLine();

        sb.AppendLine("## Schema Validity vs Transcription Correctness");
        sb.AppendLine();
        sb.AppendLine("| Layer | Metric | Value |");
        sb.AppendLine("| --- | --- | ---: |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Scope | Target / Attempted / Blocked / Failed | {s.TargetRegionCount} / {s.AttemptedCount} / {s.BlockedCount} / {s.FailedCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Transport | Transport OK | {s.TransportSuccessCount} / {s.AttemptedCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Wire Schema | Schema Valid (`TranscriptionProposal` v1) | {s.SchemaValidCount} / {s.AttemptedCount} ({FormatPercent(s.SchemaValidityRate)}) |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Catalog | Catalog Valid (`catalog-v1.json`) | {s.CatalogValidCount} / {s.AttemptedCount} ({FormatPercent(s.CatalogValidityRate)}) |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Fragment Exact Match (GT evaluated: {s.GroundTruthEvaluatedCount}) | {s.FragmentExactMatchCount} / {s.GroundTruthEvaluatedCount} ({FormatPercent(s.FragmentExactMatchRate)}) |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Base Neume Sequence Error Rate (SER) | {FormatOptionalPercent(s.AggregateBaseNeumeSequence?.ErrorRate)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Component Attachment F1 | {FormatOptionalPercent(s.AggregateComponentAttachments?.F1)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Fthora F1 | {FormatOptionalPercent(s.AggregateFthoras?.F1)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Martyria F1 | {FormatOptionalPercent(s.AggregateMartyrias?.F1)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness | Ison Change F1 | {FormatOptionalPercent(s.AggregateIsonChanges?.F1)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Correctness (Primary) | RO/EL Lyrics CER (accents-preserving NFC) | {FormatOptionalPercent(s.AggregateLyrics?.PrimaryCer)} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Diagnostic Only | RO/EL Lyrics CER (diacritic-folded, secondary) | {FormatOptionalPercent(s.AggregateLyrics?.DiagnosticFoldedCer)} |");
        sb.AppendLine();

        sb.AppendLine("> **Note:** Valid JSON matching the contract schema does **not** imply musical or textual correctness. Primary lyric metrics strictly preserve Romanian diacritics and Greek polytonic accents.");
        sb.AppendLine();

        sb.AppendLine("## Latency, Tokens, and Spend");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Total run elapsed:** {s.TotalElapsedMs:F0} ms");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Per-request latency (mean / median / p95):** {FormatOptionalMs(s.MeanLatencyMs)} / {FormatOptionalMs(s.MedianLatencyMs)} / {FormatOptionalMs(s.P95LatencyMs)}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Tokens (prompt / output / thinking / cached / total):** {s.TotalPromptTokens} / {s.TotalOutputTokens} / {s.TotalThinkingTokens} / {s.TotalCachedInputTokens} / {s.TotalTokens}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Estimated spend (total / mean per attempt):** {FormatOptionalUsd(s.TotalEstimatedCostUsd)} / {FormatOptionalUsd(s.MeanEstimatedCostUsdPerAttempt)}");
        sb.AppendLine();

        sb.AppendLine("## Per-Sample Results");
        sb.AppendLine();
        sb.AppendLine("| Region | Split | Eligibility | Status | Attempted | Schema | Catalog | Exact | SER | Primary CER | Latency | Est. USD |");
        sb.AppendLine("| --- | --- | --- | --- | :---: | :---: | :---: | :---: | ---: | ---: | ---: | ---: |");
        foreach (var sample in manifest.Samples)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{sample.RegionId}` | `{sample.Split}` | `{sample.OnlineEligibility}` | `{sample.Status}` | {(sample.TransferAttempted ? "yes" : "no")} | {(sample.IsSchemaValid ? "valid" : "no")} | {(sample.IsCatalogValid ? "valid" : "no")} | {FormatOptionalBool(sample.Correctness.FragmentExactMatch)} | {FormatOptionalPercent(sample.Correctness.BaseNeumeSequence?.ErrorRate)} | {FormatOptionalPercent(sample.Correctness.Lyrics?.PrimaryCer)} | {sample.ElapsedMs:F0} ms | {FormatOptionalUsd(sample.EstimatedCostUsd)} |");
        }

        if (manifest.Limitations.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Explicit Limitations");
            sb.AppendLine();
            foreach (var lim in manifest.Limitations)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- {lim}");
            }
        }

        if (manifest.Diagnostics.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Run Diagnostics");
            sb.AppendLine();
            sb.AppendLine("| Severity | Code | Source | Message |");
            sb.AppendLine("| --- | --- | --- | --- |");
            foreach (var d in manifest.Diagnostics)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"| {d.Severity} | `{d.Code}` | `{d.SourceId ?? manifest.RunId}` | {d.Message} |");
            }
        }

        return sb.ToString();
    }

    private static void WriteProviderConfig(Utf8JsonWriter w, BaselineProviderConfigSnapshot cfg)
    {
        w.WritePropertyName("providerConfig");
        w.WriteStartObject();
        w.WriteString("providerId", cfg.ProviderId);
        w.WriteString("apiProtocol", cfg.ApiProtocol.ToString());
        w.WriteString("endpointHost", cfg.EndpointHost);
        w.WriteString("modelId", cfg.ModelId);
        w.WriteString("promptVersion", cfg.PromptVersion);
        w.WriteString("structuredOutputSchemaVersion", cfg.StructuredOutputSchemaVersion);
        w.WriteString("contractVersion", cfg.ContractVersion);
        w.WriteString("notationCatalogVersion", cfg.NotationCatalogVersion);
        w.WriteNumber("temperature", cfg.Temperature);
        w.WriteNumber("maxOutputTokens", cfg.MaxOutputTokens);
        w.WriteNumber("timeoutSeconds", cfg.TimeoutSeconds);
        w.WriteNumber("maxRetries", cfg.MaxRetries);
        if (cfg.PricingRate is { } rate)
        {
            w.WritePropertyName("pricingRate");
            w.WriteStartObject();
            w.WriteNumber("inputUsdPerMillionTokens", rate.InputUsdPerMillionTokens);
            w.WriteNumber("outputUsdPerMillionTokens", rate.OutputUsdPerMillionTokens);
            WriteOptionalDecimal(w, "cachedInputUsdPerMillionTokens", rate.CachedInputUsdPerMillionTokens);
            w.WriteString("pricingSource", rate.PricingSource);
            w.WriteEndObject();
        }
        else
        {
            w.WriteNull("pricingRate");
        }

        w.WriteBoolean("onlineTransferAuthorized", cfg.OnlineTransferAuthorized);
        WriteOptionalString(w, "authorizationReference", cfg.AuthorizationReference);
        w.WriteEndObject();
    }

    private static void WriteSummary(Utf8JsonWriter w, BaselineRunSummary s)
    {
        w.WritePropertyName("summary");
        w.WriteStartObject();
        w.WriteNumber("targetRegionCount", s.TargetRegionCount);
        w.WriteNumber("attemptedCount", s.AttemptedCount);
        w.WriteNumber("blockedCount", s.BlockedCount);
        w.WriteNumber("failedCount", s.FailedCount);
        w.WriteNumber("transportSuccessCount", s.TransportSuccessCount);
        w.WriteNumber("schemaValidCount", s.SchemaValidCount);
        w.WriteNumber("catalogValidCount", s.CatalogValidCount);
        w.WriteNumber("groundTruthEvaluatedCount", s.GroundTruthEvaluatedCount);
        w.WriteNumber("fragmentExactMatchCount", s.FragmentExactMatchCount);
        w.WriteNumber("schemaValidityRate", s.SchemaValidityRate);
        w.WriteNumber("catalogValidityRate", s.CatalogValidityRate);
        w.WriteNumber("fragmentExactMatchRate", s.FragmentExactMatchRate);
        WriteSequenceMetrics(w, "aggregateBaseNeumeSequence", s.AggregateBaseNeumeSequence);
        WriteF1Metrics(w, "aggregateComponentAttachments", s.AggregateComponentAttachments);
        WriteF1Metrics(w, "aggregateFthoras", s.AggregateFthoras);
        WriteF1Metrics(w, "aggregateMartyrias", s.AggregateMartyrias);
        WriteF1Metrics(w, "aggregateIsonChanges", s.AggregateIsonChanges);
        WriteLyricMetrics(w, "aggregateLyrics", s.AggregateLyrics);
        w.WriteNumber("totalElapsedMs", s.TotalElapsedMs);
        WriteOptionalDouble(w, "meanLatencyMs", s.MeanLatencyMs);
        WriteOptionalDouble(w, "medianLatencyMs", s.MedianLatencyMs);
        WriteOptionalDouble(w, "p95LatencyMs", s.P95LatencyMs);
        w.WriteNumber("totalPromptTokens", s.TotalPromptTokens);
        w.WriteNumber("totalOutputTokens", s.TotalOutputTokens);
        w.WriteNumber("totalThinkingTokens", s.TotalThinkingTokens);
        w.WriteNumber("totalCachedInputTokens", s.TotalCachedInputTokens);
        w.WriteNumber("totalTokens", s.TotalTokens);
        WriteOptionalDecimal(w, "totalEstimatedCostUsd", s.TotalEstimatedCostUsd);
        WriteOptionalDecimal(w, "meanEstimatedCostUsdPerAttempt", s.MeanEstimatedCostUsdPerAttempt);
        w.WriteEndObject();
    }

    private static void WriteSample(Utf8JsonWriter w, BaselineSampleResult s)
    {
        w.WriteStartObject();
        w.WriteString("regionId", s.RegionId);
        w.WriteString("sourceId", s.SourceId);
        w.WriteString("split", s.Split.ToString());
        w.WriteString("modality", s.Modality.ToString());
        w.WritePropertyName("languages");
        w.WriteStartArray();
        foreach (var l in s.Languages)
        {
            w.WriteStringValue(l);
        }

        w.WriteEndArray();
        w.WriteString("onlineEligibility", s.OnlineEligibility.ToString());
        w.WriteString("status", s.Status.ToString());
        w.WriteBoolean("transferAttempted", s.TransferAttempted);
        w.WriteBoolean("isSchemaValid", s.IsSchemaValid);
        w.WriteBoolean("isCatalogValid", s.IsCatalogValid);
        w.WriteNumber("schemaErrorCount", s.SchemaErrorCount);
        w.WriteNumber("catalogErrorCount", s.CatalogErrorCount);
        w.WriteNumber("attemptCount", s.AttemptCount);
        w.WriteNumber("retryCount", s.RetryCount);
        w.WriteNumber("elapsedMs", s.ElapsedMs);
        WriteOptionalInt(w, "httpStatusCode", s.HttpStatusCode);
        WriteOptionalString(w, "resolvedModelVersion", s.ResolvedModelVersion);
        if (s.TokenUsage is { } u)
        {
            w.WritePropertyName("tokenUsage");
            w.WriteStartObject();
            WriteOptionalInt(w, "promptTokens", u.PromptTokens);
            WriteOptionalInt(w, "outputTokens", u.OutputTokens);
            WriteOptionalInt(w, "thinkingTokens", u.ThinkingTokens);
            WriteOptionalInt(w, "cachedInputTokens", u.CachedInputTokens);
            WriteOptionalInt(w, "totalTokens", u.TotalTokens);
            w.WriteEndObject();
        }
        else
        {
            w.WriteNull("tokenUsage");
        }

        WriteOptionalDecimal(w, "estimatedCostUsd", s.EstimatedCostUsd);
        w.WriteNumber("predictedClusterCount", s.PredictedClusterCount);
        w.WriteNumber("predictedComponentCount", s.PredictedComponentCount);
        w.WriteNumber("predictedMartyriaCount", s.PredictedMartyriaCount);
        w.WriteNumber("predictedUnknownCount", s.PredictedUnknownCount);

        w.WritePropertyName("correctness");
        w.WriteStartObject();
        w.WriteBoolean("groundTruthAvailable", s.Correctness.GroundTruthAvailable);
        WriteSequenceMetrics(w, "baseNeumeSequence", s.Correctness.BaseNeumeSequence);
        WriteF1Metrics(w, "componentAttachments", s.Correctness.ComponentAttachments);
        WriteF1Metrics(w, "fthoras", s.Correctness.Fthoras);
        WriteF1Metrics(w, "martyrias", s.Correctness.Martyrias);
        WriteF1Metrics(w, "isonChanges", s.Correctness.IsonChanges);
        WriteLyricMetrics(w, "lyrics", s.Correctness.Lyrics);
        WriteOptionalBool(w, "fragmentExactMatch", s.Correctness.FragmentExactMatch);
        w.WriteEndObject();

        WriteDiagnostics(w, "diagnostics", s.Diagnostics);
        w.WriteEndObject();
    }

    private static void WriteSequenceMetrics(Utf8JsonWriter w, string name, SequenceErrorMetrics? m)
    {
        if (m is null)
        {
            w.WriteNull(name);
            return;
        }

        w.WritePropertyName(name);
        w.WriteStartObject();
        w.WriteNumber("referenceCount", m.ReferenceCount);
        w.WriteNumber("hypothesisCount", m.HypothesisCount);
        w.WriteNumber("substitutions", m.Substitutions);
        w.WriteNumber("insertions", m.Insertions);
        w.WriteNumber("deletions", m.Deletions);
        w.WriteNumber("errorRate", m.ErrorRate);
        w.WriteBoolean("exactMatch", m.ExactMatch);
        w.WriteEndObject();
    }

    private static void WriteF1Metrics(Utf8JsonWriter w, string name, PrecisionRecallF1Metrics? m)
    {
        if (m is null)
        {
            w.WriteNull(name);
            return;
        }

        w.WritePropertyName(name);
        w.WriteStartObject();
        w.WriteNumber("referenceCount", m.ReferenceCount);
        w.WriteNumber("hypothesisCount", m.HypothesisCount);
        w.WriteNumber("truePositives", m.TruePositives);
        w.WriteNumber("precision", m.Precision);
        w.WriteNumber("recall", m.Recall);
        w.WriteNumber("f1", m.F1);
        w.WriteEndObject();
    }

    private static void WriteLyricMetrics(Utf8JsonWriter w, string name, LyricErrorMetrics? m)
    {
        if (m is null)
        {
            w.WriteNull(name);
            return;
        }

        w.WritePropertyName(name);
        w.WriteStartObject();
        w.WriteNumber("referenceCharCount", m.ReferenceCharCount);
        w.WriteNumber("hypothesisCharCount", m.HypothesisCharCount);
        w.WriteNumber("primaryEditDistance", m.PrimaryEditDistance);
        w.WriteNumber("primaryCer", m.PrimaryCer);
        w.WriteNumber("diagnosticFoldedEditDistance", m.DiagnosticFoldedEditDistance);
        w.WriteNumber("diagnosticFoldedCer", m.DiagnosticFoldedCer);
        w.WriteNumber("referenceSyllableCount", m.ReferenceSyllableCount);
        w.WriteNumber("hypothesisSyllableCount", m.HypothesisSyllableCount);
        w.WriteNumber("exactPrimarySyllableMatches", m.ExactPrimarySyllableMatches);
        w.WriteNumber("diacriticOrCaseOnlySyllableDiffs", m.DiacriticOrCaseOnlySyllableDiffs);
        w.WriteEndObject();
    }

    private static void WriteDiagnostics(Utf8JsonWriter w, string name, ImmutableArray<Diagnostic> diagnostics)
    {
        w.WritePropertyName(name);
        w.WriteStartArray();
        foreach (var d in diagnostics)
        {
            w.WriteStartObject();
            w.WriteString("code", d.Code);
            w.WriteString("message", d.Message);
            w.WriteString("severity", d.Severity.ToString());
            WriteOptionalString(w, "sourceId", d.SourceId);
            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    private static BaselineProviderConfigSnapshot? ReadProviderConfig(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("providerConfig", out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, "Missing required object 'providerConfig'."));
            return null;
        }

        var providerId = ReadRequiredString(obj, "providerId", diagnostics);
        var apiProtocol = ReadRequiredEnum<OnlineApiProtocol>(obj, "apiProtocol", diagnostics);
        var endpointHost = ReadRequiredString(obj, "endpointHost", diagnostics);
        var modelId = ReadRequiredString(obj, "modelId", diagnostics);
        var promptVersion = ReadRequiredString(obj, "promptVersion", diagnostics);
        var schemaVersion = ReadRequiredString(obj, "structuredOutputSchemaVersion", diagnostics);
        var contractVersion = ReadRequiredString(obj, "contractVersion", diagnostics);
        var catalogVersion = ReadRequiredString(obj, "notationCatalogVersion", diagnostics);
        var temp = ReadRequiredDouble(obj, "temperature", diagnostics);
        var maxOut = ReadRequiredInt(obj, "maxOutputTokens", diagnostics);
        var timeoutSec = ReadRequiredDouble(obj, "timeoutSeconds", diagnostics);
        var maxRetries = ReadRequiredInt(obj, "maxRetries", diagnostics);
        var authorized = ReadRequiredBool(obj, "onlineTransferAuthorized", diagnostics);
        var authRef = ReadOptionalString(obj, "authorizationReference");

        TokenPricingRate? pricing = null;
        if (obj.TryGetProperty("pricingRate", out var pEl) && pEl.ValueKind == JsonValueKind.Object)
        {
            var inRate = ReadRequiredDecimal(pEl, "inputUsdPerMillionTokens", diagnostics);
            var outRate = ReadRequiredDecimal(pEl, "outputUsdPerMillionTokens", diagnostics);
            var cachedRate = ReadOptionalDecimal(pEl, "cachedInputUsdPerMillionTokens");
            var src = ReadOptionalString(pEl, "pricingSource") ?? "configured";
            if (inRate is not null && outRate is not null)
            {
                pricing = new TokenPricingRate(inRate.Value, outRate.Value, cachedRate, src);
            }
        }

        if (providerId is null || apiProtocol is null || endpointHost is null || modelId is null
            || promptVersion is null || schemaVersion is null || contractVersion is null || catalogVersion is null
            || temp is null || maxOut is null || timeoutSec is null || maxRetries is null || authorized is null)
        {
            return null;
        }

        return new BaselineProviderConfigSnapshot(
            providerId,
            apiProtocol.Value,
            endpointHost,
            modelId,
            promptVersion,
            schemaVersion,
            contractVersion,
            catalogVersion,
            temp.Value,
            maxOut.Value,
            timeoutSec.Value,
            maxRetries.Value,
            pricing,
            authorized.Value,
            authRef);
    }

    private static BaselineRunSummary? ReadSummary(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("summary", out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, "Missing required object 'summary'."));
            return null;
        }

        var targetCount = ReadRequiredInt(obj, "targetRegionCount", diagnostics) ?? 0;
        var attemptedCount = ReadRequiredInt(obj, "attemptedCount", diagnostics) ?? 0;
        var blockedCount = ReadRequiredInt(obj, "blockedCount", diagnostics) ?? 0;
        var failedCount = ReadRequiredInt(obj, "failedCount", diagnostics) ?? 0;
        var transportOk = ReadRequiredInt(obj, "transportSuccessCount", diagnostics) ?? 0;
        var schemaOk = ReadRequiredInt(obj, "schemaValidCount", diagnostics) ?? 0;
        var catalogOk = ReadRequiredInt(obj, "catalogValidCount", diagnostics) ?? 0;
        var gtCount = ReadRequiredInt(obj, "groundTruthEvaluatedCount", diagnostics) ?? 0;
        var exactCount = ReadRequiredInt(obj, "fragmentExactMatchCount", diagnostics) ?? 0;
        var schemaRate = ReadRequiredDouble(obj, "schemaValidityRate", diagnostics) ?? 0.0;
        var catalogRate = ReadRequiredDouble(obj, "catalogValidityRate", diagnostics) ?? 0.0;
        var exactRate = ReadRequiredDouble(obj, "fragmentExactMatchRate", diagnostics) ?? 0.0;

        var totalElapsed = ReadRequiredDouble(obj, "totalElapsedMs", diagnostics) ?? 0.0;
        var promptTok = ReadOptionalLong(obj, "totalPromptTokens") ?? 0;
        var outTok = ReadOptionalLong(obj, "totalOutputTokens") ?? 0;
        var thinkTok = ReadOptionalLong(obj, "totalThinkingTokens") ?? 0;
        var cacheTok = ReadOptionalLong(obj, "totalCachedInputTokens") ?? 0;
        var totalTok = ReadOptionalLong(obj, "totalTokens") ?? 0;

        return new BaselineRunSummary(
            targetCount,
            attemptedCount,
            blockedCount,
            failedCount,
            transportOk,
            schemaOk,
            catalogOk,
            gtCount,
            exactCount,
            schemaRate,
            catalogRate,
            exactRate,
            ReadSequenceMetrics(obj, "aggregateBaseNeumeSequence"),
            ReadF1Metrics(obj, "aggregateComponentAttachments"),
            ReadF1Metrics(obj, "aggregateFthoras"),
            ReadF1Metrics(obj, "aggregateMartyrias"),
            ReadF1Metrics(obj, "aggregateIsonChanges"),
            ReadLyricMetrics(obj, "aggregateLyrics"),
            totalElapsed,
            ReadOptionalDouble(obj, "meanLatencyMs"),
            ReadOptionalDouble(obj, "medianLatencyMs"),
            ReadOptionalDouble(obj, "p95LatencyMs"),
            promptTok,
            outTok,
            thinkTok,
            cacheTok,
            totalTok,
            ReadOptionalDecimal(obj, "totalEstimatedCostUsd"),
            ReadOptionalDecimal(obj, "meanEstimatedCostUsdPerAttempt"));
    }

    private static ImmutableArray<BaselineSampleResult> ReadSamples(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("samples", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, "Missing required array 'samples'."));
            return ImmutableArray<BaselineSampleResult>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<BaselineSampleResult>();
        foreach (var el in arr.EnumerateArray())
        {
            var regionId = ReadRequiredString(el, "regionId", diagnostics);
            var sourceId = ReadRequiredString(el, "sourceId", diagnostics);
            var split = ReadRequiredEnum<CorpusSplit>(el, "split", diagnostics);
            var modality = ReadRequiredEnum<CorpusModality>(el, "modality", diagnostics);
            var languages = ReadStringArray(el, "languages", diagnostics);
            var elig = ReadRequiredEnum<OnlineTransferEligibility>(el, "onlineEligibility", diagnostics);
            var status = ReadRequiredEnum<BaselineSampleStatus>(el, "status", diagnostics);
            var attempted = ReadRequiredBool(el, "transferAttempted", diagnostics) ?? false;
            var schemaOk = ReadRequiredBool(el, "isSchemaValid", diagnostics) ?? false;
            var catalogOk = ReadRequiredBool(el, "isCatalogValid", diagnostics) ?? false;
            var schemaErr = ReadOptionalInt(el, "schemaErrorCount") ?? 0;
            var catalogErr = ReadOptionalInt(el, "catalogErrorCount") ?? 0;
            var attempts = ReadOptionalInt(el, "attemptCount") ?? 0;
            var retries = ReadOptionalInt(el, "retryCount") ?? 0;
            var elapsed = ReadOptionalDouble(el, "elapsedMs") ?? 0.0;
            var httpStatus = ReadOptionalInt(el, "httpStatusCode");
            var modelVer = ReadOptionalString(el, "resolvedModelVersion");

            TokenUsageMetrics? usage = null;
            if (el.TryGetProperty("tokenUsage", out var uEl) && uEl.ValueKind == JsonValueKind.Object)
            {
                usage = new TokenUsageMetrics(
                    ReadOptionalInt(uEl, "promptTokens"),
                    ReadOptionalInt(uEl, "outputTokens"),
                    ReadOptionalInt(uEl, "thinkingTokens"),
                    ReadOptionalInt(uEl, "cachedInputTokens"),
                    ReadOptionalInt(uEl, "totalTokens"));
            }

            var cost = ReadOptionalDecimal(el, "estimatedCostUsd");
            var pClusters = ReadOptionalInt(el, "predictedClusterCount") ?? 0;
            var pComps = ReadOptionalInt(el, "predictedComponentCount") ?? 0;
            var pMartyrias = ReadOptionalInt(el, "predictedMartyriaCount") ?? 0;
            var pUnknowns = ReadOptionalInt(el, "predictedUnknownCount") ?? 0;

            SampleCorrectnessMetrics correctness;
            if (el.TryGetProperty("correctness", out var cEl) && cEl.ValueKind == JsonValueKind.Object)
            {
                correctness = new SampleCorrectnessMetrics(
                    ReadOptionalBool(cEl, "groundTruthAvailable") ?? false,
                    ReadSequenceMetrics(cEl, "baseNeumeSequence"),
                    ReadF1Metrics(cEl, "componentAttachments"),
                    ReadF1Metrics(cEl, "fthoras"),
                    ReadF1Metrics(cEl, "martyrias"),
                    ReadF1Metrics(cEl, "isonChanges"),
                    ReadLyricMetrics(cEl, "lyrics"),
                    ReadOptionalBool(cEl, "fragmentExactMatch"));
            }
            else
            {
                correctness = new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
            }

            var sampleDiags = ReadDiagnostics(el, "diagnostics", diagnostics);
            if (regionId is not null && sourceId is not null && split is not null && modality is not null && elig is not null && status is not null)
            {
                builder.Add(new BaselineSampleResult(
                    regionId,
                    sourceId,
                    split.Value,
                    modality.Value,
                    languages,
                    elig.Value,
                    status.Value,
                    attempted,
                    schemaOk,
                    catalogOk,
                    schemaErr,
                    catalogErr,
                    attempts,
                    retries,
                    elapsed,
                    httpStatus,
                    modelVer,
                    usage,
                    cost,
                    pClusters,
                    pComps,
                    pMartyrias,
                    pUnknowns,
                    correctness,
                    sampleDiags));
            }
        }

        return builder.ToImmutable();
    }

    private static SequenceErrorMetrics? ReadSequenceMetrics(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new SequenceErrorMetrics(
            ReadOptionalInt(obj, "referenceCount") ?? 0,
            ReadOptionalInt(obj, "hypothesisCount") ?? 0,
            ReadOptionalInt(obj, "substitutions") ?? 0,
            ReadOptionalInt(obj, "insertions") ?? 0,
            ReadOptionalInt(obj, "deletions") ?? 0,
            ReadOptionalDouble(obj, "errorRate") ?? 0.0,
            ReadOptionalBool(obj, "exactMatch") ?? false);
    }

    private static PrecisionRecallF1Metrics? ReadF1Metrics(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new PrecisionRecallF1Metrics(
            ReadOptionalInt(obj, "referenceCount") ?? 0,
            ReadOptionalInt(obj, "hypothesisCount") ?? 0,
            ReadOptionalInt(obj, "truePositives") ?? 0,
            ReadOptionalDouble(obj, "precision") ?? 0.0,
            ReadOptionalDouble(obj, "recall") ?? 0.0,
            ReadOptionalDouble(obj, "f1") ?? 0.0);
    }

    private static LyricErrorMetrics? ReadLyricMetrics(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new LyricErrorMetrics(
            ReadOptionalInt(obj, "referenceCharCount") ?? 0,
            ReadOptionalInt(obj, "hypothesisCharCount") ?? 0,
            ReadOptionalInt(obj, "primaryEditDistance") ?? 0,
            ReadOptionalDouble(obj, "primaryCer") ?? 0.0,
            ReadOptionalInt(obj, "diagnosticFoldedEditDistance") ?? 0,
            ReadOptionalDouble(obj, "diagnosticFoldedCer") ?? 0.0,
            ReadOptionalInt(obj, "referenceSyllableCount") ?? 0,
            ReadOptionalInt(obj, "hypothesisSyllableCount") ?? 0,
            ReadOptionalInt(obj, "exactPrimarySyllableMatches") ?? 0,
            ReadOptionalInt(obj, "diacriticOrCaseOnlySyllableDiffs") ?? 0);
    }

    private static ImmutableArray<Diagnostic> ReadDiagnostics(JsonElement parent, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return ImmutableArray<Diagnostic>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<Diagnostic>();
        foreach (var el in arr.EnumerateArray())
        {
            var code = ReadRequiredString(el, "code", diagnostics);
            var msg = ReadRequiredString(el, "message", diagnostics);
            var sev = ReadOptionalEnum<DiagnosticSeverity>(el, "severity", diagnostics) ?? DiagnosticSeverity.Warning;
            var src = ReadOptionalString(el, "sourceId");
            if (code is not null && msg is not null)
            {
                builder.Add(new Diagnostic(code, msg, sev, src));
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<string> ReadStringArray(JsonElement parent, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return ImmutableArray<string>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<string>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.String && el.GetString() is { } str)
            {
                builder.Add(str);
            }
            else
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Array '{name}' must contain only strings."));
            }
        }

        return builder.ToImmutable();
    }

    private static void WriteOptionalString(Utf8JsonWriter w, string name, string? value)
    {
        if (value is null)
        {
            w.WriteNull(name);
        }
        else
        {
            w.WriteString(name, value);
        }
    }

    private static void WriteOptionalInt(Utf8JsonWriter w, string name, int? value)
    {
        if (value is { } v)
        {
            w.WriteNumber(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static void WriteOptionalDouble(Utf8JsonWriter w, string name, double? value)
    {
        if (value is { } v)
        {
            w.WriteNumber(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static void WriteOptionalDecimal(Utf8JsonWriter w, string name, decimal? value)
    {
        if (value is { } v)
        {
            w.WriteNumber(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static void WriteOptionalBool(Utf8JsonWriter w, string name, bool? value)
    {
        if (value is { } v)
        {
            w.WriteBoolean(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static string? ReadRequiredString(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, $"Missing required string field '{name}'."));
            return null;
        }

        var v = el.GetString();
        if (string.IsNullOrWhiteSpace(v))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Field '{name}' cannot be empty."));
            return null;
        }

        return v;
    }

    private static string? ReadOptionalString(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;

    private static int? ReadRequiredInt(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Number || !el.TryGetInt32(out var v))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, $"Missing required integer field '{name}'."));
            return null;
        }

        return v;
    }

    private static int? ReadOptionalInt(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var v) ? v : null;

    private static long? ReadOptionalLong(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var v) ? v : null;

    private static double? ReadRequiredDouble(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Number)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, $"Missing required number field '{name}'."));
            return null;
        }

        return el.GetDouble();
    }

    private static double? ReadOptionalDouble(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number ? el.GetDouble() : null;

    private static decimal? ReadRequiredDecimal(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Number || !el.TryGetDecimal(out var v))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, $"Missing required decimal field '{name}'."));
            return null;
        }

        return v;
    }

    private static decimal? ReadOptionalDecimal(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var v) ? v : null;

    private static bool? ReadRequiredBool(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || (el.ValueKind != JsonValueKind.True && el.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunMissingRequiredField, $"Missing required boolean field '{name}'."));
            return null;
        }

        return el.GetBoolean();
    }

    private static bool? ReadOptionalBool(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && (el.ValueKind == JsonValueKind.True || el.ValueKind == JsonValueKind.False)
            ? el.GetBoolean()
            : null;

    private static TEnum? ReadRequiredEnum<TEnum>(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, name, diagnostics);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val) || !Enum.IsDefined(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Invalid {typeof(TEnum).Name} value '{text}' for '{name}'."));
            return null;
        }

        return val;
    }

    private static TEnum? ReadOptionalEnum<TEnum>(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadOptionalString(obj, name);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val) || !Enum.IsDefined(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.BaselineRunInvalidFieldValue, $"Invalid {typeof(TEnum).Name} value '{text}' for '{name}'."));
            return null;
        }

        return val;
    }

    private static string FormatPercent(double value)
        => string.Create(CultureInfo.InvariantCulture, $"{value * 100.0:F1}%");

    private static string FormatOptionalPercent(double? value)
        => value is { } v ? FormatPercent(v) : "n/a";

    private static string FormatOptionalMs(double? value)
        => value is { } v ? string.Create(CultureInfo.InvariantCulture, $"{v:F0} ms") : "n/a";

    private static string FormatOptionalUsd(decimal? value)
        => value is { } v ? string.Create(CultureInfo.InvariantCulture, $"${v:F6}") : "n/a";

    private static string FormatOptionalBool(bool? value)
        => value switch
        {
            true => "yes",
            false => "no",
            null => "n/a",
        };
}
