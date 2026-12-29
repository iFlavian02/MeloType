using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ByzWrite.Desktop.Composition;

/// <summary>
/// Application composition root configuring DI services, logging, infrastructure backends, and UI shell.
/// </summary>
public static class CompositionRoot
{
    public static ServiceProvider BuildServiceProvider(Action<IServiceCollection>? configureOverrides = null)
    {
        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddDebug();
            builder.AddConsole();
        });

        services.AddByzWriteInfrastructure();

        services.AddSingleton<IEditorShellController, EditorShellController>();
        services.AddSingleton<IBackendRuntimeRegistry, BackendRuntimeRegistry>();
        services.AddSingleton<IInternalClipboard, InMemoryClipboard>();
        services.AddSingleton<IProjectFileDialogService, AvaloniaProjectFileDialogService>();
        services.AddSingleton<IClipboardImageService, AvaloniaClipboardImageService>();
        services.AddSingleton<IKoronaDurationPromptService, AvaloniaKoronaDurationPromptService>();
        services.AddSingleton<IUiThreadDispatcher, AvaloniaUiThreadDispatcher>();
        services.AddSingleton(_ => new AutosaveOptions());
        services.AddSingleton<ILinePreviewPainter, SkiaLinePreviewPainter>();
        services.AddSingleton<IPagedSurfacePainter, SkiaPagedSurfacePainter>();

        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();

        configureOverrides?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
    }
}
