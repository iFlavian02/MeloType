using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class TwoVoicePcmSynthesizerTests
{
    private const int TestSampleRate = 48000;
    private static readonly MusicSectionId SectionId = new("sec_synth_1");
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static PerformanceEvent MakeEvent(
        string nodeId,
        int index,
        PerformanceVoice voice,
        RationalBeat start,
        RationalBeat duration,
        double frequencyHz,
        double intensity = 0.85,
        double tempoBpm = 60.0)
        => new(
            new InlineId(nodeId),
            index,
            voice,
            start,
            duration,
            frequencyHz,
            intensity,
            SectionId,
            tempoBpm);

    private static PerformanceTimeline MakeTimeline(params PerformanceEvent[] events)
        => new(DocumentRevision.Initial, SectionId, [.. events]);

    [Fact]
    public async Task Synthesizes_simultaneous_melody_and_ison_with_accurate_pitches()
    {
        const double isonHz = 293.66;   // Pa / D4
        const double vouHz = 329.63;    // Vu / E4
        const double gaHz = 349.23;     // Ga / F4

        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Ison, RationalBeat.Zero, new RationalBeat(3, 1), isonHz, intensity: 0.70, tempoBpm: 120.0),
            MakeEvent("n1", 1, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, isonHz, intensity: 0.85, tempoBpm: 120.0),
            MakeEvent("n2", 2, PerformanceVoice.Melody, RationalBeat.One, RationalBeat.One, vouHz, intensity: 0.85, tempoBpm: 120.0),
            MakeEvent("n3", 3, PerformanceVoice.Melody, new RationalBeat(2, 1), RationalBeat.One, gaHz, intensity: 0.85, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();
        var streamResult = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 2),
            new VoiceMixSettings(MelodyVolume: 0.85, IsonVolume: 0.65, MasterGain: 1.0));

        Assert.True(streamResult.IsSuccess);
        using var pcmStream = streamResult.Value;
        using var output = new FakeAudioOutput();

        var startResult = await output.StartAsync(pcmStream, pcmStream.ToAudioDeviceConfig(), TestContext.Current.CancellationToken);
        Assert.True(startResult.IsSuccess);

        var framesPlayed = output.PumpAllFrames();
        Assert.Equal(pcmStream.TotalFrames, framesPlayed);
        Assert.Equal(framesPlayed, output.CurrentSamplePosition);
        Assert.False(output.IsPlaying);

        // At 120 BPM, 1 beat = 0.5 s = 24000 frames; 3 beats = 72000 frames.
        Assert.Equal(72000, framesPlayed);

        var mono = output.GetChannelSamples(0);

        // Window inside note 2 (Vu, 0.60s..0.90s)
        var win2Start = (int)(0.60 * TestSampleRate);
        var winLen = (int)(0.30 * TestSampleRate);
        var isonMag2 = GoertzelMagnitude(mono.AsSpan(win2Start, winLen), TestSampleRate, isonHz);
        var vouMag2 = GoertzelMagnitude(mono.AsSpan(win2Start, winLen), TestSampleRate, vouHz);
        var ctrlMag2 = GoertzelMagnitude(mono.AsSpan(win2Start, winLen), TestSampleRate, 440.0);

        Assert.True(isonMag2 > 0.08, $"Expected strong ison in window 2, got {isonMag2:F4}");
        Assert.True(vouMag2 > 0.12, $"Expected strong Vu melody in window 2, got {vouMag2:F4}");
        Assert.True(ctrlMag2 < 0.01, $"Expected near-zero control 440Hz, got {ctrlMag2:F4}");

        // Window inside note 3 (Ga, 1.10s..1.40s)
        var win3Start = (int)(1.10 * TestSampleRate);
        var isonMag3 = GoertzelMagnitude(mono.AsSpan(win3Start, winLen), TestSampleRate, isonHz);
        var gaMag3 = GoertzelMagnitude(mono.AsSpan(win3Start, winLen), TestSampleRate, gaHz);
        var ctrlMag3 = GoertzelMagnitude(mono.AsSpan(win3Start, winLen), TestSampleRate, 440.0);

        Assert.True(isonMag3 > 0.08, $"Expected strong ison in window 3, got {isonMag3:F4}");
        Assert.True(gaMag3 > 0.12, $"Expected strong Ga melody in window 3, got {gaMag3:F4}");
        Assert.True(ctrlMag3 < 0.01, $"Expected near-zero control 440Hz, got {ctrlMag3:F4}");
    }

    [Fact]
    public void Instrumental_timbre_has_bounded_harmonics_and_guards_nyquist()
    {
        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 300.0, intensity: 1.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: 16000, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 0.0, MasterGain: 1.0)).Value;

        var samples = new float[stream.TotalFrames];
        var read = stream.ReadFrames(samples);
        Assert.Equal(stream.TotalFrames, read);

        var slice = samples.AsSpan(1600, 4000);
        var h1 = GoertzelMagnitude(slice, 16000, 300.0);
        var h2 = GoertzelMagnitude(slice, 16000, 600.0);
        var h3 = GoertzelMagnitude(slice, 16000, 900.0);

        Assert.True(h1 > h2 && h2 > h3 && h3 > 0.01, $"Expected decaying harmonics h1>h2>h3>0, got h1={h1:F4}, h2={h2:F4}, h3={h3:F4}");

        // Near Nyquist (at 16 kHz, guard is 7.2 kHz): 3000 Hz keeps h2 (6000 Hz) and suppresses h3 (9000 Hz).
        var highTimeline = MakeTimeline(
            MakeEvent("n2", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 3000.0, intensity: 1.0, tempoBpm: 120.0));
        using var highStream = synthesizer.CreatePcmStream(
            highTimeline,
            new SynthesisOptions(SampleRateHz: 16000, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 0.0, MasterGain: 1.0)).Value;

        var highSamples = new float[highStream.TotalFrames];
        highStream.ReadFrames(highSamples);
        var highSlice = highSamples.AsSpan(1600, 4000);
        var highH1 = GoertzelMagnitude(highSlice, 16000, 3000.0);
        var highH2 = GoertzelMagnitude(highSlice, 16000, 6000.0);
        var aliasedH3 = GoertzelMagnitude(highSlice, 16000, 7000.0); // 9000 Hz aliased around 8000 Hz

        Assert.True(highH1 > highH2 && highH2 > 0.02);
        Assert.True(aliasedH3 < 0.005, $"Expected suppressed aliased harmonic at 7 kHz, got {aliasedH3:F4}");
    }

    [Fact]
    public async Task Envelope_applies_attack_release_and_leaves_no_stuck_note_after_eof()
    {
        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 440.0, intensity: 1.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 2, MelodyAttackMs: 20.0, MelodyReleaseMs: 30.0),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 0.0, MasterGain: 1.0)).Value;

        using var output = new FakeAudioOutput();
        await output.StartAsync(stream, stream.ToAudioDeviceConfig(), TestContext.Current.CancellationToken);

        var totalFrames = (int)stream.TotalFrames;
        var pumped = output.PumpFrames(totalFrames);
        Assert.Equal(totalFrames, pumped);

        // Pull past EOF to verify exact silence and IsPlaying == false (no stuck note).
        var extra = output.PumpFrames(1024);
        Assert.Equal(0, extra);
        Assert.False(output.IsPlaying);
        Assert.Equal(totalFrames, output.CurrentSamplePosition);

        var mono = output.GetChannelSamples(0);
        Assert.Equal(0f, mono[0]);
        Assert.Equal(0f, mono[totalFrames - 1]);

        var attackStartRms = ComputeRms(mono.AsSpan(0, 240));
        var sustainRms = ComputeRms(mono.AsSpan(totalFrames / 2, 1024));
        var releaseTailRms = ComputeRms(mono.AsSpan(totalFrames - 240, 240));

        Assert.True(attackStartRms < sustainRms * 0.25);
        Assert.True(releaseTailRms < sustainRms * 0.25);

        for (var i = totalFrames; i < mono.Length; i++)
        {
            Assert.Equal(0f, mono[i]);
        }

        // Ultra-short note shorter than attackMs + releaseMs must scale cleanly with no NaN.
        var shortTimeline = MakeTimeline(
            MakeEvent("n_short", 0, PerformanceVoice.Melody, RationalBeat.Zero, new RationalBeat(1, 100), 440.0, intensity: 1.0, tempoBpm: 120.0));
        using var shortStream = synthesizer.CreatePcmStream(
            shortTimeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1, MelodyAttackMs: 40.0, MelodyReleaseMs: 40.0)).Value;

        var shortSamples = new float[shortStream.TotalFrames];
        var shortRead = shortStream.ReadFrames(shortSamples);
        Assert.Equal(shortStream.TotalFrames, shortRead);
        Assert.Equal(0f, shortSamples[0]);
        Assert.Equal(0f, shortSamples[^1]);
        Assert.All(shortSamples, static s => Assert.True(float.IsFinite(s)));
    }

    [Fact]
    public async Task Rational_durations_telescope_with_zero_cumulative_drift_and_tempo_override_scales_duration()
    {
        var events = new List<PerformanceEvent>();
        var cursor = RationalBeat.Zero;
        var third = new RationalBeat(1, 3);
        for (var i = 0; i < 9; i++)
        {
            events.Add(MakeEvent($"n{i}", i, PerformanceVoice.Melody, cursor, third, 330.0, tempoBpm: 60.0));
            cursor += third;
        }

        // Total duration = 9 * 1/3 = 3 beats at 60 BPM = 3.0 s = 144000 frames.
        var timeline = new PerformanceTimeline(DocumentRevision.Initial, SectionId, [.. events]);
        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 2)).Value;

        Assert.Equal(144000, stream.TotalFrames);

        using var output = new FakeAudioOutput();
        await output.StartAsync(stream, stream.ToAudioDeviceConfig(), TestContext.Current.CancellationToken);
        var played = output.PumpAllFrames();
        Assert.Equal(144000, played);
        Assert.Equal(144000, output.CurrentSamplePosition);

        // Doubling tempo to 120 BPM halves exact frame count to 72000.
        using var fastStream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 2, TempoBpmOverride: 120.0)).Value;
        Assert.Equal(72000, fastStream.TotalFrames);
    }

    [Fact]
    public void Independent_melody_and_ison_volume_controls_work_initially_and_live()
    {
        const double isonHz = 293.66;
        const double melodyHz = 440.0;

        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Ison, RationalBeat.Zero, new RationalBeat(2, 1), isonHz, intensity: 1.0, tempoBpm: 120.0),
            MakeEvent("n1", 1, PerformanceVoice.Melody, RationalBeat.Zero, new RationalBeat(2, 1), melodyHz, intensity: 1.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();

        // Melody only
        using (var melodyOnly = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 0.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[melodyOnly.TotalFrames];
            melodyOnly.ReadFrames(buf);
            Assert.True(GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, melodyHz) > 0.25);
            Assert.True(GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, isonHz) < 0.01);
        }

        // Ison only
        using (var isonOnly = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 0.0, IsonVolume: 1.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[isonOnly.TotalFrames];
            isonOnly.ReadFrames(buf);
            Assert.True(GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, isonHz) > 0.20);
            Assert.True(GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, melodyHz) < 0.01);
        }

        // Half melody volume leaves ison unchanged while halving melody amplitude.
        double fullMelody;
        double fullIson;
        using (var fullMix = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 1.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[fullMix.TotalFrames];
            fullMix.ReadFrames(buf);
            fullMelody = GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, melodyHz);
            fullIson = GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, isonHz);
        }

        using (var halfMelodyMix = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 0.5, IsonVolume: 1.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[halfMelodyMix.TotalFrames];
            halfMelodyMix.ReadFrames(buf);
            var halfMelody = GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, melodyHz);
            var unchangedIson = GoertzelMagnitude(buf.AsSpan(12000, 14400), TestSampleRate, isonHz);

            Assert.InRange(halfMelody / fullMelody, 0.48, 0.52);
            Assert.InRange(unchangedIson / fullIson, 0.98, 1.02);
        }

        // Live mid-stream volume adjustment mutes ison smoothly without restarting stream.
        using var liveStream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 1.0, MasterGain: 1.0)).Value;

        var firstHalf = new float[24000];
        liveStream.ReadFrames(firstHalf);
        liveStream.VolumeControl.IsonVolume = 0.0;
        var secondHalf = new float[24000];
        liveStream.ReadFrames(secondHalf);

        Assert.True(GoertzelMagnitude(firstHalf.AsSpan(6000, 14400), TestSampleRate, isonHz) > 0.20);
        Assert.True(GoertzelMagnitude(secondHalf.AsSpan(6000, 14400), TestSampleRate, isonHz) < 0.01);
        Assert.True(GoertzelMagnitude(secondHalf.AsSpan(6000, 14400), TestSampleRate, melodyHz) > 0.25);
    }

    [Fact]
    public void Overlapping_ison_events_stay_strictly_monophonic()
    {
        const double ison1Hz = 293.66;
        const double ison2Hz = 261.63;

        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Ison, RationalBeat.Zero, new RationalBeat(4, 1), ison1Hz, intensity: 1.0, tempoBpm: 120.0),
            MakeEvent("n2", 1, PerformanceVoice.Ison, RationalBeat.One, new RationalBeat(2, 1), ison2Hz, intensity: 1.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1)).Value;

        var buf = new float[stream.TotalFrames];
        stream.ReadFrames(buf);

        // First beat (0.10s..0.40s): only ison1Hz
        var w1 = buf.AsSpan((int)(0.10 * TestSampleRate), (int)(0.30 * TestSampleRate));
        Assert.True(GoertzelMagnitude(w1, TestSampleRate, ison1Hz) > 0.10);
        Assert.True(GoertzelMagnitude(w1, TestSampleRate, ison2Hz) < 0.01);

        // Second beat (0.60s..0.90s): replaced by ison2Hz, ison1Hz silenced
        var w2 = buf.AsSpan((int)(0.60 * TestSampleRate), (int)(0.30 * TestSampleRate));
        Assert.True(GoertzelMagnitude(w2, TestSampleRate, ison2Hz) > 0.10);
        Assert.True(GoertzelMagnitude(w2, TestSampleRate, ison1Hz) < 0.01);
    }

    [Fact]
    public void Headroom_prevents_clipping_under_worst_case_constructive_interference()
    {
        const double freq = 440.0;
        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Ison, RationalBeat.Zero, RationalBeat.One, freq, intensity: 1.0, tempoBpm: 120.0),
            MakeEvent("n1", 1, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, freq, intensity: 1.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();

        using (var defaultHeadroom = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 1.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[defaultHeadroom.TotalFrames];
            defaultHeadroom.ReadFrames(buf);
            var peak = buf.Max(static s => Math.Abs(s));
            Assert.True(peak > 0.50f && peak <= 0.9001f, $"Expected peak in (0.50, 0.90], got {peak:F4}");
            Assert.All(buf, static s => Assert.True(float.IsFinite(s)));
        }

        using (var customHeadroom = synthesizer.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 1, HeadroomPeakLimit: 0.60),
            new VoiceMixSettings(MelodyVolume: 1.0, IsonVolume: 1.0, MasterGain: 1.0)).Value)
        {
            var buf = new float[customHeadroom.TotalFrames];
            customHeadroom.ReadFrames(buf);
            var peak = buf.Max(static s => Math.Abs(s));
            Assert.True(peak <= 0.6001f, $"Expected peak <= 0.60, got {peak:F4}");
        }
    }

    [Fact]
    public async Task FakeAudioOutput_supports_mid_stream_stop_restart_and_dispose()
    {
        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Melody, RationalBeat.Zero, new RationalBeat(2, 1), 392.0, tempoBpm: 120.0));

        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream1 = synthesizer.CreatePcmStream(timeline).Value;
        using var output = new FakeAudioOutput();

        Assert.True((await output.StartAsync(stream1, stream1.ToAudioDeviceConfig(), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True(output.IsPlaying);

        output.PumpFrames(1000);
        Assert.Equal(1000, output.CurrentSamplePosition);

        Assert.True((await output.StopAsync(TestContext.Current.CancellationToken)).IsSuccess);
        Assert.False(output.IsPlaying);
        Assert.Equal(1000, output.CurrentSamplePosition);

        // Pulling after stop returns 0 frames and leaves position unchanged.
        Assert.Equal(0, output.PumpFrames(500));
        Assert.Equal(1000, output.CurrentSamplePosition);

        // Restarting resets CurrentSamplePosition for the new stream.
        using var stream2 = synthesizer.CreatePcmStream(timeline).Value;
        Assert.True((await output.StartAsync(stream2, stream2.ToAudioDeviceConfig(), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal(0, output.CurrentSamplePosition);
        output.PumpFrames(250);
        Assert.Equal(250, output.CurrentSamplePosition);

        output.Dispose();
        Assert.False(output.IsPlaying);
        var afterDispose = await output.StartAsync(stream2, stream2.ToAudioDeviceConfig(), TestContext.Current.CancellationToken);
        Assert.False(afterDispose.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioOutputDisposed, afterDispose.Error.Code);
    }

    [Fact]
    public void Stream_handles_empty_timeline_unaligned_reads_seek_and_validation_errors()
    {
        var synthesizer = new TwoVoicePcmSynthesizer();

        // Empty timeline
        using (var empty = synthesizer.CreatePcmStream(MakeTimeline()).Value)
        {
            Assert.Equal(0, empty.TotalFrames);
            Assert.Equal(0, empty.Length);
            var buf = new byte[64];
            Assert.Equal(0, empty.Read(buf, 0, buf.Length));
        }

        // Unaligned reads match frame-aligned reads byte-for-byte, and Seek(0) repeats identically.
        var timeline = MakeTimeline(
            MakeEvent("n1", 0, PerformanceVoice.Ison, RationalBeat.Zero, RationalBeat.One, 293.66, tempoBpm: 240.0),
            MakeEvent("n1", 1, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 349.23, tempoBpm: 240.0));

        using (var stream = synthesizer.CreatePcmStream(timeline, new SynthesisOptions(SampleRateHz: 16000, Channels: 2)).Value)
        {
            var aligned = new byte[stream.Length];
            var alignedRead = ReadFully(stream, aligned, chunkSize: 1024);
            Assert.Equal(aligned.Length, alignedRead);

            Assert.Equal(0, stream.Seek(0, SeekOrigin.Begin));
            var unaligned = new byte[stream.Length];
            var unalignedRead = ReadFully(stream, unaligned, chunkSize: 7);
            Assert.Equal(unaligned.Length, unalignedRead);
            Assert.Equal(aligned, unaligned);
        }

        // Validation diagnostics
        Assert.Equal(
            DiagnosticCodes.AudioInvalidConfig,
            synthesizer.CreatePcmStream(timeline, new SynthesisOptions(SampleRateHz: 1000)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.AudioInvalidConfig,
            synthesizer.CreatePcmStream(timeline, new SynthesisOptions(Channels: 0)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidEnvelope,
            synthesizer.CreatePcmStream(timeline, new SynthesisOptions(MelodyAttackMs: -1.0)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidEnvelope,
            synthesizer.CreatePcmStream(timeline, new SynthesisOptions(HeadroomPeakLimit: 1.5)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidOptions,
            synthesizer.CreatePcmStream(timeline, new SynthesisOptions(TempoBpmOverride: 0.0)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidVolume,
            synthesizer.CreatePcmStream(timeline, mixSettings: new VoiceMixSettings(MelodyVolume: 1.2)).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidDuration,
            synthesizer.CreatePcmStream(MakeTimeline(MakeEvent("d", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.Zero, 440.0))).Error.Code);
        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidPitch,
            synthesizer.CreatePcmStream(MakeTimeline(MakeEvent("p", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 0.0))).Error.Code);
        Assert.Equal(
            DiagnosticCodes.DocInvalidTempo,
            synthesizer.CreatePcmStream(MakeTimeline(MakeEvent("t", 0, PerformanceVoice.Melody, RationalBeat.Zero, RationalBeat.One, 440.0, tempoBpm: -60.0))).Error.Code);
    }

    [Fact]
    public async Task End_to_end_minimal_interpreter_to_synthesizer_and_fake_output()
    {
        var section = new MusicSection(
            SectionId,
            "Minimal E2E",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 120.0,
            new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Pa, allowImplicitStart: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var c1 = new NeumeCluster(new InlineId("c1"), SectionId, new SignId("neume.oligon"));
        var c2 = new NeumeCluster(new InlineId("c2"), SectionId, new SignId("neume.oligon"));
        var para = new FlowParagraph(new BlockId("p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2]);
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s08_2"),
            new DocumentMetadata("S08.2 E2E"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);
        var snapshot = DocumentSnapshot.CreateInitial(doc);

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var compiled = interpreter.Compile(snapshot, SectionId);
        Assert.True(compiled.IsSuccess);

        var synthesizer = new TwoVoicePcmSynthesizer();
        using var stream = synthesizer.CreatePcmStream(
            compiled.Value,
            new SynthesisOptions(SampleRateHz: TestSampleRate, Channels: 2)).Value;
        using var output = new FakeAudioOutput();

        Assert.True((await output.StartAsync(stream, stream.ToAudioDeviceConfig(), TestContext.Current.CancellationToken)).IsSuccess);
        var frames = output.PumpAllFrames();

        // 2 beats at 120 BPM = 1.0 s = 48000 frames
        Assert.Equal(48000, frames);
        Assert.Equal(48000, output.CurrentSamplePosition);
        Assert.False(output.IsPlaying);

        Assert.True(MinimalPlaybackProfile.TryGetFrequencyHz(PitchDescriptor.Pa, 440.0, out var paHz));
        Assert.True(MinimalPlaybackProfile.TryGetFrequencyHz(PitchDescriptor.Ga, 440.0, out var gaHz));

        var mono = output.GetChannelSamples(0);
        var secondBeat = mono.AsSpan(28000, 14400);
        Assert.True(GoertzelMagnitude(secondBeat, TestSampleRate, paHz) > 0.05);
        Assert.True(GoertzelMagnitude(secondBeat, TestSampleRate, gaHz) > 0.05);
    }

    private static int ReadFully(Stream stream, byte[] destination, int chunkSize)
    {
        var total = 0;
        while (total < destination.Length)
        {
            var count = Math.Min(chunkSize, destination.Length - total);
            var read = stream.Read(destination, total, count);
            if (read <= 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    private static double ComputeRms(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty)
        {
            return 0.0;
        }

        double sumSq = 0.0;
        for (var i = 0; i < samples.Length; i++)
        {
            sumSq += samples[i] * samples[i];
        }

        return Math.Sqrt(sumSq / samples.Length);
    }

    private static double GoertzelMagnitude(ReadOnlySpan<float> samples, int sampleRate, double targetFreqHz)
    {
        var n = samples.Length;
        var k = Math.Round((n * targetFreqHz) / sampleRate);
        var omega = (2.0 * Math.PI * k) / n;
        var coeff = 2.0 * Math.Cos(omega);

        double q1 = 0.0;
        double q2 = 0.0;
        for (var i = 0; i < n; i++)
        {
            var q0 = (coeff * q1) - q2 + samples[i];
            q2 = q1;
            q1 = q0;
        }

        var magSq = (q1 * q1) + (q2 * q2) - (q1 * q2 * coeff);
        return (2.0 * Math.Sqrt(Math.Max(0.0, magSq))) / n;
    }
}
