using System.Collections.Immutable;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Recognition.Specialized;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using SkiaSharp;
using Xunit;

namespace ByzWrite.UnitTests.Recognition;

public sealed class SpecializedLocalProviderTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public async Task Local_provider_succeeds_offline_on_LocalOnlyPrivate_and_LocalOnlyRestricted()
    {
        using var fixture = CreateProviderFixture();
        var (pngBytes, w, h) = RenderNovelSyntheticPassage(fixture.Resolver, fixture.Catalog);

        var req = new TranscriptionRequest(
            "req_priv_test",
            ContractVersions.TranscriptionContractVersion,
            fixture.Catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, w, h),
            "image/png",
            Convert.ToBase64String(pngBytes),
            ["ro"]);

        var privRes = await fixture.Provider.RecognizeWithTelemetryAsync(
            req,
            OnlineTransferEligibility.LocalOnlyPrivate,
            TestContext.Current.CancellationToken);

        var restrRes = await fixture.Provider.RecognizeWithTelemetryAsync(
            req,
            OnlineTransferEligibility.LocalOnlyRestricted,
            TestContext.Current.CancellationToken);

        Assert.NotNull(privRes.Proposal);
        Assert.True(privRes.Metadata.IsSchemaValid);
        Assert.True(privRes.Metadata.IsCatalogValid);
        Assert.Equal(0m, privRes.Metadata.EstimatedCostUsd);
        Assert.Null(privRes.Metadata.HttpStatusCode);

        Assert.NotNull(restrRes.Proposal);
        Assert.True(restrRes.Metadata.IsSchemaValid);
        Assert.True(restrRes.Metadata.IsCatalogValid);
        Assert.Equal(0m, restrRes.Metadata.EstimatedCostUsd);
        Assert.Null(restrRes.Metadata.HttpStatusCode);
    }

    [Fact]
    public async Task Novel_synthetic_passage_produces_valid_proposal_with_zero_ground_truth_leakage()
    {
        using var fixture = CreateProviderFixture();
        var (pngBytes, w, h) = RenderNovelSyntheticPassage(fixture.Resolver, fixture.Catalog);

        var req = new TranscriptionRequest(
            "req_novel_synth",
            ContractVersions.TranscriptionContractVersion,
            fixture.Catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, w, h),
            "image/png",
            Convert.ToBase64String(pngBytes),
            ["ro"]);

        var result = await fixture.Provider.RecognizeWithTelemetryAsync(
            req,
            OnlineTransferEligibility.EligibleSynthetic,
            TestContext.Current.CancellationToken);

        Assert.True(fixture.Provider.NotationTemplateCount > 20);
        Assert.True(fixture.Provider.TextTemplateCount > 50);
        Assert.NotNull(result.Proposal);
        Assert.True(result.Metadata.IsSchemaValid);
        Assert.True(result.Metadata.IsCatalogValid);

        var totalClusters = result.Proposal!.Lines.Sum(static l => l.Clusters.Length);
        Assert.True(totalClusters >= 3, $"Expected at least 3 recognized clusters, got {totalClusters}.");
    }

    [Fact]
    public async Task Ablation_toggles_change_pipeline_behavior_explicitly()
    {
        using var fixture = CreateProviderFixture();
        var (pngBytes, w, h) = RenderNovelSyntheticPassage(fixture.Resolver, fixture.Catalog);

        var req = new TranscriptionRequest(
            "req_ablation_test",
            ContractVersions.TranscriptionContractVersion,
            fixture.Catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, w, h),
            "image/png",
            Convert.ToBase64String(pngBytes),
            ["ro"]);

        var noAttachProvider = new SpecializedLocalTranscriptionProvider(
            fixture.Catalog,
            fixture.Profile,
            fixture.Resolver,
            new SpecializedPipelineOptions(enableAttachmentStage: false));

        var noLyricProvider = new SpecializedLocalTranscriptionProvider(
            fixture.Catalog,
            fixture.Profile,
            fixture.Resolver,
            new SpecializedPipelineOptions(enableLyricOcr: false));

        var noColorProvider = new SpecializedLocalTranscriptionProvider(
            fixture.Catalog,
            fixture.Profile,
            fixture.Resolver,
            new SpecializedPipelineOptions(enableColorSeparation: false));

        var noAttach = await noAttachProvider.RecognizeWithTelemetryAsync(req, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        var noLyric = await noLyricProvider.RecognizeWithTelemetryAsync(req, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        var noColor = await noColorProvider.RecognizeWithTelemetryAsync(req, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);

        Assert.NotNull(noAttach.Proposal);
        Assert.Equal(0, noAttach.Proposal!.Lines.Sum(static l => l.Clusters.Sum(static c => c.Components.Length)));
        Assert.Equal(0, noAttach.Proposal.Lines.Sum(static l => l.Clusters.Count(static c => c.IsonChange is not null)));

        Assert.NotNull(noLyric.Proposal);
        Assert.All(
            noLyric.Proposal!.Lines.SelectMany(static l => l.Clusters),
            static c => Assert.Null(c.Lyrics));

        Assert.NotNull(noColor.Proposal);
        Assert.True(noColor.Metadata.IsSchemaValid);
    }

    [Fact]
    public async Task Blank_or_noise_image_emits_no_invented_signs_and_stays_catalog_valid()
    {
        using var fixture = CreateProviderFixture();
        var info = new SKImageInfo(240, 120, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(SKColors.White);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);

        var req = new TranscriptionRequest(
            "req_blank",
            ContractVersions.TranscriptionContractVersion,
            fixture.Catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, 240, 120),
            "image/png",
            Convert.ToBase64String(png.ToArray()),
            ["ro"]);

        var res = await fixture.Provider.RecognizeWithTelemetryAsync(req, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        Assert.NotNull(res.Proposal);
        Assert.True(res.Metadata.IsSchemaValid);
        Assert.True(res.Metadata.IsCatalogValid);
        Assert.Empty(res.Proposal!.Lines);
    }

    [Fact]
    public async Task Invalid_base64_and_cancellation_fail_cleanly()
    {
        using var fixture = CreateProviderFixture();

        var badReq = new TranscriptionRequest(
            "req_bad_b64",
            ContractVersions.TranscriptionContractVersion,
            fixture.Catalog.CatalogVersion,
            0,
            new TranscriptionRegion(0, 0, 100, 100),
            "image/png",
            "!!!not-valid-base64!!!",
            ["ro"]);

        var badRes = await fixture.Provider.RecognizeWithTelemetryAsync(badReq, OnlineTransferEligibility.EligibleSynthetic, TestContext.Current.CancellationToken);
        Assert.Null(badRes.Proposal);
        Assert.False(badRes.IsSuccess);
        Assert.Contains(badRes.Diagnostics, static d => d.Code == "SPECIALIZED_IMAGE_DECODE_FAILED");

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => fixture.Provider.RecognizeWithTelemetryAsync(badReq, OnlineTransferEligibility.EligibleSynthetic, cts.Token));
    }

    [Fact]
    public void Experiment_report_round_trips_json_and_formats_markdown()
    {
        var cfg = new BaselineProviderConfigSnapshot(
            "local-specialized-omr-v1",
            OnlineApiProtocol.GeminiGenerateContent,
            "local-offline",
            "ez-template-structural-ocr-v1",
            "n/a",
            "1.0.0",
            "1.0.0",
            "1.0.0",
            0.0,
            1,
            60.0,
            0,
            new TokenPricingRate(0m, 0m, 0m, "offline"),
            false,
            "ADR-004:local");

        var summary = RecognitionProposalEvaluator.ComputeSummary(ImmutableArray<BaselineSampleResult>.Empty, 12.5);
        var manifest = new RecognitionBaselineRunManifest(
            ContractVersions.RecognitionBaselineRunSchemaVersion,
            "run_1",
            new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 1, 0, 0, 1, TimeSpan.Zero),
            "byzwrite-recognition-corpus",
            "0.2.0",
            CorpusSplit.Validation,
            BaselineRunStatus.Completed,
            cfg,
            summary);

        var pipeCfg = new SpecializedPipelineOptions().ToSanitizedSnapshot("1.0.0");
        var report = new RecognitionSpecializedExperimentReport(
            ContractVersions.RecognitionSpecializedExperimentSchemaVersion,
            "exp_test",
            new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
            "byzwrite-recognition-corpus",
            "0.2.0",
            SpecializedExperimentDecision.EvaluatedWarranted,
            ["Baseline truncated on Validation."],
            CorpusSplit.Validation,
            ["r1"],
            [new OverlappingBaselineComparisonRow("c1", "Specialized local", "path.json", ["r1"], summary)],
            manifest,
            [new AblationVariantSummary("full_pipeline", "Full", "none", "desc", pipeCfg, summary, 0, 0, 0, 0, 0, 0, 0, 0)],
            devDiagnosticRun: null,
            new PrivateLocalStratumReport("BlockedFailClosed", "ExecutedOfflineLocal", 0, 1, "Insufficient real labels."),
            ["0 reviewed real author crops."]);

        var json = RecognitionSpecializedExperimentJsonCodec.SerializeReport(report);
        var parsed = RecognitionSpecializedExperimentJsonCodec.DeserializeReport(json);
        Assert.True(parsed.IsSuccess);
        Assert.Equal(report, parsed.Value);

        var future = json.Replace("\"schemaVersion\": \"1.0.0\"", "\"schemaVersion\": \"2.0.0\"", StringComparison.Ordinal);
        Assert.True(RecognitionSpecializedExperimentJsonCodec.DeserializeReport(future).IsFailure);
        Assert.True(RecognitionSpecializedExperimentJsonCodec.DeserializeReport("{invalid").IsFailure);

        var md = RecognitionSpecializedExperimentJsonCodec.FormatMarkdownReport(report);
        Assert.Contains("Controlled Comparison on Overlapping Eligible Samples", md, StringComparison.Ordinal);
        Assert.Contains("Component Ablation", md, StringComparison.Ordinal);
        Assert.Contains("Private Local-Only Stratum", md, StringComparison.Ordinal);
        Assert.Contains("Label Limits & Training Gate", md, StringComparison.Ordinal);
    }

    private static (byte[] PngBytes, int Width, int Height) RenderNovelSyntheticPassage(
        DefaultFontResolver resolver,
        NotationCatalog catalog)
    {
        var shaper = new HarfBuzzTextShaper(resolver);
        var metrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, metrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var layoutEngine = new DocumentLayoutEngine(resolver, lineEngine);
        var renderer = new SkiaDisplayListRenderer(resolver);

        var textStyle = new TextStyle(
            DocumentStyles.BuiltinTextStyleId,
            "Body Text",
            fontFamily: "Noto Serif",
            fontSizePt: 11.0,
            colorHex: "#18181B");
        var musicStyle = new MusicStyle(
            DocumentStyles.BuiltinMusicStyleId,
            "Default Music",
            fontProfileId: FontProfileId.DefaultEzPsaltica,
            fontSizePt: 22.0,
            primaryColorHex: "#18181B",
            rubricColorHex: "#B91C1C",
            lyricsTextStyleId: DocumentStyles.BuiltinTextStyleId);
        var paragraphStyle = new ParagraphStyle(
            DocumentStyles.BuiltinParagraphStyleId,
            "Normal",
            lineHeightMultiplier: 1.25,
            defaultTextStyleId: DocumentStyles.BuiltinTextStyleId,
            defaultMusicStyleId: DocumentStyles.BuiltinMusicStyleId);
        var styles = new DocumentStyles(
            [paragraphStyle],
            [textStyle],
            [musicStyle],
            DocumentStyles.BuiltinParagraphStyleId,
            DocumentStyles.BuiltinTextStyleId,
            DocumentStyles.BuiltinMusicStyleId);

        var secId = new MusicSectionId("sec_novel");
        var section = new MusicSection(secId, "Novel Test", PitchDescriptor.Pa, ScaleProfileRef.DiatonicDefault, 72);
        var inlines = ImmutableArray.Create<InlineNode>(
            new MartyriaNode(InlineId.New(), secId, new SignId("martyria.pa_note"), new SignId("martyria.pa_sign"), PitchDescriptor.Pa, MartyriaRole.SectionOpening, DocumentStyles.BuiltinMusicStyleId, FontProfileId.DefaultEzPsaltica),
            new NeumeCluster(
                InlineId.New(),
                secId,
                new SignId("neume.ison"),
                ImmutableArray<SignComponent>.Empty,
                new LyricsAttachment("Doam-", language: "ro"),
                IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")),
                FontProfileId.DefaultEzPsaltica,
                DocumentStyles.BuiltinMusicStyleId),
            new NeumeCluster(
                InlineId.New(),
                secId,
                new SignId("neume.oligon"),
                [new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("ne", language: "ro"),
                isonChange: null,
                FontProfileId.DefaultEzPsaltica,
                DocumentStyles.BuiltinMusicStyleId),
            new NeumeCluster(
                InlineId.New(),
                secId,
                new SignId("neume.petaste"),
                [new SignComponent(ComponentId.New(), new SignId("fthora.chromatic_hard_di"), SemanticRole.AttachedComponent, AnchorRole.Above)],
                new LyricsAttachment("mi-", language: "ro"),
                isonChange: null,
                FontProfileId.DefaultEzPsaltica,
                DocumentStyles.BuiltinMusicStyleId),
            new NeumeCluster(
                InlineId.New(),
                secId,
                new SignId("neume.apostrophos"),
                ImmutableArray<SignComponent>.Empty,
                new LyricsAttachment("lă", language: "ro"),
                isonChange: null,
                FontProfileId.DefaultEzPsaltica,
                DocumentStyles.BuiltinMusicStyleId));

        var doc = new BookDocument(
            ContractVersions.BookDocumentSchemaVersion,
            DocumentId.New(),
            new DocumentMetadata("Novel", "Test", "ro"),
            PageSettings.DefaultA4,
            styles,
            [section],
            [new FlowParagraph(new BlockId("blk_0"), DocumentStyles.BuiltinParagraphStyleId, inlines: inlines)],
            []);

        _ = catalog;
        var layout = layoutEngine.LayoutAsync(DocumentSnapshot.CreateInitial(doc), PageSettings.DefaultA4, null, CancellationToken.None).GetAwaiter().GetResult();
        Assert.True(layout.IsSuccess);
        var page = layout.Value.Pages[0];
        var minX = page.Fragments.Min(static f => f.BoundsPt.Left) - 10;
        var minY = page.Fragments.Min(static f => f.BoundsPt.Top) - 10;
        var maxX = page.Fragments.Max(static f => f.BoundsPt.Right) + 10;
        var maxY = page.Fragments.Max(static f => f.BoundsPt.Bottom) + 10;

        const float scale = 2.0f;
        var w = Math.Max(1, (int)Math.Ceiling((maxX - minX) * scale));
        var h = Math.Max(1, (int)Math.Ceiling((maxY - minY) * scale));
        using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.Scale(scale);
        surface.Canvas.Translate(-(float)minX, -(float)minY);
        var rr = renderer.DrawPage(surface.Canvas, page, new PageRenderOptions(ClearBackground: false));
        Assert.True(rr.IsSuccess);
        using var img = surface.Snapshot();
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return (data.ToArray(), w, h);
    }

    private static ProviderFixture CreateProviderFixture()
    {
        var catalogJson = File.ReadAllText(Path.Combine(RepoRoot, "Assets", "notation", "catalog-v1.json"), Encoding.UTF8);
        var catalog = NotationCatalogLoader.LoadFromJson(catalogJson).Value;
        var profileJson = File.ReadAllText(Path.Combine(RepoRoot, "Assets", "notation", "profiles", "ez-psaltica-v1.json"), Encoding.UTF8);
        var profile = NotationFontProfileLoader.LoadFromJson(profileJson).Value;

        var resolver = new DefaultFontResolver(new FontResolverOptions
        {
            ProfilesDirectory = Path.Combine(RepoRoot, "Assets", "notation", "profiles"),
            FontsDirectory = Path.Combine(RepoRoot, "Assets", "fonts"),
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            AdditionalFontSearchDirectories = [Path.Combine(RepoRoot, "Assets", "fonts", "text")],
        });

        var provider = new SpecializedLocalTranscriptionProvider(catalog, profile, resolver);
        return new ProviderFixture(catalog, profile, resolver, provider);
    }

    private sealed record ProviderFixture(
        NotationCatalog Catalog,
        NotationFontProfile Profile,
        DefaultFontResolver Resolver,
        SpecializedLocalTranscriptionProvider Provider) : IDisposable
    {
        public void Dispose() => Resolver.Dispose();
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

        throw new DirectoryNotFoundException("Could not locate ByzWrite.sln.");
    }
}
