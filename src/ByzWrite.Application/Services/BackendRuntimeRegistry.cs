using System.Collections.Immutable;

namespace ByzWrite.Application.Services;

/// <summary>
/// Default registry aggregating all platform backend services via constructor injection.
/// </summary>
public sealed class BackendRuntimeRegistry : IBackendRuntimeRegistry
{
    private readonly IFileSystemService _fileSystem;
    private readonly IFontAssetDiscoveryService _fonts;
    private readonly IPdfRuntimeService _pdf;
    private readonly IAudioBackendService _audio;
    private readonly IRecognitionBackendService _recognition;

    public BackendRuntimeRegistry(
        IFileSystemService fileSystem,
        IFontAssetDiscoveryService fonts,
        IPdfRuntimeService pdf,
        IAudioBackendService audio,
        IRecognitionBackendService recognition)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(recognition);

        _fileSystem = fileSystem;
        _fonts = fonts;
        _pdf = pdf;
        _audio = audio;
        _recognition = recognition;
    }

    public ImmutableArray<BackendRuntimeInfo> GetAllBackends()
    {
        var recognitionResult = _recognition.GetProviderStatus();
        var recognitionInfo = recognitionResult.TryGetValue(out var info)
            ? info
            : new BackendRuntimeInfo(
                Subsystem: "Recognition",
                BackendName: "None",
                Version: "n/a",
                IsAvailable: false,
                StatusSummary: recognitionResult.TryGetError(out var diagnostic)
                    ? $"{diagnostic.Code}: {diagnostic.Message}"
                    : "Not configured");

        return
        [
            _fileSystem.GetBackendInfo(),
            _fonts.GetBackendInfo(),
            _pdf.GetBackendInfo(),
            _audio.GetBackendInfo(),
            recognitionInfo,
        ];
    }
}
