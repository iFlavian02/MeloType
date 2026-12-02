namespace ByzWrite.Application.Editing;

/// <summary>
/// Default thread-safe shell controller managing mode switching and side panel visibility.
/// </summary>
public sealed class EditorShellController : IEditorShellController
{
    private readonly Lock _sync = new();
    private EditorShellState _state = EditorShellState.Empty;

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
        EditorShellState next;
        lock (_sync)
        {
            if (_state.ActiveMode == mode)
            {
                return _state;
            }

            next = _state with { ActiveMode = mode };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        return next;
    }

    public EditorShellState SetSidePanelOpen(bool isOpen)
    {
        EditorShellState next;
        lock (_sync)
        {
            if (_state.IsSidePanelOpen == isOpen)
            {
                return _state;
            }

            next = _state with { IsSidePanelOpen = isOpen };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        return next;
    }

    public EditorShellState ToggleSidePanel()
    {
        EditorShellState next;
        lock (_sync)
        {
            next = _state with { IsSidePanelOpen = !_state.IsSidePanelOpen };
            _state = next;
        }

        StateChanged?.Invoke(this, next);
        return next;
    }
}
