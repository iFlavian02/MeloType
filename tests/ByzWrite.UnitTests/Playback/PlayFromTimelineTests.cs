using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class PlayFromTimelineTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static double FreqOf(string stepName, int octaveOffset = 0, double referenceA4Hz = 440.0)
    {
        Assert.True(MinimalPlaybackProfile.TryToAbsoluteStep(new PitchDescriptor(stepName, octaveOffset), out var absStep));
        return MinimalPlaybackProfile.GetFrequencyHz(absStep, referenceA4Hz);
    }

    private static (BookDocument Document, MusicSectionId SectionId) CreateDocument(
        PitchDescriptor? initialPitch = null,
        IsonPolicy? isonPolicy = null,
        double tempoBpm = 72.0,
        params DocumentBlock[] blocks)
    {
        var sectionId = new MusicSectionId("sec_playfrom_test");
        var section = new MusicSection(
            sectionId,
            "PlayFrom Chant",
            initialPitch ?? PitchDescriptor.Pa,
            ScaleProfileRef.DiatonicDefault,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: true, initialIsonPitch: null, allowImplicitStart: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_playfrom_test"),
            new DocumentMetadata("PlayFrom Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [.. blocks]);

        return (doc, sectionId);
    }

    [Fact]
    public void PlayFrom_matches_full_playback_pitch_timings_and_sustained_ison_set_many_neumes_earlier()
    {
        var secId = new MusicSectionId("sec_playfrom_test");

        var c1 = new NeumeCluster(
            new InlineId("c1"),
            secId,
            new SignId("neume.ison"),
            isonChange: IsonChange.Set(PitchDescriptor.Ni));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));
        var c3 = new NeumeCluster(
            new InlineId("c3"),
            secId,
            new SignId("neume.oligon"),
            components: [new SignComponent(new ComponentId("cmp_klasma"), new SignId("time.klasma"), SemanticRole.AttachedComponent, AnchorRole.Above)]);
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.oligon_kentima_below"));
        var c5 = new NeumeCluster(new InlineId("c5"), secId, new SignId("neume.oligon"));
        var c6 = new NeumeCluster(new InlineId("c6"), secId, new SignId("neume.oligon"));
        var c7 = new NeumeCluster(new InlineId("c7"), secId, new SignId("neume.apostrophos"));
        var c8 = new NeumeCluster(
            new InlineId("c8"),
            secId,
            new SignId("neume.apostrophos"),
            components: [new SignComponent(new ComponentId("cmp_gorgon"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]);
        var tempoChange = new MusicContextNode(
            new InlineId("ctx_tempo"),
            secId,
            MusicContextChangeKind.TempoChange,
            tempoBpm: 96.0);
        // Target cluster: 8 neumes after ison was set on c1, inside a second paragraph after free text.
        var c9 = new NeumeCluster(
            new InlineId("c9"),
            secId,
            new SignId("neume.oligon"),
            components: [new SignComponent(new ComponentId("cmp_hapli"), new SignId("time.hapli"), SemanticRole.AttachedComponent, AnchorRole.Below)]);
        var c10 = new NeumeCluster(new InlineId("c10"), secId, new SignId("neume.petaste"));
        var c11 = new NeumeCluster(
            new InlineId("c11"),
            secId,
            new SignId("neume.ison"),
            isonChange: IsonChange.Set(PitchDescriptor.Pa));
        var c12 = new NeumeCluster(new InlineId("c12"), secId, new SignId("neume.oligon"));

        var p1 = new FlowParagraph(
            new BlockId("blk_p1"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [c1, c2, c3, c4, c5, tempoChange, c6, new TextRun(new InlineId("txt_mid"), " — ", DocumentStyles.BuiltinTextStyleId), c7, c8]);
        var p2 = new FlowParagraph(
            new BlockId("blk_p2"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [c9, c10, c11, c12]);

        var (doc, _) = CreateDocument(tempoBpm: 72.0, blocks: [p1, p2]);
        var interpreter = new MinimalScoreInterpreter(Catalog);
        var fullResult = interpreter.Compile(DocumentSnapshot.CreateInitial(doc), secId);
        Assert.True(fullResult.IsSuccess);
        var full = fullResult.Value;

        var sliceResult = full.PlayFrom(c9.Id);
        Assert.True(sliceResult.IsSuccess);
        var sliced = sliceResult.Value;

        Assert.Equal(full.Revision, sliced.Revision);
        Assert.Equal(full.MusicSectionId, sliced.MusicSectionId);

        var startBeat = full.Events.First(ev => ev.SourceNodeId == c9.Id).StartBeat;
        Assert.True(startBeat > RationalBeat.Zero);

        // Sequential EventIndex invariant.
        for (var i = 0; i < sliced.Events.Length; i++)
        {
            Assert.Equal(i, sliced.Events[i].EventIndex);
        }

        // Exact melody equivalence.
        var fullMelody = full.Events.Where(ev => ev.Voice == PerformanceVoice.Melody && ev.StartBeat >= startBeat).ToList();
        var slicedMelody = sliced.Events.Where(ev => ev.Voice == PerformanceVoice.Melody).ToList();
        Assert.Equal(fullMelody.Count, slicedMelody.Count);
        Assert.Equal(c9.Id, slicedMelody[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, slicedMelody[0].StartBeat);

        for (var i = 0; i < fullMelody.Count; i++)
        {
            Assert.Equal(fullMelody[i].SourceNodeId, slicedMelody[i].SourceNodeId);
            Assert.Equal(fullMelody[i].StartBeat - startBeat, slicedMelody[i].StartBeat);
            Assert.Equal(fullMelody[i].DurationBeats, slicedMelody[i].DurationBeats);
            Assert.Equal(fullMelody[i].FrequencyHz, slicedMelody[i].FrequencyHz, 9);
            Assert.Equal(fullMelody[i].Intensity, slicedMelody[i].Intensity, 9);
            Assert.Equal(fullMelody[i].TempoBpm, slicedMelody[i].TempoBpm, 9);
        }

        // Sustained ison from c1 recovered immediately at beat 0 with remaining duration until c11.
        var fullPriorIson = full.Events.Single(ev => ev.Voice == PerformanceVoice.Ison && ev.StartBeat < startBeat && ev.EndBeat > startBeat);
        var fullLaterIson = full.Events.Single(ev => ev.Voice == PerformanceVoice.Ison && ev.StartBeat >= startBeat);
        var slicedIsons = sliced.Events.Where(ev => ev.Voice == PerformanceVoice.Ison).ToList();

        Assert.Equal(2, slicedIsons.Count);
        Assert.Equal(c1.Id, slicedIsons[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, slicedIsons[0].StartBeat);
        Assert.Equal(fullPriorIson.EndBeat - startBeat, slicedIsons[0].DurationBeats);
        Assert.Equal(FreqOf("Ni"), slicedIsons[0].FrequencyHz, 9);
        Assert.Equal(96.0, slicedIsons[0].TempoBpm, 9);

        Assert.Equal(c11.Id, slicedIsons[1].SourceNodeId);
        Assert.Equal(fullLaterIson.StartBeat - startBeat, slicedIsons[1].StartBeat);
        Assert.Equal(fullLaterIson.DurationBeats, slicedIsons[1].DurationBeats);
        Assert.Equal(FreqOf("Pa"), slicedIsons[1].FrequencyHz, 9);

        // Sample-map parity at frame 0.
        var map = TimelineSampleMap.Create(sliced, sampleRateHz: 48000).Value;
        var pos0 = map.ResolveAtSample(0, PlaybackState.Playing);
        Assert.Equal(c9.Id, pos0.ActiveSourceNodeId);
        Assert.Equal(fullMelody[0].FrequencyHz, pos0.ActiveMelodyFrequencyHz!.Value, 9);
        Assert.Equal(FreqOf("Ni"), pos0.ActiveIsonFrequencyHz!.Value, 9);

        // Synthesized PCM emits sustained ison immediately at frame 0 even when melody is muted.
        var synth = new TwoVoicePcmSynthesizer();
        var streamResult = synth.CreatePcmStream(
            sliced,
            new SynthesisOptions(SampleRateHz: 48000, Channels: 1),
            new VoiceMixSettings(MelodyVolume: 0.0, IsonVolume: 0.8, MasterGain: 1.0));
        Assert.True(streamResult.IsSuccess);
        using var stream = streamResult.Value;
        var buf = new float[2048];
        var read = stream.ReadFrames(buf);
        Assert.Equal(2048, read);
        Assert.Contains(buf, static s => Math.Abs(s) > 1e-4f);
    }

    [Fact]
    public void PlayFrom_handles_multi_event_consecutive_and_simultaneous_clusters_deterministically()
    {
        var secId = new MusicSectionId("sec_playfrom_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"), isonChange: IsonChange.Set(PitchDescriptor.Ni));
        var c2 = new NeumeCluster(
            new InlineId("c2"),
            secId,
            new SignId("neume.hyporrhoe"),
            components: [new SignComponent(new ComponentId("cmp_g"), new SignId("time.gorgon"), SemanticRole.AttachedComponent, AnchorRole.Above)]);
        var c3 = new NeumeCluster(
            new InlineId("c3"),
            secId,
            new SignId("neume.oligon_kentemata_below"),
            isonChange: IsonChange.Set(PitchDescriptor.Ga));
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.petaste"));

        var p1 = new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2, c3, c4]);
        var (doc, _) = CreateDocument(blocks: [p1]);

        var full = new MinimalScoreInterpreter(Catalog).Compile(DocumentSnapshot.CreateInitial(doc), secId).Value;

        // 1) Consecutive multi-event cluster with active prior ison.
        var fromC2 = full.PlayFrom(c2.Id).Value;
        var c2FullEvents = full.Events.Where(ev => ev.SourceNodeId == c2.Id).ToList();
        Assert.Equal(2, c2FullEvents.Count);
        var c2SliceEvents = fromC2.Events.Where(ev => ev.SourceNodeId == c2.Id).ToList();
        Assert.Equal(2, c2SliceEvents.Count);
        Assert.Equal(RationalBeat.Zero, c2SliceEvents[0].StartBeat);
        Assert.Equal(c2FullEvents[0].DurationBeats, c2SliceEvents[1].StartBeat);
        Assert.Equal(c2FullEvents[0].FrequencyHz, c2SliceEvents[0].FrequencyHz, 9);
        Assert.Equal(c2FullEvents[1].FrequencyHz, c2SliceEvents[1].FrequencyHz, 9);

        var c2IsonAt0 = fromC2.Events.First(ev => ev.Voice == PerformanceVoice.Ison);
        Assert.Equal(RationalBeat.Zero, c2IsonAt0.StartBeat);
        Assert.Equal(FreqOf("Ni"), c2IsonAt0.FrequencyHz, 9);

        // 2) Cluster that simultaneously sets a new ison AND emits two consecutive melody events.
        var fromC3 = full.PlayFrom(c3.Id).Value;
        var c3Isons = fromC3.Events.Where(ev => ev.Voice == PerformanceVoice.Ison).ToList();
        Assert.Single(c3Isons);
        Assert.Equal(c3.Id, c3Isons[0].SourceNodeId);
        Assert.Equal(RationalBeat.Zero, c3Isons[0].StartBeat);
        Assert.Equal(FreqOf("Ga"), c3Isons[0].FrequencyHz, 9);

        var c3Melody = fromC3.Events.Where(ev => ev.Voice == PerformanceVoice.Melody && ev.SourceNodeId == c3.Id).ToList();
        Assert.Equal(2, c3Melody.Count);
        Assert.Equal(RationalBeat.Zero, c3Melody[0].StartBeat);
        Assert.Equal(c3Melody[0].DurationBeats, c3Melody[1].StartBeat);

        // 3) Synthetic timeline with shuffled simultaneous events for deterministic ordering.
        var n1 = new InlineId("sim_n1");
        var n2 = new InlineId("sim_n2");
        var evPriorIson = new PerformanceEvent(n1, 0, PerformanceVoice.Ison, new RationalBeat(0), new RationalBeat(4), 220.0, 0.5, secId, 72.0);
        var evPriorMel = new PerformanceEvent(n1, 1, PerformanceVoice.Melody, new RationalBeat(0), new RationalBeat(2), 261.63, 0.8, secId, 72.0);
        var evTargetMelA = new PerformanceEvent(n2, 2, PerformanceVoice.Melody, new RationalBeat(2), new RationalBeat(1), 293.66, 0.8, secId, 72.0);
        var evTargetMelB = new PerformanceEvent(n2, 3, PerformanceVoice.Melody, new RationalBeat(2), new RationalBeat(1), 329.63, 0.8, secId, 72.0);

        var shuffled = new PerformanceTimeline(
            new DocumentRevision(7),
            secId,
            [evTargetMelB, evPriorMel, evTargetMelA, evPriorIson]);
        var slicedSim = shuffled.PlayFrom(n2).Value;
        Assert.Equal(3, slicedSim.Events.Length);
        Assert.Equal(PerformanceVoice.Melody, slicedSim.Events[0].Voice);
        Assert.Equal(293.66, slicedSim.Events[0].FrequencyHz, 9);
        Assert.Equal(PerformanceVoice.Melody, slicedSim.Events[1].Voice);
        Assert.Equal(329.63, slicedSim.Events[1].FrequencyHz, 9);
        Assert.Equal(PerformanceVoice.Ison, slicedSim.Events[2].Voice);
        Assert.Equal(220.0, slicedSim.Events[2].FrequencyHz, 9);
        Assert.Equal(new RationalBeat(2), slicedSim.Events[2].DurationBeats);
    }

    [Fact]
    public void PlayFrom_respects_ison_policy_initial_ison_stopped_ison_and_context_node_ison()
    {
        var secId = new MusicSectionId("sec_playfrom_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.ison"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.oligon"));
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.oligon"));
        var c4 = new NeumeCluster(new InlineId("c4"), secId, new SignId("neume.petaste"));

        // 1) Initial ison from IsonPolicy active many neumes earlier.
        var (docInitialIson, _) = CreateDocument(
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Ni, allowImplicitStart: false),
            blocks: [new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2, c3, c4])]);
        var fromC4Initial = new MinimalScoreInterpreter(Catalog).Compile(DocumentSnapshot.CreateInitial(docInitialIson), secId).Value
            .PlayFrom(c4.Id).Value;
        var initialIson = Assert.Single(fromC4Initial.Events, ev => ev.Voice == PerformanceVoice.Ison);
        Assert.Equal(RationalBeat.Zero, initialIson.StartBeat);
        Assert.Equal(FreqOf("Ni"), initialIson.FrequencyHz, 9);

        // 2) Ison stopped before target cluster => no ison at beat 0.
        var c2Stop = c2 with { IsonChange = IsonChange.Stop() };
        var (docStoppedIson, _) = CreateDocument(
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Ni, allowImplicitStart: false),
            blocks: [new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2Stop, c3, c4])]);
        var fromC4Stopped = new MinimalScoreInterpreter(Catalog).Compile(DocumentSnapshot.CreateInitial(docStoppedIson), secId).Value
            .PlayFrom(c4.Id).Value;
        Assert.DoesNotContain(fromC4Stopped.Events, ev => ev.Voice == PerformanceVoice.Ison);

        // 3) Ison set by a MusicContextNode immediately before target cluster => recovered at beat 0.
        var ctxIson = new MusicContextNode(
            new InlineId("ctx_ison"),
            secId,
            MusicContextChangeKind.SectionStart,
            isonChange: IsonChange.Set(PitchDescriptor.Di));
        var (docCtxIson, _) = CreateDocument(
            blocks: [new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, c2, ctxIson, c3, c4])]);
        var fromC3Ctx = new MinimalScoreInterpreter(Catalog).Compile(DocumentSnapshot.CreateInitial(docCtxIson), secId).Value
            .PlayFrom(c3.Id).Value;
        var ctxIsonEvent = Assert.Single(fromC3Ctx.Events, ev => ev.Voice == PerformanceVoice.Ison);
        Assert.Equal(RationalBeat.Zero, ctxIsonEvent.StartBeat);
        Assert.Equal(FreqOf("Di"), ctxIsonEvent.FrequencyHz, 9);
    }

    [Fact]
    public void PlayFrom_returns_diagnostic_when_source_node_has_no_playable_events()
    {
        var secId = new MusicSectionId("sec_playfrom_test");
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.oligon"));
        var unsupported = new NeumeCluster(new InlineId("c_unsupported"), secId, new SignId("neume.does_not_exist"));

        var (doc, _) = CreateDocument(
            blocks: [new FlowParagraph(new BlockId("blk_p1"), DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, unsupported])]);
        var fullResult = new MinimalScoreInterpreter(Catalog).Compile(DocumentSnapshot.CreateInitial(doc), secId);
        Assert.True(fullResult.IsSuccess);
        Assert.Contains(fullResult.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);

        var missingUnsupported = fullResult.Value.PlayFrom(unsupported.Id);
        Assert.True(missingUnsupported.IsFailure);
        Assert.Equal(DiagnosticCodes.PlaybackSourceNodeNotFound, missingUnsupported.Error.Code);

        var missingUnknown = fullResult.Value.PlayFrom(new InlineId("missing_id"));
        Assert.True(missingUnknown.IsFailure);
        Assert.Equal(DiagnosticCodes.PlaybackSourceNodeNotFound, missingUnknown.Error.Code);
    }

    [Fact]
    public void EditorSession_PlaybackStartCluster_resolves_caret_forward_and_backward_selections()
    {
        var secId = new MusicSectionId("sec_playfrom_test");
        var blockId = new BlockId("blk_p1");
        var t1 = new TextRun(new InlineId("t1"), "Amen", DocumentStyles.BuiltinTextStyleId);
        var c1 = new NeumeCluster(new InlineId("c1"), secId, new SignId("neume.oligon"));
        var c2 = new NeumeCluster(new InlineId("c2"), secId, new SignId("neume.petaste"));
        var c3 = new NeumeCluster(new InlineId("c3"), secId, new SignId("neume.ison"));
        var (doc, _) = CreateDocument(
            blocks: [new FlowParagraph(blockId, DocumentStyles.BuiltinParagraphStyleId, inlines: [c1, t1, c2, c3])]);

        using var session = new EditorSession(doc, Catalog);

        // Collapsed AtBlockStart before first cluster -> c1.
        session.MoveCaret(CaretPosition.AtBlockStart(blockId));
        Assert.Equal(c1.Id, session.PlaybackStartCluster?.Id);

        // Collapsed after c2 -> c2.
        session.MoveCaret(CaretPosition.AfterInline(blockId, c2.Id));
        Assert.Equal(c2.Id, session.PlaybackStartCluster?.Id);

        // Collapsed right at end of TextRun before c2 -> c2.
        session.MoveCaret(CaretPosition.InText(blockId, t1.Id, 4));
        Assert.Equal(c2.Id, session.PlaybackStartCluster?.Id);

        // Collapsed inside TextRun -> null.
        session.MoveCaret(CaretPosition.InText(blockId, t1.Id, 2));
        Assert.Null(session.PlaybackStartCluster);

        // Forward multi-cluster selection c2..c3 -> picks first (c2).
        session.SetSelection(new DocumentSelection(
            CaretPosition.BeforeInline(blockId, c2.Id),
            CaretPosition.AfterInline(blockId, c3.Id)));
        Assert.Equal(c2.Id, session.PlaybackStartCluster?.Id);

        // Backward multi-cluster selection c3..c2 -> still picks first in document order (c2).
        session.SetSelection(new DocumentSelection(
            CaretPosition.AfterInline(blockId, c3.Id),
            CaretPosition.BeforeInline(blockId, c2.Id)));
        Assert.Equal(c2.Id, session.PlaybackStartCluster?.Id);

        // Text-only range selection -> null (does not fall back outside selection).
        session.SetSelection(new DocumentSelection(
            CaretPosition.InText(blockId, t1.Id, 1),
            CaretPosition.InText(blockId, t1.Id, 3)));
        Assert.Null(session.PlaybackStartCluster);
    }
}
