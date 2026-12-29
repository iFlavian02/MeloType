using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class MartyriaAndFthoraInterpreterTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static (BookDocument Document, MusicSectionId SectionId) CreateSingleSectionDoc(
        PitchDescriptor? initialPitch = null,
        IsonPolicy? isonPolicy = null,
        ScaleProfileRef? scaleProfile = null,
        double tempoBpm = 72.0,
        params InlineNode[] inlines)
    {
        var sectionId = new MusicSectionId("sec_s093_test");
        var section = new MusicSection(
            sectionId,
            "S09.3 Test Chant",
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicByz72,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var para = new FlowParagraph(
            new BlockId("blk_s093"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [.. inlines]);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s093_test"),
            new DocumentMetadata("S09.3 Martyria and Fthora Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        return (doc, sectionId);
    }

    private static SignComponent Comp(string id, string signId, AnchorRole anchor = AnchorRole.Above)
        => new(new ComponentId(id), new SignId(signId), SemanticRole.AttachedComponent, anchor);

    [Fact]
    public void Worked_example_FX_SEM_02_verification_match_emits_zero_diagnostics_and_zero_beats()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.oligon"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));
        var m1 = new MartyriaNode(
            new InlineId("m1"),
            secId,
            new SignId("martyria.ga_note"),
            new SignId("martyria.ga_sign"),
            PitchDescriptor.Ga,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2, m1, c3]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(3, melody.Length);
        Assert.Equal(new RationalBeat(0), melody[0].StartBeat);
        Assert.Equal(323.3416, melody[0].FrequencyHz, 4); // Vu
        Assert.Equal(new RationalBeat(1), melody[1].StartBeat);
        Assert.Equal(349.2282, melody[1].FrequencyHz, 4); // Ga
        Assert.Equal(new RationalBeat(2), melody[2].StartBeat);
        Assert.Equal(391.9954, melody[2].FrequencyHz, 4); // Di
        Assert.Equal(new RationalBeat(3), result.Value.TotalDurationBeats);
    }

    [Fact]
    public void Worked_example_FX_SEM_03_verification_and_cadence_mismatch_warn_without_resetting_pitch()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.oligon")); // Vu
        var m1 = new MartyriaNode(
            new InlineId("m1"),
            secId,
            new SignId("martyria.di_note"),
            new SignId("martyria.di_sign"),
            PitchDescriptor.Di,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon")); // Ga (NOT Ke)
        var mCadenceMatch = new MartyriaNode(
            new InlineId("m_cad_ok"),
            secId,
            new SignId("martyria.ga_note"),
            new SignId("martyria.ga_sign"),
            PitchDescriptor.Ga,
            MartyriaRole.Cadence,
            DocumentStyles.BuiltinMusicStyleId);
        var mCadenceOctaveMismatch = new MartyriaNode(
            new InlineId("m_cad_oct"),
            secId,
            new SignId("martyria.ga_note"),
            new SignId("martyria.ga_sign"),
            new PitchDescriptor("Ga", octaveOffset: 1),
            MartyriaRole.Cadence,
            DocumentStyles.BuiltinMusicStyleId);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.ison")); // Ga preserved

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, m1, c2, mCadenceMatch, mCadenceOctaveMismatch, c3]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);

        var mismatches = result.Value.Diagnostics
            .Where(static d => d.Code == DiagnosticCodes.PlaybackMartyriaMismatch)
            .ToArray();
        Assert.Equal(2, mismatches.Length);
        Assert.Contains(mismatches, d => d.SourceId == m1.Id.Value && d.Message.Contains("Di", StringComparison.Ordinal) && d.Message.Contains("Vu", StringComparison.Ordinal));
        Assert.Contains(mismatches, d => d.SourceId == mCadenceOctaveMismatch.Id.Value && d.Message.Contains("Ga (1)", StringComparison.Ordinal) && d.Message.Contains("Ga (0)", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Value.Diagnostics, d => d.SourceId == mCadenceMatch.Id.Value);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(3, melody.Length);
        Assert.Equal(323.3416, melody[0].FrequencyHz, 4); // Vu
        Assert.Equal(349.2282, melody[1].FrequencyHz, 4); // Ga
        Assert.Equal(349.2282, melody[2].FrequencyHz, 4); // Ga
    }

    [Fact]
    public void Worked_example_FX_SEM_04_SectionOpening_and_ScaleReset_behave_as_specified()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var m0 = new MartyriaNode(
            new InlineId("m0"),
            secId,
            new SignId("martyria.di_note"),
            new SignId("martyria.di_sign"),
            PitchDescriptor.Di,
            MartyriaRole.SectionOpening,
            DocumentStyles.BuiltinMusicStyleId);
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_hc_di", "fthora.chromatic_hard_di")]);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.apostrophos")); // Hard Ga 377.1874
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.oligon"));      // Hard Di 391.9954
        var m1 = new MartyriaNode(
            new InlineId("m1"),
            secId,
            new SignId("martyria.di_note"),
            new SignId("martyria.di_sign"),
            PitchDescriptor.Di,
            MartyriaRole.ScaleReset,
            DocumentStyles.BuiltinMusicStyleId);
        var c5 = new NeumeCluster(new InlineId("c5"), secId, new SignId("neume.apostrophos")); // Diat Ga 349.2282

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [m0, c1, c2, c3, c4, m1, c5]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(5, melody.Length);
        Assert.Equal(391.9954, melody[0].FrequencyHz, 4); // Diat Di (from m0)
        Assert.Equal(391.9954, melody[1].FrequencyHz, 4); // Hard Di
        Assert.Equal(377.1874, melody[2].FrequencyHz, 4); // Hard Ga
        Assert.Equal(391.9954, melody[3].FrequencyHz, 4); // Hard Di
        Assert.Equal(349.2282, melody[4].FrequencyHz, 4); // Diat Ga (after ScaleReset m1)

        // Active ison (Diat Vu) remains unbroken across fthora and ScaleReset
        var ison = Assert.Single(result.Value.Events, static e => e.Voice == PerformanceVoice.Ison);
        Assert.Equal(new RationalBeat(0), ison.StartBeat);
        Assert.Equal(new RationalBeat(5), ison.DurationBeats);
        Assert.Equal(323.3416, ison.FrequencyHz, 4);

        // InitialPitchOverride takes precedence over beat-0 SectionOpening without mismatch warning.
        // Because c2 carries fthora.chromatic_hard_di, the logical pitch is renamed to Di, then Ga -> Di,
        // so ScaleReset m1 (target Di) still matches with zero diagnostics.
        var overridden = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false, InitialPitchOverride: PitchDescriptor.Pa));
        Assert.True(overridden.IsSuccess);
        Assert.Empty(overridden.Value.Diagnostics);
        Assert.Equal(293.6648, overridden.Value.Events.First(static e => e.Voice == PerformanceVoice.Melody).FrequencyHz, 4);

        // Mid-section SectionOpening must NOT jump pitch; ScaleReset mismatch resets scale without jumping pitch;
        // ScaleReset paired with MusicContextNode(PitchReset) resets both.
        var mMidOpen = new MartyriaNode(
            new InlineId("m_mid_open"),
            secId,
            new SignId("martyria.ke_note"),
            new SignId("martyria.ke_sign"),
            PitchDescriptor.Ke,
            MartyriaRole.SectionOpening,
            DocumentStyles.BuiltinMusicStyleId);
        var mResetMismatch = new MartyriaNode(
            new InlineId("m_reset_bad"),
            secId,
            new SignId("martyria.ke_note"),
            new SignId("martyria.ke_sign"),
            PitchDescriptor.Ke,
            MartyriaRole.ScaleReset,
            DocumentStyles.BuiltinMusicStyleId);
        var ctxPitchReset = new MusicContextNode(
            new InlineId("ctx_pitch_reset"),
            secId,
            MusicContextChangeKind.PitchReset,
            pitch: PitchDescriptor.Ke);
        var c6 = new NeumeCluster(new InlineId("c6"), secId, new SignId("neume.ison"));
        var c7 = new NeumeCluster(new InlineId("c7"), secId, new SignId("neume.ison"));

        var (doc2, sec2) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c2, c3, mMidOpen, mResetMismatch, c6, ctxPitchReset, c7]);

        var res2 = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc2),
            sec2,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res2.IsSuccess);
        Assert.Contains(res2.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackMartyriaMismatch && d.SourceId == mMidOpen.Id.Value);
        Assert.Contains(res2.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackMartyriaMismatch && d.SourceId == mResetMismatch.Id.Value);

        var mel2 = res2.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(377.1874, mel2[1].FrequencyHz, 4); // Hard Ga
        Assert.Equal(349.2282, mel2[2].FrequencyHz, 4); // Diat Ga (scale reset, pitch preserved)
        Assert.Equal(440.0000, mel2[3].FrequencyHz, 4); // Diat Ke (explicit PitchReset)
    }

    [Fact]
    public void Worked_example_FX_SEM_05_same_degree_hard_chromatic_fthora_and_PlayFrom_equivalence()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_hc_di", "fthora.chromatic_hard_di")]);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.apostrophos"));
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.apostrophos"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2, c3, c4]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        double[] expected = [391.9954, 391.9954, 377.1874, 311.1270];
        Assert.Equal(4, result.Value.Events.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], result.Value.Events[i].FrequencyHz, 4);
        }

        var pf = result.Value.PlayFrom(c3.Id);
        Assert.True(pf.IsSuccess);
        Assert.Equal(2, pf.Value.Events.Length);
        Assert.Equal(377.1874, pf.Value.Events[0].FrequencyHz, 4);
        Assert.Equal(311.1270, pf.Value.Events[1].FrequencyHz, 4);

        var map = TimelineSampleMap.Create(pf.Value, 48000).Value;
        var pos0 = map.ResolveAtSample(0, PlaybackState.Playing);
        Assert.Equal(c3.Id, pos0.ActiveSourceNodeId);
        Assert.Equal(377.1874, pos0.ActiveMelodyFrequencyHz!.Value, 4);
    }

    [Fact]
    public void Worked_example_FX_SEM_06_cross_degree_parallagi_fthora_and_PlayFrom_equivalence()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_diat_pa", "fthora.diatonic_pa")]);
        var mVerifyPa = new MartyriaNode(
            new InlineId("m_pa"),
            secId,
            new SignId("martyria.pa_note"),
            new SignId("martyria.pa_sign"),
            PitchDescriptor.Pa,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon"));
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.oligon"));
        var c5 = new NeumeCluster(new InlineId("c5"), secId, new SignId("neume.elafron"));
        var c6 = new NeumeCluster(new InlineId("c6"), secId, new SignId("neume.apostrophos"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2, mVerifyPa, c3, c4, c5, c6]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        double[] expected = [391.9954, 391.9954, 431.6092, 466.1638, 391.9954, 349.2282];
        Assert.Equal(6, result.Value.Events.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], result.Value.Events[i].FrequencyHz, 4);
        }

        var pfC3 = result.Value.PlayFrom(c3.Id);
        Assert.True(pfC3.IsSuccess);
        Assert.Equal(431.6092, pfC3.Value.Events[0].FrequencyHz, 4);
        Assert.Equal(466.1638, pfC3.Value.Events[1].FrequencyHz, 4);
        Assert.Equal(391.9954, pfC3.Value.Events[2].FrequencyHz, 4);
        Assert.Equal(349.2282, pfC3.Value.Events[3].FrequencyHz, 4);

        var pfC4 = result.Value.PlayFrom(c4.Id);
        Assert.True(pfC4.IsSuccess);
        Assert.Equal(466.1638, pfC4.Value.Events[0].FrequencyHz, 4);
    }

    [Theory]
    [InlineData("accidental.diesis", 2)]
    [InlineData("accidental.diesis_double", 4)]
    [InlineData("accidental.diesis_triple", 6)]
    [InlineData("accidental.yfesis", -2)]
    [InlineData("accidental.yfesis_double", -4)]
    [InlineData("accidental.yfesis_triple", -6)]
    public void Worked_example_FX_SEM_07_single_cluster_accidentals_do_not_persist(
        string accidentalSignId,
        int moriaOffset)
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_acc", accidentalSignId)]);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.ison"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Ga,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var expectedGa = ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(3, 440.0);
        var expectedC1 = expectedGa * Math.Pow(2.0, moriaOffset / 72.0);
        Assert.Equal(expectedC1, result.Value.Events[0].FrequencyHz, 6);
        Assert.Equal(expectedGa, result.Value.Events[1].FrequencyHz, 6);
    }

    [Fact]
    public void Accidental_coexisting_with_fthora_does_not_corrupt_reanchored_reference()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            components:
            [
                Comp("cmp_fth", "fthora.diatonic_pa"),
                Comp("cmp_acc", "accidental.diesis"),
            ]);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.ison"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        // c1 gets diesis (+2 moria) on top of uncorrupted continuous Di
        var exactDi = ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(4, 440.0);
        var expectedC1 = exactDi * Math.Pow(2.0, 2.0 / 72.0);
        Assert.Equal(expectedC1, result.Value.Events[0].FrequencyHz, 6);
        // c2 reverts cleanly to the re-anchored Pa (exactDi)
        Assert.Equal(exactDi, result.Value.Events[1].FrequencyHz, 6);
    }

    [Fact]
    public void Worked_example_FX_SEM_08_ison_holds_physical_hz_across_fthora_and_recovers_on_PlayFrom()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_hc_di", "fthora.chromatic_hard_di")]);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.apostrophos"));
        var c4 = new NeumeCluster(
            new InlineId("c4"),
            secId,
            new SignId("neume.apostrophos"),
            isonChange: IsonChange.Set(PitchDescriptor.Vu, new SignId("ison.vu")));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            tempoBpm: 72.0,
            inlines: [c1, c2, c3, c4]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(4, melody.Length);
        Assert.Equal(391.9954, melody[0].FrequencyHz, 4);
        Assert.Equal(391.9954, melody[1].FrequencyHz, 4);
        Assert.Equal(377.1874, melody[2].FrequencyHz, 4);
        Assert.Equal(311.1270, melody[3].FrequencyHz, 4);

        var ison = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(2, ison.Length);
        Assert.Equal(new RationalBeat(0), ison[0].StartBeat);
        Assert.Equal(new RationalBeat(3), ison[0].DurationBeats);
        Assert.Equal(323.3416, ison[0].FrequencyHz, 4);
        Assert.Equal(new RationalBeat(3), ison[1].StartBeat);
        Assert.Equal(new RationalBeat(1), ison[1].DurationBeats);
        Assert.Equal(311.1270, ison[1].FrequencyHz, 4);

        var pf = result.Value.PlayFrom(c3.Id);
        Assert.True(pf.IsSuccess);
        var pfMelody = pf.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        var pfIson = pf.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(377.1874, pfMelody[0].FrequencyHz, 4);
        Assert.Equal(311.1270, pfMelody[1].FrequencyHz, 4);
        Assert.Equal(RationalBeat.Zero, pfIson[0].StartBeat);
        Assert.Equal(323.3416, pfIson[0].FrequencyHz, 4);
        Assert.Equal(RationalBeat.One, pfIson[1].StartBeat);
        Assert.Equal(311.1270, pfIson[1].FrequencyHz, 4);

        // TimelineSampleMap frame-0 parity
        var map = TimelineSampleMap.Create(pf.Value, 48000).Value;
        var pos0 = map.ResolveAtSample(0, PlaybackState.Playing);
        Assert.Equal(377.1874, pos0.ActiveMelodyFrequencyHz!.Value, 4);
        Assert.Equal(323.3416, pos0.ActiveIsonFrequencyHz!.Value, 4);

        // Synthesized PCM emits sustained ison immediately at frame 0 with melody muted
        var synth = new TwoVoicePcmSynthesizer();
        var streamResult = synth.CreatePcmStream(
            pf.Value,
            new SynthesisOptions(SampleRateHz: 48000, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 0.0, IsonVolume: 0.8, MasterGain: 1.0));
        Assert.True(streamResult.IsSuccess);
        using var stream = streamResult.Value;
        var buf = new float[2048];
        Assert.Equal(2048, stream.ReadFrames(buf));
        Assert.Contains(buf, static s => Math.Abs(s) > 1e-4f);

        // Same-cluster fthora + explicit IsonChange.Set computes ison in the newly active scale
        var cSame = new NeumeCluster(
            new InlineId("c_same"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_hc_same", "fthora.chromatic_hard_di")],
            isonChange: IsonChange.Set(PitchDescriptor.Vu, new SignId("ison.vu")));
        var (docSame, secSame) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [cSame]);
        var resSame = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(docSame),
            secSame,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(resSame.IsSuccess);
        var isonSame = Assert.Single(resSame.Value.Events, static e => e.Voice == PerformanceVoice.Ison);
        Assert.Equal(311.1270, isonSame.FrequencyHz, 4); // Hard Chromatic Vu

        // Ison held across transposing parallagi fthora, then reset in new re-anchored plane
        var cPar = new NeumeCluster(
            new InlineId("c_par"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_par", "fthora.diatonic_pa")]);
        var cResetIson = new NeumeCluster(
            new InlineId("c_reset_ison"),
            secId,
            new SignId("neume.ison"),
            isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")));
        var (docPar, secPar) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Ni, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [cPar, cResetIson]);
        var resPar = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(docPar),
            secPar,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(resPar.IsSuccess);
        var parIsons = resPar.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(2, parIsons.Length);
        Assert.Equal(261.6256, parIsons[0].FrequencyHz, 4); // Original Diat Ni held across parallagi
        Assert.Equal(391.9954, parIsons[1].FrequencyHz, 4); // Re-anchored Pa
    }

    [Fact]
    public void All_12_approved_fthoras_resolve_without_diagnostics_and_compound_cluster_applies_at_final_note()
    {
        Assert.Equal(12, ExtendedContextRules.ApprovedFthoras.Length);

        var secId = new MusicSectionId("sec_s093_test");
        foreach (var rule in ExtendedContextRules.ApprovedFthoras)
        {
            var c1 = new NeumeCluster(
                new InlineId("c1"),
                secId,
                new SignId("neume.ison"),
                components: [Comp("cmp_fth", rule.SignId.Value)]);
            var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));

            var (doc, sectionId) = CreateSingleSectionDoc(
                initialPitch: PitchDescriptor.Di,
                scaleProfile: ScaleProfileRef.DiatonicByz72,
                inlines: [c1, c2]);

            var result = new ExtendedScoreInterpreter(Catalog).Compile(
                DocumentSnapshot.CreateInitial(doc),
                sectionId,
                new ScoreInterpretationOptions(UseMinimalProfile: false));

            Assert.True(result.IsSuccess, $"Fthora '{rule.SignId.Value}' failed to compile.");
            Assert.Empty(result.Value.Diagnostics);
            Assert.Equal(391.9954, result.Value.Events[0].FrequencyHz, 4);

            // Confirm c2 steps +1 inside the target scale relative to rule.TargetStepIndex
            Assert.True(ScaleProfileRegistry.Default.TryGetById(rule.TargetScaleProfileId, out var targetScale));
            Assert.NotNull(targetScale);
            var exactDi = ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(4, 440.0);
            var reanchoredA4 = targetScale.ComputeReanchoredReferenceA4Hz(rule.TargetStepIndex, exactDi);
            var expectedC2 = targetScale.GetFrequencyHz(rule.TargetStepIndex + 1, reanchoredA4);
            Assert.Equal(expectedC2, result.Value.Events[1].FrequencyHz, 6);
        }

        // Compound multi-note cluster applies fthora at the final reached note
        var cComp = new NeumeCluster(
            new InlineId("c_comp"),
            secId,
            new SignId("neume.oligon_kentemata_below"), // +1, +1 from Pa -> Vu, Ga
            components: [Comp("cmp_hc", "fthora.chromatic_hard_di")]);
        var cNext = new NeumeCluster(new InlineId("c_next"), secId, new SignId("neume.apostrophos")); // Hard Ga

        var (docComp, secComp) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [cComp, cNext]);
        var resComp = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(docComp),
            secComp,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(resComp.IsSuccess);
        Assert.Empty(resComp.Value.Diagnostics);
        Assert.Equal(3, resComp.Value.Events.Length);
        Assert.Equal(323.3416, resComp.Value.Events[0].FrequencyHz, 4); // Diat Vu
        Assert.Equal(349.2282, resComp.Value.Events[1].FrequencyHz, 4); // Continuous Ga renamed to Hard Di
        var hardReanchor = ScaleProfileRegistry.HardChromaticByz72.ComputeReanchoredReferenceA4Hz(4, 349.2282);
        var expectedHardGa = ScaleProfileRegistry.HardChromaticByz72.GetFrequencyHz(3, hardReanchor);
        Assert.Equal(expectedHardGa, resComp.Value.Events[2].FrequencyHz, 4);
    }

    [Theory]
    [InlineData("fthora.zygos")]
    [InlineData("fthora.kliton")]
    [InlineData("fthora.spathi")]
    public void Pending_chroai_emit_unsupported_sign_and_leave_state_unaffected(string chroaSignId)
    {
        var secId = new MusicSectionId("sec_s093_test");
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            components: [Comp("cmp_chroa", chroaSignId)]);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, c2]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign && d.SourceId == c1.Id.Value);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(391.9954, melody[0].FrequencyHz, 4); // Diat Di
        Assert.Equal(440.0000, melody[1].FrequencyHz, 4); // Diat Ke

        var ison = Assert.Single(result.Value.Events, static e => e.Voice == PerformanceVoice.Ison);
        Assert.Equal(323.3416, ison.FrequencyHz, 4);
    }

    [Fact]
    public void Minimal_profile_mode_matches_MinimalScoreInterpreter_on_martyria_fthora_and_accidental_document()
    {
        var secId = new MusicSectionId("sec_s093_test");
        var m1 = new MartyriaNode(
            new InlineId("m1"),
            secId,
            new SignId("martyria.di_note"),
            new SignId("martyria.di_sign"),
            PitchDescriptor.Di,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            components:
            [
                Comp("cmp_fth", "fthora.chromatic_hard_di"),
                Comp("cmp_acc", "accidental.diesis"),
            ]);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            scaleProfile: ScaleProfileRef.DiatonicDefault,
            inlines: [m1, c1, c2]);
        var snapshot = DocumentSnapshot.CreateInitial(doc);

        var minimal = new MinimalScoreInterpreter(Catalog).Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: true));
        var extendedMinimal = new ExtendedScoreInterpreter(Catalog).Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: true));

        Assert.True(minimal.IsSuccess);
        Assert.True(extendedMinimal.IsSuccess);
        Assert.Equal(minimal.Value, extendedMinimal.Value);
    }
}
