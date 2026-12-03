using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Resources;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class IsonModeTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void IsonKeyMap_maps_all_minimal_vertical_ison_signs_and_shortcuts_in_canonical_order()
    {
        var keyMap = IsonKeyMap.FromCatalog(Catalog);

        Assert.Equal(8, keyMap.PaletteItems.Length);
        Assert.Equal(
            ["ison.ni", "ison.pa", "ison.vu", "ison.ga", "ison.di", "ison.ke", "ison.zo", "ison.stop"],
            keyMap.PaletteItems.Select(static i => i.SignId.Value));

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.Digit1, EditorKeyModifiers.None, out var ni));
        Assert.Equal("ison.ni", ni!.SignId.Value);
        Assert.Equal(IsonChangeKind.Set, ni.ChangeKind);
        Assert.Equal(PitchDescriptor.Ni, ni.Pitch);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.Digit2, EditorKeyModifiers.None, out var pa));
        Assert.Equal("ison.pa", pa!.SignId.Value);
        Assert.Equal(PitchDescriptor.Pa, pa.Pitch);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.Digit7, EditorKeyModifiers.None, out var zo));
        Assert.Equal("ison.zo", zo!.SignId.Value);
        Assert.Equal(PitchDescriptor.Zo, zo.Pitch);

        Assert.True(keyMap.TryResolve(EditorPhysicalKey.Digit0, EditorKeyModifiers.None, out var stop));
        Assert.Equal("ison.stop", stop!.SignId.Value);
        Assert.Equal(IsonChangeKind.Stop, stop.ChangeKind);
        Assert.Null(stop.Pitch);

        var badSign = IsonKeyMap.ResolveIsonChange(Catalog, new SignId("neume.oligon"));
        Assert.True(badSign.IsFailure);
        Assert.Equal(DiagnosticCodes.CatInvalidIsonChange, badSign.Error.Code);

        var unknownSign = IsonKeyMap.ResolveIsonChange(Catalog, new SignId("ison.unknown"));
        Assert.True(unknownSign.IsFailure);
        Assert.Equal(DiagnosticCodes.CatUnknownSignId, unknownSign.Error.Code);
    }

    [Fact]
    public void Set_Stop_Clear_navigation_and_UndoRedo_work_via_Core_without_auto_copy_or_second_voice()
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var sec = doc.MusicSections[0].Id;

        var c1 = new NeumeCluster(new InlineId("inl_c1"), sec, new SignId("neume.oligon"));
        var midText = new TextRun(new InlineId("inl_txt"), " (rubric) ", DocumentStyles.BuiltinTextStyleId);
        var martyria = new MartyriaNode(
            new InlineId("inl_m1"),
            sec,
            new SignId("martyria.pa_note"),
            new SignId("martyria.pa_sign"),
            PitchDescriptor.Pa,
            MartyriaRole.Verification,
            DocumentStyles.BuiltinMusicStyleId);
        var bar = new NeumeCluster(new InlineId("inl_bar"), sec, new SignId("measure.single_bar"));
        var c2 = new NeumeCluster(new InlineId("inl_c2"), sec, new SignId("neume.ison"));
        var c3 = new NeumeCluster(new InlineId("inl_c3"), sec, new SignId("neume.apostrophos"));

        doc = doc with { Blocks = [para with { Inlines = [c1, midText, martyria, bar, c2, c3] }] };

        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);

        // Switch to Ison Mode via F10
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.F10, EditorPhysicalKey.F10, EditorKeyModifiers.None)).Handled);
        Assert.Equal(EditorMode.Ison, session.Mode);

        // From paragraph start, Space advances to c1 without modifying document
        var navToFirst = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.True(navToFirst.Handled);
        Assert.Equal(c1.Id, session.ActiveCluster?.Id);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);

        // Set Ison Pa via PhysicalKey.Digit2 with non-Latin KeySymbol (layout-independent)
        var setPa = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.None, EditorPhysicalKey.Digit2, EditorKeyModifiers.None, KeySymbol: "β"));
        Assert.Equal(EditorInputDispatchOutcome.Handled, setPa.Outcome);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
        Assert.Equal(IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")), session.ActiveCluster?.IsonChange);
        Assert.Equal(IsonLocalMarkerState.Set, session.ActiveIsonStatus.LocalState);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.LocalPitch);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.EffectivePitch);

        // Must NOT create a second voice and must NOT auto-copy IsonChange onto c2 or c3
        var updatedPara = (FlowParagraph)session.CurrentSnapshot.Document.Blocks[0];
        Assert.Single(session.CurrentSnapshot.Document.MusicSections);
        Assert.Null(((NeumeCluster)updatedPara.Inlines[4]).IsonChange);
        Assert.Null(((NeumeCluster)updatedPara.Inlines[5]).IsonChange);

        // Space skips TextRun, MartyriaNode, and measure.single_bar -> lands on c2
        var navToSecond = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.Handled, navToSecond.Outcome);
        Assert.Equal(c2.Id, session.ActiveCluster?.Id);
        Assert.Equal(new DocumentRevision(1), session.DocumentRevision);
        Assert.Equal(IsonLocalMarkerState.None, session.ActiveIsonStatus.LocalState);
        Assert.Null(session.ActiveIsonStatus.LocalPitch);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.EffectivePitch);
        Assert.False(session.ActiveIsonStatus.IsEffectiveStopped);

        // Tab advances to c3; Digit0 sets Stop Ison
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Tab, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
        Assert.Equal(c3.Id, session.ActiveCluster?.Id);
        var stopRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.Handled, stopRes.Outcome);
        Assert.Equal(new DocumentRevision(2), session.DocumentRevision);
        Assert.Equal(IsonChange.Stop(new SignId("ison.stop")), session.ActiveCluster?.IsonChange);
        Assert.Equal(IsonLocalMarkerState.Stop, session.ActiveIsonStatus.LocalState);
        Assert.Null(session.ActiveIsonStatus.EffectivePitch);
        Assert.True(session.ActiveIsonStatus.IsEffectiveStopped);

        // Space on last cluster stays on c3 and raises end-of-section indicator without creating a neume
        var atEnd = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.Handled, atEnd.Outcome);
        Assert.Equal(c3.Id, session.ActiveCluster?.Id);
        Assert.True(session.IsEndOfSectionIndicatorVisible);
        Assert.Equal(6, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);

        // Shift+Space moves back to c2 and clears end-of-section indicator
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Handled);
        Assert.Equal(c2.Id, session.ActiveCluster?.Id);
        Assert.False(session.IsEndOfSectionIndicatorVisible);

        // Shift+Digit5 sets Ison Di on c2 and advances to c3
        var setDiAdvance = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D5, EditorPhysicalKey.Digit5, EditorKeyModifiers.Shift));
        Assert.Equal(EditorInputDispatchOutcome.Handled, setDiAdvance.Outcome);
        Assert.Equal(new DocumentRevision(3), session.DocumentRevision);
        Assert.Equal(c3.Id, session.ActiveCluster?.Id);
        Assert.Equal(
            IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di")),
            ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4]).IsonChange);

        // Move back to c2 and press Backspace in Ison Mode -> clears ONLY local IsonChange, keeps cluster intact
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Tab, EditorPhysicalKey.None, EditorKeyModifiers.Shift)).Handled);
        Assert.Equal(c2.Id, session.ActiveCluster?.Id);
        var clearRes = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Backspace, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.Handled, clearRes.Outcome);
        Assert.Equal(new DocumentRevision(4), session.DocumentRevision);
        Assert.Equal(6, ((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines.Length);
        Assert.Null(session.ActiveCluster?.IsonChange);
        Assert.Equal(IsonLocalMarkerState.None, session.ActiveIsonStatus.LocalState);
        Assert.Equal(PitchDescriptor.Pa, session.ActiveIsonStatus.EffectivePitch);

        // Document remains valid
        Assert.Empty(DocumentValidator.Validate(session.CurrentSnapshot.Document, Catalog));

        // Full Undo / Redo round-trip
        Assert.True(session.Undo().IsSuccess); // Restores Set(Di) on c2
        Assert.Equal(IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di")), session.ActiveCluster?.IsonChange);

        Assert.True(session.Undo().IsSuccess); // Restores null on c2
        Assert.Null(((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4]).IsonChange);

        Assert.True(session.Undo().IsSuccess); // Removes Stop on c3
        Assert.Null(((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[5]).IsonChange);

        Assert.True(session.Undo().IsSuccess); // Removes Set(Pa) on c1
        Assert.Null(((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).IsonChange);
        Assert.False(session.CanUndo);

        // Redo all 4 operations
        Assert.True(session.Redo().IsSuccess);
        Assert.Equal(IsonChange.Set(PitchDescriptor.Pa, new SignId("ison.pa")), ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[0]).IsonChange);
        Assert.True(session.Redo().IsSuccess);
        Assert.Equal(IsonChange.Stop(new SignId("ison.stop")), ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[5]).IsonChange);
        Assert.True(session.Redo().IsSuccess);
        Assert.Equal(IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di")), ((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4]).IsonChange);
        Assert.True(session.Redo().IsSuccess);
        Assert.Null(((NeumeCluster)((FlowParagraph)session.CurrentSnapshot.Document.Blocks[0]).Inlines[4]).IsonChange);
    }

    [Fact]
    public void Ison_navigation_stays_within_active_MusicSection_and_resolves_local_vs_effective_status()
    {
        var doc = MixedDocumentFixture.Create();
        var mixedPara = doc.Blocks.OfType<FlowParagraph>().Single(static p => p.Id == new BlockId("blk_para_mixed"));
        var sec2Para = doc.Blocks.OfType<FlowParagraph>().Single(static p => p.Id == new BlockId("blk_para_sec2"));

        using var session = new EditorSession(doc, Catalog);
        session.SwitchMode(EditorMode.Ison);

        // Start on cluster 1 (Set Pa)
        session.MoveCaret(CaretPosition.AfterInline(mixedPara.Id, new InlineId("inl_neume_1")));
        var s1 = session.ActiveIsonStatus;
        Assert.Equal(IsonLocalMarkerState.Set, s1.LocalState);
        Assert.Equal(PitchDescriptor.Pa, s1.LocalPitch);
        Assert.Equal(PitchDescriptor.Pa, s1.EffectivePitch);
        Assert.False(s1.IsEffectiveStopped);

        // Next -> cluster 2 (None locally, continues Pa effectively)
        var nav2 = session.MoveToNextClusterInSection();
        Assert.Equal(IsonNavigationOutcome.Moved, nav2.Outcome);
        Assert.Equal(new InlineId("inl_neume_2"), session.ActiveCluster?.Id);
        var s2 = session.ActiveIsonStatus;
        Assert.Equal(IsonLocalMarkerState.None, s2.LocalState);
        Assert.Null(s2.LocalPitch);
        Assert.Equal(PitchDescriptor.Pa, s2.EffectivePitch);
        Assert.False(s2.IsEffectiveStopped);

        // Next -> cluster 3 (Stop locally, stopped effectively)
        var nav3 = session.MoveToNextClusterInSection();
        Assert.Equal(IsonNavigationOutcome.Moved, nav3.Outcome);
        Assert.Equal(new InlineId("inl_neume_3"), session.ActiveCluster?.Id);
        var s3 = session.ActiveIsonStatus;
        Assert.Equal(IsonLocalMarkerState.Stop, s3.LocalState);
        Assert.Null(s3.LocalPitch);
        Assert.Null(s3.EffectivePitch);
        Assert.True(s3.IsEffectiveStopped);

        // Next on last cluster in section 1 -> stays on inl_neume_3, never crosses into section 2
        var navEnd = session.MoveToNextClusterInSection();
        Assert.Equal(IsonNavigationOutcome.ReachedEndOfSection, navEnd.Outcome);
        Assert.True(navEnd.SectionEndIndicatorVisible);
        Assert.Equal(new InlineId("inl_neume_3"), session.ActiveCluster?.Id);

        // Verify section 2 cluster inherits Ni from MusicContextNode while remaining LocalState == None
        session.MoveCaret(CaretPosition.AfterInline(sec2Para.Id, new InlineId("inl_neume_sec2_1")));
        var sec2Status = session.ActiveIsonStatus;
        Assert.Equal(IsonLocalMarkerState.None, sec2Status.LocalState);
        Assert.Equal(PitchDescriptor.Ni, sec2Status.EffectivePitch);
        Assert.False(sec2Status.IsEffectiveStopped);
    }

    [Fact]
    public void Invalid_ison_operations_return_diagnostics_and_never_mutate_document()
    {
        var doc = BookDocument.CreateEmpty();
        using var session = new EditorSession(doc, Catalog);
        var controller = new EditorInputController(session, isMacOs: false);
        session.SwitchMode(EditorMode.Ison);

        // 1. No active cluster -> Set, Stop, Clear, Next all reject cleanly without mutating
        var noClusterSet = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, noClusterSet.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, noClusterSet.Diagnostic?.Code);

        var noClusterStop = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, noClusterStop.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, noClusterStop.Diagnostic?.Code);

        var noClusterClear = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Delete, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, noClusterClear.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, noClusterClear.Diagnostic?.Code);

        var noClusterNav = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, noClusterNav.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, noClusterNav.Diagnostic?.Code);
        Assert.Equal(new DocumentRevision(0), session.DocumentRevision);
        Assert.False(session.CanUndo);

        // 2. Incompatible base (measure.single_bar) -> CatIncompatibleBaseCategory
        Assert.True(session.InsertNeumeCluster(new SignId("measure.single_bar")).IsSuccess);
        var revAfterBar = session.DocumentRevision;
        var onBarSet = controller.ApplyIsonSign(new SignId("ison.ni"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, onBarSet.Outcome);
        Assert.Equal(DiagnosticCodes.CatIncompatibleBaseCategory, onBarSet.Diagnostic?.Code);

        var onBarStop = controller.ApplyIsonSign(new SignId("ison.stop"));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, onBarStop.Outcome);
        Assert.Equal(DiagnosticCodes.CatIncompatibleBaseCategory, onBarStop.Diagnostic?.Code);
        Assert.Equal(revAfterBar, session.DocumentRevision);

        // 3. Clearing a cluster with no local ison marker -> EditTargetNotFound, no revision bump
        Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
        var revAfterOligon = session.DocumentRevision;
        var clearEmpty = controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Delete, EditorPhysicalKey.None, EditorKeyModifiers.None));
        Assert.Equal(EditorInputDispatchOutcome.RejectedWithDiagnostic, clearEmpty.Outcome);
        Assert.Equal(DiagnosticCodes.EditTargetNotFound, clearEmpty.Diagnostic?.Code);
        Assert.Equal(revAfterOligon, session.DocumentRevision);

        // 4. Raw TextInput in Ison mode is ignored
        var rawText = controller.HandleTextInput(new EditorTextInputEvent("1"));
        Assert.False(rawText.Handled);
        Assert.Equal(EditorInputDispatchOutcome.Unhandled, rawText.Outcome);
        Assert.Equal(revAfterOligon, session.DocumentRevision);
    }

    [Fact]
    public void MainViewModel_ison_mode_distinguishes_None_Set_Stop_and_mutates_only_via_Core()
    {
        using var vm = new MainViewModel(
            new EditorShellController(NullOperationLogger.Instance),
            new StubBackendRuntimeRegistry(),
            NullOperationLogger.Instance,
            new StubCatalogProvider(Catalog));

        vm.NewDocumentCommand.Execute(null);
        Assert.Equal(8, vm.IsonPaletteItems.Length);

        // Insert 3 neume clusters via Core commands
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.oligon"));
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.ison"));
        vm.ApplyNeumeSignCommand.Execute(new SignId("neume.apostrophos"));

        vm.SwitchModeCommand.Execute(EditorMode.Ison);
        Assert.True(vm.IsIsonMode);
        Assert.True(vm.HasActiveCluster);

        // Currently on 3rd cluster -> None locally
        Assert.Equal(IsonLocalMarkerState.None, vm.ActiveIsonLocalState);
        Assert.True(vm.IsLocalIsonNone);
        Assert.False(vm.IsLocalIsonSet);
        Assert.False(vm.IsLocalIsonStop);
        Assert.False(vm.HasLocalIsonMarker);
        Assert.Equal(UiStrings.IsonStateNone, vm.ActiveIsonLocalStateLabel);

        // Navigate back to 1st cluster
        vm.MoveToPreviousIsonClusterCommand.Execute(null);
        vm.MoveToPreviousIsonClusterCommand.Execute(null);

        // Apply Ison Pa on cluster 1
        vm.ApplyIsonSignCommand.Execute(new SignId("ison.pa"));
        Assert.Equal(IsonLocalMarkerState.Set, vm.ActiveIsonLocalState);
        Assert.False(vm.IsLocalIsonNone);
        Assert.True(vm.IsLocalIsonSet);
        Assert.False(vm.IsLocalIsonStop);
        Assert.True(vm.HasLocalIsonMarker);
        Assert.Contains("Pa", vm.ActiveIsonLocalStateLabel, StringComparison.Ordinal);
        Assert.False(vm.HasFeedback);

        // Move to cluster 2 -> None locally, continues Pa effectively (no auto-copy!)
        vm.MoveToNextIsonClusterCommand.Execute(null);
        Assert.Equal(IsonLocalMarkerState.None, vm.ActiveIsonLocalState);
        Assert.True(vm.IsLocalIsonNone);
        Assert.False(vm.HasLocalIsonMarker);
        Assert.Contains("Pa", vm.ActiveIsonEffectiveStateLabel, StringComparison.Ordinal);
        Assert.Null(vm.ActiveSession!.ActiveCluster!.IsonChange);

        // Move to cluster 3 and Stop ison
        vm.MoveToNextIsonClusterCommand.Execute(null);
        vm.ApplyIsonSignCommand.Execute(new SignId("ison.stop"));
        Assert.Equal(IsonLocalMarkerState.Stop, vm.ActiveIsonLocalState);
        Assert.False(vm.IsLocalIsonNone);
        Assert.False(vm.IsLocalIsonSet);
        Assert.True(vm.IsLocalIsonStop);
        Assert.True(vm.HasLocalIsonMarker);
        Assert.Equal(UiStrings.IsonStateStop, vm.ActiveIsonLocalStateLabel);
        Assert.Equal(UiStrings.IsonEffectiveStopped, vm.ActiveIsonEffectiveStateLabel);

        // Clear local Stop -> None, then Undo restores Stop
        vm.ClearActiveIsonCommand.Execute(null);
        Assert.Equal(IsonLocalMarkerState.None, vm.ActiveIsonLocalState);
        Assert.True(vm.IsLocalIsonNone);
        Assert.False(vm.HasLocalIsonMarker);

        vm.UndoCommand.Execute(null);
        Assert.Equal(IsonLocalMarkerState.Stop, vm.ActiveIsonLocalState);
        Assert.True(vm.IsLocalIsonStop);

        // Test AdvanceAfterIsonChange toggle from cluster 1 -> sets Di and moves to cluster 2
        vm.MoveToPreviousIsonClusterCommand.Execute(null);
        vm.MoveToPreviousIsonClusterCommand.Execute(null);
        vm.AdvanceAfterIsonChange = true;
        vm.ApplyIsonSignCommand.Execute(new SignId("ison.di"));

        var para = (FlowParagraph)vm.ActiveSession.CurrentSnapshot.Document.Blocks[0];
        Assert.Equal(IsonChange.Set(PitchDescriptor.Di, new SignId("ison.di")), ((NeumeCluster)para.Inlines[0]).IsonChange);
        Assert.Null(((NeumeCluster)para.Inlines[1]).IsonChange);
        Assert.Equal(para.Inlines[1].Id, vm.ActiveSession.ActiveCluster!.Id);
        Assert.Equal(IsonLocalMarkerState.None, vm.ActiveIsonLocalState);
        Assert.Contains("Di", vm.ActiveIsonEffectiveStateLabel, StringComparison.Ordinal);
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }
}
