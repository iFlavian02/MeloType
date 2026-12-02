using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ByzWrite.Application.Logging;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace ByzWrite.Desktop;

public partial class App : Avalonia.Application
{
    private readonly Action<IServiceCollection>? _configureOverrides;
    private ServiceProvider? _serviceProvider;

    public App()
        : this(null)
    {
    }

    public App(Action<IServiceCollection>? configureOverrides)
    {
        _configureOverrides = configureOverrides;
    }

    public IServiceProvider? Services => _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _serviceProvider = CompositionRoot.BuildServiceProvider(_configureOverrides);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var logger = _serviceProvider.GetRequiredService<IOperationLogger>();
            var startupOp = logger.BeginOperation("App.Startup");
            desktop.MainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            logger.CompleteOperation(startupOp, "App.Startup");

            desktop.Exit += (_, _) =>
            {
                _serviceProvider?.Dispose();
                _serviceProvider = null;
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
