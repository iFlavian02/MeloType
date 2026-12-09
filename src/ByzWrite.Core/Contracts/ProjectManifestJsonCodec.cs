using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Deterministic JSON serializer/deserializer for <see cref="ProjectManifest"/> (<c>manifest.json</c> in <c>.psbook</c>).
/// </summary>
public static class ProjectManifestJsonCodec
{
    public static string Serialize(ProjectManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            WriteManifest(writer, manifest);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static Result<ProjectManifest, ImmutableArray<Diagnostic>> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result.FailMulti<ProjectManifest>([
                Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest JSON cannot be empty."),
            ]);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return ParseManifest(doc.RootElement);
        }
        catch (JsonException ex)
        {
            return Result.FailMulti<ProjectManifest>([
                Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Invalid manifest JSON: {ex.Message}"),
            ]);
        }
    }

    private static void WriteManifest(Utf8JsonWriter w, ProjectManifest manifest)
    {
        w.WriteStartObject();
        w.WriteString("schemaVersion", manifest.SchemaVersion);
        w.WriteString("documentSchemaVersion", manifest.DocumentSchemaVersion);
        w.WriteString("documentId", manifest.DocumentId.Value);
        w.WriteString("documentEntryPath", manifest.DocumentEntryPath);
        w.WriteString("notationCatalogId", manifest.NotationCatalogId);
        w.WriteString("notationCatalogVersion", manifest.NotationCatalogVersion);

        w.WritePropertyName("fontProfiles");
        w.WriteStartArray();
        foreach (var profile in manifest.FontProfiles)
        {
            w.WriteStartObject();
            w.WriteString("profileId", profile.ProfileId.Value);
            w.WriteString("profileVersion", profile.ProfileVersion);
            w.WriteString("displayName", profile.DisplayName);
            w.WriteBoolean("embedded", profile.Embedded);
            w.WritePropertyName("subFonts");
            w.WriteStartArray();
            foreach (var subFont in profile.SubFonts)
            {
                w.WriteStartObject();
                w.WriteString("subFontId", subFont.SubFontId);
                w.WriteString("fileName", subFont.FileName);
                w.WriteString("familyName", subFont.FamilyName);
                w.WriteString("sha256", subFont.Sha256);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WritePropertyName("assets");
        w.WriteStartArray();
        foreach (var asset in manifest.Assets)
        {
            w.WriteStartObject();
            w.WriteString("assetId", asset.AssetId.Value);
            w.WriteString("kind", asset.Kind.ToString());
            w.WriteString("relativePath", asset.RelativePath);
            w.WriteString("mediaType", asset.MediaType);
            w.WriteString("sha256", asset.Sha256);
            w.WriteNumber("byteLength", asset.ByteLength);
            w.WriteString("displayName", asset.DisplayName);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WriteString("previewEntryPath", manifest.PreviewEntryPath);
        w.WriteString("applicationVersion", manifest.ApplicationVersion);
        if (manifest.SavedUtc is { } savedUtc)
        {
            w.WriteString("savedUtc", savedUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }
        else
        {
            w.WriteNull("savedUtc");
        }

        w.WritePropertyName("textFonts");
        w.WriteStartArray();
        foreach (var textFont in manifest.TextFonts)
        {
            w.WriteStartObject();
            w.WriteString("fontFamily", textFont.FontFamily);
            w.WriteBoolean("isBold", textFont.IsBold);
            w.WriteBoolean("isItalic", textFont.IsItalic);
            w.WriteString("fontVersion", textFont.FontVersion);
            w.WriteString("sha256", textFont.Sha256);
            w.WriteBoolean("embedded", textFont.Embedded);
            w.WriteEndObject();
        }

        w.WriteEndArray();

        w.WriteEndObject();
    }

    private static Result<ProjectManifest, ImmutableArray<Diagnostic>> ParseManifest(JsonElement root)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest root must be a JSON object."));
            return Result.FailMulti<ProjectManifest>(diagnostics.ToImmutable());
        }

        var schemaVersion = ReadRequiredString(root, "schemaVersion", diagnostics);
        if (schemaVersion is not null)
        {
            var pkgClass = ContractVersions.ClassifyPackageVersion(schemaVersion);
            if (pkgClass != SchemaVersionClassification.Supported)
            {
                var message = pkgClass == SchemaVersionClassification.Future
                    ? $"Unsupported future project package schemaVersion '{schemaVersion}'. Expected 1.0.x."
                    : $"Unsupported project package schemaVersion '{schemaVersion}'. Expected 1.0.x.";
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.PackageUnsupportedVersion,
                    message));
            }
        }

        var documentSchemaVersion = ReadRequiredString(root, "documentSchemaVersion", diagnostics);
        if (documentSchemaVersion is not null)
        {
            var docClass = ContractVersions.ClassifyDocumentVersion(documentSchemaVersion);
            if (docClass != SchemaVersionClassification.Supported)
            {
                var message = docClass == SchemaVersionClassification.Future
                    ? $"Unsupported future documentSchemaVersion '{documentSchemaVersion}'. Expected 1.0.x."
                    : $"Unsupported documentSchemaVersion '{documentSchemaVersion}'. Expected 1.0.x.";
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.PackageUnsupportedVersion,
                    message));
            }
        }

        var docIdText = ReadRequiredString(root, "documentId", diagnostics);
        var rawDocEntryPath = ReadRequiredString(root, "documentEntryPath", diagnostics);
        string? normalizedDocEntryPath = null;
        if (rawDocEntryPath is not null)
        {
            if (ProjectPackagePath.TryNormalizeEntryPath(rawDocEntryPath, out var normDoc, out var pathError))
            {
                normalizedDocEntryPath = normDoc;
            }
            else if (pathError is not null)
            {
                diagnostics.Add(pathError);
            }
        }

        var catalogId = ReadRequiredString(root, "notationCatalogId", diagnostics);
        var catalogVersion = ReadRequiredString(root, "notationCatalogVersion", diagnostics);

        var fontProfiles = ParseFontProfiles(root, diagnostics);
        var assets = ParseAssets(root, diagnostics);
        var textFonts = ParseOptionalTextFonts(root, diagnostics);

        string? previewEntryPath = null;
        if (root.TryGetProperty("previewEntryPath", out var previewProp) && previewProp.ValueKind != JsonValueKind.Null)
        {
            if (previewProp.ValueKind != JsonValueKind.String)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Field 'previewEntryPath' must be a string or null."));
            }
            else
            {
                var rawPreview = previewProp.GetString();
                if (!string.IsNullOrWhiteSpace(rawPreview))
                {
                    if (ProjectPackagePath.TryNormalizePreviewPath(rawPreview, out var normPreview, out var previewErr))
                    {
                        previewEntryPath = normPreview;
                    }
                    else if (previewErr is not null)
                    {
                        diagnostics.Add(previewErr);
                    }
                }
            }
        }

        var appVersion = ReadOptionalString(root, "applicationVersion");

        DateTimeOffset? savedUtc = null;
        if (root.TryGetProperty("savedUtc", out var savedProp) && savedProp.ValueKind != JsonValueKind.Null)
        {
            if (savedProp.ValueKind != JsonValueKind.String ||
                !DateTimeOffset.TryParse(
                    savedProp.GetString(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var parsedUtc))
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Field 'savedUtc' must be a valid ISO-8601 timestamp or null."));
            }
            else
            {
                savedUtc = parsedUtc.ToUniversalTime();
            }
        }

        if (diagnostics.Count > 0)
        {
            return Result.FailMulti<ProjectManifest>(diagnostics.ToImmutable());
        }

        return Result.OkMulti(new ProjectManifest(
            schemaVersion!,
            documentSchemaVersion!,
            new DocumentId(docIdText!),
            normalizedDocEntryPath!,
            catalogId!,
            catalogVersion!,
            fontProfiles!.Value,
            assets!.Value,
            previewEntryPath,
            appVersion,
            savedUtc,
            textFonts));
    }

    private static ImmutableArray<ManifestFontProfileRef>? ParseFontProfiles(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("fontProfiles", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest missing required array 'fontProfiles'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<ManifestFontProfileRef>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Each entry in 'fontProfiles' must be an object."));
                continue;
            }

            var profileId = ReadRequiredString(el, "profileId", diagnostics);
            var profileVersion = ReadRequiredString(el, "profileVersion", diagnostics);
            var embedded = ReadRequiredBool(el, "embedded", diagnostics);

            var subFontsBuilder = ImmutableArray.CreateBuilder<ManifestFontSubFontInfo>();
            if (el.TryGetProperty("subFonts", out var sfArr))
            {
                if (sfArr.ValueKind != JsonValueKind.Array)
                {
                    diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Field 'subFonts' in fontProfile must be an array."));
                }
                else
                {
                    foreach (var sfEl in sfArr.EnumerateArray())
                    {
                        if (sfEl.ValueKind != JsonValueKind.Object)
                        {
                            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Each entry in 'subFonts' must be an object."));
                            continue;
                        }

                        var sfId = ReadRequiredString(sfEl, "subFontId", diagnostics);
                        var fileName = ReadRequiredString(sfEl, "fileName", diagnostics);
                        var familyName = ReadRequiredString(sfEl, "familyName", diagnostics);
                        if (sfId is null || fileName is null || familyName is null)
                        {
                            continue;
                        }

                        subFontsBuilder.Add(new ManifestFontSubFontInfo(
                            sfId,
                            fileName,
                            familyName,
                            ReadOptionalString(sfEl, "sha256")));
                    }
                }
            }

            if (profileId is null || profileVersion is null || embedded is null)
            {
                continue;
            }

            builder.Add(new ManifestFontProfileRef(
                new FontProfileId(profileId),
                profileVersion,
                ReadOptionalString(el, "displayName"),
                embedded.Value,
                subFontsBuilder.ToImmutable()));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<ManifestAssetEntry>? ParseAssets(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("assets", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest missing required array 'assets'."));
            return null;
        }

        var builder = ImmutableArray.CreateBuilder<ManifestAssetEntry>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Each entry in 'assets' must be an object."));
                continue;
            }

            var assetId = ReadRequiredString(el, "assetId", diagnostics);
            var kind = ReadRequiredEnum<AssetKind>(el, "kind", diagnostics);
            var rawPath = ReadRequiredString(el, "relativePath", diagnostics);
            var mediaType = ReadRequiredString(el, "mediaType", diagnostics);
            var sha256 = ReadRequiredString(el, "sha256", diagnostics);
            var byteLength = ReadRequiredInt64(el, "byteLength", diagnostics);

            string? normalizedPath = null;
            if (rawPath is not null)
            {
                if (ProjectPackagePath.TryNormalizeAssetPath(rawPath, out var normPath, out var pathErr))
                {
                    normalizedPath = normPath;
                }
                else if (pathErr is not null)
                {
                    diagnostics.Add(pathErr);
                }
            }

            if (byteLength is < 0)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest asset 'byteLength' cannot be negative."));
            }

            if (assetId is null || kind is null || normalizedPath is null || mediaType is null || sha256 is null || byteLength is null or < 0)
            {
                continue;
            }

            builder.Add(new ManifestAssetEntry(
                new AssetId(assetId),
                kind.Value,
                normalizedPath,
                mediaType,
                sha256,
                byteLength.Value,
                ReadOptionalString(el, "displayName")));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<ManifestTextFontRef> ParseOptionalTextFonts(
        JsonElement root,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!root.TryGetProperty("textFonts", out var arr) || arr.ValueKind == JsonValueKind.Null)
        {
            return ImmutableArray<ManifestTextFontRef>.Empty;
        }

        if (arr.ValueKind != JsonValueKind.Array)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Manifest field 'textFonts' must be an array."));
            return ImmutableArray<ManifestTextFontRef>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<ManifestTextFontRef>();
        foreach (var el in arr.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, "Each entry in 'textFonts' must be an object."));
                continue;
            }

            var fontFamily = ReadRequiredString(el, "fontFamily", diagnostics);
            var isBold = ReadOptionalBool(el, "isBold", diagnostics) ?? false;
            var isItalic = ReadOptionalBool(el, "isItalic", diagnostics) ?? false;
            var embedded = ReadOptionalBool(el, "embedded", diagnostics) ?? false;
            var fontVersion = ReadOptionalString(el, "fontVersion");
            var sha256 = ReadOptionalString(el, "sha256");

            if (fontFamily is null)
            {
                continue;
            }

            builder.Add(new ManifestTextFontRef(
                fontFamily,
                isBold,
                isItalic,
                fontVersion,
                sha256,
                embedded));
        }

        return builder.ToImmutable();
    }

    private static string? ReadRequiredString(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Manifest missing required string field '{propName}'."));
            return null;
        }

        var val = prop.GetString();
        if (string.IsNullOrWhiteSpace(val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Manifest field '{propName}' cannot be empty."));
            return null;
        }

        return val;
    }

    private static bool? ReadRequiredBool(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) ||
            (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Manifest missing required boolean field '{propName}'."));
            return null;
        }

        return prop.GetBoolean();
    }

    private static long? ReadRequiredInt64(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind != JsonValueKind.Number || !prop.TryGetInt64(out var val))
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Manifest missing required integer field '{propName}'."));
            return null;
        }

        return val;
    }

    private static TEnum? ReadRequiredEnum<TEnum>(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
        where TEnum : struct, Enum
    {
        var text = ReadRequiredString(obj, propName, diagnostics);
        if (text is null)
        {
            return null;
        }

        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var val))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.PackageInvalidManifest,
                $"Invalid {typeof(TEnum).Name} value '{text}' for manifest field '{propName}'."));
            return null;
        }

        return val;
    }

    private static string? ReadOptionalString(JsonElement obj, string propName)
        => obj.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static bool? ReadOptionalBool(JsonElement obj, string propName, ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!obj.TryGetProperty(propName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.True && prop.ValueKind != JsonValueKind.False)
        {
            diagnostics.Add(Diagnostic.Error(DiagnosticCodes.PackageInvalidManifest, $"Manifest field '{propName}' must be a boolean."));
            return null;
        }

        return prop.GetBoolean();
    }
}
