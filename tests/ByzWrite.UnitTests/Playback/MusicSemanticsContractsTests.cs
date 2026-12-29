using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class MusicSemanticsContractsTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void Approved_scale_profile_ids_align_with_existing_defaults_and_are_unique()
    {
        Assert.Equal(MinimalPlaybackProfile.ProfileId, ApprovedScaleProfileIds.MinimalDiatonic12Tet);
        Assert.Equal(ApprovedScaleProfileIds.DiatonicDefault, ScaleProfileRef.DiatonicDefault.ProfileId);

        string[] allIds =
        [
            ApprovedScaleProfileIds.MinimalDiatonic12Tet,
            ApprovedScaleProfileIds.DiatonicDefault,
            ApprovedScaleProfileIds.DiatonicByz72,
            ApprovedScaleProfileIds.SoftChromaticByz72,
            ApprovedScaleProfileIds.HardChromaticByz72,
            ApprovedScaleProfileIds.EnharmonicByz72,
        ];

        Assert.All(allIds, static id => Assert.False(string.IsNullOrWhiteSpace(id)));
        Assert.Equal(allIds.Length, allIds.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Default_policies_and_korona_bounds_match_author_approvals()
    {
        Assert.Equal(0, (int)IsonScaleChangeBehavior.HoldPhysicalFrequency);
        Assert.Equal(0, (int)QualityPlaybackPolicy.OrnamentalNoOp);
        Assert.Equal(1, KoronaSemantics.MinimumAddedBeats);
        Assert.True(KoronaSemantics.DefaultAddedBeats >= KoronaSemantics.MinimumAddedBeats);
    }

    [Fact]
    public void Approved_1881_72_moria_scales_sum_to_72_and_share_di_reference_plane()
    {
        (string ProfileId, int[] Intervals, int A4AnchorMoria)[] scales =
        [
            (ApprovedScaleProfileIds.DiatonicByz72, [12, 10, 8, 12, 12, 10, 8], 54),
            (ApprovedScaleProfileIds.SoftChromaticByz72, [8, 14, 8, 12, 8, 14, 8], 54),
            (ApprovedScaleProfileIds.HardChromaticByz72, [4, 6, 20, 4, 12, 6, 20], 46),
            (ApprovedScaleProfileIds.EnharmonicByz72, [12, 12, 6, 12, 12, 6, 12], 54),
        ];

        foreach (var (profileId, intervals, a4AnchorMoria) in scales)
        {
            Assert.Equal(7, intervals.Length);
            Assert.Equal(72, intervals.Sum());

            var diMoria = intervals[0] + intervals[1] + intervals[2] + intervals[3];
            Assert.True(
                diMoria - a4AnchorMoria == -12,
                $"Scale '{profileId}' must place Di at -12 moria relative to A4 anchor.");
        }
    }

    [Theory]
    [InlineData("fthora.diatonic_ni", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_pa", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_vu", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_ga", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_di", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_ke", SignCategory.Fthora)]
    [InlineData("fthora.diatonic_zo", SignCategory.Fthora)]
    [InlineData("fthora.chromatic_soft_ni", SignCategory.Fthora)]
    [InlineData("fthora.chromatic_soft_di", SignCategory.Fthora)]
    [InlineData("fthora.chromatic_hard_pa", SignCategory.Fthora)]
    [InlineData("fthora.chromatic_hard_di", SignCategory.Fthora)]
    [InlineData("fthora.enharmonic_ajemi", SignCategory.Fthora)]
    [InlineData("fthora.zygos", SignCategory.Fthora)]
    [InlineData("fthora.kliton", SignCategory.Fthora)]
    [InlineData("fthora.spathi", SignCategory.Fthora)]
    [InlineData("accidental.diesis", SignCategory.Accidental)]
    [InlineData("accidental.diesis_double", SignCategory.Accidental)]
    [InlineData("accidental.diesis_triple", SignCategory.Accidental)]
    [InlineData("accidental.yfesis", SignCategory.Accidental)]
    [InlineData("accidental.yfesis_double", SignCategory.Accidental)]
    [InlineData("accidental.yfesis_triple", SignCategory.Accidental)]
    [InlineData("quality.vareia", SignCategory.QualitySign)]
    [InlineData("quality.psifiston", SignCategory.QualitySign)]
    [InlineData("quality.omalon", SignCategory.QualitySign)]
    [InlineData("quality.antikenoma", SignCategory.QualitySign)]
    [InlineData("quality.heteron", SignCategory.QualitySign)]
    [InlineData("quality.endofonon", SignCategory.QualitySign)]
    [InlineData("quality.yfen_upper", SignCategory.QualitySign)]
    [InlineData("quality.yfen_lower", SignCategory.QualitySign)]
    [InlineData("quality.tromikon", SignCategory.QualitySign)]
    [InlineData("quality.strepton", SignCategory.QualitySign)]
    [InlineData("time.klasma", SignCategory.TimeSign)]
    [InlineData("time.hapli", SignCategory.TimeSign)]
    [InlineData("time.dipli", SignCategory.TimeSign)]
    [InlineData("time.tripli", SignCategory.TimeSign)]
    [InlineData("time.gorgon", SignCategory.TimeSign)]
    [InlineData("time.digorgon", SignCategory.TimeSign)]
    [InlineData("time.trigorgon", SignCategory.TimeSign)]
    [InlineData("time.gorgon_dotted_left", SignCategory.TimeSign)]
    [InlineData("time.digorgon_dotted", SignCategory.TimeSign)]
    [InlineData("time.argon", SignCategory.TimeSign)]
    [InlineData("time.korona", SignCategory.TimeSign)]
    [InlineData("time.diargon", SignCategory.TimeSign)]
    [InlineData("neume.hyporrhoe", SignCategory.IntervalBase)]
    [InlineData("neume.oligon_kentemata_hypsili", SignCategory.IntervalCompound)]
    [InlineData("tempo.agogi", SignCategory.TempoSign)]
    public void Documented_sign_ids_exist_in_production_catalog_with_expected_category(
        string signIdValue,
        SignCategory expectedCategory)
    {
        var signId = new SignId(signIdValue);
        Assert.True(Catalog.TryGetSign(signId, out var entry), $"Missing catalog sign '{signIdValue}'.");
        Assert.NotNull(entry);
        Assert.Equal(expectedCategory, entry.Category);
    }
}
