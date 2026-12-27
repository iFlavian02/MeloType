using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Preflight;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class PackageResourcesAndMissingFontsTests
{
    [Fact]
    public async Task Embedded_images_survive_deleting_source_image_and_moving_psbook_file()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;
        var projectStore = provider.GetRequiredService<IProjectStore>();
        var imageLoader = provider.GetRequiredService<IImageAssetLoader>();
        var preflight = provider.GetRequiredService<IDocumentResourcePreflightService>();
        var layoutEngine = provider.GetRequiredService<SingleLineLayoutEngine>();

        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_5_img_{Guid.NewGuid():N}");
        var sourceDir = Path.Combine(tempRoot, "source");
        var dirA = Path.Combine(tempRoot, "locationA");
        var dirB = Path.Combine(tempRoot, "locationB");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(dirA);
        Directory.CreateDirectory(dirB);

        var sourcePngPath = Path.Combine(sourceDir, "ornament.png");
        var pathA = Path.Combine(dirA, "chant-with-image.psbook");
        var pathB = Path.Combine(dirB, "moved-chant.psbook");

        try
        {
            var pngBytes = CreateRealPngBytes(96, 64, new SKColor(0xB3, 0x26, 0x1E));
            await File.WriteAllBytesAsync(sourcePngPath, pngBytes, TestContext.Current.CancellationToken);

            using var workspace = ProjectDocumentWorkspace.CreateNew("Portable Image Chant", catalog);
            var controller = new EditorInputController(workspace.Session, isMacOs: false);

            // Insert a neume (O -> O), switch to Free Text, type text, then attach inline image + decoration block.
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            workspace.Session.SwitchMode(EditorMode.FreeText);
            Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Slavă ")).Handled);

            var inlineImport = workspace.ImportImageFromFile(sourcePngPath, imageLoader, insertAsDecorationBlock: false);
            Assert.True(inlineImport.IsSuccess, inlineImport.IsFailure ? inlineImport.Error.Message : string.Empty);

            var decorImport = workspace.ImportImageFromFile(sourcePngPath, imageLoader, insertAsDecorationBlock: true);
            Assert.True(decorImport.IsSuccess, decorImport.IsFailure ? decorImport.Error.Message : string.Empty);
            Assert.Equal(inlineImport.Value.Id, decorImport.Value.Id);

            var saveResult = await workspace.SaveAsAsync(pathA, projectStore, TestContext.Current.CancellationToken);
            Assert.True(saveResult.IsSuccess, saveResult.IsFailure ? saveResult.Error.Message : string.Empty);

            // Delete original source image AND move .psbook to a completely different directory.
            File.Delete(sourcePngPath);
            Directory.Delete(sourceDir, recursive: true);
            File.Move(pathA, pathB);
            Directory.Delete(dirA, recursive: true);

            // Open from moved path and verify full resource portability & layout.
            var openResult = await ProjectDocumentWorkspace.OpenAsync(
                pathB,
                projectStore,
                catalog,
                TestContext.Current.CancellationToken);
            Assert.True(openResult.IsSuccess, openResult.IsFailure ? openResult.Error.Message : string.Empty);

            using var reopened = openResult.Value;
            var loadedPayload = Assert.Single(reopened.PackageAssets);
            Assert.True(loadedPayload.Content.AsSpan().SequenceEqual(pngBytes));

            var report = preflight.Inspect(
                reopened.Session.CurrentSnapshot.Document,
                reopened.PackageAssets,
                reopened.LastManifest);
            Assert.False(report.HasMissingAssets);
            var assetItem = Assert.Single(report.Assets);
            Assert.Equal(ResourceAvailabilityStatus.Available, assetItem.Status);

            var firstPara = Assert.IsType<FlowParagraph>(reopened.Session.CurrentSnapshot.Document.Blocks[0]);
            var lineResult = layoutEngine.LayoutParagraph(firstPara, reopened.Session.CurrentSnapshot.Document.Styles);
            Assert.True(lineResult.IsSuccess, lineResult.IsFailure ? lineResult.Error.Message : string.Empty);
            Assert.Contains(lineResult.Value.Fragments, static f => f.Kind == LineFragmentKind.InlineImage);
            var imageFragment = lineResult.Value.Fragments.First(static f => f.Kind == LineFragmentKind.InlineImage);
            var hit = LineHitTester.HitTest(
                lineResult.Value,
                new PointPt(imageFragment.BoundsPt.Left + 2.0, imageFragment.BoundsPt.Top + 2.0));
            Assert.NotNull(hit);
            Assert.Equal(HitTestKind.InlineImage, hit.Kind);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Manifest_records_font_identification_without_embedding_and_preflight_blocks_unavailable_fonts()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;
        var projectStore = provider.GetRequiredService<IProjectStore>();
        var preflight = provider.GetRequiredService<IDocumentResourcePreflightService>();

        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_5_fonts_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "missing-fonts.psbook");

        try
        {
            var baseDoc = BookDocument.CreateEmpty("Missing Font Check");
            var missingMusicId = new FontProfileId("missing-psaltica-v1");
            var missingTextStyleId = new StyleId("text.missing_custom");

            var doc = baseDoc with
            {
                Styles = baseDoc.Styles with
                {
                    MusicStyles =
                    [
                        new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Missing Chant", missingMusicId, 24.0),
                    ],
                    TextStyles = baseDoc.Styles.TextStyles.Add(
                        new TextStyle(missingTextStyleId, "Missing Serif", "MissingCustomSerif_S055", 12.0)),
                },
                Blocks =
                [
                    new FlowParagraph(
                        baseDoc.Blocks[0].Id,
                        DocumentStyles.BuiltinParagraphStyleId,
                        inlines:
                        [
                            new NeumeCluster(InlineId.New(), baseDoc.MusicSections[0].Id, new SignId("neume.oligon"), musicFontProfileId: missingMusicId),
                            new TextRun(InlineId.New(), "Κύριε ἐλέησον", missingTextStyleId),
                        ]),
                ],
            };

            var saveResult = await projectStore.SavePackageAsync(
                filePath,
                doc,
                ImmutableArray<ProjectAssetPayload>.Empty,
                ImmutableArray<byte>.Empty,
                TestContext.Current.CancellationToken);
            Assert.True(saveResult.IsSuccess, saveResult.IsFailure ? saveResult.Error.Message : string.Empty);

            var manifest = saveResult.Value;
            var musicRef = Assert.Single(manifest.FontProfiles, p => p.ProfileId == missingMusicId);
            Assert.False(musicRef.Embedded);
            var textRef = Assert.Single(manifest.TextFonts, tf => tf.FontFamily == "MissingCustomSerif_S055");
            Assert.False(textRef.Embedded);

            var loaded = await projectStore.LoadPackageAsync(filePath, TestContext.Current.CancellationToken);
            Assert.True(loaded.IsSuccess);

            var report = preflight.Inspect(loaded.Value.Document, loaded.Value.Assets, loaded.Value.Manifest);
            Assert.True(report.HasMissingFonts);
            Assert.False(report.CanExportAsIdentical);
            Assert.Contains(report.Fonts, static f => f.IsMusicFont && f.Identifier == "missing-psaltica-v1" && f.Status != ResourceAvailabilityStatus.Available);
            Assert.Contains(report.Fonts, static f => !f.IsMusicFont && f.Identifier == "MissingCustomSerif_S055" && f.Status != ResourceAvailabilityStatus.Available);

            var exportCheck = preflight.ValidateForIdenticalExport(loaded.Value.Document, loaded.Value.Assets, loaded.Value.Manifest);
            Assert.True(exportCheck.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, exportCheck.Error.Code);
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
    public void Empty_font_resolver_reports_missing_ez_psaltica_and_blocks_identical_export()
    {
        var tempEmpty = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_5_empty_fonts_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempEmpty);

        try
        {
            using var emptyResolver = new DefaultFontResolver(new FontResolverOptions
            {
                ProfilesDirectory = tempEmpty,
                FontsDirectory = tempEmpty,
            });
            var preflight = new DocumentResourcePreflightService(emptyResolver);
            var doc = BookDocument.CreateEmpty("No EZ Fonts");

            var exportCheck = preflight.ValidateForIdenticalExport(doc);
            Assert.True(exportCheck.IsFailure);
            Assert.Equal(DiagnosticCodes.ExportBlockedMissingFont, exportCheck.Error.Code);
        }
        finally
        {
            Directory.Delete(tempEmpty, recursive: true);
        }
    }

    private static byte[] CreateRealPngBytes(int width, int height, SKColor fill)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(fill);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
