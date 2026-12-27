using Avalonia.Headless.XUnit;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class TableOfContentsDesktopTests
{
    [AvaloniaFact]
    public async Task New_project_with_toc_and_document_settings_toggle_renumbers_and_survives_save_reopen()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite-s073-dt-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var savePath = Path.Combine(tempDir, "toc-book.psbook");
            var fakeDialogs = new FakeFileDialogService
            {
                NextSavePath = savePath,
                NextOpenPath = savePath,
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
                // New Project with TOC enabled.
                vm.NewProjectIncludeToc = true;
                vm.NewDocumentCommand.Execute(null);

                Assert.True(vm.IsTocEnabled);
                Assert.IsType<TocBlock>(vm.ActiveSession!.CurrentSnapshot.Document.Blocks[0]);
                Assert.IsType<FlowParagraph>(
                    vm.ActiveSession.CurrentSnapshot.Document.Blocks.Single(b => b.Id == vm.ActiveSession.Caret.BlockId));

                // Add H1 on page 1, page break, H2 on page 2.
                Assert.True(vm.ActiveSession.InsertText("Chapter One").IsSuccess);
                vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading1ParagraphStyleId);
                var h1Id = vm.ActiveSession.ActiveParagraph!.Id;

                vm.InsertPageBreakCommand.Execute(null);
                Assert.True(vm.ActiveSession.InsertParagraphBreak().IsSuccess);
                Assert.True(vm.ActiveSession.InsertText("Section Two").IsSuccess);
                vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading2ParagraphStyleId);
                var h2Id = vm.ActiveSession.ActiveParagraph!.Id;

                await vm.ActivePagedLayoutCoordinator!.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.NotNull(vm.ActivePagedLayout);
                Assert.True(vm.ActivePagedLayout.TocConverged);
                Assert.Equal(2, vm.ActivePagedLayout.TocEntries.Length);
                Assert.Equal(1, vm.ActivePagedLayout.TocEntries.Single(e => e.TargetBlockId == h1Id).TargetPageNumber);
                Assert.Equal(2, vm.ActivePagedLayout.TocEntries.Single(e => e.TargetBlockId == h2Id).TargetPageNumber);
                Assert.False(vm.HasTocConvergenceWarning);

                // Insert a page break before H2 -> H2 renumbers to page 3 with same BlockId anchor.
                Assert.True(vm.ActiveSession.NavigateToBlock(h2Id));
                vm.InsertPageBreakCommand.Execute(null);
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.Equal(3, vm.ActivePagedLayout.TocEntries.Single(e => e.TargetBlockId == h2Id).TargetPageNumber);
                Assert.Contains(vm.ActivePagedLayout.TocEntries, e => e.TargetBlockId == h1Id);
                Assert.Contains(vm.ActivePagedLayout.TocEntries, e => e.TargetBlockId == h2Id);

                // Render TOC page cleanly to PNG.
                var rendered = vm.PagedSurfacePainter!.RenderPageToPng(
                    vm.ActivePagedLayout,
                    vm.ActivePagedLayout.Pages[0],
                    dpi: 72.0);
                Assert.True(rendered.IsSuccess);
                Assert.NotEmpty(rendered.Value);

                // Disable TOC via Document Settings toggle.
                vm.ToggleTocCommand.Execute(null);
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.False(vm.IsTocEnabled);
                Assert.Empty(vm.ActivePagedLayout.TocEntries);

                // Re-enable TOC, customize title and max heading level, then save and reopen.
                vm.ToggleTocCommand.Execute(null);
                vm.TocTitle = "Book Contents";
                vm.TocMaxHeadingLevel = 2;
                vm.TocIncludePageNumbers = true;
                vm.ApplyTocSettingsCommand.Execute(null);

                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
                Assert.True(vm.IsTocEnabled);
                Assert.Equal(2, vm.ActivePagedLayout.TocEntries.Length);

                await vm.SaveDocumentAsCommand.ExecuteAsync(null);
                Assert.True(File.Exists(savePath));

                await vm.OpenDocumentCommand.ExecuteAsync(null);
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

                Assert.True(vm.IsTocEnabled);
                Assert.Equal("Book Contents", vm.TocTitle);
                Assert.Equal(2, vm.TocMaxHeadingLevel);
                Assert.NotNull(vm.ActivePagedLayout);
                Assert.True(vm.ActivePagedLayout.TocConverged);
                Assert.Equal(2, vm.ActivePagedLayout.TocEntries.Length);
                Assert.Equal(1, vm.ActivePagedLayout.TocEntries.Single(e => e.TargetBlockId == h1Id).TargetPageNumber);
                Assert.Equal(3, vm.ActivePagedLayout.TocEntries.Single(e => e.TargetBlockId == h2Id).TargetPageNumber);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [AvaloniaFact]
    public async Task Forced_nonconvergence_surfaces_finite_warning_in_desktop_viewmodel()
    {
        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            services.AddSingleton<DocumentLayoutEngine>(sp => new DocumentLayoutEngine(
                sp.GetRequiredService<IFontResolver>(),
                sp.GetRequiredService<SingleLineLayoutEngine>(),
                maxTocIterations: 1));
            services.AddSingleton<ILayoutEngine>(static sp => sp.GetRequiredService<DocumentLayoutEngine>());
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewProjectIncludeToc = true;
            vm.NewDocumentCommand.Execute(null);
            Assert.True(vm.ActiveSession!.InsertText("First Heading").IsSuccess);
            vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading1ParagraphStyleId);
            vm.InsertPageBreakCommand.Execute(null);
            Assert.True(vm.ActiveSession.InsertParagraphBreak().IsSuccess);
            Assert.True(vm.ActiveSession.InsertText("Later Heading").IsSuccess);
            vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading1ParagraphStyleId);

            await vm.ActivePagedLayoutCoordinator!.WaitForIdleAsync(TestContext.Current.CancellationToken);

            Assert.NotNull(vm.ActivePagedLayout);
            Assert.False(vm.ActivePagedLayout.TocConverged);
            Assert.True(vm.HasTocConvergenceWarning);
            Assert.Contains(DiagnosticCodes.LayoutTocNonConvergence, vm.TocWarningMessage, StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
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
