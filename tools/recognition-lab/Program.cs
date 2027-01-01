using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.RecognitionLab;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }

        var command = args[0];
        return command switch
        {
            "audit" => RunAudit(args[1..]),
            "check-online-eligibility" => RunCheckOnlineEligibility(args[1..]),
            "hash-file" => RunHashFile(args[1..]),
            "generate-synthetic-passages" => RunGenerateSyntheticPassages(args[1..]),
            "render-overlays" => RunRenderOverlays(args[1..]),
            "validate-ground-truth" => RunValidateGroundTruth(args[1..]),
            "run-online-baseline" => RunOnlineBaseline(args[1..]),
            "evaluate-proposals" => RunEvaluateProposals(args[1..]),
            "run-specialized-experiment" => RunSpecializedExperiment(args[1..]),
            "compare-providers" => RunCompareProviders(args[1..]),
            "prepare-utility-study" => RunPrepareUtilityStudy(args[1..]),
            "run-utility-trial" => RunUtilityTrial(args[1..]),
            "record-utility-trial" => RunRecordUtilityTrial(args[1..]),
            "evaluate-utility-study" => RunEvaluateUtilityStudy(args[1..]),
            _ => PrintUnknownCommand(command),
        };
    }

    private static int RunAudit(string[] args)
    {
        string? manifestPath = null;
        string? repoRoot = null;
        string? outMd = null;
        string? outJson = null;
        var verifyFiles = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                case "--verify-files":
                    verifyFiles = true;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for audit: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath))
        {
            Console.Error.WriteLine("audit requires --manifest <path>.");
            return 2;
        }

        if (!File.Exists(manifestPath))
        {
            Console.Error.WriteLine($"Manifest file not found: '{manifestPath}'.");
            return 2;
        }

        var json = File.ReadAllText(manifestPath, Encoding.UTF8);
        var result = RecognitionCorpusAuditor.ParseAndAudit(
            json,
            workspaceRootDirectory: repoRoot ?? Directory.GetCurrentDirectory(),
            verifyMaterializedFiles: verifyFiles);

        if (result.IsFailure)
        {
            foreach (var diagnostic in result.Error)
            {
                Console.Error.WriteLine($"{diagnostic.Severity} [{diagnostic.Code}] {diagnostic.Message}");
            }

            return 1;
        }

        var report = result.Value;
        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        if (!string.IsNullOrWhiteSpace(outMd))
        {
            EnsureParentDirectory(outMd);
            File.WriteAllText(outMd, RecognitionCorpusAuditor.FormatMarkdownReport(report), utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(outJson))
        {
            EnsureParentDirectory(outJson);
            File.WriteAllText(outJson, RecognitionCorpusJsonCodec.SerializeAuditReport(report), utf8NoBom);
        }

        var s = report.Summary;
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Audit {(report.Passed ? "PASS" : "FAIL")} | corpus={report.CorpusId} v{report.CorpusVersion} | sources={s.TotalSources} (mat={s.MaterializedSources}, res={s.ReservedSources}) | regions={s.TotalRegions} (active={s.NonQuarantinedRegions}, real={s.RealNonQuarantinedRegions}, synth={s.SyntheticNonQuarantinedRegions}) | online={s.OnlineEligibleRegions} local={s.LocalOnlyRegions} | s14={s.ReservedS14Sources} | errors={s.ErrorCount} warnings={s.WarningCount}"));

        foreach (var diagnostic in report.Diagnostics)
        {
            Console.WriteLine($"  {diagnostic.Severity} [{diagnostic.Code}] {diagnostic.Message}");
        }

        return report.Passed ? 0 : 1;
    }

    private static int RunCheckOnlineEligibility(string[] args)
    {
        string? manifestPath = null;
        CorpusSplit? splitFilter = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    splitFilter = parsedSplit;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for check-online-eligibility: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath))
        {
            Console.Error.WriteLine("check-online-eligibility requires --manifest <path>.");
            return 2;
        }

        if (!File.Exists(manifestPath))
        {
            Console.Error.WriteLine($"Manifest file not found: '{manifestPath}'.");
            return 2;
        }

        var json = File.ReadAllText(manifestPath, Encoding.UTF8);
        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(json);
        if (manifestResult.IsFailure)
        {
            foreach (var diagnostic in manifestResult.Error)
            {
                Console.Error.WriteLine($"{diagnostic.Severity} [{diagnostic.Code}] {diagnostic.Message}");
            }

            return 1;
        }

        var auditReport = RecognitionCorpusAuditor.Audit(manifestResult.Value);
        if (!auditReport.Passed)
        {
            Console.Error.WriteLine($"Fail-closed: manifest audit failed with {auditReport.Summary.ErrorCount.ToString(CultureInfo.InvariantCulture)} error(s).");
            foreach (var diagnostic in auditReport.Diagnostics)
            {
                Console.Error.WriteLine($"  {diagnostic.Severity} [{diagnostic.Code}] {diagnostic.Message}");
            }

            return 1;
        }

        var scopedTotal = manifestResult.Value.Regions.Count(r => splitFilter is null || r.Split == splitFilter.Value);
        var eligible = RecognitionCorpusAuditor.FilterOnlineEligibleRegions(manifestResult.Value, splitFilter);
        var blocked = scopedTotal - eligible.Length;

        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Online eligibility (ADR-004) | split={(splitFilter?.ToString() ?? "ALL")} | eligible={eligible.Length} | blocked={blocked}"));

        foreach (var region in eligible)
        {
            Console.WriteLine($"  ELIGIBLE {region.RegionId} ({region.Split}, {region.OnlineEligibility})");
        }

        return 0;
    }

    private static int RunHashFile(string[] args)
    {
        string? filePath = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--path")
            {
                filePath = ReadOptionValue(args, ref i, "--path");
            }
            else
            {
                Console.Error.WriteLine($"Unknown option for hash-file: '{args[i]}'.");
                return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            Console.Error.WriteLine("hash-file requires --path <existing-file>.");
            return 2;
        }

        var bytes = File.ReadAllBytes(filePath);
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{sha256}  {bytes.Length}  {filePath}"));
        return 0;
    }

    private static string ReadOptionValue(string[] args, ref int index, string optionName)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Option '{optionName}' requires a value.");
        }

        index++;
        return args[index];
    }

    private static void EnsureParentDirectory(string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private static int PrintUnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: '{command}'.");
        PrintUsage();
        return 2;
    }

    private static int RunGenerateSyntheticPassages(string[] args)
    {
        string? repoRoot = null;
        string? draftsDir = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--drafts-dir":
                    draftsDir = ReadOptionValue(args, ref i, "--drafts-dir");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for generate-synthetic-passages: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(repoRoot) || string.IsNullOrWhiteSpace(draftsDir))
        {
            Console.Error.WriteLine("generate-synthetic-passages requires --repo-root <path> and --drafts-dir <path>.");
            return 2;
        }

        var artifacts = SyntheticPassageGenerator.GenerateAll(repoRoot, draftsDir);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Generated {artifacts.Length} synthetic passage crop(s) and drafts in '{draftsDir}'."));
        return 0;
    }

    private static int RunRenderOverlays(string[] args)
    {
        string? manifestPath = null;
        string? repoRoot = null;
        string? draftsDir = null;
        string? outDir = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--drafts-dir":
                    draftsDir = ReadOptionValue(args, ref i, "--drafts-dir");
                    break;
                case "--out-dir":
                    outDir = ReadOptionValue(args, ref i, "--out-dir");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for render-overlays: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(outDir))
        {
            Console.Error.WriteLine("render-overlays requires --manifest <path> --out-dir <path> [--repo-root <path>] [--drafts-dir <path>].");
            return 2;
        }

        var root = repoRoot ?? Directory.GetCurrentDirectory();
        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(File.ReadAllText(manifestPath, Encoding.UTF8));
        if (manifestResult.IsFailure)
        {
            foreach (var d in manifestResult.Error)
            {
                Console.Error.WriteLine($"{d.Severity} [{d.Code}] {d.Message}");
            }

            return 1;
        }

        Directory.CreateDirectory(outDir);
        var rendered = 0;

        foreach (var region in manifestResult.Value.Regions)
        {
            string? gtPath = null;
            if (!string.IsNullOrWhiteSpace(draftsDir))
            {
                var candidate = Path.Combine(draftsDir, $"{region.RegionId}.gt.json");
                if (File.Exists(candidate))
                {
                    gtPath = candidate;
                }
            }
            else if (!string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
            {
                var candidate = Path.Combine(root, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(candidate))
                {
                    gtPath = candidate;
                }
            }

            if (gtPath is null)
            {
                continue;
            }

            var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
            if (gtResult.IsFailure)
            {
                Console.Error.WriteLine($"Failed to parse '{gtPath}': {string.Join("; ", gtResult.Error.Select(d => d.Message))}");
                return 1;
            }

            var imgPath = Path.Combine(root, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
            var outPath = Path.Combine(outDir, $"{region.RegionId}.overlay.png");
            GroundTruthOverlayRenderer.RenderOverlay(imgPath, gtResult.Value, outPath);
            rendered++;
        }

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Rendered {rendered} overlay PNG(s) into '{outDir}'."));
        return 0;
    }

    private static int RunValidateGroundTruth(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        string? outMd = null;
        string? outJson = null;
        var verifyInk = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                case "--verify-ink":
                    verifyInk = true;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for validate-ground-truth: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath))
        {
            Console.Error.WriteLine("validate-ground-truth requires --manifest <path> --catalog <path> [--repo-root <path>] [--verify-ink] [--out-md <path>] [--out-json <path>].");
            return 2;
        }

        var root = repoRoot ?? Directory.GetCurrentDirectory();
        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(File.ReadAllText(manifestPath, Encoding.UTF8));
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

        var report = RecognitionGroundTruthValidator.AuditCorpusGroundTruth(
            manifestResult.Value,
            catalogResult.Value,
            root,
            requireReviewedApproval: true);

        var inkDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        if (verifyInk)
        {
            foreach (var region in manifestResult.Value.Regions)
            {
                if (string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
                {
                    continue;
                }

                var gtPath = Path.Combine(root, region.GroundTruthRelativePath.Replace('/', Path.DirectorySeparatorChar));
                var imgPath = Path.Combine(root, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(gtPath) || !File.Exists(imgPath))
                {
                    continue;
                }

                var parsed = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
                if (parsed.IsSuccess)
                {
                    inkDiagnostics.AddRange(GroundTruthOverlayRenderer.VerifyBoundingBoxInk(imgPath, parsed.Value));
                }
            }
        }

        var allPassed = report.Passed && inkDiagnostics.Count == 0;
        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        if (!string.IsNullOrWhiteSpace(outMd))
        {
            EnsureParentDirectory(outMd);
            File.WriteAllText(outMd, RecognitionGroundTruthValidator.FormatMarkdownReport(report), utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(outJson))
        {
            EnsureParentDirectory(outJson);
            File.WriteAllText(outJson, RecognitionGroundTruthJsonCodec.SerializeAuditReport(report), utf8NoBom);
        }

        var s = report.Summary;
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"GroundTruth {(allPassed ? "PASS" : "FAIL")} | regions={s.TotalAnnotatedRegions} (reviewed={s.ReviewedApprovedRegions}, passed={s.PassedRegions}) | clusters={s.TotalClusters} comp={s.TotalComponents} fthora={s.TotalFthoras} martyria={s.TotalMartyrias} ison={s.TotalIsonChanges} lyrics={s.TotalLyrics} aux={s.TotalAuxiliaryBounds} | disagr={s.TotalDisagreements} corr={s.TotalCorrections} | errors={s.ErrorCount} warnings={s.WarningCount} inkErrors={inkDiagnostics.Count}"));

        foreach (var d in report.Diagnostics)
        {
            Console.WriteLine($"  {d.Severity} [{d.Code}] {d.Message}");
        }

        foreach (var d in inkDiagnostics)
        {
            Console.WriteLine($"  {d.Severity} [{d.Code}] {d.Message}");
        }

        return allPassed ? 0 : 1;
    }

    private static int RunOnlineBaseline(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        CorpusSplit? targetSplit = CorpusSplit.Validation;
        var regionIds = ImmutableArray.CreateBuilder<string>();
        var eligibleOnly = false;
        var authorize = false;
        string? authRef = null;
        string? provider = null;
        string? model = null;
        string? envFile = null;
        double? timeoutSec = null;
        int? maxRetries = null;
        int? maxRequests = null;
        decimal? maxCostUsd = null;
        string? outMd = null;
        string? outJson = null;
        string? proposalsDir = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    targetSplit = parsedSplit;
                    break;
                case "--region-id":
                    regionIds.Add(ReadOptionValue(args, ref i, "--region-id"));
                    break;
                case "--eligible-only":
                    eligibleOnly = true;
                    break;
                case "--authorize-online-transfer":
                    authorize = true;
                    break;
                case "--authorization-ref":
                    authRef = ReadOptionValue(args, ref i, "--authorization-ref");
                    break;
                case "--provider":
                    provider = ReadOptionValue(args, ref i, "--provider");
                    break;
                case "--model":
                    model = ReadOptionValue(args, ref i, "--model");
                    break;
                case "--env-file":
                    envFile = ReadOptionValue(args, ref i, "--env-file");
                    break;
                case "--timeout-seconds":
                    if (!double.TryParse(ReadOptionValue(args, ref i, "--timeout-seconds"), NumberStyles.Float, CultureInfo.InvariantCulture, out var ts))
                    {
                        Console.Error.WriteLine("Invalid numeric value for --timeout-seconds.");
                        return 2;
                    }

                    timeoutSec = ts;
                    break;
                case "--max-retries":
                    if (!int.TryParse(ReadOptionValue(args, ref i, "--max-retries"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mr))
                    {
                        Console.Error.WriteLine("Invalid integer value for --max-retries.");
                        return 2;
                    }

                    maxRetries = mr;
                    break;
                case "--max-requests":
                    if (!int.TryParse(ReadOptionValue(args, ref i, "--max-requests"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mreq))
                    {
                        Console.Error.WriteLine("Invalid integer value for --max-requests.");
                        return 2;
                    }

                    maxRequests = mreq;
                    break;
                case "--max-cost-usd":
                    if (!decimal.TryParse(ReadOptionValue(args, ref i, "--max-cost-usd"), NumberStyles.Number, CultureInfo.InvariantCulture, out var mcost))
                    {
                        Console.Error.WriteLine("Invalid decimal value for --max-cost-usd.");
                        return 2;
                    }

                    maxCostUsd = mcost;
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                case "--proposals-dir":
                    proposalsDir = ReadOptionValue(args, ref i, "--proposals-dir");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for run-online-baseline: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath))
        {
            Console.Error.WriteLine("run-online-baseline requires --manifest <path> and --catalog <path>.");
            return 2;
        }

        if (regionIds.Count > 0 && !args.Contains("--split", StringComparer.Ordinal))
        {
            targetSplit = null;
        }

        using var cts = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };
        Console.CancelKeyPress += handler;
        try
        {
            var req = new OnlineBaselineRunRequest(
                manifestPath,
                catalogPath,
                repoRoot ?? Directory.GetCurrentDirectory(),
                targetSplit,
                regionIds.ToImmutable(),
                eligibleOnly,
                authorize,
                authRef,
                provider,
                model,
                envFile,
                timeoutSec,
                maxRetries,
                maxRequests,
                maxCostUsd,
                outMd,
                outJson,
                proposalsDir);

            return OnlineBaselineRunner.RunAsync(req, cts.Token).GetAwaiter().GetResult();
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }
    }

    private static int RunEvaluateProposals(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? proposalsDir = null;
        string? repoRoot = null;
        CorpusSplit? targetSplit = null;
        string? outMd = null;
        string? outJson = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--proposals-dir":
                    proposalsDir = ReadOptionValue(args, ref i, "--proposals-dir");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    targetSplit = parsedSplit;
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for evaluate-proposals: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath) || string.IsNullOrWhiteSpace(proposalsDir))
        {
            Console.Error.WriteLine("evaluate-proposals requires --manifest <path> --catalog <path> --proposals-dir <path>.");
            return 2;
        }

        return OnlineBaselineRunner.EvaluateSavedProposals(
            manifestPath,
            catalogPath,
            proposalsDir,
            repoRoot ?? Directory.GetCurrentDirectory(),
            targetSplit,
            outMd,
            outJson);
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  audit --manifest <path> [--repo-root <path>] [--verify-files] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  check-online-eligibility --manifest <path> [--split <Dev|Validation|Test|FrozenFinalS14|Quarantined>]");
        Console.Error.WriteLine("  hash-file --path <file>");
        Console.Error.WriteLine("  generate-synthetic-passages --repo-root <path> --drafts-dir <path>");
        Console.Error.WriteLine("  render-overlays --manifest <path> --out-dir <path> [--repo-root <path>] [--drafts-dir <path>]");
        Console.Error.WriteLine("  validate-ground-truth --manifest <path> --catalog <path> [--repo-root <path>] [--verify-ink] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  run-online-baseline --manifest <path> --catalog <path> [--repo-root <path>] [--split <Validation|Dev|Quarantined>] [--region-id <id>...] [--eligible-only] [--authorize-online-transfer] [--authorization-ref <ref>] [--provider <gemini|openai-compatible>] [--model <id>] [--env-file <path>] [--timeout-seconds <n>] [--max-retries <n>] [--max-requests <n>] [--max-cost-usd <n>] [--proposals-dir <dir>] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  evaluate-proposals --manifest <path> --catalog <path> --proposals-dir <dir> [--repo-root <path>] [--split <split>] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  run-specialized-experiment --manifest <path> --catalog <path> [--repo-root <path>] [--split <Validation|Dev>] [--baseline-json <path>...] [--private-manifest <path>] [--probe-private-pdf <path>] [--proposals-dir <dir>] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  compare-providers --manifest <path> --catalog <path> [--repo-root <path>] [--split <Validation|Dev>] [--online-full-json <path>] [--online-single-json <path>] [--online-proposals-dir <dir>] [--specialized-json <path>] [--specialized-proposals-dir <dir>] [--correction-log <path>] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  prepare-utility-study --manifest <path> --catalog <path> --out-dir <dir> [--repo-root <path>] [--split <Validation|Dev>] [--target-saved-percent <n>]");
        Console.Error.WriteLine("  run-utility-trial --session <path> --catalog <path> [--repo-root <path>] [--pair-id <id>] [--condition <ManualEntry|ImportAndCorrect>] [--participant <id>] [--notes <text>]");
        Console.Error.WriteLine("  record-utility-trial --session <path> --catalog <path> --pair-id <id> --condition <ManualEntry|ImportAndCorrect> --seconds <n> [--psbook <path>] [--repo-root <path>] [--participant <id>] [--notes <text>]");
        Console.Error.WriteLine("  evaluate-utility-study --session <path> [--harness-check <path>] [--catalog <path>] [--repo-root <path>] [--author-decision <status>] [--approved-scope <text>] [--decision-rationale <text>] [--decided-by <name>] [--out-md <path>] [--out-json <path>] [--out-correction-log <path>] [--require-gate-pass]");
    }

    private static int RunSpecializedExperiment(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        var targetSplit = CorpusSplit.Validation;
        var baselinePaths = ImmutableArray.CreateBuilder<string>();
        string? privateManifestPath = null;
        string? probePrivatePdfPath = null;
        string? outMd = null;
        string? outJson = null;
        string? proposalsDir = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    targetSplit = parsedSplit;
                    break;
                case "--baseline-json":
                    baselinePaths.Add(ReadOptionValue(args, ref i, "--baseline-json"));
                    break;
                case "--private-manifest":
                    privateManifestPath = ReadOptionValue(args, ref i, "--private-manifest");
                    break;
                case "--probe-private-pdf":
                    probePrivatePdfPath = ReadOptionValue(args, ref i, "--probe-private-pdf");
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                case "--proposals-dir":
                    proposalsDir = ReadOptionValue(args, ref i, "--proposals-dir");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for run-specialized-experiment: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath))
        {
            Console.Error.WriteLine("run-specialized-experiment requires --manifest <path> and --catalog <path>.");
            return 2;
        }

        using var cts = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };
        Console.CancelKeyPress += handler;
        try
        {
            var req = new SpecializedExperimentRequest(
                manifestPath,
                catalogPath,
                repoRoot ?? Directory.GetCurrentDirectory(),
                targetSplit,
                baselinePaths.ToImmutable(),
                privateManifestPath,
                probePrivatePdfPath,
                outMd,
                outJson,
                proposalsDir);

            return SpecializedExperimentRunner.RunAsync(req, cts.Token).GetAwaiter().GetResult();
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }
    }

    private static int RunCompareProviders(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        var targetSplit = CorpusSplit.Validation;
        string? onlineFullJson = null;
        string? onlineSingleJson = null;
        string? onlineProposalsDir = null;
        string? specializedJson = null;
        string? specializedProposalsDir = null;
        string? correctionLogPath = null;
        string? outMd = null;
        string? outJson = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    targetSplit = parsedSplit;
                    break;
                case "--online-full-json":
                    onlineFullJson = ReadOptionValue(args, ref i, "--online-full-json");
                    break;
                case "--online-single-json":
                    onlineSingleJson = ReadOptionValue(args, ref i, "--online-single-json");
                    break;
                case "--online-proposals-dir":
                    onlineProposalsDir = ReadOptionValue(args, ref i, "--online-proposals-dir");
                    break;
                case "--specialized-json":
                    specializedJson = ReadOptionValue(args, ref i, "--specialized-json");
                    break;
                case "--specialized-proposals-dir":
                    specializedProposalsDir = ReadOptionValue(args, ref i, "--specialized-proposals-dir");
                    break;
                case "--correction-log":
                    correctionLogPath = ReadOptionValue(args, ref i, "--correction-log");
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for compare-providers: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath))
        {
            Console.Error.WriteLine("compare-providers requires --manifest <path> and --catalog <path>.");
            return 2;
        }

        var req = new ProviderComparisonRequest(
            manifestPath,
            catalogPath,
            repoRoot ?? Directory.GetCurrentDirectory(),
            targetSplit,
            onlineFullJson,
            onlineSingleJson,
            onlineProposalsDir,
            specializedJson,
            specializedProposalsDir,
            correctionLogPath,
            outMd,
            outJson);

        return ProviderComparisonRunner.Run(req);
    }

    private static int RunPrepareUtilityStudy(string[] args)
    {
        string? manifestPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        var targetSplit = CorpusSplit.Validation;
        string? outDir = null;
        var targetPercent = RecognitionUtilityEvaluator.DefaultTargetMedianSavedTimePercent;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--manifest":
                    manifestPath = ReadOptionValue(args, ref i, "--manifest");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--split":
                    var rawSplit = ReadOptionValue(args, ref i, "--split");
                    if (!Enum.TryParse<CorpusSplit>(rawSplit, ignoreCase: true, out var parsedSplit) || !Enum.IsDefined(parsedSplit))
                    {
                        Console.Error.WriteLine($"Invalid split value: '{rawSplit}'.");
                        return 2;
                    }

                    targetSplit = parsedSplit;
                    break;
                case "--out-dir":
                    outDir = ReadOptionValue(args, ref i, "--out-dir");
                    break;
                case "--target-saved-percent":
                    if (!double.TryParse(ReadOptionValue(args, ref i, "--target-saved-percent"), NumberStyles.Float, CultureInfo.InvariantCulture, out targetPercent))
                    {
                        Console.Error.WriteLine("Invalid numeric value for --target-saved-percent.");
                        return 2;
                    }

                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for prepare-utility-study: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(catalogPath) || string.IsNullOrWhiteSpace(outDir))
        {
            Console.Error.WriteLine("prepare-utility-study requires --manifest <path> --catalog <path> --out-dir <dir>.");
            return 2;
        }

        return UtilityStudyRunner.Prepare(new PrepareUtilityStudyRequest(
            manifestPath,
            catalogPath,
            repoRoot ?? Directory.GetCurrentDirectory(),
            targetSplit,
            outDir,
            targetPercent));
    }

    private static int RunUtilityTrial(string[] args)
    {
        string? sessionPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        string? pairId = null;
        UtilityConditionKind? condition = null;
        string? participant = null;
        string? notes = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--session":
                    sessionPath = ReadOptionValue(args, ref i, "--session");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--pair-id":
                    pairId = ReadOptionValue(args, ref i, "--pair-id");
                    break;
                case "--condition":
                    var rawCond = ReadOptionValue(args, ref i, "--condition");
                    if (!Enum.TryParse<UtilityConditionKind>(rawCond, ignoreCase: true, out var parsedCond) || !Enum.IsDefined(parsedCond))
                    {
                        Console.Error.WriteLine($"Invalid condition value: '{rawCond}'.");
                        return 2;
                    }

                    condition = parsedCond;
                    break;
                case "--participant":
                    participant = ReadOptionValue(args, ref i, "--participant");
                    break;
                case "--notes":
                    notes = ReadOptionValue(args, ref i, "--notes");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for run-utility-trial: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(sessionPath) || string.IsNullOrWhiteSpace(catalogPath))
        {
            Console.Error.WriteLine("run-utility-trial requires --session <path> and --catalog <path>.");
            return 2;
        }

        return UtilityStudyRunner.RunInteractiveTrial(new RunUtilityTrialRequest(
            sessionPath,
            catalogPath,
            repoRoot ?? Directory.GetCurrentDirectory(),
            pairId,
            condition,
            participant,
            notes));
    }

    private static int RunRecordUtilityTrial(string[] args)
    {
        string? sessionPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        string? pairId = null;
        UtilityConditionKind? condition = null;
        double? seconds = null;
        string? psbookPath = null;
        string? participant = null;
        string? notes = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--session":
                    sessionPath = ReadOptionValue(args, ref i, "--session");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--pair-id":
                    pairId = ReadOptionValue(args, ref i, "--pair-id");
                    break;
                case "--condition":
                    var rawCond = ReadOptionValue(args, ref i, "--condition");
                    if (!Enum.TryParse<UtilityConditionKind>(rawCond, ignoreCase: true, out var parsedCond) || !Enum.IsDefined(parsedCond))
                    {
                        Console.Error.WriteLine($"Invalid condition value: '{rawCond}'.");
                        return 2;
                    }

                    condition = parsedCond;
                    break;
                case "--seconds":
                    if (!double.TryParse(ReadOptionValue(args, ref i, "--seconds"), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedSec))
                    {
                        Console.Error.WriteLine("Invalid numeric value for --seconds.");
                        return 2;
                    }

                    seconds = parsedSec;
                    break;
                case "--psbook":
                    psbookPath = ReadOptionValue(args, ref i, "--psbook");
                    break;
                case "--participant":
                    participant = ReadOptionValue(args, ref i, "--participant");
                    break;
                case "--notes":
                    notes = ReadOptionValue(args, ref i, "--notes");
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for record-utility-trial: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(sessionPath) || string.IsNullOrWhiteSpace(catalogPath) || string.IsNullOrWhiteSpace(pairId) || !condition.HasValue || !seconds.HasValue)
        {
            Console.Error.WriteLine("record-utility-trial requires --session, --catalog, --pair-id, --condition, and --seconds.");
            return 2;
        }

        return UtilityStudyRunner.RecordTrial(new RecordUtilityTrialRequest(
            sessionPath,
            catalogPath,
            repoRoot ?? Directory.GetCurrentDirectory(),
            pairId,
            condition.Value,
            seconds.Value,
            psbookPath,
            participant,
            notes));
    }

    private static int RunEvaluateUtilityStudy(string[] args)
    {
        string? sessionPath = null;
        string? harnessCheckPath = null;
        string? catalogPath = null;
        string? repoRoot = null;
        AuthorScopeApprovalStatus? authorDecision = null;
        string? approvedScope = null;
        string? decisionRationale = null;
        string? decidedBy = null;
        string? outMd = null;
        string? outJson = null;
        string? outCorrectionLog = null;
        var requireGatePass = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--session":
                    sessionPath = ReadOptionValue(args, ref i, "--session");
                    break;
                case "--harness-check":
                    harnessCheckPath = ReadOptionValue(args, ref i, "--harness-check");
                    break;
                case "--catalog":
                    catalogPath = ReadOptionValue(args, ref i, "--catalog");
                    break;
                case "--repo-root":
                    repoRoot = ReadOptionValue(args, ref i, "--repo-root");
                    break;
                case "--author-decision":
                    var rawDecision = ReadOptionValue(args, ref i, "--author-decision");
                    if (!Enum.TryParse<AuthorScopeApprovalStatus>(rawDecision, ignoreCase: true, out var parsedDecision) || !Enum.IsDefined(parsedDecision))
                    {
                        Console.Error.WriteLine($"Invalid author-decision value: '{rawDecision}'.");
                        return 2;
                    }

                    authorDecision = parsedDecision;
                    break;
                case "--approved-scope":
                    approvedScope = ReadOptionValue(args, ref i, "--approved-scope");
                    break;
                case "--decision-rationale":
                    decisionRationale = ReadOptionValue(args, ref i, "--decision-rationale");
                    break;
                case "--decided-by":
                    decidedBy = ReadOptionValue(args, ref i, "--decided-by");
                    break;
                case "--out-md":
                    outMd = ReadOptionValue(args, ref i, "--out-md");
                    break;
                case "--out-json":
                    outJson = ReadOptionValue(args, ref i, "--out-json");
                    break;
                case "--out-correction-log":
                    outCorrectionLog = ReadOptionValue(args, ref i, "--out-correction-log");
                    break;
                case "--require-gate-pass":
                    requireGatePass = true;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option for evaluate-utility-study: '{args[i]}'.");
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(sessionPath))
        {
            Console.Error.WriteLine("evaluate-utility-study requires --session <path>.");
            return 2;
        }

        return UtilityStudyRunner.Evaluate(new EvaluateUtilityStudyRequest(
            sessionPath,
            harnessCheckPath,
            catalogPath,
            repoRoot ?? Directory.GetCurrentDirectory(),
            authorDecision,
            approvedScope,
            decisionRationale,
            decidedBy,
            outMd,
            outJson,
            outCorrectionLog,
            requireGatePass));
    }
}
