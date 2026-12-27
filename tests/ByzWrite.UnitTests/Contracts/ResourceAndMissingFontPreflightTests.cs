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

    [Fact]
    public void LicensingMetadata_allowPdfOutlines_defaults_false_and_parses_explicit_true_independently()
    {
        const string omittedJson = """
        {
          "schemaVersion": "1.0.0",
          "profileId": "test-outline-default",
          "profileVersion": "1.0.0",
          "displayName": "Test Outline Default",
          "compositionStrategy": "GeometricAnchors",
          "licensing": {
            "licenseName": "Test License",
            "allowRedistribution": true,
            "allowDocumentEmbedding": true,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main",
              "fileName": "main.ttf",
              "familyName": "Main",
              "role": "PrimaryNotation",
              "unitsPerEm": 1000,
              "cmapMode": "Unicode"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 18,
            "defaultClusterGapEm": 0.2,
            "lyricsBaselineOffsetEm": -0.3,
            "isonBaselineOffsetEm": 0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "main", "charCode": 65 },
              "placementMode": "Advance"
            }
          }
        }
        """;

        var omitted = NotationFontProfileLoader.LoadFromJson(omittedJson);
        Assert.True(omitted.IsSuccess);
        Assert.True(omitted.Value.Licensing.AllowRedistribution);
        Assert.True(omitted.Value.Licensing.AllowDocumentEmbedding);
        Assert.False(omitted.Value.Licensing.AllowPdfEmbedding);
        Assert.False(omitted.Value.Licensing.AllowPdfOutlines);

        var explicitTrueJson = omittedJson.Replace(
            "\"allowPdfEmbedding\": false",
            "\"allowPdfEmbedding\": false,\n    \"allowPdfOutlines\": true",
            StringComparison.Ordinal);
        var explicitTrue = NotationFontProfileLoader.LoadFromJson(explicitTrueJson);
        Assert.True(explicitTrue.IsSuccess);
        Assert.False(explicitTrue.Value.Licensing.AllowPdfEmbedding);
        Assert.True(explicitTrue.Value.Licensing.AllowPdfOutlines);
    }

    [Fact]
    public void ValidateForPdfExport_enforces_embed_outline_forbidden_os2_and_asset_rules()
    {
        var musicFontRef = new ResolvedFontRef("TestMusic", 18.0, SubFontId: "sub_main", FontVersion: "1.0.0");
        var textFontRef = new ResolvedFontRef("TestText", 11.0, FontVersion: "1.0.0");
        var layout = BuildMinimalLayout(musicFontRef, textFontRef);

        // 1. Permitted embedding -> EmbedFont for both
        var embedResolver = new PolicyFakeFontResolver(
            allowPdfEmbedding: true,
            allowPdfOutlines: false,
            musicOs2FsType: 0x0000,
            textOs2FsType: 0x0000);
        var embedPreflight = new DocumentResourcePreflightService(embedResolver);
        var embedResult = embedPreflight.ValidateForPdfExport(layout, new PdfExportOptions("out.pdf"));
        Assert.True(embedResult.IsSuccess);
        Assert.Equal(PdfFontExportPolicy.EmbedFont, embedResult.Value.GetPolicyForFont(musicFontRef));
        Assert.Equal(PdfFontExportPolicy.EmbedFont, embedResult.Value.GetPolicyForFont(textFontRef));

        // 2. Embedding disallowed, outlines separately authorized -> VectorOutlines for music, EmbedFont for text
        var outlineResolver = new PolicyFakeFontResolver(
            allowPdfEmbedding: false,
            allowPdfOutlines: true,
            musicOs2FsType: 0x0002,
            textOs2FsType: 0x0000);
        var outlinePreflight = new DocumentResourcePreflightService(outlineResolver);
        var outlineResult = outlinePreflight.ValidateForPdfExport(layout, new PdfExportOptions("out.pdf"));
        Assert.True(outlineResult.IsSuccess);
        Assert.Equal(PdfFontExportPolicy.VectorOutlines, outlineResult.Value.GetPolicyForFont(musicFontRef));
        Assert.Equal(PdfFontExportPolicy.EmbedFont, outlineResult.Value.GetPolicyForFont(textFontRef));

        // 3. Embedding disallowed, no outline authorization -> EXPORT_BLOCKED_FORBIDDEN_FONT naming profile
        var forbiddenResolver = new PolicyFakeFontResolver(
            allowPdfEmbedding: false,
            allowPdfOutlines: false,
            musicOs2FsType: 0x0000,
            textOs2FsType: 0x0000);
        var forbiddenResult = new DocumentResourcePreflightService(forbiddenResolver)
            .ValidateForPdfExport(layout, new PdfExportOptions("out.pdf"));
        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, forbiddenResult.Error.Code);
        Assert.Contains("policy-music", forbiddenResult.Error.Message, StringComparison.Ordinal);

        // 4. OS/2 fsType 0x0002 (Restricted License) and 0x0200 (Bitmap embedding only) block without outlines
        foreach (ushort restrictedFs in new ushort[] { 0x0002, 0x0200 })
        {
            var os2Music = new PolicyFakeFontResolver(true, false, musicOs2FsType: restrictedFs, textOs2FsType: 0x0000);
            var os2MusicRes = new DocumentResourcePreflightService(os2Music)
                .ValidateForPdfExport(layout, new PdfExportOptions("out.pdf"));
            Assert.True(os2MusicRes.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, os2MusicRes.Error.Code);
            Assert.Contains("policy-music", os2MusicRes.Error.Message, StringComparison.Ordinal);

            var os2Text = new PolicyFakeFontResolver(true, false, musicOs2FsType: 0x0000, textOs2FsType: restrictedFs);
            var os2TextRes = new DocumentResourcePreflightService(os2Text)
                .ValidateForPdfExport(layout, new PdfExportOptions("out.pdf"));
            Assert.True(os2TextRes.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, os2TextRes.Error.Code);
            Assert.Contains("TestText", os2TextRes.Error.Message, StringComparison.Ordinal);
        }

        // 5. EmbedPermittedFonts = false without outlines -> forbidden
        var disabledEmbedRes = embedPreflight.ValidateForPdfExport(
            layout,
            new PdfExportOptions("out.pdf", embedPermittedFonts: false, allowAuthorizedOutlines: false));
        Assert.True(disabledEmbedRes.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedForbiddenFont, disabledEmbedRes.Error.Code);

        // 6. Missing layout image asset -> EXPORT_BLOCKED_MISSING_ASSET
        var assetId = new AssetId("ast_missing_01");
        var layoutWithImage = new LayoutSnapshot(
            layout.Revision,
            layout.FontProfileVersions,
            [
                layout.Pages[0] with
                {
                    Images = [new DisplayImageCommand(DisplayImageKind.DecorationBlock, BlockId.New(), assetId, new RectPt(10, 10, 40, 20))],
                },
            ],
            layout.HitTestIndex);
        var missingAssetRes = embedPreflight.ValidateForPdfExport(layoutWithImage, new PdfExportOptions("out.pdf"));
        Assert.True(missingAssetRes.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, missingAssetRes.Error.Code);

        // 7. Corrupt payload hash mismatch -> EXPORT_BLOCKED_MISSING_ASSET
        var payload = ProjectAssetPayload.Create(assetId, "assets/ast_missing_01.png", "image/png", [1, 2, 3, 4]);
        var tamperedPayload = payload with { Content = ImmutableArray.Create<byte>(9, 9, 9, 9) };
        var tamperedAssetRes = embedPreflight.ValidateForPdfExport(
            layoutWithImage,
            new PdfExportOptions("out.pdf", assets: [tamperedPayload]));
        Assert.True(tamperedAssetRes.IsFailure);
        Assert.Equal(DiagnosticCodes.ExportBlockedMissingAsset, tamperedAssetRes.Error.Code);
    }

    private static LayoutSnapshot BuildMinimalLayout(ResolvedFontRef musicFont, ResolvedFontRef textFont)
    {
        var blockId = BlockId.New();
        var runMusic = new DisplayGlyphRun(
            blockId,
            InlineId.New(),
            musicFont,
            "#1A1A1A",
            new PointPt(40, 80),
            [new DisplayGlyph(1, new PointPt(40, 80), 10.0)],
            new RectPt(40, 60, 10, 20));
        var runText = new DisplayGlyphRun(
            blockId,
            InlineId.New(),
            textFont,
            "#1A1A1A",
            new PointPt(60, 80),
            [new DisplayGlyph(2, new PointPt(60, 80), 8.0)],
            new RectPt(60, 65, 8, 15));
        var line = new LineLayout(0, new RectPt(40, 60, 28, 20), 80.0, [runMusic, runText], blockId);
        var page = new PageLayout(0, new SizePt(595.28, 841.89), [line], new RectPt(40, 40, 515.28, 761.89));
        return new LayoutSnapshot(
            new DocumentRevision(1),
            ImmutableDictionary<FontProfileId, string>.Empty,
            [page],
            new HitTestIndex(ImmutableArray<HitTestTarget>.Empty));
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

    private sealed class PolicyFakeFontResolver(
        bool allowPdfEmbedding,
        bool allowPdfOutlines,
        ushort musicOs2FsType,
        ushort textOs2FsType) : IFontResolver
    {
        private static readonly FontProfileId ProfileId = new("policy-music");
        private static readonly string FakeSha = new('a', 64);

        public ImmutableArray<Diagnostic> LoadDiagnostics => ImmutableArray<Diagnostic>.Empty;

        public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
            => [new NotationFontPickerEntry(ProfileId, "Policy Music", "1.0.0", CompositionStrategy.GeometricAnchors, isComplete: true)];

        public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
            => Result.Fail<NotationFontPickerEntry>(DiagnosticCodes.FontMusicFontIncompatible, "Not used");

        public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
        {
            if (profileId != ProfileId)
            {
                return new ResolvedNotationProfile(profileId, null, true, NotationFallbackMode.DiagnosticPlaceholder, null);
            }

            var sub = new SubFontDescriptor(
                "sub_main",
                "TestMusic.ttf",
                "TestMusic",
                SubFontRole.PrimaryNotation,
                1000,
                CmapMode.Unicode,
                sha256: FakeSha);
            var profile = new NotationFontProfile(
                ContractVersions.NotationFontProfileSchemaVersion,
                ProfileId,
                "1.0.0",
                "Policy Music",
                CompositionStrategy.GeometricAnchors,
                new LicensingMetadata(
                    "Fixture",
                    allowRedistribution: true,
                    allowDocumentEmbedding: true,
                    allowPdfEmbedding: allowPdfEmbedding,
                    allowPdfOutlines: allowPdfOutlines),
                [sub],
                new ProfileMetrics(18.0, 0.2, -0.3, 0.0),
                [new SignMapping(new SignId("neume.ison"), new GlyphRef("sub_main", charCode: 65), PlacementMode.Advance)]);
            var identity = new FontIdentity("TestMusic", "1.0.0", FakeSha, null, 1000, 800, -200, false, false, musicOs2FsType);
            return new ResolvedNotationProfile(
                ProfileId,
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
            => Result.Ok(new ResolvedTextFont(
                fontFamily,
                new ResolvedFontRef(fontFamily, fontSizePt, isBold, isItalic, FontVersion: "1.0.0"),
                new FontIdentity(fontFamily, "1.0.0", FakeSha, null, 1000, 800, -200, true, true, textOs2FsType),
                isFallback: false));
    }
}
