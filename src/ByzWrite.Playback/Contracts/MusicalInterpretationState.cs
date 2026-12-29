using ByzWrite.Core.Documents;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Strictly immutable musical interpretation state tracked during score compilation.
/// Changing <see cref="ActiveScale"/> preserves <see cref="ActiveIsonFrequencyHz"/> unchanged
/// per <see cref="IsonScaleChangeBehavior.HoldPhysicalFrequency"/>.
/// </summary>
public sealed record MusicalInterpretationState
{
    public MusicalInterpretationState(
        ScaleDefinition baseScale,
        ScaleDefinition activeScale,
        int currentAbsoluteStep,
        double effectiveReferenceA4Hz,
        double currentTempoBpm,
        RationalBeat? cursorBeat = null,
        double? activeIsonFrequencyHz = null,
        RationalBeat? activeIsonStartBeat = null,
        InlineId? activeIsonSourceNodeId = null,
        double? activeIsonTempoBpm = null)
    {
        ArgumentNullException.ThrowIfNull(baseScale);
        ArgumentNullException.ThrowIfNull(activeScale);

        if (!double.IsFinite(effectiveReferenceA4Hz) || effectiveReferenceA4Hz <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(effectiveReferenceA4Hz), "EffectiveReferenceA4Hz must be a finite positive number.");
        }

        if (!double.IsFinite(currentTempoBpm) || currentTempoBpm <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentTempoBpm), "CurrentTempoBpm must be a finite positive number.");
        }

        BaseScale = baseScale;
        ActiveScale = activeScale;
        CurrentAbsoluteStep = currentAbsoluteStep;
        EffectiveReferenceA4Hz = effectiveReferenceA4Hz;
        CurrentTempoBpm = currentTempoBpm;
        CursorBeat = cursorBeat ?? RationalBeat.Zero;
        ActiveIsonFrequencyHz = activeIsonFrequencyHz;
        ActiveIsonStartBeat = activeIsonStartBeat ?? RationalBeat.Zero;
        ActiveIsonSourceNodeId = activeIsonSourceNodeId;
        ActiveIsonTempoBpm = activeIsonTempoBpm ?? currentTempoBpm;
    }

    public ScaleDefinition BaseScale { get; init; }

    public ScaleDefinition ActiveScale { get; init; }

    public int CurrentAbsoluteStep { get; init; }

    public double EffectiveReferenceA4Hz { get; init; }

    public double CurrentTempoBpm { get; init; }

    public RationalBeat CursorBeat { get; init; }

    public double? ActiveIsonFrequencyHz { get; init; }

    public RationalBeat ActiveIsonStartBeat { get; init; }

    public InlineId? ActiveIsonSourceNodeId { get; init; }

    public double ActiveIsonTempoBpm { get; init; }

    public PitchDescriptor CurrentPitch => ScaleDefinition.FromAbsoluteStep(CurrentAbsoluteStep);

    public double CurrentMelodyFrequencyHz => ActiveScale.GetFrequencyHz(CurrentAbsoluteStep, EffectiveReferenceA4Hz);

    public double GetMelodyFrequencyHz(double additionalCentsOffset = 0.0)
        => ActiveScale.GetFrequencyHz(CurrentAbsoluteStep, EffectiveReferenceA4Hz, additionalCentsOffset);

    public MusicalInterpretationState WithStepDelta(int stepDelta)
        => this with { CurrentAbsoluteStep = checked(CurrentAbsoluteStep + stepDelta) };

    public MusicalInterpretationState WithAbsoluteStep(int absoluteStep, double effectiveReferenceA4Hz)
    {
        if (!double.IsFinite(effectiveReferenceA4Hz) || effectiveReferenceA4Hz <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(effectiveReferenceA4Hz), "EffectiveReferenceA4Hz must be a finite positive number.");
        }

        return this with
        {
            CurrentAbsoluteStep = absoluteStep,
            EffectiveReferenceA4Hz = effectiveReferenceA4Hz,
        };
    }

    public MusicalInterpretationState WithActiveScale(ScaleDefinition activeScale)
    {
        ArgumentNullException.ThrowIfNull(activeScale);
        return this with { ActiveScale = activeScale };
    }

    public MusicalInterpretationState WithBaseAndActiveScale(ScaleDefinition scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        return this with
        {
            BaseScale = scale,
            ActiveScale = scale,
        };
    }

    /// <summary>
    /// Applies a same-degree or cross-degree (parallagi) fthora modulation at a continuous
    /// sounding frequency (Hz). Preserves <see cref="ActiveIsonFrequencyHz"/> and all other
    /// ison span state unchanged per <see cref="IsonScaleChangeBehavior.HoldPhysicalFrequency"/>.
    /// </summary>
    public MusicalInterpretationState WithFthoraModulation(
        ScaleDefinition targetScale,
        int targetStepInOctave,
        double continuousFrequencyHz)
    {
        ArgumentNullException.ThrowIfNull(targetScale);

        if (targetStepInOctave < 0 || targetStepInOctave >= ScaleDefinition.StepsPerOctave)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetStepInOctave),
                targetStepInOctave,
                $"Target step index must be between 0 and {ScaleDefinition.StepsPerOctave - 1}.");
        }

        if (!double.IsFinite(continuousFrequencyHz) || continuousFrequencyHz <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(continuousFrequencyHz),
                "Continuous frequency Hz must be a finite positive number.");
        }

        var (currentOctave, _) = ScaleDefinition.FloorDivRem(CurrentAbsoluteStep, ScaleDefinition.StepsPerOctave);
        var newAbsoluteStep = checked((currentOctave * ScaleDefinition.StepsPerOctave) + targetStepInOctave);
        var newEffectiveReferenceA4Hz = targetScale.ComputeReanchoredReferenceA4Hz(newAbsoluteStep, continuousFrequencyHz);

        return this with
        {
            ActiveScale = targetScale,
            CurrentAbsoluteStep = newAbsoluteStep,
            EffectiveReferenceA4Hz = newEffectiveReferenceA4Hz,
        };
    }

    public MusicalInterpretationState WithCursorBeat(RationalBeat cursorBeat)
        => this with { CursorBeat = cursorBeat };

    public MusicalInterpretationState WithTempo(double tempoBpm)
    {
        if (!double.IsFinite(tempoBpm) || tempoBpm <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(tempoBpm), "TempoBpm must be a finite positive number.");
        }

        return this with
        {
            CurrentTempoBpm = tempoBpm,
            ActiveIsonTempoBpm = tempoBpm,
        };
    }
}
