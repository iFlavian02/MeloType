namespace ByzWrite.Core.Documents;

public sealed record PitchDescriptor
{
    public PitchDescriptor(
        string stepName,
        int octaveOffset = 0,
        double? referenceHz = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stepName);

        StepName = stepName.Trim();
        OctaveOffset = octaveOffset;
        ReferenceHz = referenceHz;
    }

    public string StepName { get; init; }

    public int OctaveOffset { get; init; }

    public double? ReferenceHz { get; init; }

    public static PitchDescriptor Ni { get; } = new("Ni");

    public static PitchDescriptor Pa { get; } = new("Pa");

    public static PitchDescriptor Vu { get; } = new("Vu");

    public static PitchDescriptor Ga { get; } = new("Ga");

    public static PitchDescriptor Di { get; } = new("Di");

    public static PitchDescriptor Ke { get; } = new("Ke");

    public static PitchDescriptor Zo { get; } = new("Zo");
}

public sealed record ScaleProfileRef
{
    public ScaleProfileRef(string profileId, string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);

        ProfileId = profileId.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
    }

    public string ProfileId { get; init; }

    public string? DisplayName { get; init; }

    public static ScaleProfileRef DiatonicDefault { get; } = new("scale.diatonic.default", "Diatonic");

    public static ScaleProfileRef MinimalDiatonic12Tet { get; } = new("profile.minimal.diatonic.v1", "Diatonic (12-TET Minimal)");

    public static ScaleProfileRef DiatonicByz72 { get; } = new("scale.diatonic.byz72", "Diatonic (72-moria)");

    public static ScaleProfileRef SoftChromaticByz72 { get; } = new("scale.chromatic.soft.byz72", "Soft Chromatic (72-moria)");

    public static ScaleProfileRef HardChromaticByz72 { get; } = new("scale.chromatic.hard.byz72", "Hard Chromatic (72-moria)");

    public static ScaleProfileRef EnharmonicByz72 { get; } = new("scale.enharmonic.byz72", "Enharmonic (72-moria)");
}

public sealed record IsonPolicy
{
    public IsonPolicy(
        bool isEnabled = true,
        PitchDescriptor? initialIsonPitch = null,
        bool allowImplicitStart = false)
    {
        IsEnabled = isEnabled;
        InitialIsonPitch = initialIsonPitch;
        AllowImplicitStart = allowImplicitStart;
    }

    public bool IsEnabled { get; init; }

    public PitchDescriptor? InitialIsonPitch { get; init; }

    public bool AllowImplicitStart { get; init; }

    public static IsonPolicy Default { get; } = new(true, PitchDescriptor.Ni, false);
}

public sealed record MusicSection
{
    public MusicSection(
        MusicSectionId id,
        string name,
        PitchDescriptor initialPitch,
        ScaleProfileRef scaleProfile,
        double tempoBpm = 72.0,
        IsonPolicy? isonPolicy = null,
        StyleId? defaultMusicStyleId = null,
        FontProfileId? defaultFontProfileId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(initialPitch);
        ArgumentNullException.ThrowIfNull(scaleProfile);

        Id = id;
        Name = name.Trim();
        InitialPitch = initialPitch;
        ScaleProfile = scaleProfile;
        TempoBpm = tempoBpm;
        IsonPolicy = isonPolicy ?? IsonPolicy.Default;
        DefaultMusicStyleId = defaultMusicStyleId;
        DefaultFontProfileId = defaultFontProfileId;
    }

    public MusicSectionId Id { get; init; }

    public string Name { get; init; }

    public PitchDescriptor InitialPitch { get; init; }

    public ScaleProfileRef ScaleProfile { get; init; }

    public double TempoBpm { get; init; }

    public IsonPolicy IsonPolicy { get; init; }

    public StyleId? DefaultMusicStyleId { get; init; }

    public FontProfileId? DefaultFontProfileId { get; init; }

    public static MusicSection CreateDefault(
        MusicSectionId? id = null,
        string name = "Chant 1",
        FontProfileId? defaultFontProfileId = null)
        => new(
            id ?? MusicSectionId.New(),
            name,
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            72.0,
            IsonPolicy.Default,
            DocumentStyles.BuiltinMusicStyleId,
            defaultFontProfileId ?? FontProfileId.DefaultEzPsaltica);
}
