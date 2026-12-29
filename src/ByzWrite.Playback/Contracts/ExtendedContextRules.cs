using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Strictly immutable definition of an approved fthora modulation rule mapping a catalog sign
/// to its target scale profile and logical degree name/index (<c>docs/music-semantics.md</c> §4.1).
/// </summary>
public sealed record FthoraRule
{
    public FthoraRule(
        SignId signId,
        string targetScaleProfileId,
        int targetStepIndex,
        string targetStepName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetScaleProfileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetStepName);

        if (targetStepIndex < 0 || targetStepIndex >= ScaleDefinition.StepsPerOctave)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetStepIndex),
                targetStepIndex,
                $"Target step index must be between 0 and {ScaleDefinition.StepsPerOctave - 1}.");
        }

        SignId = signId;
        TargetScaleProfileId = targetScaleProfileId.Trim();
        TargetStepIndex = targetStepIndex;
        TargetStepName = targetStepName.Trim();
    }

    public SignId SignId { get; init; }

    public string TargetScaleProfileId { get; init; }

    public int TargetStepIndex { get; init; }

    public string TargetStepName { get; init; }
}

/// <summary>
/// Strictly immutable definition of an approved single-cluster accidental rule
/// (<c>docs/music-semantics.md</c> §4.2).
/// </summary>
public sealed record AccidentalRule
{
    public AccidentalRule(SignId signId, int moriaOffset)
    {
        SignId = signId;
        MoriaOffset = moriaOffset;
    }

    public SignId SignId { get; init; }

    public int MoriaOffset { get; init; }

    public double CentsOffset => MoriaOffset * ScaleDefinition.CentsPerMorion;
}

/// <summary>
/// Author-approved fthora, accidental, and pending-chroa lookup tables for S09.3 extended interpretation.
/// </summary>
public static class ExtendedContextRules
{
    public static ImmutableArray<FthoraRule> ApprovedFthoras { get; } =
    [
        new(new SignId("fthora.diatonic_ni"), ApprovedScaleProfileIds.DiatonicByz72, 0, "Ni"),
        new(new SignId("fthora.diatonic_pa"), ApprovedScaleProfileIds.DiatonicByz72, 1, "Pa"),
        new(new SignId("fthora.diatonic_vu"), ApprovedScaleProfileIds.DiatonicByz72, 2, "Vu"),
        new(new SignId("fthora.diatonic_ga"), ApprovedScaleProfileIds.DiatonicByz72, 3, "Ga"),
        new(new SignId("fthora.diatonic_di"), ApprovedScaleProfileIds.DiatonicByz72, 4, "Di"),
        new(new SignId("fthora.diatonic_ke"), ApprovedScaleProfileIds.DiatonicByz72, 5, "Ke"),
        new(new SignId("fthora.diatonic_zo"), ApprovedScaleProfileIds.DiatonicByz72, 6, "Zo"),
        new(new SignId("fthora.chromatic_soft_ni"), ApprovedScaleProfileIds.SoftChromaticByz72, 0, "Ni"),
        new(new SignId("fthora.chromatic_soft_di"), ApprovedScaleProfileIds.SoftChromaticByz72, 4, "Di"),
        new(new SignId("fthora.chromatic_hard_pa"), ApprovedScaleProfileIds.HardChromaticByz72, 1, "Pa"),
        new(new SignId("fthora.chromatic_hard_di"), ApprovedScaleProfileIds.HardChromaticByz72, 4, "Di"),
        new(new SignId("fthora.enharmonic_ajemi"), ApprovedScaleProfileIds.EnharmonicByz72, 3, "Ga"),
    ];

    public static ImmutableHashSet<SignId> PendingChroaSignIds { get; } = ImmutableHashSet.Create(
        new SignId("fthora.zygos"),
        new SignId("fthora.kliton"),
        new SignId("fthora.spathi"));

    public static ImmutableArray<AccidentalRule> ApprovedAccidentals { get; } =
    [
        new(new SignId("accidental.diesis"), +2),
        new(new SignId("accidental.diesis_double"), +4),
        new(new SignId("accidental.diesis_triple"), +6),
        new(new SignId("accidental.yfesis"), -2),
        new(new SignId("accidental.yfesis_double"), -4),
        new(new SignId("accidental.yfesis_triple"), -6),
    ];

    private static readonly ImmutableDictionary<SignId, FthoraRule> FthorasBySignId =
        ApprovedFthoras.ToImmutableDictionary(static r => r.SignId);

    private static readonly ImmutableDictionary<SignId, AccidentalRule> AccidentalsBySignId =
        ApprovedAccidentals.ToImmutableDictionary(static r => r.SignId);

    public static bool TryGetFthoraRule(SignId signId, out FthoraRule? rule)
        => FthorasBySignId.TryGetValue(signId, out rule);

    public static bool TryGetAccidentalRule(SignId signId, out AccidentalRule? rule)
        => AccidentalsBySignId.TryGetValue(signId, out rule);

    public static bool IsPendingChroa(SignId signId)
        => PendingChroaSignIds.Contains(signId);

    /// <summary>
    /// Resolves a scale profile ID associated with a martyria mode component sign, if any.
    /// Standard note-martyria components in <c>catalog-v1.json</c> do not distinguish chromatic
    /// or enharmonic genera, so this returns <see langword="false"/> to avoid clobbering a
    /// section's authored <c>BaseScale</c>.
    /// </summary>
    public static bool TryGetMartyriaModeScaleProfileId(SignId? modeSignId, out string? scaleProfileId)
    {
        scaleProfileId = null;
        return false;
    }
}
