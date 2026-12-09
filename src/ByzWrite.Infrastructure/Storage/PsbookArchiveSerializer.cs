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
    {
        ArgumentNullException.ThrowIfNull(document);

        var ids = new HashSet<FontProfileId>();

        foreach (var musicStyle in document.Styles.MusicStyles)
        {
            ids.Add(musicStyle.FontProfileId);
        }

        foreach (var section in document.MusicSections)
        {
            if (section.DefaultFontProfileId is { } sectionFontId)
            {
                ids.Add(sectionFontId);
            }
        }

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case NeumeCluster cluster:
                        ids.Add(cluster.MusicFontProfileId);
                        break;
                    case MartyriaNode martyria:
                        ids.Add(martyria.MusicFontProfileId);
                        break;
                }
            }
        }

        return [.. ids.OrderBy(static id => id.Value, StringComparer.Ordinal)];
    }

    public static ImmutableArray<ManifestFontProfileRef> BuildFontProfileManifestEntries(
        BookDocument document,
        IFontResolver? fontResolver)
    {
        ArgumentNullException.ThrowIfNull(document);

        var referencedIds = CollectReferencedFontProfileIds(document);
        var builder = ImmutableArray.CreateBuilder<ManifestFontProfileRef>(referencedIds.Length);

        foreach (var profileId in referencedIds)
        {
            var resolved = fontResolver?.ResolveNotationProfile(profileId);
            if (resolved?.Profile is { } profile)
            {
                var subFonts = profile.SubFonts
                    .Select(static sf => new ManifestFontSubFontInfo(sf.SubFontId, sf.FileName, sf.FamilyName, sf.Sha256))
                    .ToImmutableArray();

                builder.Add(new ManifestFontProfileRef(
                    profileId,
                    profile.ProfileVersion,
                    profile.DisplayName,
                    embedded: false,
                    subFonts));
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

    public static Result<ProjectManifest, Diagnostic> Write(
        Stream destination,
        BookDocument document,
        NotationCatalog catalog,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ImmutableArray<byte> previewPng = default,
        IFontResolver? fontResolver = null,
        DateTimeOffset? savedUtc = null,
        string? applicationVersion = null,
        bool allowFontEmbedding = false)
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
        var fontProfiles = BuildFontProfileManifestEntries(document, fontResolver);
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
            savedUtc);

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

    public static Result<ProjectPackage, Diagnostic> Read(Stream source, NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(catalog);

        try
        {
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);

            var entriesByPath = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                if (!ProjectPackagePath.TryNormalizeEntryPath(entry.FullName, out var normalizedPath, out var pathError))
                {
                    return Result.Fail<ProjectPackage>(pathError!);
                }

                if (!entriesByPath.TryAdd(normalizedPath, entry))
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
                    $"Archive is missing required entry '{ProjectPackagePath.ManifestEntryName}'.",
                    ProjectPackagePath.ManifestEntryName);
            }

            var manifestJson = ReadUtf8Entry(manifestEntry);
            var manifestResult = ProjectManifestJsonCodec.Deserialize(manifestJson);
            if (manifestResult.IsFailure)
            {
                return Result.Fail<ProjectPackage>(manifestResult.Error[0]);
            }

            var manifest = manifestResult.Value;

            if (!entriesByPath.TryGetValue(manifest.DocumentEntryPath, out var documentEntry))
            {
                return Result.Fail<ProjectPackage>(
                    DiagnosticCodes.PackageMissingEntry,
                    $"Archive is missing required document entry '{manifest.DocumentEntryPath}'.",
                    manifest.DocumentEntryPath);
            }

            var documentJson = ReadUtf8Entry(documentEntry);
            var documentResult = DocumentContractValidator.ParseAndValidate(documentJson, catalog);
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
                        $"Manifest asset '{manifestAsset.AssetId.Value}' does not exist in document.json.",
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
                        $"Archive is missing declared asset entry '{normalizedPath}'.",
                        normalizedPath);
                }

                var bytes = ReadBinaryEntry(assetEntry);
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
                        $"Archive is missing declared preview entry '{normalizedPreviewPath}'.",
                        normalizedPreviewPath);
                }

                previewPng = ReadBinaryEntry(previewEntry);
            }

            return Result.Ok(new ProjectPackage(manifest, document, loadedAssets.ToImmutable(), previewPng));
        }
        catch (InvalidDataException ex)
        {
            return Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageInvalidArchive,
                $"Invalid .psbook archive: {ex.Message}");
        }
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

    private static string ReadUtf8Entry(ZipArchiveEntry entry)
    {
        using var entryStream = entry.Open();
        using var reader = new StreamReader(entryStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static ImmutableArray<byte> ReadBinaryEntry(ZipArchiveEntry entry)
    {
        using var entryStream = entry.Open();
        using var ms = new MemoryStream();
        entryStream.CopyTo(ms);
        return ImmutableArray.Create(ms.GetBuffer().AsSpan(0, (int)ms.Length));
    }
}
