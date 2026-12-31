using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionGroundTruthJsonCodec
{
    public static string SerializeGroundTruth(RecognitionGroundTruthRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("schemaVersion", record.SchemaVersion);
            w.WriteString("groundTruthId", record.GroundTruthId);
            w.WriteString("regionId", record.RegionId);
            w.WriteString("sourceId", record.SourceId);
            w.WriteString("split", record.Split.ToString());
            w.WriteString("modality", record.Modality.ToString());
            w.WriteString("originKind", record.OriginKind.ToString());
            w.WriteString("onlineEligibility", record.OnlineEligibility.ToString());
            w.WriteString("imageSha256", record.ImageSha256);
            w.WriteNumber("imageWidthPx", record.ImageWidthPx);
            w.WriteNumber("imageHeightPx", record.ImageHeightPx);
            w.WriteString("coordinateSystem", record.CoordinateSystem.ToString());
            w.WriteString("textNormalizationPolicyVersion", record.TextNormalizationPolicyVersion);

            w.WritePropertyName("languages");
            w.WriteStartArray();
            foreach (var lang in record.Languages)
            {
                w.WriteStringValue(lang);
            }

            w.WriteEndArray();

            w.WritePropertyName("referenceProposal");
            TranscriptionJsonCodec.WriteProposalObject(w, record.ReferenceProposal);

            w.WritePropertyName("auxiliaryBounds");
            w.WriteStartArray();
            foreach (var aux in record.AuxiliaryBounds)
            {
                w.WriteStartObject();
                w.WriteString("kind", aux.Kind.ToString());
                w.WriteNumber("lineIndex", aux.LineIndex);
                if (aux.OrderIndex is { } ord)
                {
                    w.WriteNumber("orderIndex", ord);
                }
                else
                {
                    w.WriteNull("orderIndex");
                }

                WriteBounds(w, "bounds", aux.Bounds);
                w.WriteString("text", aux.Text);
                w.WriteString("language", aux.Language);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("review");
            w.WriteStartObject();
            w.WriteString("status", record.Review.Status.ToString());
            w.WriteString("draftAuthor", record.Review.DraftAuthor);
            w.WriteString("reviewer", record.Review.Reviewer);
            w.WriteString("reviewedUtc", record.Review.ReviewedUtc);
            w.WriteString("reviewMethod", record.Review.ReviewMethod);
            w.WriteNumber("disagreementCount", record.Review.DisagreementCount);
            w.WriteNumber("correctionCount", record.Review.CorrectionCount);

            w.WritePropertyName("corrections");
            w.WriteStartArray();
            foreach (var corr in record.Review.Corrections)
            {
                w.WriteStartObject();
                w.WriteString("correctionId", corr.CorrectionId);
                w.WriteString("category", corr.Category.ToString());
                w.WriteString("disposition", corr.Disposition.ToString());
                if (corr.LineIndex is { } li)
                {
                    w.WriteNumber("lineIndex", li);
                }
                else
                {
                    w.WriteNull("lineIndex");
                }

                if (corr.OrderIndex is { } oi)
                {
                    w.WriteNumber("orderIndex", oi);
                }
                else
                {
                    w.WriteNull("orderIndex");
                }

                w.WriteString("initialSummary", corr.InitialSummary);
                w.WriteString("resolvedSummary", corr.ResolvedSummary);
                w.WriteString("rationale", corr.Rationale);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteString("notes", record.Review.Notes);
            w.WriteEndObject();

            w.WriteString("notes", record.Notes);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<RecognitionGroundTruthRecord, ImmutableArray<Diagnostic>> DeserializeGroundTruth(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<RecognitionGroundTruthRecord>([
                Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidJson, "Ground truth JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

            if (root.ValueKind != JsonValueKind.Object)
            {
                return Result.FailMulti<RecognitionGroundTruthRecord>([
                    Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidJson, "Ground truth JSON root must be an object."),
                ]);
            }

            var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
            if (schemaVersion is not null &&
                ContractVersions.ClassifyRecognitionGroundTruthVersion(schemaVersion) != SchemaVersionClassification.Supported)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.GroundTruthUnsupportedVersion,
                    $"Unsupported ground truth schemaVersion '{schemaVersion}'. Expected 1.0.x."));
            }

            var groundTruthId = ReadRequiredString(root, "groundTruthId", diagnostics);
            var regionId = ReadRequiredString(root, "regionId", diagnostics);
            var sourceId = ReadRequiredString(root, "sourceId", diagnostics);
            var split = ReadRequiredEnum<CorpusSplit>(root, "split", diagnostics);
            var modality = ReadRequiredEnum<CorpusModality>(root, "modality", diagnostics);
            var originKind = ReadRequiredEnum<CorpusOriginKind>(root, "originKind", diagnostics);
            var eligibility = ReadRequiredEnum<OnlineTransferEligibility>(root, "onlineEligibility", diagnostics);
            var imageSha256 = ReadRequiredString(root, "imageSha256", diagnostics);
            var imageWidthPx = ReadRequiredInt(root, "imageWidthPx", diagnostics);
            var imageHeightPx = ReadRequiredInt(root, "imageHeightPx", diagnostics);
            var coordSys = ReadRequiredEnum<GroundTruthCoordinateSystem>(root, "coordinateSystem", diagnostics);
            var normPolicy = ReadRequiredString(root, "textNormalizationPolicyVersion", diagnostics);
            var languages = ReadStringArray(root, "languages", diagnostics);

            TranscriptionProposal? proposal = null;
            if (!root.TryGetProperty("referenceProposal", out var propEl) || propEl.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "Missing required object 'referenceProposal'."));
            }
            else
            {
                proposal = TranscriptionJsonCodec.ReadProposalObject(propEl, diagnostics);
            }

            var auxiliaryBounds = ReadAuxiliaryBounds(root, diagnostics);
            var review = ReadReviewRecord(root, diagnostics);
            var notes = ReadOptionalString(root, "notes");

            if (diagnostics.Count > 0 ||
                schemaVersion is null || groundTruthId is null || regionId is null || sourceId is null ||
                split is null || modality is null || originKind is null || eligibility is null ||
                imageSha256 is null || imageWidthPx is null || imageHeightPx is null ||
                coordSys is null || normPolicy is null || proposal is null || review is null)
            {
                return Result.FailMulti<RecognitionGroundTruthRecord>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(new RecognitionGroundTruthRecord(
                schemaVersion,
                groundTruthId,
                regionId,
                sourceId,
                split.Value,
                modality.Value,
                originKind.Value,
                eligibility.Value,
                imageSha256,
                imageWidthPx.Value,
                imageHeightPx.Value,
                coordSys.Value,
                normPolicy,
                languages,
                proposal,
                auxiliaryBounds,
                review,
                notes));
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<RecognitionGroundTruthRecord>([
                Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidJson, $"Invalid ground truth JSON: {ex.Message}"),
            ]);
        }
    }

    public static string SerializeAuditReport(GroundTruthAuditReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("corpusId", report.CorpusId);
            w.WriteString("corpusVersion", report.CorpusVersion);
            w.WriteString("schemaVersion", report.SchemaVersion);
            w.WriteString("normalizationPolicyVersion", report.NormalizationPolicyVersion);
            w.WriteBoolean("passed", report.Passed);

            var s = report.Summary;
            w.WritePropertyName("summary");
            w.WriteStartObject();
            w.WriteNumber("totalAnnotatedRegions", s.TotalAnnotatedRegions);
            w.WriteNumber("reviewedApprovedRegions", s.ReviewedApprovedRegions);
            w.WriteNumber("passedRegions", s.PassedRegions);
            w.WriteNumber("totalClusters", s.TotalClusters);
            w.WriteNumber("totalComponents", s.TotalComponents);
            w.WriteNumber("totalFthoras", s.TotalFthoras);
            w.WriteNumber("totalMartyrias", s.TotalMartyrias);
            w.WriteNumber("totalIsonChanges", s.TotalIsonChanges);
            w.WriteNumber("totalLyrics", s.TotalLyrics);
            w.WriteNumber("totalAuxiliaryBounds", s.TotalAuxiliaryBounds);
            w.WriteNumber("totalUnknowns", s.TotalUnknowns);
            w.WriteNumber("totalDisagreements", s.TotalDisagreements);
            w.WriteNumber("totalCorrections", s.TotalCorrections);
            w.WriteNumber("totalKeptOriginal", s.TotalKeptOriginal);
            w.WriteNumber("totalDeferredOpen", s.TotalDeferredOpen);
            w.WriteNumber("errorCount", s.ErrorCount);
            w.WriteNumber("warningCount", s.WarningCount);

            WriteStrata(w, "bySplit", s.BySplit);
            WriteStrata(w, "bySource", s.BySource);
            WriteStrata(w, "byModality", s.ByModality);
            WriteStrata(w, "byLanguage", s.ByLanguage);

            w.WritePropertyName("byDisagreementCategory");
            w.WriteStartArray();
            foreach (var d in s.ByDisagreementCategory)
            {
                w.WriteStartObject();
                w.WriteString("category", d.Category);
                w.WriteNumber("disagreementCount", d.DisagreementCount);
                w.WriteNumber("correctedCount", d.CorrectedCount);
                w.WriteNumber("keptOriginalCount", d.KeptOriginalCount);
                w.WriteNumber("deferredOpenCount", d.DeferredOpenCount);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("regions");
            w.WriteStartArray();
            foreach (var r in s.Regions)
            {
                w.WriteStartObject();
                w.WriteString("regionId", r.RegionId);
                w.WriteString("sourceId", r.SourceId);
                w.WriteString("split", r.Split.ToString());
                w.WriteString("modality", r.Modality.ToString());
                w.WriteString("languagesSummary", r.LanguagesSummary);
                w.WriteString("reviewStatus", r.ReviewStatus.ToString());
                w.WriteNumber("clusterCount", r.ClusterCount);
                w.WriteNumber("componentCount", r.ComponentCount);
                w.WriteNumber("fthoraCount", r.FthoraCount);
                w.WriteNumber("martyriaCount", r.MartyriaCount);
                w.WriteNumber("isonChangeCount", r.IsonChangeCount);
                w.WriteNumber("lyricCount", r.LyricCount);
                w.WriteNumber("auxiliaryBoundCount", r.AuxiliaryBoundCount);
                w.WriteNumber("unknownCount", r.UnknownCount);
                w.WriteNumber("disagreementCount", r.DisagreementCount);
                w.WriteNumber("correctionCount", r.CorrectionCount);
                w.WriteBoolean("passed", r.Passed);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("limitations");
            w.WriteStartArray();
            foreach (var limitation in s.Limitations)
            {
                w.WriteStringValue(limitation);
            }

            w.WriteEndArray();
            w.WriteEndObject();

            w.WritePropertyName("diagnostics");
            w.WriteStartArray();
            foreach (var d in report.Diagnostics)
            {
                w.WriteStartObject();
                w.WriteString("code", d.Code);
                w.WriteString("message", d.Message);
                w.WriteString("severity", d.Severity.ToString());
                w.WriteString("sourceId", d.SourceId);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteStrata(Utf8JsonWriter w, string name, ImmutableArray<GroundTruthStratumSummary> items)
    {
        w.WritePropertyName(name);
        w.WriteStartArray();
        foreach (var item in items)
        {
            w.WriteStartObject();
            w.WriteString("key", item.Key);
            w.WriteNumber("regionCount", item.RegionCount);
            w.WriteNumber("reviewedRegionCount", item.ReviewedRegionCount);
            w.WriteNumber("clusterCount", item.ClusterCount);
            w.WriteNumber("componentCount", item.ComponentCount);
            w.WriteNumber("fthoraCount", item.FthoraCount);
            w.WriteNumber("martyriaCount", item.MartyriaCount);
            w.WriteNumber("isonChangeCount", item.IsonChangeCount);
            w.WriteNumber("lyricCount", item.LyricCount);
            w.WriteNumber("disagreementCount", item.DisagreementCount);
            w.WriteNumber("correctionCount", item.CorrectionCount);
            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    private static void WriteBounds(Utf8JsonWriter w, string name, BoundingBox bounds)
    {
        w.WritePropertyName(name);
        w.WriteStartObject();
        w.WriteNumber("x", bounds.X);
        w.WriteNumber("y", bounds.Y);
        w.WriteNumber("width", bounds.Width);
        w.WriteNumber("height", bounds.Height);
        w.WriteEndObject();
    }

    private static ImmutableArray<GroundTruthAuxiliaryBound> ReadAuxiliaryBounds(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("auxiliaryBounds", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "Missing required array 'auxiliaryBounds'."));
            return ImmutableArray<GroundTruthAuxiliaryBound>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<GroundTruthAuxiliaryBound>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "Each auxiliaryBounds entry must be an object."));
                continue;
            }

            var kind = ReadRequiredEnum<GroundTruthAuxiliaryKind>(el, "kind", diagnostics);
            var lineIndex = ReadRequiredInt(el, "lineIndex", diagnostics);
            var orderIndex = ReadOptionalInt(el, "orderIndex", diagnostics);
            var bounds = ReadRequiredBounds(el, "bounds", diagnostics);
            var text = ReadOptionalString(el, "text");
            var language = ReadOptionalString(el, "language");

            if (kind is not null && lineIndex is not null && bounds is not null)
            {
                builder.Add(new GroundTruthAuxiliaryBound(kind.Value, lineIndex.Value, orderIndex, bounds, text, language));
            }
        }

        return builder.ToImmutable();
    }

    private static GroundTruthReviewRecord? ReadReviewRecord(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("review", out var el) || el.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "Missing required object 'review'."));
            return null;
        }

        var status = ReadRequiredEnum<GroundTruthReviewStatus>(el, "status", diagnostics);
        var draftAuthor = ReadRequiredString(el, "draftAuthor", diagnostics);
        var reviewer = ReadOptionalString(el, "reviewer");
        var reviewedUtc = ReadOptionalString(el, "reviewedUtc");
        var reviewMethod = ReadOptionalString(el, "reviewMethod");
        var disagreementCount = ReadRequiredInt(el, "disagreementCount", diagnostics);
        var correctionCount = ReadRequiredInt(el, "correctionCount", diagnostics);
        var notes = ReadOptionalString(el, "notes");

        var corrections = ImmutableArray.CreateBuilder<GroundTruthReviewCorrection>();
        if (!el.TryGetProperty("corrections", out var cArr) || cArr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, "Review missing required array 'corrections'."));
        }
        else
        {
            foreach (var cEl in cArr.EnumerateArray())
            {
                if (cEl.ValueKind != JsonValueKind.Object)
                {
                    diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, "Each review correction entry must be an object."));
                    continue;
                }

                var correctionId = ReadRequiredString(cEl, "correctionId", diagnostics);
                var category = ReadRequiredEnum<GroundTruthDisagreementCategory>(cEl, "category", diagnostics);
                var disposition = ReadRequiredEnum<GroundTruthReviewDisposition>(cEl, "disposition", diagnostics);
                var lineIndex = ReadOptionalInt(cEl, "lineIndex", diagnostics);
                var orderIndex = ReadOptionalInt(cEl, "orderIndex", diagnostics);
                var initialSummary = ReadRequiredString(cEl, "initialSummary", diagnostics);
                var resolvedSummary = ReadRequiredString(cEl, "resolvedSummary", diagnostics);
                var rationale = ReadRequiredString(cEl, "rationale", diagnostics);

                if (correctionId is not null && category is not null && disposition is not null &&
                    initialSummary is not null && resolvedSummary is not null && rationale is not null)
                {
                    corrections.Add(new GroundTruthReviewCorrection(
                        correctionId,
                        category.Value,
                        disposition.Value,
                        lineIndex,
                        orderIndex,
                        initialSummary,
                        resolvedSummary,
                        rationale));
                }
            }
        }

        if (status is null || draftAuthor is null || disagreementCount is null || correctionCount is null)
        {
            return null;
        }

        return new GroundTruthReviewRecord(
            status.Value,
            draftAuthor,
            reviewer,
            reviewedUtc,
            reviewMethod,
            disagreementCount.Value,
            correctionCount.Value,
            corrections.ToImmutable(),
            notes);
    }

    private static BoundingBox? ReadRequiredBounds(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var bEl) || bEl.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, $"Missing required bounds object '{propName}'."));
            return null;
        }

        if (bEl.TryGetProperty("x", out var x) && x.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("y", out var y) && y.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("width", out var w) && w.ValueKind == JsonValueKind.Number &&
            bEl.TryGetProperty("height", out var h) && h.ValueKind == JsonValueKind.Number)
        {
            return new BoundingBox(x.GetDouble(), y.GetDouble(), w.GetDouble(), h.GetDouble());
        }

        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, $"Field '{propName}' must contain numeric x, y, width, height."));
        return null;
    }

    private static ImmutableArray<string> ReadStringArray(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var arr) || arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() == 0)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, $"Missing or empty required array '{propName}'."));
            return ImmutableArray<string>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<string>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(el.GetString()))
            {
                builder.Add(el.GetString()!);
            }
            else
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, $"Array '{propName}' entries must be non-empty strings."));
            }
        }

        return builder.ToImmutable();
    }

    private static string? ReadRequiredString(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, $"Missing required string field '{propName}'."));
            return null;
        }

        var val = prop.GetString();
        if (string.IsNullOrWhiteSpace(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, $"Field '{propName}' cannot be empty."));
            return null;
        }

        return val;
    }

    private static string? ReadOptionalString(JsonElement obj, string propName)
        => obj.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static int? ReadRequiredInt(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthMissingRequiredField, $"Missing required integer field '{propName}'."));
            return null;
        }

        return val;
    }

    private static int? ReadOptionalInt(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var val))
        {
            return val;
        }

        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, $"Optional integer field '{propName}' must be an integer or null."));
        return null;
    }

    private static TEnum? ReadRequiredEnum<TEnum>(
        JsonElement obj,
        string propName,
        ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propName, diagnostics);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val) || !Enum.IsDefined(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.GroundTruthInvalidFieldValue, $"Invalid {typeof(TEnum).Name} value '{text}' for '{propName}'."));
            return null;
        }

        return val;
    }
}
