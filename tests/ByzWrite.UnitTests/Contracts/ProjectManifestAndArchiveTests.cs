using System.Collections.Immutable;
using System.IO.Compression;
using System.Text;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class ProjectManifestAndArchiveTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void ProjectManifestJsonCodec_round_trips_deterministically_with_and_without_optional_fields()
    {
        var manifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_manifest_01"),
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            [
                new ManifestFontProfileRef(
                    FontProfileId.DefaultEzPsaltica,
                    "1.0.0",
                    "EZ Psaltica Family",
                    embedded: false,
                    [
                        new ManifestFontSubFontInfo("ez_psaltica", "EZ Psaltica.TTF", "EZ Psaltica", "821de861cb70f34ff0507702a69f6aba93f2dad621ab5770a51f6e9142803d2d"),
                    ]),
            ],
            [
                new ManifestAssetEntry(
                    new AssetId("ast_cross"),
                    AssetKind.Image,
                    "assets/cross.png",
                    "image/png",
                    "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                    0,
                    "Cross"),
            ],
            ProjectPackagePath.DefaultPreviewEntryName,
            "0.1.0-test",
            new DateTimeOffset(2026, 12, 10, 12, 30, 0, TimeSpan.Zero));

        var json1 = ProjectManifestJsonCodec.Serialize(manifest);
        var json2 = ProjectManifestJsonCodec.Serialize(manifest);
        Assert.Equal(json1, json2);

        var parsed = ProjectManifestJsonCodec.Deserialize(json1);
        Assert.True(parsed.IsSuccess, parsed.IsFailure ? string.Join("; ", parsed.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal(manifest, parsed.Value);

        var minimalManifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_minimal_01"),
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion);

        var minimalParsed = ProjectManifestJsonCodec.Deserialize(ProjectManifestJsonCodec.Serialize(minimalManifest));
        Assert.True(minimalParsed.IsSuccess);
        Assert.Equal(minimalManifest, minimalParsed.Value);
    }

    [Theory]
    [InlineData("", DiagnosticCodes.PackageInvalidManifest)]
    [InlineData("{ not valid json", DiagnosticCodes.PackageInvalidManifest)]
    [InlineData("""{"schemaVersion":"2.0.0","documentSchemaVersion":"1.0.0","documentId":"doc_1","documentEntryPath":"document.json","notationCatalogId":"cat","notationCatalogVersion":"1.0.0","fontProfiles":[],"assets":[]}""", DiagnosticCodes.PackageUnsupportedVersion)]
    [InlineData("""{"schemaVersion":"1.0.0","documentSchemaVersion":"2.0.0","documentId":"doc_1","documentEntryPath":"document.json","notationCatalogId":"cat","notationCatalogVersion":"1.0.0","fontProfiles":[],"assets":[]}""", DiagnosticCodes.PackageUnsupportedVersion)]
    [InlineData("""{"schemaVersion":"1.0.0","documentSchemaVersion":"1.0.0","documentId":"doc_1","documentEntryPath":"document.json","notationCatalogId":"cat","notationCatalogVersion":"1.0.0","fontProfiles":[],"assets":[{"assetId":"ast_1","kind":"Image","relativePath":"../evil.png","mediaType":"image/png","sha256":"abc","byteLength":3}]}""", DiagnosticCodes.PackageInvalidAssetPath)]
    [InlineData("""{"schemaVersion":"1.0.0","documentSchemaVersion":"1.0.0","documentId":"doc_1","documentEntryPath":"document.json","notationCatalogId":"cat","notationCatalogVersion":"1.0.0","fontProfiles":[],"assets":[{"assetId":"ast_1","kind":"Image","relativePath":"/abs.png","mediaType":"image/png","sha256":"abc","byteLength":3}]}""", DiagnosticCodes.PackageInvalidAssetPath)]
    [InlineData("""{"schemaVersion":"1.0.0","documentSchemaVersion":"1.0.0","documentId":"doc_1","documentEntryPath":"document.json","notationCatalogId":"cat","notationCatalogVersion":"1.0.0","fontProfiles":[],"assets":[{"assetId":"ast_1","kind":"Image","relativePath":"other/file.png","mediaType":"image/png","sha256":"abc","byteLength":3}]}""", DiagnosticCodes.PackageInvalidAssetPath)]
    public void ProjectManifestJsonCodec_rejects_invalid_or_unsupported_manifests(string json, string expectedCode)
    {
        var result = ProjectManifestJsonCodec.Deserialize(json);
        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, d => d.Code == expectedCode);
    }

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("assets/../../escape.txt")]
    [InlineData("assets\\back.png")]
    [InlineData("/assets/root.png")]
    [InlineData("C:assets/drive.png")]
    [InlineData("assets//empty.png")]
    [InlineData("assets/./dot.png")]
    [InlineData("other/file.png")]
    [InlineData("assets/")]
    public void ProjectPackagePath_rejects_unsafe_or_non_asset_paths(string rawPath)
    {
        var ok = ProjectPackagePath.TryNormalizeAssetPath(rawPath, out _, out var error);
        Assert.False(ok);
        Assert.NotNull(error);
        Assert.Equal(DiagnosticCodes.PackageInvalidAssetPath, error.Code);
    }

    [Fact]
    public void PsbookArchiveSerializer_round_trips_MixedDocumentFixture_with_binary_assets_and_preview()
    {
        var original = MixedDocumentFixture.Create();
        var crossBytes = new byte[1024];
        for (var i = 0; i < crossBytes.Length; i++)
        {
            crossBytes[i] = (byte)(i % 251);
        }

        var crossAsset = ProjectAssetPayload.Create(
            new AssetId("ast_cross_vignette"),
            "assets/cross.png",
            "image/png",
            crossBytes);
        var previewBytes = ImmutableArray.Create<byte>(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);

        using var ms = new MemoryStream();
        var writeResult = PsbookArchiveSerializer.Write(
            ms,
            original,
            Catalog,
            [crossAsset],
            previewBytes,
            savedUtc: new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
            applicationVersion: "0.1.0");

        Assert.True(writeResult.IsSuccess, writeResult.IsFailure ? writeResult.Error.Message : string.Empty);

        ms.Position = 0;
        var readResult = PsbookArchiveSerializer.Read(ms, Catalog);
        Assert.True(readResult.IsSuccess, readResult.IsFailure ? readResult.Error.Message : string.Empty);

        var package = readResult.Value;
        Assert.Equal(original, package.Document);
        Assert.Equal(writeResult.Value, package.Manifest);
        Assert.Single(package.Assets);
        Assert.True(package.TryGetAsset(new AssetId("ast_cross_vignette"), out var loadedCross));
        Assert.Equal(crossAsset, loadedCross);
        Assert.True(package.PreviewPng.AsSpan().SequenceEqual(previewBytes.AsSpan()));
    }

    [Fact]
    public void PsbookArchiveSerializer_does_not_serialize_caches_undo_history_or_viewmodels()
    {
        var doc = BookDocument.CreateEmpty("Chant Persistence Test");
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Build real edits across modes + committed visual adjustment + Undo/Redo history
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);

        var cluster = session.ActiveCluster!;
        var blockId = session.CurrentSnapshot.Document.Blocks[0].Id;

        session.SwitchMode(EditorMode.Lyrics);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Κύ")).Handled);
        Assert.True(session.CommitLyrics().IsSuccess);

        session.SwitchMode(EditorMode.Ison);
        Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Pa, new SignId("ison.pa")).IsSuccess);

        session.SwitchMode(EditorMode.FreeText);
        Assert.True(controller.HandleTextInput(new EditorTextInputEvent(" (αργά) ")).Handled);

        Assert.True(session.BeginVisualDrag(new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.Lyrics), 24.0).IsSuccess);
        session.UpdateVisualDragDeltaEm(0.15, -0.25);
        Assert.True(session.CommitVisualDrag().IsSuccess);
        Assert.True(session.History.UndoCount > 0);

        var savedDoc = session.CurrentSnapshot.Document;
        using var ms = new MemoryStream();
        var writeResult = PsbookArchiveSerializer.Write(ms, savedDoc, Catalog);
        Assert.True(writeResult.IsSuccess);

        ms.Position = 0;
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: true))
        {
            var entryNames = zip.Entries.Select(static e => e.FullName).OrderBy(static n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(["document.json", "manifest.json"], entryNames);

            foreach (var entry in zip.Entries)
            {
                using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
                var raw = reader.ReadToEnd();
                string[] forbiddenTokens =
                [
                    "\"undo\":",
                    "\"redo\":",
                    "\"history\":",
                    "\"layoutSnapshot\":",
                    "\"displayList\":",
                    "\"glyphs\":",
                    "\"cache\":",
                    "\"viewModel\":",
                    "\"caret\":",
                    "\"selection\":",
                    "\"activeMode\":",
                    "\"previewDocument\":",
                    "\"revision\":",
                ];

                foreach (var token in forbiddenTokens)
                {
                    Assert.DoesNotContain(token, raw, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        ms.Position = 0;
        var readResult = PsbookArchiveSerializer.Read(ms, Catalog);
        Assert.True(readResult.IsSuccess);
        Assert.Equal(savedDoc, readResult.Value.Document);
    }

    [Fact]
    public void PsbookArchiveSerializer_rejects_corrupt_archive_missing_entries_id_mismatch_and_hash_mismatch()
    {
        // 1. Corrupt non-ZIP bytes
        using (var corrupt = new MemoryStream([1, 2, 3, 4, 5]))
        {
            var res = PsbookArchiveSerializer.Read(corrupt, Catalog);
            Assert.True(res.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageInvalidArchive, res.Error.Code);
        }

        // 2. Missing manifest.json
        using (var noManifest = new MemoryStream())
        {
            using (var zip = new ZipArchive(noManifest, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("document.json");
                using var w = new StreamWriter(entry.Open());
                w.Write(BookDocumentJsonCodec.Serialize(BookDocument.CreateEmpty()));
            }

            noManifest.Position = 0;
            var res = PsbookArchiveSerializer.Read(noManifest, Catalog);
            Assert.True(res.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageMissingEntry, res.Error.Code);
        }

        // 3. DocumentId mismatch between manifest.json and document.json
        using (var idMismatch = new MemoryStream())
        {
            var doc = BookDocument.CreateEmpty();
            var wrongManifest = new ProjectManifest(
                ContractVersions.ProjectPackageFormatVersion,
                doc.SchemaVersion,
                new DocumentId("doc_other_mismatch"),
                ProjectPackagePath.DocumentEntryName,
                Catalog.CatalogId,
                Catalog.CatalogVersion);

            using (var zip = new ZipArchive(idMismatch, ZipArchiveMode.Create, leaveOpen: true))
            {
                WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(wrongManifest));
                WriteText(zip, "document.json", BookDocumentJsonCodec.Serialize(doc));
            }

            idMismatch.Position = 0;
            var res = PsbookArchiveSerializer.Read(idMismatch, Catalog);
            Assert.True(res.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageDocumentIdMismatch, res.Error.Code);
        }

        // 4. Asset SHA-256 mismatch
        var fixture = MixedDocumentFixture.Create();
        var assetBytes = new byte[1024];
        assetBytes[0] = 42;
        var assetPayload = ProjectAssetPayload.Create(new AssetId("ast_cross_vignette"), "assets/cross.png", "image/png", assetBytes);

        using var validStream = new MemoryStream();
        Assert.True(PsbookArchiveSerializer.Write(validStream, fixture, Catalog, [assetPayload]).IsSuccess);

        using var tamperedStream = new MemoryStream();
        validStream.Position = 0;
        using (var srcZip = new ZipArchive(validStream, ZipArchiveMode.Read, leaveOpen: true))
        using (var dstZip = new ZipArchive(tamperedStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in srcZip.Entries)
            {
                var copy = dstZip.CreateEntry(entry.FullName);
                using var src = entry.Open();
                using var dst = copy.Open();
                if (entry.FullName == "assets/cross.png")
                {
                    var tampered = new byte[1024];
                    tampered[0] = 99;
                    dst.Write(tampered);
                }
                else
                {
                    src.CopyTo(dst);
                }
            }
        }

        tamperedStream.Position = 0;
        var tamperedRes = PsbookArchiveSerializer.Read(tamperedStream, Catalog);
        Assert.True(tamperedRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageAssetIntegrityMismatch, tamperedRes.Error.Code);

        // 5. Disallowed font embedding
        var fontPayload = ProjectAssetPayload.Create(
            new AssetId("ast_font_ez_psaltica"),
            "assets/ezpsaltica.ttf",
            "font/ttf",
            new byte[65536]);

        using var fontStream = new MemoryStream();
        var fontWriteRes = PsbookArchiveSerializer.Write(fontStream, fixture, Catalog, [fontPayload], allowFontEmbedding: false);
        Assert.True(fontWriteRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageFontEmbeddingDisallowed, fontWriteRes.Error.Code);
    }

    private static void WriteText(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
    }
}
