using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionComparisonJsonCodec
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string SerializeReport(RecognitionComparisonReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, SerializerOptions);
    }

    public static Result<RecognitionComparisonReport, ImmutableArray<Diagnostic>> DeserializeReport(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<RecognitionComparisonReport>([
                Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, "Comparison report JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Result.FailMulti<RecognitionComparisonReport>([
                    Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, "Comparison report root must be a JSON object."),
                ]);
            }

            if (!doc.RootElement.TryGetProperty("schemaVersion", out var versionProp)
                || versionProp.ValueKind != JsonValueKind.String)
            {
                return Result.FailMulti<RecognitionComparisonReport>([
                    Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, "Missing required string field 'schemaVersion'."),
                ]);
            }

            var rawVersion = versionProp.GetString();
            var classification = ContractVersions.ClassifyRecognitionComparisonReportVersion(rawVersion);
            if (classification != SchemaVersionClassification.Supported)
            {
                return Result.FailMulti<RecognitionComparisonReport>([
                    Diagnostic.Error(
                        DiagnosticCodes.ComparisonReportUnsupportedVersion,
                        $"Unsupported comparison report schemaVersion '{rawVersion}' ({classification})."),
                ]);
            }

            var parsed = JsonSerializer.Deserialize<RecognitionComparisonReport>(json, SerializerOptions);
            if (parsed is null)
            {
                return Result.FailMulti<RecognitionComparisonReport>([
                    Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, "Comparison report deserialized to null."),
                ]);
            }

            return Result<RecognitionComparisonReport, ImmutableArray<Diagnostic>>.Success(parsed);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<RecognitionComparisonReport>([
                Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, $"Invalid JSON in comparison report: {ex.Message}"),
            ]);
        }
        catch (ArgumentException ex)
        {
            return Result.FailMulti<RecognitionComparisonReport>([
                Diagnostic.Error(DiagnosticCodes.ComparisonReportInvalidJson, $"Invalid field value in comparison report: {ex.Message}"),
            ]);
        }
    }

    public static string FormatMarkdownReport(RecognitionComparisonReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"# Provider Comparison & Operating Tradeoffs Report — `{report.ReportId}`"));
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"> **Status:** `{report.DecisionSummary.DecisionStatus}` — Conditional until **S11.6** measures paired human manual vs. import+correction time (target: >= 30% median time savings or author-approved narrowed scope)."));
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Schema version:** `{report.SchemaVersion}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Corpus:** `{report.CorpusId}` v{report.CorpusVersion} | **Catalog:** v{report.NotationCatalogVersion}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Generated (UTC):** `{report.GeneratedAtUtc:O}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Decision ADR:** [`{report.DecisionSummary.AdrPath}`](../../../{report.DecisionSummary.AdrPath})"));
        sb.AppendLine();

        // 1. Corpus Strata Overview
        sb.AppendLine("## 1. Corpus Strata Overview (All Splits & Modalities)");
        sb.AppendLine();
        sb.AppendLine("| Dimension | Stratum | Corpus Regions | Note |");
        sb.AppendLine("| --- | --- | ---: | --- |");
        foreach (var row in report.CorpusStrataOverview)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{row.Dimension}` | `{row.StratumKey}` | {row.CorpusRegionCount} | {row.StatusNote ?? "—"} |"));
        }

        sb.AppendLine();

        // 2. Comparable Split Head-to-Head Comparisons
        sb.AppendLine("## 2. Comparable Split Comparisons (Fielded Overlap Only)");
        sb.AppendLine();
        foreach (var cmp in report.ComparableComparisons)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"### {cmp.DisplayName} (`{cmp.ComparisonId}`, split: `{cmp.Split}`, n={cmp.ComparableRegionIds.Length}, fullSplit={cmp.IsFullSplit})"));
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(cmp.CaveatNote))
            {
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"> **Caveat:** {cmp.CaveatNote}"));
                sb.AppendLine();
            }

            sb.AppendLine("| Provider | Schema | Catalog | Exact | Base SER (S/I/D) | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Rel F1 (all) | Primary CER | Folded CER (diag) | Latency (mean/med/p95) | Corr. Edits | Proxy Corr. (s) | Human Corr. (s) | Est. Cost |");
            sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
            foreach (var p in cmp.Providers)
            {
                var s = p.OverallSummary;
                var serCell = s.AggregateBaseNeumeSequence is { } seq
                    ? string.Create(CultureInfo.InvariantCulture, $"{Pct(seq.ErrorRate)} ({seq.Substitutions}/{seq.Insertions}/{seq.Deletions})")
                    : "n/a";
                var relAll = p.RelationMetrics.FirstOrDefault(static r => r.RelationKind == RecognitionComparisonEvaluator.RelationAll);
                var relCell = relAll is { IsObserved: true } ? Pct(relAll.F1) : "n/a";
                var latCell = s.MeanLatencyMs.HasValue
                    ? string.Create(CultureInfo.InvariantCulture, $"{s.MeanLatencyMs.Value:F0}/{s.MedianLatencyMs ?? 0:F0}/{s.P95LatencyMs ?? 0:F0} ms")
                    : "n/a";
                var editsCell = p.MeanCorrectionEditsPerEvaluatedSample.HasValue
                    ? string.Create(CultureInfo.InvariantCulture, $"{p.AggregateCorrectionEffort.TotalEditOperations} ({p.MeanCorrectionEditsPerEvaluatedSample.Value:F1}/r)")
                    : "n/a (unusable)";
                var proxyCell = p.MeanEstimatedCorrectionProxySeconds.HasValue
                    ? string.Create(CultureInfo.InvariantCulture, $"{p.MeanEstimatedCorrectionProxySeconds.Value:F1}s*")
                    : "n/a";
                var humanCell = p.MeasuredHumanCorrectionTimeSeconds.HasValue
                    ? string.Create(CultureInfo.InvariantCulture, $"{p.MeasuredHumanCorrectionTimeSeconds.Value:F1}s")
                    : "Pending S11.6";
                var costCell = s.TotalEstimatedCostUsd.HasValue
                    ? string.Create(CultureInfo.InvariantCulture, $"${s.TotalEstimatedCostUsd.Value:F4}")
                    : "n/a";

                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"| {p.DisplayName} | {s.SchemaValidCount}/{s.AttemptedCount} | {s.CatalogValidCount}/{s.AttemptedCount} | {s.FragmentExactMatchCount}/{s.GroundTruthEvaluatedCount} | {serCell} | {OptPct(s.AggregateComponentAttachments?.F1)} | {OptPct(s.AggregateFthoras?.F1)} | {OptPct(s.AggregateMartyrias?.F1)} | {OptPct(s.AggregateIsonChanges?.F1)} | {relCell} | {OptPct(s.AggregateLyrics?.PrimaryCer)} | {OptPct(s.AggregateLyrics?.DiagnosticFoldedCer)} | {latCell} | {editsCell} | {proxyCell} | {humanCell} | {costCell} |"));
            }

            sb.AppendLine();
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"*Proxy correction time is an analytical estimate (`AnalyticalEditProxyPendingS116`): {RecognitionComparisonEvaluator.ProxySecondsPerBaseNeumeEdit:F1}s/base edit, {RecognitionComparisonEvaluator.ProxySecondsPerComponentEdit:F1}s/component edit, {RecognitionComparisonEvaluator.ProxySecondsPerMartyriaEdit:F1}s/martyria edit, {RecognitionComparisonEvaluator.ProxySecondsPerIsonEdit:F1}s/ison edit, {RecognitionComparisonEvaluator.ProxySecondsPerLyricSyllableEdit:F1}s/syllable edit, {RecognitionComparisonEvaluator.ProxySecondsPerUnknownReviewItem:F1}s/unknown item. It does **not** replace measured human timing in S11.6.*"));
            sb.AppendLine();

            // Per-category F1 for this comparison
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"#### Per-Category Sign F1 — {cmp.DisplayName}"));
            sb.AppendLine();
            sb.AppendLine("| Provider | Category | Ref | Hyp | TP | Precision | Recall | F1 |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |");
            foreach (var p in cmp.Providers)
            {
                if (p.OverallSummary.GroundTruthEvaluatedCount == 0)
                {
                    sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| {p.DisplayName} | *(all — no usable proposals)* | — | — | — | n/a | n/a | n/a |"));
                    continue;
                }

                foreach (var c in p.CategoryMetrics.Where(static x => x.IsObserved))
                {
                    sb.AppendLine(string.Create(
                        CultureInfo.InvariantCulture,
                        $"| {p.DisplayName} | `{c.CategoryName}` | {c.ReferenceCount} | {c.HypothesisCount} | {c.TruePositives} | {Pct(c.Precision)} | {Pct(c.Recall)} | {Pct(c.F1)} |"));
                }
            }

            sb.AppendLine();

            // Structural Relation F1
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"#### Structural Relation F1 — {cmp.DisplayName}"));
            sb.AppendLine();
            sb.AppendLine("| Provider | Relation | Ref | Hyp | TP | Precision | Recall | F1 |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |");
            foreach (var p in cmp.Providers)
            {
                if (p.OverallSummary.GroundTruthEvaluatedCount == 0)
                {
                    sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"| {p.DisplayName} | *(all — no usable proposals)* | — | — | — | n/a | n/a | n/a |"));
                    continue;
                }

                foreach (var r in p.RelationMetrics)
                {
                    sb.AppendLine(string.Create(
                        CultureInfo.InvariantCulture,
                        $"| {p.DisplayName} | `{r.RelationKind}` | {r.ReferenceCount} | {r.HypothesisCount} | {r.TruePositives} | {(r.IsObserved ? Pct(r.Precision) : "n/a")} | {(r.IsObserved ? Pct(r.Recall) : "n/a")} | {(r.IsObserved ? Pct(r.F1) : "n/a")} |"));
                }
            }

            sb.AppendLine();

            // Ison / Martyria / Fthora Coverage
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"#### Ison / Martyria / Fthora Coverage — {cmp.DisplayName}"));
            sb.AppendLine();
            sb.AppendLine("| Provider | Feature | Regions w/ Feature | Ref | Hyp | TP | Recall Coverage | Precision | F1 | Catalog Signs (TargetV1) |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
            foreach (var p in cmp.Providers)
            {
                foreach (var f in p.SpecialFeatureCoverage)
                {
                    sb.AppendLine(string.Create(
                        CultureInfo.InvariantCulture,
                        $"| {p.DisplayName} | `{f.FeatureName}` | {f.RegionsContainingFeature} | {f.ReferenceCount} | {f.HypothesisCount} | {f.TruePositives} | {OptPct(f.RecallCoverage)} | {OptPct(f.Precision)} | {OptPct(f.F1)} | {f.CatalogSignCount} ({f.CatalogTargetV1Count}) |"));
                }
            }

            sb.AppendLine();
        }

        // 3. Modality & Language Strata (from primary full-split comparison)
        if (!report.ComparableComparisons.IsEmpty)
        {
            var primary = report.ComparableComparisons[0];
            sb.AppendLine("## 3. Modality & Language Strata (Primary Comparable Split)");
            sb.AppendLine();
            sb.AppendLine("### 3.1 By Modality (PDF / Photo / Snippet / Synthetic)");
            sb.AppendLine();
            sb.AppendLine("| Provider | Modality | Corpus (n) | Split (n) | Valid (S/C) | Eval | Exact | Base SER | Rel F1 | Primary CER | Mean Latency | Status / Note |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
            foreach (var p in primary.Providers)
            {
                foreach (var row in p.ModalityStrata)
                {
                    sb.AppendLine(FormatStratumRow(p.DisplayName, row));
                }
            }

            sb.AppendLine();
            sb.AppendLine("### 3.2 By Language (Romanian / Polytonic Greek / Mixed)");
            sb.AppendLine();
            sb.AppendLine("| Provider | Language | Corpus (n) | Split (n) | Valid (S/C) | Eval | Exact | Base SER | Rel F1 | Primary CER | Mean Latency | Status / Note |");
            sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
            foreach (var p in primary.Providers)
            {
                foreach (var row in p.LanguageStrata)
                {
                    sb.AppendLine(FormatStratumRow(p.DisplayName, row));
                }
            }

            sb.AppendLine();
        }

        // 4. Online-Eligible vs Private-Local Strata (ADR-004)
        sb.AppendLine("## 4. Online-Eligible vs. Private Local-Only Strata (ADR-004)");
        sb.AppendLine();
        sb.AppendLine("| Eligibility Group | Materialized (n) | Reviewed GT (n) | Unlabeled Probes (n) | Online Provider | Specialized Local | Observation |");
        sb.AppendLine("| --- | ---: | ---: | ---: | --- | --- | --- |");
        foreach (var e in report.EligibilityStrata)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{e.EligibilityGroup}` | {e.MaterializedRegionCount} | {e.ReviewedGroundTruthCount} | {e.UnlabeledProbeCount} | {e.OnlineProviderStatus} | {e.LocalProviderStatus} | {e.SummaryObservation} |"));
        }

        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Private local-only label sufficiency:** {report.PrivateLocalStratum.LabelSufficiencyAssessment}"));
        sb.AppendLine();

        // 5. Operating Tradeoffs
        sb.AppendLine("## 5. Operating Tradeoffs");
        sb.AppendLine();
        sb.AppendLine("| Provider | Offline? | ADR-004 Private Coverage | Cost Model | Packaging | Reliability / Risk | Conditional Role |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
        foreach (var t in report.OperatingTradeoffs)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| {t.DisplayName} | {t.OfflineCapability} | {t.Adr004PrivateCoverage} | {t.CostModel} | {t.PackagingFootprint} | {t.ReliabilityRisk} | {t.CurrentRecommendationRole} |"));
        }

        sb.AppendLine();

        // 6. Unsupported & Untested Cases
        sb.AppendLine("## 6. Unsupported & Untested Cases");
        sb.AppendLine();
        sb.AppendLine("| Case | Category | Observed (n) | Affected Providers | Rationale | Mitigation / Next Step |");
        sb.AppendLine("| --- | --- | ---: | --- | --- | --- |");
        foreach (var u in report.UnsupportedCases)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| `{u.CaseId}` | {u.Category} | {u.ObservedSampleCount} | {u.AffectedProviders} | {u.Rationale} | {u.MitigationOrNextStep} |"));
        }

        sb.AppendLine();

        // 7. Conditional Provider Decision Summary
        sb.AppendLine("## 7. Conditional Provider Decision Summary");
        sb.AppendLine();
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Status:** `{report.DecisionSummary.DecisionStatus}`"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Default (primary, offline-first):** {report.DecisionSummary.RecommendedDefaultCandidate}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Optional secondary (opt-in BYOK):** {report.DecisionSummary.OptionalSecondaryCandidate}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Deferred (not V1):** {report.DecisionSummary.DeferredCandidate}"));
        sb.AppendLine();
        sb.AppendLine("### Rationale");
        foreach (var r in report.DecisionSummary.Rationale)
        {
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- {r}"));
        }

        sb.AppendLine();
        sb.AppendLine("### Conditions for S11.6 & S12");
        foreach (var c in report.DecisionSummary.ConditionsForS116AndS12)
        {
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- {c}"));
        }

        sb.AppendLine();
        sb.AppendLine("## Explicit Limitations");
        sb.AppendLine();
        foreach (var l in report.Limitations)
        {
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- {l}"));
        }

        return sb.ToString();
    }

    private static string FormatStratumRow(string providerName, StratumBreakdownRow row)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"| {providerName} | `{row.StratumKey}` | {row.CorpusRegionCount} | {row.SplitTargetRegionCount} | {row.SchemaValidCount}/{row.CatalogValidCount} | {row.GroundTruthEvaluatedCount} | {row.FragmentExactMatchCount} | {OptPct(row.BaseNeumeSequence?.ErrorRate)} | {(row.AllRelations is { IsObserved: true } r ? Pct(r.F1) : "n/a")} | {OptPct(row.Lyrics?.PrimaryCer)} | {(row.MeanLatencyMs.HasValue ? $"{row.MeanLatencyMs.Value:F0} ms" : "n/a")} | {row.StatusNote ?? "—"} |");

    private static string Pct(double value)
        => string.Create(CultureInfo.InvariantCulture, $"{value * 100.0:F1}%");

    private static string OptPct(double? value)
        => value.HasValue ? Pct(value.Value) : "n/a";
}
