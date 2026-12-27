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

        var sampleMapResult = TimelineSampleMap.Create(timeline, opts.SampleRateHz, opts.TempoBpmOverride);
        if (sampleMapResult.IsFailure)
        {
            return Result.Fail<PcmAudioStream>(sampleMapResult.Error);
        }

        var sampleMap = sampleMapResult.Value;
        var melodySegments = ToSynthesizedSegments(
            sampleMap.MelodySpans,
            opts.SampleRateHz,
            opts.MelodyAttackMs,
            opts.MelodyReleaseMs);
        var isonSegments = ToSynthesizedSegments(
            sampleMap.IsonSpans,
            opts.SampleRateHz,
            opts.IsonAttackMs,
            opts.IsonReleaseMs);

        return Result.Ok<PcmAudioStream>(new TimelinePcmStream(
            opts.SampleRateHz,
            opts.Channels,
            sampleMap.TotalFrames,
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

    private static ImmutableArray<SynthesizedNoteSegment> ToSynthesizedSegments(
        ImmutableArray<TimelineSampleSpan> spans,
        int sampleRateHz,
        double attackMs,
        double releaseMs)
    {
        if (spans.IsEmpty)
        {
            return ImmutableArray<SynthesizedNoteSegment>.Empty;
        }

        var rawAttackFrames = MsToFrames(attackMs, sampleRateHz);
        var rawReleaseFrames = MsToFrames(releaseMs, sampleRateHz);

        var result = ImmutableArray.CreateBuilder<SynthesizedNoteSegment>(spans.Length);
        for (var i = 0; i < spans.Length; i++)
        {
            var span = spans[i];
            var (attackFrames, releaseFrames) = FitEnvelopeFrames(span.LengthFrames, rawAttackFrames, rawReleaseFrames);

            result.Add(new SynthesizedNoteSegment(
                span.StartFrame,
                span.EndFrame,
                span.FrequencyHz,
                span.Intensity,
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

    private static long MsToFrames(double milliseconds, int sampleRateHz)
        => (long)Math.Round((milliseconds / 1000.0) * sampleRateHz, MidpointRounding.AwayFromZero);

    private static bool IsValidNonNegativeFinite(double value)
        => double.IsFinite(value) && value >= 0.0;

    private static bool IsValidUnitVolume(double value)
        => double.IsFinite(value) && value >= 0.0 && value <= 1.0;
}
