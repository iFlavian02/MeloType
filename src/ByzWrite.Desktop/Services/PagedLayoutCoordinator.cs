using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Desktop.Services;

public sealed record PagedLayoutPublication(
    LayoutJobIdentity Identity,
    LayoutSnapshot Layout,
    PageSettings EffectivePageSettings);

public sealed record PagedLayoutFailure(
    LayoutJobIdentity Identity,
    Diagnostic Error);

/// <summary>
/// Coordinates asynchronous paged layout across the Desktop boundary while keeping
/// <see cref="EditorSession"/> (Application) independent of <see cref="ILayoutEngine"/> (Layout).
/// Captures immutable inputs before dispatch, reuses session cancellation, marshals publication
/// to the UI thread, and rejects stale results across sessions, documents, revisions, and
/// same-revision settings/preview races.
/// </summary>
public sealed class PagedLayoutCoordinator : IDisposable
{
    private readonly ILayoutEngine _layoutEngine;
    private readonly IOperationLogger _logger;
    private readonly IUiThreadDispatcher _uiDispatcher;
    private readonly System.Threading.Lock _sync = new();
    private readonly HashSet<Task> _inFlightJobs = [];

    private EditorSession? _activeSession;
    private LayoutJobIdentity? _latestRequestedIdentity;
    private ScheduledLayoutInputKey? _lastInputKey;
    private PageSettings? _pageSettingsOverride;
    private bool _disposed;

    public PagedLayoutCoordinator(
        ILayoutEngine layoutEngine,
        IOperationLogger logger,
        IUiThreadDispatcher? uiDispatcher = null)
    {
        ArgumentNullException.ThrowIfNull(layoutEngine);
        ArgumentNullException.ThrowIfNull(logger);

        _layoutEngine = layoutEngine;
        _logger = logger;
        _uiDispatcher = uiDispatcher ?? new SynchronizationContextUiDispatcher();
    }

    public LayoutSnapshot? CurrentLayout { get; private set; }

    public LayoutJobIdentity? PublishedIdentity { get; private set; }

    public LayoutJobIdentity? LatestRequestedIdentity { get; private set; }

    public Diagnostic? LastError { get; private set; }

    public bool IsLayoutInProgress { get; private set; }

    public int PublishedCount { get; private set; }

    public int InFlightJobCount
    {
        get
        {
            lock (_sync)
            {
                return _inFlightJobs.Count;
            }
        }
    }

    public event EventHandler<PagedLayoutPublication>? LayoutPublished;

    public event EventHandler<PagedLayoutFailure>? LayoutFailed;

    public event EventHandler? StateChanged;

    public void AttachSession(
        EditorSession session,
        PageSettings? pageSettingsOverride = null,
        bool scheduleInitialLayout = true)
    {
        ArgumentNullException.ThrowIfNull(session);

        DetachSession();

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _activeSession = session;
            _pageSettingsOverride = pageSettingsOverride;
        }

        if (scheduleInitialLayout)
        {
            _ = ScheduleIfNeeded(session, pageSettingsOverride, force: true);
        }
    }

    public void DetachSession()
    {
        EditorSession? previousSession;
        lock (_sync)
        {
            previousSession = _activeSession;
            _activeSession = null;
            _latestRequestedIdentity = null;
            _lastInputKey = null;
            _pageSettingsOverride = null;
        }

        previousSession?.CancelActiveLayout();

        CurrentLayout = null;
        PublishedIdentity = null;
        LatestRequestedIdentity = null;
        LastError = null;
        IsLayoutInProgress = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool ScheduleIfNeeded(
        EditorSession session,
        PageSettings? pageSettingsOverride = null,
        bool force = false)
    {
        ArgumentNullException.ThrowIfNull(session);

        DocumentSnapshot layoutSnapshotInput;
        PageSettings effectivePageSettings;
        ChangeSet? changeSet;

        lock (_sync)
        {
            if (_disposed || !ReferenceEquals(_activeSession, session) || session.IsDisposed)
            {
                return false;
            }

            if (pageSettingsOverride is not null)
            {
                _pageSettingsOverride = pageSettingsOverride;
            }

            // Capture all immutable inputs synchronously before dispatch.
            var currentSnapshot = session.CurrentSnapshot;
            var previewDocument = session.PreviewDocument;
            var visualDrag = session.ActiveVisualDrag;
            effectivePageSettings = pageSettingsOverride ?? _pageSettingsOverride ?? previewDocument.PageSettings;

            var inputKey = new ScheduledLayoutInputKey(
                session.SessionId,
                currentSnapshot.Document.DocumentId,
                currentSnapshot.Revision,
                visualDrag,
                effectivePageSettings);

            if (!force && Equals(_lastInputKey, inputKey))
            {
                return false;
            }

            _lastInputKey = inputKey;

            var isPreview = visualDrag is not null;
            layoutSnapshotInput = isPreview
                ? new DocumentSnapshot(previewDocument, currentSnapshot.Revision)
                : currentSnapshot;
            changeSet = !isPreview &&
                        session.LastChangeSet is { } lastChange &&
                        lastChange.BaseRevision is { } baseRev &&
                        baseRev.Next() == currentSnapshot.Revision
                ? lastChange
                : null;
        }

        var lease = session.BeginLayoutRequest();
        if (lease.Identity.RequestSequence == 0 || lease.Token.IsCancellationRequested)
        {
            lease.Dispose();
            return false;
        }

        lock (_sync)
        {
            if (_disposed || !ReferenceEquals(_activeSession, session))
            {
                lease.Dispose();
                return false;
            }

            _latestRequestedIdentity = lease.Identity;
        }

        LatestRequestedIdentity = lease.Identity;
        IsLayoutInProgress = true;
        StateChanged?.Invoke(this, EventArgs.Empty);

        Task? jobTask = null;
        jobTask = RunJobAsync(session, lease, layoutSnapshotInput, effectivePageSettings, changeSet, () => jobTask!);

        lock (_sync)
        {
            if (!jobTask.IsCompleted)
            {
                _inFlightJobs.Add(jobTask);
            }
        }

        return true;
    }

    public async Task WaitForIdleAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            Task[] snapshot;
            lock (_sync)
            {
                if (_inFlightJobs.Count == 0)
                {
                    return;
                }

                snapshot = [.. _inFlightJobs];
            }

            await Task.WhenAll(snapshot).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RunJobAsync(
        EditorSession session,
        LayoutJobLease lease,
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet,
        Func<Task> selfAccessor)
    {
        var identity = lease.Identity;
        var opId = _logger.BeginOperation("Layout.ComputePaged");
        Result<LayoutSnapshot, Diagnostic>? outcome = null;
        var wasCanceled = false;

        try
        {
            try
            {
                outcome = await _layoutEngine
                    .LayoutAsync(snapshot, pageSettings, changeSet, lease.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                wasCanceled = true;
                _logger.CompleteOperation(opId, "Layout.ComputePaged");
            }
            catch (ObjectDisposedException) when (lease.Token.IsCancellationRequested || IsDisposedOrDetached(session))
            {
                wasCanceled = true;
                _logger.CompleteOperation(opId, "Layout.ComputePaged");
            }
            catch (Exception ex)
            {
                _logger.LogError(opId, "Layout.ComputePaged", DiagnosticCodes.LayoutExecutionFailed, ex);
                outcome = Result.Fail<LayoutSnapshot>(Diagnostic.Error(
                    DiagnosticCodes.LayoutExecutionFailed,
                    "Paged layout failed unexpectedly."));
            }
            finally
            {
                // Release the lease before marshaling so superseded cleanup runs early
                // and cannot cancel or clear a newer request.
                lease.Dispose();
            }

            if (wasCanceled)
            {
                await MarshalToUiAsync(() => ClearInProgressIfStillCurrentOnUiThread(session, identity))
                    .ConfigureAwait(false);
                return;
            }

            if (outcome is { } result)
            {
                if (result.IsFailure)
                {
                    _logger.LogDiagnostic(opId, "Layout.ComputePaged", result.Error);
                }
                else
                {
                    _logger.CompleteOperation(opId, "Layout.ComputePaged");
                }

                await MarshalToUiAsync(() => ApplyOutcomeOnUiThread(session, identity, pageSettings, result))
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            lock (_sync)
            {
                _inFlightJobs.Remove(selfAccessor());
            }
        }
    }

    private void ApplyOutcomeOnUiThread(
        EditorSession session,
        LayoutJobIdentity identity,
        PageSettings pageSettings,
        Result<LayoutSnapshot, Diagnostic> outcome)
    {
        if (!IsStillCurrentOnUiThread(session, identity))
        {
            return;
        }

        if (outcome.IsSuccess)
        {
            CurrentLayout = outcome.Value;
            PublishedIdentity = identity;
            LastError = null;
            IsLayoutInProgress = false;
            PublishedCount++;
            LayoutPublished?.Invoke(this, new PagedLayoutPublication(identity, outcome.Value, pageSettings));
            StateChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        LastError = outcome.Error;
        IsLayoutInProgress = false;
        LayoutFailed?.Invoke(this, new PagedLayoutFailure(identity, outcome.Error));
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClearInProgressIfStillCurrentOnUiThread(
        EditorSession session,
        LayoutJobIdentity identity)
    {
        if (!IsStillCurrentOnUiThread(session, identity))
        {
            return;
        }

        IsLayoutInProgress = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool IsStillCurrentOnUiThread(EditorSession session, LayoutJobIdentity identity)
    {
        lock (_sync)
        {
            if (_disposed ||
                !ReferenceEquals(_activeSession, session) ||
                _latestRequestedIdentity != identity)
            {
                return false;
            }
        }

        return session.IsLayoutJobCurrent(identity);
    }

    private bool IsDisposedOrDetached(EditorSession session)
    {
        lock (_sync)
        {
            return _disposed || !ReferenceEquals(_activeSession, session);
        }
    }

    private Task MarshalToUiAsync(Action action)
    {
        if (_uiDispatcher.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _uiDispatcher.Post(() =>
        {
            try
            {
                action();
                tcs.TrySetResult();
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }

    public void Dispose()
    {
        EditorSession? previousSession;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            previousSession = _activeSession;
            _activeSession = null;
            _latestRequestedIdentity = null;
            _lastInputKey = null;
            _pageSettingsOverride = null;
        }

        previousSession?.CancelActiveLayout();

        CurrentLayout = null;
        PublishedIdentity = null;
        LatestRequestedIdentity = null;
        LastError = null;
        IsLayoutInProgress = false;
    }

    private sealed record ScheduledLayoutInputKey(
        SessionId SessionId,
        DocumentId DocumentId,
        DocumentRevision Revision,
        VisualDragPreviewState? VisualDrag,
        PageSettings EffectivePageSettings);
}
