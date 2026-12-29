using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Contracts;

/// <summary>
/// Source category from which a region-only transcription request was captured.
/// </summary>
public enum TranscriptionSourceKind
{
    PdfPage = 0,
    ImageFile = 1,
    ClipboardImage = 2,
}

/// <summary>
/// Optional caller overrides when building a <see cref="TranscriptionRequest"/> from a prepared crop.
/// </summary>
public sealed record TranscriptionRequestCaptureOptions
{
    public TranscriptionRequestCaptureOptions(
        ImmutableArray<string> languages = default,
        TranscriptionOptions? hints = null,
        string? requestId = null)
    {
        Languages = languages.IsDefault ? ImmutableArray<string>.Empty : languages;
        Hints = hints;
        RequestId = string.IsNullOrWhiteSpace(requestId) ? null : requestId.Trim();
    }

    public ImmutableArray<string> Languages { get; init; }

    public TranscriptionOptions? Hints { get; init; }

    public string? RequestId { get; init; }

    public bool Equals(TranscriptionRequestCaptureOptions? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Languages.AsSpan().SequenceEqual(other.Languages.AsSpan())
            && Equals(Hints, other.Hints)
            && string.Equals(RequestId, other.RequestId, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var lang in Languages)
        {
            hash.Add(lang, StringComparer.Ordinal);
        }

        hash.Add(Hints);
        hash.Add(RequestId, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

/// <summary>
/// Immutable capture pairing a validated, region-only <see cref="TranscriptionRequest"/>
/// with the semantic <see cref="InsertionBookmark"/> frozen at capture time.
/// </summary>
public sealed record TranscriptionRequestSubmission(
    TranscriptionRequest Request,
    InsertionBookmark InsertionBookmark,
    TranscriptionSourceKind SourceKind,
    string CropImageSha256,
    int CropPixelWidth,
    int CropPixelHeight,
    int SourceCropPixelWidth,
    int SourceCropPixelHeight,
    DateTimeOffset CapturedAtUtc,
    PdfCropPreparationRecipe? PdfRecipe = null,
    ImageCropPreparationRecipe? ImageRecipe = null);

/// <summary>
/// Builds validated, region-only <see cref="TranscriptionRequest"/> payloads and paired
/// semantic <see cref="InsertionBookmark"/> submissions without invoking any recognition provider.
/// </summary>
public static class TranscriptionRequestBuilder
{
    public static Result<TranscriptionRequest, ImmutableArray<Diagnostic>> BuildRequest(
        PreparedCropResult preparedCrop,
        NotationCatalog catalog,
        DocumentMetadata? documentMetadata = null,
        PdfPageMetrics? pdfPageMetrics = null,
        TranscriptionRequestCaptureOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(preparedCrop);
        ArgumentNullException.ThrowIfNull(catalog);

        if (preparedCrop.PngBytes.IsDefaultOrEmpty)
        {
            return Result.FailMulti<TranscriptionRequest>([
                Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    "Prepared crop image bytes cannot be empty."),
            ]);
        }

        int sourcePage;
        TranscriptionRegion region;
        if (preparedCrop.PdfRecipe is { } pdfRecipe)
        {
            sourcePage = pdfRecipe.PageIndex;
            if (pdfPageMetrics is not null)
            {
                var projection = SourceSelectionCoordinateMapper.MapPdfPageBoxToCropPixels(
                    pdfRecipe.PageBoxPt,
                    pdfPageMetrics,
                    preparedCrop.EffectivePdfDpi ?? pdfRecipe.Parameters.TargetPdfDpi,
                    pdfRecipe.ViewRotationDegrees,
                    roundingPolicy: pdfRecipe.Parameters.RoundingPolicy);

                if (projection.IsFailure)
                {
                    return Result.FailMulti<TranscriptionRequest>([projection.Error]);
                }

                region = new TranscriptionRegion(
                    projection.Value.CropPixels.X,
                    projection.Value.CropPixels.Y,
                    projection.Value.CropPixels.Width,
                    projection.Value.CropPixels.Height,
                    projection.Value.EffectiveRotationDegrees + pdfRecipe.Parameters.DeskewAngleDegrees);
            }
            else
            {
                region = new TranscriptionRegion(
                    pdfRecipe.PageBoxPt.LeftPt,
                    pdfRecipe.PageBoxPt.BottomPt,
                    pdfRecipe.PageBoxPt.WidthPt,
                    pdfRecipe.PageBoxPt.HeightPt,
                    pdfRecipe.ViewRotationDegrees + pdfRecipe.Parameters.DeskewAngleDegrees);
            }
        }
        else if (preparedCrop.ImageRecipe is { } imageRecipe)
        {
            sourcePage = 0;
            var crop = imageRecipe.ExifOrientedCropPixels;
            region = new TranscriptionRegion(
                crop.X,
                crop.Y,
                crop.Width,
                crop.Height,
                imageRecipe.SourceTransform.ViewRotationDegrees + imageRecipe.Parameters.DeskewAngleDegrees);
        }
        else
        {
            sourcePage = 0;
            region = preparedCrop.ToTranscriptionRegion();
        }

        var languageBuilder = ImmutableArray.CreateBuilder<string>();
        if (options is { Languages.IsDefaultOrEmpty: false })
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLang in options.Languages)
            {
                if (string.IsNullOrWhiteSpace(rawLang))
                {
                    return Result.FailMulti<TranscriptionRequest>([
                        Diagnostic.Error(
                            DiagnosticCodes.ContractInvalidFieldValue,
                            "TranscriptionRequest languages entries must be non-empty strings."),
                    ]);
                }

                var trimmed = rawLang.Trim();
                if (seen.Add(trimmed))
                {
                    languageBuilder.Add(trimmed);
                }
            }
        }
        else
        {
            var primary = string.IsNullOrWhiteSpace(documentMetadata?.PrimaryLanguage)
                ? "ro"
                : documentMetadata.PrimaryLanguage.Trim();
            languageBuilder.Add(primary);
        }

        var languages = languageBuilder.ToImmutable();
        var hints = options?.Hints ?? new TranscriptionOptions(
            ExpectPolytonicGreek: languages.Any(IsGreekLanguageTag),
            DetectIson: true,
            DetectMartyria: true);

        var requestId = options?.RequestId ?? TranscriptionRequest.CreateRequestId();
        var imageBase64 = Convert.ToBase64String(preparedCrop.PngBytes.AsSpan());

        var request = new TranscriptionRequest(
            requestId,
            ContractVersions.TranscriptionContractVersion,
            catalog.CatalogVersion,
            sourcePage,
            region,
            preparedCrop.MediaType,
            imageBase64,
            languages,
            hints);

        var validationDiagnostics = TranscriptionContractValidator.ValidateRequest(request);
        if (validationDiagnostics.Length > 0)
        {
            return Result.FailMulti<TranscriptionRequest>(validationDiagnostics);
        }

        return Result.OkMulti(request);
    }

    public static Result<TranscriptionRequestSubmission, ImmutableArray<Diagnostic>> CaptureSubmission(
        PreparedCropResult preparedCrop,
        EditorSession session,
        TranscriptionSourceKind sourceKind,
        PdfPageMetrics? pdfPageMetrics = null,
        TranscriptionRequestCaptureOptions? options = null,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(preparedCrop);

        if (session is null || session.IsDisposed)
        {
            return Result.FailMulti<TranscriptionRequestSubmission>([
                Diagnostic.Error(
                    DiagnosticCodes.TranscriptionSessionUnavailable,
                    "An active, non-disposed document session is required to capture an insertion bookmark."),
            ]);
        }

        var requestResult = BuildRequest(
            preparedCrop,
            session.Catalog,
            session.CurrentSnapshot.Document.Metadata,
            pdfPageMetrics,
            options);

        if (requestResult.IsFailure)
        {
            return Result.FailMulti<TranscriptionRequestSubmission>(requestResult.Error);
        }

        var bookmark = session.CaptureInsertionBookmark();
        var capturedAtUtc = (clock ?? (static () => DateTimeOffset.UtcNow))();

        var submission = new TranscriptionRequestSubmission(
            requestResult.Value,
            bookmark,
            sourceKind,
            preparedCrop.Sha256,
            preparedCrop.PixelWidth,
            preparedCrop.PixelHeight,
            preparedCrop.SourceCropPixelWidth,
            preparedCrop.SourceCropPixelHeight,
            capturedAtUtc,
            preparedCrop.PdfRecipe,
            preparedCrop.ImageRecipe);

        return Result.OkMulti(submission);
    }

    private static bool IsGreekLanguageTag(string languageTag)
        => languageTag.Equals("el", StringComparison.OrdinalIgnoreCase)
           || languageTag.StartsWith("el-", StringComparison.OrdinalIgnoreCase)
           || languageTag.Equals("grc", StringComparison.OrdinalIgnoreCase)
           || languageTag.StartsWith("grc-", StringComparison.OrdinalIgnoreCase);
}
