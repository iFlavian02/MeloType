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

    [AvaloniaFact]
    public void Ribbon_tabs_switch_active_panel_and_read_view_toggles_chrome()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            var neumePanel = window.FindControl<StackPanel>("RibbonPanelNeumeEditing");
            var textPanel = window.FindControl<StackPanel>("RibbonPanelTextFormatting");
            var layoutPanel = window.FindControl<StackPanel>("RibbonPanelPageLayout");
            var playbackPanel = window.FindControl<StackPanel>("RibbonPanelPlayback");
            var aiPanel = window.FindControl<StackPanel>("RibbonPanelAiTranscribe");
            var ribbonChrome = window.FindControl<StackPanel>("RibbonChrome");
            var rulerBar = window.FindControl<Border>("PageRulerBar");
            var sidePanel = window.FindControl<Border>("SidePanel");

            Assert.NotNull(neumePanel);
            Assert.NotNull(textPanel);
            Assert.NotNull(layoutPanel);
            Assert.NotNull(playbackPanel);
            Assert.NotNull(aiPanel);
            Assert.NotNull(ribbonChrome);
            Assert.NotNull(rulerBar);
            Assert.NotNull(sidePanel);

            Assert.True(neumePanel.IsVisible);
            Assert.False(textPanel.IsVisible);

            viewModel.SelectRibbonTabCommand.Execute(RibbonTab.TextFormatting);
            Assert.False(neumePanel.IsVisible);
            Assert.True(textPanel.IsVisible);

            viewModel.SelectRibbonTabCommand.Execute(RibbonTab.PageLayout);
            Assert.True(layoutPanel.IsVisible);
            Assert.False(textPanel.IsVisible);

            viewModel.SelectRibbonTabCommand.Execute(RibbonTab.Playback);
            Assert.True(playbackPanel.IsVisible);
            Assert.False(layoutPanel.IsVisible);

            viewModel.SelectRibbonTabCommand.Execute(RibbonTab.AiTranscribe);
            Assert.True(aiPanel.IsVisible);
            Assert.False(playbackPanel.IsVisible);

            viewModel.SetReadViewCommand.Execute(null);
            Assert.True(viewModel.IsReadView);
            Assert.False(ribbonChrome.IsVisible);
            Assert.False(rulerBar.IsVisible);
            Assert.False(sidePanel.IsVisible);

            viewModel.SetSinglePageViewCommand.Execute(null);
            Assert.True(viewModel.IsSinglePageView);
            Assert.True(ribbonChrome.IsVisible);
            Assert.True(rulerBar.IsVisible);
            Assert.True(sidePanel.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Zoom_slider_and_step_commands_sync_with_ZoomFactor_and_label()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            var slider = window.FindControl<Slider>("ZoomSlider");
            Assert.NotNull(slider);
            Assert.Equal(100.0, viewModel.ZoomPercent);
            Assert.Equal("100%", viewModel.ZoomPercentLabel);

            viewModel.ZoomPercent = 120.0;
            Assert.Equal(1.2, viewModel.ZoomFactor, 2);
            Assert.Equal("120%", viewModel.ZoomPercentLabel);

            viewModel.ZoomStepInCommand.Execute(null);
            Assert.Equal(1.3, viewModel.ZoomFactor, 2);
            Assert.Equal(130.0, viewModel.ZoomPercent);
            Assert.Equal("130%", viewModel.ZoomPercentLabel);

            viewModel.ZoomStepOutCommand.Execute(null);
            Assert.Equal(1.2, viewModel.ZoomFactor, 2);
            Assert.Equal(120.0, viewModel.ZoomPercent);

            viewModel.ResetZoomCommand.Execute(null);
            Assert.Equal(1.0, viewModel.ZoomFactor, 2);
            Assert.Equal(100.0, viewModel.ZoomPercent);
            Assert.Equal("100%", viewModel.ZoomPercentLabel);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Command_search_filters_and_executes_commands_and_neume_signs()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            viewModel.CommandSearchQuery = "New Document";
            Assert.True(viewModel.IsCommandSearchOpen);
            Assert.Contains(viewModel.CommandSearchResults, static r => r.Id == "cmd.new");

            viewModel.ExecuteTopCommandSearchResultCommand.Execute(null);
            Assert.True(viewModel.HasOpenDocument);
            Assert.False(viewModel.IsCommandSearchOpen);
            Assert.Equal(string.Empty, viewModel.CommandSearchQuery);

            viewModel.CommandSearchQuery = "Oligon";
            Assert.True(viewModel.IsCommandSearchOpen);
            var oligonItem = Assert.Single(viewModel.CommandSearchResults, static r => r.NeumeSignId?.Value == "neume.oligon");
            viewModel.ExecuteCommandSearchItemCommand.Execute(oligonItem);

            Assert.Equal(1, viewModel.DocumentRevision);
            Assert.NotNull(viewModel.ActiveSession?.ActiveCluster);
            Assert.Equal("neume.oligon", viewModel.ActiveSession!.ActiveCluster!.BaseSignId.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Neume_editing_ribbon_nudge_and_style_controls_update_document_with_undo()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var viewModel = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            viewModel.NewDocumentCommand.Execute(null);
            Assert.True(viewModel.ActiveSession!.InsertNeumeCluster(new ByzWrite.Core.Documents.SignId("neume.oligon")).IsSuccess);
            var initialRev = viewModel.DocumentRevision;

            viewModel.NudgeVisualXCommand.Execute(0.05);
            Assert.True(viewModel.DocumentRevision > initialRev);
            Assert.Equal("0.05", viewModel.VisualOffsetXLabel);

            viewModel.UndoCommand.Execute(null);
            Assert.Equal("0", viewModel.VisualOffsetXLabel);

            var revBeforeSize = viewModel.DocumentRevision;
            viewModel.SelectedMusicFontSizePt = 30.0;
            Assert.True(viewModel.DocumentRevision > revBeforeSize);

            var revBeforeTracking = viewModel.DocumentRevision;
            viewModel.SelectedNeumeTracking = viewModel.NeumeTrackingChoices[2];
            Assert.True(viewModel.DocumentRevision > revBeforeTracking);

            var revBeforePageSize = viewModel.DocumentRevision;
            viewModel.SelectedPageSizePreset = viewModel.PageSizePresets[1];
            Assert.True(viewModel.DocumentRevision > revBeforePageSize);
            Assert.Equal(612.0, viewModel.ActiveSession.CurrentSnapshot.Document.PageSettings.WidthPt);
        }
        finally
        {
            window.Close();
        }
    }
}
