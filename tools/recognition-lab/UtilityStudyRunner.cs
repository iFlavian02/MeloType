using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Recognition.Specialized;
using ByzWrite.Infrastructure.Storage;

namespace ByzWrite.RecognitionLab;

internal sealed record PrepareUtilityStudyRequest(
    string ManifestPath,
    string CatalogPath,
    string RepoRoot,
    CorpusSplit TargetSplit,
    string OutDir,
    double TargetMedianSavedTimePercent);

internal sealed record RunUtilityTrialRequest(
    string SessionLogPath,
    string CatalogPath,
    string RepoRoot,
    string? PairId,
    UtilityConditionKind? Condition,
    string? ParticipantId,
    string? Notes);

internal sealed record RecordUtilityTrialRequest(
    string SessionLogPath,
    string CatalogPath,
    string RepoRoot,
    string PairId,
    UtilityConditionKind Condition,
    double Seconds,
    string? PsbookPath,
    string? ParticipantId,
    string? Notes);

internal sealed record EvaluateUtilityStudyRequest(
    string SessionLogPath,
    string? HarnessCheckPath,
    string? CatalogPath,
    string? RepoRoot,
    AuthorScopeApprovalStatus? AuthorDecisionStatus,
    string? ApprovedScopeSummary,
    string? AuthorRationale,
    string? DecidedBy,
    string? OutMdPath,
    string? OutJsonPath,
    string? OutCorrectionLogPath,
    bool RequireGatePass);

internal static class UtilityStudyRunner
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions SelfCheckJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    private static readonly string[] PreferredValidationOrder =
    [
        "reg_synth_val_ro_martyria_ison_01",
        "reg_synth_val_ro_rhythm_compound_01",
        "reg_synth_val_el_fthora_chromatic_01",
        "reg_synth_val_mixed_ro_el_01",
    ];

    public static int Prepare(PrepareUtilityStudyRequest request)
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
            Console.Error.WriteLine($"Error [{DiagnosticCodes.CorpusBlindSplitContaminated}] Fail-closed: S11.6 utility study cannot run on protected split '{request.TargetSplit}'.");
            return 1;
        }

        if (!double.IsFinite(request.TargetMedianSavedTimePercent) || request.TargetMedianSavedTimePercent < 0.0 || request.TargetMedianSavedTimePercent > 100.0)
        {
            Console.Error.WriteLine($"Error [{DiagnosticCodes.UtilityInvalidMeasurement}] Target median saved time percent must be between 0 and 100.");
            return 2;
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
        var profilePath = Path.Combine(request.RepoRoot, "Assets", "notation", "profiles", "ez-psaltica-v1.json");
        var profileResult = NotationFontProfileLoader.LoadFromJson(File.ReadAllText(profilePath, Encoding.UTF8));
        if (profileResult.IsFailure)
        {
            WriteDiagnostics(profileResult.Error);
            return 1;
        }

        using var fontResolver = new DefaultFontResolver(new FontResolverOptions
        {
            ProfilesDirectory = Path.Combine(request.RepoRoot, "Assets", "notation", "profiles"),
            FontsDirectory = Path.Combine(request.RepoRoot, "Assets", "fonts"),
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            AdditionalFontSearchDirectories = [Path.Combine(request.RepoRoot, "Assets", "fonts", "text")],
        });

        var provider = new SpecializedLocalTranscriptionProvider(
            catalog,
            profileResult.Value,
            fontResolver,
            new SpecializedPipelineOptions());
        var importer = new TranscriptionImporter();

        var targetRegions = manifest.Regions
            .Where(r => r.Split == request.TargetSplit && !string.IsNullOrWhiteSpace(r.GroundTruthRelativePath))
            .OrderBy(r =>
            {
                var idx = Array.IndexOf(PreferredValidationOrder, r.RegionId);
                return idx >= 0 ? idx : int.MaxValue;
            })
            .ThenBy(static r => r.RegionId, StringComparer.Ordinal)
            .ToImmutableArray();

        if (targetRegions.IsEmpty)
        {
            Console.Error.WriteLine($"No reviewed ground-truth regions found in split '{request.TargetSplit}'.");
            return 1;
        }

        var workspacesDir = Path.Combine(request.OutDir, "workspaces");
        Directory.CreateDirectory(workspacesDir);

        var nowUtc = DateTimeOffset.UtcNow;
        var pairs = ImmutableArray.CreateBuilder<UtilityTrialPairRecord>(targetRegions.Length);
        var selfChecks = ImmutableArray.CreateBuilder<HarnessSelfVerificationEntry>(targetRegions.Length);

        for (var i = 0; i < targetRegions.Length; i++)
        {
            var region = targetRegions[i];
            var pairId = string.Create(CultureInfo.InvariantCulture, $"pair_{i + 1:D2}_{region.RegionId}");
            var assignedOrder = i % 2 == 0 ? UtilityTrialOrder.ManualFirst : UtilityTrialOrder.ImportFirst;

            var gtFullPath = Path.Combine(request.RepoRoot, region.GroundTruthRelativePath!.Replace('/', Path.DirectorySeparatorChar));
            var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtFullPath, Encoding.UTF8));
            if (gtResult.IsFailure)
            {
                WriteDiagnostics(gtResult.Error);
                return 1;
            }

            var gt = gtResult.Value;
            var reference = gt.ReferenceProposal;
            var imgFullPath = Path.Combine(request.RepoRoot, region.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
            var imageBytes = File.ReadAllBytes(imgFullPath);

            var txRequest = new TranscriptionRequest(
                requestId: $"util_{region.RegionId}",
                contractVersion: ContractVersions.TranscriptionContractVersion,
                notationCatalogVersion: catalog.CatalogVersion,
                sourcePage: region.PageIndex,
                region: new TranscriptionRegion(0, 0, region.CropPixelWidth, region.CropPixelHeight),
                imageMediaType: "image/png",
                imageBase64: Convert.ToBase64String(imageBytes),
                languages: region.Languages,
                hints: new TranscriptionOptions(
                    ExpectPolytonicGreek: region.Languages.Contains("el", StringComparer.OrdinalIgnoreCase),
                    DetectIson: true,
                    DetectMartyria: true));

            var execResult = provider.RecognizeWithTelemetryAsync(txRequest, region.OnlineEligibility).GetAwaiter().GetResult();
            if (!execResult.IsSuccess || execResult.Proposal is null)
            {
                WriteDiagnostics(execResult.Diagnostics);
                return 1;
            }

            var proposal = execResult.Proposal;
            var providerElapsedMs = execResult.Metadata.ElapsedMs;
            var providerElapsedSeconds = providerElapsedMs / 1000.0;

            var detailed = RecognitionComparisonEvaluator.EvaluateDetailedSample(
                regionId: region.RegionId,
                sourceId: region.SourceId,
                split: region.Split,
                modality: region.Modality,
                languages: region.Languages,
                onlineEligibility: region.OnlineEligibility,
                musicFontFamily: "ez-psaltica",
                status: BaselineSampleStatus.Succeeded,
                transferAttempted: true,
                isSchemaValid: true,
                isCatalogValid: true,
                elapsedMs: providerElapsedMs,
                estimatedCostUsd: 0.0m,
                predicted: proposal,
                reference: reference,
                catalog: catalog);
            var preCorrectionEdits = detailed.CorrectionEffort.TotalEditOperations;

            // 1. Write blank manual entry workspace .psbook
            var manualPsbookPath = Path.Combine(workspacesDir, $"{pairId}.manual.psbook");
            var manualDoc = BookDocument.CreateBook(
                title: $"S11.6 Manual — {region.RegionId}",
                defaultFontProfileId: FontProfileId.DefaultEzPsaltica);
            var manualWrite = WritePsbook(manualPsbookPath, manualDoc, catalog, nowUtc);
            if (manualWrite.IsFailure)
            {
                Console.Error.WriteLine($"{manualWrite.Error.Severity} [{manualWrite.Error.Code}] {manualWrite.Error.Message}");
                return 1;
            }

            // 2. Build pre-imported workspace .psbook via real TranscriptionImporter + EditorSession
            var importPsbookPath = Path.Combine(workspacesDir, $"{pairId}.import.psbook");
            var importBuild = BuildImportedDocument(proposal, $"S11.6 Import — {region.RegionId}", catalog, importer, out var importMeta);
            if (importBuild.IsFailure)
            {
                Console.Error.WriteLine($"{importBuild.Error.Severity} [{importBuild.Error.Code}] {importBuild.Error.Message}");
                return 1;
            }

            var importWrite = WritePsbook(importPsbookPath, importBuild.Value, catalog, nowUtc);
            if (importWrite.IsFailure)
            {
                Console.Error.WriteLine($"{importWrite.Error.Severity} [{importWrite.Error.Code}] {importWrite.Error.Message}");
                return 1;
            }

            // 3. Round-trip verification on both the pre-imported .psbook and an imported GT reference document
            var importRoundTripValid = VerifyPsbookRoundTrip(importPsbookPath, catalog);
            var gtBuild = BuildImportedDocument(reference, $"S11.6 GT SelfCheck — {region.RegionId}", catalog, importer, out _);
            var gtProjectionExact = false;
            if (gtBuild.IsSuccess)
            {
                using var ms = new MemoryStream();
                var writeRes = PsbookArchiveSerializer.Write(ms, gtBuild.Value, catalog, savedUtc: nowUtc);
                if (writeRes.IsSuccess)
                {
                    ms.Position = 0;
                    var readRes = PsbookArchiveSerializer.Read(ms, catalog);
                    if (readRes.IsSuccess)
                    {
                        var verifyRes = RecognitionUtilityEvaluator.VerifyFinalDocument(readRes.Value.Document, reference, catalog);
                        gtProjectionExact = verifyRes.QualityGatePassed;
                    }
                }
            }

            // 4. Write companion review checklist (prototype gap vs S12.2 / S12.3)
            var reviewChecklistPath = Path.Combine(workspacesDir, $"{pairId}.import.review.md");
            File.WriteAllText(
                reviewChecklistPath,
                FormatReviewChecklist(pairId, region, assignedOrder, proposal, importMeta, preCorrectionEdits),
                Utf8NoBom);

            var refClusters = reference.Lines.Sum(static l => l.Clusters.Length);
            var refSyllables = reference.Lines.Sum(static l => l.Clusters.Count(static c => !string.IsNullOrWhiteSpace(c.Lyrics)));

            pairs.Add(new UtilityTrialPairRecord(
                pairId: pairId,
                manualRegionId: region.RegionId,
                importRegionId: region.RegionId,
                split: region.Split,
                modality: region.Modality,
                languages: region.Languages,
                assignedOrder: assignedOrder,
                referenceClusterCount: refClusters,
                referenceSyllableCount: refSyllables,
                manual: new UtilityConditionMeasurement(
                    Condition: UtilityConditionKind.ManualEntry,
                    Status: UtilityTrialMeasurementStatus.PendingHumanSession,
                    WorkspacePsbookRelativePath: ToRelativePath(request.OutDir, manualPsbookPath),
                    FinalPsbookSha256: null,
                    StartedAtUtc: null,
                    CompletedAtUtc: null,
                    ProviderLatencySeconds: null,
                    AuthorActiveSeconds: null,
                    TotalElapsedSeconds: null,
                    ImportedNodeCount: null,
                    ImportedUnknownCount: null,
                    RequiresDestinationContext: null,
                    PreCorrectionEditOperations: null,
                    FinalQuality: null,
                    ParticipantId: null,
                    Notes: null),
                importAndCorrect: new UtilityConditionMeasurement(
                    Condition: UtilityConditionKind.ImportAndCorrect,
                    Status: UtilityTrialMeasurementStatus.PendingHumanSession,
                    WorkspacePsbookRelativePath: ToRelativePath(request.OutDir, importPsbookPath),
                    FinalPsbookSha256: null,
                    StartedAtUtc: null,
                    CompletedAtUtc: null,
                    ProviderLatencySeconds: providerElapsedSeconds,
                    AuthorActiveSeconds: null,
                    TotalElapsedSeconds: null,
                    ImportedNodeCount: importMeta.ImportedNodeCount,
                    ImportedUnknownCount: importMeta.ImportedUnknownCount,
                    RequiresDestinationContext: importMeta.RequiresDestinationContext,
                    PreCorrectionEditOperations: preCorrectionEdits,
                    FinalQuality: null,
                    ParticipantId: null,
                    Notes: null)));

            selfChecks.Add(new HarnessSelfVerificationEntry(
                RegionId: region.RegionId,
                ProviderSucceeded: execResult.IsSuccess,
                ProviderElapsedMs: providerElapsedMs,
                ImporterSucceeded: importBuild.IsSuccess,
                ImportedNodeCount: importMeta.ImportedNodeCount,
                ImportedUnknownCount: importMeta.ImportedUnknownCount,
                RequiresDestinationContext: importMeta.RequiresDestinationContext,
                PsbookRoundTripValid: importRoundTripValid,
                GroundTruthProjectionExactMatch: gtProjectionExact,
                PreCorrectionEditOperations: preCorrectionEdits));
        }

        var session = new UtilitySessionLog(
            schemaVersion: ContractVersions.RecognitionUtilityStudySchemaVersion,
            sessionId: $"s11.6_{request.TargetSplit.ToString().ToLowerInvariant()}_{nowUtc:yyyyMMdd_HHmmss}",
            createdAtUtc: nowUtc,
            updatedAtUtc: nowUtc,
            corpusId: manifest.CorpusId,
            corpusVersion: manifest.CorpusVersion,
            notationCatalogVersion: catalog.CatalogVersion,
            providerId: provider.Options.PipelineId,
            modelId: provider.Options.ModelId,
            split: request.TargetSplit,
            targetMedianSavedTimePercent: request.TargetMedianSavedTimePercent,
            prototypeWorkflowGaps: RecognitionUtilityEvaluator.BuildDefaultPrototypeWorkflowGaps(),
            pairs: pairs.ToImmutable(),
            authorDecision: new AuthorScopeDecision(
                Status: AuthorScopeApprovalStatus.PendingAuthorSessionAndDecision,
                ApprovedScopeSummary: null,
                AuthorRationale: null,
                DecidedBy: null,
                DecidedAtUtc: null),
            notes: "Prepared offline with SpecializedLocalTranscriptionProvider, TranscriptionImporter, EditorSession, and PsbookArchiveSerializer. Awaiting timed human trials.");

        var sessionPath = Path.Combine(request.OutDir, "session-log.json");
        var selfCheckPath = Path.Combine(request.OutDir, "harness-self-check.json");
        Directory.CreateDirectory(request.OutDir);
        File.WriteAllText(sessionPath, RecognitionUtilityJsonCodec.SerializeSessionLog(session), Utf8NoBom);
        File.WriteAllText(
            selfCheckPath,
            JsonSerializer.Serialize(selfChecks.ToImmutable(), SelfCheckJsonOptions),
            Utf8NoBom);

        var allGtExact = selfChecks.All(static s => s.GroundTruthProjectionExactMatch && s.PsbookRoundTripValid);
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Prepared utility session | sessionId={session.SessionId} | pairs={pairs.Count} | gtRoundTripAllExact={allGtExact} | dir={request.OutDir}"));

        return allGtExact ? 0 : 1;
    }

    public static int RunInteractiveTrial(RunUtilityTrialRequest request)
    {
        if (!File.Exists(request.SessionLogPath) || !File.Exists(request.CatalogPath))
        {
            Console.Error.WriteLine("run-utility-trial requires existing --session and --catalog files.");
            return 2;
        }

        var sessionResult = RecognitionUtilityJsonCodec.DeserializeSessionLog(File.ReadAllText(request.SessionLogPath, Encoding.UTF8));
        if (sessionResult.IsFailure)
        {
            WriteDiagnostics(sessionResult.Error);
            return 1;
        }

        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(request.CatalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            WriteDiagnostics(catalogResult.Error);
            return 1;
        }

        var session = sessionResult.Value;
        var catalog = catalogResult.Value;
        var sessionDir = Path.GetDirectoryName(Path.GetFullPath(request.SessionLogPath)) ?? Directory.GetCurrentDirectory();

        var (pairIndex, condition) = ResolveNextTrial(session, request.PairId, request.Condition);
        if (pairIndex < 0)
        {
            Console.WriteLine("All planned utility trials are already completed.");
            return 0;
        }

        var pair = session.Pairs[pairIndex];
        var measurement = condition == UtilityConditionKind.ManualEntry ? pair.Manual : pair.ImportAndCorrect;
        var psbookPath = Path.GetFullPath(Path.Combine(sessionDir, measurement.WorkspacePsbookRelativePath.Replace('/', Path.DirectorySeparatorChar)));

        var reference = LoadReferenceProposal(request.RepoRoot, pair.ImportRegionId, catalog);
        if (reference.IsFailure)
        {
            Console.Error.WriteLine($"{reference.Error.Severity} [{reference.Error.Code}] {reference.Error.Message}");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine($"=== S11.6 Trial: {pair.PairId} | Condition: {condition} | Assigned Order: {pair.AssignedOrder} ===");
        Console.WriteLine($"Workspace (.psbook): {psbookPath}");
        if (condition == UtilityConditionKind.ImportAndCorrect)
        {
            var reviewPath = Path.ChangeExtension(psbookPath, null) + ".review.md";
            Console.WriteLine($"Review checklist:    {reviewPath}");
        }

        Console.WriteLine("Open the workspace in ByzWrite.Desktop alongside the source crop PNG, then:");
        Console.Write("Press ENTER to START the timer...");
        Console.ReadLine();

        var startedUtc = DateTimeOffset.UtcNow;
        var accumulated = TimeSpan.Zero;
        UtilityQualityVerification? verification = null;
        string? sha256 = null;

        while (true)
        {
            var sw = Stopwatch.StartNew();
            Console.Write("Timer RUNNING. Save the .psbook in ByzWrite.Desktop, then press ENTER to STOP...");
            Console.ReadLine();
            sw.Stop();
            accumulated += sw.Elapsed;

            var loadRes = LoadPsbookDocument(psbookPath, catalog);
            if (loadRes.IsFailure)
            {
                Console.WriteLine($"Could not read '{psbookPath}': [{loadRes.Error.Code}] {loadRes.Error.Message}");
            }
            else
            {
                sha256 = ComputeFileSha256(psbookPath);
                verification = RecognitionUtilityEvaluator.VerifyFinalDocument(loadRes.Value, reference.Value, catalog);
                if (verification.QualityGatePassed)
                {
                    Console.WriteLine(string.Create(
                        CultureInfo.InvariantCulture,
                        $"Quality PASS | Elapsed: {accumulated.TotalSeconds:F2} s | StrictLineExact={verification.StrictLineExactMatch} | MusicalStreamExact={verification.MusicalStreamExactMatch}"));
                    break;
                }

                Console.WriteLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Quality FAIL | Elapsed: {accumulated.TotalSeconds:F2} s | {verification.FailureSummary}"));
            }

            Console.Write("Choose [r] resume timer & fix, or [a] accept current file: ");
            var choice = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (choice == "a")
            {
                break;
            }
        }

        var completedUtc = DateTimeOffset.UtcNow;
        var updatedSession = UpdatePairCondition(
            session,
            pairIndex,
            condition,
            accumulated.TotalSeconds,
            startedUtc,
            completedUtc,
            sha256,
            verification,
            request.ParticipantId,
            request.Notes);

        File.WriteAllText(request.SessionLogPath, RecognitionUtilityJsonCodec.SerializeSessionLog(updatedSession), Utf8NoBom);
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Saved trial measurement | pair={pair.PairId} | condition={condition} | activeSeconds={accumulated.TotalSeconds:F2} | qualityPass={verification?.QualityGatePassed == true}"));

        return 0;
    }

    public static int RecordTrial(RecordUtilityTrialRequest request)
    {
        if (!File.Exists(request.SessionLogPath) || !File.Exists(request.CatalogPath))
        {
            Console.Error.WriteLine("record-utility-trial requires existing --session and --catalog files.");
            return 2;
        }

        if (!double.IsFinite(request.Seconds) || request.Seconds <= 0.0)
        {
            Console.Error.WriteLine($"Error [{DiagnosticCodes.UtilityInvalidMeasurement}] --seconds must be a finite number > 0.");
            return 2;
        }

        var sessionResult = RecognitionUtilityJsonCodec.DeserializeSessionLog(File.ReadAllText(request.SessionLogPath, Encoding.UTF8));
        if (sessionResult.IsFailure)
        {
            WriteDiagnostics(sessionResult.Error);
            return 1;
        }

        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(request.CatalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            WriteDiagnostics(catalogResult.Error);
            return 1;
        }

        var session = sessionResult.Value;
        var catalog = catalogResult.Value;
        var pairIndex = -1;
        for (var i = 0; i < session.Pairs.Length; i++)
        {
            if (string.Equals(session.Pairs[i].PairId, request.PairId, StringComparison.Ordinal))
            {
                pairIndex = i;
                break;
            }
        }

        if (pairIndex < 0)
        {
            Console.Error.WriteLine($"Pair '{request.PairId}' not found in session '{session.SessionId}'.");
            return 2;
        }

        var pair = session.Pairs[pairIndex];
        var sessionDir = Path.GetDirectoryName(Path.GetFullPath(request.SessionLogPath)) ?? Directory.GetCurrentDirectory();
        var defaultPsbook = Path.GetFullPath(Path.Combine(
            sessionDir,
            (request.Condition == UtilityConditionKind.ManualEntry ? pair.Manual : pair.ImportAndCorrect)
                .WorkspacePsbookRelativePath.Replace('/', Path.DirectorySeparatorChar)));
        var psbookPath = string.IsNullOrWhiteSpace(request.PsbookPath) ? defaultPsbook : Path.GetFullPath(request.PsbookPath);

        UtilityQualityVerification? verification = null;
        string? sha256 = null;
        if (File.Exists(psbookPath))
        {
            var refResult = LoadReferenceProposal(request.RepoRoot, pair.ImportRegionId, catalog);
            if (refResult.IsFailure)
            {
                Console.Error.WriteLine($"{refResult.Error.Severity} [{refResult.Error.Code}] {refResult.Error.Message}");
                return 1;
            }

            var loadRes = LoadPsbookDocument(psbookPath, catalog);
            if (loadRes.IsFailure)
            {
                Console.Error.WriteLine($"{loadRes.Error.Severity} [{loadRes.Error.Code}] {loadRes.Error.Message}");
                return 1;
            }

            sha256 = ComputeFileSha256(psbookPath);
            verification = RecognitionUtilityEvaluator.VerifyFinalDocument(loadRes.Value, refResult.Value, catalog);
        }

        var nowUtc = DateTimeOffset.UtcNow;
        var updated = UpdatePairCondition(
            session,
            pairIndex,
            request.Condition,
            request.Seconds,
            startedUtc: nowUtc.AddSeconds(-request.Seconds),
            completedUtc: nowUtc,
            sha256,
            verification,
            request.ParticipantId,
            request.Notes);

        File.WriteAllText(request.SessionLogPath, RecognitionUtilityJsonCodec.SerializeSessionLog(updated), Utf8NoBom);
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Recorded trial | pair={pair.PairId} | condition={request.Condition} | activeSeconds={request.Seconds:F2} | qualityPass={verification?.QualityGatePassed.ToString() ?? "unverified"}"));
        return 0;
    }

    public static int Evaluate(EvaluateUtilityStudyRequest request)
    {
        if (!File.Exists(request.SessionLogPath))
        {
            Console.Error.WriteLine($"Session log file not found: '{request.SessionLogPath}'.");
            return 2;
        }

        var sessionResult = RecognitionUtilityJsonCodec.DeserializeSessionLog(File.ReadAllText(request.SessionLogPath, Encoding.UTF8));
        if (sessionResult.IsFailure)
        {
            WriteDiagnostics(sessionResult.Error);
            return 1;
        }

        var session = sessionResult.Value;
        if (request.AuthorDecisionStatus.HasValue)
        {
            session = session with
            {
                UpdatedAtUtc = DateTimeOffset.UtcNow,
                AuthorDecision = new AuthorScopeDecision(
                    Status: request.AuthorDecisionStatus.Value,
                    ApprovedScopeSummary: request.ApprovedScopeSummary,
                    AuthorRationale: request.AuthorRationale,
                    DecidedBy: request.DecidedBy,
                    DecidedAtUtc: DateTimeOffset.UtcNow),
            };
        }

        var selfChecks = ImmutableArray<HarnessSelfVerificationEntry>.Empty;
        if (!string.IsNullOrWhiteSpace(request.HarnessCheckPath) && File.Exists(request.HarnessCheckPath))
        {
            var rawSelfChecks = File.ReadAllText(request.HarnessCheckPath, Encoding.UTF8);
            var parsed = JsonSerializer.Deserialize<List<HarnessSelfVerificationEntry>>(
                rawSelfChecks,
                SelfCheckJsonOptions);
            if (parsed is not null)
            {
                selfChecks = [.. parsed];
            }
        }

        var report = RecognitionUtilityEvaluator.EvaluateStudy(session, selfChecks);

        if (!string.IsNullOrWhiteSpace(request.OutJsonPath))
        {
            EnsureParentDirectory(request.OutJsonPath);
            File.WriteAllText(request.OutJsonPath, RecognitionUtilityJsonCodec.SerializeReport(report), Utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(request.OutMdPath))
        {
            EnsureParentDirectory(request.OutMdPath);
            File.WriteAllText(request.OutMdPath, RecognitionUtilityJsonCodec.FormatMarkdownReport(report), Utf8NoBom);
        }

        if (!string.IsNullOrWhiteSpace(request.OutCorrectionLogPath))
        {
            var correctionLog = RecognitionUtilityEvaluator.BuildS115CorrectionLogJson(session);
            if (correctionLog is not null)
            {
                EnsureParentDirectory(request.OutCorrectionLogPath);
                File.WriteAllText(request.OutCorrectionLogPath, correctionLog, Utf8NoBom);
            }
        }

        var m = report.AggregateMetrics;
        var medianText = m.MedianSavedTimePercent.HasValue
            ? string.Create(CultureInfo.InvariantCulture, $"{m.MedianSavedTimePercent.Value:F1}%")
            : "Pending";
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"UtilityStudy {report.Outcome} | pairs={m.CompletedPairCount}/{m.PlannedPairCount} | medianSaved={medianText} | qualityPass={m.VerifiedQualityPassCount}/{m.CompletedPairCount} | gatePassed={report.GatePassed} | s12Gate={report.S12AdoptionGateStatus}"));

        var hasErrors = report.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);
        if (hasErrors)
        {
            WriteDiagnostics(report.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error));
            return 1;
        }

        if (request.RequireGatePass && !report.GatePassed)
        {
            return 1;
        }

        return 0;
    }

    private sealed record ImportMetadata(int ImportedNodeCount, int ImportedUnknownCount, bool RequiresDestinationContext);

    private static Result<BookDocument, Diagnostic> BuildImportedDocument(
        TranscriptionProposal proposal,
        string title,
        NotationCatalog catalog,
        TranscriptionImporter importer,
        out ImportMetadata metadata)
    {
        metadata = new ImportMetadata(0, 0, false);

        var doc = BookDocument.CreateBook(title, defaultFontProfileId: FontProfileId.DefaultEzPsaltica);
        var sectionId = doc.MusicSections[0].Id;
        var paragraph = doc.Blocks.OfType<FlowParagraph>().First();

        var session = new EditorSession(doc, catalog);
        var bookmark = new InsertionBookmark(
            documentId: doc.DocumentId,
            initialRevision: session.DocumentRevision,
            blockId: paragraph.Id,
            leftInlineId: null,
            rightInlineId: null,
            affinity: TextAffinity.Leading,
            musicSectionId: sectionId,
            textGraphemeOffset: null);

        var prepared = importer.PrepareImport(proposal, bookmark, sectionId, catalog);
        if (prepared.IsFailure)
        {
            return Result.Fail<BookDocument>(prepared.Error);
        }

        var txResult = importer.BuildImportTransaction(proposal, bookmark, sectionId, catalog);
        if (txResult.IsFailure)
        {
            return Result.Fail<BookDocument>(txResult.Error);
        }

        var applyResult = session.ApplyTransaction(txResult.Value.Transaction);
        if (applyResult.IsFailure)
        {
            return Result.Fail<BookDocument>(applyResult.Error);
        }

        metadata = new ImportMetadata(
            prepared.Value.ImportedNodes.Length,
            prepared.Value.Unknowns.Length,
            prepared.Value.RequiresDestinationContext);

        return Result.Ok(session.CurrentSnapshot.Document);
    }

    private static Result<ProjectManifest, Diagnostic> WritePsbook(
        string filePath,
        BookDocument document,
        NotationCatalog catalog,
        DateTimeOffset savedUtc)
    {
        EnsureParentDirectory(filePath);
        using var fs = File.Create(filePath);
        return PsbookArchiveSerializer.Write(fs, document, catalog, savedUtc: savedUtc);
    }

    private static bool VerifyPsbookRoundTrip(string filePath, NotationCatalog catalog)
    {
        using var fs = File.OpenRead(filePath);
        return PsbookArchiveSerializer.Read(fs, catalog).IsSuccess;
    }

    private static Result<BookDocument, Diagnostic> LoadPsbookDocument(string filePath, NotationCatalog catalog)
    {
        using var fs = File.OpenRead(filePath);
        var readRes = PsbookArchiveSerializer.Read(fs, catalog);
        return readRes.Map(static p => p.Document);
    }

    private static Result<TranscriptionProposal, Diagnostic> LoadReferenceProposal(
        string repoRoot,
        string regionId,
        NotationCatalog catalog)
    {
        _ = catalog;
        var gtPath = Path.Combine(repoRoot, "tools", "recognition-lab", "corpus", "ground-truth", $"{regionId}.gt.json");
        if (!File.Exists(gtPath))
        {
            return Result.Fail<TranscriptionProposal>(
                DiagnosticCodes.CorpusMissingGroundTruthFile,
                $"Ground truth file not found for region '{regionId}': '{gtPath}'.");
        }

        var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
        if (gtResult.IsFailure)
        {
            return Result.Fail<TranscriptionProposal>(gtResult.Error[0]);
        }

        return Result.Ok(gtResult.Value.ReferenceProposal);
    }

    private static (int PairIndex, UtilityConditionKind Condition) ResolveNextTrial(
        UtilitySessionLog session,
        string? pairId,
        UtilityConditionKind? explicitCondition)
    {
        if (!string.IsNullOrWhiteSpace(pairId))
        {
            for (var i = 0; i < session.Pairs.Length; i++)
            {
                if (!string.Equals(session.Pairs[i].PairId, pairId, StringComparison.Ordinal))
                {
                    continue;
                }

                var pair = session.Pairs[i];
                if (explicitCondition.HasValue)
                {
                    return (i, explicitCondition.Value);
                }

                var first = pair.AssignedOrder == UtilityTrialOrder.ManualFirst
                    ? UtilityConditionKind.ManualEntry
                    : UtilityConditionKind.ImportAndCorrect;
                var second = first == UtilityConditionKind.ManualEntry
                    ? UtilityConditionKind.ImportAndCorrect
                    : UtilityConditionKind.ManualEntry;

                var firstStatus = first == UtilityConditionKind.ManualEntry ? pair.Manual.Status : pair.ImportAndCorrect.Status;
                if (firstStatus != UtilityTrialMeasurementStatus.CompletedHumanTimed)
                {
                    return (i, first);
                }

                return (i, second);
            }

            return (-1, UtilityConditionKind.ManualEntry);
        }

        for (var i = 0; i < session.Pairs.Length; i++)
        {
            var pair = session.Pairs[i];
            var first = pair.AssignedOrder == UtilityTrialOrder.ManualFirst
                ? UtilityConditionKind.ManualEntry
                : UtilityConditionKind.ImportAndCorrect;
            var second = first == UtilityConditionKind.ManualEntry
                ? UtilityConditionKind.ImportAndCorrect
                : UtilityConditionKind.ManualEntry;

            var firstDone = (first == UtilityConditionKind.ManualEntry ? pair.Manual.Status : pair.ImportAndCorrect.Status)
                == UtilityTrialMeasurementStatus.CompletedHumanTimed;
            if (!firstDone)
            {
                return (i, first);
            }

            var secondDone = (second == UtilityConditionKind.ManualEntry ? pair.Manual.Status : pair.ImportAndCorrect.Status)
                == UtilityTrialMeasurementStatus.CompletedHumanTimed;
            if (!secondDone)
            {
                return (i, second);
            }
        }

        return (-1, UtilityConditionKind.ManualEntry);
    }

    private static UtilitySessionLog UpdatePairCondition(
        UtilitySessionLog session,
        int pairIndex,
        UtilityConditionKind condition,
        double activeSeconds,
        DateTimeOffset startedUtc,
        DateTimeOffset completedUtc,
        string? sha256,
        UtilityQualityVerification? verification,
        string? participantId,
        string? notes)
    {
        var pair = session.Pairs[pairIndex];
        var builder = session.Pairs.ToBuilder();

        if (condition == UtilityConditionKind.ManualEntry)
        {
            builder[pairIndex] = pair with
            {
                Manual = pair.Manual with
                {
                    Status = UtilityTrialMeasurementStatus.CompletedHumanTimed,
                    FinalPsbookSha256 = sha256,
                    StartedAtUtc = startedUtc,
                    CompletedAtUtc = completedUtc,
                    AuthorActiveSeconds = activeSeconds,
                    TotalElapsedSeconds = activeSeconds,
                    FinalQuality = verification,
                    ParticipantId = participantId ?? pair.Manual.ParticipantId,
                    Notes = notes ?? pair.Manual.Notes,
                },
            };
        }
        else
        {
            var total = (pair.ImportAndCorrect.ProviderLatencySeconds ?? 0.0) + activeSeconds;
            builder[pairIndex] = pair with
            {
                ImportAndCorrect = pair.ImportAndCorrect with
                {
                    Status = UtilityTrialMeasurementStatus.CompletedHumanTimed,
                    FinalPsbookSha256 = sha256,
                    StartedAtUtc = startedUtc,
                    CompletedAtUtc = completedUtc,
                    AuthorActiveSeconds = activeSeconds,
                    TotalElapsedSeconds = total,
                    FinalQuality = verification,
                    ParticipantId = participantId ?? pair.ImportAndCorrect.ParticipantId,
                    Notes = notes ?? pair.ImportAndCorrect.Notes,
                },
            };
        }

        return session with
        {
            UpdatedAtUtc = completedUtc,
            Pairs = builder.ToImmutable(),
        };
    }

    private static string FormatReviewChecklist(
        string pairId,
        CorpusRegionRecord region,
        UtilityTrialOrder assignedOrder,
        TranscriptionProposal proposal,
        ImportMetadata meta,
        int preCorrectionEdits)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"# Review Checklist — `{pairId}`");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Region:** `{region.RegionId}` ({region.Modality}, `{string.Join("+", region.Languages)}`)");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Source crop PNG:** `{region.AssetRelativePath}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Assigned order:** `{assignedOrder}`");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Imported inline nodes:** {meta.ImportedNodeCount}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Predicted unknown regions:** {meta.ImportedUnknownCount}"));
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Requires destination context:** `{meta.RequiresDestinationContext}`");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- **Pre-correction edits vs GT (lab info only):** {preCorrectionEdits}"));
        sb.AppendLine();
        sb.AppendLine("## Unknown Regions Requiring Author Review");
        if (proposal.Unknowns.IsDefaultOrEmpty)
        {
            sb.AppendLine("- None flagged by provider.");
        }
        else
        {
            foreach (var unk in proposal.Unknowns)
            {
                var candidateSuffix = string.IsNullOrWhiteSpace(unk.CandidateText) ? string.Empty : $" | candidate: `{unk.CandidateText}`";
                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"- {unk.Reason}{candidateSuffix} (bounds: {unk.Bounds?.X:F1}, {unk.Bounds?.Y:F1}, {unk.Bounds?.Width:F1}x{unk.Bounds?.Height:F1})"));
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Prototype Gap Note (vs. Planned S12)");
        sb.AppendLine("This standalone checklist stands in for planned S12.2 uncertain-sign markers and S12.3 side-by-side bounding-box review.");
        return sb.ToString();
    }

    private static string ComputeFileSha256(string filePath)
        => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(filePath)));

    private static string ToRelativePath(string baseDir, string fullPath)
        => Path.GetRelativePath(Path.GetFullPath(baseDir), Path.GetFullPath(fullPath)).Replace('\\', '/');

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
