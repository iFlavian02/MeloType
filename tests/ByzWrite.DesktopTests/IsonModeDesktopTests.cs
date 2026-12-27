using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class IsonModeDesktopTests
{
    [AvaloniaFact]
    public void IsonMode_F10_workflow_distinguishes_None_Set_Stop_renders_without_autocopy_and_supports_UndoRedo()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            var isonPanel = window.FindControl<StackPanel>("IsonPalettePanel");
            var noneBadge = window.FindControl<Border>("IsonStateNoneBadge");
            var setBadge = window.FindControl<Border>("IsonStateSetBadge");
            var stopBadge = window.FindControl<Border>("IsonStateStopBadge");
            var endOfSectionText = window.FindControl<TextBlock>("IsonEndOfSectionText");

            Assert.NotNull(editorSurface);
            Assert.NotNull(isonPanel);
            Assert.NotNull(noneBadge);
            Assert.NotNull(setBadge);
            Assert.NotNull(stopBadge);
            Assert.NotNull(endOfSectionText);
            Assert.True(editorSurface.IsFocused);

            // Insert 3 neume clusters in Neume Mode: Oligon (O->O), Ison (I->I), Apostrophos (A->A)
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.I, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.I, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, vm.DocumentRevision);

            // Switch to Ison Mode via F10
            window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(EditorMode.Ison, vm.ActiveMode);
            Assert.True(isonPanel.IsVisible);
            Assert.Equal(8, vm.IsonPaletteItems.Length);

            // Move back to cluster 1 (Home -> Space)
            window.KeyPressQwerty(PhysicalKey.Home, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            // Cluster 1 initially has No local marker (None)
            Assert.True(noneBadge.IsVisible);
            Assert.False(setBadge.IsVisible);
            Assert.False(stopBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.None, editorSurface.ActiveClusterIsonVisualState);

            // Set Ison Pa via Digit2
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(4, vm.DocumentRevision);
            Assert.False(noneBadge.IsVisible);
            Assert.True(setBadge.IsVisible);
            Assert.False(stopBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.Set, editorSurface.ActiveClusterIsonVisualState);
            Assert.Contains("Pa", vm.ActiveIsonLocalStateLabel, StringComparison.Ordinal);

            // Verify layout renders ison glyph ONLY on cluster 1 (no auto-copy to clusters 2 & 3) and single voice
            Assert.NotNull(vm.ActiveLineLayout);
            Assert.Equal(3, vm.ActiveLineLayout.Fragments.Length);
            Assert.NotNull(vm.ActiveLineLayout.Fragments[0].IsonBoundsPt);
            Assert.Null(vm.ActiveLineLayout.Fragments[1].IsonBoundsPt);
            Assert.Null(vm.ActiveLineLayout.Fragments[2].IsonBoundsPt);
            Assert.Single(vm.ActiveSession!.CurrentSnapshot.Document.MusicSections);

            // Advance via Space to cluster 2 -> No local marker, continues Pa
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(noneBadge.IsVisible);
            Assert.False(setBadge.IsVisible);
            Assert.False(stopBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.None, editorSurface.ActiveClusterIsonVisualState);
            Assert.Contains("Pa", vm.ActiveIsonEffectiveStateLabel, StringComparison.Ordinal);

            // Advance via Space to cluster 3 and Stop ison via Digit0
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit0, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(5, vm.DocumentRevision);
            Assert.False(noneBadge.IsVisible);
            Assert.False(setBadge.IsVisible);
            Assert.True(stopBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.Stop, editorSurface.ActiveClusterIsonVisualState);
            Assert.NotNull(vm.ActiveLineLayout!.Fragments[0].IsonBoundsPt);
            Assert.Null(vm.ActiveLineLayout.Fragments[1].IsonBoundsPt);
            Assert.NotNull(vm.ActiveLineLayout.Fragments[2].IsonBoundsPt);

            // Space on last cluster shows end-of-section indicator without creating a 4th neume
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(endOfSectionText.IsVisible);
            Assert.Equal(3, ((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);

            // Backspace in Ison Mode clears local Stop on cluster 3 without deleting cluster 3
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(6, vm.DocumentRevision);
            Assert.Equal(3, ((FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
            Assert.True(noneBadge.IsVisible);
            Assert.False(stopBadge.IsVisible);
            Assert.Null(vm.ActiveLineLayout!.Fragments[2].IsonBoundsPt);

            // Undo restores Stop; Redo clears it again
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.True(stopBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.Stop, editorSurface.ActiveClusterIsonVisualState);

            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.True(noneBadge.IsVisible);
            Assert.Equal(IsonLocalMarkerState.None, editorSurface.ActiveClusterIsonVisualState);

            // Verify document validity
            Assert.Empty(DocumentValidator.Validate(vm.ActiveSession.CurrentSnapshot.Document, vm.ActiveSession.Catalog));
        }
        finally
        {
            window.Close();
        }
    }
}
