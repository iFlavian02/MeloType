using System.Collections.Immutable;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Synthesis;

internal readonly record struct SynthesizedNoteSegment(
    long StartFrame,
    long EndFrame,
    double FrequencyHz,
    double Intensity,
    long AttackFrames,
    long ReleaseFrames)
{
    public long LengthFrames => EndFrame - StartFrame;
}

/// <summary>
/// Compiles a <see cref="PerformanceTimeline"/> into a monophonic two-voice (melody + single ison)
/// PCM stream with band-limited additive timbre, raised-cosine attack/release envelopes,
/// independent live volume controls, and guaranteed headroom.
/// </summary>
public sealed class TwoVoicePcmSynthesizer : ITimelineSynthesizer
{
    public Result<PcmAudioStream, Diagnostic> CreatePcmStream(
        PerformanceTimeline timeline,
        SynthesisOptions? options = null,
        VoiceMixSettings? mixSettings = null)
    {
        ArgumentNullException.ThrowIfNull(timeline);

        var opts = options ?? new SynthesisOptions();
        var mix = mixSettings ?? new VoiceMixSettings();

        var validationFailure = ValidateOptionsAndMix(opts, mix, timeline.MusicSectionId.Value);
        if (validationFailure is not null)
        {
            return Result.Fail<PcmAudioStream>(validationFailure);
        }

        var eventValidationFailure = ValidateEvents(timeline.Events, opts.TempoBpmOverride);
        if (eventValidationFailure is not null)
        {
            return Result.Fail<PcmAudioStream>(eventValidationFailure);
        }

        if (timeline.Events.IsEmpty)
        {
            return Result.Ok<PcmAudioStream>(new TimelinePcmStream(
                opts.SampleRateHz,
                opts.Channels,
                totalFrames: 0,
                melodySegments: ImmutableArray<SynthesizedNoteSegment>.Empty,
                isonSegments: ImmutableArray<SynthesizedNoteSegment>.Empty,
                headroomPeakLimit: opts.HeadroomPeakLimit,
                initialMix: mix));
        }

        var tempoMap = BuildTempoMap(timeline.Events, opts.TempoBpmOverride);
        var melodySegments = ScheduleMonophonicVoice(
            timeline.Events,
            PerformanceVoice.Melody,
            tempoMap,
            opts.SampleRateHz,
            opts.MelodyAttackMs,
            opts.MelodyReleaseMs);
        var isonSegments = ScheduleMonophonicVoice(
            timeline.Events,
            PerformanceVoice.Ison,
            tempoMap,
            opts.SampleRateHz,
            opts.IsonAttackMs,
            opts.IsonReleaseMs);

        var totalFrames = Math.Max(
            GetLastEndFrame(melodySegments),
            GetLastEndFrame(isonSegments));

        return Result.Ok<PcmAudioStream>(new TimelinePcmStream(
            opts.SampleRateHz,
            opts.Channels,
            totalFrames,
            melodySegments,
            isonSegments,
            opts.HeadroomPeakLimit,
            mix));
    }

    private static Diagnostic? ValidateOptionsAndMix(
        SynthesisOptions options,
        VoiceMixSettings mix,
        string sourceId)
    {
        if (!AudioPcmFormat.IsValidSampleRate(options.SampleRateHz))
        {
            return Diagnostic.Error(
                DiagnosticCodes.AudioInvalidConfig,
                $"SampleRateHz must be between {AudioPcmFormat.MinSampleRateHz} and {AudioPcmFormat.MaxSampleRateHz}.",
                sourceId);
        }

        if (!AudioPcmFormat.IsValidChannelCount(options.Channels))
        {
            return Diagnostic.Error(
                DiagnosticCodes.AudioInvalidConfig,
                $"Channels must be between {AudioPcmFormat.MinChannels} and {AudioPcmFormat.MaxChannels}.",
                sourceId);
        }

        if (!IsValidNonNegativeFinite(options.MelodyAttackMs)
            || !IsValidNonNegativeFinite(options.MelodyReleaseMs)
            || !IsValidNonNegativeFinite(options.IsonAttackMs)
            || !IsValidNonNegativeFinite(options.IsonReleaseMs))
        {
            return Diagnostic.Error(
                DiagnosticCodes.PlaybackInvalidEnvelope,
                "Attack and release durations must be finite non-negative milliseconds.",
                sourceId);
        }

        if (!double.IsFinite(options.HeadroomPeakLimit)
            || options.HeadroomPeakLimit <= 0.0
            || options.HeadroomPeakLimit > 1.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.PlaybackInvalidEnvelope,
                "HeadroomPeakLimit must be a finite value in (0.0, 1.0].",
                sourceId);
        }

        if (options.TempoBpmOverride is { } tempoOverride
            && (!double.IsFinite(tempoOverride) || tempoOverride <= 0.0))
        {
            return Diagnostic.Error(
                DiagnosticCodes.PlaybackInvalidOptions,
                "TempoBpmOverride must be a finite positive number.",
                sourceId);
        }

        if (!IsValidUnitVolume(mix.MelodyVolume)
            || !IsValidUnitVolume(mix.IsonVolume)
            || !IsValidUnitVolume(mix.MasterGain))
        {
            return Diagnostic.Error(
                DiagnosticCodes.PlaybackInvalidVolume,
                "MelodyVolume, IsonVolume, and MasterGain must be finite values in [0.0, 1.0].",
                sourceId);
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

            var deltaBeats = (ev.StartBeat - currentBeat).ToDouble();
            currentSeconds += deltaBeats * (60.0 / currentTempo);
            currentBeat = ev.StartBeat;
            currentTempo = ev.TempoBpm;
            builder.Add(new TempoSegment(currentBeat, currentSeconds, currentTempo));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<SynthesizedNoteSegment> ScheduleMonophonicVoice(
        ImmutableArray<PerformanceEvent> events,
        PerformanceVoice voice,
        ImmutableArray<TempoSegment> tempoMap,
        int sampleRateHz,
        double attackMs,
        double releaseMs)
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
            return ImmutableArray<SynthesizedNoteSegment>.Empty;
        }

        voiceEvents.Sort(static (left, right) =>
        {
            var cmp = left.StartBeat.CompareTo(right.StartBeat);
            return cmp != 0 ? cmp : left.EventIndex.CompareTo(right.EventIndex);
        });

        var rawAttackFrames = MsToFrames(attackMs, sampleRateHz);
        var rawReleaseFrames = MsToFrames(releaseMs, sampleRateHz);

        var scheduled = new List<(long StartFrame, long EndFrame, double FrequencyHz, double Intensity)>(voiceEvents.Count);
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
                        scheduled[^1] = (previous.StartFrame, startFrame, previous.FrequencyHz, previous.Intensity);
                    }
                }
            }

            scheduled.Add((startFrame, endFrame, ev.FrequencyHz, ev.Intensity));
        }

        var result = ImmutableArray.CreateBuilder<SynthesizedNoteSegment>(scheduled.Count);
        for (var i = 0; i < scheduled.Count; i++)
        {
            var item = scheduled[i];
            var segmentFrames = item.EndFrame - item.StartFrame;
            var (attackFrames, releaseFrames) = FitEnvelopeFrames(segmentFrames, rawAttackFrames, rawReleaseFrames);

            result.Add(new SynthesizedNoteSegment(
                item.StartFrame,
                item.EndFrame,
                item.FrequencyHz,
                item.Intensity,
                attackFrames,
                releaseFrames));
        }

        return result.ToImmutable();
    }

    private static (long AttackFrames, long ReleaseFrames) FitEnvelopeFrames(
        long segmentFrames,
        long requestedAttackFrames,
        long requestedReleaseFrames)
    {
        if (segmentFrames <= 0)
        {
            return (0, 0);
        }

        var attack = Math.Max(0, requestedAttackFrames);
        var release = Math.Max(0, requestedReleaseFrames);

        if (attack + release <= segmentFrames)
        {
            return (attack, release);
        }

        var total = (double)(attack + release);
        var scaledAttack = (long)Math.Floor(segmentFrames * (attack / total));
        var scaledRelease = (long)Math.Floor(segmentFrames * (release / total));

        if (scaledAttack + scaledRelease > segmentFrames)
        {
            scaledRelease = Math.Max(0, segmentFrames - scaledAttack);
        }

        return (scaledAttack, scaledRelease);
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

        var seconds = active.StartSeconds + ((beat - active.StartBeat).ToDouble() * (60.0 / active.TempoBpm));
        return (long)Math.Round(seconds * sampleRateHz, MidpointRounding.AwayFromZero);
    }

    private static long MsToFrames(double milliseconds, int sampleRateHz)
        => (long)Math.Round((milliseconds / 1000.0) * sampleRateHz, MidpointRounding.AwayFromZero);

    private static long GetLastEndFrame(ImmutableArray<SynthesizedNoteSegment> segments)
        => segments.IsEmpty ? 0 : segments[^1].EndFrame;

    private static bool IsValidNonNegativeFinite(double value)
        => double.IsFinite(value) && value >= 0.0;

    private static bool IsValidUnitVolume(double value)
        => double.IsFinite(value) && value >= 0.0 && value <= 1.0;

    private readonly record struct TempoSegment(
        RationalBeat StartBeat,
        double StartSeconds,
        double TempoBpm);
}
