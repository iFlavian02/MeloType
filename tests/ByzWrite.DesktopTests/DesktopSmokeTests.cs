using Avalonia.Headless.XUnit;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class DesktopSmokeTests
{
    [AvaloniaFact]
    public void MainWindow_initializes_headlessly()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();

        window.Show();
        Assert.Equal("ByzWrite", window.Title);
        window.Close();
    }
}
