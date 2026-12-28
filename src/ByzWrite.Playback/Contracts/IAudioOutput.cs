using ByzWrite.Core.Results;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Canonical PCM wire format for <see cref="IAudioOutput"/> streams:
/// interleaved little-endian IEEE 754 32-bit float samples normalized to [-1.0, 1.0].
/// </summary>
public static class AudioPcmFormat
{
    public const int DefaultSampleRateHz = 48000;
    public const int MinSampleRateHz = 8000;
    public const int MaxSampleRateHz = 192000;

    public const int DefaultChannels = 2;
    public const int MinChannels = 1;
    public const int MaxChannels = 8;

    public const int BytesPerSample = sizeof(float);

    public static bool IsValidSampleRate(int sampleRateHz)
        => sampleRateHz is >= MinSampleRateHz and <= MaxSampleRateHz;

    public static bool IsValidChannelCount(int channels)
        => channels is >= MinChannels and <= MaxChannels;

    public static int GetBytesPerFrame(int channels)
    {
        if (!IsValidChannelCount(channels))
        {
            throw new ArgumentOutOfRangeException(
                nameof(channels),
                channels,
                $"Channel count must be between {MinChannels} and {MaxChannels}.");
        }

        return checked(channels * BytesPerSample);
    }
}

public sealed record AudioDeviceConfig(
    int SampleRateHz = AudioPcmFormat.DefaultSampleRateHz,
    int Channels = AudioPcmFormat.DefaultChannels,
    string? DeviceId = null);

/// <summary>
/// Abstraction over PCM audio playback hardware or test doubles.
/// Streams supplied to <see cref="StartAsync"/> must carry interleaved little-endian IEEE 754
/// 32-bit float samples matching <see cref="AudioPcmFormat"/>. The caller retains ownership of
/// disposing <c>pcmStream</c>; implementations must stop reading it before <see cref="StopAsync"/>
/// or <see cref="IDisposable.Dispose"/> returns.
/// </summary>
public interface IAudioOutput : IDisposable
{
    /// <summary>
    /// Gets the number of per-channel sample frames rendered since the most recent <see cref="StartAsync"/>.
    /// Retained after <see cref="StopAsync"/> or natural end-of-stream until the next <see cref="StartAsync"/>.
    /// </summary>
    long CurrentSamplePosition { get; }

    /// <summary>
    /// Gets a value indicating whether the output is actively rendering frames.
    /// Transitions to <see langword="false"/> on <see cref="StopAsync"/>, natural end-of-stream,
    /// device failure, or <see cref="IDisposable.Dispose"/>.
    /// </summary>
    bool IsPlaying { get; }

    /// <summary>
    /// Gets the most recent device loss or playback fault diagnostic for the current or last faulted session,
    /// or <see langword="null"/> if no fault occurred. Cleared when a subsequent <see cref="StartAsync"/> begins.
    /// </summary>
    Diagnostic? LastDeviceFault { get; }

    /// <summary>
    /// Raised when the active playback device is disconnected, lost, or fails unexpectedly during playback.
    /// Implementations must cease reading from the PCM stream and release the failed device handle.
    /// </summary>
    event EventHandler<Diagnostic>? DeviceFaulted;

    Task<Result<Unit, Diagnostic>> StartAsync(
        Stream pcmStream,
        AudioDeviceConfig config,
        CancellationToken cancellationToken = default);

    Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default);
}
