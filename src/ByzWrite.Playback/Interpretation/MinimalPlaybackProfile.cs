using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Interpretation;

/// <summary>
/// Reviewed simplified diatonic playback profile for S08.1 minimal catalog compilation.
/// Uses a 7-step diatonic scale anchored at Ke = A4 (440 Hz default) and supports only
/// signs marked <see cref="PlaybackSupportStatus.MinimalProfile"/> in the notation catalog.
/// </summary>
public static class MinimalPlaybackProfile
{
    public const string ProfileId = "profile.minimal.diatonic.v1";
    public const string DisplayName = "Simplified Diatonic Minimal Profile (S08.1)";
    public const double DefaultReferenceA4Hz = 440.0;
    public const double DefaultMelodyIntensity = 0.85;
    public const double DefaultIsonIntensity = 0.55;

    private const int StepsPerOctave = 7;
    private const int SemitonesPerOctave = 12;
    private const int KeSemitonesAboveNi = 9;

    private static readonly int[] DiatonicSemitones = [0, 2, 4, 5, 7, 9, 11];
    private static readonly string[] CanonicalStepNames = ["Ni", "Pa", "Vu", "Ga", "Di", "Ke", "Zo"];

    public static PitchDescriptor DefaultInitialPitch => PitchDescriptor.Pa;

    public static RationalBeat DefaultStepDuration => RationalBeat.One;

    public static bool TryParseStepIndex(string? stepName, out int stepIndexInOctave)
    {
        if (string.IsNullOrWhiteSpace(stepName))
        {
            stepIndexInOctave = 0;
            return false;
        }

        switch (stepName.Trim().ToLowerInvariant())
        {
            case "ni":
                stepIndexInOctave = 0;
                return true;
            case "pa":
                stepIndexInOctave = 1;
                return true;
            case "vu":
                stepIndexInOctave = 2;
                return true;
            case "ga":
                stepIndexInOctave = 3;
                return true;
            case "di":
                stepIndexInOctave = 4;
                return true;
            case "ke":
                stepIndexInOctave = 5;
                return true;
            case "zo":
                stepIndexInOctave = 6;
                return true;
            default:
                stepIndexInOctave = 0;
                return false;
        }
    }

    public static bool TryToAbsoluteStep(PitchDescriptor pitch, out int absoluteStep)
    {
        ArgumentNullException.ThrowIfNull(pitch);

        if (!TryParseStepIndex(pitch.StepName, out var stepIndexInOctave))
        {
            absoluteStep = 0;
            return false;
        }

        try
        {
            absoluteStep = checked((pitch.OctaveOffset * StepsPerOctave) + stepIndexInOctave);
            return true;
        }
        catch (OverflowException)
        {
            absoluteStep = 0;
            return false;
        }
    }

    public static PitchDescriptor FromAbsoluteStep(int absoluteStep)
    {
        var (octave, stepInOctave) = FloorDivRem(absoluteStep, StepsPerOctave);
        return new PitchDescriptor(CanonicalStepNames[stepInOctave], octave);
    }

    public static double GetFrequencyHz(int absoluteStep, double referenceA4Hz)
    {
        var semitonesFromA4 = GetSemitonesFromA4(absoluteStep);
        return referenceA4Hz * Math.Pow(2.0, semitonesFromA4 / (double)SemitonesPerOctave);
    }

    public static bool TryGetFrequencyHz(PitchDescriptor pitch, double referenceA4Hz, out double frequencyHz)
    {
        ArgumentNullException.ThrowIfNull(pitch);

        if (pitch.ReferenceHz is { } explicitHz)
        {
            if (double.IsFinite(explicitHz) && explicitHz > 0.0)
            {
                frequencyHz = explicitHz;
                return true;
            }

            frequencyHz = 0.0;
            return false;
        }

        if (!double.IsFinite(referenceA4Hz) || referenceA4Hz <= 0.0)
        {
            frequencyHz = 0.0;
            return false;
        }

        if (!TryToAbsoluteStep(pitch, out var absoluteStep))
        {
            frequencyHz = 0.0;
            return false;
        }

        frequencyHz = GetFrequencyHz(absoluteStep, referenceA4Hz);
        return double.IsFinite(frequencyHz) && frequencyHz > 0.0;
    }

    public static Result<double, Diagnostic> ResolveEffectiveReferenceA4Hz(
        PitchDescriptor anchorPitch,
        double fallbackReferenceA4Hz,
        string sourceId)
    {
        ArgumentNullException.ThrowIfNull(anchorPitch);

        if (!double.IsFinite(fallbackReferenceA4Hz) || fallbackReferenceA4Hz <= 0.0)
        {
            return Result.Fail<double>(
                DiagnosticCodes.PlaybackInvalidOptions,
                "ReferenceA4Hz must be a finite positive number.",
                sourceId);
        }

        if (!TryToAbsoluteStep(anchorPitch, out var absoluteStep))
        {
            return Result.Fail<double>(
                DiagnosticCodes.PlaybackInvalidPitch,
                $"Pitch '{anchorPitch.StepName}' is not recognized by the simplified minimal profile.",
                sourceId);
        }

        if (anchorPitch.ReferenceHz is not { } referenceHz)
        {
            return Result.Ok(fallbackReferenceA4Hz);
        }

        if (!double.IsFinite(referenceHz) || referenceHz <= 0.0)
        {
            return Result.Fail<double>(
                DiagnosticCodes.PlaybackInvalidPitch,
                "Pitch ReferenceHz must be a finite positive number.",
                sourceId);
        }

        var semitonesFromA4 = GetSemitonesFromA4(absoluteStep);
        var effectiveA4 = referenceHz / Math.Pow(2.0, semitonesFromA4 / (double)SemitonesPerOctave);
        if (!double.IsFinite(effectiveA4) || effectiveA4 <= 0.0)
        {
            return Result.Fail<double>(
                DiagnosticCodes.PlaybackInvalidPitch,
                "Computed effective reference A4 frequency is invalid.",
                sourceId);
        }

        return Result.Ok(effectiveA4);
    }

    public static bool IsSupportedScaleProfile(ScaleProfileRef scaleProfile)
    {
        ArgumentNullException.ThrowIfNull(scaleProfile);

        return string.Equals(scaleProfile.ProfileId, ScaleProfileRef.DiatonicDefault.ProfileId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(scaleProfile.ProfileId, ProfileId, StringComparison.OrdinalIgnoreCase);
    }

    public static ImmutableHashSet<SignId> GetSupportedSignIds(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var builder = ImmutableHashSet.CreateBuilder<SignId>();
        for (var i = 0; i < catalog.Signs.Length; i++)
        {
            var entry = catalog.Signs[i];
            if (entry.Status.Playback == PlaybackSupportStatus.MinimalProfile)
            {
                builder.Add(entry.SignId);
            }
        }

        return builder.ToImmutable();
    }

    private static int GetSemitonesFromA4(int absoluteStep)
    {
        var (octave, stepInOctave) = FloorDivRem(absoluteStep, StepsPerOctave);
        return (octave * SemitonesPerOctave) + DiatonicSemitones[stepInOctave] - KeSemitonesAboveNi;
    }

    private static (int Quotient, int Remainder) FloorDivRem(int dividend, int divisor)
    {
        var (quotient, remainder) = Math.DivRem(dividend, divisor);
        if (remainder < 0)
        {
            remainder += divisor;
            quotient -= 1;
        }

        return (quotient, remainder);
    }
}
