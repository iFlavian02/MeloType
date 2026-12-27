using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class AutosaveAndRecoveryDesktopTests
{
    [AvaloniaFact]
    public async Task Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_desktop_s05_4_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        var projectPath = Path.Combine(tempDir, "chant.psbook");
        Directory.CreateDirectory(tempDir);

        try
        {
            var dialogStub1 = new QueuedProjectFileDialogService();
            byte[] savedBytesBeforeCrash;
            DocumentRevision crashedRevision;

            // Session 1: Create, Save, edit neumes, wait for background autosave, close without saving
            using (var provider1 = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub1);
                services.AddSingleton(new RecoveryStoreOptions(recoveryDir));
                services.AddSingleton<IRecoveryStore, LocalRecoveryStore>();
                services.AddSingleton(new AutosaveOptions(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));
            }))
            {
                var window1 = provider1.GetRequiredService<MainWindow>();
                var vm1 = Assert.IsType<MainViewModel>(window1.DataContext);
                window1.Show();

                try
                {
                    vm1.NewDocumentCommand.Execute(null);
                    dialogStub1.EnqueueSaveResult(projectPath);
                    await vm1.SaveDocumentCommand.ExecuteAsync(null);
                    savedBytesBeforeCrash = await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken);

                    Assert.True(vm1.ActiveInputController!.HandleKeyDown(
                        new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(vm1.ActiveInputController!.HandleKeyDown(
                        new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(vm1.ActiveInputController!.HandleKeyDown(
                        new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
                    Assert.True(vm1.ActiveInputController!.HandleKeyDown(
                        new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);

                    await vm1.ActiveAutosaveCoordinator!.WaitForIdleAsync(TestContext.Current.CancellationToken);
                    crashedRevision = vm1.ActiveSession!.DocumentRevision;
                }
                finally
                {
                    window1.Close();
                }
            }

            // Session 2: Restart MainWindow -> RecoveryBanner is visible; Recover restores edits without touching original file
            var dialogStub2 = new QueuedProjectFileDialogService();
            using (var provider2 = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub2);
                services.AddSingleton(new RecoveryStoreOptions(recoveryDir));
                services.AddSingleton<IRecoveryStore, LocalRecoveryStore>();
                services.AddSingleton(new AutosaveOptions(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));
            }))
            {
                var window2 = provider2.GetRequiredService<MainWindow>();
                var vm2 = Assert.IsType<MainViewModel>(window2.DataContext);
                window2.Show();

                try
                {
                    await vm2.CheckForRecoveryAsync(TestContext.Current.CancellationToken);

                    var banner = window2.FindControl<Border>("RecoveryBanner");
                    Assert.NotNull(banner);
                    Assert.True(vm2.HasPendingRecovery);
                    Assert.True(banner.IsVisible);

                    await vm2.RecoverPendingSnapshotCommand.ExecuteAsync(null);

                    Assert.False(vm2.HasPendingRecovery);
                    Assert.True(vm2.HasOpenDocument);
                    Assert.True(vm2.IsDirty);
                    Assert.Equal(crashedRevision.Value, vm2.DocumentRevision);
                    Assert.Equal(Path.GetFullPath(projectPath), vm2.CurrentFilePath);
                    var para = Assert.IsType<FlowParagraph>(vm2.ActiveSession!.CurrentSnapshot.Document.Blocks[0]);
                    Assert.Equal(2, para.Inlines.Length);

                    // Original file on disk must still be untouched until manual save
                    Assert.Equal(savedBytesBeforeCrash, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));

                    // Manual save writes changes to original file and clears recovery snapshot
                    await vm2.SaveDocumentCommand.ExecuteAsync(null);
                    Assert.False(vm2.IsDirty);
                    Assert.NotEqual(savedBytesBeforeCrash, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));

                    await vm2.CheckForRecoveryAsync(TestContext.Current.CancellationToken);
                    Assert.False(vm2.HasPendingRecovery);
                }
                finally
                {
                    window2.Close();
                }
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
    public async Task Startup_prunes_stale_autosave_when_newer_manual_save_exists_on_disk()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_desktop_s05_4_stale_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        var projectPath = Path.Combine(tempDir, "chant.psbook");
        Directory.CreateDirectory(tempDir);

        try
        {
            var t0 = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
            var t1Autosave = t0.AddMinutes(1);
            var t2ManualSave = t0.AddMinutes(5);

            using var seedProvider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = seedProvider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = seedProvider.GetRequiredService<IFontResolver>();
            var logger = seedProvider.GetRequiredService<IOperationLogger>();
            var projectStore = new PsbookProjectStore(catalogProvider, fontResolver, logger);

            var doc = BookDocument.CreateEmpty("Manual Base");
            Assert.True((await projectStore.SavePackageAsync(projectPath, doc, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            File.SetLastWriteTimeUtc(projectPath, t0.UtcDateTime);

            var oldRecoveryStore = LocalRecoveryStore.CreateWithClock(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance,
                new RecoveryStoreOptions(recoveryDir),
                () => t1Autosave);

            var staleSession = new SessionId("ses_desktop_stale");
            Assert.True((await oldRecoveryStore.SaveSnapshotAsync(
                new RecoveryWriteRequest(
                    staleSession.Value,
                    staleSession,
                    doc with { Metadata = doc.Metadata with { Title = "Stale Autosave" } },
                    new DocumentRevision(2),
                    DocumentRevision.Initial,
                    projectPath,
                    t0,
                    t0),
                TestContext.Current.CancellationToken)).IsSuccess);

            // Newer manual save on disk
            var newerDoc = doc with { Metadata = doc.Metadata with { Title = "Newer Manual Save" } };
            Assert.True((await projectStore.SavePackageAsync(projectPath, newerDoc, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            File.SetLastWriteTimeUtc(projectPath, t2ManualSave.UtcDateTime);
            var newerBytes = await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken);

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton(new RecoveryStoreOptions(recoveryDir));
                services.AddSingleton<IRecoveryStore, LocalRecoveryStore>();
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                await vm.CheckForRecoveryAsync(TestContext.Current.CancellationToken);

                Assert.False(vm.HasPendingRecovery);
                Assert.Equal(0, vm.PendingRecoveryCount);
                Assert.Equal(newerBytes, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));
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

    private sealed class QueuedProjectFileDialogService : IProjectFileDialogService
    {
        private readonly Queue<string?> _openResults = new();
        private readonly Queue<string?> _saveResults = new();

        public void EnqueueSaveResult(string? path) => _saveResults.Enqueue(path);

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_openResults.Count > 0 ? _openResults.Dequeue() : null);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_saveResults.Count > 0 ? _saveResults.Dequeue() : null);
    }
}
