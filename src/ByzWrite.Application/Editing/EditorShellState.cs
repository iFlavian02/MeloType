namespace ByzWrite.Application.Editing;

/// <summary>
/// Immutable snapshot of the editor shell UI state.
/// </summary>
public sealed record EditorShellState(
    EditorMode ActiveMode,
    bool IsSidePanelOpen,
    bool HasOpenDocument,
    long DocumentRevision,
    string? DocumentTitle)
{
    public static EditorShellState Empty => new(
        ActiveMode: EditorMode.Neume,
        IsSidePanelOpen: true,
        HasOpenDocument: false,
        DocumentRevision: 0,
        DocumentTitle: null);
}
