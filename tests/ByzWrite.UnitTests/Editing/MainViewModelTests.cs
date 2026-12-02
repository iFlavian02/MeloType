using ByzWrite.Application.Editing;
using ByzWrite.Desktop.Resources;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class MainViewModelTests
{
    [Fact]
    public void UiStrings_provide_non_empty_english_defaults()
    {
        Assert.Equal("ByzWrite", UiStrings.AppTitle);
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.MenuFile));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.MenuEdit));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.MenuView));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.MenuPlayback));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.MenuTools));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.EmptyDocumentTitle));
        Assert.False(string.IsNullOrWhiteSpace(UiStrings.SidePanelTitle));

        foreach (var mode in Enum.GetValues<EditorMode>())
        {
            Assert.False(string.IsNullOrWhiteSpace(UiStrings.GetModeLabel(mode)));
            Assert.False(string.IsNullOrWhiteSpace(UiStrings.GetModeDescription(mode)));
        }
    }

    [Fact]
    public void SwitchModeCommand_updates_flags_and_labels_without_document()
    {
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance);

        Assert.True(vm.IsNeumeMode);
        Assert.False(vm.HasOpenDocument);
        Assert.Equal(0, vm.DocumentRevision);

        vm.SwitchModeCommand.Execute(EditorMode.FreeText);

        Assert.Equal(EditorMode.FreeText, vm.ActiveMode);
        Assert.True(vm.IsFreeTextMode);
        Assert.False(vm.IsNeumeMode);
        Assert.Equal(UiStrings.ModeFreeTextLabel, vm.ActiveModeLabel);
        Assert.False(vm.HasOpenDocument);
        Assert.Equal(0, vm.DocumentRevision);
    }
}
