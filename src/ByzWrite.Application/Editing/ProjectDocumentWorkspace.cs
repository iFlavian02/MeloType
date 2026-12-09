using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Editing;

public sealed record ManualSaveCompletedEventArgs(
    DocumentRevision SavedRevision,
    string FilePath,
    ProjectManifest Manifest,
    string? ConsumedRecoveryId);

/// <summary>
/// Manages the persistence lifecycle (<c>New</c>, <c>Open</c>, <c>Save</c>, <c>Save As</c>) of an active <see cref="EditorSession"/>.
/// </summary>
public sealed class ProjectDocumentWorkspace : IDisposable
{
    private ProjectDocumentWorkspace(
        EditorSession session,
        string? currentFilePath,
        ImmutableArray<ProjectAssetPayload> packageAssets,
        ProjectManifest? lastManifest,
        ProjectMigrationReport? migrationReport = null,
        string? migratedFromFilePath = null,
        bool requiresSaveAs = false,
        DocumentRevision? lastSavedRevision = null,
        RecoverySnapshotMetadata? recoveredFromSnapshot = null,
        bool hasUnsavedRecoveryChanges = false,
        DateTimeOffset? originalFileLastWriteUtc = null)
    {
        Session = session;
        CurrentFilePath = string.IsNullOrWhiteSpace(currentFilePath) ? null : Path.GetFullPath(currentFilePath);
        PackageAssets = packageAssets.IsDefault ? ImmutableArray<ProjectAssetPayload>.Empty : packageAssets;
        LastManifest = lastManifest;
        LastSavedRevision = lastSavedRevision ?? session.DocumentRevision;
        MigrationReport = migrationReport;
        MigratedFromFilePath = string.IsNullOrWhiteSpace(migratedFromFilePath) ? null : Path.GetFullPath(migratedFromFilePath);
        RequiresSaveAs = requiresSaveAs;
        RecoveredFromSnapshot = recoveredFromSnapshot;
        HasUnsavedRecoveryChanges = hasUnsavedRecoveryChanges;
        OriginalFileLastWriteUtc = originalFileLastWriteUtc?.ToUniversalTime()
            ?? TryGetFileLastWriteTimeUtc(CurrentFilePath);
    }

    public EditorSession Session { get; }

    public SessionId SessionId => Session.SessionId;

    public DocumentId DocumentId => Session.CurrentSnapshot.Document.DocumentId;

    public string? CurrentFilePath { get; private set; }

    public ImmutableArray<ProjectAssetPayload> PackageAssets { get; private set; }

    public ProjectManifest? LastManifest { get; private set; }

    public DocumentRevision LastSavedRevision { get; private set; }

    public ProjectMigrationReport? MigrationReport { get; private set; }

    public string? MigratedFromFilePath { get; private set; }

    public bool WasMigrated => MigrationReport is not null;

    public bool RequiresSaveAs { get; private set; }

    public RecoverySnapshotMetadata? RecoveredFromSnapshot { get; private set; }

    public bool IsRecovered => RecoveredFromSnapshot is not null;

    public bool HasUnsavedRecoveryChanges { get; private set; }

    public DateTimeOffset? OriginalFileLastWriteUtc { get; private set; }

    public DateTimeOffset? OriginalManifestSavedUtc => LastManifest?.SavedUtc;

    public event EventHandler<ManualSaveCompletedEventArgs>? ManualSaveCompleted;

    public bool IsDirty
        => RequiresSaveAs
           || HasUnsavedRecoveryChanges
           || Session.DocumentRevision != LastSavedRevision
           || (CurrentFilePath is null && Session.DocumentRevision != DocumentRevision.Initial);

    public static ProjectDocumentWorkspace CreateNew(
        string title,
        NotationCatalog catalog,
        UndoHistoryOptions? undoOptions = null,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var document = BookDocument.CreateEmpty(title);
        var session = new EditorSession(document, catalog, undoOptions, clock);
        return new ProjectDocumentWorkspace(
            session,
            currentFilePath: null,
            ImmutableArray<ProjectAssetPayload>.Empty,
            lastManifest: null);
    }

    public static ProjectDocumentWorkspace CreateForDocument(
        BookDocument document,
        NotationCatalog catalog,
        string? filePath = null,
        ImmutableArray<ProjectAssetPayload> packageAssets = default,
        ProjectManifest? manifest = null,
        UndoHistoryOptions? undoOptions = null,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(catalog);

        var session = new EditorSession(document, catalog, undoOptions, clock);
        return new ProjectDocumentWorkspace(
            session,
            filePath,
            packageAssets,
            manifest);
    }

    public static Task<Result<ProjectDocumentWorkspace, Diagnostic>> OpenAsync(
        string filePath,
        IProjectStore projectStore,
        NotationCatalog catalog,
        CancellationToken cancellationToken = default)
        => OpenAsync(filePath, projectStore, catalog, ProjectLoadOptions.Default, cancellationToken);

    public static async Task<Result<ProjectDocumentWorkspace, Diagnostic>> OpenAsync(
        string filePath,
        IProjectStore projectStore,
        NotationCatalog catalog,
        ProjectLoadOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(projectStore);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Result.Fail<ProjectDocumentWorkspace>(
                DiagnosticCodes.PackageIoError,
                "Project file path cannot be empty.");
        }

        var loadResult = await projectStore.LoadPackageAsync(filePath, options, cancellationToken).ConfigureAwait(false);
        if (loadResult.IsFailure)
        {
            return Result.Fail<ProjectDocumentWorkspace>(loadResult.Error);
        }

        var package = loadResult.Value;
        var session = new EditorSession(package.Document, catalog);
        var workspace = package.WasMigrated
            ? new ProjectDocumentWorkspace(
                session,
                currentFilePath: null,
                package.Assets,
                package.Manifest,
                migrationReport: package.Migration,
                migratedFromFilePath: filePath,
                requiresSaveAs: true)
            : new ProjectDocumentWorkspace(
                session,
                currentFilePath: filePath,
                package.Assets,
                package.Manifest);

        return Result.Ok(workspace);
    }

    public async Task<Result<ProjectManifest, Diagnostic>> SaveAsync(
        IProjectStore projectStore,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(projectStore);

        if (RequiresSaveAs)
        {
            return Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageMigrationRequiresSaveAs,
                "Migrated legacy packages must be saved with Save As to avoid overwriting the original file.",
                MigratedFromFilePath);
        }

        if (string.IsNullOrWhiteSpace(CurrentFilePath))
        {
            return Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                "No target file path is set for this document. Use Save As.");
        }

        PrepareSessionForSnapshot();

        var documentToSave = Session.CurrentSnapshot.Document;
        var requiredAssets = FilterRequiredAssets(documentToSave);

        var saveResult = await projectStore.SavePackageAsync(
            CurrentFilePath,
            documentToSave,
            requiredAssets,
            default,
            cancellationToken).ConfigureAwait(false);

        if (saveResult.IsFailure)
        {
            return saveResult;
        }

        var consumedRecoveryId = RecoveredFromSnapshot?.RecoveryId;
        HasUnsavedRecoveryChanges = false;
        RecoveredFromSnapshot = null;
        LastSavedRevision = Session.DocumentRevision;
        LastManifest = saveResult.Value;
        OriginalFileLastWriteUtc = TryGetFileLastWriteTimeUtc(CurrentFilePath);
        PackageAssets = requiredAssets;
        ManualSaveCompleted?.Invoke(
            this,
            new ManualSaveCompletedEventArgs(LastSavedRevision, CurrentFilePath, saveResult.Value, consumedRecoveryId));
        return saveResult;
    }

    public async Task<Result<ProjectManifest, Diagnostic>> SaveAsAsync(
        string targetFilePath,
        IProjectStore projectStore,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(projectStore);

        if (string.IsNullOrWhiteSpace(targetFilePath))
        {
            return Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                "Target file path cannot be empty.");
        }

        var fullTargetPath = Path.GetFullPath(targetFilePath);
        PrepareSessionForSnapshot();

        var pathComparison = (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (RequiresSaveAs &&
            MigratedFromFilePath is not null &&
            string.Equals(fullTargetPath, MigratedFromFilePath, pathComparison))
        {
            return Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageMigrationRequiresSaveAs,
                "Choose a new file path in Save As to avoid overwriting the original legacy .psbook file.",
                MigratedFromFilePath);
        }

        var isIndependentCopy = CurrentFilePath is not null
            && !string.Equals(CurrentFilePath, fullTargetPath, pathComparison);

        var currentDocument = Session.CurrentSnapshot.Document;
        var documentToSave = isIndependentCopy
            ? currentDocument with { DocumentId = DocumentId.New() }
            : currentDocument;

        var requiredAssets = FilterRequiredAssets(documentToSave);

        var saveResult = await projectStore.SavePackageAsync(
            fullTargetPath,
            documentToSave,
            requiredAssets,
            default,
            cancellationToken).ConfigureAwait(false);

        if (saveResult.IsFailure)
        {
            return saveResult;
        }

        var consumedRecoveryId = RecoveredFromSnapshot?.RecoveryId;
        RequiresSaveAs = false;
        HasUnsavedRecoveryChanges = false;
        RecoveredFromSnapshot = null;
        CurrentFilePath = fullTargetPath;
        LastSavedRevision = Session.DocumentRevision;
        LastManifest = saveResult.Value;
        OriginalFileLastWriteUtc = TryGetFileLastWriteTimeUtc(fullTargetPath);
        PackageAssets = requiredAssets;

        if (isIndependentCopy)
        {
            Session.RebindDocumentId(documentToSave.DocumentId);
        }

        ManualSaveCompleted?.Invoke(
            this,
            new ManualSaveCompletedEventArgs(LastSavedRevision, fullTargetPath, saveResult.Value, consumedRecoveryId));
        return saveResult;
    }

    public RecoveryWriteRequest BuildRecoveryWriteRequest()
    {
        var snapshot = Session.CurrentSnapshot;
        var requiredAssets = FilterRequiredAssets(snapshot.Document);
        return new RecoveryWriteRequest(
            SessionId.Value,
            SessionId,
            snapshot.Document,
            snapshot.Revision,
            LastSavedRevision,
            CurrentFilePath,
            OriginalFileLastWriteUtc,
            OriginalManifestSavedUtc,
            requiredAssets);
    }

    public static async Task<Result<ProjectDocumentWorkspace, Diagnostic>> RecoverAsync(
        string recoveryId,
        IRecoveryStore recoveryStore,
        NotationCatalog catalog,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recoveryStore);
        ArgumentNullException.ThrowIfNull(catalog);

        if (string.IsNullOrWhiteSpace(recoveryId))
        {
            return Result.Fail<ProjectDocumentWorkspace>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                "Recovery ID cannot be empty.");
        }

        var loadResult = await recoveryStore.LoadSnapshotAsync(recoveryId, cancellationToken).ConfigureAwait(false);
        if (loadResult.IsFailure)
        {
            return Result.Fail<ProjectDocumentWorkspace>(loadResult.Error);
        }

        var snapshot = loadResult.Value;
        if (snapshot.Freshness == RecoveryFreshnessStatus.SupersededByNewerManualSave)
        {
            return Result.Fail<ProjectDocumentWorkspace>(
                DiagnosticCodes.RecoveryStaleSnapshot,
                "Recovery snapshot is older than the manually saved file on disk and cannot replace it.",
                snapshot.Metadata.OriginalFilePath ?? recoveryId);
        }

        var session = new EditorSession(
            snapshot.Package.Document,
            catalog,
            initialRevision: snapshot.Metadata.DocumentRevision);

        var workspace = new ProjectDocumentWorkspace(
            session,
            currentFilePath: snapshot.Metadata.OriginalFilePath,
            snapshot.Package.Assets,
            snapshot.Package.Manifest,
            lastSavedRevision: snapshot.Metadata.BaseSavedRevision,
            recoveredFromSnapshot: snapshot.Metadata,
            hasUnsavedRecoveryChanges: true,
            originalFileLastWriteUtc: snapshot.Metadata.OriginalFileLastWriteUtc);

        return Result.Ok(workspace);
    }

    private static DateTimeOffset? TryGetFileLastWriteTimeUtc(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return null;
        }

        try
        {
            return File.Exists(filePath)
                ? File.GetLastWriteTimeUtc(filePath)
                : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private void PrepareSessionForSnapshot()
    {
        if (Session.IsDraggingVisualAdjustment)
        {
            Session.CancelVisualDrag();
        }

        if (Session.Mode == EditorMode.Lyrics && Session.LyricsState.IsDirty)
        {
            _ = Session.CommitLyrics();
        }
    }

    private ImmutableArray<ProjectAssetPayload> FilterRequiredAssets(BookDocument document)
    {
        if (PackageAssets.IsDefaultOrEmpty || document.Assets.IsDefaultOrEmpty)
        {
            return ImmutableArray<ProjectAssetPayload>.Empty;
        }

        var declaredAssetIds = new HashSet<AssetId>();
        foreach (var asset in document.Assets)
        {
            declaredAssetIds.Add(asset.Id);
        }

        var builder = ImmutableArray.CreateBuilder<ProjectAssetPayload>(PackageAssets.Length);
        foreach (var payload in PackageAssets)
        {
            if (declaredAssetIds.Contains(payload.AssetId))
            {
                builder.Add(payload);
            }
        }

        return builder.ToImmutable();
    }

    public void Dispose()
    {
        Session.Dispose();
    }
}
