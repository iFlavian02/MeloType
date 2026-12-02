using ByzWrite.Application.Editing;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class EditorShellControllerTests
{
    [Fact]
    public void Initial_state_is_neume_mode_with_no_open_document()
    {
        var controller = new EditorShellController(NullOperationLogger.Instance);

        Assert.Equal(EditorMode.Neume, controller.CurrentState.ActiveMode);
        Assert.True(controller.CurrentState.IsSidePanelOpen);
        Assert.False(controller.CurrentState.HasOpenDocument);
        Assert.Equal(0, controller.CurrentState.DocumentRevision);
        Assert.Null(controller.CurrentState.DocumentTitle);
    }

    [Theory]
    [InlineData(EditorMode.Ison)]
    [InlineData(EditorMode.FreeText)]
    [InlineData(EditorMode.Lyrics)]
    [InlineData(EditorMode.Neume)]
    public void SwitchMode_without_document_updates_mode_and_preserves_document_state(EditorMode targetMode)
    {
        var controller = new EditorShellController(NullOperationLogger.Instance);
        if (targetMode == EditorMode.Neume)
        {
            controller.SwitchMode(EditorMode.FreeText);
        }

        EditorShellState? observed = null;
        controller.StateChanged += (_, s) => observed = s;

        var next = controller.SwitchMode(targetMode);

        Assert.NotNull(observed);
        Assert.Equal(targetMode, next.ActiveMode);
        Assert.Equal(next, observed);
        Assert.False(next.HasOpenDocument);
        Assert.Equal(0, next.DocumentRevision);
        Assert.Null(next.DocumentTitle);
    }

    [Fact]
    public void ToggleSidePanel_updates_visibility_without_modifying_mode_or_document()
    {
        var controller = new EditorShellController(NullOperationLogger.Instance);
        controller.SwitchMode(EditorMode.Lyrics);

        var collapsed = controller.ToggleSidePanel();
        Assert.False(collapsed.IsSidePanelOpen);
        Assert.Equal(EditorMode.Lyrics, collapsed.ActiveMode);
        Assert.False(collapsed.HasOpenDocument);
        Assert.Equal(0, collapsed.DocumentRevision);

        var expanded = controller.ToggleSidePanel();
        Assert.True(expanded.IsSidePanelOpen);
        Assert.Equal(EditorMode.Lyrics, expanded.ActiveMode);
    }
}
