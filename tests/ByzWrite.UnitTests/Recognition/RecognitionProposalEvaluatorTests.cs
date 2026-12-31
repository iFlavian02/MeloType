using System.Globalization;
using System.Text;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using Xunit;

namespace ByzWrite.UnitTests.Recognition;

public sealed class RecognitionProposalEvaluatorTests
{
    [Fact]
    public void Schema_and_catalog_valid_but_wrong_proposal_reports_low_correctness()
    {
        var reference = new TranscriptionProposal(
            "req_1", "1.0.0", "1.0.0", "gt", "ref", true,
            [
                new TranscriptionLineProposal(0,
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
                    ]),
            ]);

        var wrong = new TranscriptionProposal(
            "req_1", "1.0.0", "1.0.0", "gemini", "gemini-2.5-flash", true,
            [
                new TranscriptionLineProposal(0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(0, new SignId("neume.oligon"), lyrics: "Ma-"),
                        new TranscriptionClusterProposal(1, new SignId("neume.ison"), lyrics: "ri-"),
                    ]),
            ]);

        var metrics = RecognitionProposalEvaluator.Evaluate(wrong, reference);

        Assert.True(metrics.GroundTruthAvailable);
        Assert.False(metrics.FragmentExactMatch);
        Assert.NotNull(metrics.BaseNeumeSequence);
        Assert.Equal(2, metrics.BaseNeumeSequence.Substitutions);
        Assert.Equal(1.0, metrics.BaseNeumeSequence.ErrorRate);
        Assert.NotNull(metrics.ComponentAttachments);
        Assert.Equal(0.0, metrics.ComponentAttachments.F1);
        Assert.NotNull(metrics.Lyrics);
        Assert.True(metrics.Lyrics.PrimaryCer > 0.0);
        Assert.Equal(0.0, metrics.Lyrics.DiagnosticFoldedCer);
        Assert.Equal(1, metrics.Lyrics.DiacriticOrCaseOnlySyllableDiffs);
    }

    [Fact]
    public void Exact_match_against_repo_ground_truth_scores_perfectly()
    {
        var repoRoot = FindRepoRoot();
        var gtPath = Path.Combine(
            repoRoot,
            "tools", "recognition-lab", "corpus", "ground-truth",
            "reg_synth_val_ro_martyria_ison_01.gt.json");
        var gtResult = RecognitionGroundTruthJsonCodec.DeserializeGroundTruth(File.ReadAllText(gtPath, Encoding.UTF8));
        Assert.True(gtResult.IsSuccess);

        var reference = gtResult.Value.ReferenceProposal;
        var metrics = RecognitionProposalEvaluator.Evaluate(reference, reference);

        Assert.True(metrics.FragmentExactMatch);
        Assert.Equal(0.0, metrics.BaseNeumeSequence!.ErrorRate);
        Assert.Equal(1.0, metrics.ComponentAttachments!.F1);
        Assert.Equal(1.0, metrics.Martyrias!.F1);
        Assert.Equal(1.0, metrics.IsonChanges!.F1);
        Assert.Equal(0.0, metrics.Lyrics!.PrimaryCer);
        Assert.Equal(0, metrics.Lyrics.DiacriticOrCaseOnlySyllableDiffs);
    }

    [Fact]
    public void Run_manifest_round_trip_and_markdown_separate_schema_validity_from_correctness()
    {
        var cfg = new BaselineProviderConfigSnapshot(
            "google-gemini-baseline",
            OnlineApiProtocol.GeminiGenerateContent,
            "generativelanguage.googleapis.com",
            "gemini-2.5-flash",
            "s11.3-v1.0.0",
            "1.0.0",
            "1.0.0",
            "1.0.0",
            0.0,
            8192,
            60.0,
            2,
            new TokenPricingRate(0.30m, 2.50m, 0.075m, "gemini-published-reference"),
            true,
            "ADR-004:unit-test");

        var sample = new BaselineSampleResult(
            "reg_val_01",
            "src_val",
            CorpusSplit.Validation,
            CorpusModality.SyntheticRender,
            ["ro"],
            OnlineTransferEligibility.EligibleSynthetic,
            BaselineSampleStatus.Succeeded,
            transferAttempted: true,
            isSchemaValid: true,
            isCatalogValid: true,
            schemaErrorCount: 0,
            catalogErrorCount: 0,
            attemptCount: 1,
            retryCount: 0,
            elapsedMs: 1200.0,
            httpStatusCode: 200,
            resolvedModelVersion: "gemini-2.5-flash-001",
            tokenUsage: new TokenUsageMetrics(1000, 500, 100, 0, 1600),
            estimatedCostUsd: 0.0018m,
            predictedClusterCount: 4,
            predictedComponentCount: 2,
            predictedMartyriaCount: 1,
            predictedUnknownCount: 0,
            correctness: new SampleCorrectnessMetrics(
                true,
                new SequenceErrorMetrics(4, 4, 1, 0, 0, 0.25, false),
                new PrecisionRecallF1Metrics(2, 2, 1, 0.5, 0.5, 0.5),
                new PrecisionRecallF1Metrics(0, 0, 0, 1.0, 1.0, 1.0),
                new PrecisionRecallF1Metrics(1, 1, 1, 1.0, 1.0, 1.0),
                new PrecisionRecallF1Metrics(1, 1, 1, 1.0, 1.0, 1.0),
                new LyricErrorMetrics(10, 10, 1, 0.1, 0, 0.0, 4, 4, 3, 1),
                false));

        var summary = RecognitionProposalEvaluator.ComputeSummary([sample], 1250.0);
        var manifest = new RecognitionBaselineRunManifest(
            ContractVersions.RecognitionBaselineRunSchemaVersion,
            "s11.3_test_run",
            DateTimeOffset.Parse("2027-01-01T00:00:00Z", CultureInfo.InvariantCulture),
            DateTimeOffset.Parse("2027-01-01T00:00:02Z", CultureInfo.InvariantCulture),
            "byzwrite-recognition-corpus",
            "0.2.0",
            CorpusSplit.Validation,
            BaselineRunStatus.Completed,
            cfg,
            summary,
            [sample],
            ["Synthetic only"]);

        var json = RecognitionBaselineRunJsonCodec.SerializeRunManifest(manifest);
        var deserialized = RecognitionBaselineRunJsonCodec.DeserializeRunManifest(json);
        Assert.True(deserialized.IsSuccess);
        Assert.Equal(manifest, deserialized.Value);

        var md = RecognitionBaselineRunJsonCodec.FormatMarkdownReport(manifest);
        Assert.Contains("Schema Validity vs Transcription Correctness", md, StringComparison.Ordinal);
        Assert.Contains("100.0%", md, StringComparison.Ordinal);
        Assert.Contains("0.0%", md, StringComparison.Ordinal);
        Assert.Contains("accents-preserving NFC", md, StringComparison.Ordinal);
        Assert.DoesNotContain("AIza", md, StringComparison.Ordinal);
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
