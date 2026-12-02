namespace ByzWrite.Application.Editing;

/// <summary>
/// Controls shell-level editing mode and side panel state without mutating document content.
/// </summary>
public interface IEditorShellController
{
    EditorShellState CurrentState { get; }

    event EventHandler<EditorShellState>? StateChanged;

    EditorShellState SwitchMode(EditorMode mode);

    EditorShellState SetSidePanelOpen(bool isOpen);

    EditorShellState ToggleSidePanel();
}
