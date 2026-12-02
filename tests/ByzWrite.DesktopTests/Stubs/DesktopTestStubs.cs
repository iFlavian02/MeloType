using System.Collections.Immutable;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;
using Microsoft.Extensions.DependencyInjection;

namespace ByzWrite.DesktopTests.Stubs;

internal sealed class StubOperationLogger : IOperationLogger
{
    public OperationId BeginOperation(string operationName) => OperationId.New();

    public void CompleteOperation(OperationId operationId, string operationName)
    {
    }

    public void LogDiagnostic(OperationId operationId, string operationName, Diagnostic diagnostic)
    {
    }

    public void LogError(OperationId operationId, string operationName, string errorCode, Exception exception)
    {
    }
}

internal sealed class StubFileSystemService : IFileSystemService
{
    public Result<string, Diagnostic> GetAppDataDirectory() => Result.Ok("stub://appdata");
    public bool FileExists(string path) => false;
    public BackendRuntimeInfo GetBackendInfo() => new("Storage", "StubStorage", "1.0-stub", true, "Stub");
}

internal sealed class StubFontAssetDiscoveryService : IFontAssetDiscoveryService
{
    public Result<ImmutableArray<string>, Diagnostic> DiscoverNotationProfiles(string assetsRootPath)
        => Result.Ok(ImmutableArray<string>.Empty);
    public BackendRuntimeInfo GetBackendInfo() => new("Fonts", "StubFonts", "1.0-stub", true, "Stub");
}

internal sealed class StubPdfRuntimeService : IPdfRuntimeService
{
    public BackendRuntimeInfo GetBackendInfo() => new("Pdf", "StubPdf", "1.0-stub", true, "Stub");
}

internal sealed class StubAudioBackendService : IAudioBackendService
{
    public BackendRuntimeInfo GetBackendInfo() => new("Audio", "StubAudio", "1.0-stub", true, "Stub");
}

internal sealed class StubRecognitionBackendService : IRecognitionBackendService
{
    public Result<BackendRuntimeInfo, Diagnostic> GetProviderStatus()
        => Result.Ok(new BackendRuntimeInfo("Recognition", "StubRecognition", "1.0-stub", true, "Stub"));
}

internal static class StubServiceOverrides
{
    public static void ApplyAll(IServiceCollection services)
    {
        services.AddSingleton<IOperationLogger, StubOperationLogger>();
        services.AddSingleton<IFileSystemService, StubFileSystemService>();
        services.AddSingleton<IFontAssetDiscoveryService, StubFontAssetDiscoveryService>();
        services.AddSingleton<IPdfRuntimeService, StubPdfRuntimeService>();
        services.AddSingleton<IAudioBackendService, StubAudioBackendService>();
        services.AddSingleton<IRecognitionBackendService, StubRecognitionBackendService>();
    }
}
