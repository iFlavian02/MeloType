using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionCorpusAuditor
{
    public static Result<CorpusAuditReport, ImmutableArray<Diagnostic>> ParseAndAudit(
        string manifestJson,
        string? workspaceRootDirectory = null,
        bool verifyMaterializedFiles = false)
    {
        var parsed = RecognitionCorpusJsonCodec.DeserializeManifest(manifestJson);
        if (parsed.IsFailure)
        {
            return Result.FailMulti<CorpusAuditReport>(parsed.Error);
        }

        return Result.OkMulti(Audit(parsed.Value, workspaceRootDirectory, verifyMaterializedFiles));
    }

    public static CorpusAuditReport Audit(
        RecognitionCorpusManifest manifest,
        string? workspaceRootDirectory = null,
        bool verifyMaterializedFiles = false)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        ValidateManifestHeader(manifest, diagnostics);

        var sourceById = new Dictionary<string, CorpusSourceRecord>(StringComparer.Ordinal);
        foreach (var source in manifest.Sources)
        {
            ValidateSource(source, manifest.Protocol, diagnostics);
            if (!string.IsNullOrWhiteSpace(source.SourceId) && !sourceById.TryAdd(source.SourceId, source))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusDuplicateSourceId,
                    $"Duplicate corpus sourceId '{source.SourceId}'.",
                    source.SourceId));
            }
        }

        var regionById = new Dictionary<string, CorpusRegionRecord>(StringComparer.Ordinal);
        foreach (var region in manifest.Regions)
        {
            ValidateRegion(region, diagnostics);
            if (!string.IsNullOrWhiteSpace(region.RegionId) && !regionById.TryAdd(region.RegionId, region))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusDuplicateRegionId,
                    $"Duplicate corpus regionId '{region.RegionId}'.",
                    region.RegionId));
            }
        }

        // Source/region cross-reference, split isolation, origin, ADR-004 eligibility, contamination
        var sourceSplits = new Dictionary<string, HashSet<CorpusSplit>>(StringComparer.Ordinal);
        var docHashSplits = new Dictionary<string, HashSet<CorpusSplit>>(StringComparer.Ordinal);
        var sourcePageSplits = new Dictionary<(string SourceId, int PageIndex), HashSet<CorpusSplit>>();
        var docHashPageSplits = new Dictionary<(string DocSha, int PageIndex), HashSet<CorpusSplit>>();
        var contentHashRegions = new Dictionary<string, List<CorpusRegionRecord>>(StringComparer.Ordinal);
        var dupGroupSplits = new Dictionary<string, HashSet<CorpusSplit>>(StringComparer.Ordinal);
        var pHashSplits = new Dictionary<string, HashSet<CorpusSplit>>(StringComparer.Ordinal);

        foreach (var source in manifest.Sources)
        {
            if (source.IsReservedForS14FrozenFinal && source.Split != CorpusSplit.FrozenFinalS14)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusFrozenSplitContaminated,
                    $"Source '{source.SourceId}' is marked reserved for S14.3 frozen final evaluation but assigned to split '{source.Split}'.",
                    source.SourceId));
            }

            if (source.Split == CorpusSplit.FrozenFinalS14 &&
                manifest.Protocol.DisallowSyntheticInFrozenFinal &&
                source.IsSynthetic)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusFrozenSplitContaminated,
                    $"Synthetic source '{source.SourceId}' is not permitted in FrozenFinalS14 split.",
                    source.SourceId));
            }

            if (!string.IsNullOrWhiteSpace(source.SourceDocumentSha256))
            {
                var docHash = source.SourceDocumentSha256.ToLowerInvariant();
                AddToSet(docHashSplits, docHash, source.Split);
            }
        }

        foreach (var region in manifest.Regions)
        {
            AddToSet(sourceSplits, region.SourceId, region.Split);
            if (!sourceById.TryGetValue(region.SourceId, out var source))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusUnknownSourceRef,
                    $"Region '{region.RegionId}' references unknown sourceId '{region.SourceId}'.",
                    region.RegionId));
                continue;
            }

            if (region.Split != source.Split)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusRegionSplitMismatch,
                    $"Region '{region.RegionId}' split '{region.Split}' does not match parent source '{source.SourceId}' split '{source.Split}'.",
                    region.RegionId));
            }

            if (manifest.Protocol.RequirePageIsolation)
            {
                AddToSet(sourcePageSplits, (region.SourceId, region.PageIndex), region.Split);
                if (!string.IsNullOrWhiteSpace(source.SourceDocumentSha256))
                {
                    AddToSet(docHashPageSplits, (source.SourceDocumentSha256.ToLowerInvariant(), region.PageIndex), region.Split);
                }
            }

            if (region.OriginKind != source.OriginKind)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusOriginMismatch,
                    $"Region '{region.RegionId}' originKind '{region.OriginKind}' does not match source '{source.SourceId}' originKind '{source.OriginKind}'.",
                    region.RegionId));
            }

            // ADR-004 eligibility checks
            if (region.OnlineEligibility.GetPermissivenessRank() > source.DefaultOnlineEligibility.GetPermissivenessRank())
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusEligibilityEscalation,
                    $"Region '{region.RegionId}' onlineEligibility '{region.OnlineEligibility}' exceeds parent source '{source.SourceId}' default '{source.DefaultOnlineEligibility}'.",
                    region.RegionId));
            }

            ValidateEligibilityOriginPair(
                region.OnlineEligibility,
                region.OriginKind,
                region.RegionId,
                diagnostics);

            if (region.OnlineEligibility == OnlineTransferEligibility.EligiblePublishedExplicit &&
                manifest.Protocol.RequireTransferAuthorizationForPublishedOnline &&
                !HasPublishedTransferAuthorization(source))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingTransferAuthorization,
                    $"Region '{region.RegionId}' is marked EligiblePublishedExplicit but source '{source.SourceId}' lacks licenseOrPermission or transferAuthorizationRef.",
                    region.RegionId));
            }

            if (region.ExposedToOnlineProvider && !region.OnlineEligibility.IsOnlineTransferPermitted())
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusUnauthorizedOnlineExposure,
                    $"Region '{region.RegionId}' is marked exposedToOnlineProvider while onlineEligibility is '{region.OnlineEligibility}' (ADR-004 violation).",
                    region.RegionId));
            }

            // Blind Test & S14.3 FrozenFinal contamination checks
            if (region.Split == CorpusSplit.FrozenFinalS14)
            {
                if (manifest.Protocol.DisallowSyntheticInFrozenFinal && region.IsSynthetic)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusFrozenSplitContaminated,
                        $"Synthetic region '{region.RegionId}' is not permitted in FrozenFinalS14 split.",
                        region.RegionId));
                }

                if (region.UsedInTuningOrProbe)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusFrozenSplitContaminated,
                        $"Region '{region.RegionId}' in FrozenFinalS14 has been marked usedInTuningOrProbe.",
                        region.RegionId));
                }

                if (region.ExposedToOnlineProvider)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusFrozenSplitContaminated,
                        $"Region '{region.RegionId}' in FrozenFinalS14 has been marked exposedToOnlineProvider.",
                        region.RegionId));
                }
            }
            else if (region.Split == CorpusSplit.Test)
            {
                if (region.UsedInTuningOrProbe)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusBlindSplitContaminated,
                        $"Region '{region.RegionId}' in blind Test split has been marked usedInTuningOrProbe.",
                        region.RegionId));
                }

                if (region.IsSynthetic)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.CorpusSyntheticInTestSplit,
                        $"Region '{region.RegionId}' in Test split is synthetic; synthetic regions cannot replace real blind test evidence.",
                        region.RegionId));
                }
            }

            // Duplicate tracking
            if (IsValidSha256(region.ContentSha256))
            {
                var hashKey = region.ContentSha256.ToLowerInvariant();
                if (!contentHashRegions.TryGetValue(hashKey, out var list))
                {
                    list = [];
                    contentHashRegions[hashKey] = list;
                }

                list.Add(region);
            }

            if (!string.IsNullOrWhiteSpace(region.DuplicateGroupId))
            {
                AddToSet(dupGroupSplits, region.DuplicateGroupId, region.Split);
            }

            if (!string.IsNullOrWhiteSpace(region.PerceptualHash))
            {
                AddToSet(pHashSplits, region.PerceptualHash.ToLowerInvariant(), region.Split);
            }

            ValidateDuplicateReference(region, regionById, diagnostics);
        }

        // Source-level split leaks
        if (manifest.Protocol.RequireSourceIsolation)
        {
            foreach (var (sourceId, splits) in sourceSplits)
            {
                if (splits.Count > 1)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusSourceSplitLeak,
                        $"Source '{sourceId}' appears across multiple splits: {FormatSplits(splits)}.",
                        sourceId));
                }
            }

            foreach (var (docHash, splits) in docHashSplits)
            {
                if (splits.Count > 1)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusSourceSplitLeak,
                        $"Source document hash '{docHash}' is shared across multiple splits: {FormatSplits(splits)}.",
                        docHash));
                }
            }
        }

        // Page-level split leaks
        if (manifest.Protocol.RequirePageIsolation)
        {
            foreach (var (key, splits) in sourcePageSplits)
            {
                if (splits.Count > 1)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusPageSplitLeak,
                        $"Page {key.PageIndex.ToString(CultureInfo.InvariantCulture)} of source '{key.SourceId}' appears across multiple splits: {FormatSplits(splits)}.",
                        key.SourceId));
                }
            }

            foreach (var (key, splits) in docHashPageSplits)
            {
                if (splits.Count > 1)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusPageSplitLeak,
                        $"Page {key.PageIndex.ToString(CultureInfo.InvariantCulture)} of document hash '{key.DocSha}' appears across multiple splits: {FormatSplits(splits)}.",
                        key.DocSha));
                }
            }
        }

        // Duplicate & near-duplicate cross-split leaks and unlabeled same-split duplicates
        foreach (var (hashKey, group) in contentHashRegions)
        {
            if (group.Count <= 1)
            {
                continue;
            }

            var splits = group.Select(static r => r.Split).Distinct().ToList();
            if (splits.Count > 1)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusDuplicateAcrossSplits,
                    $"Exact duplicate content hash '{hashKey}' appears across multiple splits: {FormatSplits(splits)}.",
                    group[0].RegionId));
            }
            else
            {
                var exactLabeledCount = group.Count(static r =>
                    r.DuplicateStatus == CorpusDuplicateStatus.ExactDuplicate &&
                    !string.IsNullOrWhiteSpace(r.DuplicateOfRegionId));
                var allHaveGroupId = group.All(static r => !string.IsNullOrWhiteSpace(r.DuplicateGroupId));
                if (exactLabeledCount < group.Count - 1 || !allHaveGroupId)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusUnlabeledDuplicate,
                        $"Regions sharing content hash '{hashKey}' in split '{splits[0]}' must be labeled with ExactDuplicate, duplicateOfRegionId, and a shared duplicateGroupId.",
                        group[0].RegionId));
                }
            }
        }

        foreach (var (groupId, splits) in dupGroupSplits)
        {
            if (splits.Count > 1)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusDuplicateAcrossSplits,
                    $"Duplicate group '{groupId}' spans multiple splits: {FormatSplits(splits)}.",
                    groupId));
            }
        }

        foreach (var (pHash, splits) in pHashSplits)
        {
            if (splits.Count > 1)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusNearDuplicateAcrossSplits,
                    $"Near-duplicate perceptual hash '{pHash}' appears across multiple splits: {FormatSplits(splits)}.",
                    pHash));
            }
        }

        // Unseen-font isolation
        var devFonts = new HashSet<string>(
            manifest.Sources
                .Where(static s => s.Split == CorpusSplit.Dev)
                .Select(static s => NormalizeFontName(s.MusicFontFamily)),
            StringComparer.Ordinal);

        foreach (var source in manifest.Sources)
        {
            if (!source.UnseenFontHoldout)
            {
                continue;
            }

            if (source.Split == CorpusSplit.Dev)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusUnseenFontLeak,
                    $"Source '{source.SourceId}' is marked unseenFontHoldout but assigned to Dev split.",
                    source.SourceId));
                continue;
            }

            var fontKey = NormalizeFontName(source.MusicFontFamily);
            if (devFonts.Contains(fontKey))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusUnseenFontLeak,
                    $"Unseen-font holdout source '{source.SourceId}' uses music font '{source.MusicFontFamily}' which also appears in Dev.",
                    source.SourceId));
            }
        }

        // Optional disk verification
        if (verifyMaterializedFiles)
        {
            VerifyAssetsOnDisk(manifest.Regions, workspaceRootDirectory, diagnostics);
        }

        // Compute summary and limitation warnings
        var summary = BuildSummary(manifest, devFonts, diagnostics);
        var errorCount = diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error);

        return new CorpusAuditReport(
            manifest.CorpusId,
            manifest.CorpusVersion,
            manifest.SchemaVersion,
            errorCount == 0,
            summary,
            diagnostics.ToImmutable());
    }

    public static ImmutableArray<CorpusRegionRecord> FilterOnlineEligibleRegions(
        RecognitionCorpusManifest manifest,
        CorpusSplit? split = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var sourceById = new Dictionary<string, CorpusSourceRecord>(StringComparer.Ordinal);
        foreach (var source in manifest.Sources)
        {
            sourceById.TryAdd(source.SourceId, source);
        }

        var eligible = ImmutableArray.CreateBuilder<CorpusRegionRecord>();
        foreach (var region in manifest.Regions)
        {
            if (split is not null && region.Split != split.Value)
            {
                continue;
            }

            if (!region.OnlineEligibility.IsOnlineTransferPermitted())
            {
                continue;
            }

            if (!sourceById.TryGetValue(region.SourceId, out var source))
            {
                continue;
            }

            if (!source.DefaultOnlineEligibility.IsOnlineTransferPermitted())
            {
                continue;
            }

            if (region.OnlineEligibility.GetPermissivenessRank() > source.DefaultOnlineEligibility.GetPermissivenessRank())
            {
                continue;
            }

            if (region.OnlineEligibility == OnlineTransferEligibility.EligiblePublishedExplicit &&
                !HasPublishedTransferAuthorization(source))
            {
                continue;
            }

            if (region.OnlineEligibility == OnlineTransferEligibility.EligibleSynthetic &&
                (!region.IsSynthetic || !source.IsSynthetic))
            {
                continue;
            }

            eligible.Add(region);
        }

        return eligible.ToImmutable();
    }

    public static string FormatMarkdownReport(CorpusAuditReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var s = report.Summary;
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"# Recognition Corpus Audit — `{report.CorpusId}` v{report.CorpusVersion}");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Schema version:** `{report.SchemaVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Status:** {(report.Passed ? "PASS" : "FAIL")} ({s.ErrorCount} errors, {s.WarningCount} warnings)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Sources:** {s.TotalSources} total ({s.MaterializedSources} materialized, {s.ReservedSources} reserved)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Regions:** {s.TotalRegions} total ({s.NonQuarantinedRegions} non-quarantined: {s.RealNonQuarantinedRegions} real, {s.SyntheticNonQuarantinedRegions} synthetic)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Target range:** {s.TargetMinRegions}–{s.TargetMaxRegions} regions");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **ADR-004 eligibility:** {s.OnlineEligibleRegions} online-eligible, {s.LocalOnlyRegions} local-only");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Duplicates:** {s.ExactDuplicateRegions} exact, {s.NearDuplicateRegions} near");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **S14.3 reserved sources:** {s.ReservedS14Sources}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Unseen-font holdout sources:** {s.UnseenFontHoldoutSources} (distinct materialized music fonts: {s.DistinctMaterializedMusicFonts})");
        sb.AppendLine();

        AppendBreakdownTable(sb, "By Split", s.BySplit);
        AppendBreakdownTable(sb, "By Modality", s.ByModality);
        AppendBreakdownTable(sb, "By Language", s.ByLanguage);
        AppendBreakdownTable(sb, "By Category", s.ByCategory);

        sb.AppendLine("## By Music Font");
        sb.AppendLine();
        sb.AppendLine("| Music Font | Splits | Sources | Regions | In Dev | Unseen Holdout |");
        sb.AppendLine("| --- | --- | ---: | ---: | --- | --- |");
        foreach (var font in s.ByMusicFont)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{font.MusicFontFamily}` | {FormatSplits(font.Splits)} | {font.SourceCount} | {font.RegionCount} | {(font.AppearsInDev ? "yes" : "no")} | {(font.MarkedUnseenHoldout ? "yes" : "no")} |");
        }

        sb.AppendLine();

        if (s.Limitations.Length > 0)
        {
            sb.AppendLine("## Explicit Limitations");
            sb.AppendLine();
            foreach (var limitation in s.Limitations)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- {limitation}");
            }

            sb.AppendLine();
        }

        sb.AppendLine("## Diagnostics");
        sb.AppendLine();
        if (report.Diagnostics.Length == 0)
        {
            sb.AppendLine("No errors or warnings.");
        }
        else
        {
            sb.AppendLine("| Severity | Code | Source | Message |");
            sb.AppendLine("| --- | --- | --- | --- |");
            foreach (var d in report.Diagnostics)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"| {d.Severity} | `{d.Code}` | `{d.SourceId ?? "-"}` | {d.Message} |");
            }
        }

        return sb.ToString();
    }

    private static void AppendBreakdownTable(StringBuilder sb, string heading, ImmutableArray<CorpusCountBreakdown> rows)
    {
        sb.AppendLine(CultureInfo.InvariantCulture, $"## {heading}");
        sb.AppendLine();
        sb.AppendLine("| Key | Sources | Regions | Real | Synthetic | Online Eligible | Local Only |");
        sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var row in rows)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{row.Key}` | {row.SourceCount} | {row.RegionCount} | {row.RealRegionCount} | {row.SyntheticRegionCount} | {row.OnlineEligibleRegionCount} | {row.LocalOnlyRegionCount} |");
        }

        sb.AppendLine();
    }

    private static CorpusAuditSummary BuildSummary(
        RecognitionCorpusManifest manifest,
        HashSet<string> devFonts,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var materializedSources = manifest.Sources.Count(static s => s.IntakeStatus == CorpusSourceIntakeStatus.Materialized);
        var reservedSources = manifest.Sources.Length - materializedSources;
        var nonQuarantined = manifest.Regions.Where(static r => r.Split != CorpusSplit.Quarantined).ToList();
        var realNonQuarantined = nonQuarantined.Count(static r => !r.IsSynthetic);
        var synthNonQuarantined = nonQuarantined.Count(static r => r.IsSynthetic);
        var onlineEligible = manifest.Regions.Count(static r => r.OnlineEligibility.IsOnlineTransferPermitted());
        var localOnly = manifest.Regions.Length - onlineEligible;
        var exactDuplicates = manifest.Regions.Count(static r => r.DuplicateStatus == CorpusDuplicateStatus.ExactDuplicate);
        var nearDuplicates = manifest.Regions.Count(static r => r.DuplicateStatus == CorpusDuplicateStatus.NearDuplicate);
        var reservedS14Sources = manifest.Sources.Count(static s => s.IsReservedForS14FrozenFinal && s.Split == CorpusSplit.FrozenFinalS14);
        var unseenHoldoutSources = manifest.Sources.Count(static s => s.UnseenFontHoldout);
        var distinctMaterializedFonts = manifest.Sources
            .Where(static s => s.IntakeStatus == CorpusSourceIntakeStatus.Materialized)
            .Select(static s => NormalizeFontName(s.MusicFontFamily))
            .Distinct(StringComparer.Ordinal)
            .Count();

        var limitations = ImmutableArray.CreateBuilder<string>();

        if (nonQuarantined.Count < manifest.Protocol.TargetMinRegions)
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"Working corpus has {nonQuarantined.Count} non-quarantined regions, below the S11.1 target minimum of {manifest.Protocol.TargetMinRegions}–{manifest.Protocol.TargetMaxRegions}.");
            limitations.Add(message);
            diagnostics.Add(Diagnostic.Warning(DiagnosticCodes.CorpusBelowTargetSize, message, manifest.CorpusId));
        }

        if (realNonQuarantined == 0)
        {
            var message = "Working corpus currently has 0 materialized real score regions in non-quarantined splits; real author scores remain pending REM.1.";
            limitations.Add(message);
            diagnostics.Add(Diagnostic.Warning(DiagnosticCodes.CorpusMissingRealSources, message, manifest.CorpusId));
        }

        if (distinctMaterializedFonts < manifest.Protocol.MinSourcesForUnseenFontHoldout)
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"Only {distinctMaterializedFonts} distinct materialized music font family is present; at least {manifest.Protocol.MinSourcesForUnseenFontHoldout} are required to evaluate unseen-font generalization.");
            limitations.Add(message);
            diagnostics.Add(Diagnostic.Warning(DiagnosticCodes.CorpusInsufficientFontDiversity, message, manifest.CorpusId));
        }

        if (reservedS14Sources < manifest.Protocol.MinReservedSourcesForS14)
        {
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"Only {reservedS14Sources} sources are reserved in FrozenFinalS14; protocol expects at least {manifest.Protocol.MinReservedSourcesForS14} untouched sources for S14.3.");
            limitations.Add(message);
            diagnostics.Add(Diagnostic.Warning(DiagnosticCodes.CorpusNoS14ReservedSources, message, manifest.CorpusId));
        }

        var bySplit = Enum.GetValues<CorpusSplit>()
            .Select(split =>
            {
                var regions = manifest.Regions.Where(r => r.Split == split).ToList();
                var sourceCount = manifest.Sources.Count(s => s.Split == split);
                return CreateBreakdown(split.ToString(), sourceCount, regions);
            })
            .ToImmutableArray();

        var byModality = Enum.GetValues<CorpusModality>()
            .Select(modality =>
            {
                var regions = manifest.Regions.Where(r => r.Modality == modality).ToList();
                var sourceCount = regions.Select(static r => r.SourceId).Distinct(StringComparer.Ordinal).Count();
                return CreateBreakdown(modality.ToString(), sourceCount, regions);
            })
            .Where(static b => b.RegionCount > 0)
            .ToImmutableArray();

        var byLanguage = manifest.Regions
            .SelectMany(static r => r.Languages)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static l => l, StringComparer.OrdinalIgnoreCase)
            .Select(lang =>
            {
                var regions = manifest.Regions.Where(r => r.Languages.Any(l => string.Equals(l, lang, StringComparison.OrdinalIgnoreCase))).ToList();
                var sourceCount = regions.Select(static r => r.SourceId).Distinct(StringComparer.Ordinal).Count();
                return CreateBreakdown(lang, sourceCount, regions);
            })
            .ToImmutableArray();

        var byCategory = Enum.GetValues<CorpusNotationCategory>()
            .Select(cat =>
            {
                var regions = manifest.Regions.Where(r => r.Categories.Contains(cat)).ToList();
                var sourceCount = regions.Select(static r => r.SourceId).Distinct(StringComparer.Ordinal).Count();
                return CreateBreakdown(cat.ToString(), sourceCount, regions);
            })
            .Where(static b => b.RegionCount > 0)
            .ToImmutableArray();

        var byMusicFont = manifest.Sources
            .GroupBy(static s => NormalizeFontName(s.MusicFontFamily), StringComparer.Ordinal)
            .OrderBy(static g => g.Key, StringComparer.Ordinal)
            .Select(g =>
            {
                var sourceIds = g.Select(static s => s.SourceId).ToHashSet(StringComparer.Ordinal);
                var splits = g.Select(static s => s.Split).Distinct().OrderBy(static s => s).ToImmutableArray();
                var regionCount = manifest.Regions.Count(r => sourceIds.Contains(r.SourceId));
                var displayName = g.First().MusicFontFamily;
                return new CorpusFontSplitSummary(
                    displayName,
                    splits,
                    g.Count(),
                    regionCount,
                    devFonts.Contains(g.Key),
                    g.Any(static s => s.UnseenFontHoldout));
            })
            .ToImmutableArray();

        var errorCount = diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error);
        var warningCount = diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Warning);

        return new CorpusAuditSummary(
            manifest.Sources.Length,
            materializedSources,
            reservedSources,
            manifest.Regions.Length,
            nonQuarantined.Count,
            realNonQuarantined,
            synthNonQuarantined,
            onlineEligible,
            localOnly,
            exactDuplicates,
            nearDuplicates,
            reservedS14Sources,
            unseenHoldoutSources,
            distinctMaterializedFonts,
            manifest.Protocol.TargetMinRegions,
            manifest.Protocol.TargetMaxRegions,
            errorCount,
            warningCount,
            bySplit,
            byModality,
            byLanguage,
            byCategory,
            byMusicFont,
            limitations.ToImmutable());
    }

    private static CorpusCountBreakdown CreateBreakdown(string key, int sourceCount, List<CorpusRegionRecord> regions)
    {
        var realCount = regions.Count(static r => !r.IsSynthetic);
        var synthCount = regions.Count - realCount;
        var onlineCount = regions.Count(static r => r.OnlineEligibility.IsOnlineTransferPermitted());
        var localCount = regions.Count - onlineCount;
        return new CorpusCountBreakdown(key, sourceCount, regions.Count, realCount, synthCount, onlineCount, localCount);
    }

    private static void ValidateManifestHeader(RecognitionCorpusManifest manifest, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (ContractVersions.ClassifyRecognitionCorpusVersion(manifest.SchemaVersion) != SchemaVersionClassification.Supported)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Unsupported corpus schemaVersion '{manifest.SchemaVersion}'. Expected 1.0.x."));
        }

        if (string.IsNullOrWhiteSpace(manifest.CorpusId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Manifest corpusId cannot be empty."));
        }

        if (!SemanticVersion.TryParse(manifest.CorpusVersion, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Invalid corpusVersion '{manifest.CorpusVersion}'. Expected major.minor.patch."));
        }

        if (!SemanticVersion.TryParse(manifest.NotationCatalogVersion, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Invalid notationCatalogVersion '{manifest.NotationCatalogVersion}'. Expected major.minor.patch."));
        }

        if (manifest.Protocol is null || manifest.Protocol.TargetMinRegions <= 0 || manifest.Protocol.TargetMaxRegions < manifest.Protocol.TargetMinRegions)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                "Protocol targetMinRegions must be > 0 and targetMaxRegions must be >= targetMinRegions."));
        }
    }

    private static void ValidateSource(
        CorpusSourceRecord source,
        CorpusProtocolPolicy protocol,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(source.SourceId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Source sourceId cannot be empty."));
        }

        if (string.IsNullOrWhiteSpace(source.MusicFontFamily) || string.IsNullOrWhiteSpace(source.TextFontFamily))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Source '{source.SourceId}' must specify non-empty musicFontFamily and textFontFamily.",
                source.SourceId));
        }

        if (source.Provenance is null ||
            string.IsNullOrWhiteSpace(source.Provenance.Owner) ||
            string.IsNullOrWhiteSpace(source.Provenance.ProvenanceSummary))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Source '{source.SourceId}' must include provenance owner and provenanceSummary.",
                source.SourceId));
        }

        if (!string.IsNullOrWhiteSpace(source.SourceDocumentSha256) && !IsValidSha256(source.SourceDocumentSha256))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Source '{source.SourceId}' has invalid sourceDocumentSha256 format.",
                source.SourceId));
        }

        if (source.IsSynthetic && string.IsNullOrWhiteSpace(source.SyntheticGeneratorId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusOriginMismatch,
                $"Synthetic source '{source.SourceId}' must specify syntheticGeneratorId.",
                source.SourceId));
        }

        ValidateEligibilityOriginPair(source.DefaultOnlineEligibility, source.OriginKind, source.SourceId, diagnostics);

        if (source.DefaultOnlineEligibility == OnlineTransferEligibility.EligiblePublishedExplicit &&
            protocol.RequireTransferAuthorizationForPublishedOnline &&
            !HasPublishedTransferAuthorization(source))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusMissingTransferAuthorization,
                $"Source '{source.SourceId}' is marked EligiblePublishedExplicit but lacks licenseOrPermission or transferAuthorizationRef.",
                source.SourceId));
        }
    }

    private static void ValidateRegion(CorpusRegionRecord region, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(region.RegionId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Region regionId cannot be empty."));
        }

        if (region.PageIndex < 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' pageIndex cannot be negative.",
                region.RegionId));
        }

        if (region.CropPixelWidth <= 0 || region.CropPixelHeight <= 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' crop pixel dimensions must be positive.",
                region.RegionId));
        }

        if (string.IsNullOrWhiteSpace(region.AssetRelativePath))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' assetRelativePath cannot be empty.",
                region.RegionId));
        }

        if (!IsValidSha256(region.ContentSha256))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' has invalid contentSha256 format (expected 64 lowercase hex chars).",
                region.RegionId));
        }

        if (region.Languages.IsDefaultOrEmpty || region.Languages.Any(static l => string.IsNullOrWhiteSpace(l)))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' must specify at least one non-empty language.",
                region.RegionId));
        }

        if (region.Categories.IsDefaultOrEmpty)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidManifest,
                $"Region '{region.RegionId}' must specify at least one notation category.",
                region.RegionId));
        }
    }

    private static void ValidateEligibilityOriginPair(
        OnlineTransferEligibility eligibility,
        CorpusOriginKind originKind,
        string sourceId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (eligibility == OnlineTransferEligibility.EligibleSynthetic &&
            originKind != CorpusOriginKind.SyntheticGenerated)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusEligibilityOriginMismatch,
                $"Entry '{sourceId}' cannot use EligibleSynthetic with originKind '{originKind}'.",
                sourceId));
        }

        if (eligibility == OnlineTransferEligibility.EligiblePublishedExplicit &&
            originKind == CorpusOriginKind.SyntheticGenerated)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusEligibilityOriginMismatch,
                $"Entry '{sourceId}' cannot use EligiblePublishedExplicit with synthetic originKind.",
                sourceId));
        }
    }

    private static void ValidateDuplicateReference(
        CorpusRegionRecord region,
        Dictionary<string, CorpusRegionRecord> regionById,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (region.DuplicateStatus == CorpusDuplicateStatus.Unique)
        {
            if (!string.IsNullOrWhiteSpace(region.DuplicateOfRegionId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusInvalidDuplicateRef,
                    $"Region '{region.RegionId}' is marked Unique but sets duplicateOfRegionId '{region.DuplicateOfRegionId}'.",
                    region.RegionId));
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(region.DuplicateOfRegionId) || string.IsNullOrWhiteSpace(region.DuplicateGroupId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidDuplicateRef,
                $"Region '{region.RegionId}' with duplicateStatus '{region.DuplicateStatus}' must specify both duplicateOfRegionId and duplicateGroupId.",
                region.RegionId));
            return;
        }

        if (string.Equals(region.DuplicateOfRegionId, region.RegionId, StringComparison.Ordinal))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidDuplicateRef,
                $"Region '{region.RegionId}' cannot reference itself as duplicateOfRegionId.",
                region.RegionId));
            return;
        }

        if (!regionById.TryGetValue(region.DuplicateOfRegionId, out var target))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusInvalidDuplicateRef,
                $"Region '{region.RegionId}' references unknown duplicateOfRegionId '{region.DuplicateOfRegionId}'.",
                region.RegionId));
            return;
        }

        if (target.Split != region.Split)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusDuplicateAcrossSplits,
                $"Region '{region.RegionId}' in split '{region.Split}' is marked duplicate of '{target.RegionId}' in split '{target.Split}'.",
                region.RegionId));
        }
    }

    private static void VerifyAssetsOnDisk(
        ImmutableArray<CorpusRegionRecord> regions,
        string? workspaceRootDirectory,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(workspaceRootDirectory))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusMissingAssetFile,
                "verifyMaterializedFiles requires a non-empty workspaceRootDirectory."));
            return;
        }

        var rootFull = Path.GetFullPath(workspaceRootDirectory);
        if (!rootFull.EndsWith(Path.DirectorySeparatorChar))
        {
            rootFull += Path.DirectorySeparatorChar;
        }

        foreach (var region in regions)
        {
            if (string.IsNullOrWhiteSpace(region.AssetRelativePath) || Path.IsPathRooted(region.AssetRelativePath))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingAssetFile,
                    $"Region '{region.RegionId}' asset path must be relative and within the workspace root.",
                    region.RegionId));
                continue;
            }

            var candidate = Path.GetFullPath(Path.Combine(rootFull, region.AssetRelativePath));
            if (!candidate.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingAssetFile,
                    $"Region '{region.RegionId}' asset path escapes the workspace root.",
                    region.RegionId));
                continue;
            }

            if (!File.Exists(candidate))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingAssetFile,
                    $"Materialized asset file missing for region '{region.RegionId}': '{region.AssetRelativePath}'.",
                    region.RegionId));
                continue;
            }

            var bytes = File.ReadAllBytes(candidate);
            var actualHash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            if (!string.Equals(actualHash, region.ContentSha256, StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusAssetHashMismatch,
                    $"Asset SHA-256 mismatch for region '{region.RegionId}': expected '{region.ContentSha256}', actual '{actualHash}'.",
                    region.RegionId));
            }

            if (!string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
            {
                if (Path.IsPathRooted(region.GroundTruthRelativePath))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CorpusMissingGroundTruthFile,
                        $"Region '{region.RegionId}' groundTruthRelativePath must be relative and within the workspace root.",
                        region.RegionId));
                }
                else
                {
                    var gtCandidate = Path.GetFullPath(Path.Combine(rootFull, region.GroundTruthRelativePath));
                    if (!gtCandidate.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CorpusMissingGroundTruthFile,
                            $"Region '{region.RegionId}' groundTruthRelativePath escapes the workspace root.",
                            region.RegionId));
                    }
                    else if (!File.Exists(gtCandidate))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CorpusMissingGroundTruthFile,
                            $"Ground truth file missing for region '{region.RegionId}': '{region.GroundTruthRelativePath}'.",
                            region.RegionId));
                    }
                }
            }
        }
    }

    private static bool HasPublishedTransferAuthorization(CorpusSourceRecord source)
        => source.Provenance is not null
           && !string.IsNullOrWhiteSpace(source.Provenance.LicenseOrPermission)
           && !string.IsNullOrWhiteSpace(source.Provenance.TransferAuthorizationRef);

    private static bool IsValidSha256(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64)
        {
            return false;
        }

        foreach (var ch in value)
        {
            var isLowerHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f');
            if (!isLowerHex)
            {
                return false;
            }
        }

        return true;
    }

    private static string NormalizeFontName(string fontFamily)
        => fontFamily.Trim().ToLowerInvariant();

    private static void AddToSet<TKey>(Dictionary<TKey, HashSet<CorpusSplit>> map, TKey key, CorpusSplit split)
        where TKey : notnull
    {
        if (!map.TryGetValue(key, out var set))
        {
            set = [];
            map[key] = set;
        }

        set.Add(split);
    }

    private static string FormatSplits(IEnumerable<CorpusSplit> splits)
        => string.Join(", ", splits.Distinct().OrderBy(static s => s));
}
