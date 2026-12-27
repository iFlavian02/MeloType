using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class NeumeModeTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void NeumeKeyMap_maps_minimal_vertical_signs_and_excludes_ison_indicators()
    {
        var keyMap = NeumeKeyMap.FromCatalog(Catalog);

        Assert.NotEmpty(keyMap.PaletteItems);
        Assert.DoesNotContain(keyMap.PaletteItems, static i => i.Category == SignCategory.IsonIndicator);
        Assert.DoesNotContain(keyMap.PaletteItems, static i => i.SemanticRole == SemanticRole.MartyriaComponent);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.KeyI, EditorKeyModifiers.None, out var ison));
        Assert.Equal("neume.ison", ison!.SignId.Value);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.KeyO, EditorKeyModifiers.None, out var oligon));
        Assert.Equal("neume.oligon", oligon!.SignId.Value);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.KeyT, EditorKeyModifiers.None, out var klasma));
        Assert.Equal("time.klasma", klasma!.SignId.Value);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.KeyF, EditorKeyModifiers.None, out var fthora));
        Assert.Equal("fthora.diatonic_ni", fthora!.SignId.Value);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.Backslash, EditorKeyModifiers.None, out var bar));
        Assert.Equal("measure.single_bar", bar!.SignId.Value);
    }

    [Fact]
    public void Valid_neume_combinations_work_via_PhysicalKey_independent_of_layout_and_via_Core_commands()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Simulate Greek keyboard layout KeySymbol="ο" on PhysicalKey.KeyO (press twice) -> still inserts Oligon
        var openOligon = controller.HandleKeyDown(new EditorKeyEvent(
            EditorKey.None,
            EditorPhysicalKey.KeyO,
            EditorKeyModifiers.None,
            KeySymbol: "ο"));
        Assert.True(openOligon.Handled);
        Assert.True(controller.IsNeumeMenuOpen);

        var insertOligon = controller.HandleKeyDown(new EditorKeyEvent(
            EditorKey.None,
            EditorPhysicalKey.KeyO,
            EditorKeyModifiers.None,
            KeySymbol: "ο"));
        Assert.True(insertOligon.Handled);
        Assert.Equal(EditorInputDispatchOutcome.Handled, insertOligon.Outcome);
        Assert.False(controller.IsNeumeMenuOpen);

        // Attach Klasma (T -> T) + Gorgon (G -> G) + Diatonic Fthora Ni (F -> 1)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F, EditorPhysicalKey.KeyF, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);

        var cluster = session.ActiveCluster;
        Assert.NotNull(cluster);
        Assert.Equal(new SignId("neume.oligon"), cluster.BaseSignId);
        Assert.Equal(3, cluster.Components.Length);

        // Replace mutually exclusive Klasma with Hapli via . -> Shift+.
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.OemPeriod, EditorPhysicalKey.Period, EditorKeyModifiers.None)).Handled);
        var replaceRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.OemPeriod, EditorPhysicalKey.Period, EditorKeyModifiers.Shift));
        Assert.True(replaceRes.Handled);
        Assert.Equal(EditorInputDispatchOutcome.Handled, replaceRes.Outcome);
        cluster = session.ActiveCluster!;
        Assert.Contains(cluster.Components, static c => c.SignId == new SignId("time.hapli"));
        Assert.DoesNotContain(cluster.Components, static c => c.SignId == new SignId("time.klasma"));

        // Explicit ReplaceComponentOnActiveCluster (Hapli -> Dipli)
        var hapliId = cluster.Components.Single(static c => c.SignId == new SignId("time.hapli")).Id;
        var explicitReplace = session.ReplaceComponentOnActiveCluster(hapliId, new SignId("time.dipli"));
        Assert.True(explicitReplace.IsSuccess);
        Assert.Contains(session.ActiveCluster!.Components, static c => c.SignId == new SignId("time.dipli"));

        // Shift+Backspace removes last component (Fthora Ni)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Handled);
        Assert.Equal(2, session.ActiveCluster!.Components.Length);

        // Undo restores Fthora Ni, Redo removes it again
        Assert.True(session.Undo().IsSuccess);
        Assert.Equal(3, session.ActiveCluster!.Components.Length);
        Assert.True(session.Redo().IsSuccess);
        Assert.Equal(2, session.ActiveCluster!.Components.Length);

        // Insert Apostrophos (A -> A) so pitch returns from Vu back to Pa, then smart Martyria (M) and Measure Bar (Backslash)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.M, EditorPhysicalKey.KeyM, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.OemBackslash, EditorPhysicalKey.Backslash, EditorKeyModifiers.None)).Handled);

        var inlines = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines;
        Assert.Equal(4, inlines.Length);
        Assert.IsType<NeumeCluster>(inlines[0]);
        Assert.IsType<NeumeCluster>(inlines[1]);
        var martyria = Assert.IsType<MartyriaNode>(inlines[2]);
        Assert.Equal("Pa", martyria.TargetPitch.StepName);
        Assert.IsType<NeumeCluster>(inlines[3]);

        // Backspace deletes entire preceding cluster (EC01)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(3, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
    }

    [Fact]
    public void Melodos_menus_support_submenus_digit_picks_over_under_anchors_and_computed_martyria()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // 1. O -> Down -> Right -> 3 inserts Oligon + Kentima Above (+3: Pa -> Di)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.Equal("O", controller.ActiveNeumeMenu?.Menu.TriggerLabel);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D3, EditorPhysicalKey.Digit3, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_kentima_above"), session.ActiveCluster!.BaseSignId);

        // 2. T -> 2 attaches Klasma Below, G -> 2 attaches Gorgon Below
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);

        var klasmaComp = Assert.Single(session.ActiveCluster.Components, c => c.SignId == new SignId("time.klasma"));
        var gorgonComp = Assert.Single(session.ActiveCluster.Components, c => c.SignId == new SignId("time.gorgon"));
        Assert.Equal(AnchorRole.Below, klasmaComp.AnchorRole);
        Assert.Equal(AnchorRole.Below, gorgonComp.AnchorRole);

        // 3. W -> 5 attaches Antikenoma
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.W, EditorPhysicalKey.KeyW, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D5, EditorPhysicalKey.Digit5, EditorKeyModifiers.None)).Handled);
        Assert.Contains(session.ActiveCluster.Components, c => c.SignId == new SignId("quality.antikenoma"));

        // 4. M computes current pitch (Pa + 3 = Di) and inserts Di martyria
        var martyriaRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.M, EditorPhysicalKey.KeyM, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.Handled, martyriaRes.Outcome);
        var inlines = ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines;
        var diMartyria = Assert.IsType<MartyriaNode>(inlines[1]);
        Assert.Equal("Di", diMartyria.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.di_note"), diMartyria.NoteSignId);

        // 5. E -> Down -> Down -> Right -> 3 inserts Syneches Elafron (-3: Di -> Pa)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.E, EditorPhysicalKey.KeyE, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D3, EditorPhysicalKey.Digit3, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new SignId("neume.elafron_apostrophos"), session.ActiveCluster!.BaseSignId);

        // 6. Escape cancels open menu without mutating document
        var revBeforeEsc = session.DocumentRevision;
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.IsNeumeMenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Escape, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(revBeforeEsc, session.DocumentRevision);
    }

    [Fact]
    public void Invalid_neume_combinations_return_diagnostic_feedback_and_do_not_mutate_document()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // 1. Component without active cluster -> EditTargetNotFound (T -> T)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        var noCluster = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, noCluster.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, noCluster.Diagnostic?.Code);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);

        // Insert Oligon + Klasma
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("time.klasma")).Outcome);
        var revAfterValid = session.DocumentRevision;

        // 2. Duplicate Klasma -> CatMaxPerClusterExceeded
        var dup = controller.ApplyNeumeSign(new SignId("time.klasma"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, dup.Outcome);
        Assert.Equal(DiagnosticCodes.CatMaxPerClusterExceeded, dup.Diagnostic?.Code);
        Assert.Equal(revAfterValid, session.DocumentRevision);

        // 3. Mutually exclusive Klasma + Hapli -> CatMutuallyExclusiveComponents
        var conflict = controller.ApplyNeumeSign(new SignId("time.hapli"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, conflict.Outcome);
        Assert.Equal(DiagnosticCodes.CatMutuallyExclusiveComponents, conflict.Diagnostic?.Code);
        Assert.Equal(revAfterValid, session.DocumentRevision);

        // 4. Disallowed anchor role (Hapli only allows Below) -> CatDisallowedAnchorRole
        var badAnchor = session.AddComponentToActiveCluster(new SignId("time.hapli"), AnchorRole.Above);
        Assert.True(badAnchor.IsFailure);
        Assert.Equal(DiagnosticCodes.CatDisallowedAnchorRole, badAnchor.Error.Code);
        Assert.Equal(revAfterValid, session.DocumentRevision);

        // 5. Non-base sign as cluster base -> CatInvalidClusterBase
        var badBase = session.InsertNeumeCluster(new SignId("time.klasma"));
        Assert.True(badBase.IsFailure);
        Assert.Equal(DiagnosticCodes.CatInvalidClusterBase, badBase.Error.Code);

        // 6. Component on incompatible base (MeasureAndBreath) -> CatIncompatibleBaseCategory
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("measure.single_bar")).Outcome);
        var revBeforeIncompatible = session.DocumentRevision;
        var incompatible = controller.ApplyNeumeSign(new SignId("time.klasma"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, incompatible.Outcome);
        Assert.Equal(DiagnosticCodes.CatIncompatibleBaseCategory, incompatible.Diagnostic?.Code);
        Assert.Equal(revBeforeIncompatible, session.DocumentRevision);
    }

    [Fact]
    public void MainViewModel_neume_commands_mutate_only_through_EditorSession_and_surface_feedback()
    {
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog));

        vm.NewDocumentCommand.Execute(null);
        Assert.True(vm.HasOpenDocument);
        Assert.NotEmpty(vm.BaseNeumeItems);
        Assert.NotEmpty(vm.ComponentNeumeItems);

        // Insert Oligon + Klasma through ViewModel command
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.oligon"));
        vm.ApplyNeumeSignCommand.Execute(new SignId("time.klasma"));
        Assert.Equal(2, vm.DocumentRevision);
        Assert.True(vm.HasActiveCluster);
        Assert.Single(vm.ActiveClusterComponents);
        Assert.False(vm.HasFeedback);

        // Invalid Hapli triggers feedback banner without bumping revision
        vm.ApplyNeumeSignCommand.Execute(new SignId("time.hapli"));
        Assert.True(vm.HasFeedback);
        Assert.Contains(DiagnosticCodes.CatMutuallyExclusiveComponents, vm.FeedbackMessage, StringComparison.Ordinal);
        Assert.Equal(2, vm.DocumentRevision);

        // Remove component + Undo
        var compId = vm.ActiveClusterComponents[0].ComponentId;
        vm.RemoveComponentCommand.Execute(compId);
        Assert.Empty(vm.ActiveClusterComponents);
        Assert.Equal(3, vm.DocumentRevision);

        vm.UndoCommand.Execute(null);
        Assert.Single(vm.ActiveClusterComponents);
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }
}
