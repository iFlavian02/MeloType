using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Synthesis;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class TimelineSampleMapTests
{
    [Fact]
    public void TotalFrames_matches_TwoVoicePcmSynthesizer_stream_exactly()
    {
        var sectionId = MusicSectionId.New();
        var n1 = InlineId.New();
        var n2 = InlineId.New();
        var n3 = InlineId.New();

        var timeline = new PerformanceTimeline(
            new DocumentRevision(3),
            sectionId,
            [
                new PerformanceEvent(n1, 0, PerformanceVoice.Melody, new RationalBeat(0), new RationalBeat(1), 293.66, 0.85, sectionId, 72.0),
                new PerformanceEvent(n2, 0, PerformanceVoice.Melody, new RationalBeat(1), new RationalBeat(1, 2), 329.63, 0.85, sectionId, 72.0),
                new PerformanceEvent(n3, 0, PerformanceVoice.Melody, new RationalBeat(3, 2), new RationalBeat(3, 2), 349.23, 0.85, sectionId, 72.0),
                new PerformanceEvent(n1, 0, PerformanceVoice.Ison, new RationalBeat(0), new RationalBeat(3), 261.63, 0.55, sectionId, 72.0),
            ]);

        var mapResult = TimelineSampleMap.Create(timeline, AudioPcmFormat.DefaultSampleRateHz, tempoBpmOverride: 96.0);
        Assert.True(mapResult.IsSuccess);

        var synth = new TwoVoicePcmSynthesizer();
        var streamResult = synth.CreatePcmStream(
            timeline,
            new SynthesisOptions(SampleRateHz: AudioPcmFormat.DefaultSampleRateHz, TempoBpmOverride: 96.0));
        Assert.True(streamResult.IsSuccess);

        using var stream = streamResult.Value;
        Assert.Equal(stream.TotalFrames, mapResult.Value.TotalFrames);
        Assert.Equal(3, mapResult.Value.MelodySpans.Length);
        Assert.Single(mapResult.Value.IsonSpans);
    }

    [Fact]
    public void ResolveAtSample_tracks_melody_boundaries_and_does_not_jump_back_to_ison_during_gap()
    {
        var sectionId = MusicSectionId.New();
        var n1 = InlineId.New();
        var n2 = InlineId.New();

        var timeline = new PerformanceTimeline(
            new DocumentRevision(5),
            sectionId,
            [
                new PerformanceEvent(n1, 0, PerformanceVoice.Melody, new RationalBeat(0), new RationalBeat(1), 293.66, 0.85, sectionId, 60.0),
                // Explicit 1-beat melody gap from beat 1 to beat 2 while ison continues.
                new PerformanceEvent(n2, 0, PerformanceVoice.Melody, new RationalBeat(2), new RationalBeat(1), 329.63, 0.85, sectionId, 60.0),
                new PerformanceEvent(n1, 0, PerformanceVoice.Ison, new RationalBeat(0), new RationalBeat(3), 261.63, 0.55, sectionId, 60.0),
            ]);

        var map = TimelineSampleMap.Create(timeline, sampleRateHz: 48000).Value;

        var atStart = map.ResolveAtSample(0, PlaybackState.Playing);
        Assert.Equal(n1, atStart.ActiveSourceNodeId);
        Assert.Equal(293.66, atStart.ActiveMelodyFrequencyHz);
        Assert.Equal(261.63, atStart.ActiveIsonFrequencyHz);

        var lastOfN1 = map.ResolveAtSample(47999, PlaybackState.Playing);
        Assert.Equal(n1, lastOfN1.ActiveSourceNodeId);

        var inGap = map.ResolveAtSample(48000, PlaybackState.Playing);
        Assert.Null(inGap.ActiveSourceNodeId);
        Assert.Null(inGap.ActiveMelodyFrequencyHz);
        Assert.Equal(261.63, inGap.ActiveIsonFrequencyHz);

        var atN2 = map.ResolveAtSample(96000, PlaybackState.Playing);
        Assert.Equal(n2, atN2.ActiveSourceNodeId);
        Assert.Equal(329.63, atN2.ActiveMelodyFrequencyHz);
        Assert.Equal(261.63, atN2.ActiveIsonFrequencyHz);

        var stopped = map.ResolveAtSample(96000, PlaybackState.Stopped);
        Assert.Equal(PlaybackState.Stopped, stopped.State);
        Assert.Null(stopped.ActiveSourceNodeId);
        Assert.Equal(0, stopped.SamplePosition);
    }

    [Fact]
    public void ResolveAtSample_falls_back_to_ison_source_when_no_melody_spans_exist()
    {
        var sectionId = MusicSectionId.New();
        var isonNode = InlineId.New();

        var timeline = new PerformanceTimeline(
            new DocumentRevision(1),
            sectionId,
            [
                new PerformanceEvent(isonNode, 0, PerformanceVoice.Ison, new RationalBeat(0), new RationalBeat(2), 261.63, 0.55, sectionId, 60.0),
            ]);

        var map = TimelineSampleMap.Create(timeline, sampleRateHz: 48000).Value;
        var pos = map.ResolveAtSample(24000, PlaybackState.Playing);

        Assert.Equal(isonNode, pos.ActiveSourceNodeId);
        Assert.Null(pos.ActiveMelodyFrequencyHz);
        Assert.Equal(261.63, pos.ActiveIsonFrequencyHz);
    }

    [Fact]
    public void SampleToBeat_and_BeatToFrame_round_trip_with_tempo_override()
    {
        var sectionId = MusicSectionId.New();
        var n1 = InlineId.New();
        var timeline = new PerformanceTimeline(
            new DocumentRevision(1),
            sectionId,
            [
                new PerformanceEvent(n1, 0, PerformanceVoice.Melody, new RationalBeat(0), new RationalBeat(4), 293.66, 0.85, sectionId, 60.0),
            ]);

        var map = TimelineSampleMap.Create(timeline, sampleRateHz: 48000, tempoBpmOverride: 120.0).Value;
        Assert.Equal(96000, map.TotalFrames);

        var beatAtMid = map.SampleToBeat(48000);
        Assert.Equal(2.0, beatAtMid, 6);
        Assert.Equal(48000, map.BeatToFrame(beatAtMid));
    }
}
