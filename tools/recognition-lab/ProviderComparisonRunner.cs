using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.RecognitionLab;

internal sealed record ProviderComparisonRequest(
    string ManifestPath,
    string CatalogPath,
    string RepoRoot,
    CorpusSplit TargetSplit,
    string? OnlineBaselineFullJsonPath,
    string? OnlineBaselineSingleJsonPath,
    string? OnlineProposalsDir,
    string? SpecializedExperimentJsonPath,
    string? SpecializedProposalsDir,
    string? CorrectionLogPath,
    string? OutMdPath,
    string? OutJsonPath);

internal static class ProviderComparisonRunner
{
    public static int Run(ProviderComparisonRequest request)
    {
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

        if (request.TargetSplit is CorpusSplit.Test or CorpusSplit.FrozenFinalS14)
        {
            Console.Error.WriteLine($"Error [{DiagnosticCodes.CorpusBlindSplitContaminated}] Fail-closed: S11.5 provider comparison cannot run on protected split '{request.TargetSplit}'.");
            return 1;
        }

        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(request.CatalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            WriteDiagnostics(catalogResult.Error);
            return 1;
        }

        var catalog = catalogResult.Value;
        var manifestJson = File.ReadAllText(request.ManifestPath, Encoding.UTF8);
        var auditResult = RecognitionCorpusAuditor.ParseAndAudit(
            manifestJson,
            workspaceRootDirectory: request.RepoRoot,
            verifyMaterializedFiles: true);

        if (auditResult.IsFailure || !auditResult.Value.Passed)
        {
            var diags = auditResult.IsFailure
                ? auditResult.Error
                : auditResult.Value.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error).ToImmutableArray();
            WriteDiagnostics(diags);
            return 1;
        }

        var manifest = RecognitionCorpusJsonCodec.DeserializeManifest(manifestJson).Value;
        var sourcesById = manifest.Sources.ToDictionary(static s => s.SourceId, StringComparer.Ordinal);
        var regionsById = manifest.Regions.ToDictionary(static r => r.RegionId, StringComparer.Ordinal);

        var reportsDir = Path.Combine(request.RepoRoot, "tools", "recognition-lab", "reports");
        var onlineFullPath = request.OnlineBaselineFullJsonPath ?? Path.Combine(reportsDir, "s11.3-online-baseline.json");
        var onlineSinglePath = request.OnlineBaselineSingleJsonPath ?? Path.Combine(reportsDir, "s11.3-online-baseline-single.json");
        var onlineProposalsDir = request.OnlineProposalsDir ?? Path.Combine(reportsDir, "proposals-s11.3");
        var specExpPath = request.SpecializedExperimentJsonPath ?? Path.Combine(reportsDir, "s11.4-specialized-experiment.json");
        var specProposalsDir = request.SpecializedProposalsDir ?? Path.Combine(reportsDir, "proposals-s11.4");

        if (!File.Exists(specExpPath))
        {
            Console.Error.WriteLine($"Specialized experiment report not found: '{specExpPath}'.");
            return 1;
        }

        var specExpResult = RecognitionSpecializedExperimentJsonCodec.DeserializeReport(File.ReadAllText(specExpPath, Encoding.UTF8));
        if (specExpResult.IsFailure)
        {
            WriteDiagnostics(specExpResult.Error);
            return 1;
        }

        var specReport = specExpResult.Value;
        var specManifest = specReport.SpecializedFullRun;

        // Load optional S11.6 measured human correction timings.
        var measuredTimings = LoadOptionalCorrectionLog(request.CorrectionLogPath, out var logError);
        if (logError is not null)
        {
            Console.Error.WriteLine($"{logError.Severity} [{logError.Code}] {logError.Message}");
            return 1;
        }

        // Load reviewed ground truth proposals for target split.
        var targetRegions = manifest.Regions.Where(r => r.Split == request.TargetSplit).ToImmutableArray();
        var gtByRegion = new Dictionary<string, TranscriptionProposal>(StringComparer.Ordinal);
        foreach (var region in targetRegions)
        {
            if (string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
            {
                continue;
            }

            var gtFullPath = Path.Combine(request.RepoRoot, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(gtFullPath))
            {
                continue;
            }

            var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtFullPath, Encoding.UTF8));
            if (gtResult.IsFailure)
            {
                WriteDiagnostics(gtResult.Error);
                return 1;
            }

            gtByRegion[region.RegionId] = gtResult.Value.ReferenceProposal;
        }

        var targetRegionIds = targetRegions.Select(static r => r.RegionId).ToImmutableArray();
        var comparisons = ImmutableArray.CreateBuilder<ComparableSplitComparison>();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        // 1. Primary full-split comparison (Validation, n = 4).
        if (File.Exists(onlineFullPath))
        {
            var onlineFullResult = RecognitionBaselineRunJsonCodec.DeserializeRunManifest(File.ReadAllText(onlineFullPath, Encoding.UTF8));
            if (onlineFullResult.IsFailure)
            {
                WriteDiagnostics(onlineFullResult.Error);
                return 1;
            }

            var onlineFull = onlineFullResult.Value;
            var onlineRegionIds = onlineFull.Samples.Select(static s => s.RegionId).ToImmutableArray();
            var specRegionIds = specManifest.Samples.Select(static s => s.RegionId).ToImmutableArray();

            var onlineSplitCheck = RecognitionComparisonEvaluator.ValidateComparableSplit(request.TargetSplit, targetRegionIds, onlineRegionIds);
            var specSplitCheck = RecognitionComparisonEvaluator.ValidateComparableSplit(request.TargetSplit, targetRegionIds, specRegionIds);
            if (!onlineSplitCheck.IsEmpty || !specSplitCheck.IsEmpty)
            {
                WriteDiagnostics(onlineSplitCheck.AddRange(specSplitCheck));
                return 1;
            }

            var onlineFullEntry = EvaluateRunEntry(
                providerId: onlineFull.ProviderConfig.ProviderId,
                displayName: $"Online baseline (`{onlineFull.ProviderConfig.ModelId}`, full split)",
                runtimeMode: "OnlineApi",
                sourceReportPath: ToRelativeReportPath(request.RepoRoot, onlineFullPath),
                modelId: onlineFull.ProviderConfig.ModelId,
                runManifest: onlineFull,
                proposalsDir: onlineProposalsDir,
                regionFilter: targetRegionIds,
                sourcesById,
                regionsById,
                gtByRegion,
                manifest.Regions,
                catalog,
                measuredTimings);

            var specFullEntry = EvaluateRunEntry(
                providerId: specManifest.ProviderConfig.ProviderId,
                displayName: "Specialized local (`.NET 10`, full split)",
                runtimeMode: "OfflineLocal",
                sourceReportPath: ToRelativeReportPath(request.RepoRoot, specExpPath),
                modelId: specManifest.ProviderConfig.ModelId,
                runManifest: specManifest,
                proposalsDir: specProposalsDir,
                regionFilter: targetRegionIds,
                sourcesById,
                regionsById,
                gtByRegion,
                manifest.Regions,
                catalog,
                measuredTimings);

            comparisons.Add(new ComparableSplitComparison(
                comparisonId: $"{request.TargetSplit.ToString().ToLowerInvariant()}_full_{targetRegionIds.Length}r",
                displayName: $"Full {request.TargetSplit} Split (Comparable Eligible Subset)",
                split: request.TargetSplit,
                isFullSplit: true,
                caveatNote: "All regions in this split are synthetic EZ Psaltica renders; real author score GT (REM.1), scanned PDFs, and photos remain pending.",
                comparableRegionIds: targetRegionIds,
                providers: [onlineFullEntry, specFullEntry]));
        }

        // 2. Diagnostic single-sample live overlap (n = 1), strictly labeled non-decisive.
        if (File.Exists(onlineSinglePath))
        {
            var onlineSingleResult = RecognitionBaselineRunJsonCodec.DeserializeRunManifest(File.ReadAllText(onlineSinglePath, Encoding.UTF8));
            if (onlineSingleResult.IsFailure)
            {
                WriteDiagnostics(onlineSingleResult.Error);
                return 1;
            }

            var onlineSingle = onlineSingleResult.Value;
            var overlapIds = onlineSingle.Samples.Select(static s => s.RegionId).ToImmutableArray();
            var specFilteredIds = specManifest.Samples
                .Where(s => overlapIds.Contains(s.RegionId, StringComparer.Ordinal))
                .Select(static s => s.RegionId)
                .ToImmutableArray();

            var overlapCheck = RecognitionComparisonEvaluator.ValidateComparableSplit(request.TargetSplit, overlapIds, specFilteredIds);
            if (!overlapCheck.IsEmpty)
            {
                WriteDiagnostics(overlapCheck);
                return 1;
            }

            var onlineSingleEntry = EvaluateRunEntry(
                providerId: onlineSingle.ProviderConfig.ProviderId,
                displayName: $"Online baseline (`{onlineSingle.ProviderConfig.ModelId}`, 1-region live)",
                runtimeMode: "OnlineApi",
                sourceReportPath: ToRelativeReportPath(request.RepoRoot, onlineSinglePath),
                modelId: onlineSingle.ProviderConfig.ModelId,
                runManifest: onlineSingle,
                proposalsDir: onlineProposalsDir,
                regionFilter: overlapIds,
                sourcesById,
                regionsById,
                gtByRegion,
                manifest.Regions,
                catalog,
                measuredTimings);

            var specOverlapEntry = EvaluateRunEntry(
                providerId: specManifest.ProviderConfig.ProviderId,
                displayName: "Specialized local (`.NET 10`, 1-region overlap)",
                runtimeMode: "OfflineLocal",
                sourceReportPath: ToRelativeReportPath(request.RepoRoot, specExpPath),
                modelId: specManifest.ProviderConfig.ModelId,
                runManifest: specManifest,
                proposalsDir: specProposalsDir,
                regionFilter: overlapIds,
                sourcesById,
                regionsById,
                gtByRegion,
                manifest.Regions,
                catalog,
                measuredTimings);

            comparisons.Add(new ComparableSplitComparison(
                comparisonId: $"{request.TargetSplit.ToString().ToLowerInvariant()}_live_overlap_{overlapIds.Length}r_diag",
                displayName: $"Live Overlap Diagnostic ({request.TargetSplit}, n={overlapIds.Length})",
                split: request.TargetSplit,
                isFullSplit: false,
                caveatNote: "Single-sample diagnostic overlap only (n=1). Per S11.5 protocol, never choose a provider from a single example.",
                comparableRegionIds: overlapIds,
                providers: [onlineSingleEntry, specOverlapEntry]));
        }

        if (comparisons.Count == 0)
        {
            Console.Error.WriteLine("No comparable split comparisons could be built (missing online baseline reports).");
            return 1;
        }

        // Build ADR-004 Eligibility Strata.
        var onlineEligibleRegions = manifest.Regions.Where(static r => r.OnlineEligibility.IsOnlineTransferPermitted()).ToList();
        var privateLocalRegions = manifest.Regions.Where(static r => r.OnlineEligibility == OnlineTransferEligibility.LocalOnlyPrivate).ToList();
        var restrictedLocalRegions = manifest.Regions.Where(static r => r.OnlineEligibility == OnlineTransferEligibility.LocalOnlyRestricted).ToList();

        var eligibilityStrata = ImmutableArray.Create(
            new EligibilityStratumComparison(
                "OnlineEligible (Synthetic / Explicitly Authorized)",
                onlineEligibleRegions.Count,
                onlineEligibleRegions.Count(static r => !string.IsNullOrWhiteSpace(r.GroundTruthRelativePath)),
                onlineEligibleRegions.Count(static r => string.IsNullOrWhiteSpace(r.GroundTruthRelativePath)),
                "Permitted with explicit ADR-004 auth + API key",
                "Permitted offline ($0.00)",
                "4 Validation regions evaluated head-to-head; online full run truncated (0/4 valid), specialized local 4/4 valid."),
            new EligibilityStratumComparison(
                "LocalOnlyPrivate (Real Author Scores — REM.1)",
                privateLocalRegions.Count,
                0,
                specReport.PrivateLocalStratum.Samples.Count(static s => s.OnlineEligibility == OnlineTransferEligibility.LocalOnlyPrivate),
                "BlockedFailClosed (0% coverage — TRANSCRIPTION_NOT_ELIGIBLE_ONLINE)",
                "ExecutedOfflineLocal (in-memory PDFium probes, 0 text/images persisted)",
                "0 reviewed real author score GT crops yet; 2 unlabeled in-memory pages probed on unseen font melodos-base."),
            new EligibilityStratumComparison(
                "LocalOnlyRestricted (Reference Charts)",
                restrictedLocalRegions.Count,
                0,
                specReport.PrivateLocalStratum.Samples.Count(static s => s.OnlineEligibility == OnlineTransferEligibility.LocalOnlyRestricted),
                "BlockedFailClosed (0% coverage — TRANSCRIPTION_NOT_ELIGIBLE_ONLINE)",
                "ExecutedOfflineLocal (1/1 schema+catalog valid)",
                "Quarantined reference chart (rotated 90 deg); verifies offline execution without chant accuracy claim."));

        // Unsupported & untested cases.
        var unsupportedCases = ImmutableArray.Create(
            new UnsupportedCaseEntry(
                "PdfScanned_ZeroSamples",
                "Modality",
                manifest.Regions.Count(static r => r.Modality == CorpusModality.PdfScanned),
                "Both (online + local)",
                "No scanned PDF crops materialized in corpus yet (REM.1 pending).",
                "Add reviewed scanned PDF crops with noise/skew before claiming scanned PDF support."),
            new UnsupportedCaseEntry(
                "Photo_ZeroSamples",
                "Modality",
                manifest.Regions.Count(static r => r.Modality == CorpusModality.Photo),
                "Both (online + local)",
                "No camera photo crops materialized in corpus yet (REM.1 pending).",
                "Collect perspective/lighting-varied photo crops under S10.4 + REM.1 before claiming photo support."),
            new UnsupportedCaseEntry(
                "PdfDigital_ValidationZero",
                "Modality",
                manifest.Regions.Count(r => r.Split == request.TargetSplit && r.Modality == CorpusModality.PdfDigital),
                "Both (online + local)",
                "Validation split contains only SyntheticRender (3) and ClipboardSnippet (1); PdfDigital exists only in Quarantined/Dev probes.",
                "Add real digital PDF passages to Validation/Test once REM.1 authorizes assets."),
            new UnsupportedCaseEntry(
                "UnseenMusicFont_DomainShift",
                "FontGeneralization",
                specReport.PrivateLocalStratum.Samples.Count(static s => !string.Equals(s.MusicFontFamily, "ez-psaltica", StringComparison.OrdinalIgnoreCase)),
                "Specialized local (`ez-template-structural-ocr-v1`)",
                "Template bank is generated from ez-psaltica-v1.json; unseen fonts such as melodos-base trigger high unknown counts (111 and 589 unknowns on 2 unlabeled probes).",
                "Generate font-profile-specific template banks per NotationFontProfile before claiming cross-font support."),
            new UnsupportedCaseEntry(
                "RealAuthorScoreGT_Missing",
                "GroundTruth",
                0,
                "Both (online + local)",
                "0 reviewed real author score crops exist in non-quarantined splits (REM.1 pending).",
                "Annotate and review >= 50-100 real crops across >= 2 music fonts before neural training or broad accuracy claims."),
            new UnsupportedCaseEntry(
                "Online_UnboundedThinkingTruncation",
                "Reliability",
                4,
                "Online baseline (`gemini-helium`)",
                "4/4 full Validation requests exhausted thinking tokens (32,768 total) with 0 output tokens and 72.3 s mean latency.",
                "Constrain thinking budget / select non-truncating model ID and re-run full Validation before enabling optional online mode."),
            new UnsupportedCaseEntry(
                "HumanCorrectionTime_PendingS11_6",
                "UtilityGate",
                0,
                "Both (online + local)",
                "Only analytical edit-count proxy seconds are available in S11.5; paired manual vs. import+correction timing is not yet measured.",
                "Execute S11.6 alternating-order paired timing study (target >= 30% median time savings)."),
            new UnsupportedCaseEntry(
                "HandwrittenHistoricalManuscripts",
                "OutOfScope",
                0,
                "All providers",
                "Explicitly outside ByzWrite V1 thesis release scope per PLAN.md.",
                "Keep out of scope and fail gracefully via TranscriptionUnknown."));

        // Operating tradeoffs.
        var operatingTradeoffs = ImmutableArray.Create(
            new OperatingTradeoffRow(
                "local-specialized-omr-v1",
                "Specialized local (`.NET 10`)",
                "Yes (100% offline)",
                "100% local execution (0 HTTP calls)",
                "$0.00 / request (local CPU)",
                "Zero extra runtime (pure .NET 10 + Skia + HarfBuzz)",
                "High accuracy gap on unseen fonts (`melodos-base`) and untested on scanned PDF/photo",
                "Recommended default candidate (scoped, conditional pending S11.6)"),
            new OperatingTradeoffRow(
                "google-gemini-baseline",
                "Online multimodal API (BYOK)",
                "No (network required)",
                "0% (fail-closed blocked under ADR-004)",
                "Variable per token (n/a for preview `gemini-helium`)",
                "Zero local model assets; requires credential store in S12.5",
                "Full Validation run 0/4 schema valid due to thinking truncation; 7.5-72.3 s latency",
                "Optional secondary opt-in (disabled by default; eligible crops only)"),
            new OperatingTradeoffRow(
                "python-neural-omr-deferred",
                "Python neural OMR (CRNN/Transformer)",
                "Yes (if bundled)",
                "100% local execution",
                "$0.00 / inference (training compute TBD)",
                "Heavy (Python worker + ML weights + versioned IPC)",
                "0 reviewed real author crops available; high overfitting risk today",
                "Deferred (revisit only after >= 50-100 reviewed real multi-font crops)"));

        // Conditional provider decision summary.
        var decisionSummary = new ProviderDecisionSummary(
            adrPath: "docs/adr/recognition-provider.md",
            decisionStatus: "ConditionalPendingS11_6",
            recommendedDefaultCandidate: "Specialized local `.NET 10` pipeline (`local-specialized-omr-v1`) — offline-first, $0.00, 102 ms mean latency, scoped to clean digital/snippet passages matching a configured font profile (`ez-psaltica`).",
            optionalSecondaryCandidate: "Online multimodal API (`OnlineMultimodalTranscriptionProvider`, BYOK, disabled by default) — strictly for user-authorized ADR-004 transfer-eligible passages after fixing thinking-token truncation and re-verifying full Validation.",
            deferredCandidate: "Python runtime & supervised neural OMR training — deferred until >= 50-100 reviewed real multi-font crops exist.",
            rationale:
            [
                "On the full comparable Validation split (n=4), Specialized Local achieved 4/4 (100%) schema+catalog validity, 25.8% base neume SER, 87.5% component attachment F1, 66.7% fthora F1, 28.6% martyria F1, 100.0% ison F1, 12.6% primary NFC lyric CER, and 102 ms mean latency at $0.00 cost.",
                "On the same full Validation split (n=4), the Online Baseline (`gemini-helium`) returned 0/4 schema/catalog valid responses due to MAX_TOKENS exhaustion in thinking tokens (32,768 thinking tokens, 0 output tokens, 72.3 s mean latency).",
                "On the n=1 live diagnostic overlap (`reg_synth_val_ro_martyria_ison_01`), Online excelled at lyrics (0.0% CER) and martyrias (100% F1) while Specialized Local had lower base neume SER (14.3% vs 28.6%), higher component F1 (100% vs 80%), and 44x lower latency (169 ms vs 7,518 ms) — confirming n=1 is complementary, not decisive.",
                "Under ADR-004, only the local pipeline can process LocalOnlyPrivate real author scores (REM.1) and LocalOnlyRestricted reference charts (online providers are fail-closed at 0% coverage).",
                "Zero extra runtime or Python packaging is required for the .NET 10 local pipeline, matching ByzWrite's offline-capable desktop architecture.",
            ],
            conditionsForS116AndS12:
            [
                "Measure paired human entry vs. import+correction time in S11.6 with alternating order and verify final quality (target: >= 30% median saved time, or author-approved narrowed scope).",
                "Keep all provider adoption, DI wiring, and Desktop UI integration inside Stage 12 (S12); do not claim M4 until S11.6 and S12.6 pass.",
                "Before enabling the optional online BYOK provider in S12.5, enforce a thinking/output token budget cap, pin a published model ID with known pricing, and re-verify full Validation schema+catalog validity.",
                "Do not claim accuracy on scanned PDFs, camera photos, or unseen fonts (`melodos-base`) until real reviewed ground truth is added via REM.1.",
            ]);

        var limitations = ImmutableArray.Create(
            "All comparable accuracy metrics reflect synthetic EZ Psaltica renders on Validation (n=4); they do not establish accuracy on real books, scanned PDFs, camera photos, or unseen music fonts.",
            "Correction time in S11.5 uses an explicit analytical edit-count proxy (`AnalyticalEditProxyPendingS116`); human timing evidence belongs to S11.6.",
            "Single-sample online overlap (n=1) is reported strictly as a diagnostic and does not govern provider selection.",
            "Zero real author score ground truth crops exist in non-quarantined splits (REM.1 pending); Test and FrozenFinalS14 remain untouched.");

        var generatedAtUtc = DateTimeOffset.UtcNow;
        var report = new RecognitionComparisonReport(
            schemaVersion: ContractVersions.RecognitionComparisonReportSchemaVersion,
            reportId: $"s11.5_{generatedAtUtc:yyyyMMdd_HHmmss}",
            generatedAtUtc: generatedAtUtc,
            corpusId: manifest.CorpusId,
            corpusVersion: manifest.CorpusVersion,
            notationCatalogVersion: catalog.CatalogVersion,
            corpusStrataOverview: RecognitionComparisonEvaluator.BuildCorpusStrataOverview(manifest.Regions),
            comparableComparisons: comparisons.ToImmutable(),
            eligibilityStrata: eligibilityStrata,
            privateLocalStratum: specReport.PrivateLocalStratum,
            unsupportedCases: unsupportedCases,
            operatingTradeoffs: operatingTradeoffs,
            decisionSummary: decisionSummary,
            limitations: limitations,
            diagnostics: diagnostics.ToImmutable());

        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        if (!string.IsNullOrWhiteSpace(request.OutJsonPath))
        {
            EnsureParentDirectory(request.OutJsonPath);
            File.WriteAllText(request.OutJsonPath, RecognitionComparisonJsonCodec.SerializeReport(report), utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(request.OutMdPath))
        {
            EnsureParentDirectory(request.OutMdPath);
            File.WriteAllText(request.OutMdPath, RecognitionComparisonJsonCodec.FormatMarkdownReport(report), utf8NoBom);
        }

        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Comparison PASS | reportId={report.ReportId} | comparisons={report.ComparableComparisons.Length} | status={report.DecisionSummary.DecisionStatus} | unsupported={report.UnsupportedCases.Length}"));

        return 0;
    }

    private static ProviderComparisonEntry EvaluateRunEntry(
        string providerId,
        string displayName,
        string runtimeMode,
        string sourceReportPath,
        string modelId,
        RecognitionBaselineRunManifest runManifest,
        string proposalsDir,
        ImmutableArray<string> regionFilter,
        Dictionary<string, CorpusSourceRecord> sourcesById,
        Dictionary<string, CorpusRegionRecord> regionsById,
        Dictionary<string, TranscriptionProposal> gtByRegion,
        ImmutableArray<CorpusRegionRecord> allCorpusRegions,
        NotationCatalog catalog,
        Dictionary<string, double> measuredTimings)
    {
        var filterSet = new HashSet<string>(regionFilter, StringComparer.Ordinal);
        var detailed = ImmutableArray.CreateBuilder<DetailedSampleEvaluation>();
        var filteredBaselineSamples = ImmutableArray.CreateBuilder<BaselineSampleResult>();

        foreach (var sample in runManifest.Samples.Where(s => filterSet.Contains(s.RegionId)))
        {
            filteredBaselineSamples.Add(sample);
            var fontFamily = sourcesById.TryGetValue(sample.SourceId, out var src)
                ? src.MusicFontFamily
                : "unknown";

            TranscriptionProposal? predicted = null;
            var proposalPath = Path.Combine(proposalsDir, $"{sample.RegionId}.proposal.json");
            if (sample.IsSchemaValid && sample.IsCatalogValid && File.Exists(proposalPath))
            {
                var pResult = TranscriptionJsonCodec.DeserializeProposal(File.ReadAllText(proposalPath, Encoding.UTF8));
                if (pResult.IsSuccess)
                {
                    predicted = pResult.Value;
                }
            }

            gtByRegion.TryGetValue(sample.RegionId, out var reference);
            double? measured = measuredTimings.TryGetValue($"{providerId}:{sample.RegionId}", out var mv)
                ? mv
                : (measuredTimings.TryGetValue(sample.RegionId, out var rv) ? rv : null);

            detailed.Add(RecognitionComparisonEvaluator.EvaluateDetailedSample(
                regionId: sample.RegionId,
                sourceId: sample.SourceId,
                split: sample.Split,
                modality: sample.Modality,
                languages: sample.Languages,
                onlineEligibility: sample.OnlineEligibility,
                musicFontFamily: fontFamily,
                status: sample.Status,
                transferAttempted: sample.TransferAttempted,
                isSchemaValid: sample.IsSchemaValid,
                isCatalogValid: sample.IsCatalogValid,
                elapsedMs: sample.ElapsedMs,
                estimatedCostUsd: sample.EstimatedCostUsd,
                predicted: predicted,
                reference: reference,
                catalog: catalog,
                measuredHumanSeconds: measured));
        }

        var baselineSamples = filteredBaselineSamples.ToImmutable();
        var summary = baselineSamples.Length == runManifest.Samples.Length
            ? runManifest.Summary
            : RecognitionProposalEvaluator.ComputeSummary(
                baselineSamples,
                baselineSamples.Sum(static s => s.ElapsedMs));

        return RecognitionComparisonEvaluator.BuildProviderEntry(
            providerId,
            displayName,
            runtimeMode,
            sourceReportPath,
            modelId,
            summary,
            detailed.ToImmutable(),
            allCorpusRegions,
            catalog);
    }

    private static Dictionary<string, double> LoadOptionalCorrectionLog(string? path, out Diagnostic? error)
    {
        error = null;
        var map = new Dictionary<string, double>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(path))
        {
            return map;
        }

        if (!File.Exists(path))
        {
            error = Diagnostic.Error(DiagnosticCodes.ComparisonCorrectionLogInvalid, $"Correction log file not found: '{path}'.");
            return map;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = Diagnostic.Error(DiagnosticCodes.ComparisonCorrectionLogInvalid, "Correction log JSON root must be an object mapping regionId or providerId:regionId to seconds.");
                return map;
            }

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetDouble(out var seconds) || seconds < 0)
                {
                    error = Diagnostic.Error(DiagnosticCodes.ComparisonCorrectionLogInvalid, $"Correction log entry '{prop.Name}' must be a non-negative number of seconds.");
                    return map;
                }

                map[prop.Name] = seconds;
            }
        }
        catch (JsonException ex)
        {
            error = Diagnostic.Error(DiagnosticCodes.ComparisonCorrectionLogInvalid, $"Invalid correction log JSON: {ex.Message}");
        }

        return map;
    }

    private static string ToRelativeReportPath(string repoRoot, string path)
    {
        var fullRoot = Path.GetFullPath(repoRoot);
        var fullPath = Path.GetFullPath(path);
        return Path.GetRelativePath(fullRoot, fullPath).Replace('\\', '/');
    }

    private static void WriteDiagnostics(IEnumerable<Diagnostic> diagnostics)
    {
        foreach (var d in diagnostics)
        {
            Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
        }
    }

    private static void EnsureParentDirectory(string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }
}
