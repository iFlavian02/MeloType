using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Pure, deterministic schema inspection and explicit migration pipeline (<c>0.9.0 → 1.0.0</c>)
/// for <c>manifest.json</c> and <c>document.json</c>.
/// </summary>
public static class ProjectMigrationPipeline
{
    private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

    public static Result<(string? SchemaVersion, string? DocumentSchemaVersion), Diagnostic> InspectManifestVersions(
        string rawManifestJson)
    {
        if (string.IsNullOrWhiteSpace(rawManifestJson))
        {
            return Result.Fail<(string?, string?)>(
                DiagnosticCodes.PackageInvalidManifest,
                "Manifest JSON cannot be empty.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawManifestJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Result.Fail<(string?, string?)>(
                    DiagnosticCodes.PackageInvalidManifest,
                    "Manifest root must be a JSON object.");
            }

            var schemaVersion = ReadOptionalStringProperty(doc.RootElement, "schemaVersion");
            var docSchemaVersion = ReadOptionalStringProperty(doc.RootElement, "documentSchemaVersion");
            return Result.Ok((schemaVersion, docSchemaVersion));
        }
        catch (JsonException ex)
        {
            return Result.Fail<(string?, string?)>(
                DiagnosticCodes.PackageInvalidManifest,
                $"Invalid manifest JSON: {ex.Message}");
        }
    }

    public static Result<string?, Diagnostic> InspectDocumentVersion(string rawDocumentJson)
    {
        if (string.IsNullOrWhiteSpace(rawDocumentJson))
        {
            return Result.Fail<string?>(
                DiagnosticCodes.ContractInvalidJson,
                "Document JSON cannot be empty.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawDocumentJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Result.Fail<string?>(
                    DiagnosticCodes.ContractInvalidJson,
                    "Document root must be a JSON object.");
            }

            var schemaVersion = ReadOptionalStringProperty(doc.RootElement, "schemaVersion");
            return Result.Ok(schemaVersion);
        }
        catch (JsonException ex)
        {
            return Result.Fail<string?>(
                DiagnosticCodes.ContractInvalidJson,
                $"Invalid document JSON: {ex.Message}");
        }
    }

    public static Result<MigratedJsonPayload, Diagnostic> MigrateManifestJson(string rawManifestJson)
    {
        if (string.IsNullOrWhiteSpace(rawManifestJson))
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageInvalidManifest,
                "Manifest JSON cannot be empty.");
        }

        JsonObject root;
        try
        {
            var parsedNode = JsonNode.Parse(rawManifestJson);
            if (parsedNode is not JsonObject obj)
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageInvalidManifest,
                    "Manifest root must be a JSON object.");
            }

            root = obj;
        }
        catch (JsonException ex)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageInvalidManifest,
                $"Invalid manifest JSON: {ex.Message}");
        }

        var rawPkgVersion = ReadNodeString(root["schemaVersion"]);
        var rawDocVersion = ReadNodeString(root["documentSchemaVersion"]);

        var pkgClass = ContractVersions.ClassifyPackageVersion(rawPkgVersion);
        var docClass = ContractVersions.ClassifyDocumentVersion(rawDocVersion);

        if (pkgClass == SchemaVersionClassification.Future)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageFutureVersion,
                $"Package schemaVersion '{rawPkgVersion}' is from a newer version of ByzWrite and cannot be opened.");
        }

        if (docClass == SchemaVersionClassification.Future)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageFutureVersion,
                $"Manifest documentSchemaVersion '{rawDocVersion}' is from a newer version of ByzWrite and cannot be opened.");
        }

        if (pkgClass == SchemaVersionClassification.LegacyUnsupported)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageUnsupportedVersion,
                $"Legacy project package schemaVersion '{rawPkgVersion}' has no supported migration path.");
        }

        if (docClass == SchemaVersionClassification.LegacyUnsupported)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageUnsupportedVersion,
                $"Legacy manifest documentSchemaVersion '{rawDocVersion}' has no supported migration path.");
        }

        if (pkgClass == SchemaVersionClassification.Invalid || docClass == SchemaVersionClassification.Invalid)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageInvalidManifest,
                "Manifest has missing or invalid schemaVersion/documentSchemaVersion.");
        }

        if (pkgClass == SchemaVersionClassification.Supported && docClass == SchemaVersionClassification.Supported)
        {
            return Result.Ok(new MigratedJsonPayload(
                rawManifestJson,
                rawPkgVersion!,
                rawPkgVersion!,
                ImmutableArray<ProjectMigrationStepRecord>.Empty));
        }

        var steps = ImmutableArray.CreateBuilder<ProjectMigrationStepRecord>();

        if (pkgClass == SchemaVersionClassification.Supported && docClass == SchemaVersionClassification.LegacyMigratable)
        {
            root["documentSchemaVersion"] = ContractVersions.BookDocumentSchemaVersion;
            steps.Add(new ProjectMigrationStepRecord(
                "manifest",
                rawDocVersion!,
                ContractVersions.BookDocumentSchemaVersion,
                $"Updated manifest documentSchemaVersion from {rawDocVersion} to {ContractVersions.BookDocumentSchemaVersion}."));

            return Result.Ok(new MigratedJsonPayload(
                root.ToJsonString(IndentedJsonOptions),
                rawPkgVersion!,
                ContractVersions.ProjectPackageFormatVersion,
                steps.ToImmutable()));
        }

        // pkgClass == LegacyMigratable (0.9.0)
        try
        {
            if (string.IsNullOrWhiteSpace(ReadNodeString(root["documentId"])))
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest is missing required 'documentId'.");
            }

            if (!RenameOrRequireString(root, "documentPath", "documentEntryPath"))
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest is missing required 'documentPath' or 'documentEntryPath'.");
            }

            if (!RenameOrRequireString(root, "catalogId", "notationCatalogId"))
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest is missing required 'catalogId' or 'notationCatalogId'.");
            }

            if (!RenameOrRequireString(root, "catalogVersion", "notationCatalogVersion"))
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest is missing required 'catalogVersion' or 'notationCatalogVersion'.");
            }

            root["schemaVersion"] = ContractVersions.ProjectPackageFormatVersion;
            root["documentSchemaVersion"] = ContractVersions.BookDocumentSchemaVersion;

            if (root["fontProfiles"] is null)
            {
                root["fontProfiles"] = new JsonArray();
            }
            else if (root["fontProfiles"] is JsonArray fpArray)
            {
                foreach (var item in fpArray)
                {
                    if (item is not JsonObject fpObj)
                    {
                        return Result.Fail<MigratedJsonPayload>(
                            DiagnosticCodes.PackageMigrationFailed,
                            "Legacy v0.9.0 manifest 'fontProfiles' contains a non-object entry.");
                    }

                    fpObj["embedded"] ??= false;
                    fpObj["subFonts"] ??= new JsonArray();
                }
            }
            else
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest field 'fontProfiles' must be an array.");
            }

            if (root["assets"] is null)
            {
                root["assets"] = new JsonArray();
            }
            else if (root["assets"] is JsonArray assetArray)
            {
                foreach (var item in assetArray)
                {
                    if (item is not JsonObject assetObj)
                    {
                        return Result.Fail<MigratedJsonPayload>(
                            DiagnosticCodes.PackageMigrationFailed,
                            "Legacy v0.9.0 manifest 'assets' contains a non-object entry.");
                    }

                    RenamePropertyIfTargetMissing(assetObj, "path", "relativePath");
                    RenamePropertyIfTargetMissing(assetObj, "sizeBytes", "byteLength");
                }
            }
            else
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 manifest field 'assets' must be an array.");
            }

            steps.Add(new ProjectMigrationStepRecord(
                "manifest",
                rawPkgVersion!,
                ContractVersions.ProjectPackageFormatVersion,
                $"Migrated manifest.json from {rawPkgVersion} to {ContractVersions.ProjectPackageFormatVersion} (normalized entry/catalog/asset fields)."));

            return Result.Ok(new MigratedJsonPayload(
                root.ToJsonString(IndentedJsonOptions),
                rawPkgVersion!,
                ContractVersions.ProjectPackageFormatVersion,
                steps.ToImmutable()));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageMigrationFailed,
                $"Failed to migrate legacy manifest: {ex.Message}");
        }
    }

    public static Result<MigratedJsonPayload, Diagnostic> MigrateDocumentJson(string rawDocumentJson)
    {
        if (string.IsNullOrWhiteSpace(rawDocumentJson))
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.ContractInvalidJson,
                "Document JSON cannot be empty.");
        }

        JsonObject root;
        try
        {
            var parsedNode = JsonNode.Parse(rawDocumentJson);
            if (parsedNode is not JsonObject obj)
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.ContractInvalidJson,
                    "Document root must be a JSON object.");
            }

            root = obj;
        }
        catch (JsonException ex)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.ContractInvalidJson,
                $"Invalid document JSON: {ex.Message}");
        }

        var rawVersion = ReadNodeString(root["schemaVersion"]);
        var versionClass = ContractVersions.ClassifyDocumentVersion(rawVersion);

        switch (versionClass)
        {
            case SchemaVersionClassification.Future:
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageFutureVersion,
                    $"Document schemaVersion '{rawVersion}' is from a newer version of ByzWrite and cannot be opened.");

            case SchemaVersionClassification.LegacyUnsupported:
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageUnsupportedVersion,
                    $"Legacy document schemaVersion '{rawVersion}' has no supported migration path.");

            case SchemaVersionClassification.Invalid:
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.ContractInvalidJson,
                    "Document has missing or invalid schemaVersion.");

            case SchemaVersionClassification.Supported:
                return Result.Ok(new MigratedJsonPayload(
                    rawDocumentJson,
                    rawVersion!,
                    rawVersion!,
                    ImmutableArray<ProjectMigrationStepRecord>.Empty));
        }

        // LegacyMigratable (0.9.0 -> 1.0.0)
        try
        {
            root["schemaVersion"] = ContractVersions.BookDocumentSchemaVersion;

            // metadata
            if (root["metadata"] is null)
            {
                root["metadata"] = new JsonObject();
            }

            if (root["metadata"] is not JsonObject metadataObj)
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 document field 'metadata' must be an object.");
            }

            metadataObj["primaryLanguage"] ??= "ro";
            if (!metadataObj.ContainsKey("subtitle"))
            {
                metadataObj["subtitle"] = null;
            }

            if (!metadataObj.ContainsKey("composer"))
            {
                metadataObj["composer"] = null;
            }

            if (!metadataObj.ContainsKey("author"))
            {
                metadataObj["author"] = null;
            }

            if (!metadataObj.ContainsKey("notes"))
            {
                metadataObj["notes"] = null;
            }

            var primaryLanguage = ReadNodeString(metadataObj["primaryLanguage"]) ?? "ro";

            // pageSettings
            if (root["pageSettings"] is JsonObject pageObj)
            {
                if (pageObj.TryGetPropertyValue("marginPt", out var marginNode) && marginNode is not null)
                {
                    var marginVal = marginNode.GetValue<double>();
                    pageObj["topMarginPt"] ??= marginVal;
                    pageObj["bottomMarginPt"] ??= marginVal;
                    pageObj["innerMarginPt"] ??= marginVal;
                    pageObj["outerMarginPt"] ??= marginVal;
                    pageObj.Remove("marginPt");
                }

                pageObj["mirrorMargins"] ??= false;
                pageObj["showPageNumbers"] ??= true;
                if (!pageObj.ContainsKey("headerTemplate"))
                {
                    pageObj["headerTemplate"] = null;
                }

                if (!pageObj.ContainsKey("footerTemplate"))
                {
                    pageObj["footerTemplate"] = null;
                }
            }

            // resolve default lyrics TextStyleId from styles
            var defaultLyricsStyleId = ResolveDefaultLyricsStyleId(root["styles"] as JsonObject);

            // musicSections
            if (root["musicSections"] is JsonArray sectionsArray)
            {
                foreach (var secNode in sectionsArray)
                {
                    if (secNode is not JsonObject secObj)
                    {
                        return Result.Fail<MigratedJsonPayload>(
                            DiagnosticCodes.PackageMigrationFailed,
                            "Legacy v0.9.0 document 'musicSections' contains a non-object entry.");
                    }

                    RenamePropertyIfTargetMissing(secObj, "tempo", "tempoBpm");
                    RenamePropertyIfTargetMissing(secObj, "defaultFontProfile", "defaultFontProfileId");

                    if (secObj["isonPolicy"] is JsonObject isonPolicyObj)
                    {
                        isonPolicyObj["allowImplicitStart"] ??= false;
                    }
                }
            }

            // blocks
            if (root["blocks"] is JsonArray blocksArray)
            {
                foreach (var blockNode in blocksArray)
                {
                    if (blockNode is not JsonObject blockObj)
                    {
                        continue;
                    }

                    if (!string.Equals(ReadNodeString(blockObj["kind"]), "FlowParagraph", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!blockObj.ContainsKey("headingLevel"))
                    {
                        blockObj["headingLevel"] = null;
                    }

                    blockObj["keepWithNext"] ??= false;

                    if (blockObj["inlines"] is not JsonArray inlinesArray)
                    {
                        continue;
                    }

                    foreach (var inlineNode in inlinesArray)
                    {
                        if (inlineNode is not JsonObject inlineObj)
                        {
                            continue;
                        }

                        var kind = ReadNodeString(inlineObj["kind"]);
                        if (string.Equals(kind, "NeumeCluster", StringComparison.Ordinal))
                        {
                            RenamePropertyIfTargetMissing(inlineObj, "baseSign", "baseSignId");
                            RenamePropertyIfTargetMissing(inlineObj, "fontProfileId", "musicFontProfileId");

                            if (inlineObj.TryGetPropertyValue("lyricsText", out var lyricsTextNode))
                            {
                                if (!inlineObj.ContainsKey("lyrics") || inlineObj["lyrics"] is null)
                                {
                                    var text = ReadNodeString(lyricsTextNode);
                                    if (!string.IsNullOrWhiteSpace(text))
                                    {
                                        inlineObj["lyrics"] = new JsonObject
                                        {
                                            ["text"] = text,
                                            ["textStyleId"] = defaultLyricsStyleId,
                                            ["language"] = primaryLanguage,
                                        };
                                    }
                                    else
                                    {
                                        inlineObj["lyrics"] = null;
                                    }
                                }

                                inlineObj.Remove("lyricsText");
                            }

                            inlineObj["components"] ??= new JsonArray();
                            inlineObj["visualOverrides"] ??= CreateZeroVisualOverrides();
                        }
                        else if (string.Equals(kind, "MartyriaNode", StringComparison.Ordinal))
                        {
                            RenamePropertyIfTargetMissing(inlineObj, "fontProfileId", "musicFontProfileId");
                        }
                    }
                }
            }

            // assets
            if (root["assets"] is null)
            {
                root["assets"] = new JsonArray();
            }
            else if (root["assets"] is JsonArray docAssets)
            {
                foreach (var assetNode in docAssets)
                {
                    if (assetNode is not JsonObject assetObj)
                    {
                        return Result.Fail<MigratedJsonPayload>(
                            DiagnosticCodes.PackageMigrationFailed,
                            "Legacy v0.9.0 document 'assets' contains a non-object entry.");
                    }

                    RenamePropertyIfTargetMissing(assetObj, "path", "relativePath");
                    RenamePropertyIfTargetMissing(assetObj, "sizeBytes", "byteLength");
                }
            }
            else
            {
                return Result.Fail<MigratedJsonPayload>(
                    DiagnosticCodes.PackageMigrationFailed,
                    "Legacy v0.9.0 document field 'assets' must be an array.");
            }

            var steps = ImmutableArray.Create(new ProjectMigrationStepRecord(
                "document",
                rawVersion!,
                ContractVersions.BookDocumentSchemaVersion,
                $"Migrated document.json from {rawVersion} to {ContractVersions.BookDocumentSchemaVersion} (expanded margins, music sections, neume clusters, and assets)."));

            return Result.Ok(new MigratedJsonPayload(
                root.ToJsonString(IndentedJsonOptions),
                rawVersion!,
                ContractVersions.BookDocumentSchemaVersion,
                steps));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fail<MigratedJsonPayload>(
                DiagnosticCodes.PackageMigrationFailed,
                $"Failed to migrate legacy document: {ex.Message}");
        }
    }

    private static string ResolveDefaultLyricsStyleId(JsonObject? stylesObj)
    {
        if (stylesObj is null)
        {
            return "text.lyrics";
        }

        if (stylesObj["musicStyles"] is JsonArray musicStyles)
        {
            foreach (var item in musicStyles)
            {
                if (item is JsonObject msObj)
                {
                    var lyricsId = ReadNodeString(msObj["lyricsTextStyleId"]);
                    if (!string.IsNullOrWhiteSpace(lyricsId))
                    {
                        return lyricsId;
                    }
                }
            }
        }

        if (stylesObj["textStyles"] is JsonArray textStyles)
        {
            foreach (var item in textStyles)
            {
                if (item is JsonObject tsObj &&
                    string.Equals(ReadNodeString(tsObj["id"]), "text.lyrics", StringComparison.Ordinal))
                {
                    return "text.lyrics";
                }
            }
        }

        var defaultTextId = ReadNodeString(stylesObj["defaultTextStyleId"]);
        return !string.IsNullOrWhiteSpace(defaultTextId) ? defaultTextId : "text.lyrics";
    }

    private static JsonObject CreateZeroVisualOverrides() => new()
    {
        ["baseOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
        ["lyricsOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
        ["isonOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
        ["extraSpaceBeforeEm"] = 0,
        ["extraSpaceAfterEm"] = 0,
        ["componentOverrides"] = new JsonArray(),
    };

    private static bool RenameOrRequireString(JsonObject obj, string oldKey, string newKey)
    {
        RenamePropertyIfTargetMissing(obj, oldKey, newKey);
        return !string.IsNullOrWhiteSpace(ReadNodeString(obj[newKey]));
    }

    private static void RenamePropertyIfTargetMissing(JsonObject obj, string oldKey, string newKey)
    {
        if (!obj.TryGetPropertyValue(oldKey, out var oldVal))
        {
            return;
        }

        if (!obj.ContainsKey(newKey) || obj[newKey] is null)
        {
            obj.Remove(oldKey);
            obj[newKey] = oldVal?.DeepClone();
        }
        else
        {
            obj.Remove(oldKey);
        }
    }

    private static string? ReadOptionalStringProperty(JsonElement obj, string propertyName)
        => obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static string? ReadNodeString(JsonNode? node)
        => node is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : null;
}
