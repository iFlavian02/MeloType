using ByzWrite.Application.Services;
using SoundFlow.Backends.MiniAudio;

namespace ByzWrite.Infrastructure.Audio;

/// <summary>
/// Reports readiness of the SoundFlow MiniAudio PCM backend without requiring active audio hardware at startup.
/// </summary>
public sealed class SoundFlowAudioBackendService : IAudioBackendService
{
    public BackendRuntimeInfo GetBackendInfo()
    {
        var version = typeof(MiniAudioEngine).Assembly.GetName().Version?.ToString() ?? "unknown";
        return new BackendRuntimeInfo(
            Subsystem: "Audio",
            BackendName: "SoundFlow.MiniAudio",
            Version: version,
            IsAvailable: true,
            StatusSummary: "SoundFlow MiniAudio PCM output ready");
    }
}
