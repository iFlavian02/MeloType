using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Playback.Contracts;

public enum PlaybackState
{
    Stopped = 0,
    Playing = 1,
    Paused = 2,
}

public sealed record TimelineSampleSpan(
    InlineId SourceNodeId,
    int EventIndex,
    PerformanceVoice Voice,
    long StartFrame,
    long EndFrame,
    double FrequencyHz,
    double Intensity)
{
    public long LengthFrames => EndFrame - StartFrame;
}

public sealed record PlaybackPositionSnapshot(
    PlaybackState State,
    DocumentRevision? Revision,
    MusicSectionId? MusicSectionId,
    long SamplePosition,
    long TotalSamples,
    int SampleRateHz,
    double ElapsedSeconds,
    double TotalDurationSeconds,
    InlineId? ActiveSourceNodeId,
    int? ActiveEventIndex,
    double? ActiveMelodyFrequencyHz,
    double? ActiveIsonFrequencyHz)
{
    public static PlaybackPositionSnapshot Stopped { get; } = new(
        PlaybackState.Stopped,
        Revision: null,
        MusicSectionId: null,
        SamplePosition: 0,
        TotalSamples: 0,
        SampleRateHz: AudioPcmFormat.DefaultSampleRateHz,
        ElapsedSeconds: 0.0,
        TotalDurationSeconds: 0.0,
        ActiveSourceNodeId: null,
        ActiveEventIndex: null,
        ActiveMelodyFrequencyHz: null,
        ActiveIsonFrequencyHz: null);
}

/// <summary>
/// Immutable frame-indexed mapping from a <see cref="PerformanceTimeline"/> to exact PCM sample
/// boundaries matching <see cref="Synthesis.TwoVoicePcmSynthesizer"/>.
/// </summary>
public sealed class TimelineSampleMap
{
    private readonly ImmutableArray<TempoSegment> _tempoMap;

    private TimelineSampleMap(
        DocumentRevision revision,
        MusicSectionId musicSectionId,
        int sampleRateHz,
        long totalFrames,
        ImmutableArray<TimelineSampleSpan> melodySpans,
        ImmutableArray<TimelineSampleSpan> isonSpans,
        ImmutableArray<TempoSegment> tempoMap)
    {
        Revision = revision;
        MusicSectionId = musicSectionId;
        SampleRateHz = sampleRateHz;
        TotalFrames = totalFrames;
        MelodySpans = melodySpans;
        IsonSpans = isonSpans;
        _tempoMap = tempoMap;
    }

    public DocumentRevision Revision { get; }

    public MusicSectionId MusicSectionId { get; }

    public int SampleRateHz { get; }

    public long TotalFrames { get; }

    public double TotalDurationSeconds => SampleRateHz > 0 ? (double)TotalFrames / SampleRateHz : 0.0;

    public ImmutableArray<TimelineSampleSpan> MelodySpans { get; }

    public ImmutableArray<TimelineSampleSpan> IsonSpans { get; }

    public static Result<TimelineSampleMap, Diagnostic> Create(
        PerformanceTimeline timeline,
        int sampleRateHz = AudioPcmFormat.DefaultSampleRateHz,
        double? tempoBpmOverride = null)
    {
        ArgumentNullException.ThrowIfNull(timeline);

        var sourceId = timeline.MusicSectionId.Value;

        if (!AudioPcmFormat.IsValidSampleRate(sampleRateHz))
        {
            return Result.Fail<TimelineSampleMap>(
                DiagnosticCodes.AudioInvalidConfig,
                $"SampleRateHz must be between {AudioPcmFormat.MinSampleRateHz} and {AudioPcmFormat.MaxSampleRateHz}.",
                sourceId);
        }

        if (tempoBpmOverride is { } tempoOverride
            && (!double.IsFinite(tempoOverride) || tempoOverride <= 0.0))
        {
            return Result.Fail<TimelineSampleMap>(
                DiagnosticCodes.PlaybackInvalidOptions,
                "TempoBpmOverride must be a finite positive number.",
                sourceId);
        }

        var eventValidationFailure = ValidateEvents(timeline.Events, tempoBpmOverride);
        if (eventValidationFailure is not null)
        {
            return Result.Fail<TimelineSampleMap>(eventValidationFailure);
        }

        if (timeline.Events.IsEmpty)
        {
            var defaultTempo = tempoBpmOverride ?? 72.0;
            return Result.Ok(new TimelineSampleMap(
                timeline.Revision,
                timeline.MusicSectionId,
                sampleRateHz,
                totalFrames: 0,
                melodySpans: ImmutableArray<TimelineSampleSpan>.Empty,
                isonSpans: ImmutableArray<TimelineSampleSpan>.Empty,
                tempoMap: [new TempoSegment(RationalBeat.Zero, 0.0, defaultTempo)]));
        }

        var tempoMap = BuildTempoMap(timeline.Events, tempoBpmOverride);
        var melodySpans = ScheduleMonophonicVoice(
            timeline.Events,
            PerformanceVoice.Melody,
            tempoMap,
            sampleRateHz);
        var isonSpans = ScheduleMonophonicVoice(
            timeline.Events,
            PerformanceVoice.Ison,
            tempoMap,
            sampleRateHz);

        var totalFrames = Math.Max(
            GetLastEndFrame(melodySpans),
            GetLastEndFrame(isonSpans));

        return Result.Ok(new TimelineSampleMap(
            timeline.Revision,
            timeline.MusicSectionId,
            sampleRateHz,
            totalFrames,
            melodySpans,
            isonSpans,
            tempoMap));
    }

    public PlaybackPositionSnapshot ResolveAtSample(long samplePosition, PlaybackState state)
    {
        if (state == PlaybackState.Stopped)
        {
            return PlaybackPositionSnapshot.Stopped;
        }

        var clamped = Math.Clamp(samplePosition, 0, TotalFrames);
        var elapsedSeconds = SampleRateHz > 0 ? (double)clamped / SampleRateHz : 0.0;

        var melodySpan = FindSpanAtFrame(MelodySpans, clamped);
        var isonSpan = FindSpanAtFrame(IsonSpans, clamped);

        var activeSourceNodeId = melodySpan?.SourceNodeId
            ?? (MelodySpans.IsEmpty ? isonSpan?.SourceNodeId : null);
        var activeEventIndex = melodySpan?.EventIndex
            ?? (MelodySpans.IsEmpty ? isonSpan?.EventIndex : null);

        return new PlaybackPositionSnapshot(
            state,
            Revision,
            MusicSectionId,
            clamped,
            TotalFrames,
            SampleRateHz,
            elapsedSeconds,
            TotalDurationSeconds,
            activeSourceNodeId,
            activeEventIndex,
            melodySpan?.FrequencyHz,
            isonSpan?.FrequencyHz);
    }

    public double SampleToBeat(long samplePosition)
    {
        if (_tempoMap.IsEmpty || SampleRateHz <= 0)
        {
            return 0.0;
        }

        var clamped = Math.Clamp(samplePosition, 0, TotalFrames);
        var seconds = (double)clamped / SampleRateHz;

        var active = _tempoMap[0];
        for (var i = 1; i < _tempoMap.Length; i++)
        {
            if (_tempoMap[i].StartSeconds <= seconds)
            {
                active = _tempoMap[i];
            }
            else
            {
                break;
            }
        }

        var deltaSeconds = seconds - active.StartSeconds;
        return active.StartBeat.ToDouble() + (deltaSeconds * (active.TempoBpm / 60.0));
    }

    public long BeatToFrame(double beat)
    {
        if (_tempoMap.IsEmpty || !double.IsFinite(beat) || beat <= 0.0)
        {
            return 0;
        }

        var active = _tempoMap[0];
        for (var i = 1; i < _tempoMap.Length; i++)
        {
            if (_tempoMap[i].StartBeat.ToDouble() <= beat)
            {
                active = _tempoMap[i];
            }
            else
            {
                break;
            }
        }

        var seconds = active.StartSeconds + ((beat - active.StartBeat.ToDouble()) * (60.0 / active.TempoBpm));
        return (long)Math.Round(seconds * SampleRateHz, MidpointRounding.AwayFromZero);
    }

    private static TimelineSampleSpan? FindSpanAtFrame(ImmutableArray<TimelineSampleSpan> spans, long frame)
    {
        if (spans.IsEmpty)
        {
            return null;
        }

        var low = 0;
        var high = spans.Length - 1;
        while (low <= high)
        {
            var mid = low + ((high - low) / 2);
            var candidate = spans[mid];
            if (frame < candidate.StartFrame)
            {
                high = mid - 1;
            }
            else if (frame >= candidate.EndFrame)
            {
                low = mid + 1;
            }
            else
            {
                return candidate;
            }
        }

        return null;
    }

    private static Diagnostic? ValidateEvents(
        ImmutableArray<PerformanceEvent> events,
        double? tempoBpmOverride)
    {
        for (var i = 0; i < events.Length; i++)
        {
            var ev = events[i];
            var sourceId = ev.SourceNodeId.Value;

            if (ev.StartBeat.Numerator < 0 || ev.DurationBeats.Numerator <= 0)
            {
                return Diagnostic.Error(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    "PerformanceEvent must have a non-negative StartBeat and positive DurationBeats.",
                    sourceId);
            }

            if (!double.IsFinite(ev.FrequencyHz) || ev.FrequencyHz <= 0.0)
            {
                return Diagnostic.Error(
                    DiagnosticCodes.PlaybackInvalidPitch,
                    "PerformanceEvent FrequencyHz must be a finite positive number.",
                    sourceId);
            }

            if (!IsValidUnitVolume(ev.Intensity))
            {
                return Diagnostic.Error(
                    DiagnosticCodes.PlaybackInvalidVolume,
                    "PerformanceEvent Intensity must be a finite value in [0.0, 1.0].",
                    sourceId);
            }

            var effectiveTempo = tempoBpmOverride ?? ev.TempoBpm;
            if (!double.IsFinite(effectiveTempo) || effectiveTempo <= 0.0)
            {
                return Diagnostic.Error(
                    DiagnosticCodes.DocInvalidTempo,
                    "PerformanceEvent TempoBpm must be a finite positive number.",
                    sourceId);
            }
        }

        return null;
    }

    private static ImmutableArray<TempoSegment> BuildTempoMap(
        ImmutableArray<PerformanceEvent> events,
        double? tempoBpmOverride)
    {
        if (tempoBpmOverride is { } fixedTempo)
        {
            return [new TempoSegment(RationalBeat.Zero, 0.0, fixedTempo)];
        }

        var ordered = new List<PerformanceEvent>(events.Length);
        for (var i = 0; i < events.Length; i++)
        {
            ordered.Add(events[i]);
        }

        ordered.Sort(static (left, right) =>
        {
            var cmp = left.StartBeat.CompareTo(right.StartBeat);
            return cmp != 0 ? cmp : left.EventIndex.CompareTo(right.EventIndex);
        });

        var builder = ImmutableArray.CreateBuilder<TempoSegment>();
        var currentBeat = RationalBeat.Zero;
        var currentSeconds = 0.0;
        var currentTempo = ordered[0].TempoBpm;
        builder.Add(new TempoSegment(currentBeat, currentSeconds, currentTempo));

        for (var i = 0; i < ordered.Count; i++)
        {
            var ev = ordered[i];
            if (Math.Abs(ev.TempoBpm - currentTempo) <= 1e-9)
            {
                continue;
            }

            if (ev.StartBeat <= currentBeat)
            {
                currentTempo = ev.TempoBpm;
                builder[^1] = new TempoSegment(currentBeat, currentSeconds, currentTempo);
                continue;
            }

            var delta = ev.StartBeat - currentBeat;
            currentSeconds += ((double)delta.Numerator * 60.0) / ((double)delta.Denominator * currentTempo);
            currentBeat = ev.StartBeat;
            currentTempo = ev.TempoBpm;
            builder.Add(new TempoSegment(currentBeat, currentSeconds, currentTempo));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<TimelineSampleSpan> ScheduleMonophonicVoice(
        ImmutableArray<PerformanceEvent> events,
        PerformanceVoice voice,
        ImmutableArray<TempoSegment> tempoMap,
        int sampleRateHz)
    {
        var voiceEvents = new List<PerformanceEvent>();
        for (var i = 0; i < events.Length; i++)
        {
            if (events[i].Voice == voice)
            {
                voiceEvents.Add(events[i]);
            }
        }

        if (voiceEvents.Count == 0)
        {
            return ImmutableArray<TimelineSampleSpan>.Empty;
        }

        voiceEvents.Sort(static (left, right) =>
        {
            var cmp = left.StartBeat.CompareTo(right.StartBeat);
            return cmp != 0 ? cmp : left.EventIndex.CompareTo(right.EventIndex);
        });

        var scheduled = new List<TimelineSampleSpan>(voiceEvents.Count);
        for (var i = 0; i < voiceEvents.Count; i++)
        {
            var ev = voiceEvents[i];
            var startFrame = BeatToFrame(ev.StartBeat, tempoMap, sampleRateHz);
            var endFrame = BeatToFrame(ev.EndBeat, tempoMap, sampleRateHz);

            if (endFrame <= startFrame)
            {
                continue;
            }

            if (scheduled.Count > 0)
            {
                var previous = scheduled[^1];
                if (previous.EndFrame > startFrame)
                {
                    if (startFrame == previous.StartFrame)
                    {
                        scheduled.RemoveAt(scheduled.Count - 1);
                    }
                    else
                    {
                        scheduled[^1] = previous with { EndFrame = startFrame };
                    }
                }
            }

            scheduled.Add(new TimelineSampleSpan(
                ev.SourceNodeId,
                ev.EventIndex,
                voice,
                startFrame,
                endFrame,
                ev.FrequencyHz,
                ev.Intensity));
        }

        return [.. scheduled];
    }

    private static long BeatToFrame(RationalBeat beat, ImmutableArray<TempoSegment> tempoMap, int sampleRateHz)
    {
        var active = tempoMap[0];
        for (var i = 1; i < tempoMap.Length; i++)
        {
            if (tempoMap[i].StartBeat <= beat)
            {
                active = tempoMap[i];
            }
            else
            {
                break;
            }
        }

        var delta = beat - active.StartBeat;
        var exactFrames = (active.StartSeconds * sampleRateHz)
            + (((double)delta.Numerator * 60.0 * sampleRateHz) / ((double)delta.Denominator * active.TempoBpm));
        return (long)Math.Round(exactFrames, MidpointRounding.AwayFromZero);
    }

    private static long GetLastEndFrame(ImmutableArray<TimelineSampleSpan> spans)
        => spans.IsEmpty ? 0 : spans[^1].EndFrame;

    private static bool IsValidUnitVolume(double value)
        => double.IsFinite(value) && value >= 0.0 && value <= 1.0;

    private readonly record struct TempoSegment(
        RationalBeat StartBeat,
        double StartSeconds,
        double TempoBpm);
}
