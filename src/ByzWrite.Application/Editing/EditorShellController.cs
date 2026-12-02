using ByzWrite.Application.Logging;

namespace ByzWrite.Application.Editing;

/// <summary>
/// Default thread-safe shell controller managing mode switching and side panel visibility.
/// </summary>
public sealed class EditorShellController : IEditorShellController
{
    private readonly IOperationLogger _logger;
    private readonly Lock _sync = new();
    private EditorShellState _state = EditorShellState.Empty;

    public EditorShellController(IOperationLogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public EditorShellState CurrentState
    {
        get
        {
            lock (_sync)
            {
                return _state;
            }
        }
    }

    public event EventHandler<EditorShellState>? StateChanged;

    public EditorShellState SwitchMode(EditorMode mode)
    {
        var operationId = _logger.BeginOperation($"Shell.SwitchMode.{mode}");
        EditorShellState next;
        lock (_sync)
        {
            if (_state.ActiveMode == mode)
            {
                _logger.CompleteOperation(operationId, $"Shell.SwitchMode.{mode}");
                return _state;
            }

            next = _state with { ActiveMode = mode };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        _logger.CompleteOperation(operationId, $"Shell.SwitchMode.{mode}");
        return next;
    }

    public EditorShellState SetSidePanelOpen(bool isOpen)
    {
        var operationName = isOpen ? "Shell.SidePanel.Open" : "Shell.SidePanel.Close";
        var operationId = _logger.BeginOperation(operationName);
        EditorShellState next;
        lock (_sync)
        {
            if (_state.IsSidePanelOpen == isOpen)
            {
                _logger.CompleteOperation(operationId, operationName);
                return _state;
            }

            next = _state with { IsSidePanelOpen = isOpen };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        _logger.CompleteOperation(operationId, operationName);
        return next;
    }

    public EditorShellState ToggleSidePanel()
    {
        var operationId = _logger.BeginOperation("Shell.SidePanel.Toggle");
        EditorShellState next;
        lock (_sync)
        {
            next = _state with { IsSidePanelOpen = !_state.IsSidePanelOpen };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        _logger.CompleteOperation(operationId, "Shell.SidePanel.Toggle");
        return next;
    }
}
