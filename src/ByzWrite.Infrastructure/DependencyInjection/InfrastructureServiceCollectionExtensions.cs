using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Infrastructure.Audio;
using ByzWrite.Infrastructure.Catalog;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Images;
using ByzWrite.Infrastructure.Logging;
using ByzWrite.Infrastructure.Pdf;
using ByzWrite.Infrastructure.Recognition;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Pagination;
using ByzWrite.Layout.Preflight;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Synthesis;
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
        services.AddSingleton<INotationCatalogProvider, FileNotationCatalogProvider>();
        services.AddSingleton<IFileSystemService, LocalFileSystemService>();
        services.AddSingleton<IAtomicFileCommitter, LocalAtomicFileCommitter>();
        services.AddSingleton<IProjectStore, PsbookProjectStore>();
        services.AddSingleton<IImageAssetLoader, SkiaImageAssetLoader>();
        services.AddSingleton<IImageSourceDecoder, SkiaImageSourceDecoder>();
        services.AddSingleton<ISourceCropPreparer, SkiaSourceCropPreparer>();
        services.AddSingleton(_ => new RecoveryStoreOptions());
        services.AddSingleton<IRecoveryStore, LocalRecoveryStore>();
        services.AddSingleton<IFontAssetDiscoveryService, HarfBuzzFontAssetDiscoveryService>();
        services.AddSingleton(_ => FontResolverOptions.CreateDefault());
        services.AddSingleton<DefaultFontResolver>();
        services.AddSingleton<IFontResolver>(static sp => sp.GetRequiredService<DefaultFontResolver>());
        services.AddSingleton<ILoadedFontProvider>(static sp => sp.GetRequiredService<DefaultFontResolver>());
        services.AddSingleton<IDocumentResourcePreflightService, DocumentResourcePreflightService>();
        services.AddSingleton(_ => new TextShaperOptions());
        services.AddSingleton<ITextShaper, HarfBuzzTextShaper>();
        services.AddSingleton<INotationGlyphMetricsProvider, HarfBuzzNotationGlyphMetricsProvider>();
        services.AddSingleton<ClusterComposer>();
        services.AddSingleton<INotationMetrics>(static sp => sp.GetRequiredService<ClusterComposer>());
        services.AddSingleton<SingleLineLayoutEngine>();
        services.AddSingleton<DocumentLayoutEngine>();
        services.AddSingleton<ILayoutEngine>(static sp => sp.GetRequiredService<DocumentLayoutEngine>());
        services.AddSingleton<SkiaDisplayListRenderer>();
        services.AddSingleton<SkiaPagePictureCache>(static sp => new SkiaPagePictureCache(sp.GetRequiredService<SkiaDisplayListRenderer>()));
        services.AddSingleton<SkiaPdfExporter>();
        services.AddSingleton<IPdfExporter>(static sp => sp.GetRequiredService<SkiaPdfExporter>());
        services.AddSingleton<IPdfRasterizer, PdfToImageRasterizer>();
        services.AddSingleton<IPdfRuntimeService, SkiaPdfRuntimeService>();
        services.AddSingleton<IAudioBackendService, SoundFlowAudioBackendService>();
        services.AddSingleton<IScoreInterpreter, CatalogBackedScoreInterpreter>();
        services.AddSingleton<ITimelineSynthesizer, TwoVoicePcmSynthesizer>();
        services.AddSingleton<IAudioOutput, SoundFlowAudioOutput>();
        services.AddSingleton<IRecognitionBackendService, DefaultRecognitionBackendService>();

        return services;
    }
}
