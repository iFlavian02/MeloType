using ByzWrite.Core.Results;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Immutable mix levels for melody, monophonic ison, and master gain, each normalized to [0.0, 1.0].
/// </summary>
public sealed record VoiceMixSettings(
    double MelodyVolume = 0.85,
    double IsonVolume = 0.55,
    double MasterGain = 1.0);

/// <summary>
/// Immutable synthesis configuration controlling sample rate, channels, voice envelopes,
/// headroom ceiling, and optional tempo override.
/// </summary>
public sealed record SynthesisOptions(
    int SampleRateHz = AudioPcmFormat.DefaultSampleRateHz,
    int Channels = AudioPcmFormat.DefaultChannels,
    double MelodyAttackMs = 12.0,
    double MelodyReleaseMs = 20.0,
    double IsonAttackMs = 25.0,
    double IsonReleaseMs = 35.0,
    double HeadroomPeakLimit = 0.90,
    double? TempoBpmOverride = null);

/// <summary>
/// Thread-safe live gain controller for an active synthesized PCM stream.
/// </summary>
public interface IVoiceVolumeController
{
    double MelodyVolume { get; set; }

    double IsonVolume { get; set; }

    double MasterGain { get; set; }

    VoiceMixSettings Snapshot();
}

/// <summary>
/// Readable, seekable PCM stream emitting interleaved little-endian IEEE 754 float frames
/// conforming to <see cref="AudioPcmFormat"/>.
/// </summary>
public abstract class PcmAudioStream : Stream
{
    public abstract int SampleRateHz { get; }

    public abstract int Channels { get; }

    public abstract long TotalFrames { get; }

    public abstract IVoiceVolumeController VolumeControl { get; }

    public double TotalDurationSeconds => SampleRateHz > 0 ? (double)TotalFrames / SampleRateHz : 0.0;

    public AudioDeviceConfig ToAudioDeviceConfig(string? deviceId = null)
        => new(SampleRateHz, Channels, deviceId);

    /// <summary>
    /// Reads interleaved float samples into <paramref name="destination"/> and returns the number
    /// of complete per-channel frames written.
    /// </summary>
    public abstract int ReadFrames(Span<float> destination);
}

/// <summary>
/// Compiles a <see cref="PerformanceTimeline"/> into a live two-voice PCM stream.
/// </summary>
public interface ITimelineSynthesizer
{
    Result<PcmAudioStream, Diagnostic> CreatePcmStream(
        PerformanceTimeline timeline,
        SynthesisOptions? options = null,
        VoiceMixSettings? mixSettings = null);
}
