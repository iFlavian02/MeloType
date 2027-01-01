using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Strictly immutable definition of a 7-step Byzantine scale and its A4 reference anchor.
/// Supports 1881 Patriarchal Committee 72-moria scales, 12-TET minimal scales, and custom cents tunings.
/// </summary>
public sealed record ScaleDefinition
{
    public const int StepsPerOctave = 7;
    public const double CentsPerOctave = 1200.0;
    public const int PatriarchalMoriaPerOctave = 72;
    public const double CentsPerMorion = CentsPerOctave / PatriarchalMoriaPerOctave;

    private static readonly string[] CanonicalStepNames = ["Ni", "Pa", "Vu", "Ga", "Di", "Ke", "Zo"];
    private static readonly int[] CanonicalDiatonicMoriaFromNi = [0, 12, 22, 30, 42, 54, 64];
    private const int CanonicalDiatonicAnchorMoria = 54;

    public ScaleDefinition(
        string profileId,
        string displayName,
        ScaleTuningSystem tuningSystem,
        ImmutableArray<double> centsFromNi,
        double referenceAnchorCentsFromNi,
        ImmutableArray<int> moriaFromNi = default,
        int? referenceAnchorMoria = null,
        string baseNote = "Ni",
        bool useDiatonicOutsideBaseOctave = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        if (centsFromNi.IsDefault || centsFromNi.Length != StepsPerOctave)
        {
            throw new ArgumentException($"Scale '{profileId}' must define exactly {StepsPerOctave} step entries.", nameof(centsFromNi));
        }

        for (var i = 0; i < StepsPerOctave; i++)
        {
            var value = centsFromNi[i];
            if (!double.IsFinite(value))
            {
                throw new ArgumentException($"Scale '{profileId}' step {i} must be finite.", nameof(centsFromNi));
            }

            if (i == 0 && Math.Abs(value) > 1e-12)
            {
                throw new ArgumentException($"Scale '{profileId}' must start at Ni = 0 cents.", nameof(centsFromNi));
            }

            if (i > 0 && value <= centsFromNi[i - 1])
            {
                throw new ArgumentException($"Scale '{profileId}' centsFromNi entries must be strictly increasing.", nameof(centsFromNi));
            }
        }

        if (centsFromNi[StepsPerOctave - 1] >= CentsPerOctave)
        {
            throw new ArgumentException($"Scale '{profileId}' final step must be strictly less than {CentsPerOctave} cents.", nameof(centsFromNi));
        }

        if (!double.IsFinite(referenceAnchorCentsFromNi))
        {
            throw new ArgumentOutOfRangeException(nameof(referenceAnchorCentsFromNi), "Reference anchor cents must be finite.");
        }

        var normalizedMoria = moriaFromNi.IsDefault ? ImmutableArray<int>.Empty : moriaFromNi;
        if (tuningSystem == ScaleTuningSystem.Patriarchal72Moria)
        {
            if (normalizedMoria.Length != StepsPerOctave)
            {
                throw new ArgumentException($"Patriarchal 72-moria scale '{profileId}' must define {StepsPerOctave} moria entries.", nameof(moriaFromNi));
            }

            if (referenceAnchorMoria is null)
            {
                throw new ArgumentException($"Patriarchal 72-moria scale '{profileId}' must define referenceAnchorMoria.", nameof(referenceAnchorMoria));
            }
        }
        else if (!normalizedMoria.IsEmpty && normalizedMoria.Length != StepsPerOctave)
        {
            throw new ArgumentException($"Scale '{profileId}' moriaFromNi must be empty or have length {StepsPerOctave}.", nameof(moriaFromNi));
        }

        if (!TryParseStepIndex(baseNote, out var baseStepIndex))
        {
            throw new ArgumentException($"Scale '{profileId}' has unrecognized base note '{baseNote}'.", nameof(baseNote));
        }

        ProfileId = profileId.Trim();
        DisplayName = displayName.Trim();
        TuningSystem = tuningSystem;
        CentsFromNi = centsFromNi;
        ReferenceAnchorCentsFromNi = referenceAnchorCentsFromNi;
        MoriaFromNi = normalizedMoria;
        ReferenceAnchorMoria = referenceAnchorMoria;
        BaseNote = CanonicalStepNames[baseStepIndex];
        BaseStepIndex = baseStepIndex;
        UseDiatonicOutsideBaseOctave = useDiatonicOutsideBaseOctave;
    }

    public string ProfileId { get; init; }

    public string DisplayName { get; init; }

    public ScaleTuningSystem TuningSystem { get; init; }

    public ImmutableArray<double> CentsFromNi { get; init; }

    public double ReferenceAnchorCentsFromNi { get; init; }

    public ImmutableArray<int> MoriaFromNi { get; init; }

    public int? ReferenceAnchorMoria { get; init; }

    public string BaseNote { get; init; }

    public int BaseStepIndex { get; init; }

    public bool UseDiatonicOutsideBaseOctave { get; init; }

    public static ScaleDefinition FromPatriarchal72Moria(
        string profileId,
        string displayName,
        ImmutableArray<int> intervalsInMoria,
        int referenceAnchorMoria,
        string baseNote = "Ni",
        bool useDiatonicOutsideBaseOctave = false)
    {
        if (intervalsInMoria.IsDefault || intervalsInMoria.Length != StepsPerOctave)
        {
            throw new ArgumentException($"Patriarchal 72-moria scale '{profileId}' must define exactly {StepsPerOctave} intervals.", nameof(intervalsInMoria));
        }

        var moriaBuilder = ImmutableArray.CreateBuilder<int>(StepsPerOctave);
        var centsBuilder = ImmutableArray.CreateBuilder<double>(StepsPerOctave);
        var cumulative = 0;

        for (var i = 0; i < StepsPerOctave; i++)
        {
            var interval = intervalsInMoria[i];
            if (interval <= 0)
            {
                throw new ArgumentException($"Interval {i} in scale '{profileId}' must be positive.", nameof(intervalsInMoria));
            }

            moriaBuilder.Add(cumulative);
            centsBuilder.Add(cumulative * CentsPerMorion);
            cumulative += interval;
        }

        if (cumulative != PatriarchalMoriaPerOctave)
        {
            throw new ArgumentException($"Intervals in scale '{profileId}' must sum to {PatriarchalMoriaPerOctave} moria (got {cumulative}).", nameof(intervalsInMoria));
        }

        return new ScaleDefinition(
            profileId,
            displayName,
            ScaleTuningSystem.Patriarchal72Moria,
            centsBuilder.MoveToImmutable(),
            referenceAnchorMoria * CentsPerMorion,
            moriaBuilder.MoveToImmutable(),
            referenceAnchorMoria,
            baseNote,
            useDiatonicOutsideBaseOctave);
    }

    public static ScaleDefinition From12TetSemitones(
        string profileId,
        string displayName,
        ImmutableArray<int> semitonesFromNi,
        int referenceAnchorSemitones,
        string baseNote = "Ni")
    {
        if (semitonesFromNi.IsDefault || semitonesFromNi.Length != StepsPerOctave)
        {
            throw new ArgumentException($"12-TET scale '{profileId}' must define exactly {StepsPerOctave} step entries.", nameof(semitonesFromNi));
        }

        if (semitonesFromNi[0] != 0)
        {
            throw new ArgumentException($"12-TET scale '{profileId}' must start at Ni = 0 semitones.", nameof(semitonesFromNi));
        }

        var centsBuilder = ImmutableArray.CreateBuilder<double>(StepsPerOctave);
        for (var i = 0; i < StepsPerOctave; i++)
        {
            if (i > 0 && semitonesFromNi[i] <= semitonesFromNi[i - 1])
            {
                throw new ArgumentException($"12-TET scale '{profileId}' semitonesFromNi must be strictly increasing.", nameof(semitonesFromNi));
            }

            centsBuilder.Add(semitonesFromNi[i] * 100.0);
        }

        if (semitonesFromNi[StepsPerOctave - 1] >= 12)
        {
            throw new ArgumentException($"12-TET scale '{profileId}' final step must be strictly less than 12 semitones.", nameof(semitonesFromNi));
        }

        return new ScaleDefinition(
            profileId,
            displayName,
            ScaleTuningSystem.EqualTemperament12,
            centsBuilder.MoveToImmutable(),
            referenceAnchorSemitones * 100.0,
            baseNote: baseNote);
    }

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

    public static (int Quotient, int Remainder) FloorDivRem(int dividend, int divisor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(divisor);

        var (quotient, remainder) = Math.DivRem(dividend, divisor);
        if (remainder < 0)
        {
            remainder += divisor;
            quotient -= 1;
        }

        return (quotient, remainder);
    }

    public double GetCentsFromReferenceAnchor(int absoluteStep)
    {
        var (octave, stepInOctave) = FloorDivRem(absoluteStep, StepsPerOctave);

        if (TuningSystem == ScaleTuningSystem.Patriarchal72Moria
            && !MoriaFromNi.IsDefaultOrEmpty
            && ReferenceAnchorMoria is { } anchorMoria)
        {
            var deltaMoria = GetDeltaMoriaFromReferenceAnchor(absoluteStep, octave, stepInOctave, anchorMoria);
            return deltaMoria * CentsPerMorion;
        }

        return (octave * CentsPerOctave) + CentsFromNi[stepInOctave] - ReferenceAnchorCentsFromNi;
    }

    public double GetOctavesFromReferenceAnchor(int absoluteStep, double additionalCentsOffset = 0.0)
    {
        if (!double.IsFinite(additionalCentsOffset))
        {
            throw new ArgumentOutOfRangeException(nameof(additionalCentsOffset), "Additional cents offset must be finite.");
        }

        var (octave, stepInOctave) = FloorDivRem(absoluteStep, StepsPerOctave);
        var extraOctaves = additionalCentsOffset / CentsPerOctave;

        if (TuningSystem == ScaleTuningSystem.Patriarchal72Moria
            && !MoriaFromNi.IsDefaultOrEmpty
            && ReferenceAnchorMoria is { } anchorMoria)
        {
            var deltaMoria = GetDeltaMoriaFromReferenceAnchor(absoluteStep, octave, stepInOctave, anchorMoria);
            return (deltaMoria / (double)PatriarchalMoriaPerOctave) + extraOctaves;
        }

        if (TuningSystem == ScaleTuningSystem.EqualTemperament12)
        {
            var semitonesFromAnchor = (octave * 12.0) + ((CentsFromNi[stepInOctave] - ReferenceAnchorCentsFromNi) / 100.0);
            return (semitonesFromAnchor / 12.0) + extraOctaves;
        }

        return (((octave * CentsPerOctave) + CentsFromNi[stepInOctave] - ReferenceAnchorCentsFromNi) / CentsPerOctave) + extraOctaves;
    }

    public double GetFrequencyHz(int absoluteStep, double effectiveReferenceA4Hz, double additionalCentsOffset = 0.0)
    {
        if (!double.IsFinite(effectiveReferenceA4Hz) || effectiveReferenceA4Hz <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(effectiveReferenceA4Hz), "Reference A4 Hz must be a finite positive number.");
        }

        var octaves = GetOctavesFromReferenceAnchor(absoluteStep, additionalCentsOffset);
        return effectiveReferenceA4Hz * Math.Pow(2.0, octaves);
    }

    public bool TryGetFrequencyHz(PitchDescriptor pitch, double effectiveReferenceA4Hz, out double frequencyHz)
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

        if (!double.IsFinite(effectiveReferenceA4Hz) || effectiveReferenceA4Hz <= 0.0)
        {
            frequencyHz = 0.0;
            return false;
        }

        if (!TryToAbsoluteStep(pitch, out var absoluteStep))
        {
            frequencyHz = 0.0;
            return false;
        }

        frequencyHz = GetFrequencyHz(absoluteStep, effectiveReferenceA4Hz);
        return double.IsFinite(frequencyHz) && frequencyHz > 0.0;
    }

    public Result<double, Diagnostic> ResolveEffectiveReferenceA4Hz(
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
                $"Pitch '{anchorPitch.StepName}' is not recognized by scale profile '{ProfileId}'.",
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

        var effectiveA4 = ComputeReanchoredReferenceA4Hz(absoluteStep, referenceHz);
        if (!double.IsFinite(effectiveA4) || effectiveA4 <= 0.0)
        {
            return Result.Fail<double>(
                DiagnosticCodes.PlaybackInvalidPitch,
                "Computed effective reference A4 frequency is invalid.",
                sourceId);
        }

        return Result.Ok(effectiveA4);
    }

    public double ComputeReanchoredReferenceA4Hz(int targetAbsoluteStep, double continuousFrequencyHz)
    {
        if (!double.IsFinite(continuousFrequencyHz) || continuousFrequencyHz <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(continuousFrequencyHz), "Frequency Hz must be a finite positive number.");
        }

        return continuousFrequencyHz / Math.Pow(2.0, GetOctavesFromReferenceAnchor(targetAbsoluteStep));
    }

    public bool Equals(ScaleDefinition? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(ProfileId, other.ProfileId, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && TuningSystem == other.TuningSystem
            && ReferenceAnchorCentsFromNi.Equals(other.ReferenceAnchorCentsFromNi)
            && ReferenceAnchorMoria == other.ReferenceAnchorMoria
            && string.Equals(BaseNote, other.BaseNote, StringComparison.Ordinal)
            && UseDiatonicOutsideBaseOctave == other.UseDiatonicOutsideBaseOctave
            && SequenceEqual(CentsFromNi, other.CentsFromNi)
            && SequenceEqual(MoriaFromNi, other.MoriaFromNi);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ProfileId, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(TuningSystem);
        hash.Add(ReferenceAnchorCentsFromNi);
        hash.Add(ReferenceAnchorMoria);
        hash.Add(BaseNote, StringComparer.Ordinal);
        hash.Add(UseDiatonicOutsideBaseOctave);
        AddArrayHash(ref hash, CentsFromNi);
        AddArrayHash(ref hash, MoriaFromNi);
        return hash.ToHashCode();
    }

    private long GetDeltaMoriaFromReferenceAnchor(int absoluteStep, int octave, int stepInOctave, int anchorMoria)
    {
        if (UseDiatonicOutsideBaseOctave &&
            (absoluteStep < BaseStepIndex || absoluteStep > BaseStepIndex + StepsPerOctave))
        {
            return ((long)octave * PatriarchalMoriaPerOctave) + CanonicalDiatonicMoriaFromNi[stepInOctave] - CanonicalDiatonicAnchorMoria;
        }

        return ((long)octave * PatriarchalMoriaPerOctave) + MoriaFromNi[stepInOctave] - anchorMoria;
    }

    private static bool SequenceEqual<T>(ImmutableArray<T> left, ImmutableArray<T> right)
    {
        var normLeft = left.IsDefault ? ImmutableArray<T>.Empty : left;
        var normRight = right.IsDefault ? ImmutableArray<T>.Empty : right;

        if (normLeft.Length != normRight.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < normLeft.Length; i++)
        {
            if (!comparer.Equals(normLeft[i], normRight[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static void AddArrayHash<T>(ref HashCode hash, ImmutableArray<T> array)
    {
        var norm = array.IsDefault ? ImmutableArray<T>.Empty : array;
        hash.Add(norm.Length);

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < norm.Length; i++)
        {
            var item = norm[i];
            hash.Add(item is null ? 0 : comparer.GetHashCode(item));
        }
    }
}
