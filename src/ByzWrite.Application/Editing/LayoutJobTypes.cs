using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

/// <summary>
/// Immutable identity binding a background layout request to a specific session,
/// document identity, semantic revision, and monotonically increasing request sequence.
/// </summary>
public readonly record struct LayoutJobIdentity(
    SessionId SessionId,
    DocumentId DocumentId,
    DocumentRevision Revision,
    long RequestSequence);

/// <summary>
/// Disposable lease for a single background layout job issued by <see cref="EditorSession"/>.
/// Guarantees race-free cancellation and disposal without ever clearing or cancelling a newer request.
/// </summary>
public sealed class LayoutJobLease : IDisposable
{
    private readonly EditorSession _session;
    private readonly CancellationTokenSource? _cts;
    private readonly bool _autoDisposeOnCancel;
    private readonly System.Threading.Lock _ctsLock = new();
    private bool _cancelStarted;
    private bool _inCancel;
    private bool _disposeRequested;
    private bool _ctsDisposed;
    private int _leaseDisposed;

    internal LayoutJobLease(
        EditorSession session,
        LayoutJobIdentity identity,
        CancellationTokenSource? cts,
        bool autoDisposeOnCancel,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(session);

        _session = session;
        Identity = identity;
        _cts = cts;
        Token = token;
        _autoDisposeOnCancel = autoDisposeOnCancel;
    }

    public LayoutJobIdentity Identity { get; }

    public CancellationToken Token { get; }

    public bool IsCurrent => _session.IsLayoutJobCurrent(Identity);

    internal void CancelFromSession()
    {
        CancellationTokenSource? ctsToCancel;
        lock (_ctsLock)
        {
            if (_disposeRequested || _cancelStarted || _cts is null)
            {
                return;
            }

            _cancelStarted = true;
            _inCancel = true;
            ctsToCancel = _cts;
        }

        try
        {
            ctsToCancel.Cancel();
        }
        finally
        {
            CancellationTokenSource? ctsToDispose = null;
            lock (_ctsLock)
            {
                _inCancel = false;
                if ((_disposeRequested || _autoDisposeOnCancel) && !_ctsDisposed)
                {
                    _ctsDisposed = true;
                    ctsToDispose = _cts;
                }
            }

            ctsToDispose?.Dispose();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _leaseDisposed, 1) != 0)
        {
            return;
        }

        _session.ReleaseLayoutJob(this);

        CancellationTokenSource? ctsToDispose = null;
        lock (_ctsLock)
        {
            _disposeRequested = true;
            if (!_inCancel && !_ctsDisposed && _cts is not null)
            {
                _ctsDisposed = true;
                ctsToDispose = _cts;
            }
        }

        ctsToDispose?.Dispose();
    }
}
