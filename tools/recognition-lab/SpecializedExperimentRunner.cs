using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Pdf;
using ByzWrite.Infrastructure.Recognition.Specialized;
using SkiaSharp;

namespace ByzWrite.RecognitionLab;

internal sealed record SpecializedExperimentRequest(
    string ManifestPath,
    string CatalogPath,
    string RepoRoot,
    CorpusSplit TargetSplit,
    ImmutableArray<string> BaselineJsonPaths,
    string? PrivateManifestPath,
    string? ProbePrivatePdfPath,
    string? OutMdPath,
    string? OutJsonPath,
    string? ProposalsDir);

internal static class SpecializedExperimentRunner
{
    private const int MaxPrivatePdfProbePages = 2;
    private const int PrivatePdfProbeDpi = 150;

    public static async Task<int> RunAsync(
        SpecializedExperimentRequest request,
        CancellationToken cancellationToken)
    {
        var generatedAtUtc = DateTimeOffset.UtcNow;
        var experimentId = $"s11.4_{generatedAtUtc:yyyyMMdd_HHmmss}";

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

        // Fail closed on protected blind/frozen splits.
        if (request.TargetSplit is CorpusSplit.FrozenFinalS14 or CorpusSplit.Test)
        {
            Console.Error.WriteLine($"Error [{DiagnosticCodes.CorpusBlindSplitContaminated}] Fail-closed: S11.4 specialized experiment cannot run on protected split '{request.TargetSplit}'.");
            return 1;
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
            foreach (var d in diags)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        var manifest = RecognitionCorpusJsonCodec.DeserializeManifest(manifestJson).Value;
        var sourcesById = manifest.Sources.ToDictionary(static s => s.SourceId, StringComparer.Ordinal);

        var profilePath = Path.Combine(request.RepoRoot, "Assets", "notation", "profiles", "ez-psaltica-v1.json");
        var profileResult = NotationFontProfileLoader.LoadFromJson(File.ReadAllText(profilePath, Encoding.UTF8));
        if (profileResult.IsFailure)
        {
            foreach (var d in profileResult.Error)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        var fontProfile = profileResult.Value;
        using var fontResolver = new DefaultFontResolver(new FontResolverOptions
        {
            ProfilesDirectory = Path.Combine(request.RepoRoot, "Assets", "notation", "profiles"),
            FontsDirectory = Path.Combine(request.RepoRoot, "Assets", "fonts"),
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            AdditionalFontSearchDirectories = [Path.Combine(request.RepoRoot, "Assets", "fonts", "text")],
        });

        var targetRegions = manifest.Regions
            .Where(r => r.Split == request.TargetSplit)
            .ToImmutableArray();

        if (targetRegions.IsEmpty)
        {
            Console.Error.WriteLine($"No corpus regions found in split '{request.TargetSplit}'.");
            return 1;
        }

        var eligibleIds = targetRegions
            .Where(static r => r.OnlineEligibility.IsOnlineTransferPermitted())
            .Select(static r => r.RegionId)
            .ToImmutableArray();

        // Define full pipeline + 4 single-component ablations.
        var variants = new (string Id, string Name, string Disabled, string Desc, SpecializedPipelineOptions Options)[]
        {
            (
                "full_pipeline",
                "Full 5-stage pipeline",
                "none",
                "Color separation + template detection/classification + attachment/compound/ison + accents-preserving RO/EL lyric OCR + catalog structure constraints.",
                new SpecializedPipelineOptions()
            ),
            (
                "no_color_separation",
                "w/o color separation",
                "color_separation",
                "Treats all ink pixels as monochrome black, fusing overlapping red/black glyphs and removing red-channel priors.",
                new SpecializedPipelineOptions(modelId: "ez-template-ablation-nocolor", enableColorSeparation: false)
            ),
            (
                "no_attachment",
                "w/o attachment & ison stage",
                "attachment_stage",
                "Outputs base neume clusters and martyrias only (disables attached components, compound fusion, and ison binding).",
                new SpecializedPipelineOptions(modelId: "ez-template-ablation-noattach", enableAttachmentStage: false)
            ),
            (
                "no_lyric_ocr",
                "w/o accents-preserving lyric OCR",
                "lyric_ocr",
                "Skips syllable OCR and leaves lyrics null on all clusters.",
                new SpecializedPipelineOptions(modelId: "ez-template-ablation-nolyrics", enableLyricOcr: false)
            ),
            (
                "no_structure_constraints",
                "w/o structure constraints",
                "structure_constraints",
                "Disables inline rubric suppression, martyria grouping, small-mark pairing, anchor compatibility checks, and catalog repair.",
                new SpecializedPipelineOptions(modelId: "ez-template-ablation-nostruct", enableStructureConstraints: false)
            ),
        };

        var fullProvider = new SpecializedLocalTranscriptionProvider(catalog, fontProfile, fontResolver, variants[0].Options);
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Built zero-leakage synthetic template bank: notation={fullProvider.NotationTemplateCount}, text={fullProvider.TextTemplateCount}"));

        var fullRun = await RunVariantAsync(
            experimentId,
            "full_pipeline",
            manifest,
            targetRegions,
            catalog,
            request.RepoRoot,
            fullProvider,
            request.TargetSplit,
            request.ProposalsDir,
            cancellationToken);

        var fullSummary = fullRun.Summary;
        var ablationsBuilder = ImmutableArray.CreateBuilder<AblationVariantSummary>(variants.Length);
        ablationsBuilder.Add(new AblationVariantSummary(
            variants[0].Id,
            variants[0].Name,
            variants[0].Disabled,
            variants[0].Desc,
            variants[0].Options.ToSanitizedSnapshot(catalog.CatalogVersion),
            fullSummary,
            DeltaBaseNeumeSer: 0.0,
            DeltaComponentAttachmentF1: 0.0,
            DeltaFthoraF1: 0.0,
            DeltaMartyriaF1: 0.0,
            DeltaIsonF1: 0.0,
            DeltaPrimaryLyricCer: 0.0,
            DeltaFragmentExactMatchRate: 0.0,
            DeltaMeanLatencyMs: 0.0));

        for (var i = 1; i < variants.Length; i++)
        {
            var v = variants[i];
            var provider = new SpecializedLocalTranscriptionProvider(catalog, fontProfile, fontResolver, v.Options);
            var vRun = await RunVariantAsync(
                experimentId,
                v.Id,
                manifest,
                targetRegions,
                catalog,
                request.RepoRoot,
                provider,
                request.TargetSplit,
                proposalsDir: null,
                cancellationToken);

            var vs = vRun.Summary;
            ablationsBuilder.Add(new AblationVariantSummary(
                v.Id,
                v.Name,
                v.Disabled,
                v.Desc,
                v.Options.ToSanitizedSnapshot(catalog.CatalogVersion),
                vs,
                DiffOpt(vs.AggregateBaseNeumeSequence?.ErrorRate, fullSummary.AggregateBaseNeumeSequence?.ErrorRate),
                DiffOpt(vs.AggregateComponentAttachments?.F1, fullSummary.AggregateComponentAttachments?.F1),
                DiffOpt(vs.AggregateFthoras?.F1, fullSummary.AggregateFthoras?.F1),
                DiffOpt(vs.AggregateMartyrias?.F1, fullSummary.AggregateMartyrias?.F1),
                DiffOpt(vs.AggregateIsonChanges?.F1, fullSummary.AggregateIsonChanges?.F1),
                DiffOpt(vs.AggregateLyrics?.PrimaryCer, fullSummary.AggregateLyrics?.PrimaryCer),
                vs.FragmentExactMatchRate - fullSummary.FragmentExactMatchRate,
                DiffOpt(vs.MeanLatencyMs, fullSummary.MeanLatencyMs)));
        }

        // Load S11.3 baseline reports and construct exact overlapping comparisons.
        var baselinePaths = ResolveBaselinePaths(request);
        var comparisons = ImmutableArray.CreateBuilder<OverlappingBaselineComparisonRow>();
        var warrantRationale = ImmutableArray.CreateBuilder<string>();

        foreach (var baselinePath in baselinePaths)
        {
            if (!File.Exists(baselinePath))
            {
                continue;
            }

            var bRes = RecognitionBaselineRunJsonCodec.DeserializeRunManifest(File.ReadAllText(baselinePath, Encoding.UTF8));
            if (bRes.IsFailure)
            {
                continue;
            }

            var bManifest = bRes.Value;
            var bIds = bManifest.Samples.Select(static s => s.RegionId).ToHashSet(StringComparer.Ordinal);
            var overlapIds = eligibleIds.Where(bIds.Contains).ToImmutableArray();
            if (overlapIds.IsEmpty)
            {
                continue;
            }

            var overlapSet = overlapIds.ToHashSet(StringComparer.Ordinal);
            var relPath = Path.GetRelativePath(request.RepoRoot, baselinePath).Replace('\\', '/');

            var bOverlapSamples = bManifest.Samples.Where(s => overlapSet.Contains(s.RegionId)).ToImmutableArray();
            var bOverlapSummary = RecognitionProposalEvaluator.ComputeSummary(
                bOverlapSamples,
                bOverlapSamples.Sum(static s => s.ElapsedMs));

            comparisons.Add(new OverlappingBaselineComparisonRow(
                $"{bManifest.ProviderConfig.ProviderId}_{overlapIds.Length}r",
                $"Online baseline (`{bManifest.ProviderConfig.ModelId}`, {overlapIds.Length}-region)",
                relPath,
                overlapIds,
                bOverlapSummary,
                $"S11.3 run `{bManifest.RunId}` ({bManifest.Status})"));

            var specOverlapSamples = fullRun.Samples.Where(s => overlapSet.Contains(s.RegionId)).ToImmutableArray();
            var specOverlapSummary = RecognitionProposalEvaluator.ComputeSummary(
                specOverlapSamples,
                specOverlapSamples.Sum(static s => s.ElapsedMs));

            comparisons.Add(new OverlappingBaselineComparisonRow(
                $"specialized_local_{overlapIds.Length}r",
                $"Specialized local (.NET 10, {overlapIds.Length}-region)",
                $"tools/recognition-lab/reports/s11.4-specialized-experiment.json",
                overlapIds,
                specOverlapSummary,
                "Full 5-stage offline pipeline on exact overlapping region IDs"));

            if (overlapIds.Length == eligibleIds.Length && bOverlapSummary.SchemaValidCount < bOverlapSummary.AttemptedCount)
            {
                warrantRationale.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"S11.3 full `{request.TargetSplit}` online baseline (`{bManifest.RunId}`): {bOverlapSummary.SchemaValidCount}/{bOverlapSummary.AttemptedCount} schema valid, {bOverlapSummary.CatalogValidCount}/{bOverlapSummary.AttemptedCount} catalog valid, mean latency {bOverlapSummary.MeanLatencyMs:F0} ms (truncated output)."));
            }
            else if (overlapIds.Length == 1 && bOverlapSummary.FragmentExactMatchCount == 0)
            {
                var ser = bOverlapSummary.AggregateBaseNeumeSequence?.ErrorRate ?? 0.0;
                var compF1 = bOverlapSummary.AggregateComponentAttachments?.F1 ?? 0.0;
                warrantRationale.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"S11.3 single-sample live baseline (`{bManifest.RunId}` on `{overlapIds[0]}`): 0/1 exact match, Base Neume SER {ser * 100.0:F1}%, Component Attachment F1 {compF1 * 100.0:F1}%, latency {bOverlapSummary.MeanLatencyMs:F0} ms."));
            }
        }

        // If no baseline JSON was loaded, still add full specialized summary.
        if (comparisons.Count == 0)
        {
            comparisons.Add(new OverlappingBaselineComparisonRow(
                "specialized_local_full",
                $"Specialized local (.NET 10, {eligibleIds.Length}-region)",
                "tools/recognition-lab/reports/s11.4-specialized-experiment.json",
                eligibleIds,
                fullSummary));
        }

        warrantRationale.Add("ADR-004 privacy/coverage gap: online multimodal providers are fail-closed (0% coverage) on LocalOnlyPrivate real author scores (REM.1) and LocalOnlyRestricted reference charts.");

        // Separate Dev diagnostic run (never mixed with Validation).
        RecognitionBaselineRunManifest? devDiagnosticRun = null;
        if (request.TargetSplit != CorpusSplit.Dev)
        {
            var devRegions = manifest.Regions
                .Where(static r => r.Split == CorpusSplit.Dev && !string.IsNullOrWhiteSpace(r.GroundTruthRelativePath))
                .ToImmutableArray();
            if (!devRegions.IsEmpty)
            {
                devDiagnosticRun = await RunVariantAsync(
                    experimentId,
                    "dev_diagnostic",
                    manifest,
                    devRegions,
                    catalog,
                    request.RepoRoot,
                    fullProvider,
                    CorpusSplit.Dev,
                    proposalsDir: null,
                    cancellationToken);
            }
        }

        // Separate Private Local-Only Stratum (ADR-004: strictly offline, zero raw text/paths persisted).
        var privateStratum = await RunPrivateLocalStratumAsync(
            request,
            manifest,
            sourcesById,
            catalog,
            fullProvider,
            cancellationToken);

        var labelLimits = ImmutableArray.Create(
            $"Corpus currently contains {manifest.Regions.Count(r => !string.IsNullOrWhiteSpace(r.GroundTruthRelativePath))} reviewed synthetic/probe regions and 0 reviewed real author score crops (REM.1 pending).",
            "Synthetic editor-rendered glyph templates (ez-psaltica-v1.json + Noto Serif) are used with zero Validation/Dev ground-truth leakage.",
            "No neural network training and no Python environment were started: label count is far below the threshold required for supervised deep-learning training or unseen-font generalization claims.",
            "Before considering any trainable model (e.g. CRNN/YOLO/Transformer) in Python, materialize and manually review >= 50–100 real author crops across >= 2 music fonts (e.g. ez-psaltica and melodos-base).");

        var limitations = ImmutableArray.Create(
            "All Validation/Dev correctness metrics reflect synthetic EZ Psaltica renders; they do not establish accuracy on scanned PDFs, camera photos, or unseen fonts such as melodos-base.",
            "Unlabeled private local probes report pipeline execution, contract validity, unknown rates, and latency only — never accuracy claims.",
            "Production editor integration remains deferred to Stage 12 (S12); no DI or Desktop UI behavior was changed.");

        var report = new RecognitionSpecializedExperimentReport(
            ContractVersions.RecognitionSpecializedExperimentSchemaVersion,
            experimentId,
            generatedAtUtc,
            manifest.CorpusId,
            manifest.CorpusVersion,
            SpecializedExperimentDecision.EvaluatedWarranted,
            warrantRationale.ToImmutable(),
            request.TargetSplit,
            eligibleIds,
            comparisons.ToImmutable(),
            fullRun,
            ablationsBuilder.ToImmutable(),
            devDiagnosticRun,
            privateStratum,
            labelLimits,
            limitations);

        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        if (!string.IsNullOrWhiteSpace(request.OutJsonPath))
        {
            EnsureParentDirectory(request.OutJsonPath);
            File.WriteAllText(request.OutJsonPath, RecognitionSpecializedExperimentJsonCodec.SerializeReport(report), utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(request.OutMdPath))
        {
            EnsureParentDirectory(request.OutMdPath);
            File.WriteAllText(request.OutMdPath, RecognitionSpecializedExperimentJsonCodec.FormatMarkdownReport(report), utf8NoBom);
        }

        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"SpecializedExperiment PASS | split={request.TargetSplit} | n={fullSummary.GroundTruthEvaluatedCount} | schema={fullSummary.SchemaValidCount}/{fullSummary.AttemptedCount} | catalog={fullSummary.CatalogValidCount}/{fullSummary.AttemptedCount} | exact={fullSummary.FragmentExactMatchCount}/{fullSummary.GroundTruthEvaluatedCount} | SER={FmtOptPct(fullSummary.AggregateBaseNeumeSequence?.ErrorRate)} | CompF1={FmtOptPct(fullSummary.AggregateComponentAttachments?.F1)} | FthoraF1={FmtOptPct(fullSummary.AggregateFthoras?.F1)} | MartyriaF1={FmtOptPct(fullSummary.AggregateMartyrias?.F1)} | IsonF1={FmtOptPct(fullSummary.AggregateIsonChanges?.F1)} | PrimaryCER={FmtOptPct(fullSummary.AggregateLyrics?.PrimaryCer)} | meanLatency={fullSummary.MeanLatencyMs:F0} ms | cost=$0.00 | privateProbes={privateStratum.UnlabeledPrivateProbeCount}"));

        return 0;
    }

    private static async Task<RecognitionBaselineRunManifest> RunVariantAsync(
        string experimentId,
        string variantId,
        RecognitionCorpusManifest manifest,
        ImmutableArray<CorpusRegionRecord> regions,
        NotationCatalog catalog,
        string repoRoot,
        SpecializedLocalTranscriptionProvider provider,
        CorpusSplit split,
        string? proposalsDir,
        CancellationToken cancellationToken)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var sw = Stopwatch.StartNew();
        var samples = ImmutableArray.CreateBuilder<BaselineSampleResult>(regions.Length);

        if (!string.IsNullOrWhiteSpace(proposalsDir))
        {
            Directory.CreateDirectory(proposalsDir);
        }

        foreach (var region in regions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var imgPath = Path.Combine(repoRoot, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
            var bytes = File.ReadAllBytes(imgPath);
            var req = new TranscriptionRequest(
                $"req_{region.RegionId}",
                ContractVersions.TranscriptionContractVersion,
                catalog.CatalogVersion,
                region.PageIndex,
                new TranscriptionRegion(0, 0, region.CropPixelWidth, region.CropPixelHeight),
                GuessMediaType(imgPath),
                Convert.ToBase64String(bytes),
                region.Languages);

            var exec = await provider.RecognizeWithTelemetryAsync(req, region.OnlineEligibility, cancellationToken);

            var correctness = new SampleCorrectnessMetrics(false, null, null, null, null, null, null, null);
            if (exec.Proposal is not null && !string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
            {
                var gtPath = Path.Combine(repoRoot, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(gtPath))
                {
                    var gtRes = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
                    if (gtRes.IsSuccess)
                    {
                        correctness = RecognitionProposalEvaluator.Evaluate(exec.Proposal, gtRes.Value.ReferenceProposal);
                    }
                }
            }

            // Never write proposals for private/restricted regions into tracked directories.
            if (!string.IsNullOrWhiteSpace(proposalsDir)
                && exec.Proposal is not null
                && region.OnlineEligibility.IsOnlineTransferPermitted())
            {
                var outPath = Path.Combine(proposalsDir, $"{region.RegionId}.proposal.json");
                File.WriteAllText(outPath, TranscriptionJsonCodec.SerializeProposal(exec.Proposal), new UTF8Encoding(false));
            }

            var status = exec.Proposal is null
                ? BaselineSampleStatus.FailedResponseFormat
                : !exec.Metadata.IsSchemaValid
                    ? BaselineSampleStatus.FailedSchemaValidation
                    : !exec.Metadata.IsCatalogValid
                        ? BaselineSampleStatus.FailedCatalogValidation
                        : BaselineSampleStatus.Succeeded;

            var predClusters = exec.Proposal?.Lines.Sum(static l => l.Clusters.Length) ?? 0;
            var predComps = exec.Proposal?.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)) ?? 0;
            var predMart = exec.Proposal?.Lines.Sum(static l => l.Martyrias.Length) ?? 0;
            var predUnknown = exec.Proposal?.Unknowns.Length ?? 0;

            samples.Add(new BaselineSampleResult(
                region.RegionId,
                region.SourceId,
                region.Split,
                region.Modality,
                region.Languages,
                region.OnlineEligibility,
                status,
                transferAttempted: true,
                exec.Metadata.IsSchemaValid,
                exec.Metadata.IsCatalogValid,
                schemaErrorCount: exec.Metadata.IsSchemaValid ? 0 : 1,
                catalogErrorCount: exec.Metadata.CatalogValidationDiagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error),
                attemptCount: exec.Metadata.AttemptCount,
                retryCount: exec.Metadata.RetryCount,
                elapsedMs: exec.Metadata.ElapsedMs,
                httpStatusCode: null,
                resolvedModelVersion: exec.Metadata.ResolvedModelVersion,
                tokenUsage: null,
                estimatedCostUsd: 0m,
                predClusters,
                predComps,
                predMart,
                predUnknown,
                correctness,
                exec.Diagnostics));
        }

        sw.Stop();
        var summary = RecognitionProposalEvaluator.ComputeSummary(samples.ToImmutable(), sw.Elapsed.TotalMilliseconds);

        var configSnapshot = new BaselineProviderConfigSnapshot(
            provider.Options.PipelineId,
            OnlineApiProtocol.GeminiGenerateContent,
            "local-offline",
            provider.Options.ModelId,
            "n/a-local-omr",
            ContractVersions.TranscriptionContractVersion,
            ContractVersions.TranscriptionContractVersion,
            catalog.CatalogVersion,
            0.0,
            1,
            60.0,
            0,
            new TokenPricingRate(0m, 0m, 0m, "offline-local-zero-cost"),
            OnlineTransferAuthorized: false,
            AuthorizationReference: "ADR-004:local-offline-no-network");

        return new RecognitionBaselineRunManifest(
            ContractVersions.RecognitionBaselineRunSchemaVersion,
            $"{experimentId}_{variantId}",
            startedUtc,
            DateTimeOffset.UtcNow,
            manifest.CorpusId,
            manifest.CorpusVersion,
            split,
            summary.FailedCount == 0 ? BaselineRunStatus.Completed : BaselineRunStatus.CompletedWithFailures,
            configSnapshot,
            summary,
            samples.ToImmutable(),
            ["Offline local specialized pipeline: 0 network calls, $0.00 cost."]);
    }

    private static async Task<PrivateLocalStratumReport> RunPrivateLocalStratumAsync(
        SpecializedExperimentRequest request,
        RecognitionCorpusManifest manifest,
        Dictionary<string, CorpusSourceRecord> sourcesById,
        NotationCatalog catalog,
        SpecializedLocalTranscriptionProvider provider,
        CancellationToken cancellationToken)
    {
        var probeSamples = ImmutableArray.CreateBuilder<PrivateLocalProbeSample>();
        var reviewedResults = ImmutableArray.CreateBuilder<BaselineSampleResult>();
        var reviewedCount = 0;
        var unlabeledCount = 0;

        // 0. Optional local-only private manifest (e.g. tools/recognition-lab/private-local/manifest.local.json).
        if (!string.IsNullOrWhiteSpace(request.PrivateManifestPath) && File.Exists(request.PrivateManifestPath))
        {
            var privJson = File.ReadAllText(request.PrivateManifestPath, Encoding.UTF8);
            var privManifestRes = RecognitionCorpusJsonCodec.DeserializeManifest(privJson);
            if (privManifestRes.IsSuccess)
            {
                var privSources = privManifestRes.Value.Sources.ToDictionary(static s => s.SourceId, StringComparer.Ordinal);
                foreach (var region in privManifestRes.Value.Regions)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (region.Split is CorpusSplit.FrozenFinalS14 or CorpusSplit.Test)
                    {
                        continue;
                    }

                    var imgPath = Path.Combine(request.RepoRoot, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(imgPath))
                    {
                        continue;
                    }

                    var sourceFont = privSources.TryGetValue(region.SourceId, out var src) ? src.MusicFontFamily : "unknown";
                    var bytes = File.ReadAllBytes(imgPath);
                    var req = new TranscriptionRequest(
                        $"req_priv_{region.RegionId}",
                        ContractVersions.TranscriptionContractVersion,
                        catalog.CatalogVersion,
                        region.PageIndex,
                        new TranscriptionRegion(0, 0, region.CropPixelWidth, region.CropPixelHeight),
                        GuessMediaType(imgPath),
                        Convert.ToBase64String(bytes),
                        region.Languages);

                    var exec = await provider.RecognizeWithTelemetryAsync(req, region.OnlineEligibility, cancellationToken);

                    SampleCorrectnessMetrics? correctness = null;
                    var hasReviewedGt = false;
                    if (exec.Proposal is not null && !string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
                    {
                        var gtPath = Path.Combine(request.RepoRoot, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(gtPath))
                        {
                            var gtRes = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
                            if (gtRes.IsSuccess && gtRes.Value.Review.Status == GroundTruthReviewStatus.ReviewedApproved)
                            {
                                hasReviewedGt = true;
                                correctness = RecognitionProposalEvaluator.Evaluate(exec.Proposal, gtRes.Value.ReferenceProposal);
                                reviewedCount++;

                                var status = !exec.Metadata.IsSchemaValid
                                    ? BaselineSampleStatus.FailedSchemaValidation
                                    : !exec.Metadata.IsCatalogValid
                                        ? BaselineSampleStatus.FailedCatalogValidation
                                        : BaselineSampleStatus.Succeeded;
                                reviewedResults.Add(new BaselineSampleResult(
                                    region.RegionId,
                                    region.SourceId,
                                    region.Split,
                                    region.Modality,
                                    region.Languages,
                                    region.OnlineEligibility,
                                    status,
                                    transferAttempted: true,
                                    exec.Metadata.IsSchemaValid,
                                    exec.Metadata.IsCatalogValid,
                                    exec.Metadata.IsSchemaValid ? 0 : 1,
                                    exec.Metadata.CatalogValidationDiagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error),
                                    exec.Metadata.AttemptCount,
                                    exec.Metadata.RetryCount,
                                    exec.Metadata.ElapsedMs,
                                    httpStatusCode: null,
                                    exec.Metadata.ResolvedModelVersion,
                                    tokenUsage: null,
                                    estimatedCostUsd: 0m,
                                    exec.Proposal.Lines.Sum(static l => l.Clusters.Length),
                                    exec.Proposal.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)),
                                    exec.Proposal.Lines.Sum(static l => l.Martyrias.Length),
                                    exec.Proposal.Unknowns.Length,
                                    correctness,
                                    exec.Diagnostics));
                            }
                        }
                    }

                    if (!hasReviewedGt)
                    {
                        unlabeledCount++;
                    }

                    probeSamples.Add(BuildSanitizedProbeSample(
                        region.RegionId,
                        region.SourceId,
                        region.Split,
                        region.Modality,
                        region.OnlineEligibility,
                        sourceFont,
                        hasReviewedGt,
                        exec,
                        correctness,
                        ["Evaluated locally from private manifest; zero raw text/images persisted."]));
                }
            }
        }

        // 1. LocalOnlyRestricted reference chart in repo (if materialized).
        foreach (var region in manifest.Regions.Where(static r => !r.OnlineEligibility.IsOnlineTransferPermitted()))
        {
            var imgPath = Path.Combine(request.RepoRoot, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(imgPath))
            {
                continue;
            }

            var sourceFont = sourcesById.TryGetValue(region.SourceId, out var src) ? src.MusicFontFamily : "unknown";
            var bytes = File.ReadAllBytes(imgPath);
            var req = new TranscriptionRequest(
                $"req_priv_{region.RegionId}",
                ContractVersions.TranscriptionContractVersion,
                catalog.CatalogVersion,
                region.PageIndex,
                new TranscriptionRegion(0, 0, region.CropPixelWidth, region.CropPixelHeight),
                GuessMediaType(imgPath),
                Convert.ToBase64String(bytes),
                region.Languages);

            var exec = await provider.RecognizeWithTelemetryAsync(req, region.OnlineEligibility, cancellationToken);
            unlabeledCount++;
            probeSamples.Add(BuildSanitizedProbeSample(
                region.RegionId,
                region.SourceId,
                region.Split,
                region.Modality,
                region.OnlineEligibility,
                sourceFont,
                hasReviewedGt: false,
                exec,
                correctness: null,
                ["Reference chart without chant GT; verifies offline execution on LocalOnlyRestricted."]));
        }

        // 2. Private local real author PDF probe (in-memory only, zero pixels/text/paths saved).
        var privatePdfPath = request.ProbePrivatePdfPath
            ?? Path.Combine(request.RepoRoot, "tools", "recognition-lab", "private-local", "TEST OXIA.pdf");

        if (File.Exists(privatePdfPath))
        {
            var rasterizer = new PdfToImageRasterizer(new NoOpOperationLogger());
            var infoRes = await rasterizer.InspectDocumentAsync(privatePdfPath, cancellationToken: cancellationToken);
            if (infoRes.IsSuccess && infoRes.Value.PageCount > 0)
            {
                var pagesToProbe = Math.Min(MaxPrivatePdfProbePages, infoRes.Value.PageCount);
                for (var pageIdx = 0; pageIdx < pagesToProbe; pageIdx++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var renderRes = await rasterizer.RasterizePageAsync(
                        privatePdfPath,
                        pageIdx,
                        dpi: PrivatePdfProbeDpi,
                        cancellationToken: cancellationToken);

                    if (renderRes.IsFailure)
                    {
                        continue;
                    }

                    var pngBytes = renderRes.Value.PngBytes.ToArray();
                    using var rendered = SKBitmap.Decode(pngBytes);
                    if (rendered is null)
                    {
                        continue;
                    }

                    var req = new TranscriptionRequest(
                        $"req_priv_rem1_p{pageIdx}",
                        ContractVersions.TranscriptionContractVersion,
                        catalog.CatalogVersion,
                        pageIdx,
                        new TranscriptionRegion(0, 0, rendered.Width, rendered.Height),
                        "image/png",
                        Convert.ToBase64String(pngBytes),
                        ["ro"]);

                    var exec = await provider.RecognizeWithTelemetryAsync(
                        req,
                        OnlineTransferEligibility.LocalOnlyPrivate,
                        cancellationToken);

                    unlabeledCount++;
                    var obs = ImmutableArray.Create(
                        "In-memory PDFium probe only; 0 images/text written to disk.",
                        "Unseen font domain shift: melodos-base vs ez-psaltica synthetic templates.");

                    probeSamples.Add(BuildSanitizedProbeSample(
                        $"private_rem1_dev_01_p{pageIdx}",
                        "src_real_rem1_dev_01",
                        CorpusSplit.Dev,
                        CorpusModality.PdfDigital,
                        OnlineTransferEligibility.LocalOnlyPrivate,
                        "melodos-base",
                        hasReviewedGt: false,
                        exec,
                        correctness: null,
                        obs));
                }
            }
        }

        var labelAssessment = reviewedCount == 0
            ? "Insufficient real labels for accuracy or neural training (0 reviewed real author score crops; REM.1 GT pending). Unlabeled probes measure offline execution, contract validity, unknown rate, and unseen-font domain shift only."
            : string.Create(CultureInfo.InvariantCulture, $"{reviewedCount} reviewed real ground-truth region(s) evaluated locally.");

        var aggregateReviewedSummary = reviewedResults.Count > 0
            ? RecognitionProposalEvaluator.ComputeSummary(
                reviewedResults.ToImmutable(),
                reviewedResults.Sum(static s => s.ElapsedMs))
            : null;

        return new PrivateLocalStratumReport(
            onlineBaselineStatus: "BlockedFailClosed (ADR-004: TRANSCRIPTION_NOT_ELIGIBLE_ONLINE — 0% coverage on LocalOnlyPrivate/LocalOnlyRestricted)",
            specializedLocalStatus: probeSamples.Count > 0 ? "ExecutedOfflineLocal (0 HTTP calls, $0.00 cost)" : "NoPrivateSamplesPresentOnHost",
            reviewedRealGroundTruthCount: reviewedCount,
            unlabeledPrivateProbeCount: unlabeledCount,
            labelSufficiencyAssessment: labelAssessment,
            samples: probeSamples.ToImmutable(),
            aggregateReviewedSummary: aggregateReviewedSummary);
    }

    private static PrivateLocalProbeSample BuildSanitizedProbeSample(
        string sampleKey,
        string sourceId,
        CorpusSplit split,
        CorpusModality modality,
        OnlineTransferEligibility eligibility,
        string musicFontFamily,
        bool hasReviewedGt,
        TranscriptionExecutionResult exec,
        SampleCorrectnessMetrics? correctness,
        ImmutableArray<string> observations)
    {
        var prop = exec.Proposal;
        var lines = prop?.Lines.Length ?? 0;
        var clusters = prop?.Lines.Sum(static l => l.Clusters.Length) ?? 0;
        var comps = prop?.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)) ?? 0;
        var marts = prop?.Lines.Sum(static l => l.Martyrias.Length) ?? 0;
        var isons = prop?.Lines.Sum(static l => l.Clusters.Count(static c => c.IsonChange is not null)) ?? 0;
        var unknowns = prop?.Unknowns.Length ?? 0;

        double? meanConf = null;
        if (prop is not null && clusters > 0)
        {
            var confs = prop.Lines
                .SelectMany(static l => l.Clusters)
                .Where(static c => c.Confidence.HasValue)
                .Select(static c => c.Confidence!.Value)
                .ToList();
            if (confs.Count > 0)
            {
                meanConf = confs.Average();
            }
        }

        return new PrivateLocalProbeSample(
            sampleKey,
            sourceId,
            split,
            modality,
            eligibility,
            musicFontFamily,
            hasReviewedGt,
            exec.Proposal is not null,
            exec.Metadata.IsSchemaValid,
            exec.Metadata.IsCatalogValid,
            lines,
            clusters,
            comps,
            marts,
            isons,
            unknowns,
            meanConf,
            exec.Metadata.ElapsedMs,
            correctness,
            observations);
    }

    private static ImmutableArray<string> ResolveBaselinePaths(SpecializedExperimentRequest request)
    {
        if (!request.BaselineJsonPaths.IsEmpty)
        {
            return request.BaselineJsonPaths;
        }

        return
        [
            Path.Combine(request.RepoRoot, "tools", "recognition-lab", "reports", "s11.3-online-baseline.json"),
            Path.Combine(request.RepoRoot, "tools", "recognition-lab", "reports", "s11.3-online-baseline-single.json"),
        ];
    }

    private static double? DiffOpt(double? variant, double? full)
        => variant is { } v && full is { } f ? v - f : null;

    private static string FmtOptPct(double? v)
        => v is { } val ? string.Create(CultureInfo.InvariantCulture, $"{val * 100.0:F1}%") : "n/a";

    private static string GuessMediaType(string path)
        => Path.GetExtension(path).Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(path).Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            ? "image/jpeg"
            : "image/png";

    private static void EnsureParentDirectory(string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private sealed class NoOpOperationLogger : IOperationLogger
    {
        public OperationId BeginOperation(string operationName) => OperationId.New();

        public void CompleteOperation(OperationId operationId, string operationName)
        {
        }

        public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
        {
        }

        public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
        {
        }
    }
}
