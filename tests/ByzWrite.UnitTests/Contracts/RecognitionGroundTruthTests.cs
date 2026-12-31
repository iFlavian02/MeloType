using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class RecognitionGroundTruthTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private const string SampleHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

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

    private static RecognitionGroundTruthRecord CreateValidRecord()
    {
        var proposal = new TranscriptionProposal(
            "gt_ref_reg_1",
            ContractVersions.TranscriptionContractVersion,
            Catalog.CatalogVersion,
            "ground-truth-draft",
            "test-extractor",
            hasLeadingContext: true,
            lines:
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            1,
                            new SignId("neume.oligon"),
                            components:
                            [
                                new TranscriptionComponentProposal(
                                    new SignId("fthora.diatonic_ni"),
                                    SemanticRole.AttachedComponent,
                                    AnchorRole.Above,
                                    new BoundingBox(32, 4, 14, 16)),
                            ],
                            lyrics: "Κύ-",
                            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")),
                            bounds: new BoundingBox(30, 10, 26, 20)),
                    ],
                    martyrias:
                    [
                        new TranscriptionMartyriaProposal(
                            0,
                            new SignId("martyria.pa_note"),
                            new SignId("martyria.pa_sign"),
                            PitchDescriptor.Pa,
                            MartyriaRole.SectionOpening,
                            new BoundingBox(4, 10, 18, 28)),
                    ]),
            ]);

        return new RecognitionGroundTruthRecord(
            ContractVersions.RecognitionGroundTruthSchemaVersion,
            "gt_reg_1",
            "reg_1",
            "src_1",
            CorpusSplit.Dev,
            CorpusModality.SyntheticRender,
            CorpusOriginKind.SyntheticGenerated,
            OnlineTransferEligibility.EligibleSynthetic,
            SampleHash,
            120,
            80,
            GroundTruthCoordinateSystem.ImagePixelsTopLeft,
            RecognitionTextNormalizer.PolicyVersion,
            ["ro", "el"],
            proposal,
            auxiliaryBounds:
            [
                new GroundTruthAuxiliaryBound(
                    GroundTruthAuxiliaryKind.Lyrics,
                    0,
                    1,
                    new BoundingBox(30, 42, 24, 16),
                    "Κύ-",
                    "el"),
            ],
            review: new GroundTruthReviewRecord(
                GroundTruthReviewStatus.ReviewedApproved,
                draftAuthor: "draft-tool",
                reviewer: "reviewer-1",
                reviewedUtc: "2027-01-01T00:00:00Z",
                reviewMethod: "ManualVisualOverlayAndCatalogCheck",
                disagreementCount: 0,
                correctionCount: 0,
                corrections: ImmutableArray<GroundTruthReviewCorrection>.Empty));
    }

    [Fact]
    public void TextNormalizer_preserves_romanian_and_polytonic_greek_accents_and_canonicalizes_cedillas()
    {
        // Legacy Romanian cedilla -> comma-below, preserves diacritics & case & hyphen
        Assert.Equal("Și-ați înțeles ă-â Î-Ș-Ț", RecognitionTextNormalizer.NormalizePrimary("Şi\u00AD-aţi\u00A0  înţeles \u200Bă\u2010â Î\u2011Ş-Ţ"));

        // Decomposed NFD polytonic Greek -> NFC preserving all breathings, accents, iota subscripts
        const string nfdGreek = "Κυ\u0301-ρι-ε, ε\u0313-λε\u0301-η-σον τω\u0342\u0345";
        var normalized = RecognitionTextNormalizer.NormalizePrimary(nfdGreek);
        Assert.Equal("Κύ-ρι-ε, ἐ-λέ-η-σον τῷ", normalized);
        Assert.True(RecognitionTextNormalizer.IsPrimaryNormalized(normalized));
        Assert.True(RecognitionTextNormalizer.ArePrimaryEquivalent(nfdGreek, "Κύ-ρι-ε, ἐ-λέ-η-σον τῷ"));

        // Stripping accents must NOT match in primary mode, only in diagnostic-only folded mode
        Assert.False(RecognitionTextNormalizer.ArePrimaryEquivalent("Κύριε", "Κυριε"));
        Assert.True(RecognitionTextNormalizer.DiffersOnlyByDiacriticsOrCase("Κύριε", "Κυριε"));
        Assert.True(RecognitionTextNormalizer.DiffersOnlyByDiacriticsOrCase("știe", "stie"));
        Assert.Equal("κυριε", RecognitionTextNormalizer.NormalizeDiagnosticFolded("Κύριε"));
        Assert.Equal("οσ", RecognitionTextNormalizer.NormalizeDiagnosticFolded("ός"));
    }

    [Fact]
    public void GroundTruth_json_round_trips_and_preserves_structural_equality()
    {
        var original = CreateValidRecord();
        var json = RecognitionGroundTruthJsonCodec.SerializeGroundTruth(original);
        var parsed = RecognitionGroundTruthValidator.ParseAndValidate(json, Catalog, requireReviewedApproval: true);

        Assert.True(parsed.IsSuccess, parsed.IsFailure ? string.Join("; ", parsed.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal(original, parsed.Value);
    }

    [Fact]
    public void Validator_rejects_missing_bounds_out_of_image_unnormalized_lyrics_and_review_failures()
    {
        var baseRecord = CreateValidRecord();

        // Missing bounding box on cluster
        var noBoxProposal = baseRecord.ReferenceProposal with
        {
            Lines =
            [
                baseRecord.ReferenceProposal.Lines[0] with
                {
                    Clusters = [baseRecord.ReferenceProposal.Lines[0].Clusters[0] with { Bounds = null }],
                },
            ],
        };
        Assert.Contains(
            RecognitionGroundTruthValidator.Validate(baseRecord with { ReferenceProposal = noBoxProposal }, Catalog),
            d => d.Code == DiagnosticCodes.GroundTruthMissingBoundingBox);

        // Out-of-image bounding box
        var outOfImageProposal = baseRecord.ReferenceProposal with
        {
            Lines =
            [
                baseRecord.ReferenceProposal.Lines[0] with
                {
                    Clusters = [baseRecord.ReferenceProposal.Lines[0].Clusters[0] with { Bounds = new BoundingBox(110, 10, 30, 20) }],
                },
            ],
        };
        Assert.Contains(
            RecognitionGroundTruthValidator.Validate(baseRecord with { ReferenceProposal = outOfImageProposal }, Catalog),
            d => d.Code == DiagnosticCodes.GroundTruthBoundsOutOfImage);

        // Unnormalized legacy cedilla lyrics
        var cedillaProposal = baseRecord.ReferenceProposal with
        {
            Lines =
            [
                baseRecord.ReferenceProposal.Lines[0] with
                {
                    Clusters = [baseRecord.ReferenceProposal.Lines[0].Clusters[0] with { Lyrics = "şi" }],
                },
            ],
        };
        Assert.Contains(
            RecognitionGroundTruthValidator.Validate(baseRecord with { ReferenceProposal = cedillaProposal }, Catalog),
            d => d.Code == DiagnosticCodes.GroundTruthUnnormalizedLyrics);

        // Unreviewed reference, incomplete review, unresolved disagreement, count mismatch
        var badReview = new GroundTruthReviewRecord(
            GroundTruthReviewStatus.DraftUnreviewed,
            draftAuthor: "draft-tool",
            reviewer: null,
            reviewedUtc: "not-a-date",
            reviewMethod: null,
            disagreementCount: 0,
            correctionCount: 1,
            corrections:
            [
                new GroundTruthReviewCorrection(
                    "c1",
                    GroundTruthDisagreementCategory.Martyria,
                    GroundTruthReviewDisposition.DeferredOpen,
                    0,
                    0,
                    "init",
                    "open",
                    "needs author"),
            ]);
        var reviewDiags = RecognitionGroundTruthValidator.Validate(baseRecord with { Review = badReview }, Catalog, requireReviewedApproval: true);
        Assert.Contains(reviewDiags, d => d.Code == DiagnosticCodes.GroundTruthUnreviewedReference);
        Assert.Contains(reviewDiags, d => d.Code == DiagnosticCodes.GroundTruthIncompleteReview);
        Assert.Contains(reviewDiags, d => d.Code == DiagnosticCodes.GroundTruthUnresolvedDisagreement);
        Assert.Contains(reviewDiags, d => d.Code == DiagnosticCodes.GroundTruthReviewCountMismatch);
    }

    [Fact]
    public void Repository_ground_truth_passes_validation_with_multi_source_modality_language_coverage_and_corrections()
    {
        var repoRoot = FindRepositoryRoot();
        var manifestPath = Path.Combine(repoRoot, "tools", "recognition-lab", "corpus", "manifest.json");
        var manifestResult = RecognitionCorpusJsonCodec.DeserializeManifest(File.ReadAllText(manifestPath));
        Assert.True(manifestResult.IsSuccess);

        var corpusAudit = RecognitionCorpusAuditor.Audit(manifestResult.Value, repoRoot, verifyMaterializedFiles: true);
        Assert.True(corpusAudit.Passed, string.Join("; ", corpusAudit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Message)));

        var gtReport = RecognitionGroundTruthValidator.AuditCorpusGroundTruth(
            manifestResult.Value,
            Catalog,
            repoRoot,
            requireReviewedApproval: true);

        Assert.True(gtReport.Passed, string.Join("; ", gtReport.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => $"{d.Code}: {d.Message}")));
        Assert.True(gtReport.Summary.TotalAnnotatedRegions >= 9);
        Assert.Equal(gtReport.Summary.TotalAnnotatedRegions, gtReport.Summary.ReviewedApprovedRegions);
        Assert.True(gtReport.Summary.BySource.Length >= 3);
        Assert.True(gtReport.Summary.ByModality.Length >= 3);
        Assert.Contains(gtReport.Summary.ByLanguage, l => l.Key == "ro");
        Assert.Contains(gtReport.Summary.ByLanguage, l => l.Key == "el");
        Assert.True(gtReport.Summary.TotalFthoras > 0);
        Assert.True(gtReport.Summary.TotalMartyrias > 0);
        Assert.True(gtReport.Summary.TotalIsonChanges > 0);
        Assert.True(gtReport.Summary.TotalDisagreements > 0);
        Assert.True(gtReport.Summary.TotalCorrections > 0);
    }
}
