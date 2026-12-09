using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Editing;

public sealed record AutosaveOptions
{
    public AutosaveOptions(
        TimeSpan? debounceDelay = null,
        TimeSpan? maxDelay = null,
        bool enabled = true)
    {
        var resolvedDebounce = debounceDelay ?? TimeSpan.FromSeconds(2);
        var resolvedMax = maxDelay ?? TimeSpan.FromSeconds(15);

        ArgumentOutOfRangeException.ThrowIfLessThan(resolvedDebounce, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(resolvedMax, TimeSpan.Zero);

        DebounceDelay = resolvedDebounce;
        MaxDelay = resolvedMax < resolvedDebounce ? resolvedDebounce : resolvedMax;
        Enabled = enabled;
    }

    public TimeSpan DebounceDelay { get; init; }

    public TimeSpan MaxDelay { get; init; }

    public bool Enabled { get; init; }
}

public sealed record AutosaveState(
    bool IsSaving,
    DocumentRevision? LastAutosavedRevision,
    DateTimeOffset? LastAutosavedUtc,
    Diagnostic? LastError)
{
    public static AutosaveState Initial { get; } = new(false, null, null, null);
}

/// <summary>
/// Coordinates debounced background recovery snapshots for an active <see cref="ProjectDocumentWorkspace"/>.
/// </summary>
public sealed class AutosaveCoordinator : IDisposable
{
    private readonly ProjectDocumentWorkspace _workspace;
    private readonly IRecoveryStore _recoveryStore;
    private readonly IOperationLogger _logger;
    private readonly Func<DateTimeOffset> _clock;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _ioGate = new(1, 1);

    private CancellationTokenSource? _pendingCts;
    private Task _activeTask = Task.CompletedTask;
    private long _generation;
    private long _manualSaveGeneration;
    private DocumentRevision _lastManualSavedRevision;
    private string? _supersededRecoveryId;
    private DateTimeOffset? _firstPendingEditUtc;
    private bool _disposed;

    public AutosaveCoordinator(
        ProjectDocumentWorkspace workspace,
        IRecoveryStore recoveryStore,
        IOperationLogger logger,
        AutosaveOptions? options = null,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(recoveryStore);
        ArgumentNullException.ThrowIfNull(logger);

        _workspace = workspace;
        _recoveryStore = recoveryStore;
        _logger = logger;
        Options = options ?? new AutosaveOptions();
        _clock = clock ?? (static () => DateTimeOffset.UtcNow);

        _lastManualSavedRevision = workspace.LastSavedRevision;
        _supersededRecoveryId = workspace.RecoveredFromSnapshot?.RecoveryId;
        CurrentState = AutosaveState.Initial;

        _workspace.Session.SnapshotChanged += OnSnapshotChanged;
        _workspace.ManualSaveCompleted += OnManualSaveCompleted;
    }

    public AutosaveOptions Options { get; }

    public AutosaveState CurrentState { get; private set; }

    public event EventHandler<AutosaveState>? StateChanged;

    public async Task<Result<RecoverySnapshotMetadata?, Diagnostic>> FlushAsync(CancellationToken cancellationToken = default)
    {
        RecoveryWriteRequest? request;
        long generation;
        CancellationTokenSource writeCts;

        lock (_sync)
        {
            if (_disposed || !Options.Enabled || !_workspace.IsDirty)
            {
                return Result.Ok<RecoverySnapshotMetadata?>(null);
            }

            request = _workspace.BuildRecoveryWriteRequest();
            if (request.DocumentRevision <= _lastManualSavedRevision && !_workspace.HasUnsavedRecoveryChanges)
            {
                return Result.Ok<RecoverySnapshotMetadata?>(null);
            }

            if (CurrentState.LastAutosavedRevision == request.DocumentRevision && CurrentState.LastError is null)
            {
                return Result.Ok<RecoverySnapshotMetadata?>(null);
            }

            _pendingCts?.Cancel();
            _pendingCts?.Dispose();
            _firstPendingEditUtc = null;
            _generation++;
            generation = _generation;

            writeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _pendingCts = writeCts;
        }

        var writeTask = WriteSnapshotCoreAsync(request, generation, writeCts.Token);
        TrackTask(writeTask);
        return await writeTask.ConfigureAwait(false);
    }

    public async Task WaitForIdleAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            Task current;
            lock (_sync)
            {
                current = _activeTask;
            }

            if (current.IsCompleted)
            {
                return;
            }

            await current.WaitAsync(cancellationToken).ConfigureAwait(false);

            lock (_sync)
            {
                if (ReferenceEquals(_activeTask, current) && _activeTask.IsCompleted)
                {
                    return;
                }
            }
        }
    }

    private void OnSnapshotChanged(object? sender, DocumentSnapshot snapshot)
    {
        if (!Options.Enabled)
        {
            return;
        }

        RecoveryWriteRequest request;
        long generation;
        TimeSpan effectiveDelay;
        CancellationTokenSource debounceCts;

        lock (_sync)
        {
            if (_disposed || !_workspace.IsDirty)
            {
                return;
            }

            request = _workspace.BuildRecoveryWriteRequest();
            if (request.DocumentRevision <= _lastManualSavedRevision && !_workspace.HasUnsavedRecoveryChanges)
            {
                return;
            }

            var now = _clock();
            _firstPendingEditUtc ??= now;

            var elapsed = now - _firstPendingEditUtc.Value;
            var remainingMax = Options.MaxDelay - elapsed;
            if (remainingMax <= TimeSpan.Zero)
            {
                effectiveDelay = TimeSpan.Zero;
            }
            else if (Options.DebounceDelay < remainingMax)
            {
                effectiveDelay = Options.DebounceDelay;
            }
            else
            {
                effectiveDelay = remainingMax;
            }

            _pendingCts?.Cancel();
            _pendingCts?.Dispose();

            _generation++;
            generation = _generation;

            debounceCts = new CancellationTokenSource();
            _pendingCts = debounceCts;
        }

        var debounceToken = debounceCts.Token;
        var scheduled = Task.Run(
            () => RunDebouncedWriteAsync(request, generation, effectiveDelay, debounceToken),
            CancellationToken.None);

        TrackTask(scheduled);
    }

    private void OnManualSaveCompleted(object? sender, ManualSaveCompletedEventArgs args)
    {
        long saveGen;
        string sessionRecoveryId;

        lock (_sync)
        {
            _generation++;
            _manualSaveGeneration = _generation;
            saveGen = _manualSaveGeneration;
            _lastManualSavedRevision = args.SavedRevision;
            _firstPendingEditUtc = null;

            _pendingCts?.Cancel();
            _pendingCts?.Dispose();
            _pendingCts = null;

            sessionRecoveryId = _workspace.SessionId.Value;
        }

        var cleanup = Task.Run(
            () => CleanupAfterManualSaveAsync(sessionRecoveryId, args.ConsumedRecoveryId, saveGen),
            CancellationToken.None);

        TrackTask(cleanup);
    }

    private async Task RunDebouncedWriteAsync(
        RecoveryWriteRequest request,
        long generation,
        TimeSpan delay,
        CancellationToken cancellationToken)
    {
        try
        {
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }

        lock (_sync)
        {
            if (_disposed ||
                cancellationToken.IsCancellationRequested ||
                generation != _generation ||
                generation <= _manualSaveGeneration)
            {
                return;
            }

            _firstPendingEditUtc = null;
        }

        _ = await WriteSnapshotCoreAsync(request, generation, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Result<RecoverySnapshotMetadata?, Diagnostic>> WriteSnapshotCoreAsync(
        RecoveryWriteRequest request,
        long generation,
        CancellationToken cancellationToken)
    {
        try
        {
            await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return Result.Ok<RecoverySnapshotMetadata?>(null);
        }

        var opId = _logger.BeginOperation("Autosave.WriteSnapshot");
        try
        {
            lock (_sync)
            {
                if (_disposed ||
                    cancellationToken.IsCancellationRequested ||
                    generation <= _manualSaveGeneration ||
                    (request.DocumentRevision <= _lastManualSavedRevision && !_workspace.HasUnsavedRecoveryChanges))
                {
                    _logger.CompleteOperation(opId, "Autosave.WriteSnapshot");
                    return Result.Ok<RecoverySnapshotMetadata?>(null);
                }
            }

            UpdateState(CurrentState with { IsSaving = true });

            var saveResult = await _recoveryStore.SaveSnapshotAsync(request, cancellationToken).ConfigureAwait(false);

            bool supersededByManualSave;
            string? previousRecoveryIdToDelete = null;
            lock (_sync)
            {
                supersededByManualSave = generation <= _manualSaveGeneration;
                if (!supersededByManualSave && saveResult.IsSuccess &&
                    !string.IsNullOrWhiteSpace(_supersededRecoveryId) &&
                    !string.Equals(_supersededRecoveryId, request.RecoveryId, StringComparison.Ordinal))
                {
                    previousRecoveryIdToDelete = _supersededRecoveryId;
                    _supersededRecoveryId = null;
                }
            }

            if (supersededByManualSave)
            {
                if (saveResult.IsSuccess)
                {
                    _ = await _recoveryStore.DeleteSnapshotAsync(request.RecoveryId, CancellationToken.None).ConfigureAwait(false);
                }

                UpdateState(CurrentState with { IsSaving = false });
                _logger.CompleteOperation(opId, "Autosave.WriteSnapshot");
                return Result.Ok<RecoverySnapshotMetadata?>(null);
            }

            if (previousRecoveryIdToDelete is not null)
            {
                _ = await _recoveryStore.DeleteSnapshotAsync(previousRecoveryIdToDelete, CancellationToken.None).ConfigureAwait(false);
            }

            if (saveResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "Autosave.WriteSnapshot", saveResult.Error);
                UpdateState(CurrentState with
                {
                    IsSaving = false,
                    LastError = saveResult.Error,
                });
                return Result.Fail<RecoverySnapshotMetadata?>(saveResult.Error);
            }

            UpdateState(new AutosaveState(
                IsSaving: false,
                LastAutosavedRevision: saveResult.Value.DocumentRevision,
                LastAutosavedUtc: saveResult.Value.AutosavedUtc,
                LastError: null));

            _logger.CompleteOperation(opId, "Autosave.WriteSnapshot");
            return Result.Ok<RecoverySnapshotMetadata?>(saveResult.Value);
        }
        catch (OperationCanceledException)
        {
            UpdateState(CurrentState with { IsSaving = false });
            _logger.CompleteOperation(opId, "Autosave.WriteSnapshot");
            return Result.Ok<RecoverySnapshotMetadata?>(null);
        }
        finally
        {
            _ioGate.Release();
        }
    }

    private async Task CleanupAfterManualSaveAsync(
        string sessionRecoveryId,
        string? consumedRecoveryId,
        long saveGeneration)
    {
        await _ioGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            _ = await _recoveryStore.DeleteSnapshotAsync(sessionRecoveryId, CancellationToken.None).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(consumedRecoveryId) &&
                !string.Equals(consumedRecoveryId, sessionRecoveryId, StringComparison.Ordinal))
            {
                _ = await _recoveryStore.DeleteSnapshotAsync(consumedRecoveryId, CancellationToken.None).ConfigureAwait(false);
            }

            lock (_sync)
            {
                if (_manualSaveGeneration == saveGeneration)
                {
                    _supersededRecoveryId = null;
                }
            }

            UpdateState(new AutosaveState(
                IsSaving: false,
                LastAutosavedRevision: null,
                LastAutosavedUtc: null,
                LastError: null));
        }
        finally
        {
            _ioGate.Release();
        }
    }

    private void TrackTask(Task task)
    {
        lock (_sync)
        {
            var previous = _activeTask;
            _activeTask = previous.IsCompleted
                ? task
                : Task.WhenAll(previous, task);
        }
    }

    private void UpdateState(AutosaveState nextState)
    {
        CurrentState = nextState;
        StateChanged?.Invoke(this, nextState);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _pendingCts?.Cancel();
            _pendingCts?.Dispose();
            _pendingCts = null;
        }

        _workspace.Session.SnapshotChanged -= OnSnapshotChanged;
        _workspace.ManualSaveCompleted -= OnManualSaveCompleted;
        // Intentionally do NOT delete recovery files on Dispose so forced close / crash preserves them.
    }
}
