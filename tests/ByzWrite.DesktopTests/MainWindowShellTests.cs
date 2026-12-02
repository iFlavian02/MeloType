using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using ByzWrite.Application.Editing;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Resources;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class MainWindowShellTests
{
    [AvaloniaFact]
    public void MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            var menu = window.FindControl<Menu>("MainMenu");
            Assert.NotNull(menu);
            Assert.Equal(5, menu.Items.Count);

            var emptySurface = window.FindControl<Border>("EmptyDocumentSurface");
            Assert.NotNull(emptySurface);
            Assert.True(emptySurface.IsVisible);

            var sidePanel = window.FindControl<Border>("SidePanel");
            Assert.NotNull(sidePanel);
            Assert.True(sidePanel.IsVisible);

            viewModel.ToggleSidePanelCommand.Execute(null);
            Assert.False(sidePanel.IsVisible);

            viewModel.ToggleSidePanelCommand.Execute(null);
            Assert.True(sidePanel.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Switching_modes_via_toolbar_and_F9_to_F12_updates_ui_without_modifying_document()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            var neumeBtn = window.FindControl<ToggleButton>("ModeNeumeButton");
            var isonBtn = window.FindControl<ToggleButton>("ModeIsonButton");
            var freeTextBtn = window.FindControl<ToggleButton>("ModeFreeTextButton");
            var lyricsBtn = window.FindControl<ToggleButton>("ModeLyricsButton");
            var statusModeText = window.FindControl<TextBlock>("StatusModeText");

            Assert.NotNull(neumeBtn);
            Assert.NotNull(isonBtn);
            Assert.NotNull(freeTextBtn);
            Assert.NotNull(lyricsBtn);
            Assert.NotNull(statusModeText);

            Assert.True(neumeBtn.IsChecked);

            window.KeyPressQwerty(PhysicalKey.F11, RawInputModifiers.None);
            Assert.Equal(EditorMode.FreeText, viewModel.ActiveMode);
            Assert.True(freeTextBtn.IsChecked);
            Assert.False(neumeBtn.IsChecked);
            Assert.Contains(UiStrings.ModeFreeTextLabel, statusModeText.Text, StringComparison.Ordinal);

            window.KeyPressQwerty(PhysicalKey.F12, RawInputModifiers.None);
            Assert.Equal(EditorMode.Lyrics, viewModel.ActiveMode);
            Assert.True(lyricsBtn.IsChecked);

            window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.None);
            Assert.Equal(EditorMode.Ison, viewModel.ActiveMode);
            Assert.True(isonBtn.IsChecked);

            window.KeyPressQwerty(PhysicalKey.F9, RawInputModifiers.None);
            Assert.Equal(EditorMode.Neume, viewModel.ActiveMode);
            Assert.True(neumeBtn.IsChecked);

            Assert.False(viewModel.HasOpenDocument);
            Assert.Equal(0, viewModel.DocumentRevision);
        }
        finally
        {
            window.Close();
        }
    }
}
