using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Author-approved neighbor-affecting temporal modifier kinds (<c>docs/music-semantics.md</c> §6.3).
/// </summary>
public enum TemporalModifierKind
{
    None = 0,
    Gorgon = 1,
    Digorgon = 2,
    Trigorgon = 3,
    GorgonDottedLeft = 4,
    DigorgonDotted = 5,
    Argon = 6,
}

/// <summary>
/// Strictly immutable definition of an approved additive prolongation sign
/// (<c>docs/music-semantics.md</c> §6.2).
/// </summary>
public sealed record ProlongationRule
{
    public ProlongationRule(SignId signId, int addedBeats)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(addedBeats, 1);

        SignId = signId;
        AddedBeats = addedBeats;
    }

    public SignId SignId { get; init; }

    public int AddedBeats { get; init; }
}

/// <summary>
/// Strictly immutable definition of an approved neighbor-affecting temporal modifier sign
/// (<c>docs/music-semantics.md</c> §6.3).
/// </summary>
public sealed record TemporalModifierRule(
    SignId SignId,
    TemporalModifierKind Kind);

/// <summary>
/// Strictly immutable definition of an approved extended compound interval neume mapping a
/// catalog sign to its exact ordered sequence of step deltas (<c>docs/music-semantics.md</c> §6.4).
/// </summary>
public sealed record CompoundIntervalRule
{
    public CompoundIntervalRule(SignId signId, ImmutableArray<int> stepSequence)
    {
        if (stepSequence.IsDefaultOrEmpty)
        {
            throw new ArgumentException("StepSequence must contain at least one step delta.", nameof(stepSequence));
        }

        SignId = signId;
        StepSequence = stepSequence;
    }

    public SignId SignId { get; init; }

    public ImmutableArray<int> StepSequence { get; init; }

    public bool Equals(CompoundIntervalRule? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return SignId == other.SignId
            && StepSequence.AsSpan().SequenceEqual(other.StepSequence.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SignId);
        hash.Add(StepSequence.Length);
        for (var i = 0; i < StepSequence.Length; i++)
        {
            hash.Add(StepSequence[i]);
        }

        return hash.ToHashCode();
    }
}

/// <summary>
/// Author-approved temporal, prolongation, compound-interval, and pending-sign lookup tables
/// for S09.4 extended interpretation (<c>docs/music-semantics.md</c> §6).
/// </summary>
public static class ExtendedTemporalRules
{
    public static SignId KoronaSignId { get; } = new("time.korona");

    public static ImmutableArray<ProlongationRule> ApprovedProlongations { get; } =
    [
        new(new SignId("time.klasma"), 1),
        new(new SignId("time.hapli"), 1),
        new(new SignId("time.dipli"), 2),
        new(new SignId("time.tripli"), 3),
    ];

    public static ImmutableArray<TemporalModifierRule> ApprovedTemporalModifiers { get; } =
    [
        new(new SignId("time.gorgon"), TemporalModifierKind.Gorgon),
        new(new SignId("time.digorgon"), TemporalModifierKind.Digorgon),
        new(new SignId("time.trigorgon"), TemporalModifierKind.Trigorgon),
        new(new SignId("time.gorgon_dotted_left"), TemporalModifierKind.GorgonDottedLeft),
        new(new SignId("time.digorgon_dotted"), TemporalModifierKind.DigorgonDotted),
        new(new SignId("time.argon"), TemporalModifierKind.Argon),
    ];

    public static ImmutableHashSet<SignId> PendingTemporalSignIds { get; } = ImmutableHashSet.Create(
        new SignId("time.diargon"),
        new SignId("tempo.agogi"));

    public static ImmutableArray<CompoundIntervalRule> ApprovedExtendedCompounds { get; } =
    [
        new(new SignId("neume.oligon_hypsili_left"), [5]),
        new(new SignId("neume.oligon_kentima_hypsili_right"), [6]),
        new(new SignId("neume.oligon_kentima_hypsili_left"), [7]),
        new(new SignId("neume.oligon_double_hypsili"), [8]),
        new(new SignId("neume.oligon_kentima_double_hypsili"), [9]),
        new(new SignId("neume.petaste_kentima_below"), [2]),
        new(new SignId("neume.petaste_kentima_above"), [3]),
        new(new SignId("neume.petaste_hypsili_right"), [4]),
        new(new SignId("neume.petaste_hypsili_left"), [5]),
        new(new SignId("neume.chamilis_apostrophos"), [-5]),
        new(new SignId("neume.chamilis_elafron"), [-6]),
        new(new SignId("neume.chamilis_elafron_apostrophos"), [-7]),
        new(new SignId("neume.double_chamilis"), [-8]),
        new(new SignId("neume.apostrophos_double"), [-1, -1]),
        new(new SignId("neume.oligon_kentemata_hypsili"), [4, 1]),
    ];

    public static ImmutableHashSet<SignId> PendingCompoundSignIds { get; } = ImmutableHashSet<SignId>.Empty;

    private static readonly ImmutableDictionary<SignId, ProlongationRule> ProlongationsBySignId =
        ApprovedProlongations.ToImmutableDictionary(static r => r.SignId);

    private static readonly ImmutableDictionary<SignId, TemporalModifierRule> TemporalModifiersBySignId =
        ApprovedTemporalModifiers.ToImmutableDictionary(static r => r.SignId);

    private static readonly ImmutableDictionary<SignId, CompoundIntervalRule> ExtendedCompoundsBySignId =
        ApprovedExtendedCompounds.ToImmutableDictionary(static r => r.SignId);

    public static bool TryGetProlongationRule(SignId signId, out ProlongationRule? rule)
        => ProlongationsBySignId.TryGetValue(signId, out rule);

    public static bool TryGetTemporalModifierRule(SignId signId, out TemporalModifierRule? rule)
        => TemporalModifiersBySignId.TryGetValue(signId, out rule);

    public static bool IsKorona(SignId signId)
        => signId == KoronaSignId;

    public static bool IsPendingTemporalSign(SignId signId)
        => PendingTemporalSignIds.Contains(signId);

    public static bool TryGetExtendedCompoundRule(SignId signId, out CompoundIntervalRule? rule)
        => ExtendedCompoundsBySignId.TryGetValue(signId, out rule);

    public static bool IsPendingCompoundSign(SignId signId)
        => PendingCompoundSignIds.Contains(signId);
}
