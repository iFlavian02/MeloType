using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class KoronaDurationPromptTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();
    private static readonly SignId KoronaSignId = new("time.korona");

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }

    private sealed class FakeKoronaPromptService : IKoronaDurationPromptService
    {
        private readonly int? _result;

        public FakeKoronaPromptService(int? result)
        {
            _result = result;
        }

        public KoronaDurationPromptRequest? LastRequest { get; private set; }

        public Task<int?> PromptAddedBeatsAsync(
            KoronaDurationPromptRequest request,
            CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            return Task.FromResult(_result);
        }
    }

    [Fact]
    public void MainViewModel_ApplyNeumeSign_korona_prompts_persists_AddedBeats_and_formats_display_name()
    {
        var prompt = new FakeKoronaPromptService(3);
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog),
            koronaPromptService: prompt);

        vm.NewDocumentCommand.Execute(null);
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.oligon"));
        vm.ApplyNeumeSignCommand.Execute(KoronaSignId);

        Assert.NotNull(prompt.LastRequest);
        Assert.Equal(1, prompt.LastRequest!.InitialAddedBeats);
        Assert.Equal(1, prompt.LastRequest.MinimumAddedBeats);
        Assert.False(prompt.LastRequest.IsEditingExisting);

        var comp = Assert.Single(vm.ActiveSession!.ActiveCluster!.Components);
        Assert.Equal(KoronaSignId, comp.SignId);
        Assert.Equal(3, comp.AddedBeats);

        var item = Assert.Single(vm.ActiveClusterComponents);
        Assert.True(item.IsKorona);
        Assert.Equal(3, item.AddedBeats);
        Assert.Contains("(+3)", item.DisplayName, StringComparison.Ordinal);
    }

    [Fact]
    public void Keyboard_menu_W_6_triggers_korona_prompt_and_persists_AddedBeats()
    {
        var prompt = new FakeKoronaPromptService(4);
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog),
            koronaPromptService: prompt);

        vm.NewDocumentCommand.Execute(null);
        var controller = vm.ActiveInputController!;
        controller.ApplyNeumeSign(new SignId("neume.ison"));

        // Open W menu, then press 6 (Korona)
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.W, EditorPhysicalKey.KeyW, EditorKeyModifiers.None));
        controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D6, EditorPhysicalKey.Digit6, EditorKeyModifiers.None));

        Assert.NotNull(prompt.LastRequest);
        var comp = Assert.Single(vm.ActiveSession!.ActiveCluster!.Components);
        Assert.Equal(KoronaSignId, comp.SignId);
        Assert.Equal(4, comp.AddedBeats);
    }

    [Fact]
    public void Canceling_korona_prompt_leaves_document_unchanged()
    {
        var prompt = new FakeKoronaPromptService(null);
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog),
            koronaPromptService: prompt);

        vm.NewDocumentCommand.Execute(null);
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.ison"));
        var revBefore = vm.DocumentRevision;

        vm.ApplyNeumeSignCommand.Execute(KoronaSignId);

        Assert.NotNull(prompt.LastRequest);
        Assert.Equal(revBefore, vm.DocumentRevision);
        Assert.Empty(vm.ActiveSession!.ActiveCluster!.Components);
    }

    [Fact]
    public async Task EditKoronaDurationCommand_prefills_existing_AddedBeats_and_supports_undo()
    {
        var prompt = new FakeKoronaPromptService(5);
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog),
            koronaPromptService: prompt);

        vm.NewDocumentCommand.Execute(null);
        var session = vm.ActiveSession!;
        session.InsertNeumeCluster(new SignId("neume.ison"));
        session.AddComponentToActiveCluster(KoronaSignId, addedBeats: 2);
        var compId = session.ActiveCluster!.Components[0].Id;

        await vm.EditKoronaDurationCommand.ExecuteAsync(compId);

        Assert.NotNull(prompt.LastRequest);
        Assert.True(prompt.LastRequest!.IsEditingExisting);
        Assert.Equal(2, prompt.LastRequest.InitialAddedBeats);
        Assert.Equal(5, session.ActiveCluster!.Components[0].AddedBeats);

        session.Undo();
        Assert.Equal(2, session.ActiveCluster!.Components[0].AddedBeats);
    }

    [Fact]
    public void Without_prompt_service_EditorInputController_attaches_korona_with_null_AddedBeats()
    {
        using var session = new EditorSession(BookDocument.CreateEmpty(), Catalog);
        var controller = new EditorInputController(session);
        controller.ApplyNeumeSign(new SignId("neume.ison"));

        var res = controller.ApplyNeumeSign(KoronaSignId);
        Assert.Equal(EditorInputDispatchOutcome.Handled, res.Outcome);

        var comp = Assert.Single(session.ActiveCluster!.Components);
        Assert.Equal(KoronaSignId, comp.SignId);
        Assert.Null(comp.AddedBeats);
    }
}
