using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class PsbookProjectStoreTests
{
    [Fact]
    public async Task ProjectStore_save_and_load_preserves_ids_relationships_styles_overrides_and_assets()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var store = provider.GetRequiredService<IProjectStore>();

        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_1_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "chant-book.psbook");

        try
        {
            var document = CreateRichDocument(out var imageBytes);
            var assetPayload = ProjectAssetPayload.Create(
                document.Assets[0].Id,
                document.Assets[0].RelativePath,
                document.Assets[0].MediaType,
                imageBytes);

            var saveResult = await store.SavePackageAsync(
                filePath,
                document,
                [assetPayload],
                cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(saveResult.IsSuccess, saveResult.IsFailure ? saveResult.Error.Message : string.Empty);

            var manifest = saveResult.Value;
            Assert.Equal(ContractVersions.ProjectPackageFormatVersion, manifest.SchemaVersion);
            Assert.Equal(BookDocument.CurrentSchemaVersion, manifest.DocumentSchemaVersion);
            Assert.Equal(document.DocumentId, manifest.DocumentId);
            Assert.Equal("byzwrite-modern-byzantine", manifest.NotationCatalogId);
            Assert.Equal("1.0.0", manifest.NotationCatalogVersion);

            var ezProfile = Assert.Single(manifest.FontProfiles, static p => p.ProfileId == FontProfileId.DefaultEzPsaltica);
            Assert.Equal("1.0.0", ezProfile.ProfileVersion);
            Assert.False(ezProfile.Embedded);
            Assert.Equal(6, ezProfile.SubFonts.Length);

            var loadPackageResult = await store.LoadPackageAsync(filePath, TestContext.Current.CancellationToken);
            Assert.True(loadPackageResult.IsSuccess, loadPackageResult.IsFailure ? loadPackageResult.Error.Message : string.Empty);

            var loadedPackage = loadPackageResult.Value;
            Assert.Equal(document, loadedPackage.Document);
            Assert.Equal(manifest, loadedPackage.Manifest);
            Assert.Single(loadedPackage.Assets);
            Assert.True(loadedPackage.Assets[0].Content.AsSpan().SequenceEqual(imageBytes));

            var loadDocResult = await store.LoadAsync(filePath, TestContext.Current.CancellationToken);
            Assert.True(loadDocResult.IsSuccess);
            Assert.Equal(document, loadDocResult.Value);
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
    public async Task ProjectStore_rejects_embedding_unlicensed_font_binary_and_missing_file_returns_io_error()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var store = provider.GetRequiredService<IProjectStore>();

        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_1_neg_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "blocked-font.psbook");

        try
        {
            var doc = BookDocument.CreateEmpty("Font Licensing Test");
            var fontAssetRef = new AssetReference(
                new AssetId("ast_font_ez"),
                AssetKind.Font,
                "assets/ez-psaltica.ttf",
                "font/ttf");
            doc = doc with { Assets = [fontAssetRef] };

            var fontPayload = ProjectAssetPayload.Create(
                fontAssetRef.Id,
                fontAssetRef.RelativePath,
                fontAssetRef.MediaType,
                [0x00, 0x01, 0x00, 0x00]);

            var saveResult = await store.SavePackageAsync(
                filePath,
                doc,
                [fontPayload],
                cancellationToken: TestContext.Current.CancellationToken);
            Assert.True(saveResult.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageFontEmbeddingDisallowed, saveResult.Error.Code);
            Assert.False(File.Exists(filePath));

            var missingResult = await store.LoadPackageAsync(
                Path.Combine(tempDir, "does-not-exist.psbook"),
                TestContext.Current.CancellationToken);
            Assert.True(missingResult.IsFailure);
            Assert.Equal(DiagnosticCodes.PackageIoError, missingResult.Error.Code);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static BookDocument CreateRichDocument(out byte[] imageBytes)
    {
        imageBytes = new byte[128];
        for (var i = 0; i < imageBytes.Length; i++)
        {
            imageBytes[i] = (byte)(i * 3 + 7);
        }

        var imageAssetId = new AssetId("ast_cross_01");
        var customParaStyleId = new StyleId("para.heading1");
        var customTextStyleId = new StyleId("text.rubric");
        var customMusicStyleId = new StyleId("music.large");

        var baseStyles = DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica);
        var styles = baseStyles with
        {
            ParagraphStyles = baseStyles.ParagraphStyles.Add(new ParagraphStyle(
                customParaStyleId,
                "Heading 1",
                ParagraphAlignment.Center,
                1.4,
                8.0,
                4.0,
                0.0,
                customTextStyleId,
                customMusicStyleId)),
            TextStyles = baseStyles.TextStyles.Add(new TextStyle(
                customTextStyleId,
                "Rubric",
                "Noto Serif",
                12.5,
                "#B3261E",
                isBold: true,
                isItalic: true,
                isUnderline: true,
                language: "el")),
            MusicStyles = baseStyles.MusicStyles.Add(new MusicStyle(
                customMusicStyleId,
                "Large Chant",
                FontProfileId.DefaultEzPsaltica,
                28.0,
                "#111111",
                "#B3261E",
                0.3,
                DocumentStyles.BuiltinLyricsTextStyleId)),
        };

        var sec1 = new MusicSection(
            new MusicSectionId("sec_1"),
            "Troparion",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            76.0,
            new IsonPolicy(true, PitchDescriptor.Pa, false),
            customMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var compId = new ComponentId("cmp_klasma");
        var cluster = new NeumeCluster(
            new InlineId("inl_c1"),
            sec1.Id,
            new SignId("neume.oligon"),
            [new SignComponent(compId, new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)],
            new LyricsAttachment("Κύ", DocumentStyles.BuiltinLyricsTextStyleId, "el"),
            IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")),
            FontProfileId.DefaultEzPsaltica,
            customMusicStyleId,
            new VisualOverrides(
                new OffsetEm(0.02, -0.01),
                new OffsetEm(0.0, -0.08),
                new OffsetEm(0.04, 0.05),
                0.12,
                0.15,
                [new ComponentVisualOverride(compId, new OffsetEm(0.03, 0.06), "#B3261E")]));

        var martyria = new MartyriaNode(
            new InlineId("inl_m1"),
            sec1.Id,
            new SignId("martyria.pa_note"),
            new SignId("martyria.pa_sign"),
            PitchDescriptor.Pa,
            MartyriaRole.SectionOpening,
            customMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var textRun = new TextRun(new InlineId("inl_t1"), " (încet, cu evlavie) ", customTextStyleId);
        var softBreak = new SoftLineBreak(new InlineId("inl_sb1"));
        var inlineImg = new InlineImage(new InlineId("inl_img1"), imageAssetId, 16.0, 16.0, InlineVerticalAlignment.Middle, "Cross");

        var p1 = new FlowParagraph(
            new BlockId("blk_p1"),
            customParaStyleId,
            headingLevel: 1,
            keepWithNext: true,
            inlines: [martyria, cluster, textRun, softBreak, inlineImg]);

        var decoration = new DecorationBlock(new BlockId("blk_dec1"), imageAssetId, 48.0, 24.0, ParagraphAlignment.Center, "Cross");
        var pageBreak = new PageBreakBlock(new BlockId("blk_pb1"));
        var toc = new TocBlock(new BlockId("blk_toc1"), "Cuprins", 2, true);

        return new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_integration_01"),
            new DocumentMetadata("Integration Book", "Stage 05", "Composer", "Author", "ro", "Notes"),
            PageSettings.DefaultA4,
            styles,
            [sec1],
            [toc, p1, decoration, pageBreak],
            [new AssetReference(imageAssetId, AssetKind.Image, "assets/cross.png", "image/png", null, imageBytes.Length, "Cross")]);
    }
}
