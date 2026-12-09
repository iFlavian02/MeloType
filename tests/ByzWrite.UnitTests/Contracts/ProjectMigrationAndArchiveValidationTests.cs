using System.Collections.Immutable;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class ProjectMigrationAndArchiveValidationTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static readonly byte[] LegacyPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
    ];

    private static string ReadContractFixture(string fileName)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Contracts", fileName));

    [Theory]
    [InlineData("0.9.0", SchemaVersionClassification.LegacyMigratable)]
    [InlineData("0.8.0", SchemaVersionClassification.LegacyUnsupported)]
    [InlineData("1.0.0", SchemaVersionClassification.Supported)]
    [InlineData("1.0.3", SchemaVersionClassification.Supported)]
    [InlineData("1.1.0", SchemaVersionClassification.Future)]
    [InlineData("2.0.0", SchemaVersionClassification.Future)]
    [InlineData("not-semver", SchemaVersionClassification.Invalid)]
    public void ContractVersions_classifies_legacy_supported_and_future_versions(
        string rawVersion,
        SchemaVersionClassification expected)
    {
        Assert.Equal(expected, ContractVersions.ClassifyPackageVersion(rawVersion));
        Assert.Equal(expected, ContractVersions.ClassifyDocumentVersion(rawVersion));
    }

    [Fact]
    public void ProjectMigrationPipeline_migrates_legacy_v09_manifest_and_document_to_valid_v1()
    {
        var rawManifest = ReadContractFixture("legacy-project-manifest-v0.9.json");
        var rawDoc = ReadContractFixture("legacy-book-document-v0.9.json");

        var migratedManifest = ProjectMigrationPipeline.MigrateManifestJson(rawManifest);
        Assert.True(migratedManifest.IsSuccess, migratedManifest.IsFailure ? migratedManifest.Error.Message : string.Empty);
        Assert.Equal("0.9.0", migratedManifest.Value.SourceVersion);
        Assert.Equal("1.0.0", migratedManifest.Value.TargetVersion);
        Assert.Single(migratedManifest.Value.Steps);

        var parsedManifest = ProjectManifestJsonCodec.Deserialize(migratedManifest.Value.Json);
        Assert.True(parsedManifest.IsSuccess, parsedManifest.IsFailure ? string.Join("; ", parsedManifest.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal("1.0.0", parsedManifest.Value.SchemaVersion);
        Assert.Equal("1.0.0", parsedManifest.Value.DocumentSchemaVersion);
        Assert.Equal(new DocumentId("doc_legacy_09"), parsedManifest.Value.DocumentId);
        Assert.Single(parsedManifest.Value.Assets);
        Assert.Equal("assets/legacy-cross.png", parsedManifest.Value.Assets[0].RelativePath);

        var migratedDoc = ProjectMigrationPipeline.MigrateDocumentJson(rawDoc);
        Assert.True(migratedDoc.IsSuccess, migratedDoc.IsFailure ? migratedDoc.Error.Message : string.Empty);
        Assert.Equal("0.9.0", migratedDoc.Value.SourceVersion);
        Assert.Equal("1.0.0", migratedDoc.Value.TargetVersion);
        Assert.Single(migratedDoc.Value.Steps);

        var parsedDoc = DocumentContractValidator.ParseAndValidate(migratedDoc.Value.Json, Catalog);
        Assert.True(parsedDoc.IsSuccess, parsedDoc.IsFailure ? string.Join("; ", parsedDoc.Error.Select(d => d.Message)) : string.Empty);

        var doc = parsedDoc.Value;
        Assert.Equal("1.0.0", doc.SchemaVersion);
        Assert.Equal(new DocumentId("doc_legacy_09"), doc.DocumentId);
        Assert.Equal(56.69, doc.PageSettings.TopMarginPt);
        Assert.Equal(56.69, doc.PageSettings.BottomMarginPt);
        Assert.Equal(56.69, doc.PageSettings.InnerMarginPt);
        Assert.Equal(56.69, doc.PageSettings.OuterMarginPt);
        Assert.Equal(74.0, doc.MusicSections[0].TempoBpm);

        var para = Assert.IsType<FlowParagraph>(doc.Blocks[0]);
        var cluster = Assert.IsType<NeumeCluster>(para.Inlines[1]);
        Assert.Equal(new SignId("neume.oligon"), cluster.BaseSignId);
        Assert.NotNull(cluster.Lyrics);
        Assert.Equal("Κύ", cluster.Lyrics.Text);
        Assert.Equal("el", cluster.Lyrics.Language);
        Assert.NotNull(cluster.IsonChange);
        Assert.Equal(IsonChangeKind.Set, cluster.IsonChange.Kind);
    }

    [Fact]
    public void PsbookArchiveSerializer_rejects_legacy_v09_by_default_and_migrates_when_explicitly_requested()
    {
        using var legacyStream = BuildLegacyV09ArchiveStream();

        var defaultRead = PsbookArchiveSerializer.Read(legacyStream, Catalog, ProjectLoadOptions.Default);
        Assert.True(defaultRead.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageMigrationRequired, defaultRead.Error.Code);

        legacyStream.Position = 0;
        var migratedRead = PsbookArchiveSerializer.Read(legacyStream, Catalog, ProjectLoadOptions.WithExplicitMigration);
        Assert.True(migratedRead.IsSuccess, migratedRead.IsFailure ? migratedRead.Error.Message : string.Empty);

        var package = migratedRead.Value;
        Assert.True(package.WasMigrated);
        Assert.NotNull(package.Migration);
        Assert.Equal("0.9.0", package.Migration.SourcePackageSchemaVersion);
        Assert.Equal("1.0.0", package.Migration.TargetPackageSchemaVersion);
        Assert.Equal("0.9.0", package.Migration.SourceDocumentSchemaVersion);
        Assert.Equal("1.0.0", package.Migration.TargetDocumentSchemaVersion);
        Assert.Equal(2, package.Migration.AppliedSteps.Length);
        Assert.Single(package.Assets);
        Assert.True(package.Assets[0].Content.AsSpan().SequenceEqual(LegacyPngBytes));

        using var v1Stream = new MemoryStream();
        var v1Write = PsbookArchiveSerializer.Write(v1Stream, package.Document, Catalog, package.Assets);
        Assert.True(v1Write.IsSuccess);

        v1Stream.Position = 0;
        var v1Read = PsbookArchiveSerializer.Read(v1Stream, Catalog, ProjectLoadOptions.Default);
        Assert.True(v1Read.IsSuccess);
        Assert.False(v1Read.Value.WasMigrated);
        Assert.Equal(package.Document, v1Read.Value.Document);
    }

    [Theory]
    [InlineData("2.0.0", "1.0.0")]
    [InlineData("1.1.0", "1.0.0")]
    [InlineData("1.0.0", "2.0.0")]
    [InlineData("1.0.0", "1.2.0")]
    public void PsbookArchiveSerializer_rejects_future_versions_with_distinct_PackageFutureVersion_code(
        string packageVersion,
        string documentVersion)
    {
        var doc = BookDocument.CreateEmpty("Future Test");
        var docJson = JsonNode.Parse(BookDocumentJsonCodec.Serialize(doc))!.AsObject();
        docJson["schemaVersion"] = documentVersion;

        var manifestJson = JsonNode.Parse(ProjectManifestJsonCodec.Serialize(new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            doc.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion)))!.AsObject();
        manifestJson["schemaVersion"] = packageVersion;
        manifestJson["documentSchemaVersion"] = documentVersion;

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", manifestJson.ToJsonString());
            WriteText(zip, "document.json", docJson.ToJsonString());
        }

        ms.Position = 0;
        var result = PsbookArchiveSerializer.Read(ms, Catalog, ProjectLoadOptions.WithExplicitMigration);
        Assert.True(result.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageFutureVersion, result.Error.Code);
        Assert.Contains("newer version", result.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PsbookArchiveSerializer_produces_distinct_diagnostics_for_incomplete_archive_missing_references_and_zip_slip()
    {
        // 1. Incomplete archive: missing document.json
        using var missingDoc = new MemoryStream();
        var validManifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_inc_01"),
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion);
        using (var zip = new ZipArchive(missingDoc, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(validManifest));
        }

        missingDoc.Position = 0;
        var missingDocRes = PsbookArchiveSerializer.Read(missingDoc, Catalog);
        Assert.True(missingDocRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageMissingEntry, missingDocRes.Error.Code);
        Assert.Contains("Incomplete archive", missingDocRes.Error.Message, StringComparison.OrdinalIgnoreCase);

        // 2. Incomplete archive: missing declared asset entry
        var assetId = new AssetId("ast_missing_entry");
        var docWithAsset = BookDocument.CreateEmpty("Asset Test") with
        {
            Assets = [new AssetReference(assetId, AssetKind.Image, "assets/img.png", "image/png", null, 4)],
        };
        var manifestWithAsset = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            docWithAsset.SchemaVersion,
            docWithAsset.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            assets:
            [
                new ManifestAssetEntry(
                    assetId,
                    AssetKind.Image,
                    "assets/img.png",
                    "image/png",
                    ProjectAssetPayload.ComputeSha256Hex([1, 2, 3, 4]),
                    4),
            ]);
        using var missingAssetArchive = new MemoryStream();
        using (var zip = new ZipArchive(missingAssetArchive, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(manifestWithAsset));
            WriteText(zip, "document.json", BookDocumentJsonCodec.Serialize(docWithAsset));
        }

        missingAssetArchive.Position = 0;
        var missingAssetRes = PsbookArchiveSerializer.Read(missingAssetArchive, Catalog);
        Assert.True(missingAssetRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageMissingEntry, missingAssetRes.Error.Code);

        // 3. Missing reference: missing StyleId in document.json
        var baseDoc = BookDocument.CreateEmpty("Missing Ref Test");
        var missingStyleDocJson = JsonNode.Parse(BookDocumentJsonCodec.Serialize(baseDoc))!.AsObject();
        missingStyleDocJson["blocks"]!.AsArray()[0]!["paragraphStyleId"] = "para.nonexistent";
        using var missingStyleArchive = BuildRawArchive(validManifest with { DocumentId = baseDoc.DocumentId }, missingStyleDocJson.ToJsonString());
        var missingStyleRes = PsbookArchiveSerializer.Read(missingStyleArchive, Catalog);
        Assert.True(missingStyleRes.IsFailure);
        Assert.Equal(DiagnosticCodes.RefMissingStyle, missingStyleRes.Error.Code);

        // 4. Missing reference: missing MusicSectionId in document.json
        var missingSecDocJson = JsonNode.Parse(BookDocumentJsonCodec.Serialize(baseDoc))!.AsObject();
        missingSecDocJson["blocks"]!.AsArray()[0]!["inlines"] = new JsonArray
        {
            new JsonObject
            {
                ["kind"] = "NeumeCluster",
                ["id"] = "inl_orphan",
                ["musicSectionId"] = "sec_missing",
                ["baseSignId"] = "neume.oligon",
                ["components"] = new JsonArray(),
                ["lyrics"] = null,
                ["isonChange"] = null,
                ["musicFontProfileId"] = "ez-psaltica",
                ["musicStyleId"] = "music.default",
                ["visualOverrides"] = new JsonObject
                {
                    ["baseOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
                    ["lyricsOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
                    ["isonOffsetEm"] = new JsonObject { ["x"] = 0, ["y"] = 0 },
                    ["extraSpaceBeforeEm"] = 0,
                    ["extraSpaceAfterEm"] = 0,
                    ["componentOverrides"] = new JsonArray(),
                },
            },
        };
        using var missingSecArchive = BuildRawArchive(validManifest with { DocumentId = baseDoc.DocumentId }, missingSecDocJson.ToJsonString());
        var missingSecRes = PsbookArchiveSerializer.Read(missingSecArchive, Catalog);
        Assert.True(missingSecRes.IsFailure);
        Assert.Equal(DiagnosticCodes.RefMissingMusicSection, missingSecRes.Error.Code);

        // 5. Missing reference: InlineImage asset declared in document.Assets but omitted from manifest.Assets/archive
        var imgDoc = BookDocument.CreateEmpty("Missing Image Payload") with
        {
            Assets = [new AssetReference(assetId, AssetKind.Image, "assets/img.png", "image/png", null, 4)],
            Blocks =
            [
                new FlowParagraph(
                    new BlockId("blk_img"),
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines: [new InlineImage(new InlineId("inl_img"), assetId, 16, 16)]),
            ],
        };
        using var missingImgPayloadArchive = BuildRawArchive(
            validManifest with { DocumentId = imgDoc.DocumentId },
            BookDocumentJsonCodec.Serialize(imgDoc));
        var missingImgPayloadRes = PsbookArchiveSerializer.Read(missingImgPayloadArchive, Catalog);
        Assert.True(missingImgPayloadRes.IsFailure);
        Assert.Equal(DiagnosticCodes.RefMissingAsset, missingImgPayloadRes.Error.Code);

        // 6. Zip-slip traversal entry inside archive
        using var zipSlipArchive = new MemoryStream();
        using (var zip = new ZipArchive(zipSlipArchive, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(validManifest with { DocumentId = baseDoc.DocumentId }));
            WriteText(zip, "document.json", BookDocumentJsonCodec.Serialize(baseDoc));
            WriteText(zip, "assets/../../escape.txt", "evil");
        }

        zipSlipArchive.Position = 0;
        var zipSlipRes = PsbookArchiveSerializer.Read(zipSlipArchive, Catalog);
        Assert.True(zipSlipRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageInvalidAssetPath, zipSlipRes.Error.Code);

        Assert.False(ProjectPackagePath.TryResolveSafeTargetPath(
            Path.GetTempPath(),
            "assets/../../escape.txt",
            out _,
            out var pathErr));
        Assert.NotNull(pathErr);
        Assert.Equal(DiagnosticCodes.PackageInvalidAssetPath, pathErr.Code);

        // 7. Distinct messages across failure categories
        var distinctMessages = new HashSet<string>(StringComparer.Ordinal)
        {
            missingDocRes.Error.Message,
            missingAssetRes.Error.Message,
            missingStyleRes.Error.Message,
            missingSecRes.Error.Message,
            missingImgPayloadRes.Error.Message,
            zipSlipRes.Error.Message,
        };
        Assert.Equal(6, distinctMessages.Count);
    }

    [Fact]
    public void PsbookArchiveSerializer_enforces_resource_extraction_limits_and_zip_bomb_protection()
    {
        var doc = BookDocument.CreateEmpty("Limits Test");
        using var validMs = new MemoryStream();
        Assert.True(PsbookArchiveSerializer.Write(validMs, doc, Catalog).IsSuccess);

        // 1. Entry count limit
        validMs.Position = 0;
        var tooManyEntries = PsbookArchiveSerializer.Read(
            validMs,
            Catalog,
            new ProjectLoadOptions(limits: new ProjectArchiveLimits(maxEntryCount: 1)));
        Assert.True(tooManyEntries.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageResourceLimitExceeded, tooManyEntries.Error.Code);

        // 2. Single entry size limit
        validMs.Position = 0;
        var tooLargeDoc = PsbookArchiveSerializer.Read(
            validMs,
            Catalog,
            new ProjectLoadOptions(limits: new ProjectArchiveLimits(maxDocumentBytes: 128)));
        Assert.True(tooLargeDoc.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageResourceLimitExceeded, tooLargeDoc.Error.Code);

        // 3. Total uncompressed size limit
        validMs.Position = 0;
        var tooLargeTotal = PsbookArchiveSerializer.Read(
            validMs,
            Catalog,
            new ProjectLoadOptions(limits: new ProjectArchiveLimits(maxTotalUncompressedBytes: 256)));
        Assert.True(tooLargeTotal.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageResourceLimitExceeded, tooLargeTotal.Error.Code);

        // 4. Compression ratio zip-bomb protection (highly compressible zeros)
        var bombBytes = new byte[256 * 1024];
        var assetId = new AssetId("ast_bomb");
        var bombDoc = doc with
        {
            Assets = [new AssetReference(assetId, AssetKind.Image, "assets/bomb.png", "image/png", null, bombBytes.Length)],
        };
        var bombPayload = ProjectAssetPayload.Create(assetId, "assets/bomb.png", "image/png", bombBytes);
        using var bombMs = new MemoryStream();
        Assert.True(PsbookArchiveSerializer.Write(bombMs, bombDoc, Catalog, [bombPayload]).IsSuccess);

        bombMs.Position = 0;
        var bombResult = PsbookArchiveSerializer.Read(
            bombMs,
            Catalog,
            new ProjectLoadOptions(limits: new ProjectArchiveLimits(maxCompressionRatio: 20.0, compressionRatioMinBytes: 16 * 1024)));
        Assert.True(bombResult.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageResourceLimitExceeded, bombResult.Error.Code);
        Assert.Contains("compression ratio", bombResult.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static MemoryStream BuildLegacyV09ArchiveStream()
    {
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", ReadContractFixture("legacy-project-manifest-v0.9.json"));
            WriteText(zip, "document.json", ReadContractFixture("legacy-book-document-v0.9.json"));
            var assetEntry = zip.CreateEntry("assets/legacy-cross.png");
            using var assetStream = assetEntry.Open();
            assetStream.Write(LegacyPngBytes);
        }

        ms.Position = 0;
        return ms;
    }

    private static MemoryStream BuildRawArchive(ProjectManifest manifest, string documentJson)
    {
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(manifest));
            WriteText(zip, "document.json", documentJson);
        }

        ms.Position = 0;
        return ms;
    }

    private static void WriteText(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
    }
}
