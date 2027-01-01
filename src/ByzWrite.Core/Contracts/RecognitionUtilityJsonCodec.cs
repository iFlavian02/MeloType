using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionUtilityJsonCodec
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string SerializeSessionLog(UtilitySessionLog session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return JsonSerializer.Serialize(session, SerializerOptions);
    }

    public static Result<UtilitySessionLog, ImmutableArray<Diagnostic>> DeserializeSessionLog(string json)
        => DeserializeVersioned<UtilitySessionLog>(json, "Utility session log");

    public static string SerializeReport(RecognitionUtilityStudyReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, SerializerOptions);
    }

    public static Result<RecognitionUtilityStudyReport, ImmutableArray<Diagnostic>> DeserializeReport(string json)
        => DeserializeVersioned<RecognitionUtilityStudyReport>(json, "Utility study report");

    public static string FormatMarkdownReport(RecognitionUtilityStudyReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        var m = report.AggregateMetrics;

        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"# Recognition Utility Gate Report — `{report.ReportId}`"));
        sb.AppendLine();
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"> **Outcome:** `{report.Outcome}` | **Gate Passed:** `{report.GatePassed}` | **S12.5/S12.6 Adoption Gate:** `{report.S12AdoptionGateStatus}`"));
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Schema version:** `{report.SchemaVersion}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Session ID:** `{report.SessionId}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Corpus:** `{report.CorpusId}` v{report.CorpusVersion} | **Catalog:** v{report.NotationCatalogVersion}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Candidate Provider:** `{report.ProviderId}` (`{report.ModelId}`) | **Split:** `{report.Split}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Target Median Saved Time:** `>= {m.TargetMedianSavedTimePercent:F1}%` without quality degradation"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Generated (UTC):** `{report.GeneratedAtUtc:O}`"));
        sb.AppendLine();

        sb.AppendLine("## 1. Aggregate Timing, Medians & Order-Effect Check");
        sb.AppendLine();
        sb.AppendLine("| Metric | Value |");
        sb.AppendLine("| --- | --- |");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Completed / Planned Pairs | {m.CompletedPairCount} / {m.PlannedPairCount} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Order Assignment (Planned) | ManualFirst: {m.ManualFirstPlannedCount}, ImportFirst: {m.ImportFirstPlannedCount} (alternating={m.AlternatingOrderValid}, balanced={m.OrderBalanced}) |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Order Assignment (Completed) | ManualFirst: {m.ManualFirstCompletedCount}, ImportFirst: {m.ImportFirstCompletedCount} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Verified Quality Pass | {m.VerifiedQualityPassCount} / {m.CompletedPairCount} (allVerified={m.AllCompletedPairsQualityVerified}) |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Median Manual Time | {FormatSeconds(m.MedianManualSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Mean Manual Time | {FormatSeconds(m.MeanManualSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Median Import Provider Latency | {FormatSeconds(m.MedianImportProviderLatencySeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Median Import Correction Time | {FormatSeconds(m.MedianImportCorrectionSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Median Import Total Time | {FormatSeconds(m.MedianImportTotalSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Mean Import Total Time | {FormatSeconds(m.MeanImportTotalSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Median Saved Time (s) | {FormatSeconds(m.MedianSavedSeconds)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| **Median Saved Time (%)** | **{FormatPercent(m.MedianSavedTimePercent)}** (target: >= {m.TargetMedianSavedTimePercent:F1}%) |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Mean Saved Time (%) | {FormatPercent(m.MeanSavedTimePercent)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| Range Saved Time (%) | {FormatPercent(m.MinSavedTimePercent)} to {FormatPercent(m.MaxSavedTimePercent)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| ManualFirst Median Saved (%) | {FormatPercent(m.ManualFirstMedianSavedPercent)} |"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| ImportFirst Median Saved (%) | {FormatPercent(m.ImportFirstMedianSavedPercent)} |"));
        sb.AppendLine();

        sb.AppendLine("## 2. Per-Pair Alternating-Order Results & Quality Verification");
        sb.AppendLine();
        sb.AppendLine("| Pair ID | Region | Order | Modality | Lang | Manual (s) | Prov. (s) | Corr. (s) | Import Tot. (s) | Saved (s / %) | Quality (M / I) | Pre-Corr. Edits | Status |");
        sb.AppendLine("| --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | :---: | ---: | --- |");
        foreach (var pair in report.PairResults)
        {
            var langText = pair.Languages.IsDefaultOrEmpty ? "n/a" : string.Join("+", pair.Languages);
            var savedText = pair.SavedSeconds.HasValue && pair.SavedTimePercent.HasValue
                ? string.Create(CultureInfo.InvariantCulture, $"{pair.SavedSeconds.Value:F2} / {pair.SavedTimePercent.Value:F1}%")
                : "Pending";
            var qualityText = $"{FormatBool(pair.ManualQualityPassed)} / {FormatBool(pair.ImportQualityPassed)}";
            var editsText = pair.PreCorrectionEditOperations?.ToString(CultureInfo.InvariantCulture) ?? "n/a";
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{pair.PairId}` | `{pair.ImportRegionId}` | `{pair.AssignedOrder}` | `{pair.Modality}` | `{langText}` | {FormatShortSeconds(pair.ManualTotalSeconds)} | {FormatShortSeconds(pair.ImportProviderLatencySeconds)} | {FormatShortSeconds(pair.ImportCorrectionSeconds)} | {FormatShortSeconds(pair.ImportTotalSeconds)} | {savedText} | {qualityText} | {editsText} | {pair.StatusNote ?? "Completed"} |"));
        }

        sb.AppendLine();

        if (!report.HarnessSelfVerification.IsDefaultOrEmpty)
        {
            sb.AppendLine("## 3. Automated Harness & Importer Self-Verification (Offline, Real Components)");
            sb.AppendLine();
            sb.AppendLine("| Region ID | Provider OK | Latency (ms) | Importer OK | Nodes | Unknowns | Needs Context | `.psbook` Round-Trip | GT Projection Exact | Pre-Corr. Edits |");
            sb.AppendLine("| --- | :---: | ---: | :---: | ---: | ---: | :---: | :---: | :---: | ---: |");
            foreach (var entry in report.HarnessSelfVerification)
            {
                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"| `{entry.RegionId}` | {(entry.ProviderSucceeded ? "Yes" : "No")} | {entry.ProviderElapsedMs:F1} | {(entry.ImporterSucceeded ? "Yes" : "No")} | {entry.ImportedNodeCount} | {entry.ImportedUnknownCount} | {(entry.RequiresDestinationContext ? "Yes" : "No")} | {(entry.PsbookRoundTripValid ? "Yes" : "No")} | {(entry.GroundTruthProjectionExactMatch ? "Yes" : "No")} | {entry.PreCorrectionEditOperations} |"));
            }

            sb.AppendLine();
        }

        sb.AppendLine("## 4. Prototype Workflow Steps Differing from Planned S12");
        sb.AppendLine();
        sb.AppendLine("| Gap ID | S12 Task | Prototype Step | Planned S12 Workflow | Expected Timing Impact |");
        sb.AppendLine("| --- | --- | --- | --- | --- |");
        foreach (var gap in report.PrototypeWorkflowGaps)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{gap.GapId}` | `{gap.PlannedS12Task}` | {gap.PrototypeStep} | {gap.PlannedS12Workflow} | {gap.ExpectedTimingImpact} |");
        }

        sb.AppendLine();

        sb.AppendLine("## 5. Author Scope Decision & Next Steps");
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Decision status:** `{report.AuthorDecision.Status}`"));
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Approved scope summary:** {report.AuthorDecision.ApprovedScopeSummary ?? "Pending author timed session and decision."}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Author rationale:** {report.AuthorDecision.AuthorRationale ?? "n/a"}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Decided by:** {report.AuthorDecision.DecidedBy ?? "n/a"}");
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"- **Decided at (UTC):** {(report.AuthorDecision.DecidedAtUtc.HasValue ? report.AuthorDecision.DecidedAtUtc.Value.ToString("O", CultureInfo.InvariantCulture) : "n/a")}"));
        sb.AppendLine();

        if (!report.Limitations.IsDefaultOrEmpty)
        {
            sb.AppendLine("## 6. Explicit Limitations");
            sb.AppendLine();
            foreach (var limitation in report.Limitations)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- {limitation}");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static Result<T, ImmutableArray<Diagnostic>> DeserializeVersioned<T>(string json, string label)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<T>([
                Diagnostic.Error(DiagnosticCodes.UtilityStudyInvalidJson, $"{label} JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Result.FailMulti<T>([
                    Diagnostic.Error(DiagnosticCodes.UtilityStudyInvalidJson, $"{label} root must be a JSON object."),
                ]);
            }

            if (!doc.RootElement.TryGetProperty("schemaVersion", out var versionProp)
                || versionProp.ValueKind != JsonValueKind.String)
            {
                return Result.FailMulti<T>([
                    Diagnostic.Error(DiagnosticCodes.UtilityStudyInvalidJson, $"Missing required string field 'schemaVersion' in {label}."),
                ]);
            }

            var rawVersion = versionProp.GetString();
            var classification = ContractVersions.ClassifyRecognitionUtilityStudyVersion(rawVersion);
            if (classification != SchemaVersionClassification.Supported)
            {
                return Result.FailMulti<T>([
                    Diagnostic.Error(
                        DiagnosticCodes.UtilityStudyUnsupportedVersion,
                        $"Unsupported {label} schemaVersion '{rawVersion}' ({classification}). Expected '1.0.x'.",
                        rawVersion),
                ]);
            }

            var value = JsonSerializer.Deserialize<T>(json, SerializerOptions);
            if (value is null)
            {
                return Result.FailMulti<T>([
                    Diagnostic.Error(DiagnosticCodes.UtilityStudyInvalidJson, $"Failed to deserialize {label} JSON."),
                ]);
            }

            return Result<T, ImmutableArray<Diagnostic>>.Success(value);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
        {
            return Result.FailMulti<T>([
                Diagnostic.Error(DiagnosticCodes.UtilityStudyInvalidJson, $"Invalid {label} JSON: {ex.Message}"),
            ]);
        }
    }

    private static string FormatSeconds(double? value)
        => value.HasValue
            ? string.Create(CultureInfo.InvariantCulture, $"{value.Value:F2} s")
            : "Pending human timing";

    private static string FormatShortSeconds(double? value)
        => value.HasValue
            ? string.Create(CultureInfo.InvariantCulture, $"{value.Value:F2}")
            : "n/a";

    private static string FormatPercent(double? value)
        => value.HasValue
            ? string.Create(CultureInfo.InvariantCulture, $"{value.Value:F1}%")
            : "Pending human timing";

    private static string FormatBool(bool? value)
        => value switch
        {
            true => "PASS",
            false => "FAIL",
            null => "Pending",
        };
}
