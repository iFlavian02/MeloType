using ByzWrite.Core.Results;

namespace ByzWrite.Playback.Contracts;

public sealed record AudioDeviceConfig(
    int SampleRateHz = 48000,
    int Channels = 2,
    string? DeviceId = null);

public interface IAudioOutput
{
    long CurrentSamplePosition { get; }

    bool IsPlaying { get; }

    Task<Result<Unit, Diagnostic>> StartAsync(
        Stream pcmStream,
        AudioDeviceConfig config,
        CancellationToken cancellationToken = default);

    Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default);
}
