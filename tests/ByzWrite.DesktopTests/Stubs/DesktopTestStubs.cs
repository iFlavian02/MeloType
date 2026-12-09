using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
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

internal sealed class StubRecoveryStore : IRecoveryStore
{
    public Task<Result<RecoverySnapshotMetadata, Diagnostic>> SaveSnapshotAsync(
        RecoveryWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        var metadata = new RecoverySnapshotMetadata(
            ContractVersions.RecoveryMetadataSchemaVersion,
            request.RecoveryId,
            request.SessionId.Value,
            request.Document.DocumentId,
            request.Document.Metadata.Title,
            request.DocumentRevision,
            request.BaseSavedRevision,
            request.OriginalFilePath,
            request.OriginalFileLastWriteUtc,
            request.OriginalManifestSavedUtc,
            DateTimeOffset.UtcNow,
            $"{request.RecoveryId}.r{request.DocumentRevision.Value}.recovery.psbook");
        return Task.FromResult(Result.Ok(metadata));
    }

    public Task<Result<ImmutableArray<RecoverySnapshotCandidate>, Diagnostic>> ListSnapshotsAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Ok(ImmutableArray<RecoverySnapshotCandidate>.Empty));

    public Task<Result<RecoverySnapshotPackage, Diagnostic>> LoadSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Fail<RecoverySnapshotPackage>(
            DiagnosticCodes.RecoverySnapshotNotFound,
            $"Recovery snapshot '{recoveryId}' not found."));

    public Task<Result<Unit, Diagnostic>> DeleteSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Ok(Unit.Value));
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
        services.AddSingleton<IRecoveryStore, StubRecoveryStore>();
    }
}
