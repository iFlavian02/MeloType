using System.Collections.Immutable;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using Xunit;

namespace ByzWrite.UnitTests.Recognition;

public sealed class RecognitionComparisonTests
{
    [Fact]
    public void EvaluateDetailedSample_computes_category_relation_and_correction_effort()
    {
        var catalog = LoadRepoCatalog();

        var reference = new TranscriptionProposal(
            "req_cmp_1", "1.0.0", "1.0.0", "gt", "ref", true,
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            0,
                            new SignId("neume.ison"),
                            components: [new TranscriptionComponentProposal(new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: "Mă-",
                            isonChange: new IsonChange(IsonChangeKind.Set, new PitchDescriptor("Pa", 0), new SignId("ison.pa"))),
                        new TranscriptionClusterProposal(
                            1,
                            new SignId("neume.oligon"),
                            lyrics: "ri-"),
                    ],
                    martyrias:
                    [
                        new TranscriptionMartyriaProposal(
                            0,
                            new SignId("martyria.pa"),
                            ModeSignId: null,
                            new PitchDescriptor("Pa", 0),
                            MartyriaRole.SectionOpening),
                    ]),
            ]);

        var predicted = new TranscriptionProposal(
            "req_cmp_1", "1.0.0", "1.0.0", "local", "test", true,
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            0,
                            new SignId("neume.ison"),
                            components: [new TranscriptionComponentProposal(new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                            lyrics: "Ma-",
                            isonChange: new IsonChange(IsonChangeKind.Set, new PitchDescriptor("Pa", 0), new SignId("ison.pa"))),
                        new TranscriptionClusterProposal(
                            1,
                            new SignId("neume.apostrophos"),
                            lyrics: "ri-"),
                    ]),
            ],
            unknowns: [new TranscriptionUnknown("unclear", new BoundingBox(0, 0, 10, 10), "u1")]);

        var eval = RecognitionComparisonEvaluator.EvaluateDetailedSample(
            "reg_1", "src_1", CorpusSplit.Validation, CorpusModality.SyntheticRender,
            ["ro"], OnlineTransferEligibility.EligibleSynthetic, "ez-psaltica",
            BaselineSampleStatus.Succeeded, true, true, true, 120.0, 0.0m,
            predicted, reference, catalog);

        Assert.True(eval.Correctness.GroundTruthAvailable);
        Assert.Equal(1, eval.CorrectionEffort.BaseNeumeSubstitutions);
        Assert.Equal(0, eval.CorrectionEffort.ComponentEdits);
        Assert.Equal(1, eval.CorrectionEffort.MartyriaEdits);
        Assert.Equal(0, eval.CorrectionEffort.IsonEdits);
        Assert.Equal(2, eval.CorrectionEffort.LyricSyllableEdits);
        Assert.Equal(1, eval.CorrectionEffort.UnknownReviewItems);
        Assert.Equal(5, eval.CorrectionEffort.TotalEditOperations);
        Assert.Equal(CorrectionTimeSource.AnalyticalEditProxyPendingS116, eval.CorrectionEffort.TimeSource);
        Assert.Equal(
            RecognitionComparisonEvaluator.ProxySecondsPerBaseNeumeEdit
            + RecognitionComparisonEvaluator.ProxySecondsPerMartyriaEdit
            + (2 * RecognitionComparisonEvaluator.ProxySecondsPerLyricSyllableEdit)
            + RecognitionComparisonEvaluator.ProxySecondsPerUnknownReviewItem,
            eval.CorrectionEffort.EstimatedCorrectionTimeProxySeconds);

        var intervalCat = eval.CategoryMetrics.First(static c => c.Category == SignCategory.IntervalBase);
        Assert.True(intervalCat.IsObserved);
        Assert.Equal(2, intervalCat.ReferenceCount);
        Assert.Equal(1, intervalCat.TruePositives);

        var allRel = eval.RelationMetrics.First(static r => r.RelationKind == RecognitionComparisonEvaluator.RelationAll);
        Assert.Equal(5, allRel.ReferenceCount);
        Assert.Equal(4, allRel.HypothesisCount);
        Assert.Equal(3, allRel.TruePositives);
    }

    [Fact]
    public void EvaluateDetailedSample_marks_unusable_proposal_as_none_with_null_proxy_time()
    {
        var catalog = LoadRepoCatalog();
        var eval = RecognitionComparisonEvaluator.EvaluateDetailedSample(
            "reg_fail", "src_1", CorpusSplit.Validation, CorpusModality.ClipboardSnippet,
            ["ro", "el"], OnlineTransferEligibility.EligibleSynthetic, "ez-psaltica",
            BaselineSampleStatus.FailedResponseFormat, true, false, false, 5000.0, null,
            predicted: null, reference: null, catalog);

        Assert.False(eval.Correctness.GroundTruthAvailable);
        Assert.Empty(eval.CategoryMetrics);
        Assert.Empty(eval.RelationMetrics);
        Assert.Equal(CorrectionTimeSource.NoneUnusableProposal, eval.CorrectionEffort.TimeSource);
        Assert.Null(eval.CorrectionEffort.EstimatedCorrectionTimeProxySeconds);
        Assert.Null(eval.CorrectionEffort.MeasuredHumanCorrectionTimeSeconds);
    }

    [Fact]
    public void ComputeSpecialFeatureCoverage_returns_null_recall_when_reference_count_is_zero()
    {
        var catalog = LoadRepoCatalog();
        var reference = new TranscriptionProposal(
            "req_cov", "1.0.0", "1.0.0", "gt", "ref", true,
            [
                new TranscriptionLineProposal(
                    0,
                    clusters: [new TranscriptionClusterProposal(0, new SignId("neume.ison"))]),
            ]);

        var sample = RecognitionComparisonEvaluator.EvaluateDetailedSample(
            "reg_cov", "src_1", CorpusSplit.Validation, CorpusModality.SyntheticRender,
            ["el"], OnlineTransferEligibility.EligibleSynthetic, "ez-psaltica",
            BaselineSampleStatus.Succeeded, true, true, true, 50.0, 0.0m,
            reference, reference, catalog);

        var coverage = RecognitionComparisonEvaluator.ComputeSpecialFeatureCoverage([sample], catalog);
        Assert.Equal(3, coverage.Length);

        var ison = coverage.First(static f => f.FeatureName == "Ison");
        Assert.Null(ison.RecallCoverage);
        Assert.True(ison.CatalogSignCount > 0);
        Assert.True(ison.CatalogTargetV1Count > 0);
    }

    [Fact]
    public void BuildModalityAndLanguageStrata_always_emit_zero_count_rows()
    {
        var modalityStrata = RecognitionComparisonEvaluator.BuildModalityStrata([], []);
        Assert.Equal(
            ["PdfDigital", "PdfScanned", "Photo", "ClipboardSnippet", "SyntheticRender"],
            modalityStrata.Select(static r => r.StratumKey).ToArray());
        Assert.All(modalityStrata, static r =>
        {
            Assert.Equal(0, r.SplitTargetRegionCount);
            Assert.Equal("NotMeasured_ZeroSamplesInSplit", r.StatusNote);
        });

        var languageStrata = RecognitionComparisonEvaluator.BuildLanguageStrata([], []);
        Assert.Equal(["ro", "el", "ro+el"], languageStrata.Select(static r => r.StratumKey).ToArray());
        Assert.All(languageStrata, static r => Assert.Equal("NotMeasured_ZeroSamplesInSplit", r.StatusNote));
    }

    [Fact]
    public void ValidateComparableSplit_blocks_protected_splits_and_mismatched_regions()
    {
        var frozen = RecognitionComparisonEvaluator.ValidateComparableSplit(CorpusSplit.FrozenFinalS14, ["a"], ["a"]);
        Assert.Contains(frozen, static d => d.Code == DiagnosticCodes.CorpusBlindSplitContaminated);

        var blindTest = RecognitionComparisonEvaluator.ValidateComparableSplit(CorpusSplit.Test, ["a"], ["a"]);
        Assert.Contains(blindTest, static d => d.Code == DiagnosticCodes.CorpusBlindSplitContaminated);

        var mismatch = RecognitionComparisonEvaluator.ValidateComparableSplit(CorpusSplit.Validation, ["a", "b"], ["a", "c"]);
        Assert.Contains(mismatch, static d => d.Code == DiagnosticCodes.ComparisonNonComparableSplit);

        var match = RecognitionComparisonEvaluator.ValidateComparableSplit(CorpusSplit.Validation, ["a", "b"], ["b", "a"]);
        Assert.Empty(match);
    }

    [Fact]
    public void Repo_s115_comparison_report_round_trips_and_contains_required_sections_without_secrets()
    {
        var repoRoot = FindRepoRoot();
        var jsonPath = Path.Combine(repoRoot, "tools", "recognition-lab", "reports", "s11.5-provider-comparison.json");
        var mdPath = Path.Combine(repoRoot, "tools", "recognition-lab", "reports", "s11.5-provider-comparison.md");
        var adrPath = Path.Combine(repoRoot, "docs", "adr", "recognition-provider.md");

        Assert.True(File.Exists(jsonPath));
        Assert.True(File.Exists(mdPath));
        Assert.True(File.Exists(adrPath));

        var rawJson = File.ReadAllText(jsonPath, Encoding.UTF8);
        var parsed = RecognitionComparisonJsonCodec.DeserializeReport(rawJson);
        Assert.True(parsed.IsSuccess);

        var report = parsed.Value;
        Assert.Equal("ConditionalPendingS11_6", report.DecisionSummary.DecisionStatus);
        Assert.Equal(2, report.ComparableComparisons.Length);
        Assert.True(report.ComparableComparisons[0].IsFullSplit);
        Assert.False(report.ComparableComparisons[1].IsFullSplit);

        var roundTripped = RecognitionComparisonJsonCodec.DeserializeReport(
            RecognitionComparisonJsonCodec.SerializeReport(report));
        Assert.True(roundTripped.IsSuccess);
        Assert.Equal(report, roundTripped.Value);

        var md = RecognitionComparisonJsonCodec.FormatMarkdownReport(report);
        Assert.Contains("PdfScanned", md, StringComparison.Ordinal);
        Assert.Contains("Photo", md, StringComparison.Ordinal);
        Assert.Contains("Pending S11.6", md, StringComparison.Ordinal);
        Assert.Contains("docs/adr/recognition-provider.md", md, StringComparison.Ordinal);
        Assert.DoesNotContain("AIza", rawJson, StringComparison.Ordinal);
        Assert.DoesNotContain("private-local", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("TEST OXIA", rawJson, StringComparison.OrdinalIgnoreCase);
    }

    private static NotationCatalog LoadRepoCatalog()
    {
        var catalogPath = Path.Combine(FindRepoRoot(), "Assets", "notation", "catalog-v1.json");
        var result = NotationCatalogLoader.LoadFromJson(File.ReadAllText(catalogPath, Encoding.UTF8));
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static string FindRepoRoot()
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

        throw new InvalidOperationException("Could not locate repository root (ByzWrite.sln).");
    }
}
