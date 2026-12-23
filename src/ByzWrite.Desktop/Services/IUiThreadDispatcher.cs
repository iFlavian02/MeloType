using Avalonia.Threading;

namespace ByzWrite.Desktop.Services;

/// <summary>
/// Marshals UI-thread-owned derived state publication without coupling callers directly to Avalonia's static dispatcher.
/// </summary>
public interface IUiThreadDispatcher
{
    bool CheckAccess();

    void Post(Action action);
}

public sealed class AvaloniaUiThreadDispatcher : IUiThreadDispatcher
{
    public bool CheckAccess() => Dispatcher.UIThread.CheckAccess();

    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Dispatcher.UIThread.Post(action, DispatcherPriority.Normal);
    }
}

public sealed class SynchronizationContextUiDispatcher : IUiThreadDispatcher
{
    private readonly SynchronizationContext? _context;

    public SynchronizationContextUiDispatcher(SynchronizationContext? context = null)
    {
        _context = context ?? SynchronizationContext.Current;
    }

    public bool CheckAccess() => _context is null || SynchronizationContext.Current == _context;

    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_context is null)
        {
            action();
            return;
        }

        _context.Post(static state => ((Action)state!)(), action);
    }
}
