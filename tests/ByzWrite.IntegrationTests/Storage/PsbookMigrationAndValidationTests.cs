using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class PsbookMigrationAndValidationTests
{
    private static readonly byte[] LegacyPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
    ];

    private static string ReadContractFixture(string fileName)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Contracts", fileName));

    [Fact]
    public async Task Legacy_v09_psbook_requires_explicit_migration_and_never_overwrites_original_file()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_3_legacy_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var legacyPath = Path.Combine(tempDir, "legacy-book.psbook");
        var migratedPath = Path.Combine(tempDir, "migrated-book.psbook");

        try
        {
            CreateLegacyV09File(legacyPath);
            var originalLegacyBytes = await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken);

            using var provider = CompositionRoot.BuildServiceProvider();
            var store = provider.GetRequiredService<IProjectStore>();
            var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;

            // Default open rejects legacy v0.9.0 without modifying the file
            var defaultOpen = await ProjectDocumentWorkspace.OpenAsync(
                legacyPath,
                store,
                catalog,
                TestContext.Current.CancellationToken);
            Assert.True(defaultOpen.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageMigrationRequired, defaultOpen.Error.Code);
            Assert.Equal(originalLegacyBytes, await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken));

            // Explicit migration opens in memory with RequiresSaveAs = true
            var migratedOpen = await ProjectDocumentWorkspace.OpenAsync(
                legacyPath,
                store,
                catalog,
                ProjectLoadOptions.WithExplicitMigration,
                TestContext.Current.CancellationToken);
            Assert.True(migratedOpen.IsSuccess, migratedOpen.IsFailure ? migratedOpen.Error.Message : string.Empty);

            using var workspace = migratedOpen.Value;
            Assert.True(workspace.WasMigrated);
            Assert.True(workspace.RequiresSaveAs);
            Assert.True(workspace.IsDirty);
            Assert.Null(workspace.CurrentFilePath);
            Assert.Equal(Path.GetFullPath(legacyPath), workspace.MigratedFromFilePath);

            // Direct Save and SaveAs to the same legacy path are blocked
            var directSave = await workspace.SaveAsync(store, TestContext.Current.CancellationToken);
            Assert.True(directSave.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageMigrationRequiresSaveAs, directSave.Error.Code);

            var samePathSaveAs = await workspace.SaveAsAsync(legacyPath, store, TestContext.Current.CancellationToken);
            Assert.True(samePathSaveAs.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageMigrationRequiresSaveAs, samePathSaveAs.Error.Code);
            Assert.Equal(originalLegacyBytes, await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken));

            // SaveAs to a new path writes valid v1.0.0 package and keeps original legacy file untouched
            var newPathSaveAs = await workspace.SaveAsAsync(migratedPath, store, TestContext.Current.CancellationToken);
            Assert.True(newPathSaveAs.IsSuccess, newPathSaveAs.IsFailure ? newPathSaveAs.Error.Message : string.Empty);
            Assert.False(workspace.RequiresSaveAs);
            Assert.False(workspace.IsDirty);
            Assert.Equal(Path.GetFullPath(migratedPath), workspace.CurrentFilePath);
            Assert.Equal(originalLegacyBytes, await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken));

            var reopenMigrated = await store.LoadPackageAsync(migratedPath, TestContext.Current.CancellationToken);
            Assert.True(reopenMigrated.IsSuccess);
            Assert.False(reopenMigrated.Value.WasMigrated);
            Assert.Equal("1.0.0", reopenMigrated.Value.Manifest.SchemaVersion);
            Assert.Equal("1.0.0", reopenMigrated.Value.Document.SchemaVersion);
            Assert.Single(reopenMigrated.Value.Assets);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Future_version_psbook_is_rejected_on_load_and_never_overwritten_on_save()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_3_future_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var futurePath = Path.Combine(tempDir, "future-book.psbook");

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var store = provider.GetRequiredService<IProjectStore>();
            var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;

            var doc = BookDocument.CreateEmpty("Future Version Book");
            var manifestJson = JsonNode.Parse(ProjectManifestJsonCodec.Serialize(new ProjectManifest(
                ContractVersions.ProjectPackageFormatVersion,
                BookDocument.CurrentSchemaVersion,
                doc.DocumentId,
                ProjectPackagePath.DocumentEntryName,
                catalog.CatalogId,
                catalog.CatalogVersion)))!.AsObject();
            manifestJson["schemaVersion"] = "2.0.0";

            var docJson = JsonNode.Parse(BookDocumentJsonCodec.Serialize(doc))!.AsObject();
            docJson["schemaVersion"] = "2.0.0";

            using (var fs = File.Create(futurePath))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false))
            {
                WriteText(zip, "manifest.json", manifestJson.ToJsonString());
                WriteText(zip, "document.json", docJson.ToJsonString());
            }

            var originalFutureBytes = await File.ReadAllBytesAsync(futurePath, TestContext.Current.CancellationToken);

            var loadRes = await store.LoadPackageAsync(
                futurePath,
                ProjectLoadOptions.WithExplicitMigration,
                TestContext.Current.CancellationToken);
            Assert.True(loadRes.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageFutureVersion, loadRes.Error.Code);

            var overwriteAttempt = await store.SavePackageAsync(
                futurePath,
                BookDocument.CreateEmpty("Should Not Overwrite Future"),
                cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(overwriteAttempt.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageFutureVersion, overwriteAttempt.Error.Code);

            Assert.Equal(originalFutureBytes, await File.ReadAllBytesAsync(futurePath, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static void CreateLegacyV09File(string path)
    {
        using var fs = File.Create(path);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false);
        WriteText(zip, "manifest.json", ReadContractFixture("legacy-project-manifest-v0.9.json"));
        WriteText(zip, "document.json", ReadContractFixture("legacy-book-document-v0.9.json"));
        var entry = zip.CreateEntry("assets/legacy-cross.png");
        using var assetStream = entry.Open();
        assetStream.Write(LegacyPngBytes);
    }

    private static void WriteText(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
    }
}
