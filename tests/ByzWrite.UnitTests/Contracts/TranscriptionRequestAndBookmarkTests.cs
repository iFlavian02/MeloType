using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class TranscriptionRequestAndBookmarkTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private static readonly byte[] MinimalPngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    private sealed class FakeCapturingTranscriptionProvider : ITranscriptionProvider
    {
        public List<TranscriptionRequest> CapturedRequests { get; } = [];

        public Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
            TranscriptionRequest request,
            CancellationToken cancellationToken = default)
        {
            CapturedRequests.Add(request);
            var proposal = new TranscriptionProposal(
                request.RequestId,
                ContractVersions.TranscriptionContractVersion,
                request.NotationCatalogVersion,
                "fake-provider",
                "fake-model-v0",
                hasLeadingContext: false,
                lines: ImmutableArray<TranscriptionLineProposal>.Empty);
            return Task.FromResult(Result.Ok(proposal));
        }
    }

    [Fact]
    public void ValidateRequest_accepts_valid_request_and_rejects_invalid_fields()
    {
        var valid = new TranscriptionRequest(
            requestId: TranscriptionRequest.CreateRequestId(),
            contractVersion: ContractVersions.TranscriptionContractVersion,
            notationCatalogVersion: Catalog.CatalogVersion,
            sourcePage: 0,
            region: new TranscriptionRegion(10, 20, 120, 48, 0.0),
            imageMediaType: "image/png",
            imageBase64: Convert.ToBase64String(MinimalPngBytes),
            languages: ["ro", "el"],
            hints: new TranscriptionOptions(ExpectPolytonicGreek: true, DetectIson: true, DetectMartyria: true));

        Assert.Empty(TranscriptionContractValidator.ValidateRequest(valid));

        var roundTripJson = TranscriptionJsonCodec.SerializeRequest(valid);
        var reparsed = TranscriptionContractValidator.ParseAndValidateRequest(roundTripJson);
        Assert.True(reparsed.IsSuccess);
        Assert.Equal(valid, reparsed.Value);

        // Negative source page
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { SourcePage = -1 }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);

        // Unsupported contract version
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { ContractVersion = "2.0.0" }),
            d => d.Code == DiagnosticCodes.ContractUnsupportedVersion);

        // Invalid notation catalog version
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { NotationCatalogVersion = "not-a-semver" }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);

        // Non-positive and non-finite region
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { Region = new TranscriptionRegion(0, 0, 0, 10) }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { Region = new TranscriptionRegion(double.NaN, 0, 10, 10) }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);

        // Invalid media type
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { ImageMediaType = "application/pdf" }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);

        // Invalid base64
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { ImageBase64 = "not!valid!base64!!!" }),
            d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);

        // Empty languages
        Assert.Contains(
            TranscriptionContractValidator.ValidateRequest(valid with { Languages = ImmutableArray<string>.Empty }),
            d => d.Code == DiagnosticCodes.ContractMissingRequiredField);
    }

    [Fact]
    public async Task BuildRequest_and_CaptureSubmission_produce_region_only_schema_valid_payloads_for_pdf_photo_and_clipboard()
    {
        var doc = CreateDocumentWithMixedInlines(out var para, out var run1, out var cluster1, out var cluster2, out var run2);
        using var session = new EditorSession(doc, Catalog);
        session.MoveCaret(CaretPosition.AfterInline(para.Id, cluster1.Id));

        var fixedTime = new DateTimeOffset(2026, 12, 30, 1, 30, 0, TimeSpan.Zero);
        var fakeProvider = new FakeCapturingTranscriptionProvider();

        // 1. PDF crop with explicit PdfPageMetrics
        var metrics = new PdfPageMetrics(
            PageIndex: 2,
            MediaBoxPt: new PdfBoxPt(0, 0, 600, 800),
            CropBoxPt: new PdfBoxPt(50, 100, 450, 700),
            IntrinsicRotationDegrees: 90,
            DisplayedWidthPt: 600,
            DisplayedHeightPt: 400,
            HasExplicitCropBox: true);
        var pdfRecipe = new PdfCropPreparationRecipe(
            pageIndex: 2,
            pageBoxPt: new PdfBoxPt(100, 200, 300, 360),
            viewRotationDegrees: 90,
            parameters: new CropCorrectionParameters(TargetPdfDpi: 300, DeskewAngleDegrees: 2.5));
        var pdfCrop = new PreparedCropResult(
            pngBytes: MinimalPngBytes.ToImmutableArray(),
            pixelWidth: 834,
            pixelHeight: 667,
            sourceCropPixelWidth: 834,
            sourceCropPixelHeight: 667,
            effectivePdfDpi: 300,
            appliedScaleFactor: 1.0,
            colorPolicy: CropColorPolicy.PreserveColor,
            appliedDeskew: true,
            appliedPerspectiveCorrection: false,
            wasResolutionClamped: false,
            pdfRecipe: pdfRecipe);

        var pdfSubmission = TranscriptionRequestBuilder.CaptureSubmission(
            pdfCrop,
            session,
            TranscriptionSourceKind.PdfPage,
            pdfPageMetrics: metrics,
            options: new TranscriptionRequestCaptureOptions(languages: ["el", "ro", "el"]),
            clock: () => fixedTime);

        Assert.True(pdfSubmission.IsSuccess);
        var pdfReq = pdfSubmission.Value.Request;
        Assert.Equal(ContractVersions.TranscriptionContractVersion, pdfReq.ContractVersion);
        Assert.Equal(Catalog.CatalogVersion, pdfReq.NotationCatalogVersion);
        Assert.Equal(2, pdfReq.SourcePage);
        Assert.Equal(182.5, pdfReq.Region.RotationDegrees, precision: 6);
        Assert.Equal(["el", "ro"], pdfReq.Languages);
        Assert.NotNull(pdfReq.Hints);
        Assert.True(pdfReq.Hints.ExpectPolytonicGreek);
        Assert.True(Convert.FromBase64String(pdfReq.ImageBase64).SequenceEqual(MinimalPngBytes));
        Assert.Equal(fixedTime, pdfSubmission.Value.CapturedAtUtc);
        Assert.Equal(cluster1.Id, pdfSubmission.Value.InsertionBookmark.LeftInlineId);
        Assert.Equal(cluster2.Id, pdfSubmission.Value.InsertionBookmark.RightInlineId);

        // Verify JSON contains ONLY the transcription-request schema properties and no private document data
        var pdfJson = TranscriptionJsonCodec.SerializeRequest(pdfReq);
        using (var jsonDoc = JsonDocument.Parse(pdfJson))
        {
            var expectedKeys = new HashSet<string>(StringComparer.Ordinal)
            {
                "requestId",
                "contractVersion",
                "notationCatalogVersion",
                "sourcePage",
                "region",
                "imageMediaType",
                "imageBase64",
                "languages",
                "hints",
            };
            var actualKeys = jsonDoc.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            Assert.True(actualKeys.SetEquals(expectedKeys));
        }

        Assert.DoesNotContain(doc.DocumentId.Value, pdfJson, StringComparison.Ordinal);
        Assert.DoesNotContain(run1.Text, pdfJson, StringComparison.Ordinal);
        Assert.DoesNotContain(run2.Text, pdfJson, StringComparison.Ordinal);
        Assert.DoesNotContain(para.Id.Value, pdfJson, StringComparison.Ordinal);

        // Compatible with ITranscriptionProvider fake without requiring any real provider
        var recognizeResult = await fakeProvider.RecognizeAsync(pdfReq, TestContext.Current.CancellationToken);
        Assert.True(recognizeResult.IsSuccess);
        Assert.Single(fakeProvider.CapturedRequests);

        // 2. Photo crop without explicit options (uses document PrimaryLanguage)
        var imageRecipe = new ImageCropPreparationRecipe(
            originalSha256: new string('a', 64),
            sourceTransform: new ImageSourceTransform(ImageExifOrientation.RightTop, 90),
            exifOrientedCropPixels: new PixelCropRect(15, 25, 200, 100),
            parameters: new CropCorrectionParameters(DeskewAngleDegrees: -1.5));
        var imageCrop = new PreparedCropResult(
            pngBytes: MinimalPngBytes.ToImmutableArray(),
            pixelWidth: 200,
            pixelHeight: 100,
            sourceCropPixelWidth: 200,
            sourceCropPixelHeight: 100,
            effectivePdfDpi: null,
            appliedScaleFactor: 1.0,
            colorPolicy: CropColorPolicy.PreserveColor,
            appliedDeskew: true,
            appliedPerspectiveCorrection: false,
            wasResolutionClamped: false,
            imageRecipe: imageRecipe);

        var imageSubmission = TranscriptionRequestBuilder.CaptureSubmission(
            imageCrop,
            session,
            TranscriptionSourceKind.ImageFile);
        Assert.True(imageSubmission.IsSuccess);
        Assert.Equal(0, imageSubmission.Value.Request.SourcePage);
        Assert.Equal(15, imageSubmission.Value.Request.Region.X);
        Assert.Equal(25, imageSubmission.Value.Request.Region.Y);
        Assert.Equal(200, imageSubmission.Value.Request.Region.Width);
        Assert.Equal(100, imageSubmission.Value.Request.Region.Height);
        Assert.Equal(88.5, imageSubmission.Value.Request.Region.RotationDegrees, precision: 6);
        Assert.Equal(["ro"], imageSubmission.Value.Request.Languages);
        Assert.False(imageSubmission.Value.Request.Hints!.ExpectPolytonicGreek);

        // 3. Clipboard crop without recipe falls back to ToTranscriptionRegion()
        var clipCrop = new PreparedCropResult(
            pngBytes: MinimalPngBytes.ToImmutableArray(),
            pixelWidth: 64,
            pixelHeight: 32,
            sourceCropPixelWidth: 64,
            sourceCropPixelHeight: 32,
            effectivePdfDpi: null,
            appliedScaleFactor: 1.0,
            colorPolicy: CropColorPolicy.PreserveColor,
            appliedDeskew: false,
            appliedPerspectiveCorrection: false,
            wasResolutionClamped: false);

        var clipSubmission = TranscriptionRequestBuilder.CaptureSubmission(
            clipCrop,
            session,
            TranscriptionSourceKind.ClipboardImage);
        Assert.True(clipSubmission.IsSuccess);
        Assert.Equal(TranscriptionSourceKind.ClipboardImage, clipSubmission.Value.SourceKind);
        Assert.Equal(new TranscriptionRegion(0, 0, 64, 32, 0), clipSubmission.Value.Request.Region);

        // 4. PDF crop without PdfPageMetrics falls back to PDF page box pt
        var pdfNoMetrics = TranscriptionRequestBuilder.BuildRequest(pdfCrop, Catalog, doc.Metadata);
        Assert.True(pdfNoMetrics.IsSuccess);
        Assert.Equal(100, pdfNoMetrics.Value.Region.X);
        Assert.Equal(200, pdfNoMetrics.Value.Region.Y);
        Assert.Equal(200, pdfNoMetrics.Value.Region.Width);
        Assert.Equal(160, pdfNoMetrics.Value.Region.Height);
        Assert.Equal(92.5, pdfNoMetrics.Value.Region.RotationDegrees, precision: 6);
    }

    [Fact]
    public void CaptureInsertionBookmark_stays_fixed_across_caret_motion_and_mode_switches()
    {
        var doc = CreateDocumentWithMixedInlines(out var para, out var run1, out var cluster1, out var cluster2, out var run2);
        using var session = new EditorSession(doc, Catalog);

        // Capture between cluster1 and cluster2 with Trailing affinity
        session.MoveCaret(CaretPosition.AfterInline(para.Id, cluster1.Id));
        var bookmarkBetween = session.CaptureInsertionBookmark();
        Assert.Equal(doc.DocumentId, bookmarkBetween.DocumentId);
        Assert.Equal(session.DocumentRevision, bookmarkBetween.InitialRevision);
        Assert.Equal(para.Id, bookmarkBetween.BlockId);
        Assert.Equal(cluster1.Id, bookmarkBetween.LeftInlineId);
        Assert.Equal(cluster2.Id, bookmarkBetween.RightInlineId);
        Assert.Equal(TextAffinity.Trailing, bookmarkBetween.Affinity);
        Assert.Null(bookmarkBetween.TextGraphemeOffset);

        // Capture BeforeInline(cluster2) -> Leading affinity
        session.MoveCaret(CaretPosition.BeforeInline(para.Id, cluster2.Id));
        var bookmarkBefore = session.CaptureInsertionBookmark();
        Assert.Equal(cluster1.Id, bookmarkBefore.LeftInlineId);
        Assert.Equal(cluster2.Id, bookmarkBefore.RightInlineId);
        Assert.Equal(TextAffinity.Leading, bookmarkBefore.Affinity);

        // Capture mid-TextRun offset
        session.MoveCaret(CaretPosition.InText(para.Id, run1.Id, 2));
        var bookmarkInText = session.CaptureInsertionBookmark();
        Assert.Equal(run1.Id, bookmarkInText.LeftInlineId);
        Assert.Equal(cluster1.Id, bookmarkInText.RightInlineId);
        Assert.Equal(2, bookmarkInText.TextGraphemeOffset);

        // Move caret everywhere and switch modes across all four editor modes
        session.SwitchMode(EditorMode.FreeText);
        session.MoveCaretToDocumentEnd();
        session.SwitchMode(EditorMode.Lyrics);
        session.MoveCaretToDocumentStart();
        session.SwitchMode(EditorMode.Ison);
        session.MoveCaret(CaretPosition.AfterInline(para.Id, run2.Id));
        session.SwitchMode(EditorMode.Neume);

        // Previously captured bookmarks must remain completely fixed
        var resBetween = session.ResolveInsertionBookmark(bookmarkBetween);
        Assert.True(resBetween.IsResolved);
        Assert.Equal(CaretPosition.AfterInline(para.Id, cluster1.Id), resBetween.ResolvedCaret);

        var resBefore = session.ResolveInsertionBookmark(bookmarkBefore);
        Assert.True(resBefore.IsResolved);
        Assert.Equal(CaretPosition.BeforeInline(para.Id, cluster2.Id), resBefore.ResolvedCaret);

        var resInText = session.ResolveInsertionBookmark(bookmarkInText);
        Assert.True(resInText.IsResolved);
        Assert.Equal(CaretPosition.InText(para.Id, run1.Id, 2), resInText.ResolvedCaret);
    }

    [Fact]
    public void InsertionBookmarkResolver_handles_empty_paragraph_neighbor_deletion_block_deletion_and_document_mismatch()
    {
        // Empty paragraph
        var emptyDoc = BookDocument.CreateEmpty();
        var emptyPara = (FlowParagraph)emptyDoc.Blocks[0];
        using (var emptySession = new EditorSession(emptyDoc, Catalog))
        {
            var bm = emptySession.CaptureInsertionBookmark();
            Assert.Null(bm.LeftInlineId);
            Assert.Null(bm.RightInlineId);
            var res = emptySession.ResolveInsertionBookmark(bm);
            Assert.True(res.IsResolved);
            Assert.Equal(CaretPosition.AtBlockStart(emptyPara.Id), res.ResolvedCaret);
        }

        // Neighbor deletion & block deletion
        var doc = CreateDocumentWithMixedInlines(out var para, out var run1, out var cluster1, out var cluster2, out var run2);
        var bmBetween = InsertionBookmarkResolver.Capture(
            DocumentSnapshot.CreateInitial(doc),
            CaretPosition.AfterInline(para.Id, cluster1.Id),
            doc.MusicSections[0].Id);

        // Remove left neighbor (cluster1) -> resolves before surviving right neighbor (cluster2)
        var docWithoutLeft = doc with
        {
            Blocks = [para with { Inlines = [run1, cluster2, run2] }],
        };
        var leftRemovedRes = InsertionBookmarkResolver.Resolve(docWithoutLeft, bmBetween);
        Assert.True(leftRemovedRes.IsResolved);
        Assert.Equal(CaretPosition.BeforeInline(para.Id, cluster2.Id), leftRemovedRes.ResolvedCaret);

        // Remove both neighbors -> AnchorMissing
        var docWithoutBoth = doc with
        {
            Blocks = [para with { Inlines = [run1, run2] }],
        };
        var bothRemovedRes = InsertionBookmarkResolver.Resolve(docWithoutBoth, bmBetween);
        Assert.False(bothRemovedRes.IsResolved);
        Assert.True(bothRemovedRes.RequiresUserSelection);
        Assert.Equal(BookmarkResolutionStatus.AnchorMissing, bothRemovedRes.Status);
        Assert.Equal(DiagnosticCodes.TranscriptionBookmarkUnresolved, bothRemovedRes.Diagnostic?.Code);

        // Remove block -> BlockMissing
        var docWithoutBlock = doc with { Blocks = ImmutableArray<DocumentBlock>.Empty };
        var blockRemovedRes = InsertionBookmarkResolver.Resolve(docWithoutBlock, bmBetween);
        Assert.Equal(BookmarkResolutionStatus.BlockMissing, blockRemovedRes.Status);
        Assert.Equal(DiagnosticCodes.TranscriptionBookmarkUnresolved, blockRemovedRes.Diagnostic?.Code);

        // Wrong DocumentId -> DocumentMismatch
        var otherDoc = doc with { DocumentId = DocumentId.New() };
        var mismatchRes = InsertionBookmarkResolver.Resolve(otherDoc, bmBetween);
        Assert.Equal(BookmarkResolutionStatus.DocumentMismatch, mismatchRes.Status);
        Assert.Equal(DiagnosticCodes.TranscriptionBookmarkUnresolved, mismatchRes.Diagnostic?.Code);
    }

    private static BookDocument CreateDocumentWithMixedInlines(
        out FlowParagraph para,
        out TextRun run1,
        out NeumeCluster cluster1,
        out NeumeCluster cluster2,
        out TextRun run2)
    {
        var section = MusicSection.CreateDefault(new MusicSectionId("sec_test"), "Test");
        run1 = new TextRun(new InlineId("inl_run1"), "IntroSecretText", DocumentStyles.BuiltinTextStyleId);
        cluster1 = new NeumeCluster(new InlineId("inl_c1"), section.Id, new SignId("neume.oligon"));
        cluster2 = new NeumeCluster(new InlineId("inl_c2"), section.Id, new SignId("neume.ison"));
        run2 = new TextRun(new InlineId("inl_run2"), "OutroSecretText", DocumentStyles.BuiltinTextStyleId);

        para = new FlowParagraph(
            new BlockId("blk_secret_para"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [run1, cluster1, cluster2, run2]);

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_secret_id"),
            new DocumentMetadata(title: "Secret Book", primaryLanguage: "ro"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(),
            [section],
            [para]);
    }
}
