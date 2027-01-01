using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionSpecializedExperimentJsonCodec
{
    public static string SerializeReport(RecognitionSpecializedExperimentReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("schemaVersion", report.SchemaVersion);
            w.WriteString("experimentId", report.ExperimentId);
            w.WriteString("generatedAtUtc", report.GeneratedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            w.WriteString("corpusId", report.CorpusId);
            w.WriteString("corpusVersion", report.CorpusVersion);
            w.WriteString("decision", report.Decision.ToString());
            WriteStringArray(w, "warrantRationale", report.WarrantRationale);
            w.WriteString("targetSplit", report.TargetSplit.ToString());
            WriteStringArray(w, "overlappingEligibleRegionIds", report.OverlappingEligibleRegionIds);

            w.WritePropertyName("overlappingComparisons");
            w.WriteStartArray();
            foreach (var row in report.OverlappingComparisons)
            {
                w.WriteStartObject();
                w.WriteString("candidateId", row.CandidateId);
                w.WriteString("displayName", row.DisplayName);
                w.WriteString("sourceReportPath", row.SourceReportPath);
                WriteStringArray(w, "overlappingRegionIds", row.OverlappingRegionIds);
                w.WritePropertyName("summary");
                WriteSummaryObject(w, row.Summary);
                WriteOptionalString(w, "notes", row.Notes);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("specializedFullRun");
            WriteEmbeddedManifest(w, report.SpecializedFullRun);

            w.WritePropertyName("ablations");
            w.WriteStartArray();
            foreach (var ab in report.Ablations)
            {
                w.WriteStartObject();
                w.WriteString("variantId", ab.VariantId);
                w.WriteString("displayName", ab.DisplayName);
                w.WriteString("disabledComponent", ab.DisabledComponent);
                w.WriteString("description", ab.Description);
                w.WritePropertyName("config");
                WritePipelineConfig(w, ab.Config);
                w.WritePropertyName("summary");
                WriteSummaryObject(w, ab.Summary);
                WriteOptionalDouble(w, "deltaBaseNeumeSer", ab.DeltaBaseNeumeSer);
                WriteOptionalDouble(w, "deltaComponentAttachmentF1", ab.DeltaComponentAttachmentF1);
                WriteOptionalDouble(w, "deltaFthoraF1", ab.DeltaFthoraF1);
                WriteOptionalDouble(w, "deltaMartyriaF1", ab.DeltaMartyriaF1);
                WriteOptionalDouble(w, "deltaIsonF1", ab.DeltaIsonF1);
                WriteOptionalDouble(w, "deltaPrimaryLyricCer", ab.DeltaPrimaryLyricCer);
                WriteOptionalDouble(w, "deltaFragmentExactMatchRate", ab.DeltaFragmentExactMatchRate);
                WriteOptionalDouble(w, "deltaMeanLatencyMs", ab.DeltaMeanLatencyMs);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            if (report.DevDiagnosticRun is not null)
            {
                w.WritePropertyName("devDiagnosticRun");
                WriteEmbeddedManifest(w, report.DevDiagnosticRun);
            }
            else
            {
                w.WriteNull("devDiagnosticRun");
            }

            w.WritePropertyName("privateLocalStratum");
            WritePrivateLocalStratum(w, report.PrivateLocalStratum);

            WriteStringArray(w, "labelLimitsAndTrainingGate", report.LabelLimitsAndTrainingGate);
            WriteStringArray(w, "limitations", report.Limitations);
            WriteDiagnostics(w, "diagnostics", report.Diagnostics);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<RecognitionSpecializedExperimentReport, ImmutableArray<Diagnostic>> DeserializeReport(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<RecognitionSpecializedExperimentReport>([
                Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, "Specialized experiment report JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

            if (root.ValueKind != JsonValueKind.Object)
            {
                return Result.FailMulti<RecognitionSpecializedExperimentReport>([
                    Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, "Specialized experiment report root must be a JSON object."),
                ]);
            }

            var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
            if (schemaVersion is not null
                && ContractVersions.ClassifyRecognitionSpecializedExperimentVersion(schemaVersion) != SchemaVersionClassification.Supported)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.SpecializedExperimentUnsupportedVersion,
                    $"Unsupported specialized experiment report schemaVersion '{schemaVersion}'. Expected 1.0.x."));
            }

            var experimentId = ReadRequiredString(root, "experimentId", diagnostics);
            var generatedRaw = ReadRequiredString(root, "generatedAtUtc", diagnostics);
            var corpusId = ReadRequiredString(root, "corpusId", diagnostics);
            var corpusVersion = ReadRequiredString(root, "corpusVersion", diagnostics);
            var decision = ReadRequiredEnum<SpecializedExperimentDecision>(root, "decision", diagnostics);
            var warrantRationale = ReadStringArray(root, "warrantRationale");
            var targetSplit = ReadRequiredEnum<CorpusSplit>(root, "targetSplit", diagnostics);
            var overlapIds = ReadStringArray(root, "overlappingEligibleRegionIds");

            DateTimeOffset generatedAt = default;
            if (generatedRaw is not null
                && !DateTimeOffset.TryParse(generatedRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out generatedAt))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.SpecializedExperimentInvalidJson,
                    $"Invalid generatedAtUtc '{generatedRaw}'."));
            }

            var comparisons = ReadOverlappingComparisons(root, diagnostics);
            var fullRun = ReadEmbeddedManifest(root, "specializedFullRun", required: true, diagnostics);
            var ablations = ReadAblations(root, diagnostics);
            var devRun = ReadEmbeddedManifest(root, "devDiagnosticRun", required: false, diagnostics);
            var privateStratum = ReadPrivateLocalStratum(root, diagnostics);
            var labelLimits = ReadStringArray(root, "labelLimitsAndTrainingGate");
            var limitations = ReadStringArray(root, "limitations");
            var runDiags = ReadDiagnostics(root, "diagnostics");

            if (diagnostics.Count > 0
                || schemaVersion is null
                || experimentId is null
                || corpusId is null
                || corpusVersion is null
                || decision is null
                || targetSplit is null
                || fullRun is null
                || privateStratum is null)
            {
                return Result.FailMulti<RecognitionSpecializedExperimentReport>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(new RecognitionSpecializedExperimentReport(
                schemaVersion,
                experimentId,
                generatedAt,
                corpusId,
                corpusVersion,
                decision.Value,
                warrantRationale,
                targetSplit.Value,
                overlapIds,
                comparisons,
                fullRun,
                ablations,
                devRun,
                privateStratum,
                labelLimits,
                limitations,
                runDiags));
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<RecognitionSpecializedExperimentReport>([
                Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, $"Failed to parse specialized experiment JSON: {ex.Message}"),
            ]);
        }
    }

    public static string FormatMarkdownReport(RecognitionSpecializedExperimentReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"# Specialized Local Recognition Experiment Report — `{report.ExperimentId}`"));
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Schema version:** `{report.SchemaVersion}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Decision:** `{report.Decision}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Corpus:** `{report.CorpusId}` v{report.CorpusVersion} (target split: `{report.TargetSplit}`)"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Generated (UTC):** `{report.GeneratedAtUtc:O}`"));
        sb.AppendLine("- **Runtime:** `.NET 10 + SkiaSharp + HarfBuzzSharp` local-only pipeline (no Python required, 0 network calls, $0.00 cost)");
        sb.AppendLine();

        sb.AppendLine("## 1. Why S11.4 Was Evaluated (Warrant Rationale)");
        sb.AppendLine();
        foreach (var reason in report.WarrantRationale)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"- {reason}");
        }

        sb.AppendLine();
        sb.AppendLine("## 2. Controlled Comparison on Overlapping Eligible Samples");
        sb.AppendLine();
        sb.AppendLine("| Candidate | Overlap (n) | Schema Valid | Catalog Valid | Exact Match | Base SER | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Primary CER | Folded CER (diag) | Mean Latency | Est. Cost |");
        sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var row in report.OverlappingComparisons)
        {
            var s = row.Summary;
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| {row.DisplayName} | {row.OverlappingRegionIds.Length} | {s.SchemaValidCount}/{s.AttemptedCount} ({FmtPct(s.SchemaValidityRate)}) | {s.CatalogValidCount}/{s.AttemptedCount} ({FmtPct(s.CatalogValidityRate)}) | {s.FragmentExactMatchCount}/{s.GroundTruthEvaluatedCount} ({FmtPct(s.FragmentExactMatchRate)}) | {FmtOptPct(s.AggregateBaseNeumeSequence?.ErrorRate)} | {FmtOptPct(s.AggregateComponentAttachments?.F1)} | {FmtOptPct(s.AggregateFthoras?.F1)} | {FmtOptPct(s.AggregateMartyrias?.F1)} | {FmtOptPct(s.AggregateIsonChanges?.F1)} | {FmtOptPct(s.AggregateLyrics?.PrimaryCer)} | {FmtOptPct(s.AggregateLyrics?.DiagnosticFoldedCer)} | {FmtOptMs(s.MeanLatencyMs)} | {FmtOptUsd(s.TotalEstimatedCostUsd)} |"));
        }

        sb.AppendLine();
        sb.AppendLine("## 3. Component Ablation (Validation Split)");
        sb.AppendLine();
        sb.AppendLine("| Variant | Disabled Component | Schema | Catalog | Exact | Base SER (Δ) | Comp F1 (Δ) | Fthora F1 (Δ) | Martyria F1 (Δ) | Ison F1 (Δ) | Primary CER (Δ) | Mean Latency (Δ) |");
        sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var ab in report.Ablations)
        {
            var s = ab.Summary;
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{ab.VariantId}` | {ab.DisabledComponent} | {s.SchemaValidCount}/{s.AttemptedCount} | {s.CatalogValidCount}/{s.AttemptedCount} | {s.FragmentExactMatchCount}/{s.GroundTruthEvaluatedCount} | {FmtOptPct(s.AggregateBaseNeumeSequence?.ErrorRate)} ({FmtDeltaPct(ab.DeltaBaseNeumeSer)}) | {FmtOptPct(s.AggregateComponentAttachments?.F1)} ({FmtDeltaPct(ab.DeltaComponentAttachmentF1)}) | {FmtOptPct(s.AggregateFthoras?.F1)} ({FmtDeltaPct(ab.DeltaFthoraF1)}) | {FmtOptPct(s.AggregateMartyrias?.F1)} ({FmtDeltaPct(ab.DeltaMartyriaF1)}) | {FmtOptPct(s.AggregateIsonChanges?.F1)} ({FmtDeltaPct(ab.DeltaIsonF1)}) | {FmtOptPct(s.AggregateLyrics?.PrimaryCer)} ({FmtDeltaPct(ab.DeltaPrimaryLyricCer)}) | {FmtOptMs(s.MeanLatencyMs)} ({FmtDeltaMs(ab.DeltaMeanLatencyMs)}) |"));
        }

        sb.AppendLine();
        sb.AppendLine("## 4. Per-Sample Specialized Validation Breakdown");
        sb.AppendLine();
        sb.AppendLine("| Region | Modality | Languages | Schema | Catalog | Exact | SER | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Primary CER | Latency |");
        sb.AppendLine("| --- | --- | --- | :---: | :---: | :---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var sample in report.SpecializedFullRun.Samples)
        {
            var c = sample.Correctness;
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{sample.RegionId}` | `{sample.Modality}` | `{string.Join(",", sample.Languages)}` | {(sample.IsSchemaValid ? "valid" : "no")} | {(sample.IsCatalogValid ? "valid" : "no")} | {FmtOptBool(c.FragmentExactMatch)} | {FmtOptPct(c.BaseNeumeSequence?.ErrorRate)} | {FmtOptPct(c.ComponentAttachments?.F1)} | {FmtOptPct(c.Fthoras?.F1)} | {FmtOptPct(c.Martyrias?.F1)} | {FmtOptPct(c.IsonChanges?.F1)} | {FmtOptPct(c.Lyrics?.PrimaryCer)} | {sample.ElapsedMs:F0} ms |"));
        }

        if (report.DevDiagnosticRun is { } dev)
        {
            sb.AppendLine();
            sb.AppendLine("## 5. Dev Diagnostic Check (Non-Validation, Separate Split)");
            sb.AppendLine();
            var ds = dev.Summary;
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"- **Regions:** {ds.GroundTruthEvaluatedCount} | **Schema valid:** {ds.SchemaValidCount}/{ds.AttemptedCount} | **Catalog valid:** {ds.CatalogValidCount}/{ds.AttemptedCount} | **Exact match:** {ds.FragmentExactMatchCount}/{ds.GroundTruthEvaluatedCount} | **Base SER:** {FmtOptPct(ds.AggregateBaseNeumeSequence?.ErrorRate)} | **Comp F1:** {FmtOptPct(ds.AggregateComponentAttachments?.F1)} | **Primary CER:** {FmtOptPct(ds.AggregateLyrics?.PrimaryCer)} | **Mean latency:** {FmtOptMs(ds.MeanLatencyMs)}"));
        }

        sb.AppendLine();
        sb.AppendLine("## 6. Private Local-Only Stratum (ADR-004 — Separate, No Raw Text or Paths)");
        sb.AppendLine();
        var priv = report.PrivateLocalStratum;
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Online baseline status:** `{priv.OnlineBaselineStatus}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Specialized local status:** `{priv.SpecializedLocalStatus}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Reviewed real GT count:** {priv.ReviewedRealGroundTruthCount} | **Unlabeled private probes:** {priv.UnlabeledPrivateProbeCount}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Label sufficiency:** {priv.LabelSufficiencyAssessment}"));
        sb.AppendLine();

        if (priv.Samples.Length > 0)
        {
            sb.AppendLine("| Sample Key | Source | Split | Modality | Eligibility | Font | GT? | Schema | Catalog | Lines | Clusters | Comp | Mart | Ison | Unknowns | Mean Conf | Latency | Observations |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | :---: | :---: | :---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
            foreach (var p in priv.Samples)
            {
                var obs = p.SanitizedObservations.Length > 0 ? string.Join("; ", p.SanitizedObservations) : "—";
                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"| `{p.SampleKey}` | `{p.SourceId}` | `{p.Split}` | `{p.Modality}` | `{p.OnlineEligibility}` | `{p.MusicFontFamily}` | {(p.HasReviewedGroundTruth ? "yes" : "no")} | {(p.IsSchemaValid ? "valid" : "no")} | {(p.IsCatalogValid ? "valid" : "no")} | {p.SegmentedLineCount} | {p.DetectedClusterCount} | {p.DetectedComponentCount} | {p.DetectedMartyriaCount} | {p.DetectedIsonCount} | {p.EmittedUnknownCount} | {FmtOptPct(p.MeanClusterConfidence)} | {p.ElapsedMs:F0} ms | {obs} |"));
            }
        }

        sb.AppendLine();
        sb.AppendLine("## 7. Label Limits & Training Gate");
        sb.AppendLine();
        foreach (var item in report.LabelLimitsAndTrainingGate)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"- {item}");
        }

        if (report.Limitations.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Explicit Limitations");
            sb.AppendLine();
            foreach (var lim in report.Limitations)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- {lim}");
            }
        }

        return sb.ToString();
    }

    private static void WriteEmbeddedManifest(Utf8JsonWriter w, RecognitionBaselineRunManifest manifest)
    {
        var json = RecognitionBaselineRunJsonCodec.SerializeRunManifest(manifest);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.WriteTo(w);
    }

    private static RecognitionBaselineRunManifest? ReadEmbeddedManifest(
        JsonElement root,
        string propertyName,
        bool required,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty(propertyName, out var el) || el.ValueKind == JsonValueKind.Null)
        {
            if (required)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, $"Missing required object '{propertyName}'."));
            }

            return null;
        }

        var res = RecognitionBaselineRunJsonCodec.DeserializeRunManifest(el.GetRawText());
        if (res.IsFailure)
        {
            diagnostics.AddRange(res.Error);
            return null;
        }

        return res.Value;
    }

    private static void WritePipelineConfig(Utf8JsonWriter w, SpecializedPipelineConfigSnapshot c)
    {
        w.WriteStartObject();
        w.WriteString("pipelineId", c.PipelineId);
        w.WriteString("modelId", c.ModelId);
        w.WriteString("runtimeKind", c.RuntimeKind);
        w.WriteString("fontProfileId", c.FontProfileId);
        w.WriteString("textFontFamily", c.TextFontFamily);
        w.WriteString("contractVersion", c.ContractVersion);
        w.WriteString("notationCatalogVersion", c.NotationCatalogVersion);
        w.WriteBoolean("enableColorSeparation", c.EnableColorSeparation);
        w.WriteBoolean("enableAttachmentStage", c.EnableAttachmentStage);
        w.WriteBoolean("enableLyricOcr", c.EnableLyricOcr);
        w.WriteBoolean("enableStructureConstraints", c.EnableStructureConstraints);
        w.WriteNumber("unknownConfidenceThreshold", c.UnknownConfidenceThreshold);
        w.WriteEndObject();
    }

    private static SpecializedPipelineConfigSnapshot? ReadPipelineConfig(JsonElement el, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (el.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, "Expected object for pipeline config."));
            return null;
        }

        var pipelineId = ReadRequiredString(el, "pipelineId", diagnostics);
        var modelId = ReadRequiredString(el, "modelId", diagnostics);
        var runtimeKind = ReadRequiredString(el, "runtimeKind", diagnostics);
        var fontProfileId = ReadRequiredString(el, "fontProfileId", diagnostics);
        var textFontFamily = ReadRequiredString(el, "textFontFamily", diagnostics);
        var contractVersion = ReadRequiredString(el, "contractVersion", diagnostics);
        var catalogVersion = ReadRequiredString(el, "notationCatalogVersion", diagnostics);

        if (pipelineId is null || modelId is null || runtimeKind is null || fontProfileId is null
            || textFontFamily is null || contractVersion is null || catalogVersion is null)
        {
            return null;
        }

        return new SpecializedPipelineConfigSnapshot(
            pipelineId,
            modelId,
            runtimeKind,
            fontProfileId,
            textFontFamily,
            contractVersion,
            catalogVersion,
            el.GetProperty("enableColorSeparation").GetBoolean(),
            el.GetProperty("enableAttachmentStage").GetBoolean(),
            el.GetProperty("enableLyricOcr").GetBoolean(),
            el.GetProperty("enableStructureConstraints").GetBoolean(),
            el.GetProperty("unknownConfidenceThreshold").GetDouble());
    }

    private static void WritePrivateLocalStratum(Utf8JsonWriter w, PrivateLocalStratumReport priv)
    {
        w.WriteStartObject();
        w.WriteString("onlineBaselineStatus", priv.OnlineBaselineStatus);
        w.WriteString("specializedLocalStatus", priv.SpecializedLocalStatus);
        w.WriteNumber("reviewedRealGroundTruthCount", priv.ReviewedRealGroundTruthCount);
        w.WriteNumber("unlabeledPrivateProbeCount", priv.UnlabeledPrivateProbeCount);
        w.WriteString("labelSufficiencyAssessment", priv.LabelSufficiencyAssessment);

        w.WritePropertyName("samples");
        w.WriteStartArray();
        foreach (var p in priv.Samples)
        {
            w.WriteStartObject();
            w.WriteString("sampleKey", p.SampleKey);
            w.WriteString("sourceId", p.SourceId);
            w.WriteString("split", p.Split.ToString());
            w.WriteString("modality", p.Modality.ToString());
            w.WriteString("onlineEligibility", p.OnlineEligibility.ToString());
            w.WriteString("musicFontFamily", p.MusicFontFamily);
            w.WriteBoolean("hasReviewedGroundTruth", p.HasReviewedGroundTruth);
            w.WriteBoolean("localExecutionSucceeded", p.LocalExecutionSucceeded);
            w.WriteBoolean("isSchemaValid", p.IsSchemaValid);
            w.WriteBoolean("isCatalogValid", p.IsCatalogValid);
            w.WriteNumber("segmentedLineCount", p.SegmentedLineCount);
            w.WriteNumber("detectedClusterCount", p.DetectedClusterCount);
            w.WriteNumber("detectedComponentCount", p.DetectedComponentCount);
            w.WriteNumber("detectedMartyriaCount", p.DetectedMartyriaCount);
            w.WriteNumber("detectedIsonCount", p.DetectedIsonCount);
            w.WriteNumber("emittedUnknownCount", p.EmittedUnknownCount);
            WriteOptionalDouble(w, "meanClusterConfidence", p.MeanClusterConfidence);
            w.WriteNumber("elapsedMs", p.ElapsedMs);
            if (p.Correctness is not null)
            {
                w.WritePropertyName("correctness");
                WriteCorrectnessObject(w, p.Correctness);
            }
            else
            {
                w.WriteNull("correctness");
            }

            WriteStringArray(w, "sanitizedObservations", p.SanitizedObservations);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        if (priv.AggregateReviewedSummary is not null)
        {
            w.WritePropertyName("aggregateReviewedSummary");
            WriteSummaryObject(w, priv.AggregateReviewedSummary);
        }
        else
        {
            w.WriteNull("aggregateReviewedSummary");
        }

        w.WriteEndObject();
    }

    private static PrivateLocalStratumReport? ReadPrivateLocalStratum(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("privateLocalStratum", out var el) || el.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, "Missing required object 'privateLocalStratum'."));
            return null;
        }

        var onlineStatus = ReadRequiredString(el, "onlineBaselineStatus", diagnostics);
        var localStatus = ReadRequiredString(el, "specializedLocalStatus", diagnostics);
        var assessment = ReadRequiredString(el, "labelSufficiencyAssessment", diagnostics);
        if (onlineStatus is null || localStatus is null || assessment is null)
        {
            return null;
        }

        var samplesBuilder = ImmutableArray.CreateBuilder<PrivateLocalProbeSample>();
        if (el.TryGetProperty("samples", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var split = ReadRequiredEnum<CorpusSplit>(item, "split", diagnostics);
                var modality = ReadRequiredEnum<CorpusModality>(item, "modality", diagnostics);
                var elig = ReadRequiredEnum<OnlineTransferEligibility>(item, "onlineEligibility", diagnostics);
                if (split is null || modality is null || elig is null)
                {
                    continue;
                }

                samplesBuilder.Add(new PrivateLocalProbeSample(
                    item.GetProperty("sampleKey").GetString() ?? "unknown",
                    item.GetProperty("sourceId").GetString() ?? "unknown",
                    split.Value,
                    modality.Value,
                    elig.Value,
                    item.GetProperty("musicFontFamily").GetString() ?? "unknown",
                    item.GetProperty("hasReviewedGroundTruth").GetBoolean(),
                    item.GetProperty("localExecutionSucceeded").GetBoolean(),
                    item.GetProperty("isSchemaValid").GetBoolean(),
                    item.GetProperty("isCatalogValid").GetBoolean(),
                    item.GetProperty("segmentedLineCount").GetInt32(),
                    item.GetProperty("detectedClusterCount").GetInt32(),
                    item.GetProperty("detectedComponentCount").GetInt32(),
                    item.GetProperty("detectedMartyriaCount").GetInt32(),
                    item.GetProperty("detectedIsonCount").GetInt32(),
                    item.GetProperty("emittedUnknownCount").GetInt32(),
                    ReadOptionalDouble(item, "meanClusterConfidence"),
                    item.GetProperty("elapsedMs").GetDouble(),
                    item.TryGetProperty("correctness", out var cEl) && cEl.ValueKind == JsonValueKind.Object ? ReadCorrectnessObject(cEl) : null,
                    ReadStringArray(item, "sanitizedObservations")));
            }
        }

        BaselineRunSummary? aggSummary = null;
        if (el.TryGetProperty("aggregateReviewedSummary", out var aggEl) && aggEl.ValueKind == JsonValueKind.Object)
        {
            aggSummary = ReadSummaryObject(aggEl);
        }

        return new PrivateLocalStratumReport(
            onlineStatus,
            localStatus,
            el.GetProperty("reviewedRealGroundTruthCount").GetInt32(),
            el.GetProperty("unlabeledPrivateProbeCount").GetInt32(),
            assessment,
            samplesBuilder.ToImmutable(),
            aggSummary);
    }

    private static ImmutableArray<OverlappingBaselineComparisonRow> ReadOverlappingComparisons(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var builder = ImmutableArray.CreateBuilder<OverlappingBaselineComparisonRow>();
        if (!root.TryGetProperty("overlappingComparisons", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return builder.ToImmutable();
        }

        foreach (var el in arr.EnumerateArray())
        {
            var candidateId = ReadRequiredString(el, "candidateId", diagnostics);
            var displayName = ReadRequiredString(el, "displayName", diagnostics);
            var sourcePath = ReadRequiredString(el, "sourceReportPath", diagnostics);
            if (candidateId is null || displayName is null || sourcePath is null)
            {
                continue;
            }

            builder.Add(new OverlappingBaselineComparisonRow(
                candidateId,
                displayName,
                sourcePath,
                ReadStringArray(el, "overlappingRegionIds"),
                ReadSummaryObject(el.GetProperty("summary")),
                ReadOptionalString(el, "notes")));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<AblationVariantSummary> ReadAblations(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var builder = ImmutableArray.CreateBuilder<AblationVariantSummary>();
        if (!root.TryGetProperty("ablations", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return builder.ToImmutable();
        }

        foreach (var el in arr.EnumerateArray())
        {
            var variantId = ReadRequiredString(el, "variantId", diagnostics);
            var displayName = ReadRequiredString(el, "displayName", diagnostics);
            var disabled = ReadRequiredString(el, "disabledComponent", diagnostics);
            var description = ReadRequiredString(el, "description", diagnostics);
            var config = ReadPipelineConfig(el.GetProperty("config"), diagnostics);
            if (variantId is null || displayName is null || disabled is null || description is null || config is null)
            {
                continue;
            }

            builder.Add(new AblationVariantSummary(
                variantId,
                displayName,
                disabled,
                description,
                config,
                ReadSummaryObject(el.GetProperty("summary")),
                ReadOptionalDouble(el, "deltaBaseNeumeSer"),
                ReadOptionalDouble(el, "deltaComponentAttachmentF1"),
                ReadOptionalDouble(el, "deltaFthoraF1"),
                ReadOptionalDouble(el, "deltaMartyriaF1"),
                ReadOptionalDouble(el, "deltaIsonF1"),
                ReadOptionalDouble(el, "deltaPrimaryLyricCer"),
                ReadOptionalDouble(el, "deltaFragmentExactMatchRate"),
                ReadOptionalDouble(el, "deltaMeanLatencyMs")));
        }

        return builder.ToImmutable();
    }

    private static void WriteSummaryObject(Utf8JsonWriter w, BaselineRunSummary s)
    {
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
        WriteSequence(w, "aggregateBaseNeumeSequence", s.AggregateBaseNeumeSequence);
        WriteF1(w, "aggregateComponentAttachments", s.AggregateComponentAttachments);
        WriteF1(w, "aggregateFthoras", s.AggregateFthoras);
        WriteF1(w, "aggregateMartyrias", s.AggregateMartyrias);
        WriteF1(w, "aggregateIsonChanges", s.AggregateIsonChanges);
        WriteLyrics(w, "aggregateLyrics", s.AggregateLyrics);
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

    private static BaselineRunSummary ReadSummaryObject(JsonElement el) => new(
        el.GetProperty("targetRegionCount").GetInt32(),
        el.GetProperty("attemptedCount").GetInt32(),
        el.GetProperty("blockedCount").GetInt32(),
        el.GetProperty("failedCount").GetInt32(),
        el.GetProperty("transportSuccessCount").GetInt32(),
        el.GetProperty("schemaValidCount").GetInt32(),
        el.GetProperty("catalogValidCount").GetInt32(),
        el.GetProperty("groundTruthEvaluatedCount").GetInt32(),
        el.GetProperty("fragmentExactMatchCount").GetInt32(),
        el.GetProperty("schemaValidityRate").GetDouble(),
        el.GetProperty("catalogValidityRate").GetDouble(),
        el.GetProperty("fragmentExactMatchRate").GetDouble(),
        ReadSequence(el, "aggregateBaseNeumeSequence"),
        ReadF1(el, "aggregateComponentAttachments"),
        ReadF1(el, "aggregateFthoras"),
        ReadF1(el, "aggregateMartyrias"),
        ReadF1(el, "aggregateIsonChanges"),
        ReadLyrics(el, "aggregateLyrics"),
        el.GetProperty("totalElapsedMs").GetDouble(),
        ReadOptionalDouble(el, "meanLatencyMs"),
        ReadOptionalDouble(el, "medianLatencyMs"),
        ReadOptionalDouble(el, "p95LatencyMs"),
        el.GetProperty("totalPromptTokens").GetInt64(),
        el.GetProperty("totalOutputTokens").GetInt64(),
        el.GetProperty("totalThinkingTokens").GetInt64(),
        el.GetProperty("totalCachedInputTokens").GetInt64(),
        el.GetProperty("totalTokens").GetInt64(),
        ReadOptionalDecimal(el, "totalEstimatedCostUsd"),
        ReadOptionalDecimal(el, "meanEstimatedCostUsdPerAttempt"));

    private static void WriteCorrectnessObject(Utf8JsonWriter w, SampleCorrectnessMetrics c)
    {
        w.WriteStartObject();
        w.WriteBoolean("groundTruthAvailable", c.GroundTruthAvailable);
        WriteSequence(w, "baseNeumeSequence", c.BaseNeumeSequence);
        WriteF1(w, "componentAttachments", c.ComponentAttachments);
        WriteF1(w, "fthoras", c.Fthoras);
        WriteF1(w, "martyrias", c.Martyrias);
        WriteF1(w, "isonChanges", c.IsonChanges);
        WriteLyrics(w, "lyrics", c.Lyrics);
        if (c.FragmentExactMatch is { } ex)
        {
            w.WriteBoolean("fragmentExactMatch", ex);
        }
        else
        {
            w.WriteNull("fragmentExactMatch");
        }

        w.WriteEndObject();
    }

    private static SampleCorrectnessMetrics ReadCorrectnessObject(JsonElement el) => new(
        el.GetProperty("groundTruthAvailable").GetBoolean(),
        ReadSequence(el, "baseNeumeSequence"),
        ReadF1(el, "componentAttachments"),
        ReadF1(el, "fthoras"),
        ReadF1(el, "martyrias"),
        ReadF1(el, "isonChanges"),
        ReadLyrics(el, "lyrics"),
        el.TryGetProperty("fragmentExactMatch", out var ex) && (ex.ValueKind == JsonValueKind.True || ex.ValueKind == JsonValueKind.False)
            ? ex.GetBoolean()
            : null);

    private static void WriteSequence(Utf8JsonWriter w, string name, SequenceErrorMetrics? m)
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

    private static SequenceErrorMetrics? ReadSequence(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new SequenceErrorMetrics(
            el.GetProperty("referenceCount").GetInt32(),
            el.GetProperty("hypothesisCount").GetInt32(),
            el.GetProperty("substitutions").GetInt32(),
            el.GetProperty("insertions").GetInt32(),
            el.GetProperty("deletions").GetInt32(),
            el.GetProperty("errorRate").GetDouble(),
            el.GetProperty("exactMatch").GetBoolean());
    }

    private static void WriteF1(Utf8JsonWriter w, string name, PrecisionRecallF1Metrics? m)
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

    private static PrecisionRecallF1Metrics? ReadF1(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new PrecisionRecallF1Metrics(
            el.GetProperty("referenceCount").GetInt32(),
            el.GetProperty("hypothesisCount").GetInt32(),
            el.GetProperty("truePositives").GetInt32(),
            el.GetProperty("precision").GetDouble(),
            el.GetProperty("recall").GetDouble(),
            el.GetProperty("f1").GetDouble());
    }

    private static void WriteLyrics(Utf8JsonWriter w, string name, LyricErrorMetrics? m)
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

    private static LyricErrorMetrics? ReadLyrics(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new LyricErrorMetrics(
            el.GetProperty("referenceCharCount").GetInt32(),
            el.GetProperty("hypothesisCharCount").GetInt32(),
            el.GetProperty("primaryEditDistance").GetInt32(),
            el.GetProperty("primaryCer").GetDouble(),
            el.GetProperty("diagnosticFoldedEditDistance").GetInt32(),
            el.GetProperty("diagnosticFoldedCer").GetDouble(),
            el.GetProperty("referenceSyllableCount").GetInt32(),
            el.GetProperty("hypothesisSyllableCount").GetInt32(),
            el.GetProperty("exactPrimarySyllableMatches").GetInt32(),
            el.GetProperty("diacriticOrCaseOnlySyllableDiffs").GetInt32());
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

    private static ImmutableArray<Diagnostic> ReadDiagnostics(JsonElement parent, string name)
    {
        var builder = ImmutableArray.CreateBuilder<Diagnostic>();
        if (!parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return builder.ToImmutable();
        }

        foreach (var el in arr.EnumerateArray())
        {
            var code = el.GetProperty("code").GetString() ?? DiagnosticCodes.SpecializedPipelineFailed;
            var msg = el.GetProperty("message").GetString() ?? string.Empty;
            var sevText = el.TryGetProperty("severity", out var sEl) ? sEl.GetString() : "Warning";
            var severity = Enum.TryParse<DiagnosticSeverity>(sevText, ignoreCase: true, out var parsed)
                ? parsed
                : DiagnosticSeverity.Warning;
            builder.Add(new Diagnostic(code, msg, severity, ReadOptionalString(el, "sourceId")));
        }

        return builder.ToImmutable();
    }

    private static void WriteStringArray(Utf8JsonWriter w, string name, ImmutableArray<string> values)
    {
        w.WritePropertyName(name);
        w.WriteStartArray();
        foreach (var v in values)
        {
            w.WriteStringValue(v);
        }

        w.WriteEndArray();
    }

    private static ImmutableArray<string> ReadStringArray(JsonElement parent, string name)
    {
        var builder = ImmutableArray.CreateBuilder<string>();
        if (!parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return builder.ToImmutable();
        }

        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.String && el.GetString() is { } s)
            {
                builder.Add(s);
            }
        }

        return builder.ToImmutable();
    }

    private static void WriteOptionalString(Utf8JsonWriter w, string name, string? value)
    {
        if (value is not null)
        {
            w.WriteString(name, value);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static void WriteOptionalDouble(Utf8JsonWriter w, string name, double? value)
    {
        if (value is { } v && double.IsFinite(v))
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

    private static string? ReadRequiredString(JsonElement obj, string name, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, $"Missing required string field '{name}'."));
            return null;
        }

        var v = el.GetString();
        if (string.IsNullOrWhiteSpace(v))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, $"Field '{name}' cannot be empty."));
            return null;
        }

        return v;
    }

    private static string? ReadOptionalString(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;

    private static double? ReadOptionalDouble(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number ? el.GetDouble() : null;

    private static decimal? ReadOptionalDecimal(JsonElement obj, string name)
        => obj.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var v) ? v : null;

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
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.SpecializedExperimentInvalidJson, $"Invalid {typeof(TEnum).Name} value '{text}' for '{name}'."));
            return null;
        }

        return val;
    }

    private static string FmtPct(double v) => string.Create(CultureInfo.InvariantCulture, $"{v * 100.0:F1}%");

    private static string FmtOptPct(double? v) => v is { } val ? FmtPct(val) : "n/a";

    private static string FmtDeltaPct(double? v)
        => v is { } val ? string.Create(CultureInfo.InvariantCulture, $"{(val >= 0 ? "+" : "")}{val * 100.0:F1} pp") : "n/a";

    private static string FmtOptMs(double? v) => v is { } val ? string.Create(CultureInfo.InvariantCulture, $"{val:F0} ms") : "n/a";

    private static string FmtDeltaMs(double? v)
        => v is { } val ? string.Create(CultureInfo.InvariantCulture, $"{(val >= 0 ? "+" : "")}{val:F0} ms") : "n/a";

    private static string FmtOptUsd(decimal? v) => v is { } val ? string.Create(CultureInfo.InvariantCulture, $"${val:F4}") : "n/a";

    private static string FmtOptBool(bool? v) => v switch
    {
        true => "yes",
        false => "no",
        null => "n/a",
    };
}
