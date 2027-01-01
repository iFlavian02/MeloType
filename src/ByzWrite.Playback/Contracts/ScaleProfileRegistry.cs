using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Strictly immutable registry of canonical and custom <see cref="ScaleDefinition"/> profiles.
/// Built-in profiles follow the author-approved 1881 Patriarchal Committee 72-moria specification
/// (<c>docs/music-semantics.md</c> §2.2) plus the preserved S08.1 12-TET minimal profile.
/// </summary>
public sealed class ScaleProfileRegistry
{
    private readonly ImmutableDictionary<string, ScaleDefinition> _byId;

    private ScaleProfileRegistry(
        ImmutableArray<ScaleDefinition> scales,
        ImmutableDictionary<string, ScaleDefinition> byId)
    {
        Scales = scales;
        _byId = byId;
    }

    public static ScaleDefinition MinimalDiatonic12Tet { get; } = ScaleDefinition.From12TetSemitones(
        ApprovedScaleProfileIds.MinimalDiatonic12Tet,
        "Simplified Diatonic Minimal Profile (12-TET)",
        [0, 2, 4, 5, 7, 9, 11],
        referenceAnchorSemitones: 9,
        baseNote: "Pa");

    public static ScaleDefinition DiatonicByz72 { get; } = ScaleDefinition.FromPatriarchal72Moria(
        ApprovedScaleProfileIds.DiatonicByz72,
        "Diatonic (1881 72-moria)",
        [12, 10, 8, 12, 12, 10, 8],
        referenceAnchorMoria: 54,
        baseNote: "Pa");

    // Anchor at 54 moria (NOT Ke=50) so Di sits at -12 moria = 391.9954 Hz on the shared reference plane.
    // Base note Ni: core octave Ni..Ni' uses [8, 14, 8, 12, 8, 14, 8]; outside reverts to diatonic.
    public static ScaleDefinition SoftChromaticByz72 { get; } = ScaleDefinition.FromPatriarchal72Moria(
        ApprovedScaleProfileIds.SoftChromaticByz72,
        "Soft Chromatic (1881 72-moria)",
        [8, 14, 8, 12, 8, 14, 8],
        referenceAnchorMoria: 54,
        baseNote: "Ni",
        useDiatonicOutsideBaseOctave: true);

    // Base note Pa: core octave Pa..Pa' uses [6, 20, 4, 12, 6, 20, 4]; outside (below Pa / above Pa') reverts to diatonic.
    public static ScaleDefinition HardChromaticByz72 { get; } = ScaleDefinition.FromPatriarchal72Moria(
        ApprovedScaleProfileIds.HardChromaticByz72,
        "Hard Chromatic (1881 72-moria)",
        [4, 6, 20, 4, 12, 6, 20],
        referenceAnchorMoria: 46,
        baseNote: "Pa",
        useDiatonicOutsideBaseOctave: true);

    public static ScaleDefinition EnharmonicByz72 { get; } = ScaleDefinition.FromPatriarchal72Moria(
        ApprovedScaleProfileIds.EnharmonicByz72,
        "Enharmonic (1881 72-moria)",
        [12, 12, 6, 12, 12, 6, 12],
        referenceAnchorMoria: 54,
        baseNote: "Ga");

    public static ScaleProfileRegistry Default { get; } = Create(
    [
        MinimalDiatonic12Tet,
        DiatonicByz72,
        SoftChromaticByz72,
        HardChromaticByz72,
        EnharmonicByz72,
    ]);

    public ImmutableArray<ScaleDefinition> Scales { get; }

    public ScaleProfileRegistry WithScale(ScaleDefinition scale)
    {
        ArgumentNullException.ThrowIfNull(scale);

        var list = Scales.ToBuilder();
        var replaced = false;

        for (var i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].ProfileId, scale.ProfileId, StringComparison.OrdinalIgnoreCase))
            {
                list[i] = scale;
                replaced = true;
                break;
            }
        }

        if (!replaced)
        {
            list.Add(scale);
        }

        return new ScaleProfileRegistry(
            list.ToImmutable(),
            _byId.SetItem(scale.ProfileId, scale));
    }

    public ScaleProfileRegistry WithScales(IEnumerable<ScaleDefinition> scales)
    {
        ArgumentNullException.ThrowIfNull(scales);

        var current = this;
        foreach (var scale in scales)
        {
            current = current.WithScale(scale);
        }

        return current;
    }

    public bool TryGetById(string? profileId, out ScaleDefinition? scale)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            scale = null;
            return false;
        }

        return _byId.TryGetValue(profileId.Trim(), out scale);
    }

    public static ScaleDefinition GetFallbackScale(bool useMinimalProfile)
        => useMinimalProfile ? MinimalDiatonic12Tet : DiatonicByz72;

    public bool TryResolve(ScaleProfileRef scaleProfile, bool useMinimalProfile, out ScaleDefinition? scale)
    {
        ArgumentNullException.ThrowIfNull(scaleProfile);
        return TryResolve(scaleProfile.ProfileId, useMinimalProfile, out scale);
    }

    public bool TryResolve(string? profileId, bool useMinimalProfile, out ScaleDefinition? scale)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            scale = null;
            return false;
        }

        var normalized = profileId.Trim();

        if (string.Equals(normalized, ApprovedScaleProfileIds.DiatonicDefault, StringComparison.OrdinalIgnoreCase))
        {
            scale = useMinimalProfile ? MinimalDiatonic12Tet : DiatonicByz72;
            return true;
        }

        if (useMinimalProfile)
        {
            if (string.Equals(normalized, ApprovedScaleProfileIds.MinimalDiatonic12Tet, StringComparison.OrdinalIgnoreCase))
            {
                scale = MinimalDiatonic12Tet;
                return true;
            }

            scale = null;
            return false;
        }

        return _byId.TryGetValue(normalized, out scale);
    }

    private static ScaleProfileRegistry Create(IReadOnlyList<ScaleDefinition> scales)
    {
        var listBuilder = ImmutableArray.CreateBuilder<ScaleDefinition>(scales.Count);
        var mapBuilder = ImmutableDictionary.CreateBuilder<string, ScaleDefinition>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < scales.Count; i++)
        {
            var scale = scales[i];
            listBuilder.Add(scale);
            mapBuilder[scale.ProfileId] = scale;
        }

        return new ScaleProfileRegistry(
            listBuilder.MoveToImmutable(),
            mapBuilder.ToImmutable());
    }
}
