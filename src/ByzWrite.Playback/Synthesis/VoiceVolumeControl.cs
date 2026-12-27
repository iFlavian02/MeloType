using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Synthesis;

/// <summary>
/// Thread-safe lock-free gain controller storing normalized volume scalars in [0.0, 1.0].
/// </summary>
internal sealed class VoiceVolumeControl : IVoiceVolumeController
{
    private long _melodyVolumeBits;
    private long _isonVolumeBits;
    private long _masterGainBits;

    public VoiceVolumeControl(VoiceMixSettings initial)
    {
        ArgumentNullException.ThrowIfNull(initial);

        _melodyVolumeBits = BitConverter.DoubleToInt64Bits(ClampFinite(initial.MelodyVolume, nameof(initial.MelodyVolume)));
        _isonVolumeBits = BitConverter.DoubleToInt64Bits(ClampFinite(initial.IsonVolume, nameof(initial.IsonVolume)));
        _masterGainBits = BitConverter.DoubleToInt64Bits(ClampFinite(initial.MasterGain, nameof(initial.MasterGain)));
    }

    public double MelodyVolume
    {
        get => ReadDouble(ref _melodyVolumeBits);
        set => WriteDouble(ref _melodyVolumeBits, value, nameof(value));
    }

    public double IsonVolume
    {
        get => ReadDouble(ref _isonVolumeBits);
        set => WriteDouble(ref _isonVolumeBits, value, nameof(value));
    }

    public double MasterGain
    {
        get => ReadDouble(ref _masterGainBits);
        set => WriteDouble(ref _masterGainBits, value, nameof(value));
    }

    public VoiceMixSettings Snapshot()
        => new(MelodyVolume, IsonVolume, MasterGain);

    private static double ReadDouble(ref long field)
        => BitConverter.Int64BitsToDouble(Volatile.Read(ref field));

    private static void WriteDouble(ref long field, double value, string paramName)
    {
        var clamped = ClampFinite(value, paramName);
        Interlocked.Exchange(ref field, BitConverter.DoubleToInt64Bits(clamped));
    }

    private static double ClampFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Volume must be a finite number.");
        }

        return Math.Clamp(value, 0.0, 1.0);
    }
}
