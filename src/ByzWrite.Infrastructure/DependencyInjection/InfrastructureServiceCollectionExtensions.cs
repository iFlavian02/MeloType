using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Infrastructure.Audio;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Logging;
using ByzWrite.Infrastructure.Pdf;
using ByzWrite.Infrastructure.Recognition;
using ByzWrite.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace ByzWrite.Infrastructure.DependencyInjection;

/// <summary>
/// Registers concrete infrastructure implementations for ByzWrite services.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddByzWriteInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IOperationLogger, StructuredOperationLogger>();
        services.AddSingleton<IFileSystemService, LocalFileSystemService>();
        services.AddSingleton<IFontAssetDiscoveryService, HarfBuzzFontAssetDiscoveryService>();
        services.AddSingleton<IPdfRuntimeService, SkiaPdfRuntimeService>();
        services.AddSingleton<IAudioBackendService, SoundFlowAudioBackendService>();
        services.AddSingleton<IRecognitionBackendService, DefaultRecognitionBackendService>();

        return services;
    }
}
