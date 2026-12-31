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

    private static void PrintUsage()
    {
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  audit --manifest <path> [--repo-root <path>] [--verify-files] [--out-md <path>] [--out-json <path>]");
        Console.Error.WriteLine("  check-online-eligibility --manifest <path> [--split <Dev|Validation|Test|FrozenFinalS14|Quarantined>]");
        Console.Error.WriteLine("  hash-file --path <file>");
        Console.Error.WriteLine("  generate-synthetic-passages --repo-root <path> --drafts-dir <path>");
        Console.Error.WriteLine("  render-overlays --manifest <path> --out-dir <path> [--repo-root <path>] [--drafts-dir <path>]");
        Console.Error.WriteLine("  validate-ground-truth --manifest <path> --catalog <path> [--repo-root <path>] [--verify-ink] [--out-md <path>] [--out-json <path>]");
    }
}
