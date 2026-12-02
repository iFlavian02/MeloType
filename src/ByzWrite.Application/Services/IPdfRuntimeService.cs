namespace ByzWrite.Application.Services;

/// <summary>
/// Reports readiness of the vector PDF export and PDF rasterization backend.
/// </summary>
public interface IPdfRuntimeService
{
    BackendRuntimeInfo GetBackendInfo();
}
