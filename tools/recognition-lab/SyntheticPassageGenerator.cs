using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using SkiaSharp;

namespace ByzWrite.RecognitionLab;

internal sealed record GeneratedRegionArtifact(
    string RegionId,
    string SourceId,
    CorpusSplit Split,
    CorpusModality Modality,
    string AssetRelativePath,
    string ContentSha256,
    int PixelWidth,
    int PixelHeight,
    ImmutableArray<string> Languages,
    ImmutableArray<CorpusNotationCategory> Categories,
    string DraftGroundTruthPath);

internal static class SyntheticPassageGenerator
{
    private const float RenderScale = 2.0f; // 144 DPI crisp PNGs (2 px per pt)
    private const double CropPaddingPt = 10.0;
    private const double SnippetCropPaddingPt = 6.0;

    private static readonly MusicSectionId SecId = new("sec_main");
    private static readonly StyleId BodyParagraphStyleId = DocumentStyles.BuiltinParagraphStyleId;
    private static readonly StyleId BodyTextStyleId = DocumentStyles.BuiltinTextStyleId;
    private static readonly StyleId MusicStyleId = DocumentStyles.BuiltinMusicStyleId;

    public static ImmutableArray<GeneratedRegionArtifact> GenerateAll(string repoRoot, string draftsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(draftsDirectory);

        Directory.CreateDirectory(draftsDirectory);

        var catalogPath = Path.Combine(repoRoot, "Assets", "notation", "catalog-v1.json");
        var catalogResult = NotationCatalogLoader.LoadFromJson(File.ReadAllText(catalogPath, Encoding.UTF8));
        if (catalogResult.IsFailure)
        {
            throw new InvalidOperationException($"Failed to load catalog: {string.Join("; ", catalogResult.Error.Select(d => d.Message))}");
        }

        var catalog = catalogResult.Value;

        var fontOptions = new FontResolverOptions
        {
            ProfilesDirectory = Path.Combine(repoRoot, "Assets", "notation", "profiles"),
            FontsDirectory = Path.Combine(repoRoot, "Assets", "fonts"),
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            AdditionalFontSearchDirectories = [Path.Combine(repoRoot, "Assets", "fonts", "text")],
        };

        var resolver = new DefaultFontResolver(fontOptions);
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var layoutEngine = new DocumentLayoutEngine(resolver, lineEngine);
        var renderer = new SkiaDisplayListRenderer(resolver);

        var specs = BuildPassageSpecs();
        var artifacts = ImmutableArray.CreateBuilder<GeneratedRegionArtifact>(specs.Length);

        foreach (var spec in specs)
        {
            var artifact = RenderPassage(spec, catalog, layoutEngine, renderer, repoRoot, draftsDirectory);
            artifacts.Add(artifact);
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"Generated {artifact.RegionId} | {artifact.Split} | {artifact.Modality} | {artifact.PixelWidth}x{artifact.PixelHeight} | sha256={artifact.ContentSha256[..12]}..."));
        }

        // Also generate draft ground truth JSONs for existing S00.2 probe & PDFium rasterization
        GenerateProbeDrafts(repoRoot, draftsDirectory);

        return artifacts.ToImmutable();
    }

    private static GeneratedRegionArtifact RenderPassage(
        PassageSpec spec,
        NotationCatalog catalog,
        DocumentLayoutEngine layoutEngine,
        SkiaDisplayListRenderer renderer,
        string repoRoot,
        string draftsDirectory)
    {
        var styles = CreateStyles();
        var section = new MusicSection(SecId, spec.Title, PitchDescriptor.Pa, ScaleProfileRef.DiatonicDefault, tempoBpm: 72);
        var blocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        for (var i = 0; i < spec.Paragraphs.Length; i++)
        {
            blocks.Add(new FlowParagraph(
                new BlockId($"blk_{i}"),
                BodyParagraphStyleId,
                inlines: spec.Paragraphs[i]));
        }

        var pageSettings = PageSettings.DefaultA4;

        var document = new BookDocument(
            ContractVersions.BookDocumentSchemaVersion,
            DocumentId.New(),
            new DocumentMetadata(title: spec.Title, author: "ByzWrite Recognition Lab", primaryLanguage: spec.Languages[0]),
            pageSettings,
            styles,
            [section],
            blocks.ToImmutable(),
            []);

        var validation = DocumentValidator.Validate(document, catalog);
        var errors = validation.Where(static d => d.Severity == DiagnosticSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Generated passage '{spec.RegionId}' failed DocumentValidator: {string.Join("; ", errors.Select(d => $"{d.Code}: {d.Message}"))}");
        }

        var snapshot = DocumentSnapshot.CreateInitial(document);
        var layoutResult = layoutEngine.LayoutAsync(snapshot, pageSettings, null, CancellationToken.None).GetAwaiter().GetResult();
        if (layoutResult.IsFailure || layoutResult.Value.Pages.IsEmpty)
        {
            throw new InvalidOperationException($"Layout failed for '{spec.RegionId}'.");
        }

        var page = layoutResult.Value.Pages[0];
        var contentBounds = ComputeTightContentBounds(page);
        var padPt = spec.Modality == CorpusModality.ClipboardSnippet ? SnippetCropPaddingPt : CropPaddingPt;

        var cropLeftPt = Math.Max(0.0, contentBounds.Left - padPt);
        var cropTopPt = Math.Max(0.0, contentBounds.Top - padPt);
        var cropWidthPt = Math.Min(page.SizePt.Width - cropLeftPt, contentBounds.Width + (2.0 * padPt));
        var cropHeightPt = Math.Min(page.SizePt.Height - cropTopPt, contentBounds.Height + (2.0 * padPt));

        var pixelWidth = Math.Max(1, (int)Math.Ceiling(cropWidthPt * RenderScale));
        var pixelHeight = Math.Max(1, (int)Math.Ceiling(cropHeightPt * RenderScale));

        var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        canvas.Scale(RenderScale);
        canvas.Translate(-(float)cropLeftPt, -(float)cropTopPt);

        var renderResult = renderer.DrawPage(
            canvas,
            page,
            new PageRenderOptions(
                ClearBackground: false,
                DrawPageBorder: false,
                DrawContentMarginGuide: false,
                DrawBaselineGuides: false));
        if (renderResult.IsFailure)
        {
            throw new InvalidOperationException($"Render failed for '{spec.RegionId}': {renderResult.Error.Message}");
        }

        var assetAbsPath = Path.Combine(repoRoot, spec.AssetRelativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(assetAbsPath)!);

        using var image = surface.Snapshot();
        using var pngData = image.Encode(SKEncodedImageFormat.Png, 100);
        var pngBytes = pngData.ToArray();
        File.WriteAllBytes(assetAbsPath, pngBytes);
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(pngBytes));

        // Build draft proposal and auxiliary bounds in cropped pixel coordinates
        var nodeLookup = document.Blocks
            .OfType<FlowParagraph>()
            .SelectMany(static p => p.Inlines)
            .ToDictionary(static n => n.Id);

        var lineGroups = page.Fragments
            .Where(static f => f.Kind is LineFragmentKind.NeumeCluster or LineFragmentKind.Martyria or LineFragmentKind.TextRun)
            .GroupBy(static f => f.LineIndex >= 0 ? f.LineIndex : 0)
            .OrderBy(static g => g.Key)
            .ToList();

        var linesBuilder = ImmutableArray.CreateBuilder<TranscriptionLineProposal>(lineGroups.Count);
        var auxBuilder = ImmutableArray.CreateBuilder<GroundTruthAuxiliaryBound>();

        for (var outLineIdx = 0; outLineIdx < lineGroups.Count; outLineIdx++)
        {
            var fragments = lineGroups[outLineIdx].OrderBy(static f => f.OriginPt.X).ToList();
            var clustersBuilder = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            var martyriasBuilder = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
            var orderIndex = 0;

            foreach (var fragment in fragments)
            {
                if (!nodeLookup.TryGetValue(fragment.InlineId, out var node))
                {
                    continue;
                }

                switch (node)
                {
                    case MartyriaNode mNode:
                    {
                        var mBounds = ToClampedPixelBox(fragment.CoreBoundsPt, cropLeftPt, cropTopPt, pixelWidth, pixelHeight);
                        martyriasBuilder.Add(new TranscriptionMartyriaProposal(
                            orderIndex,
                            mNode.NoteSignId,
                            mNode.ModeSignId,
                            mNode.TargetPitch,
                            mNode.MusicalRole,
                            mBounds));
                        orderIndex++;
                        break;
                    }

                    case NeumeCluster cNode:
                    {
                        var compLookup = cNode.Components.ToDictionary(static c => c.Id);
                        var compProposals = ImmutableArray.CreateBuilder<TranscriptionComponentProposal>();
                        foreach (var compBox in fragment.Components)
                        {
                            if (!compLookup.TryGetValue(compBox.ComponentId, out var compNode))
                            {
                                continue;
                            }

                            compProposals.Add(new TranscriptionComponentProposal(
                                compNode.SignId,
                                compNode.SemanticRole,
                                compNode.AnchorRole,
                                ToClampedPixelBox(compBox.BoundsPt, cropLeftPt, cropTopPt, pixelWidth, pixelHeight)));
                        }

                        var normalizedLyrics = cNode.Lyrics is null
                            ? null
                            : RecognitionTextNormalizer.NormalizePrimary(cNode.Lyrics.Text);

                        var clusterBounds = ToClampedPixelBox(fragment.CoreBoundsPt, cropLeftPt, cropTopPt, pixelWidth, pixelHeight);
                        clustersBuilder.Add(new TranscriptionClusterProposal(
                            orderIndex,
                            cNode.BaseSignId,
                            compProposals.ToImmutable(),
                            normalizedLyrics,
                            cNode.IsonChange,
                            clusterBounds));

                        if (fragment.LyricsBoundsPt is { } lyrRect && normalizedLyrics is not null)
                        {
                            auxBuilder.Add(new GroundTruthAuxiliaryBound(
                                GroundTruthAuxiliaryKind.Lyrics,
                                outLineIdx,
                                orderIndex,
                                ToClampedPixelBox(lyrRect, cropLeftPt, cropTopPt, pixelWidth, pixelHeight),
                                normalizedLyrics,
                                cNode.Lyrics?.Language ?? spec.Languages[0]));
                        }

                        if (fragment.IsonBoundsPt is { } isonRect && cNode.IsonChange is not null)
                        {
                            auxBuilder.Add(new GroundTruthAuxiliaryBound(
                                GroundTruthAuxiliaryKind.IsonIndicator,
                                outLineIdx,
                                orderIndex,
                                ToClampedPixelBox(isonRect, cropLeftPt, cropTopPt, pixelWidth, pixelHeight),
                                cNode.IsonChange.SignId?.Value,
                                null));
                        }

                        orderIndex++;
                        break;
                    }

                    case TextRun tNode:
                    {
                        var normalizedText = RecognitionTextNormalizer.NormalizePrimary(tNode.Text);
                        if (normalizedText.Length > 0)
                        {
                            auxBuilder.Add(new GroundTruthAuxiliaryBound(
                                GroundTruthAuxiliaryKind.InlineFreeText,
                                outLineIdx,
                                null,
                                ToClampedPixelBox(fragment.BoundsPt, cropLeftPt, cropTopPt, pixelWidth, pixelHeight),
                                normalizedText,
                                spec.Languages[0]));
                        }

                        break;
                    }
                }
            }

            linesBuilder.Add(new TranscriptionLineProposal(
                outLineIdx,
                clustersBuilder.ToImmutable(),
                martyriasBuilder.ToImmutable()));
        }

        var proposal = new TranscriptionProposal(
            requestId: $"gt_ref_{spec.RegionId}",
            contractVersion: ContractVersions.TranscriptionContractVersion,
            notationCatalogVersion: catalog.CatalogVersion,
            providerId: "ground-truth-draft",
            modelId: "byzwrite-layout-extractor-v1",
            hasLeadingContext: spec.HasLeadingContext,
            lines: linesBuilder.ToImmutable(),
            unknowns: ImmutableArray<TranscriptionUnknown>.Empty,
            diagnostics: ImmutableArray<Diagnostic>.Empty,
            confidence: null);

        var draft = new RecognitionGroundTruthRecord(
            ContractVersions.RecognitionGroundTruthSchemaVersion,
            $"gt_{spec.RegionId}",
            spec.RegionId,
            spec.SourceId,
            spec.Split,
            spec.Modality,
            CorpusOriginKind.SyntheticGenerated,
            OnlineTransferEligibility.EligibleSynthetic,
            sha256,
            pixelWidth,
            pixelHeight,
            GroundTruthCoordinateSystem.ImagePixelsTopLeft,
            RecognitionTextNormalizer.PolicyVersion,
            spec.Languages,
            proposal,
            auxBuilder.ToImmutable(),
            new GroundTruthReviewRecord(
                GroundTruthReviewStatus.DraftUnreviewed,
                "byzwrite.recognition-lab.synthetic-extractor"),
            notes: $"Draft extracted from deterministic DocumentLayoutEngine geometry for '{spec.Title}'. Requires manual overlay review before approval.");

        var draftPath = Path.Combine(draftsDirectory, $"{spec.RegionId}.gt.json");
        File.WriteAllText(draftPath, RecognitionGroundTruthJsonCodec.SerializeGroundTruth(draft), new UTF8Encoding(false));

        return new GeneratedRegionArtifact(
            spec.RegionId,
            spec.SourceId,
            spec.Split,
            spec.Modality,
            spec.AssetRelativePath,
            sha256,
            pixelWidth,
            pixelHeight,
            spec.Languages,
            spec.Categories,
            draftPath);
    }

    private static void GenerateProbeDrafts(string repoRoot, string draftsDirectory)
    {
        var geometryPath = Path.Combine(repoRoot, "spikes", "font-probe", "out", "probe-geometry.json");
        if (!File.Exists(geometryPath))
        {
            return;
        }

        using var geomDoc = JsonDocument.Parse(File.ReadAllText(geometryPath, Encoding.UTF8));
        var root = geomDoc.RootElement;
        var pageW = root.GetProperty("pageSizePt").GetProperty("width").GetDouble();
        var pageH = root.GetProperty("pageSizePt").GetProperty("height").GetDouble();
        var runs = root.GetProperty("runs").EnumerateArray().ToList();

        // Extract notation & lyrics & inline-text runs grouped by visual baseline Y
        var notationRuns = runs
            .Where(static r => r.GetProperty("runType").GetString() == "notation")
            .Select(static r => ReadBounds(r.GetProperty("boundsPt")))
            .ToList();
        var lyricsRuns = runs
            .Where(static r => r.GetProperty("runType").GetString() == "lyrics")
            .Select(static r => ReadBounds(r.GetProperty("boundsPt")))
            .ToList();
        var inlineTextBounds = runs
            .Where(static r => r.GetProperty("runType").GetString() == "inline-text")
            .Select(static r => ReadBounds(r.GetProperty("boundsPt")))
            .FirstOrDefault();

        // Build draft for probe.png (1191x1684) and rasterized-probe-page0.png (1190x1684)
        WriteProbeDraft(
            repoRoot,
            draftsDirectory,
            regionId: "reg_synth_s002_probe_p0_direct",
            assetRelPath: "spikes/font-probe/out/probe.png",
            modality: CorpusModality.SyntheticRender,
            pageWPt: pageW,
            pageHPt: pageH,
            notationRuns: notationRuns,
            lyricsRuns: lyricsRuns,
            inlineTextPt: inlineTextBounds);

        WriteProbeDraft(
            repoRoot,
            draftsDirectory,
            regionId: "reg_synth_s002_probe_p0_pdf_raster",
            assetRelPath: "spikes/platform-probe/out/rasterized-probe-page0.png",
            modality: CorpusModality.PdfDigital,
            pageWPt: pageW,
            pageHPt: pageH,
            notationRuns: notationRuns,
            lyricsRuns: lyricsRuns,
            inlineTextPt: inlineTextBounds);
    }

    private static void WriteProbeDraft(
        string repoRoot,
        string draftsDirectory,
        string regionId,
        string assetRelPath,
        CorpusModality modality,
        double pageWPt,
        double pageHPt,
        List<RectPt> notationRuns,
        List<RectPt> lyricsRuns,
        RectPt inlineTextPt)
    {
        var absPath = Path.Combine(repoRoot, assetRelPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(absPath))
        {
            return;
        }

        var bytes = File.ReadAllBytes(absPath);
        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        using var bmp = SKBitmap.Decode(bytes);
        var imgW = bmp.Width;
        var imgH = bmp.Height;
        var sx = imgW / pageWPt;
        var sy = imgH / pageHPt;

        // Intentionally draft C01..C15 and RO/EL/MX rows from ProbeSceneBuilder order.
        // We group notation runs in order into approximate row clusters by X-span overlap for manual review.
        // Notice: C13 (martyria.ni_note) and MX1 (martyria.mode_pa) are drafted as raw catalog clusters first
        // so manual review explicitly documents reclassifying them into martyrias (plus any box adjustments).
        RectPt BoxForIndex(int idx) => idx < notationRuns.Count ? notationRuns[idx] : new RectPt(40, 100, 20, 20);
        BoundingBox Px(RectPt r) => ToScaledPixelBox(r, sx, sy, imgW, imgH);

        // Quick helper: find notation run closest in X/Y to a target lyrics run (or band)
        RectPt BandCluster(double minX, double maxX, double minY, double maxY)
        {
            var matched = notationRuns
                .Where(r => r.Left >= minX && r.Left <= maxX && r.Top >= minY && r.Top <= maxY)
                .ToList();
            if (matched.Count == 0)
            {
                return BoxForIndex(0);
            }

            return Union(matched);
        }

        // Line 0: C01..C08 (y ~ 80..180 pt)
        var line0Spec = new (SignId Base, (SignId Sign, AnchorRole Anchor)[] Comps, string Lyric, IsonChange? Ison)[]
        {
            (new("neume.ison"), [], "Doam-", null),
            (new("neume.oligon"), [(new("time.klasma"), AnchorRole.Above)], "ne", null),
            (new("neume.apostrophos"), [(new("time.klasma"), AnchorRole.Above)], "mi-", null),
            (new("neume.oligon"), [(new("time.gorgon"), AnchorRole.Above), (new("time.klasma"), AnchorRole.Below)], "lu-", null),
            (new("neume.elafron"), [(new("time.klasma"), AnchorRole.Below)], "ieș-", null),
            (new("neume.petaste"), [(new("quality.omalon"), AnchorRole.Below)], "te", null),
            (new("neume.oligon"), [(new("quality.omalon"), AnchorRole.Below)], "pe", null),
            (new("neume.oligon_kentima_above"), [(new("time.gorgon"), AnchorRole.Above)], "ro-", null),
        };

        var line1Spec = new (SignId Base, (SignId Sign, AnchorRole Anchor)[] Comps, string Lyric, IsonChange? Ison)[]
        {
            (new("neume.oligon"), [(new("time.gorgon"), AnchorRole.Below)], "bii", null),
            (new("neume.oligon"), [(new("fthora.diatonic_ni"), AnchorRole.Above)], "Tăi", null),
            (new("neume.apostrophos"), [(new("fthora.diatonic_ni"), AnchorRole.Above)], "și", null),
            (new("neume.chamilis"), [(new("fthora.chromatic_hard_di"), AnchorRole.Above)], "mân-", null),
            // Draft C13 as martyria in proper slot during review
            (new("neume.ison"), [], "tu-", IsonChange.Set(PitchDescriptor.Ni, new("ison.ni"))),
            (new("neume.oxeia"), [(new("time.klasma"), AnchorRole.Above), (new("time.korona"), AnchorRole.Above)], "ieș-te", null),
        };

        var line2Spec = new (SignId Base, (SignId Sign, AnchorRole Anchor)[] Comps, string Lyric)[]
        {
            (new("neume.ison"), [], "ă-â"),
            (new("neume.oligon"), [(new("time.klasma"), AnchorRole.Above)], "î-ș"),
            (new("neume.petaste"), [(new("quality.omalon"), AnchorRole.Below)], "țî"),
            (new("neume.apostrophos"), [], "Ă-Â"),
            (new("neume.elafron"), [], "Î-Ș"),
            (new("neume.oligon_kentima_above"), [(new("time.gorgon"), AnchorRole.Above)], "Ță"),
            (new("neume.ison"), [(new("time.hapli"), AnchorRole.Below)], "știi"),
        };

        var line3Spec = new (SignId Base, (SignId Sign, AnchorRole Anchor)[] Comps, string Lyric)[]
        {
            (new("neume.ison"), [], "Κύ-"),
            (new("neume.oligon"), [(new("time.klasma"), AnchorRole.Above)], "ρι-"),
            (new("neume.apostrophos"), [], "ε,"),
            (new("neume.oligon"), [], "ἐ-"),
            (new("neume.petaste"), [(new("quality.omalon"), AnchorRole.Below)], "λέ-"),
            (new("neume.apostrophos"), [], "η-"),
            (new("neume.ison"), [], "σον"),
            (new("neume.oligon_kentima_above"), [], "ψυ-"),
            (new("neume.oligon"), [(new("time.klasma"), AnchorRole.Above)], "χῶν"),
            (new("neume.elafron"), [], "ἡ-"),
            (new("neume.ison"), [], "μῶν"),
        };

        // Group lyrics runs into 5 rows sorted by Top
        var lyricRows = new List<List<RectPt>>();
        foreach (var lr in lyricsRuns.OrderBy(static r => r.Top).ThenBy(static r => r.Left))
        {
            var row = lyricRows.FirstOrDefault(g => Math.Abs(g[0].Top - lr.Top) < 18.0);
            if (row is null)
            {
                row = [];
                lyricRows.Add(row);
            }

            row.Add(lr);
        }

        foreach (var row in lyricRows)
        {
            row.Sort(static (a, b) => a.Left.CompareTo(b.Left));
        }

        var lines = ImmutableArray.CreateBuilder<TranscriptionLineProposal>();
        var aux = ImmutableArray.CreateBuilder<GroundTruthAuxiliaryBound>();

        // Row 0: C01..C08
        if (lyricRows.Count >= 1)
        {
            var row0 = lyricRows[0];
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            for (var i = 0; i < Math.Min(line0Spec.Length, row0.Count); i++)
            {
                var lyr = row0[i];
                var centerX = (lyr.Left + lyr.Right) * 0.5;
                var matched = notationRuns
                    .Where(r => r.Top < lyr.Top && r.Top > lyr.Top - 55.0 && Math.Abs(((r.Left + r.Right) * 0.5) - centerX) < 28.0)
                    .ToList();
                var baseBox = matched.Count > 0 ? Union(matched) : new RectPt(lyr.Left, lyr.Top - 24, lyr.Width, 18);
                var comps = line0Spec[i].Comps
                    .Select(c => new TranscriptionComponentProposal(c.Sign, SemanticRole.AttachedComponent, c.Anchor, Px(baseBox)))
                    .ToImmutableArray();
                clusters.Add(new TranscriptionClusterProposal(i, line0Spec[i].Base, comps, line0Spec[i].Lyric, line0Spec[i].Ison, Px(baseBox)));
                aux.Add(new GroundTruthAuxiliaryBound(GroundTruthAuxiliaryKind.Lyrics, 0, i, Px(lyr), line0Spec[i].Lyric, "ro"));
            }

            lines.Add(new TranscriptionLineProposal(0, clusters.ToImmutable(), []));
        }

        // Row 1: C09..C15 (C13 is index 4 in lyricRows[1], martyria.ni_note + martyria.ni_sign)
        if (lyricRows.Count >= 2)
        {
            var row1 = lyricRows[1];
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
            var specIdx = 0;
            for (var i = 0; i < row1.Count; i++)
            {
                var lyr = row1[i];
                var centerX = (lyr.Left + lyr.Right) * 0.5;
                var matched = notationRuns
                    .Where(r => r.Top < lyr.Top && r.Top > lyr.Top - 60.0 && Math.Abs(((r.Left + r.Right) * 0.5) - centerX) < 30.0)
                    .ToList();
                var baseBox = matched.Count > 0 ? Union(matched) : new RectPt(lyr.Left, lyr.Top - 24, lyr.Width, 18);

                if (i == 4)
                {
                    martyrias.Add(new TranscriptionMartyriaProposal(
                        i,
                        new SignId("martyria.ni_note"),
                        new SignId("martyria.ni_sign"),
                        PitchDescriptor.Ni,
                        MartyriaRole.Verification,
                        Px(baseBox)));
                    continue;
                }

                if (specIdx >= line1Spec.Length)
                {
                    break;
                }

                var s = line1Spec[specIdx++];
                var comps = s.Comps
                    .Select(c => new TranscriptionComponentProposal(c.Sign, SemanticRole.AttachedComponent, c.Anchor, Px(baseBox)))
                    .ToImmutableArray();
                clusters.Add(new TranscriptionClusterProposal(i, s.Base, comps, s.Lyric, s.Ison, Px(baseBox)));
                aux.Add(new GroundTruthAuxiliaryBound(GroundTruthAuxiliaryKind.Lyrics, 1, i, Px(lyr), s.Lyric, "ro"));
            }

            lines.Add(new TranscriptionLineProposal(1, clusters.ToImmutable(), martyrias.ToImmutable()));
        }

        // Row 2: RO diacritics
        if (lyricRows.Count >= 3)
        {
            var row2 = lyricRows[2];
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            for (var i = 0; i < Math.Min(line2Spec.Length, row2.Count); i++)
            {
                var lyr = row2[i];
                var centerX = (lyr.Left + lyr.Right) * 0.5;
                var matched = notationRuns
                    .Where(r => r.Top < lyr.Top && r.Top > lyr.Top - 50.0 && Math.Abs(((r.Left + r.Right) * 0.5) - centerX) < 28.0)
                    .ToList();
                var baseBox = matched.Count > 0 ? Union(matched) : new RectPt(lyr.Left, lyr.Top - 24, lyr.Width, 18);
                var comps = line2Spec[i].Comps
                    .Select(c => new TranscriptionComponentProposal(c.Sign, SemanticRole.AttachedComponent, c.Anchor, Px(baseBox)))
                    .ToImmutableArray();
                clusters.Add(new TranscriptionClusterProposal(i, line2Spec[i].Base, comps, line2Spec[i].Lyric, null, Px(baseBox)));
                aux.Add(new GroundTruthAuxiliaryBound(GroundTruthAuxiliaryKind.Lyrics, 2, i, Px(lyr), line2Spec[i].Lyric, "ro"));
            }

            lines.Add(new TranscriptionLineProposal(2, clusters.ToImmutable(), []));
        }

        // Row 3: EL polytonic
        if (lyricRows.Count >= 4)
        {
            var row3 = lyricRows[3];
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            for (var i = 0; i < Math.Min(line3Spec.Length, row3.Count); i++)
            {
                var lyr = row3[i];
                var centerX = (lyr.Left + lyr.Right) * 0.5;
                var matched = notationRuns
                    .Where(r => r.Top < lyr.Top && r.Top > lyr.Top - 45.0 && Math.Abs(((r.Left + r.Right) * 0.5) - centerX) < 24.0)
                    .ToList();
                var baseBox = matched.Count > 0 ? Union(matched) : new RectPt(lyr.Left, lyr.Top - 22, lyr.Width, 16);
                var comps = line3Spec[i].Comps
                    .Select(c => new TranscriptionComponentProposal(c.Sign, SemanticRole.AttachedComponent, c.Anchor, Px(baseBox)))
                    .ToImmutableArray();
                clusters.Add(new TranscriptionClusterProposal(i, line3Spec[i].Base, comps, line3Spec[i].Lyric, null, Px(baseBox)));
                aux.Add(new GroundTruthAuxiliaryBound(GroundTruthAuxiliaryKind.Lyrics, 3, i, Px(lyr), line3Spec[i].Lyric, "el"));
            }

            lines.Add(new TranscriptionLineProposal(3, clusters.ToImmutable(), []));
        }

        // Row 4: Mixed line MX1..MX6 + inline-text
        if (lyricRows.Count >= 5)
        {
            var row4 = lyricRows[4];
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
            var mx1Box = BandCluster(35, 70, 430, 480);
            martyrias.Add(new TranscriptionMartyriaProposal(
                0,
                new SignId("martyria.mode_pa"),
                null,
                PitchDescriptor.Pa,
                MartyriaRole.SectionOpening,
                Px(mx1Box)));

            var mxClusters = new (SignId Base, (SignId Sign, AnchorRole Anchor)[] Comps, string Lyric, IsonChange? Ison)[]
            {
                (new("neume.ison"), [], "Doam-", IsonChange.Set(PitchDescriptor.Pa, new("ison.pa"))),
                (new("neume.oligon"), [(new("time.klasma"), AnchorRole.Above)], "ne", null),
                (new("neume.petaste"), [(new("quality.omalon"), AnchorRole.Below)], "la", null),
                (new("neume.apostrophos"), [(new("fthora.diatonic_ni"), AnchorRole.Above)], "Ti-", null),
                (new("neume.ison"), [], "ne", null),
            };

            for (var i = 0; i < Math.Min(mxClusters.Length, row4.Count); i++)
            {
                var lyr = row4[i];
                var centerX = (lyr.Left + lyr.Right) * 0.5;
                var matched = notationRuns
                    .Where(r => r.Top < lyr.Top && r.Top > lyr.Top - 60.0 && Math.Abs(((r.Left + r.Right) * 0.5) - centerX) < 30.0)
                    .ToList();
                var baseBox = matched.Count > 0 ? Union(matched) : new RectPt(lyr.Left, lyr.Top - 24, lyr.Width, 18);
                var s = mxClusters[i];
                var comps = s.Comps
                    .Select(c => new TranscriptionComponentProposal(c.Sign, SemanticRole.AttachedComponent, c.Anchor, Px(baseBox)))
                    .ToImmutableArray();
                clusters.Add(new TranscriptionClusterProposal(i + 1, s.Base, comps, s.Lyric, s.Ison, Px(baseBox)));
                aux.Add(new GroundTruthAuxiliaryBound(GroundTruthAuxiliaryKind.Lyrics, 4, i + 1, Px(lyr), s.Lyric, "ro"));
            }

            if (inlineTextPt.Width > 0)
            {
                aux.Add(new GroundTruthAuxiliaryBound(
                    GroundTruthAuxiliaryKind.InlineFreeText,
                    4,
                    null,
                    Px(inlineTextPt),
                    RecognitionTextNormalizer.NormalizePrimary("(Glas 1 — ș/ț, τῷ Θεῷ)"),
                    "ro"));
            }

            lines.Add(new TranscriptionLineProposal(4, clusters.ToImmutable(), martyrias.ToImmutable()));
        }

        var proposal = new TranscriptionProposal(
            $"gt_ref_{regionId}",
            ContractVersions.TranscriptionContractVersion,
            ContractVersions.NotationCatalogSchemaVersion,
            "ground-truth-draft",
            "probe-geometry-extractor-v1",
            hasLeadingContext: true,
            lines: lines.ToImmutable(),
            unknowns: ImmutableArray<TranscriptionUnknown>.Empty,
            diagnostics: ImmutableArray<Diagnostic>.Empty,
            confidence: null);

        var draft = new RecognitionGroundTruthRecord(
            ContractVersions.RecognitionGroundTruthSchemaVersion,
            $"gt_{regionId}",
            regionId,
            "src_synth_s002_probe",
            CorpusSplit.Quarantined,
            modality,
            CorpusOriginKind.SyntheticGenerated,
            OnlineTransferEligibility.EligibleSynthetic,
            sha,
            imgW,
            imgH,
            GroundTruthCoordinateSystem.ImagePixelsTopLeft,
            RecognitionTextNormalizer.PolicyVersion,
            ["ro", "el"],
            proposal,
            aux.ToImmutable(),
            new GroundTruthReviewRecord(
                GroundTruthReviewStatus.DraftUnreviewed,
                "byzwrite.recognition-lab.probe-geometry-extractor"),
            notes: "Draft extracted from spikes/font-probe/out/probe-geometry.json; requires manual overlay verification and correction logging.");

        var outPath = Path.Combine(draftsDirectory, $"{regionId}.gt.json");
        File.WriteAllText(outPath, RecognitionGroundTruthJsonCodec.SerializeGroundTruth(draft), new UTF8Encoding(false));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Generated probe draft {regionId} | {imgW}x{imgH} | sha256={sha[..12]}..."));
    }

    private static RectPt ReadBounds(JsonElement b)
    {
        var left = b.GetProperty("left").GetDouble();
        var top = b.GetProperty("top").GetDouble();
        var right = b.GetProperty("right").GetDouble();
        var bottom = b.GetProperty("bottom").GetDouble();
        return new RectPt(left, top, Math.Max(0.1, right - left), Math.Max(0.1, bottom - top));
    }

    private static RectPt Union(List<RectPt> rects)
    {
        var minL = rects.Min(static r => r.Left);
        var minT = rects.Min(static r => r.Top);
        var maxR = rects.Max(static r => r.Right);
        var maxB = rects.Max(static r => r.Bottom);
        return new RectPt(minL, minT, Math.Max(0.1, maxR - minL), Math.Max(0.1, maxB - minT));
    }

    private static RectPt ComputeTightContentBounds(PageLayout page)
    {
        double minL = double.PositiveInfinity, minT = double.PositiveInfinity;
        double maxR = double.NegativeInfinity, maxB = double.NegativeInfinity;

        foreach (var line in page.Lines)
        {
            if (line.BoundsPt.Width <= 0 && line.BoundsPt.Height <= 0)
            {
                continue;
            }

            minL = Math.Min(minL, line.BoundsPt.Left);
            minT = Math.Min(minT, line.BoundsPt.Top);
            maxR = Math.Max(maxR, line.BoundsPt.Right);
            maxB = Math.Max(maxB, line.BoundsPt.Bottom);
        }

        if (!double.IsFinite(minL))
        {
            return new RectPt(36, 40, 200, 60);
        }

        return new RectPt(minL, minT, Math.Max(1.0, maxR - minL), Math.Max(1.0, maxB - minT));
    }

    private static BoundingBox ToClampedPixelBox(
        RectPt rectPt,
        double cropLeftPt,
        double cropTopPt,
        int imgWidthPx,
        int imgHeightPx)
    {
        var x = Math.Max(0.0, (rectPt.Left - cropLeftPt) * RenderScale);
        var y = Math.Max(0.0, (rectPt.Top - cropTopPt) * RenderScale);
        var r = Math.Min(imgWidthPx, (rectPt.Right - cropLeftPt) * RenderScale);
        var b = Math.Min(imgHeightPx, (rectPt.Bottom - cropTopPt) * RenderScale);

        var w = Math.Max(1.0, r - x);
        var h = Math.Max(1.0, b - y);

        if (x + w > imgWidthPx)
        {
            x = Math.Max(0.0, imgWidthPx - w);
        }

        if (y + h > imgHeightPx)
        {
            y = Math.Max(0.0, imgHeightPx - h);
        }

        return new BoundingBox(Math.Round(x, 1), Math.Round(y, 1), Math.Round(w, 1), Math.Round(h, 1));
    }

    private static BoundingBox ToScaledPixelBox(
        RectPt rectPt,
        double sx,
        double sy,
        int imgWidthPx,
        int imgHeightPx)
    {
        var x = Math.Max(0.0, rectPt.Left * sx);
        var y = Math.Max(0.0, rectPt.Top * sy);
        var r = Math.Min(imgWidthPx, rectPt.Right * sx);
        var b = Math.Min(imgHeightPx, rectPt.Bottom * sy);
        var w = Math.Max(1.0, r - x);
        var h = Math.Max(1.0, b - y);
        return new BoundingBox(Math.Round(x, 1), Math.Round(y, 1), Math.Round(w, 1), Math.Round(h, 1));
    }

    private static DocumentStyles CreateStyles()
    {
        var textStyle = new TextStyle(
            BodyTextStyleId,
            "Body Text",
            fontFamily: "Noto Serif",
            fontSizePt: 11.0,
            colorHex: "#18181B");
        var musicStyle = new MusicStyle(
            MusicStyleId,
            "Default Music",
            fontProfileId: FontProfileId.DefaultEzPsaltica,
            fontSizePt: 22.0,
            primaryColorHex: "#18181B",
            rubricColorHex: "#B91C1C",
            lyricsTextStyleId: BodyTextStyleId);
        var paragraphStyle = new ParagraphStyle(
            BodyParagraphStyleId,
            "Normal",
            lineHeightMultiplier: 1.25,
            defaultTextStyleId: BodyTextStyleId,
            defaultMusicStyleId: MusicStyleId);
        return new DocumentStyles(
            [paragraphStyle],
            [textStyle],
            [musicStyle],
            BodyParagraphStyleId,
            BodyTextStyleId,
            MusicStyleId);
    }

    private static MartyriaNode Mart(string note, string? mode, PitchDescriptor pitch, MartyriaRole role)
        => new(InlineId.New(), SecId, new(note), mode is null ? null : new(mode), pitch, role, MusicStyleId, FontProfileId.DefaultEzPsaltica);

    private static NeumeCluster Clu(
        string baseSign,
        string? lyrics = null,
        string? language = null,
        IsonChange? ison = null,
        params (string Sign, SemanticRole Role, AnchorRole Anchor)[] comps)
        => new(
            InlineId.New(),
            SecId,
            new(baseSign),
            comps.Select(c => new SignComponent(ComponentId.New(), new(c.Sign), c.Role, c.Anchor)).ToImmutableArray(),
            lyrics is null ? null : new LyricsAttachment(lyrics, language: language),
            ison,
            FontProfileId.DefaultEzPsaltica,
            MusicStyleId);

    private static TextRun Txt(string text) => new(InlineId.New(), text, BodyTextStyleId);

    private static ImmutableArray<PassageSpec> BuildPassageSpecs() =>
    [
        // --- DEV (src_synth_s112_dev_passages) ---
        new(
            "reg_synth_dev_ro_diatonic_01",
            "src_synth_s112_dev_passages",
            CorpusSplit.Dev,
            CorpusModality.SyntheticRender,
            "tools/recognition-lab/corpus/synthetic/dev/reg_synth_dev_ro_diatonic_01.png",
            "Dev RO Diatonic Chant",
            ["ro"],
            [CorpusNotationCategory.SimpleNeumes, CorpusNotationCategory.CompoundNeumes, CorpusNotationCategory.LyricsRo, CorpusNotationCategory.Ison, CorpusNotationCategory.Martyria],
            HasLeadingContext: true,
            Paragraphs:
            [
                [
                    Mart("martyria.pa_note", "martyria.pa_sign", PitchDescriptor.Pa, MartyriaRole.SectionOpening),
                    Clu("neume.ison", "Doam-", "ro", IsonChange.Set(PitchDescriptor.Pa, new("ison.pa"))),
                    Clu("neume.oligon", "ne", "ro", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "stri-", "ro", null, ("quality.omalon", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Clu("neume.apostrophos", "gat-", "ro", null, ("time.gorgon", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.oligon_kentima_above", "am", "ro", null),
                    Clu("neume.elafron", "că-", "ro", null, ("time.hapli", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Clu("neume.ison", "tre", "ro", IsonChange.Set(PitchDescriptor.Ni, new("ison.ni"))),
                ],
                [
                    Clu("neume.oligon", "Ti-", "ro", null),
                    Clu("neume.petaste", "ne,", "ro", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.apostrophos", "ă-â", "ro", null),
                    Clu("neume.oligon", "î-ș", "ro", null),
                    Clu("neume.ison", "țî", "ro", null),
                    Clu("neume.elafron", "Ă-Â", "ro", null),
                    Clu("neume.oligon", "Î-Ș", "ro", null),
                    Clu("neume.ison", "Ță", "ro", null, ("time.hapli", SemanticRole.AttachedComponent, AnchorRole.Below)),
                ],
            ]),

        new(
            "reg_synth_dev_el_polytonic_01",
            "src_synth_s112_dev_passages",
            CorpusSplit.Dev,
            CorpusModality.SyntheticRender,
            "tools/recognition-lab/corpus/synthetic/dev/reg_synth_dev_el_polytonic_01.png",
            "Dev EL Polytonic Chant",
            ["el"],
            [CorpusNotationCategory.SimpleNeumes, CorpusNotationCategory.CompoundNeumes, CorpusNotationCategory.LyricsElPolytonic, CorpusNotationCategory.Ison, CorpusNotationCategory.Martyria, CorpusNotationCategory.Fthora],
            HasLeadingContext: true,
            Paragraphs:
            [
                [
                    Mart("martyria.ni_note", "martyria.ni_sign", PitchDescriptor.Ni, MartyriaRole.SectionOpening),
                    Clu("neume.ison", "Κύ-", "el", IsonChange.Set(PitchDescriptor.Ni, new("ison.ni"))),
                    Clu("neume.oligon", "ρι-", "el", null, ("fthora.diatonic_ni", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.apostrophos", "ε,", "el", null),
                    Clu("neume.oligon", "ἐ-", "el", null),
                    Clu("neume.petaste", "λέ-", "el", null, ("fthora.chromatic_soft_di", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.hyporrhoe", "η-", "el", null),
                    Clu("neume.oligon_hypsili", "σον", "el", null),
                ],
                [
                    Clu("neume.oligon", "τῷ", "el", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "δού-", "el", null),
                    Clu("neume.apostrophos", "λῳ", "el", null),
                    Clu("neume.elafron", "σου", "el", null),
                    Clu("neume.ison", "ἡ-", "el", null),
                    Clu("neume.ison", "μῶν", "el", IsonChange.Stop(new("ison.stop"))),
                ],
            ]),

        new(
            "reg_synth_dev_mixed_snip_01",
            "src_synth_s112_dev_passages",
            CorpusSplit.Dev,
            CorpusModality.ClipboardSnippet,
            "tools/recognition-lab/corpus/synthetic/dev/reg_synth_dev_mixed_snip_01.png",
            "Dev Mixed Rubric Snippet",
            ["ro", "el"],
            [CorpusNotationCategory.MixedTextAndMusic, CorpusNotationCategory.LyricsRo, CorpusNotationCategory.LyricsElPolytonic, CorpusNotationCategory.Martyria, CorpusNotationCategory.Fthora],
            HasLeadingContext: false,
            Paragraphs:
            [
                [
                    Txt("Glas 1 — Stihiraric "),
                    Mart("martyria.di_note", "martyria.di_sign", PitchDescriptor.Di, MartyriaRole.Verification),
                    Clu("neume.oligon", "Să", "ro", null, ("fthora.chromatic_hard_di", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "se", "ro", null, ("quality.vareia", SemanticRole.AttachedComponent, AnchorRole.Left)),
                    Clu("neume.ison", "τῷ", "el", null, ("time.korona", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.apostrophos", "Θεῷ", "el", null),
                ],
            ]),

        // --- VALIDATION (src_synth_s091_sem_val) ---
        new(
            "reg_synth_val_ro_martyria_ison_01",
            "src_synth_s091_sem_val",
            CorpusSplit.Validation,
            CorpusModality.SyntheticRender,
            "tools/recognition-lab/corpus/synthetic/val/reg_synth_val_ro_martyria_ison_01.png",
            "Val RO Martyria and Ison Transitions",
            ["ro"],
            [CorpusNotationCategory.SimpleNeumes, CorpusNotationCategory.LyricsRo, CorpusNotationCategory.Ison, CorpusNotationCategory.Martyria],
            HasLeadingContext: true,
            Paragraphs:
            [
                [
                    Mart("martyria.pa_note", "martyria.pa_sign", PitchDescriptor.Pa, MartyriaRole.SectionOpening),
                    Clu("neume.ison", "Mă-", "ro", IsonChange.Set(PitchDescriptor.Pa, new("ison.pa"))),
                    Clu("neume.oligon", "ri-", "ro", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "reș-", "ro", null, ("time.gorgon", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.apostrophos", "te", "ro", null, ("quality.psifiston", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Mart("martyria.di_note", "martyria.di_sign", PitchDescriptor.Di, MartyriaRole.Verification),
                    Clu("neume.ison", "suf-", "ro", IsonChange.Set(PitchDescriptor.Di, new("ison.di"))),
                    Clu("neume.oligon", "le-", "ro", null),
                    Clu("neume.ison", "te", "ro", IsonChange.Stop(new("ison.stop"))),
                ],
            ]),

        new(
            "reg_synth_val_el_fthora_chromatic_01",
            "src_synth_s091_sem_val",
            CorpusSplit.Validation,
            CorpusModality.SyntheticRender,
            "tools/recognition-lab/corpus/synthetic/val/reg_synth_val_el_fthora_chromatic_01.png",
            "Val EL Chromatic Fthora and ScaleReset",
            ["el"],
            [CorpusNotationCategory.CompoundNeumes, CorpusNotationCategory.LyricsElPolytonic, CorpusNotationCategory.Martyria, CorpusNotationCategory.Fthora],
            HasLeadingContext: false,
            Paragraphs:
            [
                [
                    Clu("neume.oligon", "Ἅ-", "el", null, ("fthora.chromatic_hard_di", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "γι-", "el", null, ("time.digorgon", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.chamilis", "ος", "el", null),
                    Clu("neume.elafron_apostrophos", "ὁ", "el", null),
                    Clu("neume.oligon", "Θε-", "el", null, ("time.argon", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.ison", "ός,", "el", null),
                    Mart("martyria.di_note", "martyria.di_sign", PitchDescriptor.Di, MartyriaRole.ScaleReset),
                ],
                [
                    Clu("neume.oligon", "ἅ-", "el", null, ("fthora.diatonic_pa", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.apostrophos", "γι-", "el", null),
                    Clu("neume.elafron", "ος", "el", null),
                    Clu("neume.oligon", "Ἰ-", "el", null),
                    Clu("neume.petaste", "σχυ-", "el", null),
                    Clu("neume.ison", "ρός", "el", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Below)),
                ],
            ]),

        new(
            "reg_synth_val_mixed_ro_el_01",
            "src_synth_s091_sem_val",
            CorpusSplit.Validation,
            CorpusModality.ClipboardSnippet,
            "tools/recognition-lab/corpus/synthetic/val/reg_synth_val_mixed_ro_el_01.png",
            "Val Mixed RO+EL Snippet",
            ["ro", "el"],
            [CorpusNotationCategory.MixedTextAndMusic, CorpusNotationCategory.LyricsRo, CorpusNotationCategory.LyricsElPolytonic, CorpusNotationCategory.Ison, CorpusNotationCategory.Martyria, CorpusNotationCategory.Fthora],
            HasLeadingContext: true,
            Paragraphs:
            [
                [
                    Txt("Rubrică: "),
                    Mart("martyria.mode_pa", null, PitchDescriptor.Pa, MartyriaRole.SectionOpening),
                    Clu("neume.oligon_kentima_below", "și", "ro", IsonChange.Set(PitchDescriptor.Ga, new("ison.ga")), ("fthora.chromatic_soft_di", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.petaste", "în-", "ro", null, ("quality.antikenoma", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Clu("neume.apostrophos", "ψυ-", "el", null, ("quality.heteron", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Clu("neume.ison", "χῶν", "el", null),
                ],
            ]),

        new(
            "reg_synth_val_ro_rhythm_compound_01",
            "src_synth_s091_sem_val",
            CorpusSplit.Validation,
            CorpusModality.SyntheticRender,
            "tools/recognition-lab/corpus/synthetic/val/reg_synth_val_ro_rhythm_compound_01.png",
            "Val RO Compound Rhythm and Attachments",
            ["ro"],
            [CorpusNotationCategory.CompoundNeumes, CorpusNotationCategory.LyricsRo, CorpusNotationCategory.Ison],
            HasLeadingContext: false,
            Paragraphs:
            [
                [
                    Clu("neume.hyporrhoe", "Pă-", "ro", IsonChange.Set(PitchDescriptor.Ni, new("ison.ni")), ("time.gorgon", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.oxeia", "ceș-", "ro", null, ("time.klasma", SemanticRole.AttachedComponent, AnchorRole.Above), ("time.korona", SemanticRole.AttachedComponent, AnchorRole.Above)),
                    Clu("neume.oligon_kentemata_above", "te-", "ro", null),
                    Clu("neume.apostrophos", "ne", "ro", null, ("time.dipli", SemanticRole.AttachedComponent, AnchorRole.Below)),
                    Clu("neume.oligon", "și", "ro", IsonChange.Set(PitchDescriptor.Vu, new("ison.vu")), ("quality.vareia", SemanticRole.AttachedComponent, AnchorRole.Left)),
                    Clu("neume.petaste", "a-", "ro", null),
                    Clu("neume.ison", "șea-", "ro", null),
                    Clu("neume.apostrophos", "ză", "ro", null),
                ],
            ]),
    ];

    private sealed record PassageSpec(
        string RegionId,
        string SourceId,
        CorpusSplit Split,
        CorpusModality Modality,
        string AssetRelativePath,
        string Title,
        ImmutableArray<string> Languages,
        ImmutableArray<CorpusNotationCategory> Categories,
        bool HasLeadingContext,
        ImmutableArray<ImmutableArray<InlineNode>> Paragraphs);
}
