using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Storage;

public sealed class LocalRecoveryStoreTests
{
    [Fact]
    public async Task Forced_close_after_autosave_recovers_edits_and_assets_without_overwriting_original()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_rec_crash_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        var projectPath = Path.Combine(tempDir, "chant.psbook");
        Directory.CreateDirectory(tempDir);

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();
            var catalog = catalogProvider.LoadCatalog().Value;

            var t0 = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
            var projectStore = new PsbookProjectStore(catalogProvider, fontResolver, logger);
            var recoveryStore = LocalRecoveryStore.CreateWithClock(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance,
                new RecoveryStoreOptions(recoveryDir),
                () => t0.AddMinutes(2));

            var assetId = new AssetId("ast_icon");
            var assetBytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
            var initialDoc = BookDocument.CreateEmpty("Original Book") with
            {
                Assets = [new AssetReference(assetId, AssetKind.Image, "assets/icon.png", "image/png", null, assetBytes.Length, "Icon")],
            };
            var payload = ProjectAssetPayload.Create(assetId, "assets/icon.png", "image/png", assetBytes);

            string crashedSessionId;
            DocumentRevision crashedRevision;
            byte[] originalBytesBeforeCrash;

            // Session 1: Save original, edit neume + lyrics, let autosave write, then dispose without manual save (crash)
            using (var ws1 = ProjectDocumentWorkspace.CreateForDocument(initialDoc, catalog, null, [payload]))
            {
                Assert.True((await ws1.SaveAsAsync(projectPath, projectStore, TestContext.Current.CancellationToken)).IsSuccess);
                originalBytesBeforeCrash = await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken);

                using var coordinator = new AutosaveCoordinator(
                    ws1,
                    recoveryStore,
                    logger,
                    new AutosaveOptions(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));

                var input = new EditorInputController(ws1.Session, isMacOs: false);
                Assert.True(input.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                Assert.True(input.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                ws1.Session.SwitchMode(EditorMode.Lyrics);
                Assert.True(input.HandleTextInput(new EditorTextInputEvent("A")).Handled);
                Assert.True(ws1.Session.CommitLyrics().IsSuccess);

                await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
                crashedSessionId = ws1.SessionId.Value;
                crashedRevision = ws1.Session.DocumentRevision;
            }

            // Original file on disk must remain untouched
            Assert.Equal(originalBytesBeforeCrash, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));

            // Session 2 (restart): ListSnapshots finds actionable NewerThanOriginal candidate
            var listed = await recoveryStore.ListSnapshotsAsync(TestContext.Current.CancellationToken);
            Assert.True(listed.IsSuccess);
            var candidate = Assert.Single(listed.Value);
            Assert.Equal(crashedSessionId, candidate.Metadata.RecoveryId);
            Assert.Equal(crashedRevision, candidate.Metadata.DocumentRevision);
            Assert.Equal(Path.GetFullPath(projectPath), candidate.Metadata.OriginalFilePath);
            Assert.Equal(RecoveryFreshnessStatus.NewerThanOriginal, candidate.Freshness);
            Assert.True(candidate.IsActionable);

            var recoverResult = await ProjectDocumentWorkspace.RecoverAsync(
                crashedSessionId,
                recoveryStore,
                catalog,
                TestContext.Current.CancellationToken);
            Assert.True(recoverResult.IsSuccess);

            using var ws2 = recoverResult.Value;
            Assert.True(ws2.IsRecovered);
            Assert.True(ws2.IsDirty);
            Assert.Equal(crashedRevision, ws2.Session.DocumentRevision);
            Assert.Equal(Path.GetFullPath(projectPath), ws2.CurrentFilePath);
            var para = Assert.IsType<FlowParagraph>(ws2.Session.CurrentSnapshot.Document.Blocks[0]);
            var cluster = Assert.IsType<NeumeCluster>(Assert.Single(para.Inlines));
            Assert.Equal("A", cluster.Lyrics?.Text);
            Assert.Single(ws2.PackageAssets);
            Assert.True(ws2.PackageAssets[0].Content.AsSpan().SequenceEqual(assetBytes));

            // Original file still untouched until manual SaveAsync
            Assert.Equal(originalBytesBeforeCrash, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));

            using var coordinator2 = new AutosaveCoordinator(
                ws2,
                recoveryStore,
                logger,
                new AutosaveOptions(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));

            Assert.True((await ws2.SaveAsync(projectStore, TestContext.Current.CancellationToken)).IsSuccess);
            await coordinator2.WaitForIdleAsync(TestContext.Current.CancellationToken);

            // Recovery artifacts cleaned up after manual save
            var afterSaveList = await recoveryStore.ListSnapshotsAsync(TestContext.Current.CancellationToken);
            Assert.True(afterSaveList.IsSuccess);
            Assert.Empty(afterSaveList.Value);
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
    public async Task Older_autosave_is_classified_superseded_and_cannot_replace_newer_manual_save()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_rec_stale_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        var projectPath = Path.Combine(tempDir, "book.psbook");
        Directory.CreateDirectory(tempDir);

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();
            var catalog = catalogProvider.LoadCatalog().Value;

            var t0 = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
            var t1Autosave = t0.AddMinutes(1);
            var t2ManualSave = t0.AddMinutes(5);

            var initialStore = new PsbookProjectStore(
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance);

            var doc = BookDocument.CreateEmpty("Base Title");
            Assert.True((await initialStore.SavePackageAsync(projectPath, doc, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            File.SetLastWriteTimeUtc(projectPath, t0.UtcDateTime);

            var oldRecoveryStore = LocalRecoveryStore.CreateWithClock(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance,
                new RecoveryStoreOptions(recoveryDir),
                () => t1Autosave);

            var oldSessionId = new SessionId("ses_old_autosave");
            var oldEditedDoc = doc with { Metadata = doc.Metadata with { Title = "Old Stale Autosave" } };
            Assert.True((await oldRecoveryStore.SaveSnapshotAsync(
                new RecoveryWriteRequest(
                    oldSessionId.Value,
                    oldSessionId,
                    oldEditedDoc,
                    new DocumentRevision(2),
                    DocumentRevision.Initial,
                    projectPath,
                    t0,
                    t0),
                TestContext.Current.CancellationToken)).IsSuccess);

            // Newer manual save written to disk at t2 > t1
            var newerDoc = doc with { Metadata = doc.Metadata with { Title = "Newer Manual Save" } };
            Assert.True((await initialStore.SavePackageAsync(projectPath, newerDoc, cancellationToken: TestContext.Current.CancellationToken)).IsSuccess);
            File.SetLastWriteTimeUtc(projectPath, t2ManualSave.UtcDateTime);
            var newerBytes = await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken);

            var listed = await oldRecoveryStore.ListSnapshotsAsync(TestContext.Current.CancellationToken);
            Assert.True(listed.IsSuccess);
            var candidate = Assert.Single(listed.Value);
            Assert.Equal(RecoveryFreshnessStatus.SupersededByNewerManualSave, candidate.Freshness);
            Assert.False(candidate.IsActionable);

            var recoverAttempt = await ProjectDocumentWorkspace.RecoverAsync(
                oldSessionId.Value,
                oldRecoveryStore,
                catalog,
                TestContext.Current.CancellationToken);
            Assert.True(recoverAttempt.IsFailure);
            Assert.Equal(DiagnosticCodes.RecoveryStaleSnapshot, recoverAttempt.Error.Code);

            // Newer manual save on disk remains byte-identical
            Assert.Equal(newerBytes, await File.ReadAllBytesAsync(projectPath, TestContext.Current.CancellationToken));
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
    public async Task Failed_atomic_recovery_write_preserves_previous_recovery_snapshot_and_cleans_temp_files()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_rec_atomic_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        Directory.CreateDirectory(tempDir);

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();

            var store = new LocalRecoveryStore(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance,
                new RecoveryStoreOptions(recoveryDir));

            var sessionId = new SessionId("ses_atomic");
            var doc1 = BookDocument.CreateEmpty("Revision 1");
            Assert.True((await store.SaveSnapshotAsync(
                new RecoveryWriteRequest(sessionId.Value, sessionId, doc1, new DocumentRevision(1), DocumentRevision.Initial, null, null, null),
                TestContext.Current.CancellationToken)).IsSuccess);

            var failingStore = new LocalRecoveryStore(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                new ReplaceFailingCommitter(),
                new RecoveryStoreOptions(recoveryDir));

            var doc2 = BookDocument.CreateEmpty("Revision 2");
            var failResult = await failingStore.SaveSnapshotAsync(
                new RecoveryWriteRequest(sessionId.Value, sessionId, doc2, new DocumentRevision(2), DocumentRevision.Initial, null, null, null),
                TestContext.Current.CancellationToken);

            Assert.True(failResult.IsFailure);
            Assert.Equal(DiagnosticCodes.RecoveryIoError, failResult.Error.Code);
            Assert.Empty(Directory.GetFiles(recoveryDir, "*.tmp"));

            var loaded = await store.LoadSnapshotAsync(sessionId.Value, TestContext.Current.CancellationToken);
            Assert.True(loaded.IsSuccess);
            Assert.Equal(new DocumentRevision(1), loaded.Value.Metadata.DocumentRevision);
            Assert.Equal("Revision 1", loaded.Value.Package.Document.Metadata.Title);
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
    public async Task Untitled_document_crash_recovery_is_marked_recoverable()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_rec_untitled_{Guid.NewGuid():N}");
        var recoveryDir = Path.Combine(tempDir, "recovery");
        Directory.CreateDirectory(tempDir);

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var logger = provider.GetRequiredService<IOperationLogger>();
            var catalog = catalogProvider.LoadCatalog().Value;

            var store = new LocalRecoveryStore(
                new LocalFileSystemService(),
                catalogProvider,
                fontResolver,
                logger,
                LocalAtomicFileCommitter.Instance,
                new RecoveryStoreOptions(recoveryDir));

            var sessionId = new SessionId("ses_untitled");
            var doc = BookDocument.CreateEmpty("Untitled Crash");
            Assert.True((await store.SaveSnapshotAsync(
                new RecoveryWriteRequest(sessionId.Value, sessionId, doc, new DocumentRevision(3), DocumentRevision.Initial, null, null, null),
                TestContext.Current.CancellationToken)).IsSuccess);

            var list = await store.ListSnapshotsAsync(TestContext.Current.CancellationToken);
            Assert.True(list.IsSuccess);
            var candidate = Assert.Single(list.Value);
            Assert.Equal(RecoveryFreshnessStatus.Recoverable, candidate.Freshness);
            Assert.Null(candidate.Metadata.OriginalFilePath);

            var recovered = await ProjectDocumentWorkspace.RecoverAsync(
                sessionId.Value,
                store,
                catalog,
                TestContext.Current.CancellationToken);
            Assert.True(recovered.IsSuccess);
            using var ws = recovered.Value;
            Assert.Null(ws.CurrentFilePath);
            Assert.True(ws.IsDirty);
            Assert.Equal(new DocumentRevision(3), ws.Session.DocumentRevision);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private sealed class ReplaceFailingCommitter : IAtomicFileCommitter
    {
        public Stream CreateTempWriteStream(string tempFilePath)
            => LocalAtomicFileCommitter.Instance.CreateTempWriteStream(tempFilePath);

        public Stream OpenReadStream(string filePath)
            => LocalAtomicFileCommitter.Instance.OpenReadStream(filePath);

        public void ReplaceFile(string tempFilePath, string targetFilePath)
            => throw new IOException("Simulated atomic replace failure.");

        public void DeleteIfExists(string filePath)
            => LocalAtomicFileCommitter.Instance.DeleteIfExists(filePath);
    }
}
