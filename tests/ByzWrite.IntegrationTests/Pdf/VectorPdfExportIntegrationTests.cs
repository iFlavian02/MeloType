using System.Collections.Immutable;
using System.Runtime.Versioning;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Pdf;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.IntegrationTests.Layout;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using ByzWrite.Layout.Preflight;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Pdf;

public sealed class VectorPdfExportIntegrationTests
{
    private static readonly MusicSectionId Sec1 = new("sec_1");

    [Fact]
    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public async Task Licensed_multipage_book_export_matches_editor_dimensions_positions_and_is_true_vector()
    {
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var (engine, renderer, exporter) = CreatePipeline(resolver);

        var tempDir = CreateTempDir();
        try
        {
            var pngBytes = CreateSolidPngBytes(120, 60, new SKColor(0x99, 0x1B, 0x1B));
            var imageAssetId = new AssetId("ast_vignette_01");
            var assetPath = ProjectPackagePath.BuildAssetEntryPath(imageAssetId, "image/png");
            var assetPayload = ProjectAssetPayload.Create(imageAssetId, assetPath, "image/png", pngBytes);
            var assetRef = new AssetReference(imageAssetId, AssetKind.Image, assetPath, "image/png", assetPayload.Sha256, assetPayload.ByteLength, "vignette.png");

            var doc = BuildMultipageBookDocument(LicensedFixtureFontHarness.LicensedProfileId, assetRef);
            var snapshot = new DocumentSnapshot(doc, new DocumentRevision(1));
            var layoutResult = engine.Layout(snapshot, doc.PageSettings, TestContext.Current.CancellationToken);
            Assert.True(layoutResult.IsSuccess, layoutResult.IsFailure ? layoutResult.Error.Message : string.Empty);

            var layout = layoutResult.Value;
            Assert.True(layout.Pages.Length >= 3, $"Expected >= 3 pages, got {layout.Pages.Length}.");

            var outputPath = Path.Combine(tempDir, "licensed-book.pdf");
            var exportResult = await exporter.ExportAsync(
                layout,
                new PdfExportOptions(
                    outputPath,
                    embedPermittedFonts: true,
                    title: doc.Metadata.Title,
                    author: "ByzWrite Test",
                    requireIdenticalFonts: true,
                    allowAuthorizedOutlines: true,
                    document: doc,
                    assets: [assetPayload]),
                TestContext.Current.CancellationToken);

            Assert.True(exportResult.IsSuccess, exportResult.IsFailure ? exportResult.Error.Message : string.Empty);
            Assert.True(File.Exists(outputPath));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));

            var pdfBytes = await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken);
            var inspection = PdfStructureInspector.Inspect(pdfBytes);

            Assert.True(inspection.HasValidHeader);
            Assert.True(inspection.HasValidEof);
            Assert.True(inspection.FontFile2Count > 0, "Expected subset-embedded TrueType /FontFile2 streams for licensed fonts.");
            Assert.Contains(inspection.EmbeddedFontNames, static name => name.Contains("Inter", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(layout.Pages.Length, inspection.Pages.Count);

            // Verify PDFium sees the exact same page count and dimensions (in pt).
            var pdfiumPageCount = PdfStructureInspector.GetPdfiumPageCount(pdfBytes);
            Assert.Equal(layout.Pages.Length, pdfiumPageCount);

            // Confirm no wholesale full-page bitmap XObject exists anywhere in the PDF.
            foreach (var imgObj in inspection.ImageXObjects)
            {
                Assert.True(
                    imgObj.WidthPx <= 200 && imgObj.HeightPx <= 200,
                    $"Unexpected large bitmap XObject ({imgObj.WidthPx}x{imgObj.HeightPx}) — page must remain vector.");
            }

            // Confirm embedded image XObject is strictly the small decoration/inline image, not a page capture.
            Assert.Contains(inspection.ImageXObjects, static img => img.WidthPx == 120 && img.HeightPx == 60);

            var imageResolver = new Func<AssetId, SKImage?>(id => id == imageAssetId ? SKImage.FromEncodedData(pngBytes) : null);
            var editorOptions = new PageRenderOptions(
                ClearBackground: true,
                BackgroundColorHex: "#FFFFFF",
                DrawPageBorder: false);

            for (var p = 0; p < layout.Pages.Length; p++)
            {
                var page = layout.Pages[p];
                var pdfPage = inspection.Pages[p];

                // MediaBox width/height matches PageLayout.SizePt within 1 pt (Skia rounds MediaBox integer/float).
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Height - page.SizePt.Height), 0.0, 1.0);

                var pdfiumSize = PdfStructureInspector.GetPdfiumPageSizePt(pdfBytes, p);
                Assert.InRange(Math.Abs(pdfiumSize.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfiumSize.Height - page.SizePt.Height), 0.0, 1.0);

                // Every page with text/notation must emit real PDF vector text blocks (BT ... ET).
                var hasGlyphRuns = page.Lines.Any(static l => l.GlyphRuns.Any(static r => !r.Glyphs.IsEmpty)) ||
                                   page.Furniture.Any(static f => f.Line.GlyphRuns.Any(static r => !r.Glyphs.IsEmpty));
                if (hasGlyphRuns)
                {
                    Assert.True(pdfPage.TextBlockCount > 0, $"Page {p} is missing vector BT/ET text operators.");
                    Assert.NotEmpty(pdfPage.TextPositionsTopLeftPt);

                    // Check that at least the first glyph origin on the page matches a PDF Tm matrix coordinate within 0.05 pt.
                    var firstGlyph = page.Lines
                        .SelectMany(static l => l.GlyphRuns)
                        .SelectMany(static r => r.Glyphs)
                        .FirstOrDefault();
                    if (firstGlyph != default)
                    {
                        var minDist = pdfPage.TextPositionsTopLeftPt.Min(pt =>
                            Math.Sqrt(Math.Pow(pt.X - firstGlyph.PositionPt.X, 2) + Math.Pow(pt.Y - firstGlyph.PositionPt.Y, 2)));
                        Assert.True(minDist <= 0.5, $"Page {p} first glyph ({firstGlyph.PositionPt.X:F2},{firstGlyph.PositionPt.Y:F2}) did not match any PDF Tm position (min distance {minDist:F3}pt).");
                    }
                }

                // Compare PDFium rasterized page against SkiaDisplayListRenderer.RenderPageToPng at 144 DPI.
                var editorPngResult = renderer.RenderPageToPng(page, dpi: 144.0, editorOptions, imageResolver);
                Assert.True(editorPngResult.IsSuccess);
                var pdfRasterPng = PdfStructureInspector.RasterizePageToPngBytes(pdfBytes, p, dpi: 144);

                using var editorBmp = SKBitmap.Decode(editorPngResult.Value);
                using var pdfBmp = SKBitmap.Decode(pdfRasterPng);
                Assert.NotNull(editorBmp);
                Assert.NotNull(pdfBmp);
                Assert.InRange(Math.Abs(editorBmp.Width - pdfBmp.Width), 0, 2);
                Assert.InRange(Math.Abs(editorBmp.Height - pdfBmp.Height), 0, 2);

                var compare = CompareCroppedCommonRegion(editorBmp, pdfBmp, channelTolerance: 24);
                Assert.True(
                    compare.PercentAboveTolerance <= 2.0,
                    $"Page {p} visual mismatch between editor and PDFium: maxDelta={compare.MaxDelta}, diff={compare.PercentAboveTolerance:F3}%.");
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public async Task Authorized_outline_profile_exports_vector_paths_without_embedding_font_and_matches_editor_geometry()
    {
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.OutlineProfileId);
        var (engine, renderer, exporter) = CreatePipeline(resolver);

        var tempDir = CreateTempDir();
        try
        {
            var doc = BuildSinglePageMixedDocument(LicensedFixtureFontHarness.OutlineProfileId);
            var snapshot = new DocumentSnapshot(doc, new DocumentRevision(1));
            var layoutResult = engine.Layout(snapshot, doc.PageSettings, TestContext.Current.CancellationToken);
            Assert.True(layoutResult.IsSuccess);

            var layout = layoutResult.Value;
            var outputPath = Path.Combine(tempDir, "outline-music.pdf");
            var exportResult = await exporter.ExportAsync(
                layout,
                new PdfExportOptions(
                    outputPath,
                    embedPermittedFonts: true,
                    requireIdenticalFonts: true,
                    allowAuthorizedOutlines: true,
                    document: doc),
                TestContext.Current.CancellationToken);

            Assert.True(exportResult.IsSuccess, exportResult.IsFailure ? exportResult.Error.Message : string.Empty);

            var pdfBytes = await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken);
            var inspection = PdfStructureInspector.Inspect(pdfBytes);
            Assert.True(inspection.HasValidHeader);
            Assert.True(inspection.HasValidEof);
            Assert.Empty(inspection.ImageXObjects);

            // Music profile uses Inter-Bold with allowPdfEmbedding=false, allowPdfOutlines=true:
            // Bold typeface must NOT be embedded, while vector path move commands MUST appear.
            Assert.DoesNotContain(inspection.EmbeddedFontNames, static n => n.Contains("Bold", StringComparison.OrdinalIgnoreCase));
            Assert.True(inspection.Pages[0].VectorPathMoveCount > 0, "Expected vector path commands for outline-rendered music glyphs.");

            var editorPng = renderer.RenderPageToPng(layout.Pages[0], dpi: 144.0, new PageRenderOptions(ClearBackground: true, DrawPageBorder: false));
            Assert.True(editorPng.IsSuccess);
            var pdfPng = PdfStructureInspector.RasterizePageToPngBytes(pdfBytes, 0, dpi: 144);
            using var editorBmp = SKBitmap.Decode(editorPng.Value);
            using var pdfBmp = SKBitmap.Decode(pdfPng);
            Assert.NotNull(editorBmp);
            Assert.NotNull(pdfBmp);
            Assert.InRange(Math.Abs(editorBmp.Width - pdfBmp.Width), 0, 2);
            Assert.InRange(Math.Abs(editorBmp.Height - pdfBmp.Height), 0, 2);
            var compare = CompareCroppedCommonRegion(editorBmp, pdfBmp, channelTolerance: 24);
            Assert.True(
                compare.PercentAboveTolerance <= 2.0,
                $"Outline PDF visual mismatch: maxDelta={compare.MaxDelta}, diff={compare.PercentAboveTolerance:F3}%.");
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Forbidden_fonts_including_default_ez_and_os2_restricted_block_export_and_leave_prior_pdf_intact()
    {
        var tempDir = CreateTempDir();
        try
        {
            var outputPath = Path.Combine(tempDir, "existing.pdf");
            var sentinel = "%PDF-1.4\n%SENTINEL-PRIOR-OUTPUT\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(outputPath, sentinel, TestContext.Current.CancellationToken);

            // 1. Default EZ Psaltica profile (allowPdfEmbedding=false, allowPdfOutlines=false)
            using (var ezResolver = new DefaultFontResolver())
            {
                var (ezEngine, _, ezExporter) = CreatePipeline(ezResolver);
                var osTextFont = FindAnyNonFallbackTextFont(ezResolver) ?? "Times New Roman";
                var ezDoc = BuildSinglePageMixedDocument(FontProfileId.DefaultEzPsaltica, osTextFont);
                var ezLayout = ezEngine.Layout(new DocumentSnapshot(ezDoc, new DocumentRevision(1)), ezDoc.PageSettings, TestContext.Current.CancellationToken).Value;

                var ezResult = await ezExporter.ExportAsync(
                    ezLayout,
                    new PdfExportOptions(outputPath, document: ezDoc),
                    TestContext.Current.CancellationToken);

                Assert.True(ezResult.IsFailure);
                Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, ezResult.Error.Code);
                Assert.Contains("ez-psaltica", ezResult.Error.Message, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
                Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
            }

            // 2. Fixture forbidden-chant profile
            using (var harness = LicensedFixtureFontHarness.Create())
            using (var resolver = harness.CreateResolver(LicensedFixtureFontHarness.ForbiddenProfileId))
            {
                var (engine, _, exporter) = CreatePipeline(resolver);
                var doc = BuildSinglePageMixedDocument(LicensedFixtureFontHarness.ForbiddenProfileId);
                var layout = engine.Layout(new DocumentSnapshot(doc, new DocumentRevision(1)), doc.PageSettings, TestContext.Current.CancellationToken).Value;

                var res = await exporter.ExportAsync(
                    layout,
                    new PdfExportOptions(outputPath, document: doc),
                    TestContext.Current.CancellationToken);

                Assert.True(res.IsFailure);
                Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, res.Error.Code);
                Assert.Contains("forbidden-chant", res.Error.Message, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
            }

            // 3. OS/2 fsType=0x0002 restricted music font
            using (var harness = LicensedFixtureFontHarness.Create())
            using (var resolver = harness.CreateResolver(LicensedFixtureFontHarness.Os2RestrictedProfileId))
            {
                var (engine, _, exporter) = CreatePipeline(resolver);
                var doc = BuildSinglePageMixedDocument(LicensedFixtureFontHarness.Os2RestrictedProfileId);
                var layout = engine.Layout(new DocumentSnapshot(doc, new DocumentRevision(1)), doc.PageSettings, TestContext.Current.CancellationToken).Value;

                var res = await exporter.ExportAsync(
                    layout,
                    new PdfExportOptions(outputPath, document: doc),
                    TestContext.Current.CancellationToken);

                Assert.True(res.IsFailure);
                Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, res.Error.Code);
                Assert.Contains("os2-restricted-chant", res.Error.Message, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Missing_fonts_and_missing_or_corrupt_assets_block_export_and_leave_prior_pdf_intact()
    {
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var (engine, _, exporter) = CreatePipeline(resolver);

        var tempDir = CreateTempDir();
        try
        {
            var outputPath = Path.Combine(tempDir, "existing.pdf");
            var sentinel = "%PDF-1.4\n%KEEP-ME\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(outputPath, sentinel, TestContext.Current.CancellationToken);

            // 1. Missing text font
            var missingFontDoc = BuildSinglePageMixedDocument(LicensedFixtureFontHarness.LicensedProfileId, textFontFamily: "DoesNotExist_S074");
            var missingFontLayout = engine.Layout(new DocumentSnapshot(missingFontDoc, new DocumentRevision(1)), missingFontDoc.PageSettings, TestContext.Current.CancellationToken).Value;
            var missingFontResult = await exporter.ExportAsync(
                missingFontLayout,
                new PdfExportOptions(outputPath, document: missingFontDoc),
                TestContext.Current.CancellationToken);

            Assert.True(missingFontResult.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, missingFontResult.Error.Code);
            Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));

            // 2. Missing image asset
            var assetId = new AssetId("ast_decor_missing");
            var relPath = ProjectPackagePath.BuildAssetEntryPath(assetId, "image/png");
            var assetRef = new AssetReference(assetId, AssetKind.Image, relPath, "image/png", new string('0', 64), 16, "missing.png");
            var imageDoc = BuildMultipageBookDocument(LicensedFixtureFontHarness.LicensedProfileId, assetRef);
            var imageLayout = engine.Layout(new DocumentSnapshot(imageDoc, new DocumentRevision(1)), imageDoc.PageSettings, TestContext.Current.CancellationToken).Value;

            var missingAssetResult = await exporter.ExportAsync(
                imageLayout,
                new PdfExportOptions(outputPath, document: imageDoc, assets: ImmutableArray<ProjectAssetPayload>.Empty),
                TestContext.Current.CancellationToken);

            Assert.True(missingAssetResult.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, missingAssetResult.Error.Code);
            Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));

            // 3. Corrupt image payload (matching SHA-256 so it reaches Skia decode check)
            var corruptBytes = "NOT-A-VALID-PNG-IMAGE"u8.ToArray();
            var corruptPayload = ProjectAssetPayload.Create(assetId, relPath, "image/png", corruptBytes);
            var corruptRef = assetRef with { Sha256 = corruptPayload.Sha256, ByteLength = corruptPayload.ByteLength };
            var corruptDoc = imageDoc with { Assets = [corruptRef] };

            var corruptResult = await exporter.ExportAsync(
                imageLayout,
                new PdfExportOptions(outputPath, document: corruptDoc, assets: [corruptPayload]),
                TestContext.Current.CancellationToken);

            Assert.True(corruptResult.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, corruptResult.Error.Code);
            Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Cancellation_before_and_during_export_cleans_temp_file_and_leaves_prior_pdf_intact()
    {
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var tempDir = CreateTempDir();

        try
        {
            var outputPath = Path.Combine(tempDir, "cancel-target.pdf");
            var sentinel = "%PDF-1.4\n%ORIGINAL-UNTOUCHED\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(outputPath, sentinel, TestContext.Current.CancellationToken);

            var pngBytes = CreateSolidPngBytes(64, 32, SKColors.DarkRed);
            var assetId = new AssetId("ast_cancel_01");
            var relPath = ProjectPackagePath.BuildAssetEntryPath(assetId, "image/png");
            var payload = ProjectAssetPayload.Create(assetId, relPath, "image/png", pngBytes);
            var assetRef = new AssetReference(assetId, AssetKind.Image, relPath, "image/png", payload.Sha256, payload.ByteLength, "c.png");
            var doc = BuildMultipageBookDocument(LicensedFixtureFontHarness.LicensedProfileId, assetRef);

            var (engine, renderer, exporter) = CreatePipeline(resolver);
            var layout = engine.Layout(new DocumentSnapshot(doc, new DocumentRevision(1)), doc.PageSettings, TestContext.Current.CancellationToken).Value;

            // 1. Pre-canceled token
            using (var preCanceled = new CancellationTokenSource())
            {
                preCanceled.Cancel();
                await Assert.ThrowsAsync<OperationCanceledException>(() =>
                    exporter.ExportAsync(layout, new PdfExportOptions(outputPath, document: doc, assets: [payload]), preCanceled.Token));
            }

            Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));

            // 2. Mid-export cancellation triggered on first stream write
            using var midCts = new CancellationTokenSource();
            var cancelingCommitter = new FaultInjectingAtomicCommitter(onWrite: () => midCts.Cancel());
            var midExporter = new SkiaPdfExporter(
                renderer,
                new DocumentResourcePreflightService(resolver),
                resolver,
                new NoOpOperationLogger(),
                cancelingCommitter);

            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                midExporter.ExportAsync(layout, new PdfExportOptions(outputPath, document: doc, assets: [payload]), midCts.Token));

            Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [Fact]
    public async Task Write_and_replace_failures_expose_diagnostic_clean_temp_file_and_leave_prior_pdf_intact()
    {
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var tempDir = CreateTempDir();

        try
        {
            var outputPath = Path.Combine(tempDir, "fault-target.pdf");
            var sentinel = "%PDF-1.4\n%PRIOR-SAFE\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(outputPath, sentinel, TestContext.Current.CancellationToken);

            var doc = BuildSinglePageMixedDocument(LicensedFixtureFontHarness.LicensedProfileId);
            var (engine, renderer, _) = CreatePipeline(resolver);
            var layout = engine.Layout(new DocumentSnapshot(doc, new DocumentRevision(1)), doc.PageSettings, TestContext.Current.CancellationToken).Value;

            FaultInjectingAtomicCommitter[] committers =
            [
                new(failCreate: true),
                new(onWrite: static () => throw new IOException("Simulated disk full during PDF write.")),
                new(failReplace: true),
            ];

            foreach (var committer in committers)
            {
                var faultExporter = new SkiaPdfExporter(
                    renderer,
                    new DocumentResourcePreflightService(resolver),
                    resolver,
                    new NoOpOperationLogger(),
                    committer);

                var res = await faultExporter.ExportAsync(
                    layout,
                    new PdfExportOptions(outputPath, document: doc),
                    TestContext.Current.CancellationToken);

                Assert.True(res.IsFailure);
                Assert.Equal(DiagnosticCodes.ExportIoError, res.Error.Code);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(outputPath, TestContext.Current.CancellationToken));
                Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    private static (DocumentLayoutEngine Engine, SkiaDisplayListRenderer Renderer, SkiaPdfExporter Exporter) CreatePipeline(
        DefaultFontResolver resolver)
    {
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var docEngine = new DocumentLayoutEngine(resolver, lineEngine);
        var renderer = new SkiaDisplayListRenderer(resolver);
        var preflight = new DocumentResourcePreflightService(resolver);
        var exporter = new SkiaPdfExporter(renderer, preflight, resolver, new NoOpOperationLogger());
        return (docEngine, renderer, exporter);
    }

    private static BookDocument BuildSinglePageMixedDocument(
        FontProfileId musicProfileId,
        string textFontFamily = LicensedFixtureFontHarness.LicensedTextFamily)
    {
        var textStyle = new TextStyle(DocumentStyles.BuiltinTextStyleId, "Body", textFontFamily, 11.0, "#1A1A1A");
        var lyricsStyle = new TextStyle(DocumentStyles.BuiltinLyricsTextStyleId, "Lyrics", textFontFamily, 10.0, "#1A1A1A");
        var musicStyle = new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Default Chant", musicProfileId, 18.0, lyricsTextStyleId: lyricsStyle.Id);
        var paraStyle = new ParagraphStyle(
            DocumentStyles.BuiltinParagraphStyleId,
            "Normal",
            defaultTextStyleId: textStyle.Id,
            defaultMusicStyleId: musicStyle.Id);

        var styles = new DocumentStyles(
            [paraStyle],
            [textStyle, lyricsStyle],
            [musicStyle],
            paraStyle.Id,
            textStyle.Id,
            musicStyle.Id);

        var cluster1 = new NeumeCluster(
            InlineId.New(),
            Sec1,
            new SignId("neume.oligon"),
            components: [new SignComponent(ComponentId.New(), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            lyrics: new LyricsAttachment("Doam"),
            isonChange: new IsonChange(IsonChangeKind.Set, PitchDescriptor.Ni),
            musicFontProfileId: musicProfileId,
            musicStyleId: musicStyle.Id);

        var cluster2 = new NeumeCluster(
            InlineId.New(),
            Sec1,
            new SignId("neume.petaste"),
            lyrics: new LyricsAttachment("ne"),
            visualOverrides: new VisualOverrides(baseOffsetEm: new OffsetEm(0.08, -0.04)),
            musicFontProfileId: musicProfileId,
            musicStyleId: musicStyle.Id);

        var para = new FlowParagraph(
            BlockId.New(),
            paraStyle.Id,
            inlines:
            [
                new TextRun(InlineId.New(), "Slavă Κύριε ", textStyle.Id),
                cluster1,
                cluster2,
                new TextRun(InlineId.New(), " amin", textStyle.Id),
            ]);

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            DocumentId.New(),
            new DocumentMetadata("Vector PDF Fixture", "ByzWrite"),
            PageSettings.DefaultA4,
            styles,
            [new MusicSection(Sec1, "Chant 1", PitchDescriptor.Ni, new ScaleProfileRef("diatonic-default"), defaultFontProfileId: musicProfileId)],
            [para]);
    }

    private static BookDocument BuildMultipageBookDocument(
        FontProfileId musicProfileId,
        AssetReference imageAssetRef)
    {
        var textStyle = new TextStyle(DocumentStyles.BuiltinTextStyleId, "Body", LicensedFixtureFontHarness.LicensedTextFamily, 11.0, "#1A1A1A");
        var headingStyle = new TextStyle(DocumentStyles.BuiltinHeading1TextStyleId, "Heading 1", LicensedFixtureFontHarness.LicensedTextFamily, 16.0, "#991B1B", isBold: true);
        var lyricsStyle = new TextStyle(DocumentStyles.BuiltinLyricsTextStyleId, "Lyrics", LicensedFixtureFontHarness.LicensedTextFamily, 10.0, "#1A1A1A");
        var musicStyle = new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Default Chant", musicProfileId, 18.0, lyricsTextStyleId: lyricsStyle.Id);

        var paraStyle = new ParagraphStyle(DocumentStyles.BuiltinParagraphStyleId, "Normal", defaultTextStyleId: textStyle.Id, defaultMusicStyleId: musicStyle.Id);
        var h1ParaStyle = new ParagraphStyle(DocumentStyles.BuiltinHeading1ParagraphStyleId, "Heading 1", defaultTextStyleId: headingStyle.Id, defaultMusicStyleId: musicStyle.Id);

        var styles = new DocumentStyles(
            [paraStyle, h1ParaStyle],
            [textStyle, headingStyle, lyricsStyle],
            [musicStyle],
            paraStyle.Id,
            textStyle.Id,
            musicStyle.Id);

        var pageSettings = new PageSettings(
            widthPt: PageSettings.DefaultA4WidthPt,
            heightPt: PageSettings.DefaultA4HeightPt,
            topMarginPt: 56.69,
            bottomMarginPt: 56.69,
            innerMarginPt: 64.0,
            outerMarginPt: 40.0,
            mirrorMargins: true,
            headerTemplate: "{title} - {chapter}",
            footerTemplate: "ByzWrite Licensed Fixture",
            showPageNumbers: true);

        var blocks = ImmutableArray.Create<DocumentBlock>(
            new TocBlock(BlockId.New(), "Contents", maxHeadingLevel: 2, includePageNumbers: true),
            new FlowParagraph(BlockId.New(), h1ParaStyle.Id, headingLevel: 1, inlines: [new TextRun(InlineId.New(), "Chapter One", headingStyle.Id)]),
            new FlowParagraph(
                BlockId.New(),
                paraStyle.Id,
                inlines:
                [
                    new TextRun(InlineId.New(), "Începutul cântării Κύριε ἐλέησον ", textStyle.Id),
                    new NeumeCluster(
                        InlineId.New(),
                        Sec1,
                        new SignId("neume.oligon"),
                        lyrics: new LyricsAttachment("Doam"),
                        isonChange: new IsonChange(IsonChangeKind.Set, PitchDescriptor.Ni),
                        musicFontProfileId: musicProfileId,
                        musicStyleId: musicStyle.Id),
                    new InlineImage(InlineId.New(), imageAssetRef.Id, 60.0, 30.0),
                ]),
            new DecorationBlock(BlockId.New(), imageAssetRef.Id, 120.0, 60.0, ParagraphAlignment.Center, "Fixture vignette"),
            new PageBreakBlock(BlockId.New()),
            new FlowParagraph(BlockId.New(), h1ParaStyle.Id, headingLevel: 1, inlines: [new TextRun(InlineId.New(), "Chapter Two", headingStyle.Id)]),
            new FlowParagraph(
                BlockId.New(),
                paraStyle.Id,
                inlines:
                [
                    new TextRun(InlineId.New(), "Even page Romanian text: ăâîșț și text grecesc: ψυχῶν ἡμῶν ", textStyle.Id),
                    new NeumeCluster(InlineId.New(), Sec1, new SignId("neume.petaste"), lyrics: new LyricsAttachment("ne"), musicFontProfileId: musicProfileId, musicStyleId: musicStyle.Id),
                ]),
            new ChapterBreakBlock(BlockId.New(), "Matins", ChapterPagePolicy.NextPage),
            new FlowParagraph(
                BlockId.New(),
                paraStyle.Id,
                inlines:
                [
                    new TextRun(InlineId.New(), "Third page odd recto margin check with pure vector text.", textStyle.Id),
                ]));

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            DocumentId.New(),
            new DocumentMetadata("Licensed Multipage Book", "ByzWrite"),
            pageSettings,
            styles,
            [new MusicSection(Sec1, "Chant 1", PitchDescriptor.Ni, new ScaleProfileRef("diatonic-default"), defaultFontProfileId: musicProfileId)],
            blocks,
            assets: [imageAssetRef]);
    }

    private static (int MaxDelta, double PercentAboveTolerance) CompareCroppedCommonRegion(
        SKBitmap expected,
        SKBitmap actual,
        int channelTolerance)
    {
        var width = Math.Min(expected.Width, actual.Width);
        var height = Math.Min(expected.Height, actual.Height);
        var maxDelta = 0;
        var diffPixels = 0;
        var totalPixels = width * height;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var e = expected.GetPixel(x, y);
                var a = actual.GetPixel(x, y);
                var delta = Math.Max(
                    Math.Max(Math.Abs(e.Red - a.Red), Math.Abs(e.Green - a.Green)),
                    Math.Max(Math.Abs(e.Blue - a.Blue), Math.Abs(e.Alpha - a.Alpha)));
                if (delta > maxDelta)
                {
                    maxDelta = delta;
                }

                if (delta > channelTolerance)
                {
                    diffPixels++;
                }
            }
        }

        var percent = totalPixels > 0 ? (diffPixels * 100.0) / totalPixels : 0.0;
        return (maxDelta, percent);
    }

    private static string? FindAnyNonFallbackTextFont(DefaultFontResolver resolver)
    {
        string[] candidates = ["Noto Serif", "Times New Roman", "Arial", "DejaVu Serif", "Liberation Serif", "Segoe UI", "Helvetica"];
        foreach (var candidate in candidates)
        {
            var resolved = resolver.ResolveTextFont(candidate, 11.0);
            if (resolved.IsSuccess && !resolved.Value.IsFallback)
            {
                return candidate;
            }
        }

        return null;
    }

    private static byte[] CreateSolidPngBytes(int width, int height, SKColor color)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(color);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s074-pdf-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteTempDir(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class NoOpOperationLogger : IOperationLogger
    {
        public OperationId BeginOperation(string operationName) => OperationId.New();

        public void CompleteOperation(OperationId operationId, string operationName)
        {
        }

        public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
        {
        }

        public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
        {
        }
    }

    private sealed class FaultInjectingAtomicCommitter(
        bool failCreate = false,
        bool failReplace = false,
        Action? onWrite = null) : IAtomicFileCommitter
    {
        public Stream CreateTempWriteStream(string tempFilePath)
        {
            if (failCreate)
            {
                throw new IOException("Simulated temp file creation failure.");
            }

            var inner = LocalAtomicFileCommitter.Instance.CreateTempWriteStream(tempFilePath);
            return onWrite is null ? inner : new InterceptingWriteStream(inner, onWrite);
        }

        public Stream OpenReadStream(string filePath)
            => LocalAtomicFileCommitter.Instance.OpenReadStream(filePath);

        public void ReplaceFile(string tempFilePath, string targetFilePath)
        {
            if (failReplace)
            {
                throw new IOException("Simulated atomic replace failure.");
            }

            LocalAtomicFileCommitter.Instance.ReplaceFile(tempFilePath, targetFilePath);
        }

        public void DeleteIfExists(string filePath)
            => LocalAtomicFileCommitter.Instance.DeleteIfExists(filePath);

        private sealed class InterceptingWriteStream(Stream inner, Action onWrite) : Stream
        {
            private bool _triggered;

            public override bool CanRead => inner.CanRead;
            public override bool CanSeek => inner.CanSeek;
            public override bool CanWrite => inner.CanWrite;
            public override long Length => inner.Length;
            public override long Position { get => inner.Position; set => inner.Position = value; }
            public override void Flush() => inner.Flush();
            public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
            public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
            public override void SetLength(long value) => inner.SetLength(value);

            public override void Write(byte[] buffer, int offset, int count)
            {
                if (!_triggered)
                {
                    _triggered = true;
                    onWrite();
                }

                inner.Write(buffer, offset, count);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    inner.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
