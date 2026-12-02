using ByzWrite.Application.Services;
using ByzWrite.Core.Results;

namespace ByzWrite.Infrastructure.Recognition;

/// <summary>
/// Default recognition backend reporting explicit unconfigured state without storing or logging secrets.
/// </summary>
public sealed class DefaultRecognitionBackendService : IRecognitionBackendService
{
    public Result<BackendRuntimeInfo, Diagnostic> GetProviderStatus()
        => Result.Fail<BackendRuntimeInfo>(
            Diagnostic.Info("REC_PROVIDER_NOT_CONFIGURED", "No AI transcription provider is configured."));
}
