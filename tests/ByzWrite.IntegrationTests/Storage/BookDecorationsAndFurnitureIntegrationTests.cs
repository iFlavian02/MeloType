using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Pagination;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class BookDecorationsAndFurnitureIntegrationTests
{
    [Fact]
    public async Task Save_move_and_reopen_book_with_decoration_and_inline_image_preserves_aspect_odd_even_geometry_and_running_numbers()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-s072-{Guid.NewGuid():N}");
        var sourceDir = Path.Combine(tempRoot, "source");
        var movedDir = Path.Combine(tempRoot, "moved");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(movedDir);

        try
        {
            var pngPath = Path.Combine(sourceDir, "vignette_2to1.png");
            File.WriteAllBytes(pngPath, CreateColoredPngBytes(320, 160, new SKColor(0x99, 0x1B, 0x1B)));

            using var provider = CompositionRoot.BuildServiceProvider();
            var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;
            var store = provider.GetRequiredService<IProjectStore>();
            var imageLoader = provider.GetRequiredService<IImageAssetLoader>();
            var layoutEngine = provider.GetRequiredService<DocumentLayoutEngine>();
            var preflight = provider.GetRequiredService<IDocumentResourcePreflightService>();
            var renderer = provider.GetRequiredService<SkiaDisplayListRenderer>();

            using var workspace = ProjectDocumentWorkspace.CreateNew("Anastasimatarion", catalog);
            var session = workspace.Session;

            var pageSettings = new PageSettings(
                widthPt: PageSettings.DefaultA4WidthPt,
                heightPt: PageSettings.DefaultA4HeightPt,
                topMarginPt: 56.69,
                bottomMarginPt: 56.69,
                innerMarginPt: 72.0,
                outerMarginPt: 36.0,
                mirrorMargins: true,
                headerTemplate: "{title} - {chapter}",
                footerTemplate: "Chant Book",
                showPageNumbers: true);
            Assert.True(session.UpdatePageSettings(pageSettings).IsSuccess);

            Assert.True(session.InsertText("Opening line ").IsSuccess);
            var inlineAsset = workspace.ImportImageFromFile(pngPath, imageLoader, insertAsDecorationBlock: false);
            Assert.True(inlineAsset.IsSuccess);
            Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
            var decorAsset = workspace.ImportImageFromFile(pngPath, imageLoader, insertAsDecorationBlock: true);
            Assert.True(decorAsset.IsSuccess);
            Assert.Equal(inlineAsset.Value.Id, decorAsset.Value.Id);

            Assert.True(session.InsertPageBreak().IsSuccess);
            Assert.True(session.InsertText("Even page body text").IsSuccess);

            Assert.True(session.InsertChapterBreak("Matins", ChapterPagePolicy.NextPage).IsSuccess);
            Assert.True(session.InsertText("Third page matins text").IsSuccess);

            var originalBookPath = Path.Combine(sourceDir, "book.psbook");
            var saveResult = await workspace.SaveAsAsync(originalBookPath, store, TestContext.Current.CancellationToken);
            Assert.True(saveResult.IsSuccess);

            // Delete original image and move package to a separate directory.
            File.Delete(pngPath);
            var movedBookPath = Path.Combine(movedDir, "book-moved.psbook");
            File.Move(originalBookPath, movedBookPath);

            var reopenResult = await ProjectDocumentWorkspace.OpenAsync(
                movedBookPath,
                store,
                catalog,
                ProjectLoadOptions.Default,
                TestContext.Current.CancellationToken);
            Assert.True(reopenResult.IsSuccess);

            using var reopened = reopenResult.Value;
            var reopenedDoc = reopened.Session.CurrentSnapshot.Document;

            // Asset availability after move.
            var report = preflight.Inspect(reopenedDoc, reopened.PackageAssets, reopened.LastManifest);
            Assert.False(report.HasMissingAssets);
            Assert.Contains(report.Assets, a => a.AssetId == inlineAsset.Value.Id && a.Status == ResourceAvailabilityStatus.Available);

            // Aspect ratio retained on both DecorationBlock and InlineImage (320x160 -> 2:1).
            var decor = reopenedDoc.Blocks.OfType<DecorationBlock>().Single();
            var inlineImg = reopenedDoc.Blocks.OfType<FlowParagraph>().SelectMany(p => p.Inlines).OfType<InlineImage>().Single();
            Assert.InRange(decor.WidthPt / decor.HeightPt, 1.98, 2.02);
            Assert.InRange(inlineImg.WidthPt / inlineImg.HeightPt, 1.98, 2.02);

            // Layout geometry checks across 3 pages (odd, even, odd).
            var layoutResult = layoutEngine.Layout(
                reopened.Session.CurrentSnapshot,
                reopenedDoc.PageSettings,
                TestContext.Current.CancellationToken);
            Assert.True(layoutResult.IsSuccess);
            var layout = layoutResult.Value;
            Assert.Equal(3, layout.Pages.Length);

            var p0 = layout.Pages[0];
            var p1 = layout.Pages[1];
            var p2 = layout.Pages[2];

            // Odd/even mirrored margins: inner=72 on recto (0,2), outer=36 on verso (1).
            Assert.Equal(72.0, p0.ContentBoundsPt.Left, 2);
            Assert.Equal(36.0, p1.ContentBoundsPt.Left, 2);
            Assert.Equal(72.0, p2.ContentBoundsPt.Left, 2);
            Assert.Equal(p0.ContentBoundsPt.Width, p1.ContentBoundsPt.Width, 2);
            Assert.Equal(p0.ContentBoundsPt.Width, p2.ContentBoundsPt.Width, 2);

            // Running page numbers and headers.
            Assert.Equal("1", p0.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
            Assert.Equal("2", p1.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
            Assert.Equal("3", p2.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
            Assert.Equal(ParagraphAlignment.Right, p0.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Alignment);
            Assert.Equal(ParagraphAlignment.Left, p1.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Alignment);
            Assert.Equal(ParagraphAlignment.Right, p2.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Alignment);
            Assert.Contains("Matins", p2.Furniture.Single(f => f.Kind == PageFurnitureKind.Header).Text, StringComparison.Ordinal);
            Assert.Contains("Anastasimatarion", p0.Furniture.Single(f => f.Kind == PageFurnitureKind.Header).Text, StringComparison.Ordinal);

            // No clipped content and no text wrapping around DecorationBlock.
            foreach (var page in layout.Pages)
            {
                var header = page.Furniture.Single(f => f.Kind == PageFurnitureKind.Header);
                var footer = page.Furniture.Single(f => f.Kind == PageFurnitureKind.Footer);
                var pageNum = page.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber);

                Assert.True(header.BoundsPt.Top >= 0.0);
                Assert.True(header.BoundsPt.Bottom <= page.ContentBoundsPt.Top + 0.01);
                Assert.True(footer.BoundsPt.Top >= page.ContentBoundsPt.Bottom - 0.01);
                Assert.True(footer.BoundsPt.Bottom <= page.SizePt.Height + 0.01);
                Assert.True(pageNum.BoundsPt.Top >= page.ContentBoundsPt.Bottom - 0.01);
                Assert.True(pageNum.BoundsPt.Bottom <= page.SizePt.Height + 0.01);

                foreach (var line in page.Lines)
                {
                    Assert.True(line.BoundsPt.Top >= page.ContentBoundsPt.Top - 0.01);
                    Assert.True(line.BoundsPt.Bottom <= page.ContentBoundsPt.Bottom + 0.01);
                }

                foreach (var decImg in page.Images.Where(i => i.Kind == DisplayImageKind.DecorationBlock))
                {
                    Assert.True(decImg.BoundsPt.Top >= page.ContentBoundsPt.Top - 0.01);
                    Assert.True(decImg.BoundsPt.Bottom <= page.ContentBoundsPt.Bottom + 0.01);
                    foreach (var line in page.Lines)
                    {
                        var overlapsVertically = line.BoundsPt.Bottom > decImg.BoundsPt.Top + 0.1 &&
                                                 line.BoundsPt.Top < decImg.BoundsPt.Bottom - 0.1;
                        Assert.False(overlapsVertically, "Body line must not wrap around or overlap a DecorationBlock.");
                    }
                }
            }

            // InlineImage row honors image height.
            var inlineImgCmd = Assert.Single(p0.Images, i => i.Kind == DisplayImageKind.InlineImage);
            Assert.True(p0.Lines[0].BoundsPt.Height >= inlineImgCmd.BoundsPt.Height - 0.5);

            // Rendering with real decoded image differs from placeholder rendering.
            var assetPayload = reopened.PackageAssets.Single(a => a.AssetId == inlineAsset.Value.Id);
            using var skData = SKData.CreateCopy(assetPayload.Content.AsSpan());
            using var skImage = SKImage.FromEncodedData(skData);
            Assert.NotNull(skImage);

            var withImagePng = renderer.RenderPageToPng(p0, dpi: 72.0, imageResolver: id => id == assetPayload.AssetId ? skImage : null);
            var placeholderPng = renderer.RenderPageToPng(p0, dpi: 72.0, imageResolver: null);
            Assert.True(withImagePng.IsSuccess);
            Assert.True(placeholderPng.IsSuccess);
            Assert.False(withImagePng.Value.AsSpan().SequenceEqual(placeholderPng.Value.AsSpan()));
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
    public void Tight_margins_reserve_space_for_running_header_and_footer_without_clipping()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var catalog = provider.GetRequiredService<INotationCatalogProvider>().LoadCatalog().Value;
        var layoutEngine = provider.GetRequiredService<DocumentLayoutEngine>();

        var tightSettings = new PageSettings(
            widthPt: 400.0,
            heightPt: 260.0,
            topMarginPt: 8.0,
            bottomMarginPt: 8.0,
            innerMarginPt: 24.0,
            outerMarginPt: 24.0,
            mirrorMargins: false,
            headerTemplate: "Header {page}/{pages}",
            footerTemplate: "Footer",
            showPageNumbers: true);

        var doc = BookDocument.CreateBook("Tight Margins") with { PageSettings = tightSettings };
        using var session = new EditorSession(doc, catalog);
        Assert.True(session.InsertText("Body content inside reserved printable area.").IsSuccess);

        var layoutResult = layoutEngine.Layout(session.CurrentSnapshot, tightSettings, TestContext.Current.CancellationToken);
        Assert.True(layoutResult.IsSuccess);

        var page = layoutResult.Value.Pages[0];
        Assert.True(page.ContentBoundsPt.Top > tightSettings.TopMarginPt);
        Assert.True(page.ContentBoundsPt.Bottom < tightSettings.HeightPt - tightSettings.BottomMarginPt);

        var header = page.Furniture.Single(f => f.Kind == PageFurnitureKind.Header);
        var footer = page.Furniture.Single(f => f.Kind == PageFurnitureKind.Footer);
        Assert.Equal("Header 1/1", header.Text);
        Assert.True(header.BoundsPt.Top >= 0.0);
        Assert.True(header.BoundsPt.Bottom <= page.ContentBoundsPt.Top + 0.01);
        Assert.True(footer.BoundsPt.Top >= page.ContentBoundsPt.Bottom - 0.01);
        Assert.True(footer.BoundsPt.Bottom <= page.SizePt.Height + 0.01);
        Assert.True(page.Lines[0].BoundsPt.Top >= page.ContentBoundsPt.Top - 0.01);
    }

    private static byte[] CreateColoredPngBytes(int width, int height, SKColor color)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(color);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
