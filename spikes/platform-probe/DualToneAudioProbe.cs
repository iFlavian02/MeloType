using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace ByzWrite.Spikes.PlatformProbe;

public sealed record DualToneAudioReport(
    int SampleRateHz,
    int Channels,
    double DurationSeconds,
    float PeakAmplitude,
    double IsonFreqHz,
    double MelodyFinalFreqHz,
    double GoertzelIsonMag,
    double GoertzelMelodyMag,
    double GoertzelControl440HzMag,
    bool SimultaneousDualToneVerified,
    int PlaybackDeviceCount,
    string? DefaultDeviceName,
    bool AudioPlaybackDeviceAvailable,
    bool AudioPlaybackSucceeded,
    string? PlaybackNote);

public static class DualToneAudioProbe
{
    private const int SampleRate = 48000;
    private const int Channels = 2;
    private const double DurationSec = 1.2;
    private const double IsonHz = 293.66;   // D4 (Pa)
    private const double VouHz = 329.63;    // E4 (Vou)
    private const double GaHz = 349.23;     // F4 (Ga)

    public static DualToneAudioReport Run(string outDir, bool skipDevicePlayback)
    {
        Directory.CreateDirectory(outDir);

        int totalFrames = (int)(SampleRate * DurationSec);
        float[] stereoPcm = new float[totalFrames * Channels];
        float[] monoMix = new float[totalFrames];

        float peakAbs = 0f;
        int fadeSamples = (int)(0.015 * SampleRate);
        int noteFrames = totalFrames / 3;

        for (int n = 0; n < totalFrames; n++)
        {
            double t = (double)n / SampleRate;

            // Voice 1: continuous Ison drone (D4 + subtle 2nd harmonic)
            double isonEnv = ComputeEnvelope(n, totalFrames, fadeSamples);
            double isonSample = isonEnv * (0.22 * Math.Sin(2.0 * Math.PI * IsonHz * t)
                                         + 0.05 * Math.Sin(2.0 * Math.PI * (IsonHz * 2.0) * t));

            // Voice 2: 3-note melody (Pa -> Vou -> Ga) simultaneous with Ison
            int noteIdx = Math.Min(2, n / noteFrames);
            int noteLocal = n - noteIdx * noteFrames;
            double melodyFreq = noteIdx switch
            {
                0 => IsonHz,
                1 => VouHz,
                _ => GaHz
            };
            double melEnv = ComputeEnvelope(noteLocal, noteFrames, fadeSamples);
            double melodySample = melEnv * 0.28 * Math.Sin(2.0 * Math.PI * melodyFreq * t);

            float mixed = (float)(isonSample + melodySample);
            monoMix[n] = mixed;
            stereoPcm[n * 2] = mixed;
            stereoPcm[n * 2 + 1] = mixed;

            float abs = Math.Abs(mixed);
            if (abs > peakAbs)
            {
                peakAbs = abs;
            }
        }

        if (peakAbs > 0.95f)
        {
            throw new InvalidOperationException($"Dual-tone PCM clipped: peak={peakAbs:0.000}.");
        }

        // Verify simultaneous presence of both Ison (293.66 Hz) and Melody (349.23 Hz) in [0.85s .. 1.15s]
        int startIdx = (int)(0.85 * SampleRate);
        int winLen = (int)(0.30 * SampleRate);
        double magIson = GoertzelMagnitude(monoMix.AsSpan(startIdx, winLen), SampleRate, IsonHz);
        double magMelody = GoertzelMagnitude(monoMix.AsSpan(startIdx, winLen), SampleRate, GaHz);
        double magControl = GoertzelMagnitude(monoMix.AsSpan(startIdx, winLen), SampleRate, 440.0);

        bool dualVerified = magIson > 0.10 && magMelody > 0.10 && magControl < 0.02;
        if (!dualVerified)
        {
            throw new InvalidOperationException(
                $"Spectral dual-tone check failed: ison={magIson:0.000}, melody={magMelody:0.000}, control440={magControl:0.000}.");
        }

        byte[] wavBytes = EncodeWavPcm16(stereoPcm, SampleRate, Channels);
        string wavPath = Path.Combine(outDir, "dual-tone-probe.wav");
        File.WriteAllBytes(wavPath, wavBytes);

        // Real cross-platform PCM playback via SoundFlow (MiniAudioEngine)
        using var audioEngine = new MiniAudioEngine();
        audioEngine.UpdateAudioDevicesInfo();
        var devices = audioEngine.PlaybackDevices;
        int deviceCount = devices.Length;

        DeviceInfo defaultDev = devices.FirstOrDefault(d => d.IsDefault);
        if (defaultDev.Id == IntPtr.Zero && deviceCount > 0)
        {
            defaultDev = devices[0];
        }

        string? deviceName = deviceCount > 0 ? defaultDev.Name : null;
        bool deviceAvailable = deviceCount > 0 && defaultDev.Id != IntPtr.Zero;
        bool playbackSucceeded = false;
        string? note = null;

        if (skipDevicePlayback)
        {
            note = "Skipped device playback (--no-audio-device).";
        }
        else if (!deviceAvailable)
        {
            note = "No playback audio device reported by MiniAudioEngine on this host.";
        }
        else
        {
            var format = new AudioFormat
            {
                Format = SampleFormat.F32,
                SampleRate = SampleRate,
                Channels = Channels
            };

            using var outputDevice = audioEngine.InitializePlaybackDevice(defaultDev, format);
            outputDevice.Start();

            using var wavStream = new MemoryStream(wavBytes, writable: false);
            using var provider = new StreamDataProvider(audioEngine, format, wavStream);
            using var player = new SoundPlayer(audioEngine, format, provider);

            outputDevice.MasterMixer.AddComponent(player);
            player.Play();
            Thread.Sleep((int)(DurationSec * 1000) + 150);
            player.Stop();
            outputDevice.MasterMixer.RemoveComponent(player);
            outputDevice.Stop();

            playbackSucceeded = true;
            note = "Played 1.2s dual-tone PCM (Ison D4 + Melody D4-E4-F4) through MiniAudioEngine.";
        }

        return new DualToneAudioReport(
            SampleRate,
            Channels,
            DurationSec,
            MathF.Round(peakAbs, 4),
            IsonHz,
            GaHz,
            Math.Round(magIson, 4),
            Math.Round(magMelody, 4),
            Math.Round(magControl, 4),
            dualVerified,
            deviceCount,
            deviceName,
            deviceAvailable,
            playbackSucceeded,
            note);
    }

    private static double ComputeEnvelope(int index, int length, int fadeSamples)
    {
        if (index < fadeSamples)
        {
            return (double)index / fadeSamples;
        }
        if (index >= length - fadeSamples)
        {
            return Math.Max(0.0, (double)(length - 1 - index) / fadeSamples);
        }
        return 1.0;
    }

    private static double GoertzelMagnitude(ReadOnlySpan<float> samples, int sampleRate, double targetFreqHz)
    {
        int n = samples.Length;
        double k = Math.Round((n * targetFreqHz) / sampleRate);
        double omega = (2.0 * Math.PI * k) / n;
        double coeff = 2.0 * Math.Cos(omega);

        double q0 = 0, q1 = 0, q2 = 0;
        for (int i = 0; i < n; i++)
        {
            q0 = coeff * q1 - q2 + samples[i];
            q2 = q1;
            q1 = q0;
        }

        double magSq = q1 * q1 + q2 * q2 - q1 * q2 * coeff;
        return (2.0 * Math.Sqrt(Math.Max(0.0, magSq))) / n;
    }

    private static byte[] EncodeWavPcm16(float[] interleavedStereo, int sampleRate, int channels)
    {
        int dataBytes = interleavedStereo.Length * sizeof(short);
        using var ms = new MemoryStream(44 + dataBytes);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataBytes);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16); // PCM chunk size
        bw.Write((short)1); // PCM format
        bw.Write((short)channels);
        bw.Write(sampleRate);
        bw.Write(sampleRate * channels * sizeof(short));
        bw.Write((short)(channels * sizeof(short)));
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(dataBytes);

        for (int i = 0; i < interleavedStereo.Length; i++)
        {
            float clamped = Math.Clamp(interleavedStereo[i], -1f, 1f);
            short pcm16 = (short)Math.Round(clamped * short.MaxValue);
            bw.Write(pcm16);
        }

        bw.Flush();
        return ms.ToArray();
    }
}
