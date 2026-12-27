using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Fonts;

public static partial class NotationFontProfileLoader
{
    private static readonly HashSet<string> AllowedRootProperties = new(StringComparer.Ordinal)
    {
        "schemaVersion",
        "profileId",
        "profileVersion",
        "displayName",
        "compositionStrategy",
        "licensing",
        "subFonts",
        "metrics",
        "signs",
    };

    private static readonly HashSet<string> AllowedLicensingProperties = new(StringComparer.Ordinal)
    {
        "licenseName",
        "licenseUrl",
        "allowRedistribution",
        "allowDocumentEmbedding",
        "allowPdfEmbedding",
        "allowPdfOutlines",
        "attributionNotice",
        "notes",
    };

    private static readonly HashSet<string> AllowedSubFontProperties = new(StringComparer.Ordinal)
    {
        "subFontId",
        "fileName",
        "familyName",
        "role",
        "unitsPerEm",
        "ascenderUnits",
        "descenderUnits",
        "cmapMode",
        "scaleFactor",
        "baselineShiftEm",
        "sha256",
    };

    private static readonly HashSet<string> AllowedMetricsProperties = new(StringComparer.Ordinal)
    {
        "defaultFontSizePt",
        "defaultClusterGapEm",
        "lyricsBaselineOffsetEm",
        "isonBaselineOffsetEm",
        "martyriaBaselineOffsetEm",
    };

    private static readonly HashSet<string> AllowedSignMappingProperties = new(StringComparer.Ordinal)
    {
        "defaultGlyph",
        "placementMode",
        "advancePolicy",
        "explicitAdvanceEm",
        "widthClass",
        "offset",
        "attachPoint",
        "anchors",
        "contextualVariants",
        "defaultColorRole",
    };

    private static readonly HashSet<string> AllowedGlyphRefProperties = new(StringComparer.Ordinal)
    {
        "subFontId",
        "charCode",
        "charHex",
        "glyphId",
        "sequence",
    };

    private static readonly HashSet<string> AllowedContextualVariantProperties = new(StringComparer.Ordinal)
    {
        "description",
        "priority",
        "when",
        "glyph",
        "placementMode",
        "advancePolicy",
        "offset",
    };

    private static readonly HashSet<string> AllowedContextualConditionProperties = new(StringComparer.Ordinal)
    {
        "baseSignIds",
        "presentComponentSignIds",
        "previousSignIds",
        "anchorRole",
        "baseWidthClass",
    };

    public static Result<NotationFontProfile, ImmutableArray<Diagnostic>> LoadFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<NotationFontProfile>([
                Diagnostic.Error(DiagnosticCodes.FontProfileInvalidJson, "Font profile JSON cannot be empty."),
            ]);
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
            });
            return ParseProfile(document.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<NotationFontProfile>([
                Diagnostic.Error(DiagnosticCodes.FontProfileInvalidJson, $"Invalid font profile JSON: {ex.Message}"),
            ]);
        }
    }

    public static Result<NotationFontProfile, ImmutableArray<Diagnostic>> LoadFromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        try
        {
            using var document = JsonDocument.Parse(stream, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
            });
            return ParseProfile(document.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<NotationFontProfile>([
                Diagnostic.Error(DiagnosticCodes.FontProfileInvalidJson, $"Invalid font profile JSON: {ex.Message}"),
            ]);
        }
    }

    private static Result<NotationFontProfile, ImmutableArray<Diagnostic>> ParseProfile(JsonElement root)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.FontProfileInvalidJson, "Font profile root must be a JSON object."));
            return Result.FailMulti<NotationFontProfile>(diagnostics.ToImmutable());
        }

        RejectUnexpectedProperties(root, AllowedRootProperties, "root", diagnostics);

        var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
        var profileIdText = ReadRequiredString(root, "profileId", diagnostics);
        var profileVersion = ReadRequiredString(root, "profileVersion", diagnostics, profileIdText);
        var displayName = ReadRequiredString(root, "displayName", diagnostics, profileIdText);
        var compositionStrategy = ReadRequiredEnum<CompositionStrategy>(root, "compositionStrategy", diagnostics, profileIdText);

        if (schemaVersion is not null)
        {
            if (!SemVerPattern().IsMatch(schemaVersion))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Invalid schemaVersion '{schemaVersion}'. Expected SemVer x.y.z.",
                    profileIdText));
            }
            else if (!IsSupportedMajorVersion(schemaVersion, 1))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileUnsupportedSchemaVersion,
                    $"Unsupported font profile schemaVersion '{schemaVersion}'. Expected 1.x.y.",
                    profileIdText));
            }
        }

        if (profileIdText is not null && !ProfileIdPattern().IsMatch(profileIdText))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Invalid profileId '{profileIdText}'.",
                profileIdText));
        }

        if (profileVersion is not null && !SemVerPattern().IsMatch(profileVersion))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Invalid profileVersion '{profileVersion}'. Expected SemVer x.y.z.",
                profileIdText));
        }

        var licensing = ParseLicensing(root, diagnostics, profileIdText);
        var subFonts = ParseSubFonts(root, diagnostics, profileIdText, out var validSubFontIds);
        var metrics = ParseMetrics(root, diagnostics, profileIdText);
        var signs = ParseSigns(root, validSubFontIds, diagnostics, profileIdText);

        if (diagnostics.Count > 0)
        {
            return Result.FailMulti<NotationFontProfile>(diagnostics.ToImmutable());
        }

        return Result.OkMulti(new NotationFontProfile(
            schemaVersion!,
            new FontProfileId(profileIdText!),
            profileVersion!,
            displayName!,
            compositionStrategy!.Value,
            licensing!,
            subFonts!.Value,
            metrics!,
            signs!.Value));
    }

    private static LicensingMetadata? ParseLicensing(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        if (!root.TryGetProperty("licensing", out var elem) || elem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                "Missing required object 'licensing'.",
                sourceId));
            return null;
        }

        RejectUnexpectedProperties(elem, AllowedLicensingProperties, "licensing", diagnostics, sourceId);

        var licenseName = ReadRequiredString(elem, "licenseName", diagnostics, sourceId);
        var allowRedistribution = ReadRequiredBool(elem, "allowRedistribution", diagnostics, sourceId);
        var allowDocumentEmbedding = ReadRequiredBool(elem, "allowDocumentEmbedding", diagnostics, sourceId);
        var allowPdfEmbedding = ReadRequiredBool(elem, "allowPdfEmbedding", diagnostics, sourceId);
        var allowPdfOutlines = ReadOptionalBool(elem, "allowPdfOutlines", diagnostics, sourceId) ?? false;
        var licenseUrl = ReadOptionalString(elem, "licenseUrl", diagnostics, sourceId);
        var attributionNotice = ReadOptionalString(elem, "attributionNotice", diagnostics, sourceId);
        var notes = ReadOptionalString(elem, "notes", diagnostics, sourceId);

        if (licenseUrl is not null && !Uri.TryCreate(licenseUrl, UriKind.Absolute, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Invalid licensing.licenseUrl '{licenseUrl}'.",
                sourceId));
        }

        if (licenseName is null || allowRedistribution is null || allowDocumentEmbedding is null || allowPdfEmbedding is null)
        {
            return null;
        }

        return new LicensingMetadata(
            licenseName,
            allowRedistribution.Value,
            allowDocumentEmbedding.Value,
            allowPdfEmbedding.Value,
            licenseUrl,
            attributionNotice,
            notes,
            allowPdfOutlines);
    }

    private static ImmutableArray<SubFontDescriptor>? ParseSubFonts(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId,
        out HashSet<string> validSubFontIds)
    {
        validSubFontIds = new HashSet<string>(StringComparer.Ordinal);

        if (!root.TryGetProperty("subFonts", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                "Missing required array 'subFonts'.",
                sourceId));
            return null;
        }

        if (arr.GetArrayLength() == 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                "Array 'subFonts' must contain at least one sub-font.",
                sourceId));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<SubFontDescriptor>();
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidJson,
                    "Each entry in 'subFonts' must be a JSON object.",
                    sourceId));
                continue;
            }

            RejectUnexpectedProperties(item, AllowedSubFontProperties, "subFonts[]", diagnostics, sourceId);

            var subFontId = ReadRequiredString(item, "subFontId", diagnostics, sourceId);
            var fileName = ReadRequiredString(item, "fileName", diagnostics, subFontId ?? sourceId);
            var familyName = ReadRequiredString(item, "familyName", diagnostics, subFontId ?? sourceId);
            var role = ReadRequiredEnum<SubFontRole>(item, "role", diagnostics, subFontId ?? sourceId);
            var unitsPerEm = ReadRequiredInt(item, "unitsPerEm", diagnostics, subFontId ?? sourceId);
            var cmapMode = ReadRequiredEnum<CmapMode>(item, "cmapMode", diagnostics, subFontId ?? sourceId);
            var ascenderUnits = ReadOptionalInt(item, "ascenderUnits", diagnostics, subFontId ?? sourceId);
            var descenderUnits = ReadOptionalInt(item, "descenderUnits", diagnostics, subFontId ?? sourceId);
            var scaleFactor = ReadOptionalDouble(item, "scaleFactor", diagnostics, subFontId ?? sourceId) ?? 1.0;
            var baselineShiftEm = ReadOptionalDouble(item, "baselineShiftEm", diagnostics, subFontId ?? sourceId) ?? 0.0;
            var sha256 = ReadOptionalString(item, "sha256", diagnostics, subFontId ?? sourceId);

            if (subFontId is not null)
            {
                if (!SubFontIdPattern().IsMatch(subFontId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.FontProfileInvalidFieldValue,
                        $"Invalid subFontId '{subFontId}'.",
                        subFontId));
                }
                else if (!validSubFontIds.Add(subFontId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.FontProfileDuplicateSubFontId,
                        $"Duplicate subFontId '{subFontId}'.",
                        subFontId));
                }
            }

            if (unitsPerEm is not null && unitsPerEm.Value < 16)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Sub-font '{subFontId}' unitsPerEm must be >= 16.",
                    subFontId ?? sourceId));
            }

            if (scaleFactor <= 0.0 || !double.IsFinite(scaleFactor))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Sub-font '{subFontId}' scaleFactor must be > 0.",
                    subFontId ?? sourceId));
            }

            if (sha256 is not null && !Sha256Pattern().IsMatch(sha256))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Sub-font '{subFontId}' has invalid sha256 '{sha256}'.",
                    subFontId ?? sourceId));
            }

            if (subFontId is not null && fileName is not null && familyName is not null &&
                role is not null && unitsPerEm is not null && unitsPerEm.Value >= 16 &&
                cmapMode is not null && scaleFactor > 0.0 && double.IsFinite(scaleFactor))
            {
                builder.Add(new SubFontDescriptor(
                    subFontId,
                    fileName,
                    familyName,
                    role.Value,
                    unitsPerEm.Value,
                    cmapMode.Value,
                    ascenderUnits,
                    descenderUnits,
                    scaleFactor,
                    baselineShiftEm,
                    sha256));
            }
        }

        return builder.ToImmutable();
    }

    private static ProfileMetrics? ParseMetrics(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        if (!root.TryGetProperty("metrics", out var elem) || elem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                "Missing required object 'metrics'.",
                sourceId));
            return null;
        }

        RejectUnexpectedProperties(elem, AllowedMetricsProperties, "metrics", diagnostics, sourceId);

        var defaultFontSizePt = ReadRequiredDouble(elem, "defaultFontSizePt", diagnostics, sourceId);
        var defaultClusterGapEm = ReadRequiredDouble(elem, "defaultClusterGapEm", diagnostics, sourceId);
        var lyricsBaselineOffsetEm = ReadRequiredDouble(elem, "lyricsBaselineOffsetEm", diagnostics, sourceId);
        var isonBaselineOffsetEm = ReadRequiredDouble(elem, "isonBaselineOffsetEm", diagnostics, sourceId);
        var martyriaBaselineOffsetEm = ReadOptionalDouble(elem, "martyriaBaselineOffsetEm", diagnostics, sourceId) ?? 0.0;

        if (defaultFontSizePt is not null && (defaultFontSizePt.Value <= 0.0 || !double.IsFinite(defaultFontSizePt.Value)))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                "metrics.defaultFontSizePt must be > 0.",
                sourceId));
        }

        if (defaultClusterGapEm is not null && (defaultClusterGapEm.Value < 0.0 || !double.IsFinite(defaultClusterGapEm.Value)))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                "metrics.defaultClusterGapEm must be >= 0.",
                sourceId));
        }

        if (defaultFontSizePt is null || defaultFontSizePt.Value <= 0.0 || !double.IsFinite(defaultFontSizePt.Value) ||
            defaultClusterGapEm is null || defaultClusterGapEm.Value < 0.0 || !double.IsFinite(defaultClusterGapEm.Value) ||
            lyricsBaselineOffsetEm is null || isonBaselineOffsetEm is null)
        {
            return null;
        }

        return new ProfileMetrics(
            defaultFontSizePt.Value,
            defaultClusterGapEm.Value,
            lyricsBaselineOffsetEm.Value,
            isonBaselineOffsetEm.Value,
            martyriaBaselineOffsetEm);
    }

    private static ImmutableArray<SignMapping>? ParseSigns(
        JsonElement root,
        HashSet<string> validSubFontIds,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId)
    {
        if (!root.TryGetProperty("signs", out var obj) || obj.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                "Missing required object 'signs'.",
                sourceId));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<SignMapping>();
        var count = 0;

        foreach (var prop in obj.EnumerateObject())
        {
            count++;
            var signKey = prop.Name;
            if (!SignIdPattern().IsMatch(signKey))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Invalid signId '{signKey}' in 'signs'.",
                    signKey));
                continue;
            }

            if (prop.Value.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidJson,
                    $"Sign mapping '{signKey}' must be a JSON object.",
                    signKey));
                continue;
            }

            var mapping = ParseSignMapping(signKey, prop.Value, validSubFontIds, diagnostics);
            if (mapping is not null)
            {
                builder.Add(mapping);
            }
        }

        if (count == 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                "Object 'signs' must contain at least one sign mapping.",
                sourceId));
            return null;
        }

        return builder.ToImmutable();
    }

    private static SignMapping? ParseSignMapping(
        string signKey,
        JsonElement elem,
        HashSet<string> validSubFontIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        RejectUnexpectedProperties(elem, AllowedSignMappingProperties, $"signs.{signKey}", diagnostics, signKey);

        GlyphRef? defaultGlyph = null;
        if (!elem.TryGetProperty("defaultGlyph", out var glyphElem) || glyphElem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"Sign '{signKey}' is missing required object 'defaultGlyph'.",
                signKey));
        }
        else
        {
            defaultGlyph = ParseGlyphRef($"signs.{signKey}.defaultGlyph", glyphElem, validSubFontIds, diagnostics, signKey);
        }

        var placementMode = ReadRequiredEnum<PlacementMode>(elem, "placementMode", diagnostics, signKey);
        var advancePolicy = ReadOptionalEnum<AdvancePolicy>(elem, "advancePolicy", diagnostics, signKey) ?? AdvancePolicy.UseFontAdvance;
        var explicitAdvanceEm = ReadOptionalDouble(elem, "explicitAdvanceEm", diagnostics, signKey);
        var widthClass = ReadOptionalEnum<WidthClass>(elem, "widthClass", diagnostics, signKey);
        var offset = ParseOptionalCoordinatePoint(elem, "offset", $"signs.{signKey}.offset", diagnostics, signKey);
        var attachPoint = ParseOptionalCoordinatePoint(elem, "attachPoint", $"signs.{signKey}.attachPoint", diagnostics, signKey);
        var anchors = ParseOptionalAnchors(elem, signKey, diagnostics);
        var variants = ParseOptionalContextualVariants(elem, signKey, validSubFontIds, diagnostics);
        var defaultColorRole = ReadOptionalEnum<NotationColorRole>(elem, "defaultColorRole", diagnostics, signKey) ?? NotationColorRole.PrimaryInk;

        if (explicitAdvanceEm is not null && (explicitAdvanceEm.Value < 0.0 || !double.IsFinite(explicitAdvanceEm.Value)))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Sign '{signKey}' explicitAdvanceEm must be >= 0.",
                signKey));
        }

        if (defaultGlyph is null || placementMode is null)
        {
            return null;
        }

        return new SignMapping(
            new SignId(signKey),
            defaultGlyph,
            placementMode.Value,
            advancePolicy,
            explicitAdvanceEm,
            widthClass,
            offset,
            attachPoint,
            anchors,
            variants,
            defaultColorRole);
    }

    private static GlyphRef? ParseGlyphRef(
        string path,
        JsonElement elem,
        HashSet<string> validSubFontIds,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        RejectUnexpectedProperties(elem, AllowedGlyphRefProperties, path, diagnostics, sourceId);

        var subFontId = ReadRequiredString(elem, "subFontId", diagnostics, sourceId);
        var charCode = ReadOptionalInt(elem, "charCode", diagnostics, sourceId);
        var charHex = ReadOptionalString(elem, "charHex", diagnostics, sourceId);
        var glyphId = ReadOptionalInt(elem, "glyphId", diagnostics, sourceId);
        var sequence = ParseOptionalIntArray(elem, "sequence", path, diagnostics, sourceId);

        if (subFontId is not null)
        {
            if (!SubFontIdPattern().IsMatch(subFontId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"{path}.subFontId '{subFontId}' is invalid.",
                    sourceId));
            }
            else if (!validSubFontIds.Contains(subFontId))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileUnknownSubFontRef,
                    $"{path}.subFontId '{subFontId}' does not exist in subFonts.",
                    sourceId));
            }
        }

        if (charCode is not null && (charCode.Value < 0 || charCode.Value > 1114111))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"{path}.charCode must be between 0 and 1114111.",
                sourceId));
        }

        if (charHex is not null && !CharHexPattern().IsMatch(charHex))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"{path}.charHex '{charHex}' must match ^U\\+[0-9A-F]{{4,6}}$.",
                sourceId));
        }

        if (glyphId is not null && glyphId.Value < 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"{path}.glyphId must be >= 0.",
                sourceId));
        }

        if (sequence is not null)
        {
            if (sequence.Value.IsEmpty)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"{path}.sequence must contain at least one codepoint.",
                    sourceId));
            }
            else if (sequence.Value.Any(static cp => cp < 0 || cp > 1114111))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"{path}.sequence codepoints must be between 0 and 1114111.",
                    sourceId));
            }
        }

        var hasTarget = charCode.HasValue || glyphId.HasValue || (sequence is { IsDefaultOrEmpty: false });
        if (!hasTarget)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"{path} must specify at least one of charCode, glyphId, or sequence.",
                sourceId));
        }

        if (subFontId is null || !hasTarget)
        {
            return null;
        }

        return new GlyphRef(subFontId, charCode, charHex, glyphId, sequence ?? ImmutableArray<int>.Empty);
    }

    private static CoordinatePoint? ParseOptionalCoordinatePoint(
        JsonElement parent,
        string propertyName,
        string path,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        if (!parent.TryGetProperty(propertyName, out var elem))
        {
            return null;
        }

        if (elem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidJson,
                $"'{path}' must be a JSON object.",
                sourceId));
            return null;
        }

        return ParseCoordinatePointObject(elem, path, diagnostics, sourceId);
    }

    private static CoordinatePoint? ParseCoordinatePointObject(
        JsonElement elem,
        string path,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        foreach (var prop in elem.EnumerateObject())
        {
            if (prop.Name is not ("x" or "y" or "unit"))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Unexpected property '{prop.Name}' in '{path}'.",
                    sourceId));
            }
        }

        var x = ReadRequiredDouble(elem, "x", diagnostics, sourceId);
        var y = ReadRequiredDouble(elem, "y", diagnostics, sourceId);
        var unit = ReadOptionalEnum<CoordinateUnit>(elem, "unit", diagnostics, sourceId) ?? CoordinateUnit.Em;

        if (x is null || y is null)
        {
            return null;
        }

        return new CoordinatePoint(x.Value, y.Value, unit);
    }

    private static ImmutableDictionary<AnchorRole, CoordinatePoint> ParseOptionalAnchors(
        JsonElement parent,
        string signKey,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty("anchors", out var elem))
        {
            return ImmutableDictionary<AnchorRole, CoordinatePoint>.Empty;
        }

        if (elem.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidJson,
                $"signs.{signKey}.anchors must be a JSON object.",
                signKey));
            return ImmutableDictionary<AnchorRole, CoordinatePoint>.Empty;
        }

        var builder = ImmutableDictionary.CreateBuilder<AnchorRole, CoordinatePoint>();
        foreach (var prop in elem.EnumerateObject())
        {
            if (!Enum.TryParse<AnchorRole>(prop.Name, ignoreCase: true, out var role))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Invalid AnchorRole '{prop.Name}' in signs.{signKey}.anchors.",
                    signKey));
                continue;
            }

            if (prop.Value.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidJson,
                    $"Anchor '{prop.Name}' in signs.{signKey}.anchors must be a JSON object.",
                    signKey));
                continue;
            }

            var pt = ParseCoordinatePointObject(prop.Value, $"signs.{signKey}.anchors.{prop.Name}", diagnostics, signKey);
            if (pt is not null)
            {
                builder[role] = pt.Value;
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<ContextualVariantRule> ParseOptionalContextualVariants(
        JsonElement parent,
        string signKey,
        HashSet<string> validSubFontIds,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!parent.TryGetProperty("contextualVariants", out var arr))
        {
            return ImmutableArray<ContextualVariantRule>.Empty;
        }

        if (arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidJson,
                $"signs.{signKey}.contextualVariants must be an array.",
                signKey));
            return ImmutableArray<ContextualVariantRule>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<ContextualVariantRule>();
        var index = 0;
        foreach (var item in arr.EnumerateArray())
        {
            var path = $"signs.{signKey}.contextualVariants[{index}]";
            index++;

            if (item.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidJson,
                    $"{path} must be a JSON object.",
                    signKey));
                continue;
            }

            RejectUnexpectedProperties(item, AllowedContextualVariantProperties, path, diagnostics, signKey);

            var description = ReadOptionalString(item, "description", diagnostics, signKey);
            var priority = ReadOptionalInt(item, "priority", diagnostics, signKey) ?? 0;
            var placementMode = ReadOptionalEnum<PlacementMode>(item, "placementMode", diagnostics, signKey);
            var advancePolicy = ReadOptionalEnum<AdvancePolicy>(item, "advancePolicy", diagnostics, signKey);
            var offset = ParseOptionalCoordinatePoint(item, "offset", $"{path}.offset", diagnostics, signKey);

            ContextualCondition? when = null;
            if (!item.TryGetProperty("when", out var whenElem) || whenElem.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileMissingRequiredField,
                    $"{path} is missing required object 'when'.",
                    signKey));
            }
            else
            {
                when = ParseContextualCondition($"{path}.when", whenElem, diagnostics, signKey);
            }

            GlyphRef? glyph = null;
            if (!item.TryGetProperty("glyph", out var glyphElem) || glyphElem.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileMissingRequiredField,
                    $"{path} is missing required object 'glyph'.",
                    signKey));
            }
            else
            {
                glyph = ParseGlyphRef($"{path}.glyph", glyphElem, validSubFontIds, diagnostics, signKey);
            }

            if (when is not null && glyph is not null)
            {
                builder.Add(new ContextualVariantRule(when, glyph, priority, description, placementMode, advancePolicy, offset));
            }
        }

        return builder.ToImmutable();
    }

    private static ContextualCondition? ParseContextualCondition(
        string path,
        JsonElement elem,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        RejectUnexpectedProperties(elem, AllowedContextualConditionProperties, path, diagnostics, sourceId);

        var propCount = 0;
        foreach (var _ in elem.EnumerateObject())
        {
            propCount++;
        }

        if (propCount == 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"{path} must specify at least one condition property.",
                sourceId));
            return null;
        }

        var baseSignIds = ParseOptionalSignIdArray(elem, "baseSignIds", path, diagnostics, sourceId);
        var presentComponentSignIds = ParseOptionalSignIdArray(elem, "presentComponentSignIds", path, diagnostics, sourceId);
        var previousSignIds = ParseOptionalSignIdArray(elem, "previousSignIds", path, diagnostics, sourceId);
        var anchorRole = ReadOptionalEnum<AnchorRole>(elem, "anchorRole", diagnostics, sourceId);
        var baseWidthClass = ReadOptionalEnum<WidthClass>(elem, "baseWidthClass", diagnostics, sourceId);

        return new ContextualCondition(
            baseSignIds,
            presentComponentSignIds,
            previousSignIds,
            anchorRole,
            baseWidthClass);
    }

    private static ImmutableArray<SignId> ParseOptionalSignIdArray(
        JsonElement parent,
        string propertyName,
        string path,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        if (!parent.TryGetProperty(propertyName, out var arr))
        {
            return ImmutableArray<SignId>.Empty;
        }

        if (arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() == 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"{path}.{propertyName} must be a non-empty array of strings.",
                sourceId));
            return ImmutableArray<SignId>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<SignId>();
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"{path}.{propertyName} must contain non-empty strings.",
                    sourceId));
                continue;
            }

            builder.Add(new SignId(item.GetString()!));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<int>? ParseOptionalIntArray(
        JsonElement parent,
        string propertyName,
        string path,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string sourceId)
    {
        if (!parent.TryGetProperty(propertyName, out var arr))
        {
            return null;
        }

        if (arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidJson,
                $"{path}.{propertyName} must be an array of integers.",
                sourceId));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<int>();
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Number || !item.TryGetInt32(out var val))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"{path}.{propertyName} must contain 32-bit integers.",
                    sourceId));
                return null;
            }

            builder.Add(val);
        }

        return builder.ToImmutable();
    }

    private static void RejectUnexpectedProperties(
        JsonElement obj,
        HashSet<string> allowedProperties,
        string path,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (!allowedProperties.Contains(prop.Name))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidFieldValue,
                    $"Unexpected property '{prop.Name}' in '{path}'.",
                    sourceId));
            }
        }
    }

    private static string? ReadRequiredString(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"Missing or non-string required field '{propertyName}'.",
                sourceId));
            return null;
        }

        var value = prop.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Required field '{propertyName}' cannot be empty.",
                sourceId));
            return null;
        }

        return value;
    }

    private static string? ReadOptionalString(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Field '{propertyName}' must be a string.",
                sourceId));
            return null;
        }

        return prop.GetString();
    }

    private static bool? ReadRequiredBool(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"Missing or non-boolean required field '{propertyName}'.",
                sourceId));
            return null;
        }

        return prop.GetBoolean();
    }

    private static bool? ReadOptionalBool(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Field '{propertyName}' must be a boolean.",
                sourceId));
            return null;
        }

        return prop.GetBoolean();
    }

    private static int? ReadRequiredInt(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetInt32(out var value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"Missing or non-integer required field '{propertyName}'.",
                sourceId));
            return null;
        }

        return value;
    }

    private static int? ReadOptionalInt(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt32(out var value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Field '{propertyName}' must be an integer.",
                sourceId));
            return null;
        }

        return value;
    }

    private static double? ReadRequiredDouble(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.Number ||
            !prop.TryGetDouble(out var value) ||
            !double.IsFinite(value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileMissingRequiredField,
                $"Missing or non-numeric required field '{propertyName}'.",
                sourceId));
            return null;
        }

        return value;
    }

    private static double? ReadOptionalDouble(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.Number || !prop.TryGetDouble(out var value) || !double.IsFinite(value))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Field '{propertyName}' must be a finite number.",
                sourceId));
            return null;
        }

        return value;
    }

    private static TEnum? ReadRequiredEnum<TEnum>(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propertyName, diagnostics, sourceId);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var parsed))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Invalid {typeof(TEnum).Name} value '{text}' for '{propertyName}'.",
                sourceId));
            return null;
        }

        return parsed;
    }

    private static TEnum? ReadOptionalEnum<TEnum>(
        JsonElement obj,
        string propertyName,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        string? sourceId = null)
        where TEnum : struct, Enum
    {
        if (!obj.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Field '{propertyName}' must be a string.",
                sourceId));
            return null;
        }

        var text = prop.GetString();
        if (string.IsNullOrWhiteSpace(text) || !Enum.TryParse<TEnum>(text, ignoreCase: true, out var parsed))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Invalid {typeof(TEnum).Name} value '{text}' for '{propertyName}'.",
                sourceId));
            return null;
        }

        return parsed;
    }

    private static bool IsSupportedMajorVersion(string version, int expectedMajor)
    {
        var parts = version.Split('.');
        return parts.Length == 3 && int.TryParse(parts[0], out var major) && major == expectedMajor;
    }

    [GeneratedRegex("^[0-9]+\\.[0-9]+\\.[0-9]+$")]
    private static partial Regex SemVerPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{1,63}$")]
    private static partial Regex ProfileIdPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{1,31}$")]
    private static partial Regex SubFontIdPattern();

    [GeneratedRegex("^[a-z0-9]+(\\.[a-z0-9_-]+)+$")]
    private static partial Regex SignIdPattern();

    [GeneratedRegex("^[a-fA-F0-9]{64}$")]
    private static partial Regex Sha256Pattern();

    [GeneratedRegex("^U\\+[0-9A-F]{4,6}$")]
    private static partial Regex CharHexPattern();
}
