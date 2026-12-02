using Avalonia.Headless.XUnit;
using ByzWrite.Application.Editing;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class CompositionStartupTests
{
    [AvaloniaFact]
    public void Same_MainWindow_starts_with_stub_backends()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            Assert.Equal("ByzWrite", window.Title);
            Assert.Contains(vm.RegisteredBackends, static b => b.BackendName == "StubFonts");
            vm.SwitchModeCommand.Execute(EditorMode.Lyrics);
            Assert.Equal(EditorMode.Lyrics, vm.ActiveMode);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Same_MainWindow_starts_with_real_production_backends()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);

        window.Show();
        try
        {
            Assert.Equal("ByzWrite", window.Title);
            Assert.Contains(vm.RegisteredBackends, static b => b.BackendName == "HarfBuzzSharp" && b.IsAvailable);
            Assert.Contains(vm.RegisteredBackends, static b => b.BackendName == "SkiaSharp + PDFtoImage" && b.IsAvailable);
            Assert.Contains(vm.RegisteredBackends, static b => b.BackendName == "SoundFlow.MiniAudio" && b.IsAvailable);
            vm.SwitchModeCommand.Execute(EditorMode.Ison);
            Assert.Equal(EditorMode.Ison, vm.ActiveMode);
        }
        finally
        {
            window.Close();
        }
    }
}
