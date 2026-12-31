using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class RecognitionCorpusJsonCodec
{
    public static string SerializeManifest(RecognitionCorpusManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("schemaVersion", manifest.SchemaVersion);
            w.WriteString("corpusId", manifest.CorpusId);
            w.WriteString("corpusVersion", manifest.CorpusVersion);
            w.WriteString("notationCatalogVersion", manifest.NotationCatalogVersion);

            w.WritePropertyName("protocol");
            w.WriteStartObject();
            w.WriteNumber("targetMinRegions", manifest.Protocol.TargetMinRegions);
            w.WriteNumber("targetMaxRegions", manifest.Protocol.TargetMaxRegions);
            w.WriteNumber("minSourcesForUnseenFontHoldout", manifest.Protocol.MinSourcesForUnseenFontHoldout);
            w.WriteNumber("minReservedSourcesForS14", manifest.Protocol.MinReservedSourcesForS14);
            w.WriteBoolean("requireSourceIsolation", manifest.Protocol.RequireSourceIsolation);
            w.WriteBoolean("requirePageIsolation", manifest.Protocol.RequirePageIsolation);
            w.WriteBoolean("disallowSyntheticInFrozenFinal", manifest.Protocol.DisallowSyntheticInFrozenFinal);
            w.WriteBoolean("requireTransferAuthorizationForPublishedOnline", manifest.Protocol.RequireTransferAuthorizationForPublishedOnline);
            w.WriteString("adrReference", manifest.Protocol.AdrReference);
            w.WriteEndObject();

            w.WritePropertyName("sources");
            w.WriteStartArray();
            foreach (var source in manifest.Sources)
            {
                w.WriteStartObject();
                w.WriteString("sourceId", source.SourceId);
                w.WriteString("displayName", source.DisplayName);
                w.WriteString("split", source.Split.ToString());
                w.WriteString("originKind", source.OriginKind.ToString());
                w.WriteString("intakeStatus", source.IntakeStatus.ToString());
                w.WriteString("defaultOnlineEligibility", source.DefaultOnlineEligibility.ToString());
                w.WriteString("musicFontFamily", source.MusicFontFamily);
                w.WriteString("textFontFamily", source.TextFontFamily);
                w.WriteBoolean("unseenFontHoldout", source.UnseenFontHoldout);
                w.WriteBoolean("isReservedForS14FrozenFinal", source.IsReservedForS14FrozenFinal);

                w.WritePropertyName("provenance");
                w.WriteStartObject();
                w.WriteString("provenanceSummary", source.Provenance.ProvenanceSummary);
                w.WriteString("owner", source.Provenance.Owner);
                WriteOptionalString(w, "licenseOrPermission", source.Provenance.LicenseOrPermission);
                WriteOptionalString(w, "transferAuthorizationRef", source.Provenance.TransferAuthorizationRef);
                WriteOptionalString(w, "capturedBy", source.Provenance.CapturedBy);
                WriteOptionalString(w, "fixtureReferenceId", source.Provenance.FixtureReferenceId);
                w.WriteEndObject();

                WriteOptionalString(w, "sourceDocumentSha256", source.SourceDocumentSha256);
                WriteOptionalString(w, "syntheticGeneratorId", source.SyntheticGeneratorId);
                WriteOptionalString(w, "notes", source.Notes);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("regions");
            w.WriteStartArray();
            foreach (var region in manifest.Regions)
            {
                w.WriteStartObject();
                w.WriteString("regionId", region.RegionId);
                w.WriteString("sourceId", region.SourceId);
                w.WriteNumber("pageIndex", region.PageIndex);
                w.WriteString("split", region.Split.ToString());
                w.WriteString("modality", region.Modality.ToString());
                w.WriteString("originKind", region.OriginKind.ToString());
                w.WriteString("onlineEligibility", region.OnlineEligibility.ToString());
                w.WriteString("assetRelativePath", region.AssetRelativePath);
                w.WriteString("contentSha256", region.ContentSha256);
                w.WriteNumber("cropPixelWidth", region.CropPixelWidth);
                w.WriteNumber("cropPixelHeight", region.CropPixelHeight);

                w.WritePropertyName("languages");
                w.WriteStartArray();
                foreach (var lang in region.Languages)
                {
                    w.WriteStringValue(lang);
                }

                w.WriteEndArray();

                w.WritePropertyName("categories");
                w.WriteStartArray();
                foreach (var cat in region.Categories)
                {
                    w.WriteStringValue(cat.ToString());
                }

                w.WriteEndArray();

                w.WriteString("duplicateStatus", region.DuplicateStatus.ToString());
                WriteOptionalString(w, "duplicateOfRegionId", region.DuplicateOfRegionId);
                WriteOptionalString(w, "duplicateGroupId", region.DuplicateGroupId);
                WriteOptionalString(w, "perceptualHash", region.PerceptualHash);
                w.WriteBoolean("usedInTuningOrProbe", region.UsedInTuningOrProbe);
                w.WriteBoolean("exposedToOnlineProvider", region.ExposedToOnlineProvider);
                WriteOptionalString(w, "groundTruthRelativePath", region.GroundTruthRelativePath);
                WriteOptionalString(w, "onlineEligibilityJustification", region.OnlineEligibilityJustification);
                WriteOptionalString(w, "notes", region.Notes);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            WriteOptionalString(w, "notes", manifest.Notes);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<RecognitionCorpusManifest, ImmutableArray<Diagnostic>> DeserializeManifest(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<RecognitionCorpusManifest>([
                Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Recognition corpus manifest JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

            if (root.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Recognition corpus manifest root must be a JSON object."));
                return Result.FailMulti<RecognitionCorpusManifest>(diagnostics.ToImmutable());
            }

            var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
            if (schemaVersion is not null)
            {
                var classification = ContractVersions.ClassifyRecognitionCorpusVersion(schemaVersion);
                if (classification != SchemaVersionClassification.Supported)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.ContractUnsupportedVersion,
                        $"Unsupported recognition corpus schemaVersion '{schemaVersion}'. Expected 1.0.x."));
                }
            }

            var corpusId = ReadRequiredString(root, "corpusId", diagnostics);
            var corpusVersion = ReadRequiredString(root, "corpusVersion", diagnostics);
            var catalogVersion = ReadRequiredString(root, "notationCatalogVersion", diagnostics);
            var protocol = ParseProtocol(root, diagnostics);
            var sources = ParseSources(root, diagnostics);
            var regions = ParseRegions(root, diagnostics);
            var notes = ReadOptionalString(root, "notes");

            if (diagnostics.Count > 0 || schemaVersion is null || corpusId is null || corpusVersion is null ||
                catalogVersion is null || protocol is null || sources is null || regions is null)
            {
                return Result.FailMulti<RecognitionCorpusManifest>(diagnostics.ToImmutable());
            }

            return Result.OkMulti(new RecognitionCorpusManifest(
                schemaVersion,
                corpusId,
                corpusVersion,
                catalogVersion,
                protocol,
                sources.Value,
                regions.Value,
                notes));
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<RecognitionCorpusManifest>([
                Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, $"Invalid recognition corpus manifest JSON: {ex.Message}"),
            ]);
        }
    }

    public static string SerializeAuditReport(CorpusAuditReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("corpusId", report.CorpusId);
            w.WriteString("corpusVersion", report.CorpusVersion);
            w.WriteString("schemaVersion", report.SchemaVersion);
            w.WriteBoolean("passed", report.Passed);

            w.WritePropertyName("summary");
            w.WriteStartObject();
            w.WriteNumber("totalSources", report.Summary.TotalSources);
            w.WriteNumber("materializedSources", report.Summary.MaterializedSources);
            w.WriteNumber("reservedSources", report.Summary.ReservedSources);
            w.WriteNumber("totalRegions", report.Summary.TotalRegions);
            w.WriteNumber("nonQuarantinedRegions", report.Summary.NonQuarantinedRegions);
            w.WriteNumber("realNonQuarantinedRegions", report.Summary.RealNonQuarantinedRegions);
            w.WriteNumber("syntheticNonQuarantinedRegions", report.Summary.SyntheticNonQuarantinedRegions);
            w.WriteNumber("onlineEligibleRegions", report.Summary.OnlineEligibleRegions);
            w.WriteNumber("localOnlyRegions", report.Summary.LocalOnlyRegions);
            w.WriteNumber("exactDuplicateRegions", report.Summary.ExactDuplicateRegions);
            w.WriteNumber("nearDuplicateRegions", report.Summary.NearDuplicateRegions);
            w.WriteNumber("reservedS14Sources", report.Summary.ReservedS14Sources);
            w.WriteNumber("unseenFontHoldoutSources", report.Summary.UnseenFontHoldoutSources);
            w.WriteNumber("distinctMaterializedMusicFonts", report.Summary.DistinctMaterializedMusicFonts);
            w.WriteNumber("targetMinRegions", report.Summary.TargetMinRegions);
            w.WriteNumber("targetMaxRegions", report.Summary.TargetMaxRegions);
            w.WriteNumber("errorCount", report.Summary.ErrorCount);
            w.WriteNumber("warningCount", report.Summary.WarningCount);

            WriteBreakdowns(w, "bySplit", report.Summary.BySplit);
            WriteBreakdowns(w, "byModality", report.Summary.ByModality);
            WriteBreakdowns(w, "byLanguage", report.Summary.ByLanguage);
            WriteBreakdowns(w, "byCategory", report.Summary.ByCategory);

            w.WritePropertyName("byMusicFont");
            w.WriteStartArray();
            foreach (var font in report.Summary.ByMusicFont)
            {
                w.WriteStartObject();
                w.WriteString("musicFontFamily", font.MusicFontFamily);
                w.WritePropertyName("splits");
                w.WriteStartArray();
                foreach (var split in font.Splits)
                {
                    w.WriteStringValue(split.ToString());
                }

                w.WriteEndArray();
                w.WriteNumber("sourceCount", font.SourceCount);
                w.WriteNumber("regionCount", font.RegionCount);
                w.WriteBoolean("appearsInDev", font.AppearsInDev);
                w.WriteBoolean("markedUnseenHoldout", font.MarkedUnseenHoldout);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            w.WritePropertyName("limitations");
            w.WriteStartArray();
            foreach (var limitation in report.Summary.Limitations)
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
                WriteOptionalString(w, "sourceId", d.SourceId);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteBreakdowns(Utf8JsonWriter w, string propName, ImmutableArray<CorpusCountBreakdown> items)
    {
        w.WritePropertyName(propName);
        w.WriteStartArray();
        foreach (var item in items)
        {
            w.WriteStartObject();
            w.WriteString("key", item.Key);
            w.WriteNumber("sourceCount", item.SourceCount);
            w.WriteNumber("regionCount", item.RegionCount);
            w.WriteNumber("realRegionCount", item.RealRegionCount);
            w.WriteNumber("syntheticRegionCount", item.SyntheticRegionCount);
            w.WriteNumber("onlineEligibleRegionCount", item.OnlineEligibleRegionCount);
            w.WriteNumber("localOnlyRegionCount", item.LocalOnlyRegionCount);
            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    private static CorpusProtocolPolicy? ParseProtocol(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("protocol", out var el) || el.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required object 'protocol'."));
            return null;
        }

        var targetMin = ReadRequiredInt(el, "targetMinRegions", diagnostics);
        var targetMax = ReadRequiredInt(el, "targetMaxRegions", diagnostics);
        var minFonts = ReadRequiredInt(el, "minSourcesForUnseenFontHoldout", diagnostics);
        var minS14 = ReadRequiredInt(el, "minReservedSourcesForS14", diagnostics);
        var reqSourceIso = ReadRequiredBool(el, "requireSourceIsolation", diagnostics);
        var reqPageIso = ReadRequiredBool(el, "requirePageIsolation", diagnostics);
        var disallowSynthFrozen = ReadRequiredBool(el, "disallowSyntheticInFrozenFinal", diagnostics);
        var reqTransferAuth = ReadRequiredBool(el, "requireTransferAuthorizationForPublishedOnline", diagnostics);
        var adrRef = ReadRequiredString(el, "adrReference", diagnostics);

        if (targetMin is null || targetMax is null || minFonts is null || minS14 is null ||
            reqSourceIso is null || reqPageIso is null || disallowSynthFrozen is null ||
            reqTransferAuth is null || adrRef is null)
        {
            return null;
        }

        return new CorpusProtocolPolicy(
            targetMin.Value,
            targetMax.Value,
            minFonts.Value,
            minS14.Value,
            reqSourceIso.Value,
            reqPageIso.Value,
            disallowSynthFrozen.Value,
            reqTransferAuth.Value,
            adrRef);
    }

    private static ImmutableArray<CorpusSourceRecord>? ParseSources(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("sources", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'sources'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<CorpusSourceRecord>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Each entry in 'sources' must be a JSON object."));
                continue;
            }

            var sourceId = ReadRequiredString(el, "sourceId", diagnostics);
            var displayName = ReadRequiredString(el, "displayName", diagnostics);
            var split = ReadRequiredEnum<CorpusSplit>(el, "split", diagnostics);
            var origin = ReadRequiredEnum<CorpusOriginKind>(el, "originKind", diagnostics);
            var intake = ReadRequiredEnum<CorpusSourceIntakeStatus>(el, "intakeStatus", diagnostics);
            var eligibility = ReadRequiredEnum<OnlineTransferEligibility>(el, "defaultOnlineEligibility", diagnostics);
            var musicFont = ReadRequiredString(el, "musicFontFamily", diagnostics);
            var textFont = ReadRequiredString(el, "textFontFamily", diagnostics);
            var unseenHoldout = ReadRequiredBool(el, "unseenFontHoldout", diagnostics);
            var reservedS14 = ReadRequiredBool(el, "isReservedForS14FrozenFinal", diagnostics);

            CorpusSourceProvenance? provenance = null;
            if (!el.TryGetProperty("provenance", out var provEl) || provEl.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Source '{sourceId ?? "<unknown>"}' missing required object 'provenance'."));
            }
            else
            {
                var provSummary = ReadRequiredString(provEl, "provenanceSummary", diagnostics);
                var owner = ReadRequiredString(provEl, "owner", diagnostics);
                if (provSummary is not null && owner is not null)
                {
                    provenance = new CorpusSourceProvenance(
                        provSummary,
                        owner,
                        ReadOptionalString(provEl, "licenseOrPermission"),
                        ReadOptionalString(provEl, "transferAuthorizationRef"),
                        ReadOptionalString(provEl, "capturedBy"),
                        ReadOptionalString(provEl, "fixtureReferenceId"));
                }
            }

            if (sourceId is null || displayName is null || split is null || origin is null ||
                intake is null || eligibility is null || musicFont is null || textFont is null ||
                unseenHoldout is null || reservedS14 is null || provenance is null)
            {
                continue;
            }

            builder.Add(new CorpusSourceRecord(
                sourceId,
                displayName,
                split.Value,
                origin.Value,
                intake.Value,
                eligibility.Value,
                musicFont,
                textFont,
                unseenHoldout.Value,
                reservedS14.Value,
                provenance,
                ReadOptionalString(el, "sourceDocumentSha256"),
                ReadOptionalString(el, "syntheticGeneratorId"),
                ReadOptionalString(el, "notes")));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<CorpusRegionRecord>? ParseRegions(JsonElement root, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("regions", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, "Missing required array 'regions'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<CorpusRegionRecord>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.CorpusInvalidManifest, "Each entry in 'regions' must be a JSON object."));
                continue;
            }

            var regionId = ReadRequiredString(el, "regionId", diagnostics);
            var sourceId = ReadRequiredString(el, "sourceId", diagnostics);
            var pageIndex = ReadRequiredInt(el, "pageIndex", diagnostics);
            var split = ReadRequiredEnum<CorpusSplit>(el, "split", diagnostics);
            var modality = ReadRequiredEnum<CorpusModality>(el, "modality", diagnostics);
            var origin = ReadRequiredEnum<CorpusOriginKind>(el, "originKind", diagnostics);
            var eligibility = ReadRequiredEnum<OnlineTransferEligibility>(el, "onlineEligibility", diagnostics);
            var assetPath = ReadRequiredString(el, "assetRelativePath", diagnostics);
            var sha256 = ReadRequiredString(el, "contentSha256", diagnostics);
            var width = ReadRequiredInt(el, "cropPixelWidth", diagnostics);
            var height = ReadRequiredInt(el, "cropPixelHeight", diagnostics);
            var dupStatus = ReadRequiredEnum<CorpusDuplicateStatus>(el, "duplicateStatus", diagnostics);
            var usedInTuning = ReadRequiredBool(el, "usedInTuningOrProbe", diagnostics);
            var exposedOnline = ReadRequiredBool(el, "exposedToOnlineProvider", diagnostics);

            var languages = ImmutableArray.CreateBuilder<string>();
            if (!el.TryGetProperty("languages", out var langArr) || langArr.ValueKind != JsonValueKind.Array || langArr.GetArrayLength() == 0)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Region '{regionId ?? "<unknown>"}' missing or empty array 'languages'."));
            }
            else
            {
                foreach (var langEl in langArr.EnumerateArray())
                {
                    if (langEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(langEl.GetString()))
                    {
                        languages.Add(langEl.GetString()!);
                    }
                    else
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Region '{regionId ?? "<unknown>"}' contains an invalid language entry."));
                    }
                }
            }

            var categories = ImmutableArray.CreateBuilder<CorpusNotationCategory>();
            if (!el.TryGetProperty("categories", out var catArr) || catArr.ValueKind != JsonValueKind.Array || catArr.GetArrayLength() == 0)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Region '{regionId ?? "<unknown>"}' missing or empty array 'categories'."));
            }
            else
            {
                foreach (var catEl in catArr.EnumerateArray())
                {
                    if (catEl.ValueKind == JsonValueKind.String &&
                        Enum.TryParse<CorpusNotationCategory>(catEl.GetString(), ignoreCase: true, out var cat))
                    {
                        categories.Add(cat);
                    }
                    else
                    {
                        diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Region '{regionId ?? "<unknown>"}' contains an invalid category entry."));
                    }
                }
            }

            if (regionId is null || sourceId is null || pageIndex is null || split is null ||
                modality is null || origin is null || eligibility is null || assetPath is null ||
                sha256 is null || width is null || height is null || dupStatus is null ||
                usedInTuning is null || exposedOnline is null || languages.Count == 0 || categories.Count == 0)
            {
                continue;
            }

            builder.Add(new CorpusRegionRecord(
                regionId,
                sourceId,
                pageIndex.Value,
                split.Value,
                modality.Value,
                origin.Value,
                eligibility.Value,
                assetPath,
                sha256,
                width.Value,
                height.Value,
                languages.ToImmutable(),
                categories.ToImmutable(),
                dupStatus.Value,
                ReadOptionalString(el, "duplicateOfRegionId"),
                ReadOptionalString(el, "duplicateGroupId"),
                ReadOptionalString(el, "perceptualHash"),
                usedInTuning.Value,
                exposedOnline.Value,
                ReadOptionalString(el, "groundTruthRelativePath"),
                ReadOptionalString(el, "onlineEligibilityJustification"),
                ReadOptionalString(el, "notes")));
        }

        return builder.ToImmutable();
    }

    private static void WriteOptionalString(Utf8JsonWriter w, string name, string? value)
    {
        if (value is null)
        {
            w.WriteNull(name);
        }
        else
        {
            w.WriteString(name, value);
        }
    }

    private static string? ReadOptionalString(JsonElement obj, string propName)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
    }

    private static string? ReadRequiredString(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required string field '{propName}'."));
            return null;
        }

        var val = prop.GetString();
        if (string.IsNullOrWhiteSpace(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Field '{propName}' cannot be empty."));
            return null;
        }

        return val;
    }

    private static int? ReadRequiredInt(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required integer field '{propName}'."));
            return null;
        }

        return val;
    }

    private static bool? ReadRequiredBool(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractMissingRequiredField, $"Missing required boolean field '{propName}'."));
            return null;
        }

        return prop.GetBoolean();
    }

    private static TEnum? ReadRequiredEnum<TEnum>(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propName, diagnostics);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val) || !Enum.IsDefined(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.ContractInvalidFieldValue, $"Invalid {typeof(TEnum).Name} value '{text}' for '{propName}'."));
            return null;
        }

        return val;
    }
}
