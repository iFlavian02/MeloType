using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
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
                    new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                Assert.True(viewModel.ActiveInputController!.HandleKeyDown(
                    new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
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
                    new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
                Assert.True(viewModel.ActiveInputController!.HandleKeyDown(
                    new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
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

    [AvaloniaFact]
    public async Task Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_desktop_s05_3_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var legacyPath = Path.Combine(tempDir, "old-chant.psbook");
        var futurePath = Path.Combine(tempDir, "future-chant.psbook");
        var incompletePath = Path.Combine(tempDir, "incomplete-chant.psbook");
        var migratedSavePath = Path.Combine(tempDir, "old-chant-v1.psbook");

        try
        {
            CreateLegacyV09File(legacyPath);
            CreateFutureV2File(futurePath);
            CreateIncompleteArchiveFile(incompletePath);
            var originalLegacyBytes = await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken);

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
                // Start with an open valid document to verify failed opens do not clobber it
                viewModel.NewDocumentCommand.Execute(null);
                var initialDocId = viewModel.ActiveDocumentId;
                Assert.NotNull(initialDocId);

                var migrateButton = window.FindControl<Button>("MigrateLegacyFileButton");
                Assert.NotNull(migrateButton);
                Assert.False(viewModel.HasPendingLegacyMigration);

                // 1. Future version produces PKG_FUTURE_VERSION feedback and keeps current document
                dialogStub.EnqueueOpenResult(futurePath);
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);
                Assert.True(viewModel.HasFeedback);
                Assert.Contains(DiagnosticCodes.PackageFutureVersion, viewModel.FeedbackMessage, StringComparison.Ordinal);
                Assert.False(viewModel.HasPendingLegacyMigration);
                Assert.Equal(initialDocId, viewModel.ActiveDocumentId);

                // 2. Incomplete archive produces PKG_MISSING_ENTRY feedback
                dialogStub.EnqueueOpenResult(incompletePath);
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);
                Assert.True(viewModel.HasFeedback);
                Assert.Contains(DiagnosticCodes.PackageMissingEntry, viewModel.FeedbackMessage, StringComparison.Ordinal);
                Assert.False(viewModel.HasPendingLegacyMigration);
                Assert.Equal(initialDocId, viewModel.ActiveDocumentId);

                // 3. Legacy v0.9.0 produces PKG_MIGRATION_REQUIRED and exposes MigrateLegacyFileButton
                dialogStub.EnqueueOpenResult(legacyPath);
                await viewModel.OpenDocumentCommand.ExecuteAsync(null);
                Assert.True(viewModel.HasFeedback);
                Assert.Contains(DiagnosticCodes.PackageMigrationRequired, viewModel.FeedbackMessage, StringComparison.Ordinal);
                Assert.True(viewModel.HasPendingLegacyMigration);
                Assert.True(migrateButton.IsVisible);
                Assert.Equal(initialDocId, viewModel.ActiveDocumentId);

                // 4. Explicit migration loads in memory and Save routes to Save As without overwriting original
                await viewModel.MigratePendingLegacyDocumentCommand.ExecuteAsync(null);
                Assert.False(viewModel.HasPendingLegacyMigration);
                Assert.True(viewModel.HasOpenDocument);
                Assert.NotEqual(initialDocId, viewModel.ActiveDocumentId);
                Assert.Null(viewModel.CurrentFilePath);
                Assert.True(viewModel.IsDirty);
                Assert.True(viewModel.ActiveWorkspace!.WasMigrated);
                Assert.True(viewModel.ActiveWorkspace.RequiresSaveAs);

                dialogStub.EnqueueSaveResult(migratedSavePath);
                await viewModel.SaveDocumentCommand.ExecuteAsync(null);
                Assert.Equal(1, dialogStub.SavePickCount);
                Assert.Equal(Path.GetFullPath(migratedSavePath), viewModel.CurrentFilePath);
                Assert.False(viewModel.IsDirty);
                Assert.Equal(originalLegacyBytes, await File.ReadAllBytesAsync(legacyPath, TestContext.Current.CancellationToken));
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

    private static void CreateLegacyV09File(string path)
    {
        var manifestJson = """
        {
          "schemaVersion": "0.9.0",
          "documentSchemaVersion": "0.9.0",
          "documentId": "doc_desktop_legacy",
          "documentPath": "document.json",
          "catalogId": "byzwrite-modern-byzantine",
          "catalogVersion": "1.0.0",
          "fontProfiles": [],
          "assets": []
        }
        """;
        var docJson = """
        {
          "schemaVersion": "0.9.0",
          "documentId": "doc_desktop_legacy",
          "metadata": { "title": "Desktop Legacy", "primaryLanguage": "ro" },
          "pageSettings": { "widthPt": 595.28, "heightPt": 841.89, "marginPt": 56.69 },
          "styles": {
            "defaultParagraphStyleId": "para.body",
            "defaultTextStyleId": "text.body",
            "defaultMusicStyleId": "music.default",
            "paragraphStyles": [{ "id": "para.body", "name": "Body", "alignment": "Left", "lineHeightMultiplier": 1.35, "spaceBeforePt": 0, "spaceAfterPt": 6, "firstLineIndentPt": 0, "defaultTextStyleId": "text.body", "defaultMusicStyleId": "music.default" }],
            "textStyles": [{ "id": "text.body", "name": "Body Text", "fontFamily": "Noto Serif", "fontSizePt": 11, "colorHex": "#1A1A1A", "isBold": false, "isItalic": false, "isUnderline": false, "language": "ro" }],
            "musicStyles": [{ "id": "music.default", "name": "Default", "fontProfileId": "ez-psaltica", "fontSizePt": 24, "primaryColorHex": "#111111", "rubricColorHex": "#B3261E", "clusterGapEm": 0.25, "lyricsTextStyleId": "text.body" }]
          },
          "musicSections": [],
          "blocks": [{ "kind": "FlowParagraph", "id": "blk_1", "paragraphStyleId": "para.body", "inlines": [] }],
          "assets": []
        }
        """;

        using var fs = File.Create(path);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false);
        WriteText(zip, "manifest.json", manifestJson);
        WriteText(zip, "document.json", docJson);
    }

    private static void CreateFutureV2File(string path)
    {
        var manifestJson = new JsonObject
        {
            ["schemaVersion"] = "2.0.0",
            ["documentSchemaVersion"] = "2.0.0",
            ["documentId"] = "doc_future",
            ["documentEntryPath"] = "document.json",
            ["notationCatalogId"] = "byzwrite-modern-byzantine",
            ["notationCatalogVersion"] = "1.0.0",
            ["fontProfiles"] = new JsonArray(),
            ["assets"] = new JsonArray(),
        };

        using var fs = File.Create(path);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false);
        WriteText(zip, "manifest.json", manifestJson.ToJsonString());
        WriteText(zip, "document.json", "{}");
    }

    private static void CreateIncompleteArchiveFile(string path)
    {
        var manifest = new ProjectManifest(
            ContractVersions.ProjectPackageFormatVersion,
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_incomplete"),
            ProjectPackagePath.DocumentEntryName,
            "byzwrite-modern-byzantine",
            "1.0.0");

        using var fs = File.Create(path);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false);
        WriteText(zip, "manifest.json", ProjectManifestJsonCodec.Serialize(manifest));
    }

    private static void WriteText(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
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
