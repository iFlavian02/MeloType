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

        // Attach Klasma (T -> T Above) + Gorgon (G -> G -> 1 Above) + Diatonic Fthora Ni (F -> 1 -> 1 Above)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsPlacementPromptOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F, EditorPhysicalKey.KeyF, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsPlacementPromptOpen);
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

        // 1. O -> Down -> Down -> Right -> 3 inserts Oligon + Kentima Above (+3: Pa -> Di)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.Equal("O", controller.ActiveNeumeMenu?.Menu.TriggerLabel);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D3, EditorPhysicalKey.Digit3, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_kentima_above"), session.ActiveCluster!.BaseSignId);

        // 2. T -> 2 attaches Klasma Below directly, G -> G -> 2 attaches Gorgon Below
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsPlacementPromptOpen);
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

        // 5. E -> Down -> Down -> Right -> 3 -> Enter inserts Elafron + Apostrophos (-3: Di -> Pa)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.E, EditorPhysicalKey.KeyE, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D3, EditorPhysicalKey.Digit3, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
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

    [Fact]
    public void Compound_step_digits_insert_immediately_for_single_match_and_cycle_for_multi_match()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Quick-pick top-level O -> P and P -> O insert Oligon over Petaste immediately
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_over_petaste"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_over_petaste"), session.ActiveCluster!.BaseSignId);

        // Ison over Petaste (I -> P)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.ison_over_petaste"), session.ActiveCluster!.BaseSignId);

        // Ison over Oligon (I -> O -> O) and Ison + Kentemata over Oligon (I -> O -> 1)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.ison_over_oligon"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.ison_kentemata_over_oligon"), session.ActiveCluster!.BaseSignId);

        // Apostrophos Melodos schema: A -> 2 (Double Apostrophos), A -> S (Syneches Elafron), A -> I (Ison + Apostrophos), A -> O (Oligon submenu), A -> P (Petaste submenu)
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.apostrophos_double"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.S, EditorPhysicalKey.KeyS, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.syneches_elafron"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.I, EditorPhysicalKey.KeyI, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.ison_apostrophos"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.apostrophos_kentemata_over_oligon", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new SignId("neume.apostrophos_kentemata_over_oligon"), session.ActiveCluster!.BaseSignId);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsSubmenuOpen);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.apostrophos_over_petaste"), session.ActiveCluster!.BaseSignId);

        // Oligon and Petaste Descending submenus are empty (disabled/grayed out)
        Assert.True(controller.NeumeMenus.TryGetMenu(EditorPhysicalKey.KeyO, out var oMenu));
        Assert.False(oMenu!.Items[^1].HasSubItems);
        Assert.True(controller.NeumeMenus.TryGetMenu(EditorPhysicalKey.KeyP, out var pMenu));
        Assert.False(pMenu!.Items[^1].HasSubItems);

        // Single-match: O -> Down -> Down -> Right -> 6 inserts Oligon + Hypsili + Kentima immediately
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D6, EditorPhysicalKey.Digit6, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_kentima_hypsili_right"), session.ActiveCluster!.BaseSignId);

        // Single-match: P -> Down -> Down -> Right -> 7 inserts Petaste + Hypsili over Kentima immediately
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D7, EditorPhysicalKey.Digit7, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.petaste_kentima_hypsili_left"), session.ActiveCluster!.BaseSignId);

        // Multi-match: O -> Down -> Down -> Right -> 1 cycles Kentemata Above / Below and wraps, then Enter inserts
        var revBeforeCycle = session.DocumentRevision;
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);

        // Submenu opens with index 0 (oligon_kentemata_above) already highlighted, so first press of 1 advances to index 1 (below), second wraps to index 0 (above)
        Assert.Equal("neume.oligon_kentemata_above", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.IsNeumeMenuOpen);
        Assert.Equal("neume.oligon_kentemata_below", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.Equal(revBeforeCycle, session.DocumentRevision);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_kentemata_above", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_kentemata_below", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(new SignId("neume.oligon_kentemata_below"), session.ActiveCluster!.BaseSignId);

        // Multi-match: O -> Down -> Down -> Right -> 4 cycles Hypsili Right / Hypsili Right + Kentemata
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D4, EditorPhysicalKey.Digit4, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_hypsili", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D4, EditorPhysicalKey.Digit4, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_kentemata_hypsili", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new SignId("neume.oligon_kentemata_hypsili"), session.ActiveCluster!.BaseSignId);

        // Multi-match: O -> Down -> Down -> Right -> 5 cycles Hypsili Left / Hypsili Left + Kentemata
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Right, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D5, EditorPhysicalKey.Digit5, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_hypsili_left", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D5, EditorPhysicalKey.Digit5, EditorKeyModifiers.None)).Handled);
        Assert.Equal("neume.oligon_kentemata_hypsili_left", controller.ActiveNeumeMenu?.ActiveSubItem?.SignId?.Value);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(new SignId("neume.oligon_kentemata_hypsili_left"), session.ActiveCluster!.BaseSignId);
    }

    [Fact]
    public void Placement_prompt_supports_navigation_cancel_and_skips_single_anchor_or_non_ab_signs()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);

        // G -> G opens placement prompt; Down selects Below; Left returns to menu; Escape dismisses without mutation
        var revBefore = session.DocumentRevision;
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.ActiveNeumeMenu?.IsPlacementPromptOpen);
        Assert.Equal(AnchorRole.Above, controller.ActiveNeumeMenu!.PlacementPrompt!.SelectedAnchorRole);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(AnchorRole.Below, controller.ActiveNeumeMenu!.PlacementPrompt!.SelectedAnchorRole);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Left, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.IsNeumeMenuOpen);
        Assert.False(controller.ActiveNeumeMenu!.IsPlacementPromptOpen);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Escape, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(revBefore, session.DocumentRevision);

        // Confirm Below via G -> G -> Down -> Enter
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Down, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        var gorgon = Assert.Single(session.ActiveCluster!.Components, c => c.SignId == new SignId("time.gorgon"));
        Assert.Equal(AnchorRole.Below, gorgon.AnchorRole);

        // Klasma menu has direct Above (T -> T) and Below (T -> 2) without placement prompt
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        var klasma = Assert.Single(session.ActiveCluster!.Components, c => c.SignId == new SignId("time.klasma"));
        Assert.Equal(AnchorRole.Below, klasma.AnchorRole);

        // Single-anchor signs skip prompt: G -> 2 (Digorgon, Above), R -> R (Argon, Above), W -> 5 (Antikenoma, Below)
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.G, EditorPhysicalKey.KeyG, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D2, EditorPhysicalKey.Digit2, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(AnchorRole.Above, controller.LastResolvedAnchorRole);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.W, EditorPhysicalKey.KeyW, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D5, EditorPhysicalKey.Digit5, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(AnchorRole.Below, controller.LastResolvedAnchorRole);

        // quality.psifiston has [below, left] (NOT above), so it must skip Above/Below prompt
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.W, EditorPhysicalKey.KeyW, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(AnchorRole.Below, controller.LastResolvedAnchorRole);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.R, EditorPhysicalKey.KeyR, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.R, EditorPhysicalKey.KeyR, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(AnchorRole.Above, controller.LastResolvedAnchorRole);
    }

    [Fact]
    public void Predetermined_placement_rules_apply_for_accidentals_hapli_family_and_martyria_targets()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Q accidentals: opens on neutral 0 in the middle; yfesis (1..4) above -> Above, diesis (5..7) below -> Below
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);

        // Opening Q highlights neutral 0; pressing 0 or Enter dismisses without mutating
        var revBeforeNeutral = session.DocumentRevision;
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Q, EditorPhysicalKey.KeyQ, EditorKeyModifiers.None)).Handled);
        Assert.Equal(4, controller.ActiveNeumeMenu?.SelectedIndex);
        Assert.Null(controller.ActiveNeumeMenu?.ActiveTopItem.SignId);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(revBeforeNeutral, session.DocumentRevision);

        EditorKey[] digitKeys = [EditorKey.D1, EditorKey.D2, EditorKey.D3, EditorKey.D4, EditorKey.D5, EditorKey.D6, EditorKey.D7];
        EditorPhysicalKey[] physicalDigits =
        [
            EditorPhysicalKey.Digit1, EditorPhysicalKey.Digit2, EditorPhysicalKey.Digit3,
            EditorPhysicalKey.Digit4, EditorPhysicalKey.Digit5, EditorPhysicalKey.Digit6, EditorPhysicalKey.Digit7,
        ];
        AnchorRole[] expectedAccAnchors =
        [
            AnchorRole.Above, AnchorRole.Above, AnchorRole.Above, AnchorRole.Above,
            AnchorRole.Below, AnchorRole.Below, AnchorRole.Below,
        ];

        for (var i = 0; i < digitKeys.Length; i++)
        {
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Q, EditorPhysicalKey.KeyQ, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(digitKeys[i], physicalDigits[i], EditorKeyModifiers.None)).Handled);
            Assert.False(controller.IsNeumeMenuOpen);
            Assert.Equal(expectedAccAnchors[i], controller.LastResolvedAnchorRole);
            Assert.Equal(expectedAccAnchors[i], session.ActiveCluster!.Components[^1].AnchorRole);
        }

        // Validate document with all 7 accidentals attached
        var validation = DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog);
        Assert.Empty(validation.Where(d => d.Severity == DiagnosticSeverity.Error));

        // Attach a non-accidental (Klasma) and verify Q -> 0 clears only accidentals, preserving Klasma, with single-step Undo
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.T, EditorPhysicalKey.KeyT, EditorKeyModifiers.None)).Handled);
        Assert.Equal(8, session.ActiveCluster!.Components.Length);

        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Q, EditorPhysicalKey.KeyQ, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        var remainingComp = Assert.Single(session.ActiveCluster!.Components);
        Assert.Equal(new SignId("time.klasma"), remainingComp.SignId);

        Assert.True(session.Undo().IsSuccess);
        Assert.Equal(8, session.ActiveCluster!.Components.Length);

        // Hapli / Dipli / Tripli skip prompt and always resolve Below
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.ison")).Outcome);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.OemPeriod, EditorPhysicalKey.Period, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(digitKeys[i], physicalDigits[i], EditorKeyModifiers.None)).Handled);
            Assert.False(controller.IsNeumeMenuOpen);
            Assert.Equal(AnchorRole.Below, controller.LastResolvedAnchorRole);
            Assert.Equal(AnchorRole.Below, session.ActiveCluster!.Components[^1].AnchorRole);
        }

        // Insert a MartyriaNode and verify caret target resolves to Above and skips prompt for Fthora & Tempo
        Assert.True(session.InsertMartyria(new SignId("martyria.pa_note")).IsSuccess);
        Assert.NotNull(session.ActiveMartyria);

        Assert.True(Catalog.TryGetSign(new SignId("fthora.diatonic_ni"), out var fthoraEntry));
        Assert.False(NeumePlacementRules.RequiresPlacementPrompt(fthoraEntry!, targetIsMartyria: true));
        Assert.Equal(AnchorRole.Above, NeumePlacementRules.ResolveEffectiveAnchor(fthoraEntry!, targetIsMartyria: true));

        // Press F -> 1 on MartyriaNode target: skips placement prompt and resolves Above
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F, EditorPhysicalKey.KeyF, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
        Assert.False(controller.IsNeumeMenuOpen);
        Assert.Equal(AnchorRole.Above, controller.LastResolvedAnchorRole);

        // Press C -> 1..6 inserts tempo signs without placement prompt
        for (var i = 0; i < 6; i++)
        {
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.C, EditorPhysicalKey.KeyC, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(digitKeys[i], physicalDigits[i], EditorKeyModifiers.None)).Handled);
            Assert.False(controller.IsNeumeMenuOpen);
        }
    }

    [Fact]
    public void Expanded_menus_and_palette_cover_all_validated_compounds_and_new_triggers()
    {
        var menuMap = NeumeInputMenuMap.FromCatalog(Catalog);
        var keyMap = NeumeKeyMap.FromCatalog(Catalog);

        // New triggers Q (4 yfesis + neutral 0 + 3 diesis = 8 items, starting at index 4) and C (6 tempo signs)
        Assert.True(menuMap.TryGetMenu(EditorPhysicalKey.KeyQ, out var qMenu));
        Assert.Equal(8, qMenu!.Items.Length);
        Assert.Equal(4, qMenu.InitialSelectedIndex);
        Assert.Null(qMenu.Items[4].SignId);

        Assert.True(menuMap.TryGetMenu(EditorPhysicalKey.KeyC, out var cMenu));
        Assert.Equal(6, cMenu!.Items.Length);

        // Deduplicated G menu; Klasma T menu has Above and Below directly
        Assert.True(menuMap.TryGetMenu(EditorPhysicalKey.KeyG, out var gMenu));
        Assert.Equal(9, gMenu!.Items.Length);
        Assert.Single(gMenu.Items, i => i.SignId == new SignId("time.gorgon"));

        Assert.True(menuMap.TryGetMenu(EditorPhysicalKey.KeyT, out var tMenu));
        Assert.Equal(2, tMenu!.Items.Length);
        Assert.Equal(AnchorRole.Above, tMenu.Items[0].AnchorRole);
        Assert.Equal(AnchorRole.Below, tMenu.Items[1].AnchorRole);

        // Expanded F menu has 8 diatonic + Chromatic & Chroai submenu (8 items)
        Assert.True(menuMap.TryGetMenu(EditorPhysicalKey.KeyF, out var fMenu));
        Assert.Equal(9, fMenu!.Items.Length);
        Assert.True(fMenu.Items[^1].IsSubmenu);
        Assert.Equal(8, fMenu.Items[^1].SubItems.Length);

        // Every validated IntervalCompound sign appears in at least one base neume submenu
        var baseKeys = new[]
        {
            EditorPhysicalKey.KeyI, EditorPhysicalKey.KeyO, EditorPhysicalKey.KeyK,
            EditorPhysicalKey.KeyP, EditorPhysicalKey.KeyA, EditorPhysicalKey.KeyE,
            EditorPhysicalKey.KeyU, EditorPhysicalKey.KeyJ, EditorPhysicalKey.KeyX,
        };

        var submenuSignIds = new HashSet<SignId>();
        foreach (var key in baseKeys)
        {
            Assert.True(menuMap.TryGetMenu(key, out var baseMenu));
            foreach (var topItem in baseMenu!.Items)
            {
                if (topItem.SignId is { } topSid)
                {
                    submenuSignIds.Add(topSid);
                }

                if (topItem.HasSubItems)
                {
                    foreach (var sub in topItem.SubItems)
                    {
                        if (sub.SignId is { } sid)
                        {
                            submenuSignIds.Add(sid);
                        }
                    }
                }
            }
        }

        var validatedCompounds = Catalog.Signs
            .Where(s => s.Category == SignCategory.IntervalCompound &&
                        (s.Status.Editing == EditingSupportStatus.Supported ||
                         s.Status.Display == DisplaySupportStatus.Validated))
            .Select(s => s.SignId)
            .ToList();

        Assert.Equal(55, validatedCompounds.Count);
        foreach (var compoundId in validatedCompounds)
        {
            Assert.Contains(compoundId, submenuSignIds);
        }

        // Every validated sign (excluding IsonIndicator and MartyriaComponent) appears in NeumeKeyMap.PaletteItems
        var expectedPaletteIds = Catalog.Signs
            .Where(s => (s.Status.Editing == EditingSupportStatus.Supported ||
                         s.Status.Display == DisplaySupportStatus.Validated) &&
                        s.Category != SignCategory.IsonIndicator &&
                        s.SemanticRole != SemanticRole.MartyriaComponent)
            .Select(s => s.SignId)
            .ToHashSet();

        var actualPaletteIds = keyMap.PaletteItems.Select(i => i.SignId).ToHashSet();
        Assert.Equal(expectedPaletteIds, actualPaletteIds);
    }

    [Fact]
    public void Computed_martyria_unlocks_all_seven_notes_and_follows_fthoras()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Starting from Pa: Oligon (+1 -> Vu), Oligon (+1 -> Ga), Oligon (+1 -> Di), Oligon (+1 -> Ke), Oligon (+1 -> Zo)
        (string Step, string NoteSign, string ModeSign)[] diatonicWalk =
        [
            ("Vu", "martyria.vu_note", "martyria.vu_sign"),
            ("Ga", "martyria.ga_note", "martyria.ga_sign"),
            ("Di", "martyria.di_note", "martyria.di_sign"),
            ("Ke", "martyria.ke_note", "martyria.ke_sign"),
            ("Zo", "martyria.zo_note", "martyria.zo_sign"),
        ];

        foreach (var (step, noteSign, modeSign) in diatonicWalk)
        {
            Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
            var res = controller.InsertComputedMartyria();
            Assert.Equal(EditorInputDispatchOutcome.Handled, res.Outcome);
            var para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
            var martyria = Assert.IsType<MartyriaNode>(para.Inlines[^1]);
            Assert.Equal(step, martyria.TargetPitch.StepName);
            Assert.Equal(new SignId(noteSign), martyria.NoteSignId);
            Assert.Equal(new SignId(modeSign), martyria.ModeSignId);
        }

        // Attach Soft Chromatic Di fthora on current note (re-anchors pitch to Di and genus to SoftChromatic)
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.ison")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("fthora.chromatic_soft_di"), false, AnchorRole.Above).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);

        var softDi = Assert.IsType<MartyriaNode>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[^1]);
        Assert.Equal("Di", softDi.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.di_note"), softDi.NoteSignId);
        Assert.Equal(new SignId("martyria.soft_chromatic_di_sign"), softDi.ModeSignId);

        // Ascend +1 from Soft Chromatic Di -> Ke uses soft_chromatic_pa_sign
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);
        var softKe = Assert.IsType<MartyriaNode>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[^1]);
        Assert.Equal("Ke", softKe.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.ke_note"), softKe.NoteSignId);
        Assert.Equal(new SignId("martyria.soft_chromatic_pa_sign"), softKe.ModeSignId);

        // Attach Hard Chromatic Pa fthora -> re-anchors to Pa with hard_chromatic_pa_sign, then +1 -> Vu with hard_chromatic_di_sign
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.ison")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("fthora.chromatic_hard_pa"), false, AnchorRole.Above).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);
        var hardPa = Assert.IsType<MartyriaNode>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[^1]);
        Assert.Equal("Pa", hardPa.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.pa_note"), hardPa.NoteSignId);
        Assert.Equal(new SignId("martyria.hard_chromatic_pa_sign"), hardPa.ModeSignId);

        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);
        var hardVu = Assert.IsType<MartyriaNode>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[^1]);
        Assert.Equal("Vu", hardVu.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.vu_note"), hardVu.NoteSignId);
        Assert.Equal(new SignId("martyria.hard_chromatic_di_sign"), hardVu.ModeSignId);

        // Attach Diatonic Ni fthora -> switches back to Diatonic genus and re-anchors to Ni
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.ison")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("fthora.diatonic_ni"), false, AnchorRole.Above).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);
        var diatNi = Assert.IsType<MartyriaNode>(((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[^1]);
        Assert.Equal("Ni", diatNi.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.ni_note"), diatNi.NoteSignId);
        Assert.Equal(new SignId("martyria.ni_sign"), diatNi.ModeSignId);

        var validation = DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog);
        Assert.Empty(validation.Where(d => d.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void Martyrias_auto_update_when_preceding_neumes_or_fthoras_change_and_undo_atomically()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Starting from Pa: insert Oligon (+1 -> Vu) + computed martyria (Vu)
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.InsertComputedMartyria().Outcome);

        var para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var firstCluster = Assert.IsType<NeumeCluster>(para.Inlines[0]);
        var martyria = Assert.IsType<MartyriaNode>(para.Inlines[1]);
        Assert.Equal("Vu", martyria.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.vu_note"), martyria.NoteSignId);
        Assert.Equal(new SignId("martyria.vu_sign"), martyria.ModeSignId);

        // Move caret after firstCluster and insert another Oligon (+1 -> Ga): downstream martyria auto-updates to Ga
        session.MoveCaret(CaretPosition.AfterInline(para.Id, firstCluster.Id));
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("neume.oligon")).Outcome);

        para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var updatedMartyria = Assert.IsType<MartyriaNode>(para.Inlines[2]);
        Assert.Equal("Ga", updatedMartyria.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.ga_note"), updatedMartyria.NoteSignId);
        Assert.Equal(new SignId("martyria.ga_sign"), updatedMartyria.ModeSignId);

        // Attach Hard Chromatic Pa fthora on second cluster: downstream martyria auto-updates to Pa with hard_chromatic_pa_sign
        Assert.Equal(EditorInputDispatchOutcome.Handled, controller.ApplyNeumeSign(new SignId("fthora.chromatic_hard_pa"), false, AnchorRole.Above).Outcome);
        para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var hardMartyria = Assert.IsType<MartyriaNode>(para.Inlines[2]);
        Assert.Equal("Pa", hardMartyria.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.pa_note"), hardMartyria.NoteSignId);
        Assert.Equal(new SignId("martyria.hard_chromatic_pa_sign"), hardMartyria.ModeSignId);

        // Single Undo removes the fthora AND restores the martyria back to Diatonic Ga
        Assert.True(session.Undo().IsSuccess);
        para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var restoredGa = Assert.IsType<MartyriaNode>(para.Inlines[2]);
        Assert.Equal("Ga", restoredGa.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.ga_note"), restoredGa.NoteSignId);
        Assert.Equal(new SignId("martyria.ga_sign"), restoredGa.ModeSignId);

        // Single Undo removes the second Oligon AND restores the martyria back to Vu
        Assert.True(session.Undo().IsSuccess);
        para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var restoredVu = Assert.IsType<MartyriaNode>(para.Inlines[1]);
        Assert.Equal("Vu", restoredVu.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.vu_note"), restoredVu.NoteSignId);
        Assert.Equal(new SignId("martyria.vu_sign"), restoredVu.ModeSignId);

        // Deleting the first Oligon auto-updates the martyria to initial pitch Pa
        session.MoveCaret(CaretPosition.AfterInline(para.Id, firstCluster.Id));
        Assert.True(session.DeleteBackward().IsSuccess);
        para = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        var afterDelete = Assert.IsType<MartyriaNode>(Assert.Single(para.Inlines));
        Assert.Equal("Pa", afterDelete.TargetPitch.StepName);
        Assert.Equal(new SignId("martyria.pa_note"), afterDelete.NoteSignId);
        Assert.Equal(new SignId("martyria.pa_sign"), afterDelete.ModeSignId);

        var validation = DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog);
        Assert.Empty(validation.Where(d => d.Severity == DiagnosticSeverity.Error));
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }
}
