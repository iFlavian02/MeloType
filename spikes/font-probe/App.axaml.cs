using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ByzWrite.Spikes.FontProbe.Models;

namespace ByzWrite.Spikes.FontProbe;

public partial class App : Application
{
    private readonly ProbeDisplayList? _displayList;

    public App()
    {
    }

    public App(ProbeDisplayList displayList)
    {
        _displayList = displayList;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = _displayList is not null
                ? new MainWindow(_displayList)
                : new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
