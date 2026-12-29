using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class RhythmAndCompoundInterpreterTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static (BookDocument Document, MusicSectionId SectionId) CreateSingleSectionDoc(
        PitchDescriptor? initialPitch = null,
        IsonPolicy? isonPolicy = null,
        ScaleProfileRef? scaleProfile = null,
        double tempoBpm = 72.0,
        params InlineNode[] inlines)
    {
        var sectionId = new MusicSectionId("sec_s094_test");
        var section = new MusicSection(
            sectionId,
            "S09.4 Test Chant",
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicByz72,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var para = new FlowParagraph(
            new BlockId("blk_s094"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [.. inlines]);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s094_test"),
            new DocumentMetadata("S09.4 Rhythm and Compound Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        return (doc, sectionId);
    }

    private static SignComponent Comp(string id, string signId, AnchorRole anchor = AnchorRole.Above, int? addedBeats = null)
        => new(new ComponentId(id), new SignId(signId), SemanticRole.AttachedComponent, anchor, addedBeats);

    private static PerformanceEvent[] MelodyEvents(PerformanceTimeline timeline)
        => [.. timeline.Events.Where(static e => e.Voice == PerformanceVoice.Melody)];

    [Fact]
    public void Worked_example_FX_SEM_09_gorgon_on_plain_and_prolonged_preceding_note()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"), [Comp("k2", "time.gorgon")]);
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.ison"), [Comp("k3", "time.klasma")]);
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.apostrophos"), [Comp("k4", "time.gorgon")]);

        var (doc, _) = CreateSingleSectionDoc(inlines: [c1, c2, c3, c4]);
        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var result = interpreter.Compile(
            DocumentSnapshot.CreateInitial(doc),
            secId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var melody = MelodyEvents(result.Value);
        Assert.Equal(4, melody.Length);

        Assert.Equal(c1.Id, melody[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, melody[0].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), melody[0].DurationBeats);

        Assert.Equal(c2.Id, melody[1].SourceNodeId);
        Assert.Equal(new RationalBeat(1, 2), melody[1].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), melody[1].DurationBeats);

        Assert.Equal(c3.Id, melody[2].SourceNodeId);
        Assert.Equal(new RationalBeat(1), melody[2].StartBeat);
        Assert.Equal(new RationalBeat(3, 2), melody[2].DurationBeats);

        Assert.Equal(c4.Id, melody[3].SourceNodeId);
        Assert.Equal(new RationalBeat(5, 2), melody[3].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), melody[3].DurationBeats);

        Assert.Equal(new RationalBeat(3), result.Value.TotalDurationBeats);
    }

    [Fact]
    public void Worked_example_FX_SEM_10_hyporrhoe_plain_vs_hyporrhoe_with_gorgon()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        // Plain hyporrhoe: 1, 1, 1 (total 3 beats)
        var p1 = new NeumeCluster(new InlineId("p1"), secId, new SignId("neume.ison"));
        var p2 = new NeumeCluster(new InlineId("p2"), secId, new SignId("neume.hyporrhoe"));
        var (plainDoc, _) = CreateSingleSectionDoc(inlines: [p1, p2]);
        var plainRes = interpreter.Compile(DocumentSnapshot.CreateInitial(plainDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(plainRes.IsSuccess);
        Assert.Empty(plainRes.Value.Diagnostics);
        var plainMelody = MelodyEvents(plainRes.Value);
        Assert.Equal(3, plainMelody.Length);
        Assert.Equal(new RationalBeat(0), plainMelody[0].StartBeat);
        Assert.Equal(new RationalBeat(1), plainMelody[0].DurationBeats);
        Assert.Equal(new RationalBeat(1), plainMelody[1].StartBeat);
        Assert.Equal(new RationalBeat(1), plainMelody[1].DurationBeats);
        Assert.Equal(p2.Id, plainMelody[1].SourceNodeId);
        Assert.Equal(new RationalBeat(2), plainMelody[2].StartBeat);
        Assert.Equal(new RationalBeat(1), plainMelody[2].DurationBeats);
        Assert.Equal(p2.Id, plainMelody[2].SourceNodeId);
        Assert.Equal(new RationalBeat(3), plainRes.Value.TotalDurationBeats);

        // Hyporrhoe + gorgon: 1/2, 1/2, 1 (total 2 beats)
        var g1 = new NeumeCluster(new InlineId("g1"), secId, new SignId("neume.ison"));
        var g2 = new NeumeCluster(new InlineId("g2"), secId, new SignId("neume.hyporrhoe"), [Comp("kg", "time.gorgon")]);
        var (gorgonDoc, _) = CreateSingleSectionDoc(inlines: [g1, g2]);
        var gorgonRes = interpreter.Compile(DocumentSnapshot.CreateInitial(gorgonDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(gorgonRes.IsSuccess);
        Assert.Empty(gorgonRes.Value.Diagnostics);
        var gorgonMelody = MelodyEvents(gorgonRes.Value);
        Assert.Equal(3, gorgonMelody.Length);

        Assert.Equal(g1.Id, gorgonMelody[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, gorgonMelody[0].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), gorgonMelody[0].DurationBeats);

        Assert.Equal(g2.Id, gorgonMelody[1].SourceNodeId);
        Assert.Equal(new RationalBeat(1, 2), gorgonMelody[1].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), gorgonMelody[1].DurationBeats);

        Assert.Equal(g2.Id, gorgonMelody[2].SourceNodeId);
        Assert.Equal(new RationalBeat(1), gorgonMelody[2].StartBeat);
        Assert.Equal(new RationalBeat(1), gorgonMelody[2].DurationBeats);

        Assert.Equal(new RationalBeat(2), gorgonRes.Value.TotalDurationBeats);
    }

    [Fact]
    public void Worked_example_FX_SEM_11_digorgon_trigorgon_dotted_gorgon_and_dotted_digorgon()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        // digorgon: 1/3, 1/3, 1/3 (total 1)
        var (dDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("d1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("d2"), secId, new SignId("neume.oligon"), [Comp("kd", "time.digorgon")]),
            new NeumeCluster(new InlineId("d3"), secId, new SignId("neume.oligon")),
        ]);
        var dRes = interpreter.Compile(DocumentSnapshot.CreateInitial(dDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(dRes.IsSuccess);
        Assert.Empty(dRes.Value.Diagnostics);
        var dMel = MelodyEvents(dRes.Value);
        Assert.Equal([new RationalBeat(1, 3), new RationalBeat(1, 3), new RationalBeat(1, 3)], dMel.Select(m => m.DurationBeats));
        Assert.Equal([new RationalBeat(0), new RationalBeat(1, 3), new RationalBeat(2, 3)], dMel.Select(m => m.StartBeat));
        Assert.Equal(RationalBeat.One, dRes.Value.TotalDurationBeats);

        // trigorgon: 1/4, 1/4, 1/4, 1/4 (total 1)
        var (tDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("t1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("t2"), secId, new SignId("neume.oligon"), [Comp("kt", "time.trigorgon")]),
            new NeumeCluster(new InlineId("t3"), secId, new SignId("neume.oligon")),
            new NeumeCluster(new InlineId("t4"), secId, new SignId("neume.apostrophos")),
        ]);
        var tRes = interpreter.Compile(DocumentSnapshot.CreateInitial(tDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(tRes.IsSuccess);
        Assert.Empty(tRes.Value.Diagnostics);
        var tMel = MelodyEvents(tRes.Value);
        Assert.Equal([new RationalBeat(1, 4), new RationalBeat(1, 4), new RationalBeat(1, 4), new RationalBeat(1, 4)], tMel.Select(m => m.DurationBeats));
        Assert.Equal([new RationalBeat(0), new RationalBeat(1, 4), new RationalBeat(1, 2), new RationalBeat(3, 4)], tMel.Select(m => m.StartBeat));
        Assert.Equal(RationalBeat.One, tRes.Value.TotalDurationBeats);

        // gorgon_dotted_left: 3/4, 1/4 (total 1)
        var (glDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("gl1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("gl2"), secId, new SignId("neume.oligon"), [Comp("kgl", "time.gorgon_dotted_left")]),
        ]);
        var glRes = interpreter.Compile(DocumentSnapshot.CreateInitial(glDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(glRes.IsSuccess);
        Assert.Empty(glRes.Value.Diagnostics);
        var glMel = MelodyEvents(glRes.Value);
        Assert.Equal([new RationalBeat(3, 4), new RationalBeat(1, 4)], glMel.Select(m => m.DurationBeats));
        Assert.Equal([new RationalBeat(0), new RationalBeat(3, 4)], glMel.Select(m => m.StartBeat));
        Assert.Equal(RationalBeat.One, glRes.Value.TotalDurationBeats);

        // digorgon_dotted: 1/2, 1/4, 1/4 (total 1)
        var (ddDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("dd1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("dd2"), secId, new SignId("neume.oligon"), [Comp("kdd", "time.digorgon_dotted")]),
            new NeumeCluster(new InlineId("dd3"), secId, new SignId("neume.oligon")),
        ]);
        var ddRes = interpreter.Compile(DocumentSnapshot.CreateInitial(ddDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(ddRes.IsSuccess);
        Assert.Empty(ddRes.Value.Diagnostics);
        var ddMel = MelodyEvents(ddRes.Value);
        Assert.Equal([new RationalBeat(1, 2), new RationalBeat(1, 4), new RationalBeat(1, 4)], ddMel.Select(m => m.DurationBeats));
        Assert.Equal([new RationalBeat(0), new RationalBeat(1, 2), new RationalBeat(3, 4)], ddMel.Select(m => m.StartBeat));
        Assert.Equal(RationalBeat.One, ddRes.Value.TotalDurationBeats);
    }

    [Theory]
    [InlineData("neume.oligon_kentemata_above")]
    [InlineData("neume.oligon_kentemata_below")]
    public void Worked_example_FX_SEM_12_argon_on_oligon_kentemata(string baseSignId)
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId(baseSignId), [Comp("ka", "time.argon")]);
        var (doc, _) = CreateSingleSectionDoc(inlines: [c1, c2]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Equal(3, mel.Length);

        Assert.Equal(c1.Id, mel[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, mel[0].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), mel[0].DurationBeats);

        Assert.Equal(c2.Id, mel[1].SourceNodeId);
        Assert.Equal(new RationalBeat(1, 2), mel[1].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), mel[1].DurationBeats);

        Assert.Equal(c2.Id, mel[2].SourceNodeId);
        Assert.Equal(new RationalBeat(1), mel[2].StartBeat);
        Assert.Equal(new RationalBeat(2), mel[2].DurationBeats);

        Assert.Equal(new RationalBeat(3), res.Value.TotalDurationBeats);
    }

    [Theory]
    [InlineData(null, 2)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(4, 5)]
    public void Worked_example_FX_SEM_12_korona_honors_added_beats_and_legacy_default(int? addedBeats, int expectedBeats)
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            [Comp("kk", "time.korona", AnchorRole.Above, addedBeats)]);
        var (doc, _) = CreateSingleSectionDoc(inlines: [c1]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Single(mel);
        Assert.Equal(RationalBeat.Zero, mel[0].StartBeat);
        Assert.Equal(new RationalBeat(expectedBeats), mel[0].DurationBeats);
        Assert.Equal(new RationalBeat(expectedBeats), res.Value.TotalDurationBeats);
    }

    [Fact]
    public void Prolongations_and_combinations_with_korona_digorgon_and_argon_are_exact()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        var (doc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("p1"), secId, new SignId("neume.ison"), [Comp("k1", "time.klasma")]), // 2 - 2/3 = 4/3
            new NeumeCluster(new InlineId("p2"), secId, new SignId("neume.oligon"), [Comp("k2", "time.digorgon")]), // 1/3
            new NeumeCluster(new InlineId("p3"), secId, new SignId("neume.oligon")), // 1/3
            new NeumeCluster(new InlineId("p4"), secId, new SignId("neume.ison"), [Comp("k4", "time.hapli", AnchorRole.Below)]), // 2
            new NeumeCluster(new InlineId("p5"), secId, new SignId("neume.ison"), [Comp("k5", "time.dipli", AnchorRole.Below)]), // 3
            new NeumeCluster(new InlineId("p6"), secId, new SignId("neume.ison"), [Comp("k6", "time.tripli", AnchorRole.Below)]), // 4
            new NeumeCluster(new InlineId("p7"), secId, new SignId("neume.ison"), [Comp("k7a", "time.klasma"), Comp("k7b", "time.korona", AnchorRole.Above, 2)]), // 4 - 1/2 = 7/2
            new NeumeCluster(new InlineId("p8"), secId, new SignId("neume.oligon_kentemata_above"), [Comp("k8", "time.argon")]), // 1/2, 2
        ]);

        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Equal(9, mel.Length);
        RationalBeat[] expectedDurations =
        [
            new(4, 3),
            new(1, 3),
            new(1, 3),
            new(2),
            new(3),
            new(4),
            new(7, 2),
            new(1, 2),
            new(2),
        ];
        Assert.Equal(expectedDurations, mel.Select(m => m.DurationBeats));
        Assert.Equal(new RationalBeat(17), res.Value.TotalDurationBeats);
    }

    [Theory]
    [InlineData("neume.oligon_hypsili_left", 5)]
    [InlineData("neume.oligon_kentima_hypsili_right", 6)]
    [InlineData("neume.oligon_kentima_hypsili_left", 7)]
    [InlineData("neume.oligon_double_hypsili", 8)]
    [InlineData("neume.oligon_kentima_double_hypsili", 9)]
    [InlineData("neume.petaste_kentima_below", 2)]
    [InlineData("neume.petaste_kentima_above", 3)]
    [InlineData("neume.petaste_hypsili_right", 4)]
    [InlineData("neume.petaste_hypsili_left", 5)]
    [InlineData("neume.chamilis_apostrophos", -5)]
    [InlineData("neume.chamilis_elafron", -6)]
    [InlineData("neume.chamilis_elafron_apostrophos", -7)]
    [InlineData("neume.double_chamilis", -8)]
    public void Approved_extended_single_note_compound_signs_produce_exact_frequencies(string signId, int expectedDelta)
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId(signId));
        var (doc, _) = CreateSingleSectionDoc(initialPitch: PitchDescriptor.Pa, inlines: [c1]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Single(mel);
        Assert.Equal(c1.Id, mel[0].SourceNodeId);

        var expectedHz = ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(1 + expectedDelta, 440.0);
        Assert.Equal(expectedHz, mel[0].FrequencyHz, 4);
    }

    [Fact]
    public void Approved_apostrophos_double_emits_two_descending_notes_with_shared_source_node_id()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.apostrophos_double"));
        var (doc, _) = CreateSingleSectionDoc(initialPitch: PitchDescriptor.Pa, inlines: [c1]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Equal(2, mel.Length);
        Assert.Equal(c1.Id, mel[0].SourceNodeId);
        Assert.Equal(c1.Id, mel[1].SourceNodeId);
        Assert.Equal(ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(0, 440.0), mel[0].FrequencyHz, 4); // Ni (0)
        Assert.Equal(ScaleProfileRegistry.DiatonicByz72.GetFrequencyHz(-1, 440.0), mel[1].FrequencyHz, 4); // Zo (-1)
    }

    [Theory]
    [InlineData("time.diargon")]
    [InlineData("tempo.agogi")]
    public void Pending_temporal_signs_emit_PLAYBACK_UNSUPPORTED_SIGN(string signId)
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"), [Comp("k1", signId)]);
        var (doc, _) = CreateSingleSectionDoc(inlines: [c1]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Contains(res.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
    }

    [Fact]
    public void Pending_oligon_kentemata_hypsili_emits_PLAYBACK_UNSUPPORTED_SIGN()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.oligon_kentemata_hypsili"));
        var (doc, _) = CreateSingleSectionDoc(inlines: [c1]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Contains(res.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
        Assert.Empty(MelodyEvents(res.Value));
    }

    [Fact]
    public void Boundary_and_negative_duration_guards_emit_diagnostics_and_keep_all_durations_positive()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        // Neighbor modifier at beat 0
        var (atStartDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("s1"), secId, new SignId("neume.ison"), [Comp("k1", "time.gorgon")]),
        ]);
        var atStartRes = interpreter.Compile(DocumentSnapshot.CreateInitial(atStartDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(atStartRes.IsSuccess);
        Assert.Contains(atStartRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackInvalidDuration);
        Assert.All(atStartRes.Value.Events, e => Assert.True(e.DurationBeats > RationalBeat.Zero));

        // Missing trailing notes for digorgon, trigorgon, digorgon_dotted, argon
        string[] trailingRequired = ["time.digorgon", "time.trigorgon", "time.digorgon_dotted", "time.argon"];
        foreach (var signId in trailingRequired)
        {
            var (trailDoc, _) = CreateSingleSectionDoc(inlines:
            [
                new NeumeCluster(new InlineId("a1"), secId, new SignId("neume.ison")),
                new NeumeCluster(new InlineId("a2"), secId, new SignId("neume.oligon"), [Comp("ka", signId)]),
            ]);
            var trailRes = interpreter.Compile(DocumentSnapshot.CreateInitial(trailDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
            Assert.True(trailRes.IsSuccess);
            Assert.Contains(trailRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackInvalidDuration);
            Assert.All(trailRes.Value.Events, e => Assert.True(e.DurationBeats > RationalBeat.Zero));
        }

        // Consecutive gorgon trying to steal 1/2 from a 1/2-beat note
        var (consecDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"), [Comp("k2", "time.gorgon")]),
            new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon"), [Comp("k3", "time.gorgon")]),
        ]);
        var consecRes = interpreter.Compile(DocumentSnapshot.CreateInitial(consecDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(consecRes.IsSuccess);
        Assert.Contains(consecRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackInvalidDuration);
        Assert.All(consecRes.Value.Events, e => Assert.True(e.DurationBeats > RationalBeat.Zero));

        // Conflicting modifiers on the same cluster
        var (conflictDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("m1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("m2"), secId, new SignId("neume.oligon"), [Comp("km1", "time.gorgon"), Comp("km2", "time.digorgon")]),
            new NeumeCluster(new InlineId("m3"), secId, new SignId("neume.oligon")),
        ]);
        var conflictRes = interpreter.Compile(DocumentSnapshot.CreateInitial(conflictDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(conflictRes.IsSuccess);
        Assert.Contains(conflictRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackInvalidDuration);

        // Korona with invalid AddedBeats = 0
        var (badKoronaDoc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("bk1"), secId, new SignId("neume.ison"), [Comp("kbk", "time.korona", AnchorRole.Above, 0)]),
        ]);
        var badKoronaRes = interpreter.Compile(DocumentSnapshot.CreateInitial(badKoronaDoc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(badKoronaRes.IsSuccess);
        Assert.Contains(badKoronaRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackInvalidDuration);
        Assert.Equal(new RationalBeat(2), MelodyEvents(badKoronaRes.Value)[0].DurationBeats);
    }

    [Fact]
    public void Ison_and_PlayFrom_align_accurately_across_neighbor_shortened_notes()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.oligon"),
            [Comp("k2", "time.gorgon")],
            isonChange: IsonChange.Set(PitchDescriptor.Pa));
        var c2b = new NeumeCluster(new InlineId("c2b"), secId, new SignId("neume.ison"));
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.hyporrhoe"), [Comp("k3", "time.gorgon")]);
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.oligon_kentemata_above"), [Comp("k4", "time.argon")]);

        var (doc, _) = CreateSingleSectionDoc(
            initialPitch: PitchDescriptor.Di,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Ni),
            inlines: [c1, c2, c2b, c3, c4]);

        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var fullRes = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(fullRes.IsSuccess);
        Assert.Empty(fullRes.Value.Diagnostics);

        var full = fullRes.Value;
        var isonSpans = full.Events.Where(e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(2, isonSpans.Length);
        // c1 was shortened to 1/2 by c2's gorgon, so c2's IsonChange.Set(Pa) begins at beat 1/2!
        Assert.Equal(RationalBeat.Zero, isonSpans[0].StartBeat);
        Assert.Equal(new RationalBeat(1, 2), isonSpans[0].DurationBeats);
        Assert.Equal(new RationalBeat(1, 2), isonSpans[1].StartBeat);

        var playFromC3 = full.PlayFrom(c3.Id);
        Assert.True(playFromC3.IsSuccess);
        var seekEvents = playFromC3.Value.Events;
        var seekIson = seekEvents.First(e => e.Voice == PerformanceVoice.Ison);
        Assert.Equal(RationalBeat.Zero, seekIson.StartBeat);
        Assert.Equal(isonSpans[1].FrequencyHz, seekIson.FrequencyHz, 6);

        var seekMel = MelodyEvents(playFromC3.Value);
        Assert.Equal(c3.Id, seekMel[0].SourceNodeId);
        Assert.Equal(c3.Id, seekMel[1].SourceNodeId);
        Assert.Equal(c4.Id, seekMel[2].SourceNodeId);
        Assert.Equal(c4.Id, seekMel[3].SourceNodeId);
    }

    [Theory]
    [InlineData(72.0, 44100)]
    [InlineData(73.0, 44100)]
    [InlineData(90.0, 44100)]
    public void Long_fixture_preserves_exact_rational_beats_and_zero_cumulative_sample_drift(double tempoBpm, int sampleRateHz)
    {
        var secId = new MusicSectionId("sec_s094_test");
        var inlines = new List<InlineNode>();
        var idx = 0;
        InlineId NextId() => new($"n_{++idx}");
        ComponentId NextCompId() => new($"k_{++idx}");

        // 75 repetitions * 14 melody events/rep = 1,050 emitted melody events.
        // Beats per repetition:
        //   digorgon group (1/3 + 1/3 + 1/3 = 1)
        //   trigorgon group (1/4 + 1/4 + 1/4 + 1/4 = 1)
        //   gorgon group (1/2 + 1/2 = 1)
        //   hyporrhoe + gorgon group (1/2 + 1/2 + 1 = 2)
        //   argon group (1/2 + 1/2 + 2 = 3)
        //   tripli (4)
        //   korona(+2) (3)
        // Total = 15 beats per repetition * 75 = 1,125 exact beats.
        const int repetitions = 75;
        for (var r = 0; r < repetitions; r++)
        {
            // digorgon (3 events, 1 beat)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.oligon"), [new SignComponent(NextCompId(), new SignId("time.digorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.apostrophos")));

            // trigorgon (4 events, 1 beat)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.oligon"), [new SignComponent(NextCompId(), new SignId("time.trigorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.oligon")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.apostrophos")));

            // gorgon (2 events, 1 beat)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.oligon"), [new SignComponent(NextCompId(), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]));

            // hyporrhoe + gorgon (3 events, 2 beats)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.hyporrhoe"), [new SignComponent(NextCompId(), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]));

            // argon (3 events, 3 beats)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison")));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.oligon_kentemata_above"), [new SignComponent(NextCompId(), new SignId("time.argon"), SemanticRole.AttachedComponent, AnchorRole.Above)]));

            // tripli (1 event, 4 beats) + korona(+2) (1 event, 3 beats)
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison"), [new SignComponent(NextCompId(), new SignId("time.tripli"), SemanticRole.AttachedComponent, AnchorRole.Below)]));
            inlines.Add(new NeumeCluster(NextId(), secId, new SignId("neume.ison"), [new SignComponent(NextCompId(), new SignId("time.korona"), SemanticRole.AttachedComponent, AnchorRole.Above, 2)]));
        }

        var (doc, _) = CreateSingleSectionDoc(tempoBpm: tempoBpm, inlines: [.. inlines]);
        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var res = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var mel = MelodyEvents(res.Value);
        Assert.Equal(repetitions * 17, mel.Length);
        Assert.All(mel, e => Assert.True(e.DurationBeats > RationalBeat.Zero));
        Assert.Equal(new RationalBeat(repetitions * 15), res.Value.TotalDurationBeats);

        var mapRes = TimelineSampleMap.Create(res.Value, sampleRateHz: sampleRateHz);
        Assert.True(mapRes.IsSuccess);
        var map = mapRes.Value;

        var expectedTotalFrames = (long)Math.Round(
            ((double)res.Value.TotalDurationBeats.Numerator * 60.0 * sampleRateHz)
            / ((double)res.Value.TotalDurationBeats.Denominator * tempoBpm),
            MidpointRounding.AwayFromZero);

        Assert.Equal(expectedTotalFrames, map.TotalFrames);

        // Every melody span must be contiguous with no gaps or overlaps.
        for (var i = 1; i < map.MelodySpans.Length; i++)
        {
            Assert.Equal(map.MelodySpans[i - 1].EndFrame, map.MelodySpans[i].StartFrame);
        }

        // Verify synthesizer stream TotalFrames matches TimelineSampleMap exactly.
        var synth = new TwoVoicePcmSynthesizer();
        var streamRes = synth.CreatePcmStream(res.Value, new SynthesisOptions(SampleRateHz: sampleRateHz));
        Assert.True(streamRes.IsSuccess);
        using var stream = streamRes.Value;
        Assert.Equal(expectedTotalFrames, stream.TotalFrames);

        // Explicitly confirm that naive per-note rounded frame summation would drift at 73 BPM.
        if (Math.Abs(tempoBpm - 73.0) < 1e-6)
        {
            long naiveSum = 0;
            for (var i = 0; i < mel.Length; i++)
            {
                var dur = mel[i].DurationBeats;
                var noteFrames = (long)Math.Round(
                    ((double)dur.Numerator * 60.0 * sampleRateHz) / ((double)dur.Denominator * tempoBpm),
                    MidpointRounding.AwayFromZero);
                naiveSum += noteFrames;
            }

            Assert.NotEqual(expectedTotalFrames, naiveSum);
        }
    }

    [Fact]
    public void Minimal_profile_regression_parity_matches_MinimalScoreInterpreter()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var (doc, _) = CreateSingleSectionDoc(inlines:
        [
            new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison")),
            new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.hyporrhoe"), [Comp("k2", "time.gorgon")]),
            new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon"), [Comp("k3", "time.digorgon")]),
            new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.ison"), [Comp("k4", "time.korona", AnchorRole.Above, 3)]),
            new NeumeCluster(new InlineId("c5"), secId, new SignId("neume.oligon_kentemata_above"), [Comp("k5", "time.argon")]),
            new NeumeCluster(new InlineId("c6"), secId, new SignId("neume.ison"), [Comp("k6", "time.tripli", AnchorRole.Below)]),
            new NeumeCluster(new InlineId("c7"), secId, new SignId("neume.oligon_hypsili_left")),
        ]);

        var snap = DocumentSnapshot.CreateInitial(doc);
        var minimal = new MinimalScoreInterpreter(Catalog).Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: true));
        var extended = new ExtendedScoreInterpreter(Catalog).Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: true));

        Assert.True(minimal.IsSuccess);
        Assert.True(extended.IsSuccess);
        Assert.Equal(minimal.Value, extended.Value);
    }

    [Fact]
    public void SignComponent_AddedBeats_round_trips_JSON_omits_when_null_and_validates_minimum()
    {
        var secId = new MusicSectionId("sec_s094_test");
        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            [Comp("k1", "time.korona", AnchorRole.Above, 3)]);
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.oligon"),
            [Comp("k2", "time.klasma", AnchorRole.Above, null)]);

        var (doc, _) = CreateSingleSectionDoc(inlines: [c1, c2]);
        var json = BookDocumentJsonCodec.Serialize(doc);
        Assert.Contains("\"addedBeats\":3", json.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);

        // Null AddedBeats must be omitted for byte-level compatibility with legacy documents.
        var c2Index = json.IndexOf("\"c2\"", StringComparison.Ordinal);
        Assert.True(c2Index > 0);
        Assert.DoesNotContain("addedBeats", json[c2Index..], StringComparison.Ordinal);

        var deserialized = BookDocumentJsonCodec.Deserialize(json);
        Assert.True(deserialized.IsSuccess);
        var para = (FlowParagraph)deserialized.Value.Blocks[0];
        var rtC1 = (NeumeCluster)para.Inlines[0];
        var rtC2 = (NeumeCluster)para.Inlines[1];
        Assert.Equal(3, rtC1.Components[0].AddedBeats);
        Assert.Null(rtC2.Components[0].AddedBeats);

        // Validation rejects AddedBeats < 1.
        var badCluster = c1 with { Components = [Comp("kbad", "time.korona", AnchorRole.Above, 0)] };
        var (badDoc, _) = CreateSingleSectionDoc(inlines: [badCluster]);
        var valDiagnostics = DocumentValidator.Validate(badDoc, Catalog);
        Assert.Contains(valDiagnostics, d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);
    }
}
