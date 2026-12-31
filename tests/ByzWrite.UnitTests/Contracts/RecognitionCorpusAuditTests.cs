using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class RecognitionCorpusAuditTests
{
    private const string HashA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string HashB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string HashC = "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc";
    private const string DocHash1 = "1111111111111111111111111111111111111111111111111111111111111111";
    private const string DocHash2 = "2222222222222222222222222222222222222222222222222222222222222222";

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ByzWrite.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate ByzWrite.sln above test output directory.");
    }

    private static CorpusSourceRecord CreateSyntheticSource(
        string id,
        CorpusSplit split,
        string musicFont = "ez-psaltica",
        bool unseenHoldout = false,
        string? docHash = DocHash1)
        => new(
            SourceId: id,
            DisplayName: $"Synthetic {id}",
            Split: split,
            OriginKind: CorpusOriginKind.SyntheticGenerated,
            IntakeStatus: CorpusSourceIntakeStatus.Materialized,
            DefaultOnlineEligibility: OnlineTransferEligibility.EligibleSynthetic,
            MusicFontFamily: musicFont,
            TextFontFamily: "Times New Roman",
            UnseenFontHoldout: unseenHoldout,
            IsReservedForS14FrozenFinal: false,
            Provenance: new CorpusSourceProvenance("Generated in unit test.", "Test Owner"),
            SourceDocumentSha256: docHash,
            SyntheticGeneratorId: "test.synth.gen");

    private static CorpusSourceRecord CreateRealSource(
        string id,
        CorpusSplit split,
        OnlineTransferEligibility eligibility = OnlineTransferEligibility.LocalOnlyPrivate,
        bool reservedS14 = false,
        string? license = null,
        string? transferAuth = null,
        string? docHash = null)
        => new(
            SourceId: id,
            DisplayName: $"Real {id}",
            Split: split,
            OriginKind: reservedS14 ? CorpusOriginKind.RealAuthorScore : CorpusOriginKind.RealPublishedScore,
            IntakeStatus: CorpusSourceIntakeStatus.Materialized,
            DefaultOnlineEligibility: eligibility,
            MusicFontFamily: "real-font-a",
            TextFontFamily: "Noto Serif",
            UnseenFontHoldout: false,
            IsReservedForS14FrozenFinal: reservedS14,
            Provenance: new CorpusSourceProvenance("Real test source.", "Author", license, transferAuth),
            SourceDocumentSha256: docHash);

    private static CorpusRegionRecord CreateRegion(
        string id,
        string sourceId,
        CorpusSplit split,
        string sha256,
        int pageIndex = 0,
        CorpusOriginKind origin = CorpusOriginKind.SyntheticGenerated,
        OnlineTransferEligibility eligibility = OnlineTransferEligibility.EligibleSynthetic,
        CorpusDuplicateStatus dupStatus = CorpusDuplicateStatus.Unique,
        string? dupOf = null,
        string? dupGroup = null,
        string? pHash = null,
        bool usedInTuning = false,
        bool exposedOnline = false,
        string assetPath = "crops/sample.png")
        => new(
            regionId: id,
            sourceId: sourceId,
            pageIndex: pageIndex,
            split: split,
            modality: origin == CorpusOriginKind.SyntheticGenerated ? CorpusModality.SyntheticRender : CorpusModality.PdfDigital,
            originKind: origin,
            onlineEligibility: eligibility,
            assetRelativePath: assetPath,
            contentSha256: sha256,
            cropPixelWidth: 100,
            cropPixelHeight: 60,
            languages: ["ro"],
            categories: [CorpusNotationCategory.SimpleNeumes],
            duplicateStatus: dupStatus,
            duplicateOfRegionId: dupOf,
            duplicateGroupId: dupGroup,
            perceptualHash: pHash,
            usedInTuningOrProbe: usedInTuning,
            exposedToOnlineProvider: exposedOnline);

    private static RecognitionCorpusManifest CreateManifest(
        ImmutableArray<CorpusSourceRecord> sources,
        ImmutableArray<CorpusRegionRecord> regions,
        CorpusProtocolPolicy? protocol = null)
        => new(
            ContractVersions.RecognitionCorpusSchemaVersion,
            "test-corpus",
            "0.1.0",
            ContractVersions.NotationCatalogSchemaVersion,
            protocol ?? CorpusProtocolPolicy.Default,
            sources,
            regions);

    [Fact]
    public void Manifest_json_round_trips_and_preserves_structural_equality()
    {
        var manifest = CreateManifest(
            [CreateSyntheticSource("src_dev", CorpusSplit.Dev)],
            [CreateRegion("reg_1", "src_dev", CorpusSplit.Dev, HashA)]);

        var json = RecognitionCorpusJsonCodec.SerializeManifest(manifest);
        var parsed = RecognitionCorpusJsonCodec.DeserializeManifest(json);

        Assert.True(parsed.IsSuccess, parsed.IsFailure ? string.Join("; ", parsed.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal(manifest, parsed.Value);
    }

    [Fact]
    public void Repository_manifest_passes_audit_and_disk_hash_verification_with_explicit_limitations()
    {
        var repoRoot = FindRepositoryRoot();
        var manifestPath = Path.Combine(repoRoot, "tools", "recognition-lab", "corpus", "manifest.json");
        Assert.True(File.Exists(manifestPath), $"Missing corpus manifest at '{manifestPath}'.");

        var json = File.ReadAllText(manifestPath);
        var result = RecognitionCorpusAuditor.ParseAndAudit(json, repoRoot, verifyMaterializedFiles: true);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(d => d.Message)) : string.Empty);
        var report = result.Value;

        Assert.True(report.Passed, string.Join("; ", report.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => $"{d.Code}: {d.Message}")));
        Assert.Equal(0, report.Summary.ErrorCount);
        Assert.True(report.Summary.ReservedS14Sources >= 2);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusBelowTargetSize);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusMissingRealSources);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusInsufficientFontDiversity);
    }

    [Fact]
    public void OnlineTransferEligibility_fails_closed_for_private_restricted_and_unknown_values()
    {
        Assert.False(OnlineTransferEligibility.LocalOnlyPrivate.IsOnlineTransferPermitted());
        Assert.False(OnlineTransferEligibility.LocalOnlyRestricted.IsOnlineTransferPermitted());
        Assert.True(OnlineTransferEligibility.EligibleSynthetic.IsOnlineTransferPermitted());
        Assert.True(OnlineTransferEligibility.EligiblePublishedExplicit.IsOnlineTransferPermitted());
        Assert.False(((OnlineTransferEligibility)99).IsOnlineTransferPermitted());
        Assert.Equal(-1, ((OnlineTransferEligibility)99).GetPermissivenessRank());
    }

    [Fact]
    public void Audit_detects_source_split_leak_by_source_id_and_by_shared_document_sha256()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_dev", CorpusSplit.Dev, docHash: DocHash1),
                CreateSyntheticSource("src_val", CorpusSplit.Validation, docHash: DocHash1),
            ],
            [
                CreateRegion("reg_1", "src_dev", CorpusSplit.Dev, HashA),
                CreateRegion("reg_2", "src_dev", CorpusSplit.Validation, HashB),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusRegionSplitMismatch);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusSourceSplitLeak);
    }

    [Fact]
    public void Audit_detects_shared_page_split_leak()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_dev", CorpusSplit.Dev, docHash: DocHash1),
                CreateSyntheticSource("src_val", CorpusSplit.Validation, docHash: DocHash1),
            ],
            [
                CreateRegion("reg_1", "src_dev", CorpusSplit.Dev, HashA, pageIndex: 3),
                CreateRegion("reg_2", "src_val", CorpusSplit.Validation, HashB, pageIndex: 3),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusPageSplitLeak);
    }

    [Fact]
    public void Audit_detects_exact_and_near_duplicates_across_splits_and_unlabeled_same_split_duplicates()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_dev", CorpusSplit.Dev, docHash: DocHash1),
                CreateSyntheticSource("src_val", CorpusSplit.Validation, docHash: DocHash2),
            ],
            [
                CreateRegion("reg_1", "src_dev", CorpusSplit.Dev, HashA, pHash: "phash_1"),
                CreateRegion("reg_2", "src_val", CorpusSplit.Validation, HashA, pHash: "phash_1"),
                CreateRegion("reg_3", "src_dev", CorpusSplit.Dev, HashC, pageIndex: 1),
                CreateRegion("reg_4", "src_dev", CorpusSplit.Dev, HashC, pageIndex: 2),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusDuplicateAcrossSplits);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusNearDuplicateAcrossSplits);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusUnlabeledDuplicate);
    }

    [Fact]
    public void Audit_detects_adr004_eligibility_escalation_missing_authorization_origin_mismatch_and_unauthorized_exposure()
    {
        var manifest = CreateManifest(
            [
                CreateRealSource("src_private", CorpusSplit.Dev, OnlineTransferEligibility.LocalOnlyPrivate),
                CreateRealSource("src_pub_no_auth", CorpusSplit.Validation, OnlineTransferEligibility.EligiblePublishedExplicit),
                CreateSyntheticSource("src_synth", CorpusSplit.Quarantined, docHash: DocHash2),
            ],
            [
                CreateRegion(
                    "reg_esc",
                    "src_private",
                    CorpusSplit.Dev,
                    HashA,
                    origin: CorpusOriginKind.RealPublishedScore,
                    eligibility: OnlineTransferEligibility.EligibleSynthetic,
                    exposedOnline: false),
                CreateRegion(
                    "reg_no_auth",
                    "src_pub_no_auth",
                    CorpusSplit.Validation,
                    HashB,
                    origin: CorpusOriginKind.RealPublishedScore,
                    eligibility: OnlineTransferEligibility.EligiblePublishedExplicit),
                CreateRegion(
                    "reg_exposed",
                    "src_private",
                    CorpusSplit.Dev,
                    HashC,
                    origin: CorpusOriginKind.RealPublishedScore,
                    eligibility: OnlineTransferEligibility.LocalOnlyPrivate,
                    exposedOnline: true),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusEligibilityEscalation);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusEligibilityOriginMismatch);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusMissingTransferAuthorization);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusUnauthorizedOnlineExposure);
    }

    [Fact]
    public void FilterOnlineEligibleRegions_excludes_local_only_and_unauthorized_regions()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_synth", CorpusSplit.Dev, docHash: DocHash1),
                CreateRealSource("src_private", CorpusSplit.Dev, OnlineTransferEligibility.LocalOnlyPrivate, docHash: DocHash2),
                CreateRealSource("src_pub_unauth", CorpusSplit.Validation, OnlineTransferEligibility.EligiblePublishedExplicit),
                CreateRealSource("src_pub_auth", CorpusSplit.Validation, OnlineTransferEligibility.EligiblePublishedExplicit, license: "CC-BY-4.0", transferAuth: "AUTH-001"),
            ],
            [
                CreateRegion("reg_synth", "src_synth", CorpusSplit.Dev, HashA, origin: CorpusOriginKind.SyntheticGenerated, eligibility: OnlineTransferEligibility.EligibleSynthetic),
                CreateRegion("reg_priv", "src_private", CorpusSplit.Dev, HashB, origin: CorpusOriginKind.RealPublishedScore, eligibility: OnlineTransferEligibility.LocalOnlyPrivate),
                CreateRegion("reg_unauth", "src_pub_unauth", CorpusSplit.Validation, HashC, origin: CorpusOriginKind.RealPublishedScore, eligibility: OnlineTransferEligibility.EligiblePublishedExplicit),
                CreateRegion("reg_auth", "src_pub_auth", CorpusSplit.Validation, "dddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddd", origin: CorpusOriginKind.RealPublishedScore, eligibility: OnlineTransferEligibility.EligiblePublishedExplicit),
            ]);

        var eligible = RecognitionCorpusAuditor.FilterOnlineEligibleRegions(manifest);

        Assert.Equal(["reg_synth", "reg_auth"], eligible.Select(static r => r.RegionId).ToArray());
    }

    [Fact]
    public void Audit_detects_unseen_font_leak_when_holdout_font_appears_in_dev()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_dev", CorpusSplit.Dev, musicFont: "EZ-Psaltica", docHash: DocHash1),
                CreateSyntheticSource("src_val_holdout", CorpusSplit.Validation, musicFont: "ez-psaltica", unseenHoldout: true, docHash: DocHash2),
            ],
            [
                CreateRegion("reg_1", "src_dev", CorpusSplit.Dev, HashA),
                CreateRegion("reg_2", "src_val_holdout", CorpusSplit.Validation, HashB),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusUnseenFontLeak);
    }

    [Fact]
    public void Audit_detects_frozen_s14_and_blind_test_contamination_and_warns_on_synthetic_in_test()
    {
        var manifest = CreateManifest(
            [
                CreateSyntheticSource("src_frozen_synth", CorpusSplit.FrozenFinalS14, docHash: DocHash1),
                CreateSyntheticSource("src_test_synth", CorpusSplit.Test, docHash: DocHash2),
            ],
            [
                CreateRegion("reg_frozen", "src_frozen_synth", CorpusSplit.FrozenFinalS14, HashA, usedInTuning: true, exposedOnline: true),
                CreateRegion("reg_test", "src_test_synth", CorpusSplit.Test, HashB, usedInTuning: true),
            ]);

        var report = RecognitionCorpusAuditor.Audit(manifest);

        Assert.False(report.Passed);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusFrozenSplitContaminated);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusBlindSplitContaminated);
        Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusSyntheticInTestSplit && d.Severity == DiagnosticSeverity.Warning);
    }

    [Fact]
    public void Audit_verifies_materialized_files_rejecting_missing_tampered_and_path_traversal_assets()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-corpus-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var samplePath = Path.Combine(tempRoot, "ok.png");
            File.WriteAllBytes(samplePath, [1, 2, 3, 4]);

            var manifest = CreateManifest(
                [CreateSyntheticSource("src_dev", CorpusSplit.Dev)],
                [
                    CreateRegion("reg_tampered", "src_dev", CorpusSplit.Dev, HashA, pageIndex: 0, assetPath: "ok.png"),
                    CreateRegion("reg_missing", "src_dev", CorpusSplit.Dev, HashB, pageIndex: 1, assetPath: "missing.png"),
                    CreateRegion("reg_escape", "src_dev", CorpusSplit.Dev, HashC, pageIndex: 2, assetPath: "../outside.png"),
                ]);

            var report = RecognitionCorpusAuditor.Audit(manifest, tempRoot, verifyMaterializedFiles: true);

            Assert.False(report.Passed);
            Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusAssetHashMismatch && d.SourceId == "reg_tampered");
            Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusMissingAssetFile && d.SourceId == "reg_missing");
            Assert.Contains(report.Diagnostics, d => d.Code == DiagnosticCodes.CorpusMissingAssetFile && d.SourceId == "reg_escape");
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
}
