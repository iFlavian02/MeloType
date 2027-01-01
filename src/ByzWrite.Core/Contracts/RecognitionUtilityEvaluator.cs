using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Deterministic S11.6 utility-gate evaluator comparing paired manual entry vs. import+correction
/// with alternating-order checks, verified final document quality, true statistical medians,
/// and explicit gating of S12.5/S12.6 adoption until human timing and scope approval are recorded.
/// </summary>
public static class RecognitionUtilityEvaluator
{
    public const double DefaultTargetMedianSavedTimePercent = 30.0;
    private static readonly JsonSerializerOptions CorrectionLogJsonOptions = new() { WriteIndented = true };

    public static ImmutableArray<PrototypeWorkflowGap> BuildDefaultPrototypeWorkflowGaps()
        =>
        [
            new PrototypeWorkflowGap(
                "S12.1_AsyncJobLifecycle",
                "S12.1",
                "Offline CLI pre-import generates `.import.psbook` before the correction timer starts.",
                "In-editor async job state machine (`Idle`/`Preparing`/`Running`/`Review`/`Failed`/`Cancelled`) with cancellation and retry.",
                "Excludes UI progress wait, modal switching, and job cancellation overhead (local provider latency is ~0.05-0.17s)."),
            new PrototypeWorkflowGap(
                "S12.2_LayeredReviewValidation",
                "S12.2",
                "Companion `.import.review.md` checklist lists unknowns and missing leading context.",
                "Layered in-editor validation highlighting uncertain signs, missing context, and catalog warnings directly inside review.",
                "Slightly increases manual inspection overhead compared to inline highlighted uncertain markers."),
            new PrototypeWorkflowGap(
                "S12.3_SideBySideBboxPreview",
                "S12.3",
                "Author views the source PNG in an external viewer alongside `ByzWrite.Desktop` editing the `.psbook`.",
                "Docked side-by-side preview linking source bounding boxes to rendered editable notation.",
                "Likely makes prototype correction slower than planned S12 because author must visually scan between two windows."),
            new PrototypeWorkflowGap(
                "S12.4_AtomicBookmarkInsertion",
                "S12.4",
                "Standalone `.psbook` workspace where multi-line proposals are flattened into one flowing paragraph.",
                "Atomic single-Undo insertion at a live `InsertionBookmark` inside an existing multi-page book.",
                "Excludes bookmark conflict resolution and surrounding book navigation time."),
            new PrototypeWorkflowGap(
                "S12.5_ProviderDistributionConfig",
                "S12.5",
                "Direct `tools/recognition-lab` invocation of `SpecializedLocalTranscriptionProvider`.",
                "Production DI wiring, credential store (for optional BYOK online mode), and packaged model/profile selection.",
                "Excludes first-time provider configuration and model selection overhead."),
            new PrototypeWorkflowGap(
                "S10_CropPreparationExcluded",
                "S10.1-S10.5",
                "Starts directly from pre-cropped Validation PNGs.",
                "PDF/photo opening, page navigation, zoom, rectangle selection, deskew, and crop preparation.",
                "Both conditions assume the author already has the target passage image on screen; real end-to-end PDF/photo capture adds overhead."),
        ];

    public static UtilityQualityVerification VerifyFinalDocument(
        BookDocument document,
        TranscriptionProposal reference,
        NotationCatalog catalog,
        int unresolvedUnknownCount = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(catalog);

        var docDiagnostics = DocumentValidator.Validate(document, catalog);
        var docErrors = docDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error).ToImmutableArray();
        var isDocCatalogValid = docErrors.IsEmpty;

        var projected = BookDocumentProposalProjector.Project(document, reference.RequestId);
        var strictEval = RecognitionProposalEvaluator.Evaluate(projected, reference);

        var flatProjected = BookDocumentProposalProjector.FlattenToSingleLine(projected);
        var flatReference = BookDocumentProposalProjector.FlattenToSingleLine(reference);
        var streamEval = RecognitionProposalEvaluator.Evaluate(flatProjected, flatReference);

        var detailed = RecognitionComparisonEvaluator.EvaluateDetailedSample(
            regionId: reference.RequestId,
            sourceId: "s11.6-utility-verify",
            split: CorpusSplit.Validation,
            modality: CorpusModality.SyntheticRender,
            languages: ImmutableArray<string>.Empty,
            onlineEligibility: OnlineTransferEligibility.EligibleSynthetic,
            musicFontFamily: "ez-psaltica",
            status: BaselineSampleStatus.Succeeded,
            transferAttempted: true,
            isSchemaValid: true,
            isCatalogValid: isDocCatalogValid,
            elapsedMs: 0.0,
            estimatedCostUsd: 0.0m,
            predicted: flatProjected,
            reference: flatReference,
            catalog: catalog);

        var strictExact = strictEval.FragmentExactMatch == true;
        var streamExact = streamEval.FragmentExactMatch == true;
        var baseSer = streamEval.BaseNeumeSequence?.ErrorRate ?? 1.0;
        var compF1 = streamEval.ComponentAttachments?.F1 ?? 0.0;
        var fthoraF1 = streamEval.Fthoras?.F1 ?? 0.0;
        var martyriaF1 = streamEval.Martyrias?.F1 ?? 0.0;
        var isonF1 = streamEval.IsonChanges?.F1 ?? 0.0;
        var primaryCer = streamEval.Lyrics?.PrimaryCer ?? 1.0;
        var foldedCer = streamEval.Lyrics?.DiagnosticFoldedCer ?? 1.0;
        var totalEdits = detailed.CorrectionEffort.TotalEditOperations;

        var qualityPassed = isDocCatalogValid && streamExact && unresolvedUnknownCount == 0;
        string? failureSummary = null;
        if (!qualityPassed)
        {
            var reasons = new List<string>();
            if (!isDocCatalogValid)
            {
                reasons.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"catalog/document errors={docErrors.Length} ({docErrors[0].Code})"));
            }

            if (unresolvedUnknownCount > 0)
            {
                reasons.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"unresolvedUnknowns={unresolvedUnknownCount}"));
            }

            if (!streamExact)
            {
                reasons.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"SER={baseSer * 100.0:F1}%, PrimaryCER={primaryCer * 100.0:F1}%, CompF1={compF1 * 100.0:F1}%, FthoraF1={fthoraF1 * 100.0:F1}%, MartyriaF1={martyriaF1 * 100.0:F1}%, IsonF1={isonF1 * 100.0:F1}%, editsToGT={totalEdits}"));
            }

            failureSummary = string.Join("; ", reasons);
        }

        return new UtilityQualityVerification(
            IsVerified: true,
            IsDocumentCatalogValid: isDocCatalogValid,
            StrictLineExactMatch: strictExact,
            MusicalStreamExactMatch: streamExact,
            BaseNeumeSer: baseSer,
            ComponentF1: compF1,
            FthoraF1: fthoraF1,
            MartyriaF1: martyriaF1,
            IsonF1: isonF1,
            PrimaryLyricCer: primaryCer,
            FoldedLyricCer: foldedCer,
            TotalEditOperationsToGroundTruth: totalEdits,
            UnresolvedUnknownCount: unresolvedUnknownCount,
            QualityGatePassed: qualityPassed,
            FailureSummary: failureSummary);
    }

    public static RecognitionUtilityStudyReport EvaluateStudy(
        UtilitySessionLog session,
        ImmutableArray<HarnessSelfVerificationEntry> harnessSelfVerification = default,
        DateTimeOffset? generatedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var timestamp = generatedAtUtc ?? DateTimeOffset.UtcNow;

        if (session.Split is CorpusSplit.Test or CorpusSplit.FrozenFinalS14)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.CorpusBlindSplitContaminated,
                $"Fail-closed: S11.6 utility study cannot run on protected blind/frozen split '{session.Split}'.",
                session.Split.ToString()));
        }

        var pairs = session.Pairs;
        var manualFirstPlanned = pairs.Count(static p => p.AssignedOrder == UtilityTrialOrder.ManualFirst);
        var importFirstPlanned = pairs.Count(static p => p.AssignedOrder == UtilityTrialOrder.ImportFirst);

        var alternatingValid = true;
        for (var i = 1; i < pairs.Length; i++)
        {
            if (pairs[i].AssignedOrder == pairs[i - 1].AssignedOrder)
            {
                alternatingValid = false;
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.UtilityOrderNotAlternating,
                    $"Pair '{pairs[i].PairId}' repeats order '{pairs[i].AssignedOrder}' immediately after '{pairs[i - 1].PairId}'. Alternate ManualFirst/ImportFirst to control learning effects.",
                    pairs[i].PairId));
            }
        }

        var orderBalanced = Math.Abs(manualFirstPlanned - importFirstPlanned) <= 1;
        if (!orderBalanced)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.UtilityOrderUnbalanced,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Order assignment is unbalanced (ManualFirst={manualFirstPlanned}, ImportFirst={importFirstPlanned})."),
                session.SessionId));
        }

        var pairResults = ImmutableArray.CreateBuilder<UtilityPairComparisonResult>(pairs.Length);
        var manualTotals = new List<double>();
        var importTotals = new List<double>();
        var importCorrections = new List<double>();
        var importLatencies = new List<double>();
        var savedSecondsList = new List<double>();
        var savedPercentList = new List<double>();
        var manualFirstSavedPercents = new List<double>();
        var importFirstSavedPercents = new List<double>();

        var completedPairCount = 0;
        var manualFirstCompleted = 0;
        var importFirstCompleted = 0;
        var verifiedQualityPassCount = 0;

        foreach (var pair in pairs)
        {
            var manualDone = pair.Manual.Status == UtilityTrialMeasurementStatus.CompletedHumanTimed;
            var importDone = pair.ImportAndCorrect.Status == UtilityTrialMeasurementStatus.CompletedHumanTimed;

            double? manualTotal = null;
            double? importLatency = pair.ImportAndCorrect.ProviderLatencySeconds;
            double? importCorrection = null;
            double? importTotal = null;
            double? savedSeconds = null;
            double? savedPercent = null;
            bool? manualQualityPassed = pair.Manual.FinalQuality?.QualityGatePassed;
            bool? importQualityPassed = pair.ImportAndCorrect.FinalQuality?.QualityGatePassed;
            bool? noQualityDegradation = null;
            string? note = null;

            if (manualDone)
            {
                manualTotal = pair.Manual.TotalElapsedSeconds ?? pair.Manual.AuthorActiveSeconds;
                if (!IsValidPositiveSeconds(manualTotal))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.UtilityInvalidMeasurement,
                        $"Pair '{pair.PairId}' manual condition has invalid elapsed seconds.",
                        pair.PairId));
                    manualTotal = null;
                }
            }

            if (importDone)
            {
                importCorrection = pair.ImportAndCorrect.AuthorActiveSeconds;
                if (importLatency is { } lat && (!double.IsFinite(lat) || lat < 0.0))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.UtilityInvalidMeasurement,
                        $"Pair '{pair.PairId}' import condition has invalid provider latency seconds.",
                        pair.PairId));
                    importLatency = null;
                }

                if (!IsValidPositiveSeconds(importCorrection))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.UtilityInvalidMeasurement,
                        $"Pair '{pair.PairId}' import condition has invalid author correction seconds.",
                        pair.PairId));
                    importCorrection = null;
                }
                else
                {
                    var computedTotal = (importLatency ?? 0.0) + importCorrection!.Value;
                    importTotal = pair.ImportAndCorrect.TotalElapsedSeconds is { } explicitTotal
                        && IsValidPositiveSeconds(explicitTotal)
                        && explicitTotal >= importCorrection.Value
                            ? explicitTotal
                            : computedTotal;
                }
            }

            var isPairCompleted = manualDone && importDone && manualTotal.HasValue && importTotal.HasValue;
            if (isPairCompleted)
            {
                completedPairCount++;
                if (pair.AssignedOrder == UtilityTrialOrder.ManualFirst)
                {
                    manualFirstCompleted++;
                }
                else
                {
                    importFirstCompleted++;
                }

                savedSeconds = manualTotal!.Value - importTotal!.Value;
                savedPercent = 100.0 * savedSeconds.Value / manualTotal.Value;

                manualTotals.Add(manualTotal.Value);
                importTotals.Add(importTotal.Value);
                importCorrections.Add(importCorrection!.Value);
                if (importLatency.HasValue)
                {
                    importLatencies.Add(importLatency.Value);
                }

                savedSecondsList.Add(savedSeconds.Value);
                savedPercentList.Add(savedPercent.Value);
                if (pair.AssignedOrder == UtilityTrialOrder.ManualFirst)
                {
                    manualFirstSavedPercents.Add(savedPercent.Value);
                }
                else
                {
                    importFirstSavedPercents.Add(savedPercent.Value);
                }

                noQualityDegradation = manualQualityPassed == true && importQualityPassed == true;
                if (noQualityDegradation == true)
                {
                    verifiedQualityPassCount++;
                }
                else
                {
                    note = "QualityNotVerifiedOrDegraded";
                }
            }
            else
            {
                note = !manualDone && !importDone
                    ? "PendingBothHumanConditions"
                    : (!manualDone ? "PendingManualEntry" : "PendingImportAndCorrection");
                diagnostics.Add(Diagnostic.Info(
                    DiagnosticCodes.UtilityPairIncomplete,
                    $"Pair '{pair.PairId}' is incomplete ({note}).",
                    pair.PairId));
            }

            pairResults.Add(new UtilityPairComparisonResult(
                pair.PairId,
                pair.ManualRegionId,
                pair.ImportRegionId,
                pair.AssignedOrder,
                pair.Modality,
                pair.Languages,
                isPairCompleted,
                manualTotal,
                importLatency,
                importCorrection,
                importTotal,
                savedSeconds,
                savedPercent,
                manualQualityPassed,
                importQualityPassed,
                noQualityDegradation,
                pair.ImportAndCorrect.PreCorrectionEditOperations,
                note));
        }

        var allCompletedQualityVerified = completedPairCount > 0 && verifiedQualityPassCount == completedPairCount;
        var medianSavedPercent = ComputeMedian(savedPercentList);

        var aggregates = new UtilityAggregateMetrics(
            PlannedPairCount: pairs.Length,
            CompletedPairCount: completedPairCount,
            ManualFirstPlannedCount: manualFirstPlanned,
            ImportFirstPlannedCount: importFirstPlanned,
            ManualFirstCompletedCount: manualFirstCompleted,
            ImportFirstCompletedCount: importFirstCompleted,
            AlternatingOrderValid: alternatingValid,
            OrderBalanced: orderBalanced,
            VerifiedQualityPassCount: verifiedQualityPassCount,
            AllCompletedPairsQualityVerified: allCompletedQualityVerified,
            TargetMedianSavedTimePercent: session.TargetMedianSavedTimePercent,
            MedianManualSeconds: ComputeMedian(manualTotals),
            MeanManualSeconds: manualTotals.Count > 0 ? manualTotals.Average() : null,
            MedianImportTotalSeconds: ComputeMedian(importTotals),
            MeanImportTotalSeconds: importTotals.Count > 0 ? importTotals.Average() : null,
            MedianImportCorrectionSeconds: ComputeMedian(importCorrections),
            MedianImportProviderLatencySeconds: ComputeMedian(importLatencies),
            MedianSavedSeconds: ComputeMedian(savedSecondsList),
            MedianSavedTimePercent: medianSavedPercent,
            MeanSavedTimePercent: savedPercentList.Count > 0 ? savedPercentList.Average() : null,
            MinSavedTimePercent: savedPercentList.Count > 0 ? savedPercentList.Min() : null,
            MaxSavedTimePercent: savedPercentList.Count > 0 ? savedPercentList.Max() : null,
            ManualFirstMedianSavedPercent: ComputeMedian(manualFirstSavedPercents),
            ImportFirstMedianSavedPercent: ComputeMedian(importFirstSavedPercents));

        UtilityGateOutcome outcome;
        bool gatePassed;
        string s12GateStatus;

        if (pairs.IsEmpty || completedPairCount < pairs.Length || completedPairCount == 0)
        {
            outcome = UtilityGateOutcome.PendingHumanMeasurement;
            gatePassed = false;
            s12GateStatus = "BlockedPendingS11_6HumanMeasurement";
        }
        else if (!allCompletedQualityVerified)
        {
            outcome = UtilityGateOutcome.FailedQualityVerification;
            gatePassed = false;
            s12GateStatus = "BlockedQualityDegradation";
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.UtilityQualityDegraded,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Utility gate failed quality verification: only {verifiedQualityPassCount}/{completedPairCount} completed pairs passed final quality checks."),
                session.SessionId));
        }
        else if (medianSavedPercent.HasValue && medianSavedPercent.Value >= session.TargetMedianSavedTimePercent)
        {
            outcome = UtilityGateOutcome.PassedFullTargetScope;
            gatePassed = true;
            s12GateStatus = "ApprovedFullMeasuredScope";
        }
        else if (session.AuthorDecision.Status == AuthorScopeApprovalStatus.ApprovedNarrowedScope
                 && !string.IsNullOrWhiteSpace(session.AuthorDecision.ApprovedScopeSummary))
        {
            outcome = UtilityGateOutcome.MissedTargetNarrowedScopeApproved;
            gatePassed = true;
            s12GateStatus = "ApprovedNarrowedScopeByAuthor";
        }
        else
        {
            outcome = UtilityGateOutcome.MissedTargetResearchRemaining;
            gatePassed = false;
            s12GateStatus = "BlockedMissedTargetPendingAuthorDecisionOrResearch";
        }

        var limitations = ImmutableArray.Create(
            "Validation passages are synthetic EZ Psaltica renders (n=4); real author score books (REM.1), scanned PDFs, camera photos, and unseen fonts (melodos-base) are not yet measured.",
            "Prototype harness pre-imports crops into standalone `.psbook` workspaces and uses an external image viewer; planned S12.1-S12.5 in-editor UX differs as documented in prototypeWorkflowGaps.",
            "S11.5 analytical proxy correction seconds are not substituted for human timing; unmeasured trials remain explicitly PendingHumanSession.",
            "Single-author timing controls learning effects via alternating ManualFirst/ImportFirst ordering, but broader multi-author usability remains future work.");

        return new RecognitionUtilityStudyReport(
            schemaVersion: ContractVersions.RecognitionUtilityStudySchemaVersion,
            reportId: $"s11.6_{timestamp:yyyyMMdd_HHmmss}",
            generatedAtUtc: timestamp,
            sessionId: session.SessionId,
            corpusId: session.CorpusId,
            corpusVersion: session.CorpusVersion,
            notationCatalogVersion: session.NotationCatalogVersion,
            providerId: session.ProviderId,
            modelId: session.ModelId,
            split: session.Split,
            outcome: outcome,
            gatePassed: gatePassed,
            s12AdoptionGateStatus: s12GateStatus,
            aggregateMetrics: aggregates,
            pairResults: pairResults.ToImmutable(),
            harnessSelfVerification: ImmutableArrayEquality.Normalize(harnessSelfVerification),
            prototypeWorkflowGaps: session.PrototypeWorkflowGaps,
            authorDecision: session.AuthorDecision,
            limitations: limitations,
            diagnostics: diagnostics.ToImmutable());
    }

    /// <summary>
    /// Exports measured human correction seconds in the flat JSON object format accepted by
    /// <c>compare-providers --correction-log</c>. Returns <c>null</c> when no import trials are completed.
    /// </summary>
    public static string? BuildS115CorrectionLogJson(UtilitySessionLog session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var entries = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var pair in session.Pairs)
        {
            if (pair.ImportAndCorrect.Status == UtilityTrialMeasurementStatus.CompletedHumanTimed
                && pair.ImportAndCorrect.AuthorActiveSeconds is { } seconds
                && IsValidPositiveSeconds(seconds))
            {
                entries[$"{session.ProviderId}:{pair.ImportRegionId}"] = seconds;
            }
        }

        if (entries.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(entries, CorrectionLogJsonOptions);
    }

    public static double? ComputeMedian(IReadOnlyList<double> values)
    {
        if (values is null || values.Count == 0)
        {
            return null;
        }

        var sorted = values.OrderBy(static x => x).ToArray();
        var mid = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[mid]
            : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    private static bool IsValidPositiveSeconds(double? value)
        => value.HasValue && double.IsFinite(value.Value) && value.Value > 0.0;
}
