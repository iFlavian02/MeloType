using System.Collections.Immutable;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Recognition.Specialized;
using ByzWrite.Infrastructure.Storage;
using Xunit;

namespace ByzWrite.UnitTests.Recognition;

public sealed class RecognitionUtilityTests
{
    [Theory]
    [InlineData("reg_synth_val_ro_martyria_ison_01")]
    [InlineData("reg_synth_val_el_fthora_chromatic_01")]
    [InlineData("reg_synth_val_mixed_ro_el_01")]
    [InlineData("reg_synth_val_ro_rhythm_compound_01")]
    public void Importer_psbook_roundtrip_and_projector_verify_exact_match_for_all_validation_regions(string regionId)
    {
        var repoRoot = FindRepoRoot();
        var catalog = LoadRepoCatalog(repoRoot);
        var reference = LoadGroundTruthProposal(repoRoot, regionId);

        var importedDoc = ImportIntoDocument(reference, catalog);
        using var ms = new MemoryStream();
        var writeResult = PsbookArchiveSerializer.Write(ms, importedDoc, catalog, savedUtc: DateTimeOffset.UtcNow);
        Assert.True(writeResult.IsSuccess);

        ms.Position = 0;
        var readResult = PsbookArchiveSerializer.Read(ms, catalog);
        Assert.True(readResult.IsSuccess);

        var verification = RecognitionUtilityEvaluator.VerifyFinalDocument(readResult.Value.Document, reference, catalog);
        Assert.True(verification.IsVerified);
        Assert.True(verification.IsDocumentCatalogValid);
        Assert.True(verification.MusicalStreamExactMatch);
        Assert.Equal(0.0, verification.BaseNeumeSer);
        Assert.Equal(0.0, verification.PrimaryLyricCer);
        Assert.Equal(0, verification.TotalEditOperationsToGroundTruth);
        Assert.True(verification.QualityGatePassed);
        Assert.Null(verification.FailureSummary);
    }

    [Fact]
    public void VerifyFinalDocument_rejects_quality_degradation_and_unresolved_unknowns()
    {
        var repoRoot = FindRepoRoot();
        var catalog = LoadRepoCatalog(repoRoot);
        var reference = LoadGroundTruthProposal(repoRoot, "reg_synth_val_ro_martyria_ison_01");

        var doc = ImportIntoDocument(reference, catalog);
        var para = doc.Blocks.OfType<FlowParagraph>().First();
        var clusterIdx = para.Inlines.ToList().FindIndex(static n => n is NeumeCluster { Lyrics: not null });
        var cluster = (NeumeCluster)para.Inlines[clusterIdx];

        // 1. Degrade diacritic in Romanian lyric ("Mă-" -> "Ma-")
        var degradedCluster = cluster with { Lyrics = new LyricsAttachment("Ma-") };
        var degradedInlines = para.Inlines.SetItem(clusterIdx, degradedCluster);
        var degradedDoc = doc with { Blocks = doc.Blocks.SetItem(0, para with { Inlines = degradedInlines }) };

        var lyricFail = RecognitionUtilityEvaluator.VerifyFinalDocument(degradedDoc, reference, catalog);
        Assert.False(lyricFail.QualityGatePassed);
        Assert.False(lyricFail.MusicalStreamExactMatch);
        Assert.True(lyricFail.PrimaryLyricCer > 0.0);
        Assert.False(string.IsNullOrWhiteSpace(lyricFail.FailureSummary));

        // 2. Unresolved unknown blocks quality gate even when notation matches
        var unknownFail = RecognitionUtilityEvaluator.VerifyFinalDocument(doc, reference, catalog, unresolvedUnknownCount: 2);
        Assert.False(unknownFail.QualityGatePassed);
        Assert.Equal(2, unknownFail.UnresolvedUnknownCount);
        Assert.Contains("unresolvedUnknowns=2", unknownFail.FailureSummary!, StringComparison.Ordinal);
    }

    [Fact]
    public void EvaluateStudy_blocks_protected_blind_splits_and_flags_non_alternating_order()
    {
        var badSession = BuildSession(
            CorpusSplit.FrozenFinalS14,
            [
                BuildPair("p1", "r1", UtilityTrialOrder.ManualFirst, null, null, null),
                BuildPair("p2", "r2", UtilityTrialOrder.ManualFirst, null, null, null),
            ]);

        var report = RecognitionUtilityEvaluator.EvaluateStudy(badSession);
        Assert.False(report.GatePassed);
        Assert.Contains(report.Diagnostics, static d => d.Code == DiagnosticCodes.CorpusBlindSplitContaminated);
        Assert.Contains(report.Diagnostics, static d => d.Code == DiagnosticCodes.UtilityOrderNotAlternating);
        Assert.Contains(report.Diagnostics, static d => d.Code == DiagnosticCodes.UtilityOrderUnbalanced);
        Assert.False(report.AggregateMetrics.AlternatingOrderValid);
        Assert.False(report.AggregateMetrics.OrderBalanced);
    }

    [Fact]
    public void EvaluateStudy_handles_all_five_gate_outcomes_and_exact_even_median()
    {
        var qualityPass = new UtilityQualityVerification(true, true, true, true, 0, 1, 1, 1, 1, 0, 0, 0, 0, true, null);
        var qualityFail = new UtilityQualityVerification(true, true, false, false, 0.2, 0.8, 1, 0, 1, 0.1, 0.1, 3, 0, false, "SER=20.0%");

        // 1. PendingHumanMeasurement
        var pending = BuildSession(CorpusSplit.Validation, [
            BuildPair("p1", "r1", UtilityTrialOrder.ManualFirst, null, null, null),
            BuildPair("p2", "r2", UtilityTrialOrder.ImportFirst, null, null, null),
        ]);
        var pendingReport = RecognitionUtilityEvaluator.EvaluateStudy(pending);
        Assert.Equal(UtilityGateOutcome.PendingHumanMeasurement, pendingReport.Outcome);
        Assert.False(pendingReport.GatePassed);
        Assert.Null(pendingReport.AggregateMetrics.MedianSavedTimePercent);

        // 2. PassedFullTargetScope (40%, 30%, 50%, 20% -> sorted: 20, 30, 40, 50 -> median = 35.0%)
        var passing = BuildSession(CorpusSplit.Validation, [
            BuildPair("p1", "r1", UtilityTrialOrder.ManualFirst, 100.0, 60.0, qualityPass),   // 40%
            BuildPair("p2", "r2", UtilityTrialOrder.ImportFirst, 100.0, 70.0, qualityPass),   // 30%
            BuildPair("p3", "r3", UtilityTrialOrder.ManualFirst, 100.0, 50.0, qualityPass),   // 50%
            BuildPair("p4", "r4", UtilityTrialOrder.ImportFirst, 100.0, 80.0, qualityPass),   // 20%
        ]);
        var passReport = RecognitionUtilityEvaluator.EvaluateStudy(passing);
        Assert.Equal(UtilityGateOutcome.PassedFullTargetScope, passReport.Outcome);
        Assert.True(passReport.GatePassed);
        Assert.Equal(35.0, passReport.AggregateMetrics.MedianSavedTimePercent!.Value, 3);
        Assert.Equal(45.0, passReport.AggregateMetrics.ManualFirstMedianSavedPercent!.Value, 3);
        Assert.Equal(25.0, passReport.AggregateMetrics.ImportFirstMedianSavedPercent!.Value, 3);

        // 3. MissedTargetResearchRemaining (10%, 20% -> median = 15%)
        var missed = BuildSession(CorpusSplit.Validation, [
            BuildPair("p1", "r1", UtilityTrialOrder.ManualFirst, 100.0, 90.0, qualityPass),
            BuildPair("p2", "r2", UtilityTrialOrder.ImportFirst, 100.0, 80.0, qualityPass),
        ]);
        var missedReport = RecognitionUtilityEvaluator.EvaluateStudy(missed);
        Assert.Equal(UtilityGateOutcome.MissedTargetResearchRemaining, missedReport.Outcome);
        Assert.False(missedReport.GatePassed);

        // 4. MissedTargetNarrowedScopeApproved
        var narrowed = missed with
        {
            AuthorDecision = new AuthorScopeDecision(
                AuthorScopeApprovalStatus.ApprovedNarrowedScope,
                "Clean digital EZ Psaltica snippets only",
                "Saves time on dense lyric passages while remaining research on compound neumes.",
                "author-01",
                DateTimeOffset.UtcNow),
        };
        var narrowedReport = RecognitionUtilityEvaluator.EvaluateStudy(narrowed);
        Assert.Equal(UtilityGateOutcome.MissedTargetNarrowedScopeApproved, narrowedReport.Outcome);
        Assert.True(narrowedReport.GatePassed);

        // 5. FailedQualityVerification (fast but degraded)
        var degraded = BuildSession(CorpusSplit.Validation, [
            BuildPair("p1", "r1", UtilityTrialOrder.ManualFirst, 100.0, 20.0, qualityPass),
            BuildPair("p2", "r2", UtilityTrialOrder.ImportFirst, 100.0, 20.0, qualityFail),
        ]);
        var degradedReport = RecognitionUtilityEvaluator.EvaluateStudy(degraded);
        Assert.Equal(UtilityGateOutcome.FailedQualityVerification, degradedReport.Outcome);
        Assert.False(degradedReport.GatePassed);
        Assert.Contains(degradedReport.Diagnostics, static d => d.Code == DiagnosticCodes.UtilityQualityDegraded);
    }

    [Fact]
    public void JsonCodec_roundtrips_session_and_report_and_rejects_invalid_or_future_version()
    {
        var session = BuildSession(CorpusSplit.Validation, [
            BuildPair("p1", "reg_a", UtilityTrialOrder.ManualFirst, 120.0, 60.0,
                new UtilityQualityVerification(true, true, true, true, 0, 1, 1, 1, 1, 0, 0, 0, 0, true, null)),
        ]);

        var sessionJson = RecognitionUtilityJsonCodec.SerializeSessionLog(session);
        var roundTrippedSession = RecognitionUtilityJsonCodec.DeserializeSessionLog(sessionJson);
        Assert.True(roundTrippedSession.IsSuccess);
        Assert.Equal(session, roundTrippedSession.Value);

        var report = RecognitionUtilityEvaluator.EvaluateStudy(session);
        var reportJson = RecognitionUtilityJsonCodec.SerializeReport(report);
        var roundTrippedReport = RecognitionUtilityJsonCodec.DeserializeReport(reportJson);
        Assert.True(roundTrippedReport.IsSuccess);
        Assert.Equal(report, roundTrippedReport.Value);

        var markdown = RecognitionUtilityJsonCodec.FormatMarkdownReport(report);
        Assert.Contains("# Recognition Utility Gate Report", markdown, StringComparison.Ordinal);
        Assert.Contains("PassedFullTargetScope", markdown, StringComparison.Ordinal);

        var corrLogJson = RecognitionUtilityEvaluator.BuildS115CorrectionLogJson(session);
        Assert.NotNull(corrLogJson);
        Assert.Contains("local-specialized-omr-v1:reg_a", corrLogJson, StringComparison.Ordinal);

        var invalid = RecognitionUtilityJsonCodec.DeserializeReport("{not json");
        Assert.True(invalid.IsFailure);
        Assert.Equal(DiagnosticCodes.UtilityStudyInvalidJson, invalid.Error[0].Code);

        var future = RecognitionUtilityJsonCodec.DeserializeReport("""{"schemaVersion":"2.0.0"}""");
        Assert.True(future.IsFailure);
        Assert.Equal(DiagnosticCodes.UtilityStudyUnsupportedVersion, future.Error[0].Code);
    }

    [Fact]
    public async Task End_to_end_offline_specialized_provider_imports_into_psbook_and_projects_cleanly()
    {
        var repoRoot = FindRepoRoot();
        var catalog = LoadRepoCatalog(repoRoot);
        var profileJson = File.ReadAllText(Path.Combine(repoRoot, "Assets", "notation", "profiles", "ez-psaltica-v1.json"), Encoding.UTF8);
        var profile = NotationFontProfileLoader.LoadFromJson(profileJson).Value;

        using var resolver = new DefaultFontResolver(new FontResolverOptions
        {
            ProfilesDirectory = Path.Combine(repoRoot, "Assets", "notation", "profiles"),
            FontsDirectory = Path.Combine(repoRoot, "Assets", "fonts"),
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            AdditionalFontSearchDirectories = [Path.Combine(repoRoot, "Assets", "fonts", "text")],
        });

        var provider = new SpecializedLocalTranscriptionProvider(catalog, profile, resolver, new SpecializedPipelineOptions());
        var pngPath = Path.Combine(repoRoot, "tools", "recognition-lab", "corpus", "synthetic", "val", "reg_synth_val_ro_martyria_ison_01.png");
        var bytes = File.ReadAllBytes(pngPath);

        var request = new TranscriptionRequest(
            "test_s116_e2e",
            ContractVersions.TranscriptionContractVersion,
            catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, 686, 160),
            "image/png",
            Convert.ToBase64String(bytes),
            ["ro"]);

        var exec = await provider.RecognizeWithTelemetryAsync(
            request,
            OnlineTransferEligibility.EligibleSynthetic,
            TestContext.Current.CancellationToken);
        Assert.True(exec.IsSuccess);
        Assert.NotNull(exec.Proposal);

        var doc = ImportIntoDocument(exec.Proposal!, catalog);
        using var ms = new MemoryStream();
        Assert.True(PsbookArchiveSerializer.Write(ms, doc, catalog, savedUtc: DateTimeOffset.UtcNow).IsSuccess);
        ms.Position = 0;
        var loaded = PsbookArchiveSerializer.Read(ms, catalog);
        Assert.True(loaded.IsSuccess);

        var projected = BookDocumentProposalProjector.Project(loaded.Value.Document, "test_s116_e2e");
        Assert.NotEmpty(projected.Lines);
        Assert.NotEmpty(projected.Lines[0].Clusters);
    }

    private static UtilitySessionLog BuildSession(CorpusSplit split, ImmutableArray<UtilityTrialPairRecord> pairs)
    {
        var now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        return new UtilitySessionLog(
            ContractVersions.RecognitionUtilityStudySchemaVersion,
            "session_test",
            now,
            now,
            "corpus_test",
            "0.2.0",
            "1.0.0",
            "local-specialized-omr-v1",
            "ez-template-structural-ocr-v1",
            split,
            RecognitionUtilityEvaluator.DefaultTargetMedianSavedTimePercent,
            RecognitionUtilityEvaluator.BuildDefaultPrototypeWorkflowGaps(),
            pairs,
            new AuthorScopeDecision(AuthorScopeApprovalStatus.PendingAuthorSessionAndDecision, null, null, null, null));
    }

    private static UtilityTrialPairRecord BuildPair(
        string pairId,
        string regionId,
        UtilityTrialOrder order,
        double? manualSeconds,
        double? importCorrectionSeconds,
        UtilityQualityVerification? quality)
    {
        var manualStatus = manualSeconds.HasValue
            ? UtilityTrialMeasurementStatus.CompletedHumanTimed
            : UtilityTrialMeasurementStatus.PendingHumanSession;
        var importStatus = importCorrectionSeconds.HasValue
            ? UtilityTrialMeasurementStatus.CompletedHumanTimed
            : UtilityTrialMeasurementStatus.PendingHumanSession;

        return new UtilityTrialPairRecord(
            pairId,
            regionId,
            regionId,
            CorpusSplit.Validation,
            CorpusModality.SyntheticRender,
            ["ro"],
            order,
            referenceClusterCount: 7,
            referenceSyllableCount: 7,
            manual: new UtilityConditionMeasurement(
                UtilityConditionKind.ManualEntry, manualStatus, $"{pairId}.manual.psbook",
                null, null, null, null, manualSeconds, manualSeconds, null, null, null, null, quality, "author-01", null),
            importAndCorrect: new UtilityConditionMeasurement(
                UtilityConditionKind.ImportAndCorrect, importStatus, $"{pairId}.import.psbook",
                null, null, null, 0.0, importCorrectionSeconds, importCorrectionSeconds, 9, 0, false, 4, quality, "author-01", null));
    }

    private static BookDocument ImportIntoDocument(TranscriptionProposal proposal, NotationCatalog catalog)
    {
        var doc = BookDocument.CreateBook("Test", defaultFontProfileId: FontProfileId.DefaultEzPsaltica);
        var sectionId = doc.MusicSections[0].Id;
        var paragraph = doc.Blocks.OfType<FlowParagraph>().First();
        var session = new EditorSession(doc, catalog);
        var bookmark = new InsertionBookmark(doc.DocumentId, session.DocumentRevision, paragraph.Id, musicSectionId: sectionId);

        var importer = new TranscriptionImporter();
        var tx = importer.BuildImportTransaction(proposal, bookmark, sectionId, catalog);
        Assert.True(tx.IsSuccess);
        Assert.True(session.ApplyTransaction(tx.Value.Transaction).IsSuccess);
        return session.CurrentSnapshot.Document;
    }

    private static NotationCatalog LoadRepoCatalog(string repoRoot)
    {
        var json = File.ReadAllText(Path.Combine(repoRoot, "Assets", "notation", "catalog-v1.json"), Encoding.UTF8);
        return NotationCatalogLoader.LoadFromJson(json).Value;
    }

    private static TranscriptionProposal LoadGroundTruthProposal(string repoRoot, string regionId)
    {
        var json = File.ReadAllText(
            Path.Combine(repoRoot, "tools", "recognition-lab", "corpus", "ground-truth", $"{regionId}.gt.json"),
            Encoding.UTF8);
        return RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(json).Value.ReferenceProposal;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ByzWrite.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
