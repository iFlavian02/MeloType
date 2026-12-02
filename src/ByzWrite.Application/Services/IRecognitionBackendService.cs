using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Reports configuration and availability status of the AI transcription provider.
/// </summary>
public interface IRecognitionBackendService
{
    Result<BackendRuntimeInfo, Diagnostic> GetProviderStatus();
}
