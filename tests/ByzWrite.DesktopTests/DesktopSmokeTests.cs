using Avalonia.Headless.XUnit;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class DesktopSmokeTests
{
    [AvaloniaFact]
    public void MainWindow_initializes_headlessly()
    {
        var window = new MainWindow
        {
            DataContext = new MainViewModel(),
        };

        window.Show();
        Assert.Equal("ByzWrite", window.Title);
        window.Close();
    }
}
