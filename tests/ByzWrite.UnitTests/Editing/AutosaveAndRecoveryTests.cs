using System.Collections.Concurrent;
using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class AutosaveAndRecoveryTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void RecoveryMetadataJsonCodec_roundtrips_and_rejects_invalid_or_future_metadata()
    {
        var original = new RecoverySnapshotMetadata(
            ContractVersions.RecoveryMetadataSchemaVersion,
            "ses_123",
            "ses_123",
            new DocumentId("doc_abc"),
            "Cherubic Hymn",
            new DocumentRevision(7),
            new DocumentRevision(4),
            @"D:\Chants\cherubic.psbook",
            new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 10, 9, 59, 58, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 10, 10, 5, 0, TimeSpan.Zero),
            "ses_123.r7.recovery.psbook");

        var json = RecoveryMetadataJsonCodec.Serialize(original);
        var parsed = RecoveryMetadataJsonCodec.Deserialize(json);
        Assert.True(parsed.IsSuccess);
        Assert.Equal(original, parsed.Value);

        var futureJson = json.Replace("\"1.0.0\"", "\"2.0.0\"", StringComparison.Ordinal);
        var futureResult = RecoveryMetadataJsonCodec.Deserialize(futureJson);
        Assert.True(futureResult.IsFailure);
        Assert.Equal(DiagnosticCodes.RecoveryUnsupportedVersion, futureResult.Error.Code);

        var traversalJson = json.Replace("\"ses_123\"", "\"../escape\"", StringComparison.Ordinal);
        var traversalResult = RecoveryMetadataJsonCodec.Deserialize(traversalJson);
        Assert.True(traversalResult.IsFailure);
        Assert.Equal(DiagnosticCodes.RecoveryInvalidMetadata, traversalResult.Error.Code);

        var missingRevJson = json.Replace("\"documentRevision\": 7,", string.Empty, StringComparison.Ordinal);
        var missingRevResult = RecoveryMetadataJsonCodec.Deserialize(missingRevJson);
        Assert.True(missingRevResult.IsFailure);
        Assert.Equal(DiagnosticCodes.RecoveryInvalidMetadata, missingRevResult.Error.Code);
    }

    [Fact]
    public void RecoveryFreshnessEvaluator_distinguishes_recoverable_newer_and_superseded_snapshots()
    {
        var t0 = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
        var t1 = t0.AddMinutes(5);
        var t2 = t0.AddMinutes(10);

        var untitledMeta = CreateMeta(originalFilePath: null, origMtime: null, origManifest: null, autosavedUtc: t1);
        Assert.Equal(
            RecoveryFreshnessStatus.Recoverable,
            RecoveryFreshnessEvaluator.Evaluate(untitledMeta, originalFileExists: false, null, null));

        var missingOriginalMeta = CreateMeta(@"C:\missing.psbook", t0, t0, t1);
        Assert.Equal(
            RecoveryFreshnessStatus.Recoverable,
            RecoveryFreshnessEvaluator.Evaluate(missingOriginalMeta, originalFileExists: false, null, null));

        var untouchedMeta = CreateMeta(@"C:\chant.psbook", t0, t0, t1);
        Assert.Equal(
            RecoveryFreshnessStatus.NewerThanOriginal,
            RecoveryFreshnessEvaluator.Evaluate(untouchedMeta, originalFileExists: true, t0, t0));

        // Newer manifest savedUtc on disk -> superseded
        Assert.Equal(
            RecoveryFreshnessStatus.SupersededByNewerManualSave,
            RecoveryFreshnessEvaluator.Evaluate(untouchedMeta, originalFileExists: true, t2, t2));

        // Newer file mtime on disk without manifest change -> superseded
        Assert.Equal(
            RecoveryFreshnessStatus.SupersededByNewerManualSave,
            RecoveryFreshnessEvaluator.Evaluate(untouchedMeta, originalFileExists: true, t2, t0));

        // Equal-instant post-baseline modification (manifest/mtime moved forward from t0 to t1 == autosavedUtc)
        Assert.Equal(
            RecoveryFreshnessStatus.SupersededByNewerManualSave,
            RecoveryFreshnessEvaluator.Evaluate(untouchedMeta, originalFileExists: true, t1, t1));
    }

    [Fact]
    public async Task AutosaveCoordinator_debounces_edits_captures_revision_and_path_and_preserves_visual_drag()
    {
        var store = new InMemoryRecoveryStore();
        using var workspace = ProjectDocumentWorkspace.CreateNew("Debounced Chant", Catalog);
        using var coordinator = new AutosaveCoordinator(
            workspace,
            store,
            NullOperationLogger.Instance,
            new AutosaveOptions(TimeSpan.FromMilliseconds(40), TimeSpan.FromMilliseconds(200)));

        var controller = new EditorInputController(workspace.Session, isMacOs: false);

        // Rapid edits should coalesce into a single background write at the latest revision
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);

        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, store.SaveCount);
        var list = await store.ListSnapshotsAsync(TestContext.Current.CancellationToken);
        Assert.True(list.IsSuccess);
        var candidate = Assert.Single(list.Value);
        Assert.Equal(workspace.Session.DocumentRevision, candidate.Metadata.DocumentRevision);
        Assert.Null(candidate.Metadata.OriginalFilePath);

        // Undo also triggers background autosave at the new revision
        Assert.True(workspace.Session.Undo().IsSuccess);
        await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, store.SaveCount);
        var afterUndo = await store.LoadSnapshotAsync(workspace.SessionId.Value, TestContext.Current.CancellationToken);
        Assert.True(afterUndo.IsSuccess);
        Assert.Equal(workspace.Session.DocumentRevision, afterUndo.Value.Metadata.DocumentRevision);

        // Active visual drag preview must NOT be cancelled or committed by background autosave
        var para = Assert.IsType<FlowParagraph>(workspace.Session.CurrentSnapshot.Document.Blocks[0]);
        var cluster = Assert.IsType<NeumeCluster>(para.Inlines[0]);
        var dragStart = workspace.Session.BeginVisualDrag(
            new VisualAdjustmentTarget(para.Id, cluster.Id, VisualAdjustmentTargetKind.ClusterBase),
            fontSizePt: 24);
        Assert.True(dragStart.IsSuccess);
        Assert.True(workspace.Session.UpdateVisualDragDeltaEm(0.25, 0.1).IsSuccess);
        Assert.True(workspace.Session.IsDraggingVisualAdjustment);

        _ = await coordinator.FlushAsync(TestContext.Current.CancellationToken);
        Assert.True(workspace.Session.IsDraggingVisualAdjustment);
        Assert.True(workspace.Session.CancelVisualDrag());
    }

    [Fact]
    public async Task Manual_save_while_autosave_is_inflight_prevents_older_autosave_from_surviving()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_autosave_race_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "race.psbook");

        try
        {
            var projectStore = CreateRealProjectStore();
            var saveStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var allowSaveFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var store = new InMemoryRecoveryStore(saveStarted, allowSaveFinish);

            using var workspace = ProjectDocumentWorkspace.CreateNew("Race Chant", Catalog);
            var controller = new EditorInputController(workspace.Session, isMacOs: false);

            Assert.True((await workspace.SaveAsAsync(filePath, projectStore, TestContext.Current.CancellationToken)).IsSuccess);

            using var coordinator = new AutosaveCoordinator(
                workspace,
                store,
                NullOperationLogger.Instance,
                new AutosaveOptions(TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(50)));

            // Edit triggers background autosave which pauses inside SaveSnapshotAsync
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            await saveStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            // Manual save completes while old autosave is still in flight
            Assert.True((await workspace.SaveAsync(projectStore, TestContext.Current.CancellationToken)).IsSuccess);

            // Let old autosave finish; coordinator must immediately discard the stale recovery snapshot
            allowSaveFinish.SetResult();
            await coordinator.WaitForIdleAsync(TestContext.Current.CancellationToken);

            var remaining = await store.ListSnapshotsAsync(TestContext.Current.CancellationToken);
            Assert.True(remaining.IsSuccess);
            Assert.Empty(remaining.Value);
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
    public async Task RecoverAsync_restores_DocumentRevision_OriginalFilePath_and_rejects_stale_snapshot()
    {
        var store = new InMemoryRecoveryStore();
        var doc = BookDocument.CreateEmpty("Recovered Chant");
        var sessionId = new SessionId("ses_recover_test");
        var rev = new DocumentRevision(5);

        Assert.True((await store.SaveSnapshotAsync(
            new RecoveryWriteRequest(
                sessionId.Value,
                sessionId,
                doc,
                rev,
                new DocumentRevision(2),
                @"D:\Chants\test.psbook",
                DateTimeOffset.UtcNow.AddMinutes(-10),
                DateTimeOffset.UtcNow.AddMinutes(-10)),
            TestContext.Current.CancellationToken)).IsSuccess);

        var recovered = await ProjectDocumentWorkspace.RecoverAsync(
            sessionId.Value,
            store,
            Catalog,
            TestContext.Current.CancellationToken);

        Assert.True(recovered.IsSuccess);
        using var ws = recovered.Value;
        Assert.True(ws.IsRecovered);
        Assert.True(ws.IsDirty);
        Assert.Equal(rev, ws.Session.DocumentRevision);
        Assert.Equal(new DocumentRevision(2), ws.LastSavedRevision);
        Assert.Equal(Path.GetFullPath(@"D:\Chants\test.psbook"), ws.CurrentFilePath);

        // Stale snapshot must be rejected with REC_STALE_SNAPSHOT
        store.ForcedFreshness = RecoveryFreshnessStatus.SupersededByNewerManualSave;
        var staleAttempt = await ProjectDocumentWorkspace.RecoverAsync(
            sessionId.Value,
            store,
            Catalog,
            TestContext.Current.CancellationToken);

        Assert.True(staleAttempt.IsFailure);
        Assert.Equal(DiagnosticCodes.RecoveryStaleSnapshot, staleAttempt.Error.Code);
    }

    private static RecoverySnapshotMetadata CreateMeta(
        string? originalFilePath,
        DateTimeOffset? origMtime,
        DateTimeOffset? origManifest,
        DateTimeOffset autosavedUtc)
        => new(
            ContractVersions.RecoveryMetadataSchemaVersion,
            "ses_1",
            "ses_1",
            new DocumentId("doc_1"),
            "Title",
            new DocumentRevision(3),
            new DocumentRevision(1),
            originalFilePath,
            origMtime,
            origManifest,
            autosavedUtc,
            "ses_1.r3.recovery.psbook");

    private static PsbookProjectStore CreateRealProjectStore()
    {
        var catalogProvider = new StubCatalogProvider(Catalog);
        var fontResolver = new DefaultFontResolver(FontResolverOptions.CreateDefault());
        return new PsbookProjectStore(catalogProvider, fontResolver, NullOperationLogger.Instance);
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : ByzWrite.Application.Services.INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }

    private sealed class InMemoryRecoveryStore(
        TaskCompletionSource? saveStarted = null,
        TaskCompletionSource? allowSaveFinish = null) : IRecoveryStore
    {
        private readonly ConcurrentDictionary<string, (RecoverySnapshotMetadata Meta, ProjectPackage Pkg)> _entries = new(StringComparer.Ordinal);
        private int _saveCount;

        public int SaveCount => Volatile.Read(ref _saveCount);

        public RecoveryFreshnessStatus ForcedFreshness { get; set; } = RecoveryFreshnessStatus.NewerThanOriginal;

        public async Task<Result<RecoverySnapshotMetadata, Diagnostic>> SaveSnapshotAsync(
            RecoveryWriteRequest request,
            CancellationToken cancellationToken = default)
        {
            saveStarted?.TrySetResult();
            if (allowSaveFinish is not null)
            {
                await allowSaveFinish.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            Interlocked.Increment(ref _saveCount);
            var now = DateTimeOffset.UtcNow;
            var meta = new RecoverySnapshotMetadata(
                ContractVersions.RecoveryMetadataSchemaVersion,
                request.RecoveryId,
                request.SessionId.Value,
                request.Document.DocumentId,
                request.Document.Metadata.Title,
                request.DocumentRevision,
                request.BaseSavedRevision,
                request.OriginalFilePath,
                request.OriginalFileLastWriteUtc,
                request.OriginalManifestSavedUtc,
                now,
                $"{request.RecoveryId}.r{request.DocumentRevision.Value}.recovery.psbook");

            var manifest = new ProjectManifest(
                ContractVersions.ProjectPackageFormatVersion,
                BookDocument.CurrentSchemaVersion,
                request.Document.DocumentId,
                ProjectPackagePath.DocumentEntryName,
                Catalog.CatalogId,
                Catalog.CatalogVersion,
                savedUtc: now);

            var pkg = new ProjectPackage(manifest, request.Document, request.Assets);
            _entries[request.RecoveryId] = (meta, pkg);
            return Result.Ok(meta);
        }

        public Task<Result<ImmutableArray<RecoverySnapshotCandidate>, Diagnostic>> ListSnapshotsAsync(
            CancellationToken cancellationToken = default)
        {
            var items = _entries.Values
                .Select(e => new RecoverySnapshotCandidate(
                    e.Meta,
                    e.Meta.OriginalFilePath is null ? RecoveryFreshnessStatus.Recoverable : ForcedFreshness,
                    e.Meta.OriginalFilePath is not null))
                .ToImmutableArray();
            return Task.FromResult(Result.Ok(items));
        }

        public Task<Result<RecoverySnapshotPackage, Diagnostic>> LoadSnapshotAsync(
            string recoveryId,
            CancellationToken cancellationToken = default)
        {
            if (!_entries.TryGetValue(recoveryId, out var entry))
            {
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(
                    DiagnosticCodes.RecoverySnapshotNotFound,
                    "Not found."));
            }

            var freshness = entry.Meta.OriginalFilePath is null
                ? RecoveryFreshnessStatus.Recoverable
                : ForcedFreshness;
            return Task.FromResult(Result.Ok(new RecoverySnapshotPackage(entry.Meta, entry.Pkg, freshness)));
        }

        public Task<Result<Unit, Diagnostic>> DeleteSnapshotAsync(
            string recoveryId,
            CancellationToken cancellationToken = default)
        {
            _entries.TryRemove(recoveryId, out _);
            return Task.FromResult(Result.Ok(Unit.Value));
        }
    }
}
