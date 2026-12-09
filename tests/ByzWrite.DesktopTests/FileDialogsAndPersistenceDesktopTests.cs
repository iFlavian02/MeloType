using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class FileDialogsAndPersistenceDesktopTests
{
    [AvaloniaFact]
    public async Task Open_Save_and_SaveAs_commands_integrate_file_dialogs_with_MainWindow_and_MainViewModel()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_desktop_s05_2_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var pathA = Path.Combine(tempDir, "first-chant.psbook");
        var pathB = Path.Combine(tempDir, "second-chant.psbook");

        try
        {
            var dialogStub = new QueuedProjectFileDialogService();
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
            });

            var window = provider.GetRequiredService<MainWindow>();
            var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                var openMenu = window.FindControl<MenuItem>("MenuFileOpenItem");
                var saveMenu = window.FindControl<MenuItem>("MenuFileSaveItem");
                var saveAsMenu = window.FindControl<MenuItem>("MenuFileSaveAsItem");
                Assert.NotNull(openMenu);
                Assert.NotNull(saveMenu);
                Assert.NotNull(saveAsMenu);
                Assert.True(openMenu.IsEnabled);
                Assert.False(saveMenu.IsEnabled);
                Assert.False(saveAsMenu.IsEnabled);

                // 1. New document + edit
                viewModel.NewDocumentCommand.Execute(null);
                Assert.True(viewModel.HasOpenDocument);
                Assert.True(saveMenu.IsEnabled);
                Assert.True(saveAsMenu.IsEnabled);

                var initialSessionId = viewModel.ActiveSessionId;
                var docIdA = viewModel.ActiveDocumentId;
                Assert.NotNull(initialSessionId);
                Assert.NotNull(docIdA);
                Assert.NotEqual(docIdA.Value.Value, initialSessionId.Value.Value);

                Assert.True(viewModel.ActiveInputController!.HandleKeyDown(
                    new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
                Assert.True(viewModel.IsDirty);

                // 2. First Save prompts Save dialog once
                dialogStub.EnqueueSaveResult(pathA);
                await viewModel.SaveDocumentCommand.ExecuteAsync(null);

                Assert.Equal(1, dialogStub.SavePickCount);
                Assert.Equal(Path.GetFullPath(pathA), viewModel.CurrentFilePath);
                Assert.False(viewModel.IsDirty);
                Assert.Contains("first-chant.psbook", viewModel.WindowTitle, StringComparison.Ordinal);

                // 3. Edit again -> dirty indicator '*', Save overwrites directly without prompting dialog
                Assert.True(viewModel.ActiveInputController!.HandleKeyDown(
                    new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
                Assert.True(viewModel.IsDirty);
                Assert.Contains("*", viewModel.WindowTitle, StringComparison.Ordinal);

                await viewModel.SaveDocumentCommand.ExecuteAsync(null);
                Assert.Equal(1, dialogStub.SavePickCount);
                Assert.False(viewModel.IsDirty);

                // 4. Save As -> independent copy with new DocumentId and unchanged SessionId
                dialogStub.EnqueueSaveResult(pathB);
                await viewModel.SaveDocumentAsCommand.ExecuteAsync(null);

                Assert.Equal(2, dialogStub.SavePickCount);
                Assert.Equal(Path.GetFullPath(pathB), viewModel.CurrentFilePath);
                Assert.Equal(initialSessionId, viewModel.ActiveSessionId);
                Assert.NotEqual(docIdA, viewModel.ActiveDocumentId);
                Assert.False(viewModel.IsDirty);

                // 5. Open original pathA -> loads original DocumentId with a fresh SessionId
                dialogStub.EnqueueOpenResult(pathA);
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);

                Assert.Equal(1, dialogStub.OpenPickCount);
                Assert.Equal(Path.GetFullPath(pathA), viewModel.CurrentFilePath);
                Assert.Equal(docIdA, viewModel.ActiveDocumentId);
                Assert.NotEqual(initialSessionId, viewModel.ActiveSessionId);
                Assert.False(viewModel.IsDirty);
                Assert.False(viewModel.HasFeedback);

                // 6. Cancelled Open dialog is a clean no-op
                dialogStub.EnqueueOpenResult(null);
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);
                Assert.Equal(docIdA, viewModel.ActiveDocumentId);
                Assert.False(viewModel.HasFeedback);

                // 7. Missing file Open shows feedback without closing current document
                dialogStub.EnqueueOpenResult(Path.Combine(tempDir, "missing.psbook"));
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);
                Assert.True(viewModel.HasFeedback);
                Assert.True(viewModel.HasOpenDocument);
                Assert.Equal(docIdA, viewModel.ActiveDocumentId);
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

        public int OpenPickCount { get; private set; }
        public int SavePickCount { get; private set; }

        public void EnqueueOpenResult(string? path) => _openResults.Enqueue(path);

        public void EnqueueSaveResult(string? path) => _saveResults.Enqueue(path);

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
        {
            OpenPickCount++;
            return Task.FromResult(_openResults.Count > 0 ? _openResults.Dequeue() : null);
        }

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
        {
            SavePickCount++;
            return Task.FromResult(_saveResults.Count > 0 ? _saveResults.Dequeue() : null);
        }
    }
}
