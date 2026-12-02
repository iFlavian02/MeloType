namespace ByzWrite.Application.Services;

/// <summary>
/// Reports readiness of the cross-platform PCM audio output backend.
/// </summary>
public interface IAudioBackendService
{
    BackendRuntimeInfo GetBackendInfo();
}
