using System.Collections.Immutable;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Audio;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class ScaleProfileInterpreterTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static (BookDocument Document, MusicSectionId SectionId) CreateSingleSectionDoc(
        PitchDescriptor? initialPitch = null,
        IsonPolicy? isonPolicy = null,
        ScaleProfileRef? scaleProfile = null,
        double tempoBpm = 72.0,
        params InlineNode[] inlines)
    {
        var sectionId = new MusicSectionId("sec_s092_test");
        var section = new MusicSection(
            sectionId,
            "S09.2 Test Chant",
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicDefault,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var para = new FlowParagraph(
            new BlockId("blk_s092"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [.. inlines]);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s092_test"),
            new DocumentMetadata("S09.2 Scale Profile Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        return (doc, sectionId);
    }

    [Fact]
    public void ScaleProfileRef_presets_align_with_approved_scale_profile_ids()
    {
        Assert.Equal(ApprovedScaleProfileIds.DiatonicDefault, ScaleProfileRef.DiatonicDefault.ProfileId);
        Assert.Equal(ApprovedScaleProfileIds.MinimalDiatonic12Tet, ScaleProfileRef.MinimalDiatonic12Tet.ProfileId);
        Assert.Equal(ApprovedScaleProfileIds.DiatonicByz72, ScaleProfileRef.DiatonicByz72.ProfileId);
        Assert.Equal(ApprovedScaleProfileIds.SoftChromaticByz72, ScaleProfileRef.SoftChromaticByz72.ProfileId);
        Assert.Equal(ApprovedScaleProfileIds.HardChromaticByz72, ScaleProfileRef.HardChromaticByz72.ProfileId);
        Assert.Equal(ApprovedScaleProfileIds.EnharmonicByz72, ScaleProfileRef.EnharmonicByz72.ProfileId);
    }

    [Theory]
    [InlineData("Ni", 261.6256)]
    [InlineData("Pa", 293.6648)]
    [InlineData("Vu", 329.6276)]
    [InlineData("Ga", 349.2282)]
    [InlineData("Di", 391.9954)]
    [InlineData("Ke", 440.0000)]
    [InlineData("Zo", 493.8833)]
    public void MinimalDiatonic12Tet_matches_approved_hz_table(string step, double expectedHz)
    {
        Assert.True(ScaleProfileRegistry.MinimalDiatonic12Tet.TryGetFrequencyHz(new PitchDescriptor(step), 440.0, out var hz));
        Assert.Equal(expectedHz, hz, 4);
    }

    [Theory]
    [InlineData("Ni", 261.6256)]
    [InlineData("Pa", 293.6648)]
    [InlineData("Vu", 323.3416)]
    [InlineData("Ga", 349.2282)]
    [InlineData("Di", 391.9954)]
    [InlineData("Ke", 440.0000)]
    [InlineData("Zo", 484.4650)]
    public void DiatonicByz72_matches_approved_hz_table(string step, double expectedHz)
    {
        Assert.True(ScaleProfileRegistry.DiatonicByz72.TryGetFrequencyHz(new PitchDescriptor(step), 440.0, out var hz));
        Assert.Equal(expectedHz, hz, 4);
    }

    [Theory]
    [InlineData("Ni", 261.6256)]
    [InlineData("Pa", 282.5712)]
    [InlineData("Vu", 323.3416)]
    [InlineData("Ga", 349.2282)]
    [InlineData("Di", 391.9954)]
    [InlineData("Ke", 423.3785)]
    [InlineData("Zo", 484.4650)]
    public void SoftChromaticByz72_matches_approved_hz_table_with_shared_Di_anchor(string step, double expectedHz)
    {
        Assert.True(ScaleProfileRegistry.SoftChromaticByz72.TryGetFrequencyHz(new PitchDescriptor(step), 440.0, out var hz));
        Assert.Equal(expectedHz, hz, 4);
    }

    [Theory]
    [InlineData("Ni", 261.6256)]
    [InlineData("Pa", 293.6648)]
    [InlineData("Vu", 311.1270)]
    [InlineData("Ga", 377.1874)]
    [InlineData("Di", 391.9954)]
    [InlineData("Ke", 440.0000)]
    [InlineData("Zo", 466.1638)]
    public void HardChromaticByz72_matches_approved_hz_table(string step, double expectedHz)
    {
        Assert.True(ScaleProfileRegistry.HardChromaticByz72.TryGetFrequencyHz(new PitchDescriptor(step), 440.0, out var hz));
        Assert.Equal(expectedHz, hz, 4);
    }

    [Fact]
    public void Chromatic_scales_use_diatonic_intervals_outside_base_note_octave()
    {
        // Hard Chromatic (base Pa, step 1): Zo_low(-1) --8--> Ni(0) --12--> Pa(1) --6--> Vu(2) --20--> Ga(3) --4--> Di(4) --12--> Ke(5) --6--> Zo(6) --20--> Ni'(7) --4--> Pa'(8) --10--> Vu'(9) --8--> Ga'(10)
        var hard = ScaleProfileRegistry.HardChromaticByz72;
        Assert.Equal("Pa", hard.BaseNote);
        Assert.True(hard.UseDiatonicOutsideBaseOctave);
        int[] expectedHardIntervals = [8, 12, 6, 20, 4, 12, 6, 20, 4, 10, 8];
        for (var i = 0; i < expectedHardIntervals.Length; i++)
        {
            var step = -1 + i;
            var diffMoria = (hard.GetCentsFromReferenceAnchor(step + 1) - hard.GetCentsFromReferenceAnchor(step)) / ScaleDefinition.CentsPerMorion;
            Assert.Equal(expectedHardIntervals[i], diffMoria, 6);
        }

        // Soft Chromatic (base Ni, step 0): Ke_low(-2) --10--> Zo_low(-1) --8--> Ni(0) --8--> Pa(1) --14--> Vu(2) --8--> Ga(3) --12--> Di(4) --8--> Ke(5) --14--> Zo(6) --8--> Ni'(7) --12--> Pa'(8) --10--> Vu'(9)
        var soft = ScaleProfileRegistry.SoftChromaticByz72;
        Assert.Equal("Ni", soft.BaseNote);
        Assert.True(soft.UseDiatonicOutsideBaseOctave);
        int[] expectedSoftIntervals = [10, 8, 8, 14, 8, 12, 8, 14, 8, 12, 10];
        for (var i = 0; i < expectedSoftIntervals.Length; i++)
        {
            var step = -2 + i;
            var diffMoria = (soft.GetCentsFromReferenceAnchor(step + 1) - soft.GetCentsFromReferenceAnchor(step)) / ScaleDefinition.CentsPerMorion;
            Assert.Equal(expectedSoftIntervals[i], diffMoria, 6);
        }
    }

    [Theory]
    [InlineData("Ni", 261.6256)]
    [InlineData("Pa", 293.6648)]
    [InlineData("Vu", 329.6276)]
    [InlineData("Ga", 349.2282)]
    [InlineData("Di", 391.9954)]
    [InlineData("Ke", 440.0000)]
    [InlineData("Zo", 466.1638)]
    public void EnharmonicByz72_matches_approved_hz_table(string step, double expectedHz)
    {
        Assert.True(ScaleProfileRegistry.EnharmonicByz72.TryGetFrequencyHz(new PitchDescriptor(step), 440.0, out var hz));
        Assert.Equal(expectedHz, hz, 4);
    }

    [Fact]
    public void All_four_72_moria_scales_share_Di_reference_plane_and_cross_registers_with_exact_octaves()
    {
        ScaleDefinition[] byz72Scales =
        [
            ScaleProfileRegistry.DiatonicByz72,
            ScaleProfileRegistry.SoftChromaticByz72,
            ScaleProfileRegistry.HardChromaticByz72,
            ScaleProfileRegistry.EnharmonicByz72,
        ];

        const double expectedDi = 391.9954;
        foreach (var scale in byz72Scales)
        {
            Assert.Equal(ScaleTuningSystem.Patriarchal72Moria, scale.TuningSystem);
            Assert.Equal(expectedDi, scale.GetFrequencyHz(4, 440.0), 4);
            Assert.Equal(-200.0, scale.GetCentsFromReferenceAnchor(4), 6);

            // Crossing above Zo (step 6) -> Ni (+1, step 7)
            Assert.Equal(new PitchDescriptor("Ni", 1), ScaleDefinition.FromAbsoluteStep(7));
            if (!scale.UseDiatonicOutsideBaseOctave)
            {
                Assert.Equal(scale.GetFrequencyHz(0, 440.0) * 2.0, scale.GetFrequencyHz(7, 440.0), 8);

                // Crossing below Ni (step 0) -> Zo (-1, step -1)
                Assert.Equal(new PitchDescriptor("Zo", -1), ScaleDefinition.FromAbsoluteStep(-1));
                Assert.Equal(scale.GetFrequencyHz(6, 440.0) * 0.5, scale.GetFrequencyHz(-1, 440.0), 8);

                // Multi-octave crossings (+2 / -2)
                Assert.Equal(scale.GetFrequencyHz(1, 440.0) * 4.0, scale.GetFrequencyHz(15, 440.0), 8);
                Assert.Equal(scale.GetFrequencyHz(1, 440.0) * 0.25, scale.GetFrequencyHz(-13, 440.0), 8);
            }
            else
            {
                // Base note and its upper octave preserve exact 2:1 ratio
                Assert.Equal(
                    scale.GetFrequencyHz(scale.BaseStepIndex, 440.0) * 2.0,
                    scale.GetFrequencyHz(scale.BaseStepIndex + ScaleDefinition.StepsPerOctave, 440.0),
                    8);
            }

            // Round-trip TryToAbsoluteStep <-> FromAbsoluteStep
            for (var abs = -21; abs <= 21; abs++)
            {
                var pitch = ScaleDefinition.FromAbsoluteStep(abs);
                Assert.True(ScaleDefinition.TryToAbsoluteStep(pitch, out var roundTripped));
                Assert.Equal(abs, roundTripped);
            }
        }
    }

    [Fact]
    public void Worked_example_FX_SEM_01_matches_both_byz72_and_minimal_12tet_profiles()
    {
        var secId = new MusicSectionId("sec_s092_test");
        InlineNode[] clusters =
        [
            new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon")),
            new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.apostrophos")),
            new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.chamilis")),
            new NeumeCluster(new InlineId("c5"), secId, new SignId("neume.elafron")),
            new NeumeCluster(new InlineId("c6"), secId, new SignId("neume.apostrophos")),
        ];

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Zo,
            scaleProfile: ScaleProfileRef.DiatonicDefault,
            tempoBpm: 72.0,
            inlines: clusters);
        var snapshot = DocumentSnapshot.CreateInitial(doc);
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        var byz72Result = interpreter.Compile(
            snapshot,
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false, ReferenceA4Hz: 440.0));
        Assert.True(byz72Result.IsSuccess);
        Assert.Empty(byz72Result.Value.Diagnostics);

        double[] expectedByz72 = [484.4650, 523.2511, 484.4650, 323.3416, 261.6256, 242.2325];
        Assert.Equal(6, byz72Result.Value.Events.Length);
        for (var i = 0; i < 6; i++)
        {
            var ev = byz72Result.Value.Events[i];
            Assert.Equal($"c{i + 1}", ev.SourceNodeId.Value);
            Assert.Equal(new RationalBeat(i), ev.StartBeat);
            Assert.Equal(RationalBeat.One, ev.DurationBeats);
            Assert.Equal(expectedByz72[i], ev.FrequencyHz, 4);
        }

        var minimalResult = interpreter.Compile(
            snapshot,
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: true, ReferenceA4Hz: 440.0));
        Assert.True(minimalResult.IsSuccess);
        Assert.Empty(minimalResult.Value.Diagnostics);

        double[] expectedMinimal = [493.8833, 523.2511, 493.8833, 329.6276, 261.6256, 246.9417];
        Assert.Equal(6, minimalResult.Value.Events.Length);
        for (var i = 0; i < 6; i++)
        {
            var ev = minimalResult.Value.Events[i];
            Assert.Equal($"c{i + 1}", ev.SourceNodeId.Value);
            Assert.Equal(new RationalBeat(i), ev.StartBeat);
            Assert.Equal(RationalBeat.One, ev.DurationBeats);
            Assert.Equal(expectedMinimal[i], ev.FrequencyHz, 4);
        }
    }

    [Fact]
    public void Switching_playback_scale_profiles_leaves_stored_symbols_and_json_intact()
    {
        var secId = new MusicSectionId("sec_s092_test");
        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Pa,
            scaleProfile: ScaleProfileRef.DiatonicDefault,
            inlines:
            [
                new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),       // Pa
                new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon")),     // Vu
                new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon")),     // Ga
                new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.oligon")),     // Di
            ]);

        var snapshot = DocumentSnapshot.CreateInitial(doc);
        var jsonBefore = BookDocumentJsonCodec.Serialize(snapshot.Document);
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        var tMinimal = interpreter.Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: true)).Value;
        var tDiat72 = interpreter.Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: false)).Value;
        var tSoft = interpreter.Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: false, ScaleProfileOverride: ScaleProfileRef.SoftChromaticByz72)).Value;
        var tHard = interpreter.Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: false, ScaleProfileOverride: ScaleProfileRef.HardChromaticByz72)).Value;
        var tEnh = interpreter.Compile(snapshot, sectionId, new ScoreInterpretationOptions(UseMinimalProfile: false, ScaleProfileOverride: ScaleProfileRef.EnharmonicByz72)).Value;

        Assert.Equal(329.6276, tMinimal.Events[1].FrequencyHz, 4); // Vu 12-TET
        Assert.Equal(323.3416, tDiat72.Events[1].FrequencyHz, 4);  // Vu Diat72
        Assert.Equal(282.5712, tSoft.Events[0].FrequencyHz, 4);    // Pa Soft Chromatic
        Assert.Equal(311.1270, tHard.Events[1].FrequencyHz, 4);    // Vu Hard Chromatic
        Assert.Equal(329.6276, tEnh.Events[1].FrequencyHz, 4);     // Vu Enharmonic

        // Shared Di across all profiles
        Assert.Equal(391.9954, tMinimal.Events[3].FrequencyHz, 4);
        Assert.Equal(391.9954, tDiat72.Events[3].FrequencyHz, 4);
        Assert.Equal(391.9954, tSoft.Events[3].FrequencyHz, 4);
        Assert.Equal(391.9954, tHard.Events[3].FrequencyHz, 4);
        Assert.Equal(391.9954, tEnh.Events[3].FrequencyHz, 4);

        // Stored symbols & JSON completely untouched
        var jsonAfter = BookDocumentJsonCodec.Serialize(snapshot.Document);
        Assert.Equal(jsonBefore, jsonAfter);
        Assert.Equal(ScaleProfileRef.DiatonicDefault, snapshot.Document.MusicSections[0].ScaleProfile);
    }

    [Fact]
    public void Custom_pitch_reference_hz_reanchors_72_moria_scale()
    {
        var secId = new MusicSectionId("sec_s092_test");
        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: new PitchDescriptor("Pa", 0, referenceHz: 300.0),
            scaleProfile: ScaleProfileRef.SoftChromaticByz72,
            inlines:
            [
                new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
                new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon")),
            ]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);
        Assert.Equal(300.0, result.Value.Events[0].FrequencyHz, 6);
        // Pa -> Vu in Soft Chromatic is 14 moria
        Assert.Equal(300.0 * Math.Pow(2.0, 14.0 / 72.0), result.Value.Events[1].FrequencyHz, 6);
    }

    [Fact]
    public void Mid_section_ScaleChange_switches_melody_intervals_holds_active_ison_hz_and_preserves_PlayFrom()
    {
        var secId = new MusicSectionId("sec_s092_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")); // Diat Di (0..1)
        var ctxHard = new MusicContextNode(
            new InlineId("ctx_hard"),
            secId,
            MusicContextChangeKind.ScaleChange,
            scaleProfile: ScaleProfileRef.HardChromaticByz72);
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.apostrophos")); // Hard Ga (1..2)
        var c3 = new NeumeCluster(
            new InlineId("c3"),
            secId,
            new SignId("neume.apostrophos"),
            isonChange: IsonChange.Set(PitchDescriptor.Vu, new SignId("ison.vu"))); // Hard Vu (2..3), explicit ison reset

        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines: [c1, ctxHard, c2, c3]);

        var result = new ExtendedScoreInterpreter(Catalog).Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var melody = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(3, melody.Length);
        Assert.Equal(391.9954, melody[0].FrequencyHz, 4); // Diat Di
        Assert.Equal(377.1874, melody[1].FrequencyHz, 4); // Hard Ga
        Assert.Equal(311.1270, melody[2].FrequencyHz, 4); // Hard Vu

        var ison = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(2, ison.Length);
        // Span 0: Diatonic Vu held unbroken across ScaleChange (0..2)
        Assert.Equal(new RationalBeat(0), ison[0].StartBeat);
        Assert.Equal(new RationalBeat(2), ison[0].DurationBeats);
        Assert.Equal(323.3416, ison[0].FrequencyHz, 4);
        // Span 1: Explicit IsonChange.Set recomputes Vu in Hard Chromatic (2..3)
        Assert.Equal(new RationalBeat(2), ison[1].StartBeat);
        Assert.Equal(new RationalBeat(1), ison[1].DurationBeats);
        Assert.Equal(311.1270, ison[1].FrequencyHz, 4);

        var playFrom = result.Value.PlayFrom(c2.Id);
        Assert.True(playFrom.IsSuccess);
        var pfMelody = playFrom.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        var pfIson = playFrom.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(377.1874, pfMelody[0].FrequencyHz, 4);
        Assert.Equal(323.3416, pfIson[0].FrequencyHz, 4);
        Assert.Equal(311.1270, pfIson[1].FrequencyHz, 4);
    }

    [Fact]
    public void Unknown_scale_profile_emits_fallback_diagnostic_and_invalid_pitch_returns_error()
    {
        var secId = new MusicSectionId("sec_s092_test");
        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: new ScaleProfileRef("scale.unknown.custom", "Unknown"),
            inlines:
            [
                new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
                new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.apostrophos")),
            ]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);

        var extRes = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), sectionId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(extRes.IsSuccess);
        Assert.Contains(extRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackSimplifiedScaleFallback && d.SourceId == sectionId.Value);
        Assert.Equal(391.9954, extRes.Value.Events[0].FrequencyHz, 4); // Fell back to DiatonicByz72 Di
        Assert.Equal(349.2282, extRes.Value.Events[1].FrequencyHz, 4); // DiatonicByz72 Ga

        var minRes = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), sectionId, new ScoreInterpretationOptions(UseMinimalProfile: true));
        Assert.True(minRes.IsSuccess);
        Assert.Contains(minRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackSimplifiedScaleFallback && d.SourceId == sectionId.Value);

        var invalidPitchRes = interpreter.Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false, InitialPitchOverride: new PitchDescriptor("Bogus")));
        Assert.True(invalidPitchRes.IsFailure);
        Assert.Equal(DiagnosticCodes.PlaybackInvalidPitch, invalidPitchRes.Error.Code);
    }

    [Fact]
    public void Custom_scale_registered_in_ScaleProfileRegistry_resolves_with_zero_warnings()
    {
        var customScale = new ScaleDefinition(
            "scale.custom.just_diatonic",
            "Custom Cents Diatonic",
            ScaleTuningSystem.CustomCents,
            [0.0, 203.91, 386.31, 498.04, 701.96, 884.36, 1088.27],
            referenceAnchorCentsFromNi: 884.36);

        var registry = ScaleProfileRegistry.Default.WithScale(customScale);
        var interpreter = new ExtendedScoreInterpreter(Catalog, registry);

        var secId = new MusicSectionId("sec_s092_test");
        var (doc, sectionId) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Ke,
            scaleProfile: new ScaleProfileRef("scale.custom.just_diatonic", "Custom Cents Diatonic"),
            inlines:
            [
                new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
                new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.apostrophos")),
            ]);

        var result = interpreter.Compile(
            DocumentSnapshot.CreateInitial(doc),
            sectionId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);
        Assert.Equal(440.0, result.Value.Events[0].FrequencyHz, 6);
        Assert.Equal(440.0 * Math.Pow(2.0, (701.96 - 884.36) / 1200.0), result.Value.Events[1].FrequencyHz, 6);
    }

    [Fact]
    public void ExtendedScoreInterpreter_in_minimal_mode_matches_MinimalScoreInterpreter_and_CatalogBacked_supports_both()
    {
        var mixed = MixedDocumentFixture.Create();
        var mixedSnap = new DocumentSnapshot(mixed, new DocumentRevision(5));
        var minimal = new MinimalScoreInterpreter(Catalog);
        var extended = new ExtendedScoreInterpreter(Catalog);
        var catalogBacked = new CatalogBackedScoreInterpreter(new StaticCatalogProvider(Catalog));

        foreach (var sec in mixed.MusicSections)
        {
            var expected = minimal.Compile(mixedSnap, sec.Id, new ScoreInterpretationOptions(UseMinimalProfile: true));
            var actualExt = extended.Compile(mixedSnap, sec.Id, new ScoreInterpretationOptions(UseMinimalProfile: true));
            var actualDi = catalogBacked.Compile(mixedSnap, sec.Id, new ScoreInterpretationOptions(UseMinimalProfile: true));

            Assert.True(expected.IsSuccess);
            Assert.True(actualExt.IsSuccess);
            Assert.True(actualDi.IsSuccess);
            Assert.Equal(expected.Value, actualExt.Value);
            Assert.Equal(expected.Value, actualDi.Value);

            var diExtended = catalogBacked.Compile(mixedSnap, sec.Id, new ScoreInterpretationOptions(UseMinimalProfile: false));
            Assert.True(diExtended.IsSuccess);
        }
    }

    [Fact]
    public void MusicalInterpretationState_helpers_and_reanchoring_behave_as_specified()
    {
        var state = new MusicalInterpretationState(
            baseScale: ScaleProfileRegistry.DiatonicByz72,
            activeScale: ScaleProfileRegistry.DiatonicByz72,
            currentAbsoluteStep: 4, // Di
            effectiveReferenceA4Hz: 440.0,
            currentTempoBpm: 72.0);

        Assert.Equal(RationalBeat.Zero, state.CursorBeat);
        Assert.Equal(RationalBeat.Zero, state.ActiveIsonStartBeat);
        Assert.Equal(72.0, state.ActiveIsonTempoBpm);
        Assert.Equal(PitchDescriptor.Di, state.CurrentPitch);
        Assert.Equal(391.9954, state.CurrentMelodyFrequencyHz, 4);

        var moved = state.WithStepDelta(3).WithCursorBeat(RationalBeat.One);
        Assert.Equal(new PitchDescriptor("Ni", 1), moved.CurrentPitch);
        Assert.Equal(RationalBeat.One, moved.CursorBeat);
        Assert.Equal(523.2511, moved.CurrentMelodyFrequencyHz, 4);

        var withIson = state with { ActiveIsonFrequencyHz = 323.3416 };
        var switched = withIson.WithActiveScale(ScaleProfileRegistry.HardChromaticByz72);
        Assert.Equal(ScaleProfileRegistry.HardChromaticByz72, switched.ActiveScale);
        Assert.Equal(323.3416, switched.ActiveIsonFrequencyHz);

        // Re-anchoring Di (391.9954 Hz) to Pa (step 1, -42 moria) in DiatonicByz72 -> A4 = 587.3295 Hz (FX-SEM-06 math)
        var reanchored = ScaleProfileRegistry.DiatonicByz72.ComputeReanchoredReferenceA4Hz(1, 391.9954);
        Assert.Equal(587.3295, reanchored, 4);
    }

    private sealed class StaticCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog()
            => Result.Ok(catalog);
    }
}
