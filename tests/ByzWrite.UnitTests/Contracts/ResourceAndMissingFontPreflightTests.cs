using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Preflight;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class ResourceAndMissingFontPreflightTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void ProjectManifestJsonCodec_round_trips_textFonts_and_remains_backward_compatible_when_omitted()
    {
        var manifestWithTextFonts = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_fonts_01"),
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            [
                new ManifestFontProfileRef(
                    FontProfileId.DefaultEzPsaltica,
                    "1.0.0",
                    "EZ Psaltica Family",
                    embedded: false),
            ],
            ImmutableArray<ManifestAssetEntry>.Empty,
            textFonts:
            [
                new ManifestTextFontRef("Noto Serif", isBold: false, isItalic: false, "2.00", "abcdef0123456789", embedded: false),
                new ManifestTextFontRef("Noto Serif", isBold: true, isItalic: false, "2.00", "0123456789abcdef", embedded: false),
            ]);

        var json = ProjectManifestJsonCodec.Serialize(manifestWithTextFonts);
        var parsed = ProjectManifestJsonCodec.Deserialize(json);
        Assert.True(parsed.IsSuccess, parsed.IsFailure ? string.Join("; ", parsed.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal(manifestWithTextFonts, parsed.Value);
        Assert.Equal(2, parsed.Value.TextFonts.Length);

        const string legacyV1WithoutTextFonts = """
        {
          "schemaVersion": "1.0.0",
          "documentSchemaVersion": "1.0.0",
          "documentId": "doc_compat_01",
          "documentEntryPath": "document.json",
          "notationCatalogId": "byzwrite-modern-byzantine",
          "notationCatalogVersion": "1.0.0",
          "fontProfiles": [],
          "assets": []
        }
        """;

        var legacyParsed = ProjectManifestJsonCodec.Deserialize(legacyV1WithoutTextFonts);
        Assert.True(legacyParsed.IsSuccess);
        Assert.Empty(legacyParsed.Value.TextFonts);
    }

    [Theory]
    [InlineData("ast_cross_01", "image/png", "assets/ast_cross_01.png")]
    [InlineData("ast_photo_02", "image/jpeg", "assets/ast_photo_02.jpg")]
    [InlineData("ast_webp_03", "image/webp", "assets/ast_webp_03.webp")]
    public void BuildAssetEntryPath_produces_valid_normalized_archive_paths(
        string assetIdValue,
        string mediaType,
        string expectedPath)
    {
        var path = ProjectPackagePath.BuildAssetEntryPath(new AssetId(assetIdValue), mediaType);
        Assert.Equal(expectedPath, path);
        Assert.True(ProjectPackagePath.TryNormalizeAssetPath(path, out var normalized, out var err), err?.Message);
        Assert.Equal(expectedPath, normalized);
    }

    [Fact]
    public void Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest()
    {
        var doc = CreateDocumentWithTextAndImage(out var payload, out var assetRef);
        var resolver = new FakeFontResolver(
            musicAvailable: true,
            textAvailable: true,
            textFallback: false,
            textSha: "1111111111111111111111111111111111111111111111111111111111111111");

        var manifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            doc.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            [
                new ManifestFontProfileRef(
                    FontProfileId.DefaultEzPsaltica,
                    "1.0.0",
                    "EZ Psaltica",
                    embedded: false,
                    [new ManifestFontSubFontInfo("ez_psaltica", "EZ Psaltica.TTF", "EZ Psaltica", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]),
            ],
            [
                new ManifestAssetEntry(assetRef.Id, AssetKind.Image, assetRef.RelativePath, assetRef.MediaType, payload.Sha256, payload.ByteLength),
            ],
            textFonts:
            [
                new ManifestTextFontRef("Noto Serif", false, false, "1.0", "1111111111111111111111111111111111111111111111111111111111111111", embedded: false),
            ]);

        var preflight = new DocumentResourcePreflightService(resolver);
        var report = preflight.Inspect(doc, [payload], manifest);

        Assert.False(report.HasMissingFonts);
        Assert.False(report.HasFontHashOrVersionMismatch);
        Assert.False(report.HasMissingAssets);
        Assert.False(report.HasWarnings);
        Assert.True(report.CanExportAsIdentical);

        var exportCheck = preflight.ValidateForIdenticalExport(doc, [payload], manifest);
        Assert.True(exportCheck.IsSuccess);
    }

    [Fact]
    public void Preflight_blocks_identical_export_when_music_or_text_font_is_missing_fallback_or_mismatched()
    {
        var doc = CreateDocumentWithTextAndImage(out var payload, out _);

        // 1. Missing/fallback music font
        var missingMusicPreflight = new DocumentResourcePreflightService(new FakeFontResolver(
            musicAvailable: false,
            textAvailable: true,
            textFallback: false,
            textSha: "1111111111111111111111111111111111111111111111111111111111111111"));
        var musicBlocked = missingMusicPreflight.ValidateForIdenticalExport(doc, [payload]);
        Assert.True(musicBlocked.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, musicBlocked.Error.Code);

        // 2. Fallback text font
        var fallbackTextPreflight = new DocumentResourcePreflightService(new FakeFontResolver(
            musicAvailable: true,
            textAvailable: true,
            textFallback: true,
            textSha: "2222222222222222222222222222222222222222222222222222222222222222"));
        var textBlocked = fallbackTextPreflight.ValidateForIdenticalExport(doc, [payload]);
        Assert.True(textBlocked.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, textBlocked.Error.Code);

        // 3. Manifest hash mismatch
        var mismatchPreflight = new DocumentResourcePreflightService(new FakeFontResolver(
            musicAvailable: true,
            textAvailable: true,
            textFallback: false,
            textSha: "9999999999999999999999999999999999999999999999999999999999999999"));
        var oldManifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            doc.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            textFonts: [new ManifestTextFontRef("Noto Serif", false, false, "1.0", "1111111111111111111111111111111111111111111111111111111111111111", false)]);
        var hashBlocked = mismatchPreflight.ValidateForIdenticalExport(doc, [payload], oldManifest);
        Assert.True(hashBlocked.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, hashBlocked.Error.Code);
    }

    [Fact]
    public void Preflight_blocks_identical_export_when_image_asset_is_missing_or_corrupted()
    {
        var doc = CreateDocumentWithTextAndImage(out var payload, out _);
        var preflight = new DocumentResourcePreflightService(new FakeFontResolver(
            musicAvailable: true,
            textAvailable: true,
            textFallback: false,
            textSha: "1111111111111111111111111111111111111111111111111111111111111111"));

        var missingAssetResult = preflight.ValidateForIdenticalExport(doc, ImmutableArray<ProjectAssetPayload>.Empty);
        Assert.True(missingAssetResult.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, missingAssetResult.Error.Code);

        var corruptPayload = payload with { Content = ImmutableArray.Create<byte>(0xFF, 0xFE, 0xFD, 0xFC) };
        var corruptAssetResult = preflight.ValidateForIdenticalExport(doc, [corruptPayload]);
        Assert.True(corruptAssetResult.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, corruptAssetResult.Error.Code);
    }

    [Fact]
    public void PsbookArchiveSerializer_preserves_missing_font_identity_without_writing_fallback_metadata()
    {
        var doc = BookDocument.CreateEmpty("Missing Font Preservation");
        var missingProfileId = new FontProfileId("custom-unavailable-music");
        var baseDoc = doc with
        {
            Styles = doc.Styles with
            {
                MusicStyles = [new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Custom", missingProfileId, 24.0)],
                TextStyles = [new TextStyle(DocumentStyles.BuiltinTextStyleId, "Body", "MissingCustomTextFont", 11.0)],
            },
            Blocks =
            [
                new FlowParagraph(
                    doc.Blocks[0].Id,
                    DocumentStyles.BuiltinParagraphStyleId,
                    inlines: [new TextRun(InlineId.New(), "Hello", DocumentStyles.BuiltinTextStyleId)]),
            ],
        };

        var resolver = new FakeFontResolver(
            musicAvailable: false,
            textAvailable: true,
            textFallback: true,
            textSha: "2222222222222222222222222222222222222222222222222222222222222222");

        var previousManifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            baseDoc.DocumentId,
            ProjectPackagePath.DocumentEntryName,
            Catalog.CatalogId,
            Catalog.CatalogVersion,
            fontProfiles: [new ManifestFontProfileRef(missingProfileId, "3.2.1", "Custom Unavailable Chant", embedded: false)],
            textFonts: [new ManifestTextFontRef("MissingCustomTextFont", false, false, "4.5.0", "deadbeefdeadbeef", embedded: false)]);

        using var ms = new MemoryStream();
        var writeResult = PsbookArchiveSerializer.Write(
            ms,
            baseDoc,
            Catalog,
            fontResolver: resolver,
            previousManifest: previousManifest);
        Assert.True(writeResult.IsSuccess, writeResult.IsFailure ? writeResult.Error.Message : string.Empty);

        var written = writeResult.Value;
        var musicEntry = Assert.Single(written.FontProfiles, p => p.ProfileId == missingProfileId);
        Assert.Equal("3.2.1", musicEntry.ProfileVersion);
        Assert.Equal("Custom Unavailable Chant", musicEntry.DisplayName);
        Assert.False(musicEntry.Embedded);

        var textEntry = Assert.Single(written.TextFonts, tf => tf.FontFamily == "MissingCustomTextFont");
        Assert.Equal("4.5.0", textEntry.FontVersion);
        Assert.Equal("deadbeefdeadbeef", textEntry.Sha256);
        Assert.False(textEntry.Embedded);
    }

    [Fact]
    public void Workspace_AttachImageAsset_supports_atomic_Undo_Redo_and_deduplication()
    {
        using var workspace = ProjectDocumentWorkspace.CreateNew("Image Workspace", Catalog);
        var pngHeader = ImmutableArray.Create<byte>(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4);
        var importData = new ImageAssetImportData("ornament.png", "image/png", 120, 80, 90.0, 60.0, pngHeader);

        var firstAttach = workspace.AttachImageAsset(importData);
        Assert.True(firstAttach.IsSuccess, firstAttach.IsFailure ? firstAttach.Error.Message : string.Empty);
        Assert.Single(workspace.Session.CurrentSnapshot.Document.Assets);
        Assert.Single(workspace.PackageAssets);

        // Deduplicates identical image when attached a second time (e.g. as DecorationBlock)
        var secondAttach = workspace.AttachImageAsset(importData, insertAsDecorationBlock: true);
        Assert.True(secondAttach.IsSuccess);
        Assert.Equal(firstAttach.Value.Id, secondAttach.Value.Id);
        Assert.Single(workspace.Session.CurrentSnapshot.Document.Assets);
        Assert.Equal(2, workspace.Session.CurrentSnapshot.Document.Blocks.Length);

        // Undo removes DecorationBlock, then Undo removes InlineImage + AssetReference
        Assert.True(workspace.Session.Undo().IsSuccess);
        Assert.Single(workspace.Session.CurrentSnapshot.Document.Blocks);
        Assert.True(workspace.Session.Undo().IsSuccess);
        Assert.Empty(workspace.Session.CurrentSnapshot.Document.Assets);
        Assert.Empty(workspace.PackageAssets);

        // Redo restores AssetReference AND payload remains available in workspace
        Assert.True(workspace.Session.Redo().IsSuccess);
        Assert.Single(workspace.Session.CurrentSnapshot.Document.Assets);
        Assert.Single(workspace.PackageAssets);
        Assert.True(workspace.PackageAssets[0].Content.AsSpan().SequenceEqual(pngHeader.AsSpan()));
    }

    private static BookDocument CreateDocumentWithTextAndImage(
        out ProjectAssetPayload payload,
        out AssetReference assetRef)
    {
        var baseDoc = BookDocument.CreateEmpty("Preflight Test");
        var bytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        var assetId = new AssetId("ast_img_01");
        var relPath = ProjectPackagePath.BuildAssetEntryPath(assetId, "image/png");
        payload = ProjectAssetPayload.Create(assetId, relPath, "image/png", bytes);
        assetRef = new AssetReference(assetId, AssetKind.Image, relPath, "image/png", payload.Sha256, payload.ByteLength, "img.png");

        var para = new FlowParagraph(
            baseDoc.Blocks[0].Id,
            DocumentStyles.BuiltinParagraphStyleId,
            inlines:
            [
                new TextRun(InlineId.New(), "Psalm 103", DocumentStyles.BuiltinTextStyleId),
                new InlineImage(InlineId.New(), assetId, 48.0, 32.0),
            ]);

        return baseDoc with
        {
            Blocks = [para],
            Assets = [assetRef],
        };
    }

    private sealed class FakeFontResolver(
        bool musicAvailable,
        bool textAvailable,
        bool textFallback,
        string textSha) : IFontResolver
    {
        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => ImmutableArray<NotationFontPickerEntry>.Empty;

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Fail<NotationFontPickerEntry>(DiagnosticCodes.FontMusicFontIncompatible, "Not used");

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
        {
            if (!musicAvailable)
            {
                return new ResolvedNotationProfile(
                    profileId,
                    profile: null,
                    isFallback: true,
                    fallbackMode: NotationFallbackMode.DiagnosticPlaceholder,
                    effectiveCompositionStrategy: null);
            }

            var sub = new SubFontDescriptor(
                "ez_psaltica",
                "EZ Psaltica.TTF",
                "EZ Psaltica",
                SubFontRole.PrimaryNotation,
                2048,
                CmapMode.LegacyAscii,
                sha256: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
            var profile = new NotationFontProfile(
                ContractVersions.NotationFontProfileSchemaVersion,
                profileId,
                "1.0.0",
                "EZ Psaltica",
                CompositionStrategy.GeometricAnchors,
                new LicensingMetadata("Proprietary", allowRedistribution: false, allowDocumentEmbedding: false, allowPdfEmbedding: false),
                [sub],
                new ProfileMetrics(24.0, 0.25, 1.1, 0.8),
                ImmutableArray<SignMapping>.Empty);

            var identity = new FontIdentity("EZ Psaltica", "1.0.0", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", null, 2048, 1600, -400, false, false);
            return new ResolvedNotationProfile(
                profileId,
                profile,
                isFallback: false,
                fallbackMode: NotationFallbackMode.None,
                effectiveCompositionStrategy: CompositionStrategy.GeometricAnchors,
                subFonts: [new ResolvedSubFont(sub, isLoaded: true, HashVerificationStatus.Verified, identity)]);
        }

        public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
            string fontFamily,
            double fontSizePt,
            bool isBold = false,
            bool isItalic = false,
            string? language = null)
        {
            if (!textAvailable)
            {
                return Result.Fail<ResolvedTextFont>(DiagnosticCodes.FontTextNotFound, "Missing text font");
            }

            var effectiveFamily = textFallback ? "FallbackSerif" : fontFamily;
            return Result.Ok(new ResolvedTextFont(
                fontFamily,
                new ResolvedFontRef(effectiveFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0"),
                new FontIdentity(effectiveFamily, "1.0", textSha, null, 2048, 1800, -400, true, true),
                isFallback: textFallback));
        }
    }
}
