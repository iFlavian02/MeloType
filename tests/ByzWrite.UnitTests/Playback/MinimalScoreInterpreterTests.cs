using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class MinimalScoreInterpreterTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static double FreqOf(string stepName, int octaveOffset = 0, double referenceA4Hz = 440.0)
    {
        Assert.True(MinimalPlaybackProfile.TryToAbsoluteStep(new PitchDescriptor(stepName, octaveOffset), out var absStep));
        return MinimalPlaybackProfile.GetFrequencyHz(absStep, referenceA4Hz);
    }

    private static (BookDocument Document, MusicSectionId SectionId) CreateSingleSectionDoc(
        PitchDescriptor? initialPitch = null,
        IsonPolicy? isonPolicy = null,
        ScaleProfileRef? scaleProfile = null,
        double tempoBpm = 72.0,
        params InlineNode[] inlines)
    {
        var sectionId = new MusicSectionId("sec_test_1");
        var section = new MusicSection(
            sectionId,
            "Test Chant",
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicDefault,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: true, initialIsonPitch: null, allowImplicitStart: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var para = new FlowParagraph(
            new BlockId("blk_p1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [.. inlines]);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_playback_test"),
            new DocumentMetadata("Playback Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        return (doc, sectionId);
    }

    [Fact]
    public void MinimalPlaybackProfile_recognizes_all_MinimalProfile_signs_and_computes_exact_frequencies()
    {
        var supported = MinimalPlaybackProfile.GetSupportedSignIds(Catalog);
        var expected = Catalog.Signs
            .Where(static s => s.Status.Playback == PlaybackSupportStatus.MinimalProfile)
            .Select(static s => s.SignId)
            .ToImmutableHashSet();

        Assert.Equal(expected.Count, supported.Count);
        Assert.True(supported.SetEquals(expected));
        Assert.Equal(28, supported.Count);

        // Anchor Ke = A4 = 440 Hz
        Assert.Equal(440.0, FreqOf("Ke"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, -9.0 / 12.0), FreqOf("Ni"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, -7.0 / 12.0), FreqOf("Pa"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, -5.0 / 12.0), FreqOf("Vu"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, -4.0 / 12.0), FreqOf("Ga"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, -2.0 / 12.0), FreqOf("Di"), 6);
        Assert.Equal(440.0 * Math.Pow(2.0, 2.0 / 12.0), FreqOf("Zo"), 6);

        // Octave crossings above Zo and below Ni
        Assert.Equal(FreqOf("Ni", 0) * 2.0, FreqOf("Ni", 1), 6);
        Assert.Equal(FreqOf("Zo", 0) / 2.0, FreqOf("Zo", -1), 6);
        Assert.Equal(new PitchDescriptor("Ni", 1), MinimalPlaybackProfile.FromAbsoluteStep(7));
        Assert.Equal(new PitchDescriptor("Zo", -1), MinimalPlaybackProfile.FromAbsoluteStep(-1));

        // Custom A4 reference
        Assert.Equal(432.0, FreqOf("Ke", 0, 432.0), 6);

        // Explicit InitialPitch.ReferenceHz re-anchors the whole scale
        var (doc, secId) = CreateSingleSectionDoc(
            initialPitch: new PitchDescriptor("Pa", 0, referenceHz: 300.0));
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));
        doc = doc with { Blocks = [((FlowParagraph)doc.Blocks[0]) with { Inlines = [c1, c2] }] };

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var result = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId);
        Assert.True(result.IsSuccess);
        Assert.Equal(300.0, result.Value.Events[0].FrequencyHz, 6);
        // Pa -> Vu is +2 semitones
        Assert.Equal(300.0 * Math.Pow(2.0, 2.0 / 12.0), result.Value.Events[1].FrequencyHz, 6);
    }

    [Fact]
    public void Hand_calculated_neumes_compound_signs_and_time_signs_match_expected_timeline()
    {
        var sectionId = new MusicSectionId("sec_hand_calc");
        var c1 = new NeumeCluster(new InlineId("c1"), sectionId, new SignId("neume.ison")); // Pa, beat 0..1
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            sectionId,
            new SignId("neume.oligon"),
            components: [new SignComponent(new ComponentId("cmp_klasma"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)]); // Vu, beat 1..3 (+1)
        var c3 = new NeumeCluster(
            new InlineId("c3"),
            sectionId,
            new SignId("neume.oligon_kentima_below"),
            components: [new SignComponent(new ComponentId("cmp_hapli"), new SignId("time.hapli"), SemanticRole.AttachedComponent, AnchorRole.Below)]); // Di (Vu+2), beat 3..5 (+1)
        var c4 = new NeumeCluster(
            new InlineId("c4"),
            sectionId,
            new SignId("neume.oligon_kentima_above")); // Ni+1 (Di+3), beat 5..6
        var c5 = new NeumeCluster(
            new InlineId("c5"),
            sectionId,
            new SignId("neume.elafron_apostrophos"),
            components: [new SignComponent(new ComponentId("cmp_dipli"), new SignId("time.dipli"), SemanticRole.AttachedComponent, AnchorRole.Below)]); // Di (Zo-3), beat 6..9 (+2)
        var c6 = new NeumeCluster(
            new InlineId("c6"),
            sectionId,
            new SignId("neume.hyporrhoe"),
            components: [new SignComponent(new ComponentId("cmp_gorgon"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]); // Ga (9..9.5), Vu (9.5..10)
        var c7 = new NeumeCluster(
            new InlineId("c7"),
            sectionId,
            new SignId("neume.oligon_kentemata_below")); // Ga (10..11), Di (11..12)
        var c8 = new NeumeCluster(
            new InlineId("c8"),
            sectionId,
            new SignId("neume.chamilis")); // Ni (Di-4), beat 12..13

        var section = new MusicSection(
            sectionId,
            "Hand Calculated",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 72.0,
            isonPolicy: new IsonPolicy(isEnabled: false));
        var para = new FlowParagraph(
            new BlockId("blk_1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [c1, c2, c3, c4, c5, c6, c7, c8]);
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_hand_calc"),
            new DocumentMetadata("Hand Calc"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        var snapshot = new DocumentSnapshot(doc, new DocumentRevision(7));
        var interpreter = new MinimalScoreInterpreter(Catalog);
        var result = interpreter.Compile(snapshot, sectionId);

        Assert.True(result.IsSuccess);
        var timeline = result.Value;
        Assert.Equal(new DocumentRevision(7), timeline.Revision);
        Assert.Equal(sectionId, timeline.MusicSectionId);
        Assert.Empty(timeline.Diagnostics);
        Assert.Equal(new RationalBeat(13, 1), timeline.TotalDurationBeats);

        var expected = new (InlineId Id, RationalBeat Start, RationalBeat Duration, double Hz)[]
        {
            (c1.Id, new RationalBeat(0), new RationalBeat(1), FreqOf("Pa")),
            (c2.Id, new RationalBeat(1), new RationalBeat(2), FreqOf("Vu")),
            (c3.Id, new RationalBeat(3), new RationalBeat(2), FreqOf("Di")),
            (c4.Id, new RationalBeat(5), new RationalBeat(1), FreqOf("Ni", 1)),
            (c5.Id, new RationalBeat(6), new RationalBeat(3), FreqOf("Di")),
            (c6.Id, new RationalBeat(9), new RationalBeat(1, 2), FreqOf("Ga")),
            (c6.Id, new RationalBeat(19, 2), new RationalBeat(1, 2), FreqOf("Vu")),
            (c7.Id, new RationalBeat(10), new RationalBeat(1), FreqOf("Ga")),
            (c7.Id, new RationalBeat(11), new RationalBeat(1), FreqOf("Di")),
            (c8.Id, new RationalBeat(12), new RationalBeat(1), FreqOf("Ni")),
        };

        Assert.Equal(expected.Length, timeline.Events.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var actual = timeline.Events[i];
            Assert.Equal(i, actual.EventIndex);
            Assert.Equal(PerformanceVoice.Melody, actual.Voice);
            Assert.Equal(expected[i].Id, actual.SourceNodeId);
            Assert.Equal(expected[i].Start, actual.StartBeat);
            Assert.Equal(expected[i].Duration, actual.DurationBeats);
            Assert.Equal(expected[i].Hz, actual.FrequencyHz, 6);
            Assert.Equal(72.0, actual.TempoBpm, 6);
            Assert.Equal(sectionId, actual.MusicSectionId);
        }
    }

    [Fact]
    public void Explicit_ison_Set_Stop_and_redundant_Set_produce_single_non_overlapping_voice()
    {
        var sectionId = new MusicSectionId("sec_ison");
        var c1 = new NeumeCluster(new InlineId("c1"), sectionId, new SignId("neume.ison")); // no ison yet (0..1)
        var c2 = new NeumeCluster(new InlineId("c2"), sectionId, new SignId("neume.oligon"), isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))); // Set Pa (1..2)
        var c3 = new NeumeCluster(new InlineId("c3"), sectionId, new SignId("neume.ison"), isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))); // Redundant Pa -> unbroken span (2..3)
        var c4 = new NeumeCluster(new InlineId("c4"), sectionId, new SignId("neume.oligon"), isonChange: IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di"))); // Switch to Di (3..4)
        var c5 = new NeumeCluster(new InlineId("c5"), sectionId, new SignId("neume.ison"), isonChange: IsonChange.Stop(new SignId("ison.stop"))); // Stop at 4 (4..5)
        var c6 = new NeumeCluster(new InlineId("c6"), sectionId, new SignId("neume.ison"), isonChange: IsonChange.Set(PitchDescriptor.Ni, new SignId("ison.ni"))); // Set Ni (5..6)

        var section = new MusicSection(
            sectionId,
            "Ison Test",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 72.0,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: null, allowImplicitStart: false));
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_ison"),
            new DocumentMetadata("Ison"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2, c3, c4, c5, c6])]);

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var result = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), sectionId);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Diagnostics);

        var isonEvents = result.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(3, isonEvents.Length);

        Assert.Equal(c2.Id, isonEvents[0].SourceNodeId);
        Assert.Equal(new RationalBeat(1), isonEvents[0].StartBeat);
        Assert.Equal(new RationalBeat(2), isonEvents[0].DurationBeats);
        Assert.Equal(FreqOf("Pa"), isonEvents[0].FrequencyHz, 6);

        Assert.Equal(c4.Id, isonEvents[1].SourceNodeId);
        Assert.Equal(new RationalBeat(3), isonEvents[1].StartBeat);
        Assert.Equal(new RationalBeat(1), isonEvents[1].DurationBeats);
        Assert.Equal(FreqOf("Di"), isonEvents[1].FrequencyHz, 6);

        Assert.Equal(c6.Id, isonEvents[2].SourceNodeId);
        Assert.Equal(new RationalBeat(5), isonEvents[2].StartBeat);
        Assert.Equal(new RationalBeat(1), isonEvents[2].DurationBeats);
        Assert.Equal(FreqOf("Ni"), isonEvents[2].FrequencyHz, 6);

        // No overlapping ison spans
        for (var i = 1; i < isonEvents.Length; i++)
        {
            Assert.True(isonEvents[i].StartBeat >= isonEvents[i - 1].EndBeat);
        }

        // Beat-0 override replaces initial policy without emitting a 0-beat event
        var sectionWithPolicy = section with { IsonPolicy = new IsonPolicy(true, PitchDescriptor.Pa, false) };
        var docOverride = doc with
        {
            MusicSections = [sectionWithPolicy],
            Blocks = [new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [
                new NeumeCluster(new InlineId("c0"), sectionId, new SignId("neume.ison"), isonChange: IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di")))
            ])],
        };
        var overrideRes = interpreter.Compile(DocumentSnapshot.CreateInitial(docOverride), sectionId);
        Assert.True(overrideRes.IsSuccess);
        var overrideIson = overrideRes.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Single(overrideIson);
        Assert.Equal(new InlineId("c0"), overrideIson[0].SourceNodeId);
        Assert.Equal(new RationalBeat(0), overrideIson[0].StartBeat);
        Assert.Equal(new RationalBeat(1), overrideIson[0].DurationBeats);
        Assert.Equal(FreqOf("Di"), overrideIson[0].FrequencyHz, 6);
    }

    [Fact]
    public void Unsupported_signs_emit_diagnostics_without_silent_omission_while_NotApplicable_marks_stay_silent()
    {
        var sectionId = new MusicSectionId("sec_diag");
        var martyria = new MartyriaNode(
            new InlineId("inl_mart"),
            sectionId,
            new SignId("martyria.di_note"),
            new SignId("martyria.di_sign"),
            PitchDescriptor.Di,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var cSupportedWithPlannedComps = new NeumeCluster(
            new InlineId("inl_c1"),
            sectionId,
            new SignId("neume.oligon"),
            components:
            [
                new SignComponent(new ComponentId("cmp_psif"), new SignId("quality.psifiston"), SemanticRole.AttachedComponent, AnchorRole.Below),
                new SignComponent(new ComponentId("cmp_fth"), new SignId("fthora.diatonic_ni"), SemanticRole.AttachedComponent, AnchorRole.Above),
                new SignComponent(new ComponentId("cmp_dig"), new SignId("time.digorgon"), SemanticRole.AttachedComponent, AnchorRole.Above),
                new SignComponent(new ComponentId("cmp_kor"), new SignId("time.korona"), SemanticRole.AttachedComponent, AnchorRole.Above),
            ]);
        var bar = new NeumeCluster(new InlineId("inl_bar"), sectionId, new SignId("measure.single_bar"));
        var stavros = new NeumeCluster(new InlineId("inl_stav"), sectionId, new SignId("measure.stavros"));
        var unknownBase = new NeumeCluster(new InlineId("inl_unk"), sectionId, new SignId("neume.does_not_exist"));
        var cAfter = new NeumeCluster(new InlineId("inl_c2"), sectionId, new SignId("neume.ison"));

        var section = new MusicSection(
            sectionId,
            "Diagnostics",
            PitchDescriptor.Pa,
            new ScaleProfileRef("scale.chromatic.hard", "Hard Chromatic"),
            tempoBpm: 72.0,
            isonPolicy: new IsonPolicy(isEnabled: false));
        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_diag"),
            new DocumentMetadata("Diag"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [new FlowParagraph(new BlockId("blk_1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [martyria, cSupportedWithPlannedComps, bar, stavros, unknownBase, cAfter])]);

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var result = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), sectionId);

        Assert.True(result.IsSuccess);
        var timeline = result.Value;

        // Only the 2 supported base neumes produce melody events; martyria does NOT reset pitch to Di
        var melody = timeline.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(2, melody.Length);
        Assert.Equal(cSupportedWithPlannedComps.Id, melody[0].SourceNodeId);
        Assert.Equal(FreqOf("Vu"), melody[0].FrequencyHz, 6); // Pa + 1
        Assert.Equal(cAfter.Id, melody[1].SourceNodeId);
        Assert.Equal(FreqOf("Vu"), melody[1].FrequencyHz, 6); // unchanged by martyria or unknown base

        // Non-minimal scale profile warning
        Assert.Contains(timeline.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackSimplifiedScaleFallback && d.SourceId == sectionId.Value);

        // Martyria signs warn (2 signs)
        Assert.Equal(2, timeline.Diagnostics.Count(d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign && d.SourceId == martyria.Id.Value));

        // 4 unsupported components on cSupportedWithPlannedComps
        Assert.Equal(4, timeline.Diagnostics.Count(d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign && d.SourceId == cSupportedWithPlannedComps.Id.Value));

        // Unknown base warns
        Assert.Contains(timeline.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign && d.SourceId == unknownBase.Id.Value);

        // NotApplicable marks produce zero warnings
        Assert.DoesNotContain(timeline.Diagnostics, d => d.SourceId == bar.Id.Value || d.SourceId == stavros.Id.Value);
    }

    [Fact]
    public void Page_breaks_chapter_breaks_text_images_and_soft_breaks_do_not_affect_music()
    {
        var sectionId = new MusicSectionId("sec_layout");
        var section = new MusicSection(
            sectionId,
            "Layout Invariant",
            PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm: 72.0,
            isonPolicy: new IsonPolicy(true, PitchDescriptor.Ni, false));

        var c1 = new NeumeCluster(new InlineId("c1"), sectionId, new SignId("neume.oligon"));
        var c2 = new NeumeCluster(new InlineId("c2"), sectionId, new SignId("neume.petaste"));
        var c3 = new NeumeCluster(new InlineId("c3"), sectionId, new SignId("neume.apostrophos"));

        var bareDoc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_bare"),
            new DocumentMetadata("Bare"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [new FlowParagraph(new BlockId("blk_bare"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2, c3])]);

        var imageAsset = new AssetId("ast_img");
        var richDoc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_rich"),
            new DocumentMetadata("Rich"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [
                new TocBlock(new BlockId("blk_toc"), "Contents", 2, true),
                new FlowParagraph(new BlockId("blk_h"), DocumentStyles.BuiltinHeading1ParagraphStyleId, headingLevel: 1, inlines: [new TextRun(new InlineId("t_h"), "Title", DocumentStyles.BuiltinTextStyleId)]),
                new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, new TextRun(new InlineId("t1"), "rubric", DocumentStyles.BuiltinTextStyleId), new SoftLineBreak(new InlineId("sb1"))]),
                new DecorationBlock(new BlockId("blk_dec"), imageAsset, 40, 20),
                new PageBreakBlock(new BlockId("blk_pb")),
                new ChapterBreakBlock(new BlockId("blk_cb"), "Chapter 2", ChapterPagePolicy.NextPage),
                new FlowParagraph(new BlockId("blk_p2"), DocumentStyles.BuiltinParagraphStyleId, inlines: [new InlineImage(new InlineId("img1"), imageAsset, 10, 10), c2]),
                new FlowParagraph(new BlockId("blk_p3"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c3]),
            ],
            [new AssetReference(imageAsset, AssetKind.Image, "assets/img.png", "image/png", null, 128, "img")]);

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var bareResult = interpreter.Compile(DocumentSnapshot.CreateInitial(bareDoc), sectionId);
        var richResult = interpreter.Compile(DocumentSnapshot.CreateInitial(richDoc), sectionId);

        Assert.True(bareResult.IsSuccess);
        Assert.True(richResult.IsSuccess);
        Assert.Empty(bareResult.Value.Diagnostics);
        Assert.Empty(richResult.Value.Diagnostics);
        Assert.Equal(bareResult.Value.Events, richResult.Value.Events);
        Assert.Equal(bareResult.Value.TotalDurationBeats, richResult.Value.TotalDurationBeats);
    }

    [Fact]
    public void StartNewChant_and_MusicContextNode_isolate_sections_and_split_ison_on_tempo_change()
    {
        var doc = BookDocument.CreateEmpty("Two Chants");
        using var session = new EditorSession(doc, Catalog);
        var sec1Id = session.CurrentSnapshot.Document.MusicSections[0].Id;

        Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Pa, new SignId("ison.pa")).IsSuccess);
        Assert.True(session.InsertNeumeCluster(new SignId("neume.petaste")).IsSuccess);

        var startChant = session.StartNewChant(
            "Chant Two",
            initialPitch: PitchDescriptor.Di,
            tempoBpm: 96.0,
            isonPolicy: new IsonPolicy(true, PitchDescriptor.Di, false));
        Assert.True(startChant.IsSuccess);
        var sec2Id = session.CurrentSnapshot.Document.MusicSections[1].Id;

        Assert.True(session.InsertNeumeCluster(new SignId("neume.ison")).IsSuccess);
        Assert.True(session.InsertNeumeCluster(new SignId("neume.apostrophos")).IsSuccess);

        var interpreter = new MinimalScoreInterpreter(Catalog);
        var t1 = interpreter.Compile(session.CurrentSnapshot, sec1Id);
        var t2 = interpreter.Compile(session.CurrentSnapshot, sec2Id);

        Assert.True(t1.IsSuccess);
        Assert.True(t2.IsSuccess);

        // Chant 1 starts from Pa, oligo -> Vu, petaste -> Ga
        var m1 = t1.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(2, m1.Length);
        Assert.Equal(FreqOf("Vu"), m1[0].FrequencyHz, 6);
        Assert.Equal(FreqOf("Ga"), m1[1].FrequencyHz, 6);
        Assert.All(t1.Value.Events, e => Assert.Equal(sec1Id, e.MusicSectionId));

        // Chant 2 resets cleanly to Di, tempo 96, ison Di
        var m2 = t2.Value.Events.Where(static e => e.Voice == PerformanceVoice.Melody).ToArray();
        Assert.Equal(2, m2.Length);
        Assert.Equal(FreqOf("Di"), m2[0].FrequencyHz, 6);
        Assert.Equal(FreqOf("Ga"), m2[1].FrequencyHz, 6);
        Assert.Equal(96.0, m2[0].TempoBpm, 6);
        Assert.Equal(new RationalBeat(0), m2[0].StartBeat);
        Assert.All(t2.Value.Events, e => Assert.Equal(sec2Id, e.MusicSectionId));

        var ison2 = t2.Value.Events.Single(static e => e.Voice == PerformanceVoice.Ison);
        Assert.Equal(FreqOf("Di"), ison2.FrequencyHz, 6);
        Assert.Equal(new RationalBeat(0), ison2.StartBeat);
        Assert.Equal(new RationalBeat(2), ison2.DurationBeats);

        // Mid-section TempoChange splits ison cleanly
        var ctxSecId = new MusicSectionId("sec_ctx");
        var ctxSection = new MusicSection(ctxSecId, "Ctx", PitchDescriptor.Pa, ScaleProfileRef.DiatonicDefault, 72.0, new IsonPolicy(true, PitchDescriptor.Ni, false));
        var n1 = new NeumeCluster(new InlineId("n1"), ctxSecId, new SignId("neume.ison"));
        var tempoNode = new MusicContextNode(new InlineId("ctx_t"), ctxSecId, MusicContextChangeKind.TempoChange, tempoBpm: 108.0);
        var n2 = new NeumeCluster(new InlineId("n2"), ctxSecId, new SignId("neume.oligon"));
        var ctxDoc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_ctx"),
            new DocumentMetadata("Ctx"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [ctxSection],
            [new FlowParagraph(new BlockId("blk_ctx"), DocumentStyles.BuiltinParagraphStyleId, inlines: [n1, tempoNode, n2])]);

        var ctxRes = interpreter.Compile(DocumentSnapshot.CreateInitial(ctxDoc), ctxSecId);
        Assert.True(ctxRes.IsSuccess);
        var ctxIsons = ctxRes.Value.Events.Where(static e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(2, ctxIsons.Length);
        Assert.Equal(72.0, ctxIsons[0].TempoBpm, 6);
        Assert.Equal(new RationalBeat(0), ctxIsons[0].StartBeat);
        Assert.Equal(new RationalBeat(1), ctxIsons[0].DurationBeats);
        Assert.Equal(108.0, ctxIsons[1].TempoBpm, 6);
        Assert.Equal(new RationalBeat(1), ctxIsons[1].StartBeat);
        Assert.Equal(new RationalBeat(1), ctxIsons[1].DurationBeats);
    }

    [Fact]
    public void Options_overrides_MixedDocumentFixture_and_error_cases_behave_as_specified()
    {
        var interpreter = new MinimalScoreInterpreter(Catalog);

        // MixedDocumentFixture compiles both sections independently
        var mixed = MixedDocumentFixture.Create();
        var mixedSnap = new DocumentSnapshot(mixed, new DocumentRevision(3));
        var sec1 = new MusicSectionId("sec_chant_1");
        var sec2 = new MusicSectionId("sec_chant_2");

        var r1 = interpreter.Compile(mixedSnap, sec1);
        var r2 = interpreter.Compile(mixedSnap, sec2);
        Assert.True(r1.IsSuccess);
        Assert.True(r2.IsSuccess);
        Assert.Equal(new DocumentRevision(3), r1.Value.Revision);
        Assert.Equal(new DocumentRevision(3), r2.Value.Revision);

        // Section 2 has SectionStart MusicContextNode at beat 0; overrides should take precedence
        var overridden = interpreter.Compile(
            mixedSnap,
            sec2,
            new ScoreInterpretationOptions(
                UseMinimalProfile: true,
                ReferenceA4Hz: 432.0,
                InitialPitchOverride: PitchDescriptor.Di,
                TempoBpmOverride: 100.0));
        Assert.True(overridden.IsSuccess);
        var firstMelody = overridden.Value.Events.First(static e => e.Voice == PerformanceVoice.Melody);
        Assert.Equal(FreqOf("Di", 0, 432.0), firstMelody.FrequencyHz, 6);
        Assert.Equal(100.0, firstMelody.TempoBpm, 6);

        // Error cases
        Assert.Equal(
            DiagnosticCodes.PlaybackUnsupportedProfile,
            interpreter.Compile(mixedSnap, sec1, new ScoreInterpretationOptions(UseMinimalProfile: false)).Error.Code);

        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidOptions,
            interpreter.Compile(mixedSnap, sec1, new ScoreInterpretationOptions(ReferenceA4Hz: 0)).Error.Code);

        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidOptions,
            interpreter.Compile(mixedSnap, sec1, new ScoreInterpretationOptions(TempoBpmOverride: -10)).Error.Code);

        Assert.Equal(
            DiagnosticCodes.RefMissingMusicSection,
            interpreter.Compile(mixedSnap, new MusicSectionId("sec_missing")).Error.Code);

        Assert.Equal(
            DiagnosticCodes.PlaybackInvalidPitch,
            interpreter.Compile(mixedSnap, sec1, new ScoreInterpretationOptions(InitialPitchOverride: new PitchDescriptor("Bogus"))).Error.Code);

        // Empty section succeeds cleanly
        var emptyDoc = BookDocument.CreateEmpty();
        var emptyRes = interpreter.Compile(DocumentSnapshot.CreateInitial(emptyDoc), emptyDoc.MusicSections[0].Id);
        Assert.True(emptyRes.IsSuccess);
        Assert.Empty(emptyRes.Value.Events);
        Assert.Equal(RationalBeat.Zero, emptyRes.Value.TotalDurationBeats);
    }
}
