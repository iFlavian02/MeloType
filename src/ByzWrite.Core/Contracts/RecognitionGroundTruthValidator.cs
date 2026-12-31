using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionGroundTruthValidator
{
    private const double BoundsTolerancePx = 0.5;

    public static Result<RecognitionGroundTruthRecord, ImmutableArray<Diagnostic>> ParseAndValidate(
        string json,
        NotationCatalog catalog,
        RecognitionCorpusManifest? manifest = null,
        bool requireReviewedApproval = true)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var parsed = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(json);
        if (parsed.IsFailure)
        {
            return parsed;
        }

        var diagnostics = Validate(parsed.Value, catalog, manifest, requireReviewedApproval);
        if (diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error))
        {
            return Result.FailMulti<RecognitionGroundTruthRecord>(diagnostics);
        }

        return Result.OkMulti(parsed.Value);
    }

    public static ImmutableArray<Diagnostic> Validate(
        RecognitionGroundTruthRecord record,
        NotationCatalog catalog,
        RecognitionCorpusManifest? manifest = null,
        bool requireReviewedApproval = true)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(catalog);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (ContractVersions.ClassifyRecognitionGroundTruthVersion(record.SchemaVersion) != SchemaVersionClassification.Supported)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthUnsupportedVersion,
                $"Unsupported ground truth schemaVersion '{record.SchemaVersion}'. Expected 1.0.x.",
                record.RegionId));
        }

        if (string.IsNullOrWhiteSpace(record.GroundTruthId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "groundTruthId cannot be empty.", record.RegionId));
        }

        if (string.IsNullOrWhiteSpace(record.RegionId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "regionId cannot be empty."));
        }

        if (string.IsNullOrWhiteSpace(record.SourceId))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "sourceId cannot be empty.", record.RegionId));
        }

        if (!IsValidSha256(record.ImageSha256))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthInvalidFieldValue,
                $"Invalid imageSha256 '{record.ImageSha256}' (expected 64 lowercase hex chars).",
                record.RegionId));
        }

        if (record.ImageWidthPx <= 0 || record.ImageHeightPx <= 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthInvalidFieldValue,
                $"Invalid image dimensions ({record.ImageWidthPx}x{record.ImageHeightPx}).",
                record.RegionId));
        }

        if (!SemanticVersion.TryParse(record.TextNormalizationPolicyVersion, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthInvalidFieldValue,
                $"Invalid textNormalizationPolicyVersion '{record.TextNormalizationPolicyVersion}'.",
                record.RegionId));
        }

        if (record.Languages.IsDefaultOrEmpty || record.Languages.Any(static l => string.IsNullOrWhiteSpace(l)))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthInvalidFieldValue,
                "Ground truth must declare at least one non-empty language.",
                record.RegionId));
        }

        // Cross-check against corpus manifest
        if (manifest is not null)
        {
            var region = manifest.Regions.FirstOrDefault(r => string.Equals(r.RegionId, record.RegionId, StringComparison.Ordinal));
            if (region is null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthUnknownRegionRef,
                    $"Ground truth references unknown corpus regionId '{record.RegionId}'.",
                    record.RegionId));
            }
            else
            {
                if (!string.Equals(region.SourceId, record.SourceId, StringComparison.Ordinal))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth sourceId '{record.SourceId}' does not match manifest '{region.SourceId}'.",
                        record.RegionId));
                }

                if (region.Split != record.Split)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth split '{record.Split}' does not match manifest '{region.Split}'.",
                        record.RegionId));
                }

                if (region.Modality != record.Modality)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth modality '{record.Modality}' does not match manifest '{region.Modality}'.",
                        record.RegionId));
                }

                if (region.OriginKind != record.OriginKind)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth originKind '{record.OriginKind}' does not match manifest '{region.OriginKind}'.",
                        record.RegionId));
                }

                if (region.OnlineEligibility != record.OnlineEligibility)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth onlineEligibility '{record.OnlineEligibility}' does not match manifest '{region.OnlineEligibility}'.",
                        record.RegionId));
                }

                if (!string.Equals(region.ContentSha256, record.ImageSha256, StringComparison.OrdinalIgnoreCase))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth imageSha256 '{record.ImageSha256}' does not match manifest '{region.ContentSha256}'.",
                        record.RegionId));
                }

                if (region.CropPixelWidth != record.ImageWidthPx || region.CropPixelHeight != record.ImageHeightPx)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthManifestMismatch,
                        $"Ground truth dimensions ({record.ImageWidthPx}x{record.ImageHeightPx}) do not match manifest ({region.CropPixelWidth}x{region.CropPixelHeight}).",
                        record.RegionId));
                }
            }
        }

        // Proposal contract + catalog validation
        if (record.ReferenceProposal is null)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "referenceProposal is required.", record.RegionId));
        }
        else
        {
            var proposalDiagnostics = TranscriptionContractValidator.ValidateProposalAgainstCatalog(record.ReferenceProposal, catalog);
            diagnostics.AddRange(proposalDiagnostics);

            var clusterKeys = new HashSet<(int LineIndex, int OrderIndex)>();
            foreach (var line in record.ReferenceProposal.Lines)
            {
                foreach (var cluster in line.Clusters)
                {
                    clusterKeys.Add((line.LineIndex, cluster.OrderIndex));
                    RequireBoundsInsideImage(
                        cluster.Bounds,
                        record.ImageWidthPx,
                        record.ImageHeightPx,
                        $"cluster ({line.LineIndex},{cluster.OrderIndex})",
                        record.RegionId,
                        diagnostics);

                    foreach (var comp in cluster.Components)
                    {
                        RequireBoundsInsideImage(
                            comp.Bounds,
                            record.ImageWidthPx,
                            record.ImageHeightPx,
                            $"component '{comp.SignId.Value}' in ({line.LineIndex},{cluster.OrderIndex})",
                            record.RegionId,
                            diagnostics);
                    }

                    if (cluster.Lyrics is not null && !RecognitionTextNormalizer.IsPrimaryNormalized(cluster.Lyrics))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.GroundTruthUnnormalizedLyrics,
                            $"Cluster ({line.LineIndex},{cluster.OrderIndex}) lyrics '{cluster.Lyrics}' are not in accents-preserving primary normal form (policy v{RecognitionTextNormalizer.PolicyVersion}).",
                            record.RegionId));
                    }
                }

                foreach (var martyria in line.Martyrias)
                {
                    RequireBoundsInsideImage(
                        martyria.Bounds,
                        record.ImageWidthPx,
                        record.ImageHeightPx,
                        $"martyria ({line.LineIndex},{martyria.OrderIndex})",
                        record.RegionId,
                        diagnostics);
                }
            }

            foreach (var unknown in record.ReferenceProposal.Unknowns)
            {
                RequireBoundsInsideImage(
                    unknown.Bounds,
                    record.ImageWidthPx,
                    record.ImageHeightPx,
                    $"unknown '{unknown.Reason}'",
                    record.RegionId,
                    diagnostics);
            }

            // Auxiliary bounds validation
            foreach (var aux in record.AuxiliaryBounds)
            {
                if (aux.LineIndex < 0)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.GroundTruthInvalidFieldValue,
                        $"Auxiliary bound '{aux.Kind}' lineIndex ({aux.LineIndex}) cannot be negative.",
                        record.RegionId));
                }

                RequireBoundsInsideImage(
                    aux.Bounds,
                    record.ImageWidthPx,
                    record.ImageHeightPx,
                    $"auxiliary {aux.Kind} (line {aux.LineIndex})",
                    record.RegionId,
                    diagnostics);

                if (aux.Kind is GroundTruthAuxiliaryKind.Lyrics or GroundTruthAuxiliaryKind.IsonIndicator)
                {
                    if (aux.OrderIndex is not { } ord || !clusterKeys.Contains((aux.LineIndex, ord)))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.GroundTruthInvalidFieldValue,
                            $"Auxiliary {aux.Kind} at line {aux.LineIndex} must reference an existing cluster orderIndex.",
                            record.RegionId));
                    }
                }

                if (aux.Text is not null)
                {
                    if (string.IsNullOrWhiteSpace(aux.Text))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.GroundTruthInvalidFieldValue,
                            $"Auxiliary {aux.Kind} text cannot be empty or whitespace; use null.",
                            record.RegionId));
                    }
                    else if (!RecognitionTextNormalizer.IsPrimaryNormalized(aux.Text))
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.GroundTruthUnnormalizedLyrics,
                            $"Auxiliary {aux.Kind} text '{aux.Text}' is not in accents-preserving primary normal form.",
                            record.RegionId));
                    }
                }
            }
        }

        // Review record validation
        ValidateReviewRecord(record.Review, record.RegionId, requireReviewedApproval, diagnostics);

        return diagnostics.ToImmutable();
    }

    public static GroundTruthAuditReport AuditCorpusGroundTruth(
        RecognitionCorpusManifest manifest,
        NotationCatalog catalog,
        string workspaceRootDirectory,
        bool requireReviewedApproval = true)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRootDirectory);

        var rootFull = Path.GetFullPath(workspaceRootDirectory);
        if (!rootFull.EndsWith(Path.DirectorySeparatorChar))
        {
            rootFull += Path.DirectorySeparatorChar;
        }

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var regionSummaries = ImmutableArray.CreateBuilder<GroundTruthRegionSummary>();
        var loadedRecords = new List<RecognitionGroundTruthRecord>();

        var unannotatedActiveRegions = 0;

        foreach (var region in manifest.Regions)
        {
            if (string.IsNullOrWhiteSpace(region.GroundTruthRelativePath))
            {
                if (region.Split != CorpusSplit.Quarantined)
                {
                    unannotatedActiveRegions++;
                }

                continue;
            }

            if (Path.IsPathRooted(region.GroundTruthRelativePath))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingGroundTruthFile,
                    $"Ground truth path for region '{region.RegionId}' must be relative.",
                    region.RegionId));
                continue;
            }

            var candidate = Path.GetFullPath(Path.Combine(rootFull, region.GroundTruthRelativePath));
            if (!candidate.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingGroundTruthFile,
                    $"Ground truth path for region '{region.RegionId}' escapes the workspace root.",
                    region.RegionId));
                continue;
            }

            if (!File.Exists(candidate))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CorpusMissingGroundTruthFile,
                    $"Ground truth file missing for region '{region.RegionId}': '{region.GroundTruthRelativePath}'.",
                    region.RegionId));
                continue;
            }

            var json = File.ReadAllText(candidate, Encoding.UTF8);
            var parsed = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(json);
            if (parsed.IsFailure)
            {
                diagnostics.AddRange(parsed.Error);
                continue;
            }

            var record = parsed.Value;
            var recordDiagnostics = Validate(record, catalog, manifest, requireReviewedApproval);
            diagnostics.AddRange(recordDiagnostics);

            var passed = !recordDiagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);
            loadedRecords.Add(record);

            var (clusters, components, fthoras, martyrias, isons, lyrics) = CountProposalElements(record.ReferenceProposal, catalog);
            regionSummaries.Add(new GroundTruthRegionSummary(
                record.RegionId,
                record.SourceId,
                record.Split,
                record.Modality,
                string.Join(",", record.Languages),
                record.Review.Status,
                clusters,
                components,
                fthoras,
                martyrias,
                isons,
                lyrics,
                record.AuxiliaryBounds.Length,
                record.ReferenceProposal.Unknowns.Length,
                record.Review.DisagreementCount,
                record.Review.CorrectionCount,
                passed));
        }

        var limitations = ImmutableArray.CreateBuilder<string>();
        var realAnnotated = loadedRecords.Count(static r => r.OriginKind != CorpusOriginKind.SyntheticGenerated);
        if (realAnnotated == 0)
        {
            var msg = "0 real author/published score regions are annotated yet; real ground truth remains pending REM.1 intake.";
            limitations.Add(msg);
            diagnostics.Add(Diagnostic.Warning(DiagnosticCodes.CorpusMissingRealSources, msg, manifest.CorpusId));
        }

        if (unannotatedActiveRegions > 0)
        {
            var msg = string.Create(
                CultureInfo.InvariantCulture,
                $"{unannotatedActiveRegions} non-quarantined corpus region(s) do not yet have groundTruthRelativePath assigned.");
            limitations.Add(msg);
        }

        var bySplit = BuildStrata(loadedRecords, static r => [r.Split.ToString()], catalog);
        var bySource = BuildStrata(loadedRecords, static r => [r.SourceId], catalog);
        var byModality = BuildStrata(loadedRecords, static r => [r.Modality.ToString()], catalog);
        var byLanguage = BuildStrata(loadedRecords, static r => r.Languages.Distinct(StringComparer.OrdinalIgnoreCase), catalog);

        var allCorrections = loadedRecords.SelectMany(static r => r.Review.Corrections).ToList();
        var byDisagreement = allCorrections
            .GroupBy(static c => c.Category)
            .OrderBy(static g => g.Key)
            .Select(g => new GroundTruthDisagreementSummary(
                g.Key.ToString(),
                g.Count(),
                g.Count(static c => c.Disposition == GroundTruthReviewDisposition.Corrected),
                g.Count(static c => c.Disposition == GroundTruthReviewDisposition.KeptOriginal),
                g.Count(static c => c.Disposition == GroundTruthReviewDisposition.DeferredOpen)))
            .ToImmutableArray();

        var totalClusters = regionSummaries.Sum(static r => r.ClusterCount);
        var totalComponents = regionSummaries.Sum(static r => r.ComponentCount);
        var totalFthoras = regionSummaries.Sum(static r => r.FthoraCount);
        var totalMartyrias = regionSummaries.Sum(static r => r.MartyriaCount);
        var totalIsons = regionSummaries.Sum(static r => r.IsonChangeCount);
        var totalLyrics = regionSummaries.Sum(static r => r.LyricCount);
        var totalAux = regionSummaries.Sum(static r => r.AuxiliaryBoundCount);
        var totalUnknowns = regionSummaries.Sum(static r => r.UnknownCount);
        var totalDisagreements = loadedRecords.Sum(static r => r.Review.DisagreementCount);
        var totalCorrections = loadedRecords.Sum(static r => r.Review.CorrectionCount);
        var totalKeptOriginal = allCorrections.Count(static c => c.Disposition == GroundTruthReviewDisposition.KeptOriginal);
        var totalDeferredOpen = allCorrections.Count(static c => c.Disposition == GroundTruthReviewDisposition.DeferredOpen);

        var errorCount = diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Error);
        var warningCount = diagnostics.Count(static d => d.Severity == DiagnosticSeverity.Warning);

        var summary = new GroundTruthAuditSummary(
            loadedRecords.Count,
            loadedRecords.Count(static r => r.Review.Status == GroundTruthReviewStatus.ReviewedApproved),
            regionSummaries.Count(static r => r.Passed),
            totalClusters,
            totalComponents,
            totalFthoras,
            totalMartyrias,
            totalIsons,
            totalLyrics,
            totalAux,
            totalUnknowns,
            totalDisagreements,
            totalCorrections,
            totalKeptOriginal,
            totalDeferredOpen,
            errorCount,
            warningCount,
            bySplit,
            bySource,
            byModality,
            byLanguage,
            byDisagreement,
            regionSummaries.ToImmutable(),
            limitations.ToImmutable());

        return new GroundTruthAuditReport(
            manifest.CorpusId,
            manifest.CorpusVersion,
            ContractVersions.RecognitionGroundTruthSchemaVersion,
            RecognitionTextNormalizer.PolicyVersion,
            errorCount == 0,
            summary,
            diagnostics.ToImmutable());
    }

    public static string FormatMarkdownReport(GroundTruthAuditReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var s = report.Summary;
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"# Recognition Ground Truth Report — `{report.CorpusId}` v{report.CorpusVersion}");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Schema version:** `{report.SchemaVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **RO/EL normalization policy:** `v{report.NormalizationPolicyVersion}` (accents-preserving NFC primary metric; diagnostic folding strictly secondary)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Status:** {(report.Passed ? "PASS" : "FAIL")} ({s.ErrorCount} errors, {s.WarningCount} warnings)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Annotated regions:** {s.TotalAnnotatedRegions} ({s.ReviewedApprovedRegions} `ReviewedApproved`, {s.PassedRegions} passed)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Annotated elements:** {s.TotalClusters} clusters, {s.TotalComponents} components ({s.TotalFthoras} fthoras), {s.TotalMartyrias} martyrias, {s.TotalIsonChanges} ison changes, {s.TotalLyrics} lyrics, {s.TotalAuxiliaryBounds} auxiliary bounds, {s.TotalUnknowns} unknowns");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Manual review disagreements & corrections:** {s.TotalDisagreements} disagreements ({s.TotalCorrections} corrected, {s.TotalKeptOriginal} kept original, {s.TotalDeferredOpen} deferred open)");
        sb.AppendLine();

        AppendStratumTable(sb, "By Split", s.BySplit);
        AppendStratumTable(sb, "By Source", s.BySource);
        AppendStratumTable(sb, "By Modality", s.ByModality);
        AppendStratumTable(sb, "By Language", s.ByLanguage);

        sb.AppendLine("## Disagreements and Corrections by Category");
        sb.AppendLine();
        if (s.ByDisagreementCategory.IsEmpty)
        {
            sb.AppendLine("No disagreements recorded.");
        }
        else
        {
            sb.AppendLine("| Category | Disagreements | Corrected | Kept Original | Deferred Open |");
            sb.AppendLine("| --- | ---: | ---: | ---: | ---: |");
            foreach (var d in s.ByDisagreementCategory)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"| `{d.Category}` | {d.DisagreementCount} | {d.CorrectedCount} | {d.KeptOriginalCount} | {d.DeferredOpenCount} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Per-Region Summary");
        sb.AppendLine();
        sb.AppendLine("| Region | Split | Modality | Languages | Status | Clusters | Comp (Fthora) | Martyrias | Ison | Lyrics | Aux | Disagr. | Corr. | Result |");
        sb.AppendLine("| --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var r in s.Regions)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{r.RegionId}` | `{r.Split}` | `{r.Modality}` | `{r.LanguagesSummary}` | `{r.ReviewStatus}` | {r.ClusterCount} | {r.ComponentCount} ({r.FthoraCount}) | {r.MartyriaCount} | {r.IsonChangeCount} | {r.LyricCount} | {r.AuxiliaryBoundCount} | {r.DisagreementCount} | {r.CorrectionCount} | {(r.Passed ? "PASS" : "FAIL")} |");
        }

        sb.AppendLine();

        if (!s.Limitations.IsEmpty)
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
        if (report.Diagnostics.IsEmpty)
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

    private static void AppendStratumTable(StringBuilder sb, string heading, ImmutableArray<GroundTruthStratumSummary> rows)
    {
        sb.AppendLine(CultureInfo.InvariantCulture, $"## {heading}");
        sb.AppendLine();
        sb.AppendLine("| Key | Regions | Reviewed | Clusters | Comp | Fthoras | Martyrias | Ison | Lyrics | Disagr. | Corr. |");
        sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var row in rows)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"| `{row.Key}` | {row.RegionCount} | {row.ReviewedRegionCount} | {row.ClusterCount} | {row.ComponentCount} | {row.FthoraCount} | {row.MartyriaCount} | {row.IsonChangeCount} | {row.LyricCount} | {row.DisagreementCount} | {row.CorrectionCount} |");
        }

        sb.AppendLine();
    }

    private static ImmutableArray<GroundTruthStratumSummary> BuildStrata(
        List<RecognitionGroundTruthRecord> records,
        Func<RecognitionGroundTruthRecord, IEnumerable<string>> keySelector,
        NotationCatalog catalog)
    {
        var keys = records
            .SelectMany(keySelector)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var builder = ImmutableArray.CreateBuilder<GroundTruthStratumSummary>(keys.Count);
        foreach (var key in keys)
        {
            var matched = records
                .Where(r => keySelector(r).Any(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            int clusters = 0, components = 0, fthoras = 0, martyrias = 0, isons = 0, lyrics = 0;
            foreach (var r in matched)
            {
                var c = CountProposalElements(r.ReferenceProposal, catalog);
                clusters += c.Clusters;
                components += c.Components;
                fthoras += c.Fthoras;
                martyrias += c.Martyrias;
                isons += c.IsonChanges;
                lyrics += c.Lyrics;
            }

            builder.Add(new GroundTruthStratumSummary(
                key,
                matched.Count,
                matched.Count(static r => r.Review.Status == GroundTruthReviewStatus.ReviewedApproved),
                clusters,
                components,
                fthoras,
                martyrias,
                isons,
                lyrics,
                matched.Sum(static r => r.Review.DisagreementCount),
                matched.Sum(static r => r.Review.CorrectionCount)));
        }

        return builder.ToImmutable();
    }

    private static (int Clusters, int Components, int Fthoras, int Martyrias, int IsonChanges, int Lyrics) CountProposalElements(
        TranscriptionProposal proposal,
        NotationCatalog catalog)
    {
        int clusters = 0, components = 0, fthoras = 0, martyrias = 0, isons = 0, lyrics = 0;
        foreach (var line in proposal.Lines)
        {
            clusters += line.Clusters.Length;
            martyrias += line.Martyrias.Length;
            foreach (var cluster in line.Clusters)
            {
                components += cluster.Components.Length;
                foreach (var comp in cluster.Components)
                {
                    if (catalog.TryGetSign(comp.SignId, out var entry) && entry?.Category == SignCategory.Fthora)
                    {
                        fthoras++;
                    }
                }

                if (cluster.IsonChange is not null)
                {
                    isons++;
                }

                if (!string.IsNullOrEmpty(cluster.Lyrics))
                {
                    lyrics++;
                }
            }
        }

        return (clusters, components, fthoras, martyrias, isons, lyrics);
    }

    private static void RequireBoundsInsideImage(
        BoundingBox? bounds,
        int imageWidthPx,
        int imageHeightPx,
        string itemDescription,
        string regionId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (bounds is null)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthMissingBoundingBox,
                $"Ground truth {itemDescription} in '{regionId}' is missing required bounding box.",
                regionId));
            return;
        }

        if (!double.IsFinite(bounds.X) ||
            !double.IsFinite(bounds.Y) ||
            !double.IsFinite(bounds.Width) ||
            !double.IsFinite(bounds.Height) ||
            bounds.Width <= 0.0 ||
            bounds.Height <= 0.0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthBoundsOutOfImage,
                $"Ground truth {itemDescription} in '{regionId}' has invalid bounding box dimensions.",
                regionId));
            return;
        }

        if (bounds.X < -BoundsTolerancePx ||
            bounds.Y < -BoundsTolerancePx ||
            bounds.X + bounds.Width > imageWidthPx + BoundsTolerancePx ||
            bounds.Y + bounds.Height > imageHeightPx + BoundsTolerancePx)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthBoundsOutOfImage,
                $"Ground truth {itemDescription} bounds ({bounds.X:0.##},{bounds.Y:0.##},{bounds.Width:0.##}x{bounds.Height:0.##}) exceed image ({imageWidthPx}x{imageHeightPx}) in '{regionId}'.",
                regionId));
        }
    }

    private static void ValidateReviewRecord(
        GroundTruthReviewRecord? review,
        string regionId,
        bool requireReviewedApproval,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (review is null)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "Review record is required.", regionId));
            return;
        }

        if (string.IsNullOrWhiteSpace(review.DraftAuthor))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "Review draftAuthor cannot be empty.", regionId));
        }

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var corr in review.Corrections)
        {
            if (string.IsNullOrWhiteSpace(corr.CorrectionId) || !seenIds.Add(corr.CorrectionId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthInvalidFieldValue,
                    $"Review correctionId '{corr.CorrectionId}' must be non-empty and unique.",
                    regionId));
            }

            if (string.IsNullOrWhiteSpace(corr.InitialSummary) ||
                string.IsNullOrWhiteSpace(corr.ResolvedSummary) ||
                string.IsNullOrWhiteSpace(corr.Rationale))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthInvalidFieldValue,
                    $"Review correction '{corr.CorrectionId}' requires non-empty initialSummary, resolvedSummary, and rationale.",
                    regionId));
            }

            if (requireReviewedApproval && corr.Disposition == GroundTruthReviewDisposition.DeferredOpen)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthUnresolvedDisagreement,
                    $"Review correction '{corr.CorrectionId}' remains DeferredOpen in '{regionId}'.",
                    regionId));
            }
        }

        var expectedDisagreements = review.Corrections.Length;
        var expectedCorrections = review.Corrections.Count(static c => c.Disposition == GroundTruthReviewDisposition.Corrected);

        if (review.DisagreementCount != expectedDisagreements || review.CorrectionCount != expectedCorrections)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.GroundTruthReviewCountMismatch,
                $"Review counts mismatch in '{regionId}': declared disagreements={review.DisagreementCount} (actual {expectedDisagreements}), declared corrections={review.CorrectionCount} (actual {expectedCorrections}).",
                regionId));
        }

        if (requireReviewedApproval)
        {
            if (review.Status != GroundTruthReviewStatus.ReviewedApproved)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthUnreviewedReference,
                    $"Ground truth '{regionId}' has review status '{review.Status}'; ReviewedApproved is required.",
                    regionId));
            }

            if (string.IsNullOrWhiteSpace(review.Reviewer) ||
                string.IsNullOrWhiteSpace(review.ReviewMethod) ||
                string.IsNullOrWhiteSpace(review.ReviewedUtc) ||
                !DateTimeOffset.TryParse(
                    review.ReviewedUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out _))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthIncompleteReview,
                    $"Ground truth '{regionId}' requires non-empty reviewer, reviewMethod, and valid ISO-8601 UTC reviewedUtc.",
                    regionId));
            }
        }
    }

    private static bool IsValidSha256(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64)
        {
            return false;
        }

        foreach (var ch in value)
        {
            if (!((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f')))
            {
                return false;
            }
        }

        return true;
    }
}
