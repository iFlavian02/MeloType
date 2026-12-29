namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Tuning systems referenced by ByzWrite playback profiles.
/// </summary>
public enum ScaleTuningSystem
{
    EqualTemperament12 = 0,
    Patriarchal72Moria = 1,
    CustomCents = 2,
}

/// <summary>
/// Behavior of an active sustained ison voice when a fthora, scale change, or scale reset occurs.
/// Author-approved default for S09.1 is <see cref="HoldPhysicalFrequency"/>.
/// </summary>
public enum IsonScaleChangeBehavior
{
    HoldPhysicalFrequency = 0,
    RetuneToScaleDegree = 1,
}

/// <summary>
/// Playback handling policy for Byzantine quality signs.
/// Author-approved default for S09.1 is <see cref="OrnamentalNoOp"/>.
/// </summary>
public enum QualityPlaybackPolicy
{
    OrnamentalNoOp = 0,
    ReportUnsupported = 1,
}

/// <summary>
/// Governance status of a musical interpretation rule in <c>docs/music-semantics.md</c>.
/// </summary>
public enum RuleApprovalStatus
{
    Approved = 0,
    PendingAuthorEvidence = 1,
    Deferred = 2,
}

/// <summary>
/// Canonical scale profile identifiers approved in S09.1.
/// </summary>
public static class ApprovedScaleProfileIds
{
    public const string MinimalDiatonic12Tet = "profile.minimal.diatonic.v1";
    public const string DiatonicDefault = "scale.diatonic.default";
    public const string DiatonicByz72 = "scale.diatonic.byz72";
    public const string SoftChromaticByz72 = "scale.chromatic.soft.byz72";
    public const string HardChromaticByz72 = "scale.chromatic.hard.byz72";
    public const string EnharmonicByz72 = "scale.enharmonic.byz72";
}

/// <summary>
/// Author-approved beat prolongation bounds for <c>time.korona</c>.
/// </summary>
public static class KoronaSemantics
{
    public const int MinimumAddedBeats = 1;
    public const int DefaultAddedBeats = 1;
}
