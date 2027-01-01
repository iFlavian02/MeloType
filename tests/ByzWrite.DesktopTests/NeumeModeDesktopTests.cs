using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class NeumeModeDesktopTests
{
    [AvaloniaFact]
    public void NewDocument_and_NeumeMode_keyboard_workflow_renders_clusters_and_shows_diagnostic_feedback()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            Assert.False(vm.HasOpenDocument);

            vm.NewDocumentCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            Assert.True(vm.HasOpenDocument);
            Assert.NotNull(vm.ActiveSession);
            Assert.NotNull(vm.ActiveLineLayout);
            Assert.NotEmpty(vm.BaseNeumeItems);

            var editorSurface = window.FindControl<EditorSurfaceControl>("EditorSurface");
            Assert.NotNull(editorSurface);
            Assert.True(editorSurface.IsFocused);

            // Insert Oligon (O -> O) + Klasma (T -> T -> 1 Above) + Gorgon (G -> G -> 1 Above)
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.G, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.G, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);

            Assert.Equal(3, vm.DocumentRevision);
            Assert.False(vm.HasFeedback);
            Assert.NotNull(vm.ActiveLineLayout);
            Assert.NotEmpty(vm.ActiveLineLayout.Line.GlyphRuns);

            var para = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            var cluster = Assert.IsType<NeumeCluster>(Assert.Single(para.Inlines));
            Assert.Equal(new SignId("neume.oligon"), cluster.BaseSignId);
            Assert.Equal(2, cluster.Components.Length);

            // Invalid Hapli (. -> .) -> shows diagnostic feedback without bumping revision
            window.KeyPressQwerty(PhysicalKey.Period, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Period, RawInputModifiers.None);
            Assert.True(vm.HasFeedback);
            Assert.Contains(DiagnosticCodes.CatMutuallyExclusiveComponents, vm.FeedbackMessage, StringComparison.Ordinal);
            Assert.Equal(3, vm.DocumentRevision);

            // . -> Shift+. replaces Klasma with Hapli cleanly
            window.KeyPressQwerty(PhysicalKey.Period, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Period, RawInputModifiers.Shift);
            Assert.False(vm.HasFeedback);
            Assert.Equal(4, vm.DocumentRevision);

            // Backspace deletes entire cluster (EC01)
            window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
            var updatedPara = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
            Assert.Empty(updatedPara.Inlines);
        }
        finally
        {
            window.Close();
        }
    }
}
