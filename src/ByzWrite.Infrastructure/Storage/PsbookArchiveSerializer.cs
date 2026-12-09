using System.Collections.Immutable;
using System.IO.Compression;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Deterministic ZIP archive reader/writer for <c>.psbook</c> packages
/// (<c>manifest.json</c>, <c>document.json</c>, <c>assets/</c>, and optional <c>preview/</c>).
/// </summary>
public static class PsbookArchiveSerializer
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    public static ImmutableArray<FontProfileId> CollectReferencedFontProfileIds(BookDocument document)
        => DocumentFontReferenceCollector.CollectReferencedFontProfileIds(document);

    public static ImmutableArray<ManifestFontProfileRef> BuildFontProfileManifestEntries(
        BookDocument document,
        IFontResolver? fontResolver,
        ProjectManifest? previousManifest = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var referencedIds = CollectReferencedFontProfileIds(document);
        var builder = ImmutableArray.CreateBuilder<ManifestFontProfileRef>(referencedIds.Length);

        foreach (var profileId in referencedIds)
        {
            var resolved = fontResolver?.ResolveNotationProfile(profileId);
            if (resolved is { IsFallback: false, Profile: { } profile })
            {
                var subFonts = profile.SubFonts
                    .Select(sf =>
                    {
                        var actualSha = resolved.TryGetSubFont(sf.SubFontId, out var resolvedSub)
                            ? resolvedSub?.ActualIdentity?.Sha256Hex ?? sf.Sha256
                            : sf.Sha256;
                        return new ManifestFontSubFontInfo(sf.SubFontId, sf.FileName, sf.FamilyName, actualSha);
                    })
                    .ToImmutableArray();

                builder.Add(new ManifestFontProfileRef(
                    profileId,
                    profile.ProfileVersion,
                    profile.DisplayName,
                    embedded: false,
                    subFonts));
                continue;
            }

            var preserved = previousManifest?.FontProfiles.FirstOrDefault(p => p.ProfileId == profileId);
            if (preserved is not null)
            {
                builder.Add(preserved with { Embedded = false });
            }
            else
            {
                builder.Add(new ManifestFontProfileRef(
                    profileId,
                    "unknown",
                    displayName: null,
                    embedded: false,
                    ImmutableArray<ManifestFontSubFontInfo>.Empty));
            }
        }

        return builder.ToImmutable();
    }

    public static ImmutableArray<ManifestTextFontRef> BuildTextFontManifestEntries(
        BookDocument document,
        IFontResolver? fontResolver,
        ProjectManifest? previousManifest = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var specs = DocumentFontReferenceCollector.CollectReferencedTextFonts(document);
        var builder = ImmutableArray.CreateBuilder<ManifestTextFontRef>(specs.Length);

        foreach (var spec in specs)
        {
            var resolved = fontResolver?.ResolveTextFont(spec.FontFamily, 12.0, spec.IsBold, spec.IsItalic);
            if (resolved is { IsSuccess: true, Value: { IsFallback: false } resolvedText })
            {
                builder.Add(new ManifestTextFontRef(
                    spec.FontFamily,
                    spec.IsBold,
                    spec.IsItalic,
                    resolvedText.Identity.VersionString,
                    resolvedText.Identity.Sha256Hex,
                    embedded: false));
                continue;
            }

            var preserved = previousManifest?.TextFonts.FirstOrDefault(tf =>
                string.Equals(tf.FontFamily, spec.FontFamily, StringComparison.OrdinalIgnoreCase) &&
                tf.IsBold == spec.IsBold &&
                tf.IsItalic == spec.IsItalic);

            if (preserved is not null)
            {
                builder.Add(preserved with { Embedded = false });
            }
            else
            {
                builder.Add(new ManifestTextFontRef(
                    spec.FontFamily,
                    spec.IsBold,
                    spec.IsItalic,
                    fontVersion: null,
                    sha256: null,
                    embedded: false));
            }
        }

        return builder.ToImmutable();
    }

    public static Result<ProjectManifest, Diagnostic> Write(
        Stream destination,
        BookDocument document,
        NotationCatalog catalog,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ImmutableArray<byte> previewPng = default,
        IFontResolver? fontResolver = null,
        DateTimeOffset? savedUtc = null,
        string? applicationVersion = null,
        bool allowFontEmbedding = false,
        ProjectManifest? previousManifest = null)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(catalog);

        var validationDiagnostics = DocumentValidator.Validate(document, catalog);
        foreach (var diagnostic in validationDiagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                return Result.Fail<ProjectManifest>(diagnostic);
            }
        }

        var docAssetsById = document.Assets.ToDictionary(static a => a.Id);
        var normalizedAssets = assets.IsDefault ? ImmutableArray<ProjectAssetPayload>.Empty : assets;
        var seenAssetIds = new HashSet<AssetId>();
        var seenPaths = new HashSet<string>(StringComparer.Ordinal);

        var payloadEntries = new List<(ManifestAssetEntry ManifestEntry, ProjectAssetPayload Payload)>(normalizedAssets.Length);

        foreach (var payload in normalizedAssets)
        {
            if (!docAssetsById.TryGetValue(payload.AssetId, out var docAsset))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.RefMissingAsset,
                    $"Asset payload '{payload.AssetId.Value}' is not declared in BookDocument.Assets.",
                    payload.AssetId.Value);
            }

            if (!seenAssetIds.Add(payload.AssetId))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageDuplicateEntry,
                    $"Duplicate asset payload for AssetId '{payload.AssetId.Value}'.",
                    payload.AssetId.Value);
            }

            if (!ProjectPackagePath.TryNormalizeAssetPath(payload.RelativePath, out var normalizedPath, out var pathError))
            {
                return Result.Fail<ProjectManifest>(pathError!);
            }

            if (!string.Equals(normalizedPath, docAsset.RelativePath.Trim(), StringComparison.Ordinal))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageInvalidAssetPath,
                    $"Asset payload path '{normalizedPath}' does not match document AssetReference path '{docAsset.RelativePath}'.",
                    payload.AssetId.Value);
            }

            if (!seenPaths.Add(normalizedPath))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageDuplicateEntry,
                    $"Duplicate archive asset path '{normalizedPath}'.",
                    normalizedPath);
            }

            if (docAsset.Kind == AssetKind.Font && !allowFontEmbedding)
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageFontEmbeddingDisallowed,
                    $"Font asset '{docAsset.Id.Value}' cannot be embedded because font licensing does not allow document embedding.",
                    docAsset.Id.Value);
            }

            var computedSha256 = ProjectAssetPayload.ComputeSha256Hex(payload.Content.AsSpan());
            if (!string.Equals(computedSha256, payload.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageAssetIntegrityMismatch,
                    $"Asset payload '{payload.AssetId.Value}' SHA-256 does not match its content.",
                    payload.AssetId.Value);
            }

            if (docAsset.Sha256 is not null &&
                !string.Equals(docAsset.Sha256, computedSha256, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageAssetIntegrityMismatch,
                    $"Asset '{docAsset.Id.Value}' SHA-256 '{computedSha256}' does not match document AssetReference '{docAsset.Sha256}'.",
                    docAsset.Id.Value);
            }

            if (docAsset.ByteLength is { } expectedLen && expectedLen != payload.Content.Length)
            {
                return Result.Fail<ProjectManifest>(
                    DiagnosticCodes.PackageAssetIntegrityMismatch,
                    $"Asset '{docAsset.Id.Value}' byte length {payload.Content.Length} does not match document AssetReference {expectedLen}.",
                    docAsset.Id.Value);
            }

            var manifestAsset = new ManifestAssetEntry(
                docAsset.Id,
                docAsset.Kind,
                normalizedPath,
                docAsset.MediaType,
                computedSha256,
                payload.Content.Length,
                docAsset.DisplayName);

            payloadEntries.Add((manifestAsset, payload));
        }

        payloadEntries.Sort(static (a, b) => string.CompareOrdinal(a.ManifestEntry.RelativePath, b.ManifestEntry.RelativePath));

        var manifestAssets = payloadEntries.Select(static p => p.ManifestEntry).ToImmutableArray();
        var fontProfiles = BuildFontProfileManifestEntries(document, fontResolver, previousManifest);
        var textFonts = BuildTextFontManifestEntries(document, fontResolver, previousManifest);
        var hasPreview = !previewPng.IsDefaultOrEmpty;

        var manifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            document.SchemaVersion,
            document.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            catalog.CatalogId,
            catalog.CatalogVersion,
            fontProfiles,
            manifestAssets,
            hasPreview ? ProjectPackagePath.DefaultPreviewEntryName : null,
            applicationVersion,
            savedUtc,
            textFonts);

        var manifestJson = ProjectManifestJsonCodec.Serialize(manifest);
        var documentJson = BookDocumentJsonCodec.Serialize(document);

        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true, Utf8NoBom);

        WriteUtf8Entry(archive, ProjectPackagePath.ManifestEntryName, manifestJson);
        WriteUtf8Entry(archive, ProjectPackagePath.DocumentEntryName, documentJson);

        foreach (var (manifestEntry, payload) in payloadEntries)
        {
            WriteBinaryEntry(archive, manifestEntry.RelativePath, payload.Content.AsSpan());
        }

        if (hasPreview)
        {
            WriteBinaryEntry(archive, ProjectPackagePath.DefaultPreviewEntryName, previewPng.AsSpan());
        }

        return Result.Ok(manifest);
    }

    public static Result<ProjectPackage, Diagnostic> Read(
        Stream source,
        NotationCatalog catalog,
        ProjectLoadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(catalog);

        var effectiveOptions = options ?? ProjectLoadOptions.Default;
        var limits = effectiveOptions.Limits;

        try
        {
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);

            if (archive.Entries.Count > limits.MaxEntryCount)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageResourceLimitExceeded,
                    $"Archive contains {archive.Entries.Count} entries, exceeding the maximum allowed {limits.MaxEntryCount}.");
            }

            var entriesByPath = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            var seenCaseInsensitivePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
            {
                if (!ProjectPackagePath.TryNormalizeEntryPath(entry.FullName, out var normalizedPath, out var pathError))
                {
                    return Result.Fail<ProjectPackage>(pathError!);
                }

                if (!entriesByPath.TryAdd(normalizedPath, entry) ||
                    !seenCaseInsensitivePaths.Add(normalizedPath))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageDuplicateEntry,
                        $"Duplicate archive entry '{normalizedPath}'.",
                        normalizedPath);
                }
            }

            if (!entriesByPath.TryGetValue(ProjectPackagePath.ManifestEntryName, out var manifestEntry))
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageMissingEntry,
                    $"Incomplete archive: missing required entry '{ProjectPackagePath.ManifestEntryName}'.",
                    ProjectPackagePath.ManifestEntryName);
            }

            long totalExtractedBytes = 0;

            var manifestReadResult = ReadBoundedUtf8Entry(
                manifestEntry,
                limits.MaxManifestBytes,
                limits,
                ref totalExtractedBytes);
            if (manifestReadResult.IsFailure)
            {
                return Result.Fail<ProjectPackage>(manifestReadResult.Error);
            }

            var rawManifestJson = manifestReadResult.Value;
            var manifestVersionInspect = ProjectMigrationPipeline.InspectManifestVersions(rawManifestJson);
            if (manifestVersionInspect.IsFailure)
            {
                return Result.Fail<ProjectPackage>(manifestVersionInspect.Error);
            }

            var (rawPkgVer, rawManifestDocVer) = manifestVersionInspect.Value;
            var pkgClass = ContractVersions.ClassifyPackageVersion(rawPkgVer);
            var manifestDocClass = ContractVersions.ClassifyDocumentVersion(rawManifestDocVer);

            if (pkgClass == SchemaVersionClassification.Future)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageFutureVersion,
                    $"Package schemaVersion '{rawPkgVer}' is from a newer version of ByzWrite and cannot be opened.",
                    ProjectPackagePath.ManifestEntryName);
            }

            if (manifestDocClass == SchemaVersionClassification.Future)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageFutureVersion,
                    $"Manifest documentSchemaVersion '{rawManifestDocVer}' is from a newer version of ByzWrite and cannot be opened.",
                    ProjectPackagePath.ManifestEntryName);
            }

            if (pkgClass == SchemaVersionClassification.LegacyUnsupported ||
                manifestDocClass == SchemaVersionClassification.LegacyUnsupported)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageUnsupportedVersion,
                    $"Legacy package version ('{rawPkgVer}', document '{rawManifestDocVer}') is unsupported and cannot be migrated.",
                    ProjectPackagePath.ManifestEntryName);
            }

            var appliedSteps = ImmutableArray.CreateBuilder<ProjectMigrationStepRecord>();
            var effectiveManifestJson = rawManifestJson;
            var sourcePackageVersion = rawPkgVer ?? ContractVersions.ProjectPackageFormatVersion;
            var sourceDocumentVersion = rawManifestDocVer ?? ContractVersions.BookDocumentSchemaVersion;

            if (pkgClass == SchemaVersionClassification.LegacyMigratable ||
                manifestDocClass == SchemaVersionClassification.LegacyMigratable)
            {
                if (!effectiveOptions.AllowMigration)
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageMigrationRequired,
                        $"Package uses legacy schema version ('{rawPkgVer}', document '{rawManifestDocVer}') and requires explicit migration before opening.",
                        ProjectPackagePath.ManifestEntryName);
                }

                var migratedManifestResult = ProjectMigrationPipeline.MigrateManifestJson(rawManifestJson);
                if (migratedManifestResult.IsFailure)
                {
                    return Result.Fail<ProjectPackage>(migratedManifestResult.Error);
                }

                effectiveManifestJson = migratedManifestResult.Value.Json;
                appliedSteps.AddRange(migratedManifestResult.Value.Steps);
            }

            var manifestResult = ProjectManifestJsonCodec.Deserialize(effectiveManifestJson);
            if (manifestResult.IsFailure)
            {
                return Result.Fail<ProjectPackage>(manifestResult.Error[0]);
            }

            var manifest = manifestResult.Value;

            if (!entriesByPath.TryGetValue(manifest.DocumentEntryPath, out var documentEntry))
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageMissingEntry,
                    $"Incomplete archive: missing required document entry '{manifest.DocumentEntryPath}'.",
                    manifest.DocumentEntryPath);
            }

            var docReadResult = ReadBoundedUtf8Entry(
                documentEntry,
                limits.MaxDocumentBytes,
                limits,
                ref totalExtractedBytes);
            if (docReadResult.IsFailure)
            {
                return Result.Fail<ProjectPackage>(docReadResult.Error);
            }

            var rawDocumentJson = docReadResult.Value;
            var docVersionInspect = ProjectMigrationPipeline.InspectDocumentVersion(rawDocumentJson);
            if (docVersionInspect.IsFailure)
            {
                return Result.Fail<ProjectPackage>(docVersionInspect.Error);
            }

            var rawDocVer = docVersionInspect.Value;
            var docClass = ContractVersions.ClassifyDocumentVersion(rawDocVer);
            if (docClass == SchemaVersionClassification.Future)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageFutureVersion,
                    $"Document schemaVersion '{rawDocVer}' is from a newer version of ByzWrite and cannot be opened.",
                    manifest.DocumentEntryPath);
            }

            if (docClass == SchemaVersionClassification.LegacyUnsupported)
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageUnsupportedVersion,
                    $"Legacy document schemaVersion '{rawDocVer}' is unsupported and cannot be migrated.",
                    manifest.DocumentEntryPath);
            }

            var effectiveDocumentJson = rawDocumentJson;
            if (docClass == SchemaVersionClassification.LegacyMigratable)
            {
                if (!effectiveOptions.AllowMigration)
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageMigrationRequired,
                        $"Document uses legacy schema version '{rawDocVer}' and requires explicit migration before opening.",
                        manifest.DocumentEntryPath);
                }

                sourceDocumentVersion = rawDocVer!;
                var migratedDocResult = ProjectMigrationPipeline.MigrateDocumentJson(rawDocumentJson);
                if (migratedDocResult.IsFailure)
                {
                    return Result.Fail<ProjectPackage>(migratedDocResult.Error);
                }

                effectiveDocumentJson = migratedDocResult.Value.Json;
                appliedSteps.AddRange(migratedDocResult.Value.Steps);
            }

            var documentResult = DocumentContractValidator.ParseAndValidate(effectiveDocumentJson, catalog);
            if (documentResult.IsFailure)
            {
                return Result.Fail<ProjectPackage>(documentResult.Error[0]);
            }

            var document = documentResult.Value;

            if (manifest.DocumentId != document.DocumentId ||
                !string.Equals(manifest.DocumentSchemaVersion, document.SchemaVersion, StringComparison.Ordinal))
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageDocumentIdMismatch,
                    $"Manifest document identity ('{manifest.DocumentId.Value}', v{manifest.DocumentSchemaVersion}) does not match document ('{document.DocumentId.Value}', v{document.SchemaVersion}).",
                    document.DocumentId.Value);
            }

            var docAssetsById = document.Assets.ToDictionary(static a => a.Id);
            var loadedAssets = ImmutableArray.CreateBuilder<ProjectAssetPayload>(manifest.Assets.Length);
            var seenAssetIds = new HashSet<AssetId>();

            foreach (var manifestAsset in manifest.Assets)
            {
                if (!seenAssetIds.Add(manifestAsset.AssetId))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageDuplicateEntry,
                        $"Manifest contains duplicate asset '{manifestAsset.AssetId.Value}'.",
                        manifestAsset.AssetId.Value);
                }

                if (!ProjectPackagePath.TryNormalizeAssetPath(manifestAsset.RelativePath, out var normalizedPath, out var assetPathErr))
                {
                    return Result.Fail<ProjectPackage>(assetPathErr!);
                }

                if (!docAssetsById.TryGetValue(manifestAsset.AssetId, out var docAsset))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.RefMissingAsset,
                        $"Missing reference: manifest asset '{manifestAsset.AssetId.Value}' does not exist in document.json.",
                        manifestAsset.AssetId.Value);
                }

                if (!string.Equals(normalizedPath, docAsset.RelativePath.Trim(), StringComparison.Ordinal))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageInvalidAssetPath,
                        $"Manifest asset path '{normalizedPath}' does not match document AssetReference path '{docAsset.RelativePath}'.",
                        manifestAsset.AssetId.Value);
                }

                if (!entriesByPath.TryGetValue(normalizedPath, out var assetEntry))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageMissingEntry,
                        $"Incomplete archive: missing declared asset entry '{normalizedPath}'.",
                        normalizedPath);
                }

                var assetBytesResult = ReadBoundedBinaryEntry(
                    assetEntry,
                    limits.MaxSingleAssetBytes,
                    limits,
                    ref totalExtractedBytes);
                if (assetBytesResult.IsFailure)
                {
                    return Result.Fail<ProjectPackage>(assetBytesResult.Error);
                }

                var bytes = assetBytesResult.Value;
                if (bytes.Length != manifestAsset.ByteLength)
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageAssetIntegrityMismatch,
                        $"Asset '{manifestAsset.AssetId.Value}' byte length {bytes.Length} does not match manifest {manifestAsset.ByteLength}.",
                        manifestAsset.AssetId.Value);
                }

                var computedSha256 = ProjectAssetPayload.ComputeSha256Hex(bytes.AsSpan());
                if (!string.Equals(computedSha256, manifestAsset.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageAssetIntegrityMismatch,
                        $"Asset '{manifestAsset.AssetId.Value}' SHA-256 '{computedSha256}' does not match manifest '{manifestAsset.Sha256}'.",
                        manifestAsset.AssetId.Value);
                }

                if (docAsset.ByteLength is { } docLen && docLen != bytes.Length)
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageAssetIntegrityMismatch,
                        $"Asset '{manifestAsset.AssetId.Value}' byte length {bytes.Length} does not match document AssetReference {docLen}.",
                        manifestAsset.AssetId.Value);
                }

                if (docAsset.Sha256 is not null &&
                    !string.Equals(docAsset.Sha256, computedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageAssetIntegrityMismatch,
                        $"Asset '{manifestAsset.AssetId.Value}' SHA-256 '{computedSha256}' does not match document AssetReference '{docAsset.Sha256}'.",
                        manifestAsset.AssetId.Value);
                }

                loadedAssets.Add(new ProjectAssetPayload(
                    manifestAsset.AssetId,
                    normalizedPath,
                    manifestAsset.MediaType,
                    bytes,
                    computedSha256));
            }

            var missingBlockAsset = FindMissingReferencedAsset(document, docAssetsById, seenAssetIds);
            if (missingBlockAsset is not null)
            {
                return Result.Fail<ProjectPackage>(missingBlockAsset);
            }

            var previewPng = ImmutableArray<byte>.Empty;
            if (manifest.PreviewEntryPath is not null)
            {
                if (!ProjectPackagePath.TryNormalizePreviewPath(manifest.PreviewEntryPath, out var normalizedPreviewPath, out var previewPathErr))
                {
                    return Result.Fail<ProjectPackage>(previewPathErr!);
                }

                if (!entriesByPath.TryGetValue(normalizedPreviewPath, out var previewEntry))
                {
                    return Result.Fail<ProjectPackage>(
                        DiagnosticCodes.PackageMissingEntry,
                        $"Incomplete archive: missing declared preview entry '{normalizedPreviewPath}'.",
                        normalizedPreviewPath);
                }

                var previewBytesResult = ReadBoundedBinaryEntry(
                    previewEntry,
                    limits.MaxPreviewBytes,
                    limits,
                    ref totalExtractedBytes);
                if (previewBytesResult.IsFailure)
                {
                    return Result.Fail<ProjectPackage>(previewBytesResult.Error);
                }

                previewPng = previewBytesResult.Value;
            }

            var migrationReport = appliedSteps.Count > 0
                ? new ProjectMigrationReport(
                    sourcePackageVersion,
                    manifest.SchemaVersion,
                    sourceDocumentVersion,
                    document.SchemaVersion,
                    appliedSteps.ToImmutable())
                : null;

            return Result.Ok(new ProjectPackage(
                manifest,
                document,
                loadedAssets.ToImmutable(),
                previewPng,
                migrationReport));
        }
        catch (InvalidDataException ex)
        {
            return Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageInvalidArchive,
                $"Invalid .psbook archive: {ex.Message}");
        }
    }

    internal static bool TryDetectFutureVersion(
        Stream source,
        ProjectArchiveLimits? limits,
        out string? detectedVersion)
    {
        detectedVersion = null;
        var effectiveLimits = limits ?? ProjectArchiveLimits.Default;

        try
        {
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count > effectiveLimits.MaxEntryCount)
            {
                return false;
            }

            ZipArchiveEntry? manifestEntry = null;
            foreach (var entry in archive.Entries)
            {
                if (ProjectPackagePath.TryNormalizeEntryPath(entry.FullName, out var normalized, out _) &&
                    string.Equals(normalized, ProjectPackagePath.ManifestEntryName, StringComparison.Ordinal))
                {
                    manifestEntry = entry;
                    break;
                }
            }

            if (manifestEntry is null)
            {
                return false;
            }

            long totalBytes = 0;
            var manifestRead = ReadBoundedUtf8Entry(
                manifestEntry,
                effectiveLimits.MaxManifestBytes,
                effectiveLimits,
                ref totalBytes);
            if (manifestRead.IsFailure)
            {
                return false;
            }

            var inspect = ProjectMigrationPipeline.InspectManifestVersions(manifestRead.Value);
            if (inspect.IsFailure)
            {
                return false;
            }

            var (rawPkgVer, rawDocVer) = inspect.Value;
            if (ContractVersions.ClassifyPackageVersion(rawPkgVer) == SchemaVersionClassification.Future)
            {
                detectedVersion = rawPkgVer;
                return true;
            }

            if (ContractVersions.ClassifyDocumentVersion(rawDocVer) == SchemaVersionClassification.Future)
            {
                detectedVersion = rawDocVer;
                return true;
            }

            return false;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    internal static bool TryPeekManifestSavedUtc(
        Stream source,
        ProjectArchiveLimits? limits,
        out DateTimeOffset? savedUtc)
    {
        savedUtc = null;
        var effectiveLimits = limits ?? ProjectArchiveLimits.Default;

        try
        {
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count > effectiveLimits.MaxEntryCount)
            {
                return false;
            }

            ZipArchiveEntry? manifestEntry = null;
            foreach (var entry in archive.Entries)
            {
                if (ProjectPackagePath.TryNormalizeEntryPath(entry.FullName, out var normalized, out _) &&
                    string.Equals(normalized, ProjectPackagePath.ManifestEntryName, StringComparison.Ordinal))
                {
                    manifestEntry = entry;
                    break;
                }
            }

            if (manifestEntry is null)
            {
                return false;
            }

            long totalBytes = 0;
            var manifestRead = ReadBoundedUtf8Entry(
                manifestEntry,
                effectiveLimits.MaxManifestBytes,
                effectiveLimits,
                ref totalBytes);
            if (manifestRead.IsFailure)
            {
                return false;
            }

            var manifestResult = ProjectManifestJsonCodec.Deserialize(manifestRead.Value);
            if (manifestResult.IsSuccess)
            {
                savedUtc = manifestResult.Value.SavedUtc;
                return savedUtc.HasValue;
            }

            return false;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static Diagnostic? FindMissingReferencedAsset(
        BookDocument document,
        Dictionary<AssetId, AssetReference> docAssetsById,
        HashSet<AssetId> loadedAssetIds)
    {
        foreach (var block in document.Blocks)
        {
            switch (block)
            {
                case DecorationBlock decoration:
                    if (!loadedAssetIds.Contains(decoration.AssetId) &&
                        (!docAssetsById.TryGetValue(decoration.AssetId, out var decRef) || decRef.Kind != AssetKind.Font))
                    {
                        return Diagnostic.Error(
                            DiagnosticCodes.RefMissingAsset,
                            $"Missing reference: DecorationBlock '{decoration.Id.Value}' references asset '{decoration.AssetId.Value}' which is missing from the archive.",
                            decoration.AssetId.Value);
                    }

                    break;

                case FlowParagraph paragraph:
                    foreach (var inline in paragraph.Inlines)
                    {
                        if (inline is InlineImage img &&
                            !loadedAssetIds.Contains(img.AssetId) &&
                            (!docAssetsById.TryGetValue(img.AssetId, out var imgRef) || imgRef.Kind != AssetKind.Font))
                        {
                            return Diagnostic.Error(
                                DiagnosticCodes.RefMissingAsset,
                                $"Missing reference: InlineImage '{img.Id.Value}' references asset '{img.AssetId.Value}' which is missing from the archive.",
                                img.AssetId.Value);
                        }
                    }

                    break;
            }
        }

        return null;
    }

    private static void WriteUtf8Entry(ZipArchive archive, string entryPath, string content)
    {
        var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        using var writer = new StreamWriter(entryStream, Utf8NoBom, leaveOpen: false);
        writer.Write(content);
    }

    private static void WriteBinaryEntry(ZipArchive archive, string entryPath, ReadOnlySpan<byte> bytes)
    {
        var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        entryStream.Write(bytes);
    }

    private static Result<string, Diagnostic> ReadBoundedUtf8Entry(
        ZipArchiveEntry entry,
        long maxEntryBytes,
        ProjectArchiveLimits limits,
        ref long totalExtractedBytes)
    {
        var bytesResult = ReadBoundedBinaryEntry(entry, maxEntryBytes, limits, ref totalExtractedBytes);
        if (bytesResult.IsFailure)
        {
            return Result.Fail<string>(bytesResult.Error);
        }

        var span = bytesResult.Value.AsSpan();
        if (span.Length >= 3 && span[0] == 0xEF && span[1] == 0xBB && span[2] == 0xBF)
        {
            span = span[3..];
        }

        return Result.Ok(Encoding.UTF8.GetString(span));
    }

    private static Result<ImmutableArray<byte>, Diagnostic> ReadBoundedBinaryEntry(
        ZipArchiveEntry entry,
        long maxEntryBytes,
        ProjectArchiveLimits limits,
        ref long totalExtractedBytes)
    {
        if (entry.Length < 0)
        {
            return Result.Fail<ImmutableArray<byte>>(
                DiagnosticCodes.PackageInvalidArchive,
                $"Archive entry '{entry.FullName}' has an invalid negative length.",
                entry.FullName);
        }

        if (entry.Length > maxEntryBytes)
        {
            return Result.Fail<ImmutableArray<byte>>(
                DiagnosticCodes.PackageResourceLimitExceeded,
                $"Archive entry '{entry.FullName}' declared size {entry.Length} bytes exceeds limit {maxEntryBytes} bytes.",
                entry.FullName);
        }

        if (totalExtractedBytes + entry.Length > limits.MaxTotalUncompressedBytes)
        {
            return Result.Fail<ImmutableArray<byte>>(
                DiagnosticCodes.PackageResourceLimitExceeded,
                $"Archive total uncompressed size exceeds limit {limits.MaxTotalUncompressedBytes} bytes at '{entry.FullName}'.",
                entry.FullName);
        }

        using var entryStream = entry.Open();
        using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        long entryBytesRead = 0;

        int read;
        while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
        {
            entryBytesRead += read;
            if (entryBytesRead > maxEntryBytes)
            {
                return Result.Fail<ImmutableArray<byte>>(
                    DiagnosticCodes.PackageResourceLimitExceeded,
                    $"Archive entry '{entry.FullName}' decompressed size exceeds limit {maxEntryBytes} bytes.",
                    entry.FullName);
            }

            totalExtractedBytes += read;
            if (totalExtractedBytes > limits.MaxTotalUncompressedBytes)
            {
                return Result.Fail<ImmutableArray<byte>>(
                    DiagnosticCodes.PackageResourceLimitExceeded,
                    $"Archive total uncompressed size exceeds limit {limits.MaxTotalUncompressedBytes} bytes at '{entry.FullName}'.",
                    entry.FullName);
            }

            if (entryBytesRead > limits.CompressionRatioMinBytes)
            {
                if (entry.CompressedLength <= 0 ||
                    entryBytesRead / (double)entry.CompressedLength > limits.MaxCompressionRatio)
                {
                    return Result.Fail<ImmutableArray<byte>>(
                        DiagnosticCodes.PackageResourceLimitExceeded,
                        $"Archive entry '{entry.FullName}' exceeds maximum compression ratio {limits.MaxCompressionRatio:0.##}x (possible zip-bomb).",
                        entry.FullName);
                }
            }

            ms.Write(buffer, 0, read);
        }

        return Result.Ok(ImmutableArray.Create(ms.GetBuffer().AsSpan(0, (int)ms.Length)));
    }
}
