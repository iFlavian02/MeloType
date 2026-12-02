using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ByzWrite.Spikes.InputProbe.Services;

namespace ByzWrite.Spikes.InputProbe;

public partial class App : Application
{
    private readonly InputProbeController _controller;

    public App()
    {
        _controller = new InputProbeController();
    }

    public App(InputProbeController controller)
    {
        _controller = controller;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow(_controller);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
