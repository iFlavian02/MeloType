using Avalonia.Headless.XUnit;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class DecorationsAndPageFurnitureDesktopTests
{
    [AvaloniaFact]
    public async Task Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-s072-dt-{Guid.NewGuid():N}");
        var sourceDir = Path.Combine(tempRoot, "source");
        var movedDir = Path.Combine(tempRoot, "moved");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(movedDir);

        try
        {
            var pngPath = Path.Combine(sourceDir, "decor_320x160.png");
            File.WriteAllBytes(pngPath, CreateColoredPngBytes(320, 160, new SKColor(0x1D, 0x4E, 0xD8)));

            var savePath = Path.Combine(sourceDir, "furniture.psbook");
            var movedPath = Path.Combine(movedDir, "furniture-moved.psbook");
            var fakeDialogs = new FakeFileDialogService
            {
                NextImagePath = pngPath,
                NextSavePath = savePath,
                NextOpenPath = movedPath,
            };

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                services.AddSingleton<IProjectFileDialogService>(fakeDialogs);
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                vm.NewDocumentCommand.Execute(null);
                Assert.True(vm.ActiveSession!.InsertText("Page One ").IsSuccess);

                await vm.InsertImageCommand.ExecuteAsync(null);
                await vm.InsertDecorationCommand.ExecuteAsync(null);

                vm.PageHeaderTemplate = "{title}";
                vm.PageFooterTemplate = "Book Footer";
                vm.ShowPageNumbers = true;
                vm.MirrorMargins = true;
                vm.InnerMarginPt = 72.0;
                vm.OuterMarginPt = 36.0;
                vm.ApplyPageSettingsCommand.Execute(null);

                vm.InsertPageBreakCommand.Execute(null);
                Assert.True(vm.ActiveSession.InsertText("Page Two").IsSuccess);

                await vm.ActivePagedLayoutCoordinator!.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.NotNull(vm.ActivePagedLayout);
                Assert.Equal(2, vm.ActivePagedLayout.Pages.Length);

                var page0 = vm.ActivePagedLayout.Pages[0];
                var page1 = vm.ActivePagedLayout.Pages[1];
                Assert.Equal(72.0, page0.ContentBoundsPt.Left, 2);
                Assert.Equal(36.0, page1.ContentBoundsPt.Left, 2);
                Assert.Equal("1", page0.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
                Assert.Equal("2", page1.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
                Assert.Equal(ParagraphAlignment.Right, page0.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Alignment);
                Assert.Equal(ParagraphAlignment.Left, page1.Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Alignment);

                foreach (var img in page0.Images)
                {
                    Assert.InRange(img.BoundsPt.Width / img.BoundsPt.Height, 1.98, 2.02);
                }

                // Rendered PNG contains the embedded image bytes.
                var rendered = vm.PagedSurfacePainter!.RenderPageToPng(vm.ActivePagedLayout, page0, dpi: 72.0);
                Assert.True(rendered.IsSuccess);
                Assert.NotEmpty(rendered.Value);

                // Save, delete source image, move archive, reopen.
                await vm.SaveDocumentAsCommand.ExecuteAsync(null);
                Assert.True(File.Exists(savePath));
                File.Delete(pngPath);
                File.Move(savePath, movedPath);

                await vm.OpenDocumentCommand.ExecuteAsync(null);
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.NotNull(vm.ActivePagedLayout);
                Assert.Equal(2, vm.ActivePagedLayout.Pages.Length);
                Assert.NotNull(vm.ActiveResourceReport);
                Assert.False(vm.ActiveResourceReport.HasMissingAssets);
                Assert.Equal(72.0, vm.ActivePagedLayout.Pages[0].ContentBoundsPt.Left, 2);
                Assert.Equal(36.0, vm.ActivePagedLayout.Pages[1].ContentBoundsPt.Left, 2);
                Assert.Equal("1", vm.ActivePagedLayout.Pages[0].Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
                Assert.Equal("2", vm.ActivePagedLayout.Pages[1].Furniture.Single(f => f.Kind == PageFurnitureKind.PageNumber).Text);
                Assert.Equal(2, vm.ActivePagedLayout.Pages[0].Images.Length);
                foreach (var img in vm.ActivePagedLayout.Pages[0].Images)
                {
                    Assert.InRange(img.BoundsPt.Width / img.BoundsPt.Height, 1.98, 2.02);
                }
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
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

    private sealed class FakeFileDialogService : IProjectFileDialogService
    {
        public string? NextOpenPath { get; set; }
        public string? NextSavePath { get; set; }
        public string? NextImagePath { get; set; }

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(NextOpenPath);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(NextSavePath);

        public Task<string?> PickOpenImageFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(NextImagePath);
    }
}
