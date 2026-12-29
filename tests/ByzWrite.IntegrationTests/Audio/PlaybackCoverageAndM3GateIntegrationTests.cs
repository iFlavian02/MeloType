using ByzWrite.Application.Contracts;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Audio;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using ByzWrite.Playback.Synthesis;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Audio;

public sealed class PlaybackCoverageAndM3GateIntegrationTests
{
    private static readonly MusicSectionId SecId = new("sec_m3_gate");

    [Fact]
    public async Task Package_save_reopen_extended_compile_seek_and_synthesis_preserve_pending_and_ornamental_signs()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite-s095-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider();
            var catalogProvider = provider.GetRequiredService<INotationCatalogProvider>();
            var catalogResult = catalogProvider.LoadCatalog();
            Assert.True(catalogResult.IsSuccess);
            var catalog = catalogResult.Value;

            var report = PlaybackCoverageReporter.Build(catalog);
            Assert.Equal(90, report.ExtendedSupportedCount);
            Assert.Equal(10, report.OrnamentalNoOpCount);
            Assert.Equal(6, report.PendingAuthorEvidenceCount);

            var section = new MusicSection(
                SecId,
                "M3 Gate Combined Score",
                PitchDescriptor.Di,
                ScaleProfileRef.DiatonicByz72,
                tempoBpm: 72.0,
                new IsonPolicy(isEnabled: true, initialIsonPitch: PitchDescriptor.Vu, allowImplicitStart: false),
                DocumentStyles.BuiltinMusicStyleId,
                FontProfileId.DefaultEzPsaltica);

            NeumeCluster C(string id, string baseSignId, IsonChange? ison = null, params SignComponent[] comps)
                => new(new InlineId(id), SecId, new SignId(baseSignId), components: [.. comps], isonChange: ison);

            SignComponent K(string id, string signId, AnchorRole anchor = AnchorRole.Above, int? addedBeats = null, SemanticRole role = SemanticRole.AttachedComponent)
                => new(new ComponentId(id), new SignId(signId), role, anchor, addedBeats: addedBeats);

            var para = new FlowParagraph(
                new BlockId("blk_m3"),
                DocumentStyles.BuiltinParagraphStyleId,
                inlines:
                [
                    new MartyriaNode(new InlineId("m0"), SecId, new SignId("martyria.di_note"), null, PitchDescriptor.Di, MartyriaRole.SectionOpening, DocumentStyles.BuiltinMusicStyleId),
                    C("c1", "neume.ison", comps: K("q1", "quality.psifiston", AnchorRole.Below)),
                    C("c2", "neume.ison", comps: K("f_hard", "fthora.chromatic_hard_di", AnchorRole.Above)),
                    C("c3", "neume.apostrophos"),
                    C("c4", "neume.ison", comps: K("kor1", "time.korona", AnchorRole.Above, addedBeats: 2)),
                    C("c5", "neume.ison", comps: K("i_low_di", "ison.low_di", AnchorRole.Ison, role: SemanticRole.IsonIndicator)),
                    // All 6 PendingSpec signs — editable/savable in .psbook, diagnosed on compile.
                    C("p1", "neume.oligon_kentemata_hypsili"),
                    C("p2", "neume.oligon", comps: K("pc_diargon", "time.diargon", AnchorRole.Above)),
                    C("p3", "neume.oligon", comps: K("pc_zygos", "fthora.zygos", AnchorRole.Above)),
                    C("p4", "neume.oligon", comps: K("pc_kliton", "fthora.kliton", AnchorRole.Above)),
                    C("p5", "neume.oligon", comps: K("pc_spathi", "fthora.spathi", AnchorRole.Above)),
                    C("p6", "tempo.agogi"),
                    C("c6", "neume.apostrophos", comps: K("q2", "quality.vareia", AnchorRole.Left)),
                ]);

            var doc = new BookDocument(
                BookDocument.CurrentSchemaVersion,
                new DocumentId("doc_m3_gate"),
                new DocumentMetadata("M3 Gate Book"),
                PageSettings.DefaultA4,
                DocumentStyles.CreateDefault(FontProfileId.DefaultEzPsaltica),
                [section],
                [para]);

            // Validate before saving — pending playback signs must NOT block validation or saving.
            var validation = DocumentValidator.Validate(doc, catalog);
            Assert.DoesNotContain(validation, static d => d.Severity == DiagnosticSeverity.Error);

            var store = provider.GetRequiredService<IProjectStore>();
            var filePath = Path.Combine(tempDir, "m3-gate.psbook");

            var saveRes = await store.SavePackageAsync(filePath, doc, cancellationToken: ct);
            Assert.True(saveRes.IsSuccess, saveRes.IsFailure ? saveRes.Error.Message : null);

            var loadRes = await store.LoadPackageAsync(filePath, ct);
            Assert.True(loadRes.IsSuccess, loadRes.IsFailure ? loadRes.Error.Message : null);
            var reopened = loadRes.Value.Document;

            // Confirm korona addedBeats and all 6 pending signs round-tripped losslessly.
            var reopenedPara = Assert.IsType<FlowParagraph>(reopened.Blocks[0]);
            var reopenedKorona = reopenedPara.Inlines.OfType<NeumeCluster>().Single(c => c.Id == new InlineId("c4"));
            Assert.Equal(2, reopenedKorona.Components[0].AddedBeats);
            Assert.Contains(reopenedPara.Inlines.OfType<NeumeCluster>(), c => c.BaseSignId == new SignId("neume.oligon_kentemata_hypsili"));
            Assert.Contains(reopenedPara.Inlines.OfType<NeumeCluster>(), c => c.BaseSignId == new SignId("tempo.agogi"));

            // Compile reopened document via DI-style IScoreInterpreter (CatalogBackedScoreInterpreter) with extended profile.
            var interpreter = provider.GetRequiredService<IScoreInterpreter>();
            var compileRes = interpreter.Compile(
                DocumentSnapshot.CreateInitial(reopened),
                SecId,
                new ScoreInterpretationOptions(UseMinimalProfile: false));
            Assert.True(compileRes.IsSuccess, compileRes.IsFailure ? compileRes.Error.Message : null);

            var timeline = compileRes.Value;
            var unsupportedDiags = timeline.Diagnostics
                .Where(static d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign)
                .ToArray();
            Assert.Equal(6, unsupportedDiags.Length);
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p1");
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p2");
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p3");
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p4");
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p5");
            Assert.Contains(unsupportedDiags, d => d.SourceId == "p6");

            // Seek after fthora with held physical ison matches full timeline.
            var seekRes = timeline.PlayFrom(new InlineId("c3"));
            Assert.True(seekRes.IsSuccess);
            var fullC3 = timeline.Events.First(e => e.Voice == PerformanceVoice.Melody && e.SourceNodeId == new InlineId("c3"));
            var fullIsonAtC3 = timeline.Events.First(e => e.Voice == PerformanceVoice.Ison && e.StartBeat <= fullC3.StartBeat && e.EndBeat > fullC3.StartBeat);
            var seekC3 = seekRes.Value.Events.First(e => e.Voice == PerformanceVoice.Melody);
            var seekIson = seekRes.Value.Events.First(e => e.Voice == PerformanceVoice.Ison);
            Assert.Equal(fullC3.FrequencyHz, seekC3.FrequencyHz, 6);
            Assert.Equal(fullIsonAtC3.FrequencyHz, seekIson.FrequencyHz, 6);

            // Synthesize two-voice PCM (1 melody + 1 ison voice).
            var synthesizer = new TwoVoicePcmSynthesizer();
            var pcmRes = synthesizer.CreatePcmStream(
                seekRes.Value,
                new SynthesisOptions(SampleRateHz: 48000, Channels: 2),
                new VoiceMixSettings(MelodyVolume: 0.8, IsonVolume: 0.5, MasterGain: 0.25));
            Assert.True(pcmRes.IsSuccess);
            using var pcmStream = pcmRes.Value;
            var buffer = new byte[4096];
            var bytesRead = pcmStream.Read(buffer, 0, buffer.Length);
            Assert.True(bytesRead > 0);
            Assert.Contains(buffer.Take(bytesRead), static b => b != 0);

            // Headless-safe SoundFlow smoke check.
            using var audioOutput = new SoundFlowAudioOutput();
            pcmStream.Position = 0;
            var startRes = await audioOutput.StartAsync(pcmStream, pcmStream.ToAudioDeviceConfig(), ct);
            if (startRes.IsSuccess)
            {
                await Task.Delay(30, ct);
                Assert.True((await audioOutput.StopAsync(ct)).IsSuccess);
            }
            else
            {
                Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, startRes.Error.Code);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
