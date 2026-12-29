using System.Collections.Immutable;
using System.Runtime.Versioning;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Pdf;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.IntegrationTests.Layout;
using ByzWrite.IntegrationTests.Pdf;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using ByzWrite.Layout.Preflight;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class BookReopenAndPdfFidelityTests
{
    private readonly ITestOutputHelper _output;

    public BookReopenAndPdfFidelityTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public async Task Book_20_to_30_pages_author_save_move_reopen_and_vector_pdf_fidelity()
    {
        var ct = TestContext.Current.CancellationToken;
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var (textFont, supportsPolytonic) = LicensedFixtureFontHarness.ResolvePermittedPolytonicTextFont(resolver);
        var catalog = LoadProductionCatalog();
        var (engine, renderer, preflight, exporter, store) = CreatePipeline(resolver);

        var fixture = BookAuthoringFixtureBuilder.BuildRepresentativeAuthorBook(
            LicensedFixtureFontHarness.LicensedProfileId,
            textFont);

        var initialSnapshot = DocumentSnapshot.CreateInitial(fixture.Document);
        var validationDiagnostics = DocumentValidator.Validate(initialSnapshot, catalog);
        Assert.DoesNotContain(validationDiagnostics, static d => d.Severity == DiagnosticSeverity.Error);

        var layoutResult = engine.Layout(initialSnapshot, fixture.Document.PageSettings, ct);
        Assert.True(layoutResult.IsSuccess, layoutResult.IsFailure ? layoutResult.Error.Message : string.Empty);
        var layout = layoutResult.Value;

        Assert.InRange(layout.Pages.Length, 20, 30);
        Assert.True(layout.TocConverged, "Expected TOC to converge on 20–30 page book.");
        Assert.Equal(fixture.Anchors.HeadingBlockIds.Length, layout.TocEntries.Length);
        AssertTocMatchesActualHeadings(layout);

        if (supportsPolytonic)
        {
            AssertZeroNotDef(layout);
        }

        // Verify odd/even mirrored margins alternate across consecutive pages.
        AssertMirroredMarginsAlternate(layout, expectedRectoLeft: 64.0, expectedVersoLeft: 40.0);

        // Verify running furniture exists on pages.
        Assert.All(layout.Pages, static p => Assert.NotEmpty(p.Furniture));

        // Verify manual offset produces a measurable pt shift vs unadjusted sibling cluster.
        var unadjustedFrag = FindFragment(layout, fixture.Anchors.UnadjustedClusterId);
        var manualFrag = FindFragment(layout, fixture.Anchors.ManualOffsetClusterId);
        Assert.NotNull(unadjustedFrag);
        Assert.NotNull(manualFrag);
        var offsetDeltaY = Math.Abs(manualFrag.Value.Fragment.CoreBoundsPt.Top - unadjustedFrag.Value.Fragment.CoreBoundsPt.Top);
        var offsetDeltaX = Math.Abs(manualFrag.Value.Fragment.CoreBoundsPt.Left - unadjustedFrag.Value.Fragment.CoreBoundsPt.Left);
        Assert.True(offsetDeltaX > 0.5 || offsetDeltaY > 0.5, $"Expected measurable manual offset shift, got dX={offsetDeltaX:F3}pt dY={offsetDeltaY:F3}pt.");

        // Verify TOC renumbering after inserting a PageBreakBlock before mid-book chapter heading.
        var midHeadingBefore = layout.TocEntries.Single(e => e.TargetBlockId == fixture.Anchors.MidChapterHeadingBlockId).TargetPageNumber;
        var insertBreakTx = new EditTransaction(
            "Insert page break before mid chapter",
            [new InsertBlockOperation(IndexOfBlock(fixture.Document, fixture.Anchors.MidChapterHeadingBlockId), new PageBreakBlock(BlockId.New()))],
            DocumentSelection.Collapsed(CaretPosition.AtBlockStart(fixture.Anchors.MidChapterHeadingBlockId)));
        var editedResult = DocumentReducer.Apply(initialSnapshot, insertBreakTx, catalog);
        Assert.True(editedResult.IsSuccess);
        var relayoutAfterBreak = engine.Layout(editedResult.Value.Snapshot, editedResult.Value.Snapshot.Document.PageSettings, ct);
        Assert.True(relayoutAfterBreak.IsSuccess);
        Assert.True(relayoutAfterBreak.Value.TocConverged);
        var midHeadingAfter = relayoutAfterBreak.Value.TocEntries.Single(e => e.TargetBlockId == fixture.Anchors.MidChapterHeadingBlockId).TargetPageNumber;
        Assert.True(midHeadingAfter > midHeadingBefore, $"Expected mid chapter heading to advance after page break ({midHeadingBefore} -> {midHeadingAfter}).");

        var tempRoot = CreateTempDir();
        try
        {
            var dirA = Path.Combine(tempRoot, "dirA");
            var dirB = Path.Combine(tempRoot, "dirB");
            Directory.CreateDirectory(dirA);
            Directory.CreateDirectory(dirB);

            var bookPathA = Path.Combine(dirA, "m2-book-25p.psbook");
            var bookPathB = Path.Combine(dirB, "m2-book-25p-moved.psbook");

            var saveResult = await store.SavePackageAsync(
                bookPathA,
                fixture.Document,
                fixture.Assets,
                ImmutableArray<byte>.Empty,
                ct);
            Assert.True(saveResult.IsSuccess, saveResult.IsFailure ? saveResult.Error.Message : string.Empty);

            File.Move(bookPathA, bookPathB);
            Directory.Delete(dirA, recursive: true);

            var loadResult = await store.LoadPackageAsync(bookPathB, ProjectLoadOptions.Default, ct);
            Assert.True(loadResult.IsSuccess, loadResult.IsFailure ? loadResult.Error.Message : string.Empty);
            var pkg = loadResult.Value;

            // Verify preflight reports zero missing fonts/assets and identical export allowed.
            var preflightReport = preflight.Inspect(pkg.Document, pkg.Assets, pkg.Manifest);
            Assert.False(preflightReport.HasMissingFonts);
            Assert.False(preflightReport.HasFontHashOrVersionMismatch);
            Assert.False(preflightReport.HasMissingAssets);
            Assert.True(preflightReport.CanExportAsIdentical);

            // Verify preserved image aspect ratios (3:1 vignette, 1:1 cross).
            var reopenedDecor = pkg.Document.Blocks.OfType<DecorationBlock>().First();
            Assert.InRange(reopenedDecor.WidthPt / reopenedDecor.HeightPt, 2.98, 3.02);
            var reopenedInlineImg = pkg.Document.Blocks.OfType<FlowParagraph>().SelectMany(static p => p.Inlines).OfType<InlineImage>().First();
            Assert.InRange(reopenedInlineImg.WidthPt / reopenedInlineImg.HeightPt, 0.98, 1.02);

            // Verify manual VisualOverrides survived round-trip.
            var reopenedManual = pkg.Document.Blocks.OfType<FlowParagraph>()
                .SelectMany(static p => p.Inlines)
                .OfType<NeumeCluster>()
                .Single(c => c.Id == fixture.Anchors.ManualOffsetClusterId);
            Assert.Equal(0.25, reopenedManual.VisualOverrides.BaseOffsetEm.X, 4);
            Assert.Equal(-0.15, reopenedManual.VisualOverrides.BaseOffsetEm.Y, 4);

            // Re-layout reopened document and confirm exact parity with pre-save layout.
            var reopenedLayoutRes = engine.Layout(new DocumentSnapshot(pkg.Document, DocumentRevision.Initial), pkg.Document.PageSettings, ct);
            Assert.True(reopenedLayoutRes.IsSuccess);
            var reopenedLayout = reopenedLayoutRes.Value;
            Assert.Equal(layout.Pages.Length, reopenedLayout.Pages.Length);
            Assert.Equal(layout.TocEntries.Length, reopenedLayout.TocEntries.Length);
            for (var i = 0; i < layout.TocEntries.Length; i++)
            {
                Assert.Equal(layout.TocEntries[i].TargetBlockId, reopenedLayout.TocEntries[i].TargetBlockId);
                Assert.Equal(layout.TocEntries[i].TargetPageNumber, reopenedLayout.TocEntries[i].TargetPageNumber);
            }

            // Export vector PDF from reopened package using the exact same profile.
            var pdfPath = Path.Combine(dirB, "m2-book-25p.pdf");
            var exportResult = await exporter.ExportAsync(
                reopenedLayout,
                new PdfExportOptions(
                    pdfPath,
                    embedPermittedFonts: true,
                    title: pkg.Document.Metadata.Title,
                    author: pkg.Document.Metadata.Author,
                    requireIdenticalFonts: true,
                    allowAuthorizedOutlines: true,
                    document: pkg.Document,
                    assets: pkg.Assets,
                    manifest: pkg.Manifest),
                ct);
            Assert.True(exportResult.IsSuccess, exportResult.IsFailure ? exportResult.Error.Message : string.Empty);
            Assert.Empty(Directory.GetFiles(dirB, "*.tmp"));

            var pdfBytes = await File.ReadAllBytesAsync(pdfPath, ct);
            var inspection = PdfStructureInspector.Inspect(pdfBytes);
            Assert.True(inspection.HasValidHeader);
            Assert.True(inspection.HasValidEof);
            Assert.True(inspection.FontFile2Count > 0);
            Assert.Equal(reopenedLayout.Pages.Length, inspection.Pages.Count);
            Assert.Equal(reopenedLayout.Pages.Length, PdfStructureInspector.GetPdfiumPageCount(pdfBytes));

            // Confirm no wholesale full-page bitmap XObject exists anywhere in the PDF.
            foreach (var imgObj in inspection.ImageXObjects)
            {
                Assert.True(
                    imgObj.WidthPx <= 300 && imgObj.HeightPx <= 120,
                    $"Unexpected large bitmap XObject ({imgObj.WidthPx}x{imgObj.HeightPx}) — page must remain vector.");
            }

            Assert.Contains(inspection.ImageXObjects, static img => img.WidthPx == BookAuthoringFixtureBuilder.VignetteWidthPx && img.HeightPx == BookAuthoringFixtureBuilder.VignetteHeightPx);
            Assert.Contains(inspection.ImageXObjects, static img => img.WidthPx == BookAuthoringFixtureBuilder.InlineCrossWidthPx && img.HeightPx == BookAuthoringFixtureBuilder.InlineCrossHeightPx);

            // Check MediaBox and PDFium page dimensions across every page.
            for (var p = 0; p < reopenedLayout.Pages.Length; p++)
            {
                var page = reopenedLayout.Pages[p];
                var pdfPage = inspection.Pages[p];
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Height - page.SizePt.Height), 0.0, 1.0);
                var pdfiumSize = PdfStructureInspector.GetPdfiumPageSizePt(pdfBytes, p);
                Assert.InRange(Math.Abs(pdfiumSize.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfiumSize.Height - page.SizePt.Height), 0.0, 1.0);
                PageRenderGeometryComparer.AssertGlyphPositionsPresentInPdfPage(page, pdfPage, tolerancePt: 0.5);
            }

            // Explicitly verify manual-offset cluster glyph position matches PDF coordinate.
            var reopenedManualHit = FindFragment(reopenedLayout, fixture.Anchors.ManualOffsetClusterId)!.Value;
            var manualRunOrigin = reopenedLayout.Pages[reopenedManualHit.PageIndex].Lines
                .Where(l => l.BlockId == fixture.Anchors.OffsetComparisonParagraphId)
                .SelectMany(static l => l.GlyphRuns)
                .Where(r => !r.Glyphs.IsEmpty)
                .Select(static r => r.Glyphs[0].PositionPt)
                .FirstOrDefault(pt => pt.X >= reopenedManualHit.Fragment.CoreBoundsPt.Left - 2.0 &&
                                      pt.X <= reopenedManualHit.Fragment.CoreBoundsPt.Right + 2.0 &&
                                      pt.Y >= reopenedManualHit.Fragment.CoreBoundsPt.Top - 2.0 &&
                                      pt.Y <= reopenedManualHit.Fragment.CoreBoundsPt.Bottom + 2.0);
            if (manualRunOrigin != default)
            {
                PageRenderGeometryComparer.AssertPointPresentInPdfPage(
                    manualRunOrigin,
                    inspection.Pages[reopenedManualHit.PageIndex],
                    "manual-offset cluster glyph",
                    tolerancePt: 0.5);
            }

            // Rasterize representative pages at 144 DPI and compare editor vs independent PDFium render.
            var decodedAssets = DecodeImages(pkg.Assets);
            try
            {
                var samplePages = new SortedSet<int>
                {
                    0, // TOC
                    reopenedManualHit.PageIndex, // Mixed/compound/manual-offset chapter 1
                    Math.Min(reopenedLayout.Pages.Length - 1, 2), // Even/verso mirrored page
                    reopenedLayout.Pages.Length / 2, // Mid-book chapter
                    reopenedLayout.Pages.Length - 1, // Final page
                };

                var maxDiffPct = 0.0;
                var maxInkDelta = 0;

                foreach (var pageIdx in samplePages)
                {
                    var page = reopenedLayout.Pages[pageIdx];
                    var editorPng = renderer.RenderPageToPng(
                        page,
                        dpi: 144.0,
                        new PageRenderOptions(ClearBackground: true, BackgroundColorHex: "#FFFFFF", DrawPageBorder: false),
                        id => decodedAssets.TryGetValue(id, out var img) ? img : null);
                    Assert.True(editorPng.IsSuccess);
                    var pdfPng = PdfStructureInspector.RasterizePageToPngBytes(pdfBytes, pageIdx, dpi: 144);

                    using var editorBmp = SKBitmap.Decode(editorPng.Value);
                    using var pdfBmp = SKBitmap.Decode(pdfPng);
                    Assert.NotNull(editorBmp);
                    Assert.NotNull(pdfBmp);

                    var cmp = PageRenderGeometryComparer.Compare(editorBmp, pdfBmp, channelTolerance: 24, antialiasRadiusPx: 1);
                    maxDiffPct = Math.Max(maxDiffPct, cmp.PercentPixelsAboveTolerance);
                    var pageInkMax = Math.Max(
                        Math.Max(cmp.InkLeftDeltaPx, cmp.InkTopDeltaPx),
                        Math.Max(cmp.InkRightDeltaPx, cmp.InkBottomDeltaPx));
                    maxInkDelta = Math.Max(maxInkDelta, pageInkMax);

                    Assert.InRange(cmp.WidthDeltaPx, 0, 2);
                    Assert.InRange(cmp.HeightDeltaPx, 0, 2);
                    _output.WriteLine(
                        $"  [20-30p] page={pageIdx}: inkDelta=({cmp.InkLeftDeltaPx},{cmp.InkTopDeltaPx},{cmp.InkRightDeltaPx},{cmp.InkBottomDeltaPx})px, diffPct={cmp.PercentPixelsAboveTolerance:F4}%, diffPx={cmp.MaxDiffPixelsOutsideTolerance}, editorInk={cmp.EditorPrimaryInkPixels}, pdfInk={cmp.PdfPrimaryInkPixels}, rubric=({cmp.EditorRubricRedPixels},{cmp.PdfRubricRedPixels})");
                    Assert.True(pageInkMax <= 3, $"Page {pageIdx} ink bbox delta {pageInkMax}px exceeded 3px tolerance.");
                    Assert.True(cmp.PercentPixelsAboveTolerance <= 1.0, $"Page {pageIdx} antialias-tolerant diff {cmp.PercentPixelsAboveTolerance:F3}% exceeded 1.0%.");
                    Assert.True(cmp.EditorPrimaryInkPixels > 0 && cmp.PdfPrimaryInkPixels > 0);
                    if (pageIdx == reopenedManualHit.PageIndex)
                    {
                        Assert.True(cmp.EditorRubricRedPixels > 0 && cmp.PdfRubricRedPixels > 0, $"Page {pageIdx} missing rubric red ink in editor/PDF comparison.");
                    }
                }

                _output.WriteLine(
                    $"S07.5 20-30p book PASS: pages={reopenedLayout.Pages.Length}, textFont={textFont}, polytonic={supportsPolytonic}, tocEntries={reopenedLayout.TocEntries.Length}, maxInkDeltaPx={maxInkDelta}, maxDiffPct={maxDiffPct:F4}%, midHeading={midHeadingBefore}->{midHeadingAfter}, pdfBytes={pdfBytes.Length}");
            }
            finally
            {
                DisposeImages(decodedAssets);
            }
        }
        finally
        {
            DeleteTempDir(tempRoot);
        }
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public async Task Book_200_plus_pages_save_move_reopen_toc_pagination_and_vector_pdf_fidelity()
    {
        var ct = TestContext.Current.CancellationToken;
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.LicensedProfileId);
        var (textFont, supportsPolytonic) = LicensedFixtureFontHarness.ResolvePermittedPolytonicTextFont(resolver);
        var catalog = LoadProductionCatalog();
        var (engine, renderer, preflight, exporter, store) = CreatePipeline(resolver);

        var fixture = BookAuthoringFixtureBuilder.BuildLargeRepresentativeBook(
            LicensedFixtureFontHarness.LicensedProfileId,
            textFont);

        var snapshot = DocumentSnapshot.CreateInitial(fixture.Document);
        var validationDiagnostics = DocumentValidator.Validate(snapshot, catalog);
        Assert.DoesNotContain(validationDiagnostics, static d => d.Severity == DiagnosticSeverity.Error);

        var layoutResult = engine.Layout(snapshot, fixture.Document.PageSettings, ct);
        Assert.True(layoutResult.IsSuccess, layoutResult.IsFailure ? layoutResult.Error.Message : string.Empty);
        var layout = layoutResult.Value;

        Assert.True(layout.Pages.Length >= 200, $"Expected >= 200 pages, got {layout.Pages.Length}.");
        Assert.True(layout.TocConverged, "Expected TOC to converge on 200+ page book.");
        Assert.Equal(fixture.Anchors.HeadingBlockIds.Length, layout.TocEntries.Length);
        Assert.True(layout.TocEntries.Any(static e => e.TargetPageNumber >= 200), "Expected TOC to include 3-digit page numbers (>= 200).");
        AssertTocMatchesActualHeadings(layout);
        AssertMirroredMarginsAlternate(layout, expectedRectoLeft: 64.0, expectedVersoLeft: 40.0);

        // Verify SkiaPagePictureCache stays bounded while sweeping 200+ pages.
        using (var cache = new SkiaPagePictureCache(renderer, maxCachedPages: 8))
        {
            var opts = new PageRenderOptions(ClearBackground: true, DrawPageBorder: false);
            for (var i = 0; i < 24; i++)
            {
                var idx = (i * 9) % layout.Pages.Length;
                var prep = cache.PreparePage(layout, layout.Pages[idx], opts);
                Assert.True(prep.IsSuccess);
                Assert.True(cache.GetMetrics().CachedPageCount <= 8);
            }
        }

        var tempRoot = CreateTempDir();
        try
        {
            var dirA = Path.Combine(tempRoot, "dirA");
            var dirB = Path.Combine(tempRoot, "dirB");
            Directory.CreateDirectory(dirA);
            Directory.CreateDirectory(dirB);

            var bookPathA = Path.Combine(dirA, "m2-book-200p.psbook");
            var bookPathB = Path.Combine(dirB, "m2-book-200p-moved.psbook");

            var saveResult = await store.SavePackageAsync(
                bookPathA,
                fixture.Document,
                fixture.Assets,
                ImmutableArray<byte>.Empty,
                ct);
            Assert.True(saveResult.IsSuccess);

            File.Move(bookPathA, bookPathB);
            Directory.Delete(dirA, recursive: true);

            var loadResult = await store.LoadPackageAsync(bookPathB, ProjectLoadOptions.Default, ct);
            Assert.True(loadResult.IsSuccess);
            var pkg = loadResult.Value;

            var preflightReport = preflight.Inspect(pkg.Document, pkg.Assets, pkg.Manifest);
            Assert.True(preflightReport.CanExportAsIdentical);

            var reopenedLayoutRes = engine.Layout(new DocumentSnapshot(pkg.Document, DocumentRevision.Initial), pkg.Document.PageSettings, ct);
            Assert.True(reopenedLayoutRes.IsSuccess);
            var reopenedLayout = reopenedLayoutRes.Value;
            Assert.Equal(layout.Pages.Length, reopenedLayout.Pages.Length);
            Assert.Equal(layout.TocEntries.Length, reopenedLayout.TocEntries.Length);

            var pdfPath = Path.Combine(dirB, "m2-book-200p.pdf");
            var exportResult = await exporter.ExportAsync(
                reopenedLayout,
                new PdfExportOptions(
                    pdfPath,
                    embedPermittedFonts: true,
                    title: pkg.Document.Metadata.Title,
                    author: pkg.Document.Metadata.Author,
                    requireIdenticalFonts: true,
                    allowAuthorizedOutlines: true,
                    document: pkg.Document,
                    assets: pkg.Assets,
                    manifest: pkg.Manifest),
                ct);
            Assert.True(exportResult.IsSuccess, exportResult.IsFailure ? exportResult.Error.Message : string.Empty);

            var pdfBytes = await File.ReadAllBytesAsync(pdfPath, ct);
            var inspection = PdfStructureInspector.Inspect(pdfBytes);
            Assert.True(inspection.HasValidHeader);
            Assert.True(inspection.HasValidEof);
            Assert.True(inspection.FontFile2Count > 0);
            Assert.Equal(reopenedLayout.Pages.Length, inspection.Pages.Count);
            Assert.Equal(reopenedLayout.Pages.Length, PdfStructureInspector.GetPdfiumPageCount(pdfBytes));

            foreach (var imgObj in inspection.ImageXObjects)
            {
                Assert.True(
                    imgObj.WidthPx <= 300 && imgObj.HeightPx <= 120,
                    $"Unexpected large bitmap XObject ({imgObj.WidthPx}x{imgObj.HeightPx}) in 200+ page PDF.");
            }

            // Verify dimensions on every page.
            for (var p = 0; p < reopenedLayout.Pages.Length; p++)
            {
                var page = reopenedLayout.Pages[p];
                var pdfPage = inspection.Pages[p];
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfPage.MediaBoxPt.Height - page.SizePt.Height), 0.0, 1.0);
                var pdfiumSize = PdfStructureInspector.GetPdfiumPageSizePt(pdfBytes, p);
                Assert.InRange(Math.Abs(pdfiumSize.Width - page.SizePt.Width), 0.0, 1.0);
                Assert.InRange(Math.Abs(pdfiumSize.Height - page.SizePt.Height), 0.0, 1.0);
            }

            // Visual & geometric comparison across 5 representative pages (TOC, early odd, early even, middle, final).
            var decodedAssets = DecodeImages(pkg.Assets);
            try
            {
                var samplePages = new SortedSet<int>
                {
                    0,
                    1,
                    2,
                    reopenedLayout.Pages.Length / 2,
                    reopenedLayout.Pages.Length - 1,
                };

                var maxDiffPct = 0.0;
                var maxInkDelta = 0;

                foreach (var pageIdx in samplePages)
                {
                    var page = reopenedLayout.Pages[pageIdx];
                    PageRenderGeometryComparer.AssertGlyphPositionsPresentInPdfPage(page, inspection.Pages[pageIdx], tolerancePt: 0.5);

                    var editorPng = renderer.RenderPageToPng(
                        page,
                        dpi: 144.0,
                        new PageRenderOptions(ClearBackground: true, BackgroundColorHex: "#FFFFFF", DrawPageBorder: false),
                        id => decodedAssets.TryGetValue(id, out var img) ? img : null);
                    Assert.True(editorPng.IsSuccess);
                    var pdfPng = PdfStructureInspector.RasterizePageToPngBytes(pdfBytes, pageIdx, dpi: 144);

                    using var editorBmp = SKBitmap.Decode(editorPng.Value);
                    using var pdfBmp = SKBitmap.Decode(pdfPng);
                    Assert.NotNull(editorBmp);
                    Assert.NotNull(pdfBmp);

                    var cmp = PageRenderGeometryComparer.Compare(editorBmp, pdfBmp, channelTolerance: 24, antialiasRadiusPx: 1);
                    maxDiffPct = Math.Max(maxDiffPct, cmp.PercentPixelsAboveTolerance);
                    var pageInkMax = Math.Max(
                        Math.Max(cmp.InkLeftDeltaPx, cmp.InkTopDeltaPx),
                        Math.Max(cmp.InkRightDeltaPx, cmp.InkBottomDeltaPx));
                    maxInkDelta = Math.Max(maxInkDelta, pageInkMax);

                    Assert.InRange(cmp.WidthDeltaPx, 0, 2);
                    Assert.InRange(cmp.HeightDeltaPx, 0, 2);
                    _output.WriteLine(
                        $"  [200+p] page={pageIdx}: inkDelta=({cmp.InkLeftDeltaPx},{cmp.InkTopDeltaPx},{cmp.InkRightDeltaPx},{cmp.InkBottomDeltaPx})px, diffPct={cmp.PercentPixelsAboveTolerance:F4}%, diffPx={cmp.MaxDiffPixelsOutsideTolerance}, editorInk={cmp.EditorPrimaryInkPixels}, pdfInk={cmp.PdfPrimaryInkPixels}, rubric=({cmp.EditorRubricRedPixels},{cmp.PdfRubricRedPixels})");
                    Assert.True(pageInkMax <= 3, $"Page {pageIdx} ink bbox delta {pageInkMax}px exceeded 3px tolerance.");
                    Assert.True(cmp.PercentPixelsAboveTolerance <= 1.0, $"Page {pageIdx} antialias-tolerant diff {cmp.PercentPixelsAboveTolerance:F3}% exceeded 1.0%.");
                    if (pageIdx == 1)
                    {
                        Assert.True(cmp.EditorRubricRedPixels > 0 && cmp.PdfRubricRedPixels > 0, $"Page {pageIdx} missing rubric red ink in editor/PDF comparison.");
                    }
                }

                _output.WriteLine(
                    $"S07.5 200+p book PASS: pages={reopenedLayout.Pages.Length}, textFont={textFont}, polytonic={supportsPolytonic}, tocEntries={reopenedLayout.TocEntries.Length}, maxTocPage={reopenedLayout.TocEntries.Max(static e => e.TargetPageNumber)}, maxInkDeltaPx={maxInkDelta}, maxDiffPct={maxDiffPct:F4}%, pdfBytes={pdfBytes.Length}");
            }
            finally
            {
                DisposeImages(decodedAssets);
            }
        }
        finally
        {
            DeleteTempDir(tempRoot);
        }
    }

    [Fact]
    public async Task Forbidden_profile_remains_explicitly_blocked_from_book_pdf_export_under_ADR_003()
    {
        var ct = TestContext.Current.CancellationToken;
        using var harness = LicensedFixtureFontHarness.Create();
        using var resolver = harness.CreateResolver(LicensedFixtureFontHarness.ForbiddenProfileId);
        var (engine, _, _, exporter, _) = CreatePipeline(resolver);

        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "forbidden-blocked.pdf");
            var sentinel = "%PDF-1.4\n%PRIOR-FORBIDDEN-BOOK\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(pdfPath, sentinel, ct);

            var fixture = BookAuthoringFixtureBuilder.BuildRepresentativeAuthorBook(
                LicensedFixtureFontHarness.ForbiddenProfileId,
                "Times New Roman");

            var layoutRes = engine.Layout(DocumentSnapshot.CreateInitial(fixture.Document), fixture.Document.PageSettings, ct);
            Assert.True(layoutRes.IsSuccess);

            var exportResult = await exporter.ExportAsync(
                layoutRes.Value,
                new PdfExportOptions(
                    pdfPath,
                    embedPermittedFonts: true,
                    requireIdenticalFonts: true,
                    allowAuthorizedOutlines: true,
                    document: fixture.Document,
                    assets: fixture.Assets),
                ct);

            Assert.True(exportResult.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, exportResult.Error.Code);
            Assert.Contains(LicensedFixtureFontHarness.ForbiddenProfileId.Value, exportResult.Error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(sentinel, await File.ReadAllBytesAsync(pdfPath, ct));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    private static (
        DocumentLayoutEngine Engine,
        SkiaDisplayListRenderer Renderer,
        DocumentResourcePreflightService Preflight,
        SkiaPdfExporter Exporter,
        PsbookProjectStore Store) CreatePipeline(DefaultFontResolver resolver)
    {
        var shaper = new HarfBuzzTextShaper(resolver);
        var glyphMetrics = new HarfBuzzNotationGlyphMetricsProvider(resolver);
        var composer = new ClusterComposer(resolver, glyphMetrics, shaper);
        var lineEngine = new SingleLineLayoutEngine(resolver, shaper, composer);
        var docEngine = new DocumentLayoutEngine(resolver, lineEngine);
        var renderer = new SkiaDisplayListRenderer(resolver);
        var preflight = new DocumentResourcePreflightService(resolver);
        var logger = new NoOpOperationLogger();
        var exporter = new SkiaPdfExporter(renderer, preflight, resolver, logger);
        var store = new PsbookProjectStore(new ProductionCatalogProvider(LoadProductionCatalog()), resolver, logger, LocalAtomicFileCommitter.Instance);
        return (docEngine, renderer, preflight, exporter, store);
    }

    private sealed class ProductionCatalogProvider(NotationCatalog catalog) : ByzWrite.Application.Services.INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }

    private static NotationCatalog LoadProductionCatalog()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "catalog-v1.json");
        var json = File.ReadAllText(path);
        var result = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static void AssertTocMatchesActualHeadings(LayoutSnapshot layout)
    {
        foreach (var entry in layout.TocEntries)
        {
            var actualPage = layout.Pages.FirstOrDefault(p => p.Lines.Any(l => l.BlockId == entry.TargetBlockId));
            Assert.NotNull(actualPage);
            Assert.Equal(actualPage.PageIndex + 1, entry.TargetPageNumber);
        }
    }

    private static void AssertZeroNotDef(LayoutSnapshot layout)
    {
        foreach (var page in layout.Pages)
        {
            foreach (var line in page.Lines)
            {
                foreach (var run in line.GlyphRuns)
                {
                    Assert.All(run.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));
                }
            }

            foreach (var furniture in page.Furniture)
            {
                foreach (var run in furniture.Line.GlyphRuns)
                {
                    Assert.All(run.Glyphs, static g => Assert.NotEqual(0u, g.GlyphId));
                }
            }
        }
    }

    private static void AssertMirroredMarginsAlternate(
        LayoutSnapshot layout,
        double expectedRectoLeft,
        double expectedVersoLeft)
    {
        for (var p = 0; p < layout.Pages.Length; p++)
        {
            var expectedLeft = (p % 2 == 0) ? expectedRectoLeft : expectedVersoLeft;
            Assert.Equal(expectedLeft, layout.Pages[p].ContentBoundsPt.Left, 2);
        }
    }

    private static (int PageIndex, LineFragment Fragment)? FindFragment(LayoutSnapshot layout, InlineId inlineId)
    {
        for (var p = 0; p < layout.Pages.Length; p++)
        {
            foreach (var frag in layout.Pages[p].Fragments)
            {
                if (frag.InlineId == inlineId)
                {
                    return (p, frag);
                }
            }
        }

        return null;
    }

    private static int IndexOfBlock(BookDocument document, BlockId blockId)
    {
        for (var i = 0; i < document.Blocks.Length; i++)
        {
            if (document.Blocks[i].Id == blockId)
            {
                return i;
            }
        }

        return -1;
    }

    private static Dictionary<AssetId, SKImage> DecodeImages(ImmutableArray<ProjectAssetPayload> assets)
    {
        var map = new Dictionary<AssetId, SKImage>();
        foreach (var payload in assets)
        {
            using var data = SKData.CreateCopy(payload.Content.AsSpan());
            var image = SKImage.FromEncodedData(data);
            if (image is not null)
            {
                map[payload.AssetId] = image;
            }
        }

        return map;
    }

    private static void DisposeImages(Dictionary<AssetId, SKImage> images)
    {
        foreach (var img in images.Values)
        {
            img.Dispose();
        }

        images.Clear();
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s075-int-{Guid.NewGuid():N}");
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
}
