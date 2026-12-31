using System.Diagnostics;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.UnitTests.Catalog;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class PlaybackCoverageAndSeekTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private static readonly MusicSectionId SecId = new("sec_s095");

    private static (BookDocument Document, MusicSectionId SectionId) CreateDoc(
        PitchDescriptor? initialPitch = null,
        ScaleProfileRef? scaleProfile = null,
        IsonPolicy? isonPolicy = null,
        double tempoBpm = 72.0,
        params InlineNode[] inlines)
    {
        var section = new MusicSection(
            SecId,
            "S09.5 Test Chant",
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicByz72,
            tempoBpm,
            isonPolicy ?? new IsonPolicy(isEnabled: false, initialIsonPitch: null, allowImplicitStart: false),
            DocumentStyles.BuiltinMusicStyleId,
            FontProfileId.DefaultEzPsaltica);

        var para = new FlowParagraph(
            new BlockId("blk_s095"),
            DocumentStyles.BuiltinParagraphStyleId,
            inlines: [.. inlines]);

        var doc = new BookDocument(
            BookDocument.CurrentSchemaVersion,
            new DocumentId("doc_s095_test"),
            new DocumentMetadata("S09.5 Playback Coverage and Seek Test"),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
            [section],
            [para]);

        return (doc, SecId);
    }

    private static NeumeCluster Cluster(
        string id,
        string baseSignId,
        IsonChange? isonChange = null,
        params SignComponent[] components)
        => new(
            new InlineId(id),
            SecId,
            new SignId(baseSignId),
            components: [.. components],
            isonChange: isonChange);

    private static SignComponent Comp(string id, string signId, AnchorRole anchor = AnchorRole.Above, int? addedBeats = null)
        => new(new ComponentId(id), new SignId(signId), SemanticRole.AttachedComponent, anchor, addedBeats: addedBeats);

    private static void AssertTimelinesEquivalent(PerformanceTimeline expected, PerformanceTimeline actual)
    {
        Assert.Equal(expected.Revision, actual.Revision);
        Assert.Equal(expected.MusicSectionId, actual.MusicSectionId);
        Assert.Equal(expected.Events.Length, actual.Events.Length);

        for (var i = 0; i < expected.Events.Length; i++)
        {
            var e = expected.Events[i];
            var a = actual.Events[i];
            Assert.Equal(e.SourceNodeId, a.SourceNodeId);
            Assert.Equal(e.EventIndex, a.EventIndex);
            Assert.Equal(e.Voice, a.Voice);
            Assert.Equal(e.StartBeat, a.StartBeat);
            Assert.Equal(e.DurationBeats, a.DurationBeats);
            Assert.Equal(e.FrequencyHz, a.FrequencyHz, 9);
            Assert.Equal(e.Intensity, a.Intensity, 9);
            Assert.Equal(e.TempoBpm, a.TempoBpm, 9);
        }
    }

    private static void AssertPlayFromMatchesFullContext(
        PerformanceTimeline full,
        InlineId startNodeId)
    {
        var seekResult = full.PlayFrom(startNodeId);
        Assert.True(seekResult.IsSuccess, seekResult.IsFailure ? seekResult.Error.Message : null);

        var seek = seekResult.Value;
        Assert.True(seek.Events.Length > 0);
        Assert.Equal(RationalBeat.Zero, seek.Events[0].StartBeat);

        var startBeat = full.Events
            .Where(e => e.SourceNodeId == startNodeId)
            .Min(e => e.StartBeat);

        var expectedMelody = full.Events
            .Where(e => e.Voice == PerformanceVoice.Melody && e.StartBeat >= startBeat)
            .ToArray();
        var actualMelody = seek.Events
            .Where(e => e.Voice == PerformanceVoice.Melody)
            .ToArray();

        Assert.Equal(expectedMelody.Length, actualMelody.Length);
        for (var i = 0; i < expectedMelody.Length; i++)
        {
            Assert.Equal(expectedMelody[i].SourceNodeId, actualMelody[i].SourceNodeId);
            Assert.Equal(expectedMelody[i].StartBeat - startBeat, actualMelody[i].StartBeat);
            Assert.Equal(expectedMelody[i].DurationBeats, actualMelody[i].DurationBeats);
            Assert.Equal(expectedMelody[i].FrequencyHz, actualMelody[i].FrequencyHz, 9);
        }

        // Check active ison frequency immediately at startBeat matches full context.
        var fullIsonAtStart = full.Events
            .FirstOrDefault(e => e.Voice == PerformanceVoice.Ison && e.StartBeat <= startBeat && e.EndBeat > startBeat);
        var seekIsonAtStart = seek.Events
            .FirstOrDefault(e => e.Voice == PerformanceVoice.Ison && e.StartBeat == RationalBeat.Zero);

        if (fullIsonAtStart is null)
        {
            Assert.Null(seekIsonAtStart);
        }
        else
        {
            Assert.NotNull(seekIsonAtStart);
            Assert.Equal(fullIsonAtStart.FrequencyHz, seekIsonAtStart.FrequencyHz, 9);
            Assert.Equal(fullIsonAtStart.EndBeat - startBeat, seekIsonAtStart.DurationBeats);
        }
    }

    [Fact]
    public void Coverage_report_has_exact_totals_categories_and_zero_PlannedS09()
    {
        var report = PlaybackCoverageReporter.Build(Catalog);

        Assert.Equal("byzwrite-modern-byzantine", report.CatalogId);
        Assert.Equal("1.0.0", report.CatalogVersion);
        Assert.Equal(190, report.TotalSigns);
        Assert.Equal(49, report.EditableCount);
        Assert.Equal(28, report.MinimalSupportedCount);
        Assert.Equal(91, report.ExtendedSupportedCount);
        Assert.Equal(10, report.OrnamentalNoOpCount);
        Assert.Equal(9, report.NotApplicableCount);
        Assert.Equal(80, report.PendingAuthorEvidenceCount);
        Assert.Equal(0, report.UnsupportedCount);
        Assert.Equal(19, report.EditableUninterpretedInMinimalCount);
        Assert.Equal(0, report.EditableUninterpretedInExtendedCount);
        Assert.Equal(report.TotalSigns, report.ExtendedSupportedCount + report.OrnamentalNoOpCount + report.NotApplicableCount + report.PendingAuthorEvidenceCount + report.UnsupportedCount);
        Assert.DoesNotContain(Catalog.Signs, static s => s.Status.Playback == PlaybackSupportStatus.PlannedS09);
        Assert.All(report.Signs, static s => Assert.True(s.IsSavableInPackage));

        Assert.Equal(10, report.Categories.Length);
        var byCat = report.Categories.ToDictionary(static c => c.Category);

        Assert.Equal((10, 10, 10, 10, 0, 0, 0), ToTuple(byCat[SignCategory.IntervalBase]));
        Assert.Equal((56, 6, 6, 21, 0, 0, 35), ToTuple(byCat[SignCategory.IntervalCompound]));
        Assert.Equal((18, 7, 4, 11, 0, 0, 7), ToTuple(byCat[SignCategory.TimeSign]));
        Assert.Equal((14, 5, 0, 0, 10, 0, 4), ToTuple(byCat[SignCategory.QualitySign]));
        Assert.Equal((18, 4, 0, 12, 0, 0, 6), ToTuple(byCat[SignCategory.Fthora]));
        Assert.Equal((10, 0, 0, 6, 0, 0, 4), ToTuple(byCat[SignCategory.Accidental]));
        Assert.Equal((38, 7, 0, 20, 0, 2, 16), ToTuple(byCat[SignCategory.Martyria]));
        Assert.Equal((12, 8, 8, 11, 0, 0, 1), ToTuple(byCat[SignCategory.IsonIndicator]));
        Assert.Equal((7, 2, 0, 0, 0, 7, 0), ToTuple(byCat[SignCategory.MeasureAndBreath]));
        Assert.Equal((7, 0, 0, 0, 0, 0, 7), ToTuple(byCat[SignCategory.TempoSign]));

        static (int Total, int Editable, int Minimal, int Extended, int Ornamental, int Na, int Pending) ToTuple(CategoryCoverageSummary s)
            => (s.TotalSigns, s.EditableCount, s.MinimalSupportedCount, s.ExtendedSupportedCount, s.OrnamentalNoOpCount, s.NotApplicableCount, s.PendingAuthorEvidenceCount);
    }

    [Fact]
    public void Oligon_kentemata_hypsili_sings_hypsili_then_kentemata_with_plain_and_gorgon_splits()
    {
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        // Plain: prev (1), hypsili +4 (1), kentemata +1 (1).
        var (plainDoc, secId) = CreateDoc(
            initialPitch: PitchDescriptor.Pa,
            inlines:
            [
                Cluster("c_prev", "neume.ison"),
                Cluster("c_kh", "neume.oligon_kentemata_hypsili"),
            ]);
        var plainRes = interpreter.Compile(
            DocumentSnapshot.CreateInitial(plainDoc),
            secId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(plainRes.IsSuccess);
        Assert.Empty(plainRes.Value.Diagnostics);
        Assert.Equal(3, plainRes.Value.Events.Length);
        Assert.Equal(RationalBeat.One, plainRes.Value.Events[0].DurationBeats);
        Assert.Equal(RationalBeat.One, plainRes.Value.Events[1].DurationBeats);
        Assert.Equal(RationalBeat.One, plainRes.Value.Events[2].DurationBeats);

        var scale = ScaleProfileRegistry.DiatonicByz72;
        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Pa", 0), 440.0, out var paHz));
        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Ke", 0), 440.0, out var keHz)); // Pa + 4
        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Zo", 0), 440.0, out var zoHz)); // Ke + 1
        Assert.Equal(paHz, plainRes.Value.Events[0].FrequencyHz, 6);
        Assert.Equal(keHz, plainRes.Value.Events[1].FrequencyHz, 6);
        Assert.Equal(zoHz, plainRes.Value.Events[2].FrequencyHz, 6);

        // With gorgon: prev stays 1 beat, hypsili = 1/2 beat, kentemata = 1/2 beat.
        var (gorgonDoc, _) = CreateDoc(
            initialPitch: PitchDescriptor.Pa,
            inlines:
            [
                Cluster("c_prev", "neume.ison"),
                Cluster("c_kh", "neume.oligon_kentemata_hypsili", components: Comp("g1", "time.gorgon", AnchorRole.Above)),
            ]);
        var gorgonRes = interpreter.Compile(
            DocumentSnapshot.CreateInitial(gorgonDoc),
            secId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(gorgonRes.IsSuccess);
        Assert.Empty(gorgonRes.Value.Diagnostics);
        Assert.Equal(3, gorgonRes.Value.Events.Length);
        Assert.Equal(RationalBeat.One, gorgonRes.Value.Events[0].DurationBeats);
        Assert.Equal(new RationalBeat(1, 2), gorgonRes.Value.Events[1].DurationBeats);
        Assert.Equal(new RationalBeat(1, 2), gorgonRes.Value.Events[2].DurationBeats);
        Assert.Equal(new RationalBeat(2, 1), gorgonRes.Value.TotalDurationBeats);
    }

    [Fact]
    public void Coverage_report_matches_actual_ExtendedScoreInterpreter_behavior_for_all_113_signs()
    {
        var report = PlaybackCoverageReporter.Build(Catalog);
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        foreach (var entry in Catalog.Signs)
        {
            var coverage = report.Signs.Single(s => s.SignId == entry.SignId);
            InlineNode[] inlines = BuildMinimalValidUsage(entry);
            var (doc, secId) = CreateDoc(
                initialPitch: PitchDescriptor.Pa,
                scaleProfile: ScaleProfileRef.DiatonicByz72,
                isonPolicy: new IsonPolicy(isEnabled: false, initialIsonPitch: null, allowImplicitStart: false),
                tempoBpm: 72.0,
                inlines: inlines);

            var res = interpreter.Compile(
                DocumentSnapshot.CreateInitial(doc),
                secId,
                new ScoreInterpretationOptions(UseMinimalProfile: false));
            Assert.True(res.IsSuccess, $"Compile failed for '{entry.SignId.Value}': {(res.IsFailure ? res.Error.Message : "")}");

            var unsupported = res.Value.Diagnostics
                .Where(static d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign)
                .ToArray();

            if (coverage.ExtendedPlayback == PlaybackCoverageClassification.PendingAuthorEvidence)
            {
                Assert.True(unsupported.Length >= 1, $"Expected PLAYBACK_UNSUPPORTED_SIGN for pending sign '{entry.SignId.Value}'.");
            }
            else
            {
                Assert.True(
                    unsupported.Length == 0,
                    $"Unexpected PLAYBACK_UNSUPPORTED_SIGN for '{entry.SignId.Value}' ({coverage.ExtendedPlayback}): {string.Join("; ", unsupported.Select(d => d.Message))}");
            }
        }
    }

    [Fact]
    public void Quality_signs_FX_SEM_13_are_noops_in_extended_and_warn_when_ReportUnsupported_or_minimal()
    {
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        var (bareDoc, secId) = CreateDoc(
            initialPitch: PitchDescriptor.Pa,
            inlines:
            [
                Cluster("c1", "neume.oligon"),
                Cluster("c2", "neume.apostrophos"),
            ]);
        var bareRes = interpreter.Compile(
            DocumentSnapshot.CreateInitial(bareDoc),
            secId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(bareRes.IsSuccess);
        Assert.Empty(bareRes.Value.Diagnostics);

        foreach (var qualitySignId in ExtendedContextRules.ApprovedQualitySignIds)
        {
            var anchor = Catalog.GetSign(qualitySignId)!.AllowedAnchorRoles.FirstOrDefault(AnchorRole.Below);
            var (doc, _) = CreateDoc(
                initialPitch: PitchDescriptor.Pa,
                inlines:
                [
                    Cluster("c1", "neume.oligon", components: Comp("cmp1", qualitySignId.Value, anchor)),
                    Cluster("c2", "neume.apostrophos"),
                ]);
            var snap = DocumentSnapshot.CreateInitial(doc);

            // Default extended profile: silent no-op, identical timeline, zero diagnostics.
            var extRes = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
            Assert.True(extRes.IsSuccess);
            Assert.Empty(extRes.Value.Diagnostics);
            AssertTimelinesEquivalent(bareRes.Value, extRes.Value);

            // ReportUnsupported policy: emits PLAYBACK_UNSUPPORTED_SIGN.
            var reportRes = interpreter.Compile(
                snap,
                secId,
                new ScoreInterpretationOptions(UseMinimalProfile: false, QualityPolicy: QualityPlaybackPolicy.ReportUnsupported));
            Assert.True(reportRes.IsSuccess);
            Assert.Contains(reportRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);

            // Minimal profile: still emits PLAYBACK_UNSUPPORTED_SIGN for S08.1 parity.
            var minRes = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: true));
            Assert.True(minRes.IsSuccess);
            Assert.Contains(minRes.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
        }
    }

    [Fact]
    public void Extended_ison_indicators_map_to_expected_octaves_frequencies_and_PlayFrom_recovery()
    {
        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var scale = ScaleProfileRegistry.DiatonicByz72;

        var (doc, secId) = CreateDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            inlines:
            [
                Cluster("c1", "neume.ison", components: Comp("i1", "ison.low_di", AnchorRole.Ison)),
                Cluster("c2", "neume.oligon"),
                Cluster("c3", "neume.ison", components: Comp("i2", "ison.low_ke", AnchorRole.Ison)),
                Cluster("c4", "neume.oligon"),
                Cluster("c5", "neume.ison", components: Comp("i3", "ison.high_zo", AnchorRole.Ison)),
                Cluster("c6", "neume.apostrophos"),
            ]);
        var snap = DocumentSnapshot.CreateInitial(doc);

        var res = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Diagnostics);

        var isons = res.Value.Events.Where(e => e.Voice == PerformanceVoice.Ison).ToArray();
        Assert.Equal(3, isons.Length);

        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Di", -1), 440.0, out var lowDiHz));
        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Ke", -1), 440.0, out var lowKeHz));
        Assert.True(scale.TryGetFrequencyHz(new PitchDescriptor("Zo", +1), 440.0, out var highZoHz));

        Assert.Equal(lowDiHz, isons[0].FrequencyHz, 6);
        Assert.Equal(lowKeHz, isons[1].FrequencyHz, 6);
        Assert.Equal(highZoHz, isons[2].FrequencyHz, 6);

        AssertPlayFromMatchesFullContext(res.Value, new InlineId("c2"));
        AssertPlayFromMatchesFullContext(res.Value, new InlineId("c4"));
        AssertPlayFromMatchesFullContext(res.Value, new InlineId("c6"));

        // Minimal profile still warns for extended isons.
        var minRes = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: true));
        Assert.True(minRes.IsSuccess);
        Assert.Equal(3, minRes.Value.Diagnostics.Count(d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign));
    }

    [Fact]
    public void PlayFrom_matches_full_context_across_combined_multi_family_score()
    {
        var interpreter = new ExtendedScoreInterpreter(Catalog);
        var (doc, secId) = CreateDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            tempoBpm: 72.0,
            inlines:
            [
                new MartyriaNode(new InlineId("m0"), SecId, new SignId("martyria.di_note"), null, PitchDescriptor.Di, MartyriaRole.SectionOpening, DocumentStyles.BuiltinMusicStyleId),
                Cluster("c1", "neume.ison", components: Comp("q1", "quality.psifiston", AnchorRole.Below)),
                Cluster("c2", "neume.oligon", components: Comp("f1", "fthora.chromatic_hard_di", AnchorRole.Above)),
                Cluster("c3", "neume.apostrophos", components: Comp("a1", "accidental.diesis", AnchorRole.Above)),
                Cluster("c4", "neume.oligon", components: Comp("t1", "time.klasma", AnchorRole.Above)),
                Cluster("c5", "neume.apostrophos", components: Comp("t2", "time.gorgon", AnchorRole.Above)),
                Cluster("c6", "neume.hyporrhoe", components: Comp("t3", "time.gorgon", AnchorRole.Above)),
                Cluster("c7", "neume.ison", components: Comp("f2", "fthora.diatonic_pa", AnchorRole.Above)), // Parallagi
                Cluster("c8", "neume.oligon", isonChange: IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa"))),
                Cluster("c9", "neume.oligon_kentemata_above", components: Comp("t4", "time.argon", AnchorRole.Above)),
                Cluster("c10", "neume.ison", components: Comp("t5", "time.korona", AnchorRole.Above, addedBeats: 2)),
                new MartyriaNode(new InlineId("m1"), SecId, new SignId("martyria.pa_note"), null, PitchDescriptor.Pa, MartyriaRole.ScaleReset, DocumentStyles.BuiltinMusicStyleId),
                Cluster("c11", "neume.oligon_hypsili_left"),
                Cluster("c12", "neume.apostrophos_double", components: Comp("i_ext", "ison.low_di", AnchorRole.Ison)),
                Cluster("c13", "neume.ison", components: Comp("q2", "quality.vareia", AnchorRole.Left)),
                Cluster("c14", "neume.oligon", components: Comp("t6", "time.digorgon", AnchorRole.Above)),
                Cluster("c15", "neume.apostrophos"),
            ]);

        var res = interpreter.Compile(
            DocumentSnapshot.CreateInitial(doc),
            secId,
            new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(res.IsSuccess);
        Assert.DoesNotContain(res.Value.Diagnostics, d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);

        foreach (var id in new[] { "c1", "c2", "c3", "c4", "c5", "c6", "c7", "c8", "c9", "c10", "c11", "c12", "c13", "c14", "c15" })
        {
            AssertPlayFromMatchesFullContext(res.Value, new InlineId(id));
        }
    }

    [Fact]
    public void Coverage_markdown_report_file_matches_PlaybackCoverageReporter()
    {
        var report = PlaybackCoverageReporter.Build(Catalog);
        var expectedMarkdown = PlaybackCoverageReporter.FormatMarkdown(report);
        var docPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "playback-coverage.md"));

        if (!File.Exists(docPath))
        {
            // During first generation before docs are written, assert formatter produces valid sections.
            Assert.Contains("## 1. Summary Totals", expectedMarkdown, StringComparison.Ordinal);
            Assert.Contains("## 2. Coverage by Category", expectedMarkdown, StringComparison.Ordinal);
            Assert.Contains("## 3. Ornamental Signs (No Playback Effect)", expectedMarkdown, StringComparison.Ordinal);
            Assert.Contains("## 4. Pending Author Evidence", expectedMarkdown, StringComparison.Ordinal);
            return;
        }

        var actualMarkdown = File.ReadAllText(docPath).ReplaceLineEndings("\n");
        Assert.Equal(expectedMarkdown.ReplaceLineEndings("\n"), actualMarkdown);
    }

    [Fact]
    public void Large_2500_cluster_extended_section_seek_matches_full_context()
    {
        const int clusterCount = 2500;
        var inlines = new InlineNode[clusterCount];
        for (var i = 0; i < clusterCount; i++)
        {
            var id = $"n{i}";
            if (i % 50 == 0)
            {
                var fthora = (i / 50) % 2 == 0 ? "fthora.chromatic_hard_di" : "fthora.diatonic_di";
                inlines[i] = Cluster(id, "neume.ison", components: Comp($"fc{i}", fthora, AnchorRole.Above));
            }
            else if (i % 35 == 0)
            {
                inlines[i] = Cluster(id, "neume.oligon", isonChange: IsonChange.Set(i % 70 == 0 ? PitchDescriptor.Pa : PitchDescriptor.Di));
            }
            else if (i % 17 == 0)
            {
                inlines[i] = Cluster(id, "neume.hyporrhoe", components: Comp($"gc{i}", "time.gorgon", AnchorRole.Above));
            }
            else if (i % 11 == 0)
            {
                inlines[i] = Cluster(id, "neume.oligon", components: Comp($"ac{i}", "accidental.diesis", AnchorRole.Above));
            }
            else if (i % 7 == 0)
            {
                inlines[i] = Cluster(id, "neume.apostrophos", components: Comp($"qc{i}", "quality.psifiston", AnchorRole.Below));
            }
            else
            {
                inlines[i] = Cluster(id, i % 2 == 0 ? "neume.oligon" : "neume.apostrophos");
            }
        }

        var (doc, secId) = CreateDoc(
            initialPitch: PitchDescriptor.Di,
            scaleProfile: ScaleProfileRef.DiatonicByz72,
            isonPolicy: new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
            tempoBpm: 72.0,
            inlines: inlines);

        var snap = DocumentSnapshot.CreateInitial(doc);
        var interpreter = new ExtendedScoreInterpreter(Catalog);

        // Warm-up
        var warmRes = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        Assert.True(warmRes.IsSuccess);

        var sw = Stopwatch.StartNew();
        var fullRes = interpreter.Compile(snap, secId, new ScoreInterpretationOptions(UseMinimalProfile: false));
        sw.Stop();
        Assert.True(fullRes.IsSuccess);
        Assert.True(fullRes.Value.Events.Length > clusterCount);

        // Seek equivalence at early, mid, and late positions.
        AssertPlayFromMatchesFullContext(fullRes.Value, new InlineId("n100"));
        AssertPlayFromMatchesFullContext(fullRes.Value, new InlineId("n1250"));
        AssertPlayFromMatchesFullContext(fullRes.Value, new InlineId("n2490"));
        Assert.True(sw.ElapsedMilliseconds < 2000, $"Unexpectedly slow 2500-cluster compile: {sw.ElapsedMilliseconds} ms.");
    }

    private static InlineNode[] BuildMinimalValidUsage(CatalogSignEntry entry)
    {
        if (entry.Category == SignCategory.Martyria)
        {
            if (entry.SemanticRole == SemanticRole.MartyriaComponent)
            {
                return
                [
                    new MartyriaNode(
                        new InlineId("m_test"),
                        SecId,
                        new SignId("martyria.ni_note"),
                        entry.SignId,
                        PitchDescriptor.Ni,
                        MartyriaRole.Verification,
                        DocumentStyles.BuiltinMusicStyleId),
                    Cluster("c1", "neume.ison"),
                ];
            }

            return
            [
                new MartyriaNode(
                    new InlineId("m_test"),
                    SecId,
                    entry.SignId,
                    null,
                    PitchDescriptor.Ni,
                    MartyriaRole.Verification,
                    DocumentStyles.BuiltinMusicStyleId),
                Cluster("c1", "neume.ison"),
            ];
        }

        if (entry.Compatibility.CanBeClusterBase && !entry.Compatibility.CanBeComponent)
        {
            return [Cluster("c_prev", "neume.ison"), Cluster("c1", entry.SignId.Value), Cluster("c_next1", "neume.ison"), Cluster("c_next2", "neume.ison")];
        }

        var anchor = entry.AllowedAnchorRoles.Length > 0 ? entry.AllowedAnchorRoles[0] : AnchorRole.Above;
        return
        [
            Cluster("c_prev", "neume.ison"),
            Cluster("c1", "neume.oligon", components: Comp("cmp1", entry.SignId.Value, anchor)),
            Cluster("c_next1", "neume.ison"),
            Cluster("c_next2", "neume.ison"),
        ];
    }
}
