using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Editing;

public sealed class KoronaPromptRequestEventArgs : EventArgs
{
    public KoronaPromptRequestEventArgs(
        SignId signId,
        bool replaceConflicting,
        AnchorRole? anchorRole,
        ComponentId? existingComponentId,
        int initialAddedBeats)
    {
        SignId = signId;
        ReplaceConflicting = replaceConflicting;
        AnchorRole = anchorRole;
        ExistingComponentId = existingComponentId;
        InitialAddedBeats = initialAddedBeats;
    }

    public SignId SignId { get; }

    public bool ReplaceConflicting { get; }

    public AnchorRole? AnchorRole { get; }

    public ComponentId? ExistingComponentId { get; }

    public int InitialAddedBeats { get; }
}

/// <summary>
/// Platform-agnostic input controller enforcing strict separation between
/// <c>KeyDown</c> (commands, mode switches, navigation, deletion) and <c>TextInput</c> (composed text).
/// </summary>
public sealed class EditorInputController
{
    private static readonly SignId KoronaSignId = new("time.korona");

    private readonly IInternalClipboard? _clipboard;
    private readonly bool _isMacOs;

    public EditorInputController(
        EditorSession session,
        EditorShortcutMap? shortcuts = null,
        IInternalClipboard? clipboard = null,
        bool? isMacOs = null,
        NeumeKeyMap? neumeKeys = null,
        IsonKeyMap? isonKeys = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        Session = session;
        _clipboard = clipboard;
        _isMacOs = isMacOs ?? OperatingSystem.IsMacOS();
        Shortcuts = shortcuts ?? EditorShortcutMap.CreateDefault(ShortcutPreset.StandardFunctionKeys, _isMacOs);
        NeumeKeys = neumeKeys ?? NeumeKeyMap.FromCatalog(session.Catalog);
        NeumeMenus = NeumeInputMenuMap.FromCatalog(session.Catalog);
        IsonKeys = isonKeys ?? IsonKeyMap.FromCatalog(session.Catalog);
    }

    public EditorSession Session { get; }

    public EditorShortcutMap Shortcuts { get; private set; }

    public NeumeKeyMap NeumeKeys { get; }

    public NeumeInputMenuMap NeumeMenus { get; }

    public IsonKeyMap IsonKeys { get; }

    public NeumeMenuState? ActiveNeumeMenu { get; private set; }

    public AnchorRole? LastResolvedAnchorRole { get; private set; }

    public bool IsNeumeMenuOpen => ActiveNeumeMenu is not null;

    public IInternalClipboard? Clipboard => _clipboard;

    public EditorInputDispatchResult? LastResult { get; private set; }

    public event EventHandler<EditorInputDispatchResult>? InputDispatched;

    public event EventHandler? NeumeMenuChanged;

    public event EventHandler<KoronaPromptRequestEventArgs>? KoronaPromptRequested;

    public void DismissNeumeMenu()
    {
        if (ActiveNeumeMenu is not null)
        {
            ActiveNeumeMenu = null;
            NeumeMenuChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public EditorInputDispatchResult SelectNeumeMenuItem(NeumeMenuItem item, bool replaceConflicting = false)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (ActiveNeumeMenu is { PlacementPrompt: { } prompt } &&
            item.SignId is null &&
            item.AnchorRole is { } chosenAnchor)
        {
            DismissNeumeMenu();
            return ApplyNeumeSign(prompt.SignId, prompt.ReplaceConflicting || replaceConflicting, chosenAnchor);
        }

        if (item.SignId is { } signId)
        {
            if (ActiveNeumeMenu is { } openMenu)
            {
                return RecordAndReturn(CommitOrPromptMenuItem(openMenu, item, replaceConflicting));
            }

            DismissNeumeMenu();
            return ApplyNeumeSign(signId, replaceConflicting, item.AnchorRole);
        }

        if (item.Action is { } action)
        {
            DismissNeumeMenu();
            return RecordAndReturn(ExecuteMenuAction(action));
        }

        if (ActiveNeumeMenu is { } current && item.HasSubItems)
        {
            var idx = current.Menu.Items.IndexOf(item);
            if (idx >= 0)
            {
                SetActiveNeumeMenu(new NeumeMenuState(current.Menu, idx, 0));
                return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
            }
        }

        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
    }

    public void ApplyShortcutMap(EditorShortcutMap shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        Shortcuts = shortcuts;
    }

    public EditorInputDispatchResult ApplyNeumeSign(SignId signId, bool replaceConflicting = false)
        => ApplyNeumeSign(signId, replaceConflicting, anchorRole: null);

    public EditorInputDispatchResult ApplyNeumeSign(
        SignId signId,
        bool replaceConflicting,
        AnchorRole? anchorRole)
        => RecordAndReturn(ApplyNeumeSignCore(signId, replaceConflicting, anchorRole));

    private EditorInputDispatchResult ApplyNeumeSignCore(
        SignId signId,
        bool replaceConflicting,
        AnchorRole? anchorRole)
    {
        AnchorRole? resolvedAnchor = anchorRole;
        if (Session.Catalog.TryGetSign(signId, out var entry) && entry is not null)
        {
            resolvedAnchor = NeumePlacementRules.ResolveEffectiveAnchor(
                entry,
                Session.ActiveMartyria is not null,
                anchorRole);
        }

        LastResolvedAnchorRole = resolvedAnchor;

        if (signId == KoronaSignId
            && KoronaPromptRequested is { } handler
            && Session.ActiveCluster is { } activeCluster)
        {
            SignComponent? existingKorona = null;
            foreach (var comp in activeCluster.Components)
            {
                if (comp.SignId == KoronaSignId)
                {
                    existingKorona = comp;
                    break;
                }
            }

            handler(this, new KoronaPromptRequestEventArgs(
                signId,
                replaceConflicting,
                resolvedAnchor,
                existingKorona?.Id,
                existingKorona?.AddedBeats ?? 1));

            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
        }

        var result = Session.ApplyNeumeSign(signId, replaceConflicting, resolvedAnchor);
        return result.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, result.Error);
    }

    private EditorInputDispatchResult ExecuteMenuAction(NeumeMenuAction action)
    {
        if (action == NeumeMenuAction.ClearAccidentals)
        {
            var clearResult = Session.ClearAccidentalsOnActiveCluster();
            return clearResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, clearResult.Error);
        }

        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
    }

    private EditorInputDispatchResult CommitOrPromptMenuItem(
        NeumeMenuState current,
        NeumeMenuItem item,
        bool replaceConflicting)
    {
        if (item.SignId is not { } signId)
        {
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
        }

        if (Session.Catalog.TryGetSign(signId, out var entry) &&
            entry is not null &&
            NeumePlacementRules.RequiresPlacementPrompt(entry, Session.ActiveMartyria is not null, item.AnchorRole))
        {
            SetActiveNeumeMenu(current with
            {
                PlacementPrompt = new NeumePlacementPromptState(
                    signId,
                    item.Label,
                    SelectedIndex: 0,
                    ReplaceConflicting: replaceConflicting),
            });
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
        }

        DismissNeumeMenu();
        return ApplyNeumeSignCore(signId, replaceConflicting, item.AnchorRole);
    }

    public EditorInputDispatchResult InsertComputedMartyria()
    {
        var result = Session.InsertComputedMartyria();
        return RecordAndReturn(result.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, result.Error));
    }

    public EditorInputDispatchResult ApplyIsonSign(SignId signId, bool advanceToNextCluster = false)
    {
        var result = Session.ApplyIsonSign(signId, advanceToNextCluster);
        return RecordAndReturn(result.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, result.Error));
    }

    public EditorInputDispatchResult ClearActiveIson()
    {
        var result = Session.ClearIsonOnActiveCluster();
        return RecordAndReturn(result.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, result.Error));
    }

    public EditorInputDispatchResult MoveToNextIsonCluster()
    {
        var nav = Session.MoveToNextClusterInSection();
        return RecordAndReturn(nav.Outcome == IsonNavigationOutcome.NoClusterInSection
            ? new EditorInputDispatchResult(
                EditorInputDispatchOutcome.RejectedWithDiagnostic,
                true,
                Diagnostic.Warning(
                    Core.Validation.DiagnosticCodes.EditTargetNotFound,
                    "No NeumeCluster available ahead in the current chant section."))
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
    }

    public EditorInputDispatchResult MoveToPreviousIsonCluster()
    {
        var nav = Session.MoveToPreviousClusterInSection();
        return RecordAndReturn(nav.Outcome == IsonNavigationOutcome.NoClusterInSection
            ? new EditorInputDispatchResult(
                EditorInputDispatchOutcome.RejectedWithDiagnostic,
                true,
                Diagnostic.Warning(
                    Core.Validation.DiagnosticCodes.EditTargetNotFound,
                    "No NeumeCluster available before the caret in the current chant section."))
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
    }

    public EditorInputDispatchResult Copy()
    {
        if (_clipboard is null)
        {
            return RecordAndReturn(new EditorInputDispatchResult(
                EditorInputDispatchOutcome.RejectedWithDiagnostic,
                true,
                Diagnostic.Warning(Core.Validation.DiagnosticCodes.ClipEmptyPayload, "Clipboard service is not configured.")));
        }

        var res = Session.Copy(_clipboard);
        return RecordAndReturn(res.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
    }

    public EditorInputDispatchResult Cut()
    {
        if (_clipboard is null)
        {
            return RecordAndReturn(new EditorInputDispatchResult(
                EditorInputDispatchOutcome.RejectedWithDiagnostic,
                true,
                Diagnostic.Warning(Core.Validation.DiagnosticCodes.ClipEmptyPayload, "Clipboard service is not configured.")));
        }

        var res = Session.Cut(_clipboard);
        return RecordAndReturn(res.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
    }

    public EditorInputDispatchResult Paste()
    {
        if (_clipboard is null)
        {
            return RecordAndReturn(new EditorInputDispatchResult(
                EditorInputDispatchOutcome.RejectedWithDiagnostic,
                true,
                Diagnostic.Warning(Core.Validation.DiagnosticCodes.ClipEmptyPayload, "Clipboard service is not configured.")));
        }

        var res = Session.Paste(_clipboard);
        return RecordAndReturn(res.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
    }

    public EditorInputDispatchResult SelectAll()
    {
        Session.SelectAll();
        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
    }

    public EditorInputDispatchResult ResetPosition(VisualAdjustmentTarget? target = null)
    {
        var res = Session.ResetPosition(target);
        return RecordAndReturn(res.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
    }

    public EditorInputDispatchResult ResetAllClusterPositions()
    {
        var res = Session.ResetAllClusterPositions();
        return RecordAndReturn(res.IsSuccess
            ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
            : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
    }

    public EditorInputDispatchResult HandleKeyDown(EditorKeyEvent keyEvent)
    {
        // 0. EC16: Escape cancels an active visual adjustment drag before any other handler.
        if (Session.IsDraggingVisualAdjustment &&
            keyEvent.Key == EditorKey.Escape &&
            keyEvent.Modifiers == EditorKeyModifiers.None)
        {
            Session.CancelVisualDrag();
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
        }

        // 1. Explicit remappable mode shortcuts (F9-F12, or MacSafe Cmd/Ctrl+1..4).
        if (Shortcuts.TryMatchMode(keyEvent.Key, keyEvent.Modifiers, out var targetMode))
        {
            DismissNeumeMenu();
            Session.SwitchMode(targetMode);
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
        }

        // 2. Windows AltGr is reported as Control | Alt. Never treat it as a command chord.
        if ((keyEvent.Modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Alt)) ==
            (EditorKeyModifiers.Control | EditorKeyModifiers.Alt))
        {
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.DeferredAltGr, false));
        }

        // 3. EC11: While IME/dead-key composition is active, editing/navigation keys belong to IME.
        if (Session.IsComposing && keyEvent.Key is
                EditorKey.Space or
                EditorKey.Backspace or
                EditorKey.Delete or
                EditorKey.Enter or
                EditorKey.Tab or
                EditorKey.Left or
                EditorKey.Right or
                EditorKey.Up or
                EditorKey.Down or
                EditorKey.PageUp or
                EditorKey.PageDown or
                EditorKey.Home or
                EditorKey.End)
        {
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.DeferredToIme, false));
        }

        var primaryModifier = _isMacOs ? EditorKeyModifiers.Meta : EditorKeyModifiers.Control;
        var hasPrimaryOnly = keyEvent.Modifiers == primaryModifier;
        var hasPrimaryShift = keyEvent.Modifiers == (primaryModifier | EditorKeyModifiers.Shift);

        // 4. Undo / Redo.
        if (hasPrimaryOnly && keyEvent.Key == EditorKey.Z)
        {
            var undoResult = Session.Undo();
            return RecordAndReturn(undoResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true, undoResult.Error));
        }

        if ((hasPrimaryOnly && keyEvent.Key == EditorKey.Y) ||
            (hasPrimaryShift && keyEvent.Key == EditorKey.Z))
        {
            var redoResult = Session.Redo();
            return RecordAndReturn(redoResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true, redoResult.Error));
        }

        // 5. Select All & Clipboard commands (when clipboard service is attached).
        if (hasPrimaryOnly && keyEvent.Key == EditorKey.A)
        {
            Session.SelectAll();
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
        }

        if (_clipboard is not null && hasPrimaryOnly)
        {
            if (keyEvent.Key == EditorKey.C)
            {
                var copyRes = Session.Copy(_clipboard);
                return RecordAndReturn(copyRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, copyRes.Error));
            }

            if (keyEvent.Key == EditorKey.X)
            {
                var cutRes = Session.Cut(_clipboard);
                return RecordAndReturn(cutRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, cutRes.Error));
            }

            if (keyEvent.Key == EditorKey.V)
            {
                var pasteRes = Session.Paste(_clipboard);
                return RecordAndReturn(pasteRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, pasteRes.Error));
            }
        }

        // 5b. Lyrics Mode anchored syllable field commands & navigation (EC10-EC12).
        if (Session.Mode == EditorMode.Lyrics && TryHandleLyricsKeyDown(keyEvent, out var lyricsResult))
        {
            return RecordAndReturn(lyricsResult);
        }

        // 5c. Active Melodos Neume Mode popup menu navigation & selection.
        if (Session.Mode == EditorMode.Neume && ActiveNeumeMenu is not null)
        {
            if (TryHandleActiveNeumeMenuKeyDown(keyEvent, out var menuResult))
            {
                return RecordAndReturn(menuResult);
            }
        }
        else if (Session.Mode != EditorMode.Neume && ActiveNeumeMenu is not null)
        {
            DismissNeumeMenu();
        }

        // 6. Caret navigation & selection collapse.
        var hasShift = (keyEvent.Modifiers & EditorKeyModifiers.Shift) == EditorKeyModifiers.Shift;
        var hasAlt = (keyEvent.Modifiers & EditorKeyModifiers.Alt) == EditorKeyModifiers.Alt;
        var hasCtrlOrMeta = (keyEvent.Modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Meta)) != 0;

        if (!hasAlt)
        {
            if (keyEvent.Key == EditorKey.Escape && keyEvent.Modifiers == EditorKeyModifiers.None)
            {
                if (Session.IsComposing)
                {
                    Session.ClearPreedit();
                    return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                }

                if (!Session.Selection.IsCollapsed)
                {
                    Session.CollapseSelection();
                    return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                }

                return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
            }

            if (!hasCtrlOrMeta)
            {
                switch (keyEvent.Key)
                {
                    case EditorKey.Left:
                        Session.MoveCaretLeft(hasShift);
                        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                    case EditorKey.Right:
                        Session.MoveCaretRight(hasShift);
                        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                    case EditorKey.Home:
                        Session.MoveCaretHome(hasShift);
                        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                    case EditorKey.End:
                        Session.MoveCaretEnd(hasShift);
                        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                }
            }
            else if ((keyEvent.Modifiers & ~EditorKeyModifiers.Shift) == primaryModifier)
            {
                if (keyEvent.Key == EditorKey.Home)
                {
                    Session.MoveCaretToDocumentStart(hasShift);
                    return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                }

                if (keyEvent.Key == EditorKey.End)
                {
                    Session.MoveCaretToDocumentEnd(hasShift);
                    return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
                }
            }
        }

        // 7a. Ison Mode commands: local clear (Backspace/Delete), cluster navigation (Space/Tab/Enter), and mapped PhysicalKeys.
        if (Session.Mode == EditorMode.Ison)
        {
            if (keyEvent.Modifiers == EditorKeyModifiers.None &&
                keyEvent.Key is EditorKey.Backspace or EditorKey.Delete &&
                Session.Selection.IsCollapsed)
            {
                return ClearActiveIson();
            }

            if (keyEvent.Modifiers == EditorKeyModifiers.None &&
                keyEvent.Key is EditorKey.Space or EditorKey.Tab or EditorKey.Enter)
            {
                return MoveToNextIsonCluster();
            }

            if (keyEvent.Modifiers == EditorKeyModifiers.Shift &&
                keyEvent.Key is EditorKey.Space or EditorKey.Tab)
            {
                return MoveToPreviousIsonCluster();
            }

            if (keyEvent.Modifiers is EditorKeyModifiers.None or EditorKeyModifiers.Shift)
            {
                var effectivePhysical = ResolveEffectivePhysicalKey(keyEvent.PhysicalKey, keyEvent.Key);
                if (effectivePhysical != EditorPhysicalKey.None &&
                    IsonKeys.TryResolve(effectivePhysical, EditorKeyModifiers.None, out var isonItem) &&
                    isonItem is not null)
                {
                    return ApplyIsonSign(
                        isonItem.SignId,
                        advanceToNextCluster: keyEvent.Modifiers == EditorKeyModifiers.Shift);
                }
            }
        }

        // 7. Deletion (EC01-EC05) & Neume Mode component removal (Shift+Backspace).
        if (Session.Mode == EditorMode.Neume &&
            keyEvent.Key == EditorKey.Backspace &&
            keyEvent.Modifiers == EditorKeyModifiers.Shift)
        {
            var remComp = Session.SelectedVisualTarget is
                {
                    Kind: VisualAdjustmentTargetKind.Component,
                    ComponentId: { } selectedCompId,
                } &&
                Session.ActiveCluster is { } activeCluster &&
                Session.SelectedVisualTarget.ClusterId == activeCluster.Id
                ? Session.RemoveComponentFromActiveCluster(selectedCompId)
                : Session.RemoveLastComponentFromActiveCluster();
            return RecordAndReturn(remComp.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, remComp.Error));
        }

        if (keyEvent.Modifiers == EditorKeyModifiers.None)
        {
            if (keyEvent.Key == EditorKey.Backspace)
            {
                var delBack = Session.DeleteBackward();
                return RecordAndReturn(delBack.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delBack.Error));
            }

            if (keyEvent.Key == EditorKey.Delete)
            {
                var delFwd = Session.DeleteForward();
                return RecordAndReturn(delFwd.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delFwd.Error));
            }
        }

        // 8. Free Text Mode formatting shortcuts (Ctrl/Cmd+B/I/U) and breaks (Enter / Shift+Enter).
        if (Session.Mode == EditorMode.FreeText)
        {
            if (hasPrimaryOnly)
            {
                if (keyEvent.Key == EditorKey.B)
                {
                    var res = Session.ToggleBold();
                    return RecordAndReturn(res.IsSuccess
                        ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                        : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
                }

                if (keyEvent.Key == EditorKey.I)
                {
                    var res = Session.ToggleItalic();
                    return RecordAndReturn(res.IsSuccess
                        ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                        : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
                }

                if (keyEvent.Key == EditorKey.U)
                {
                    var res = Session.ToggleUnderline();
                    return RecordAndReturn(res.IsSuccess
                        ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                        : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, res.Error));
                }
            }

            if (keyEvent.Key == EditorKey.Enter)
            {
                if (keyEvent.Modifiers == EditorKeyModifiers.None)
                {
                    var splitRes = Session.InsertParagraphBreak();
                    return RecordAndReturn(splitRes.IsSuccess
                        ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                        : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, splitRes.Error));
                }

                if (keyEvent.Modifiers == EditorKeyModifiers.Shift)
                {
                    var breakRes = Session.InsertSoftLineBreak();
                    return RecordAndReturn(breakRes.IsSuccess
                        ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                        : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, breakRes.Error));
                }
            }
        }

        // 9. Neume Mode Melodos menu & direct PhysicalKey dispatch (layout-independent).
        if (Session.Mode == EditorMode.Neume &&
            (keyEvent.Modifiers == EditorKeyModifiers.None || keyEvent.Modifiers == EditorKeyModifiers.Shift))
        {
            var effectivePhysical = ResolveEffectivePhysicalKey(keyEvent.PhysicalKey, keyEvent.Key);
            if (effectivePhysical == EditorPhysicalKey.KeyM)
            {
                return InsertComputedMartyria();
            }

            if (effectivePhysical != EditorPhysicalKey.None &&
                NeumeMenus.TryGetMenu(effectivePhysical, out var menu) &&
                menu is not null)
            {
                SetActiveNeumeMenu(new NeumeMenuState(menu, menu.InitialSelectedIndex));
                return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
            }

            if (effectivePhysical != EditorPhysicalKey.None &&
                NeumeMenus.TryGetDirectSign(effectivePhysical, out var directSignId))
            {
                return ApplyNeumeSign(
                    directSignId,
                    replaceConflicting: keyEvent.Modifiers == EditorKeyModifiers.Shift);
            }
        }

        // Never reconstruct Unicode characters from KeyDown.
        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false));
    }

    public EditorInputDispatchResult HandleTextInput(EditorTextInputEvent textEvent)
    {
        if (string.IsNullOrEmpty(textEvent.Text))
        {
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false));
        }

        // Ignore ASCII control characters emitted alongside KeyDown on some platforms.
        if (textEvent.Text.Length == 1 && char.IsControl(textEvent.Text[0]))
        {
            return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false));
        }

        Session.ClearPreedit();

        if (Session.Mode == EditorMode.FreeText)
        {
            var insertResult = Session.InsertText(textEvent.Text);
            return RecordAndReturn(insertResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, insertResult.Error));
        }

        if (Session.Mode == EditorMode.Lyrics)
        {
            // EC10: Never insert bare whitespace (e.g. trailing WM_CHAR from Space) into the syllable field.
            if (string.IsNullOrWhiteSpace(textEvent.Text))
            {
                return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true));
            }

            var lyricsInsert = Session.InsertLyricsText(textEvent.Text);
            return RecordAndReturn(lyricsInsert.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, lyricsInsert.Error));
        }

        // In Neume and Ison modes, raw TextInput does not insert into document.
        return RecordAndReturn(new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false));
    }

    public void HandlePreedit(string? preeditText, int? cursorOffset = null)
        => Session.SetPreeditText(preeditText, cursorOffset);

    private bool TryHandleLyricsKeyDown(EditorKeyEvent keyEvent, out EditorInputDispatchResult result)
    {
        var hasShift = (keyEvent.Modifiers & EditorKeyModifiers.Shift) == EditorKeyModifiers.Shift;
        var hasAlt = (keyEvent.Modifiers & EditorKeyModifiers.Alt) == EditorKeyModifiers.Alt;
        var hasCtrlOrMeta = (keyEvent.Modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Meta)) != 0;

        if (keyEvent.Modifiers == EditorKeyModifiers.None)
        {
            if (keyEvent.Key == EditorKey.Space || keyEvent.Key == EditorKey.Tab)
            {
                var advanceRes = Session.CommitAndAdvanceLyrics();
                result = advanceRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, advanceRes.Error);
                return true;
            }

            if (keyEvent.Key == EditorKey.Enter)
            {
                var commitRes = Session.CommitLyrics();
                result = commitRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, commitRes.Error);
                return true;
            }

            if (keyEvent.Key == EditorKey.Escape)
            {
                if (Session.IsComposing)
                {
                    Session.ClearPreedit();
                }
                else if (Session.LyricsState.IsDirty)
                {
                    Session.CancelLyricsDraft();
                }
                else if (Session.LyricsState.HasSelection)
                {
                    Session.CollapseLyricsSelection();
                }

                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            if (keyEvent.Key == EditorKey.Backspace)
            {
                if (!Session.LyricsState.HasTargetCluster)
                {
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
                }

                var delBack = Session.DeleteLyricsBackward();
                result = delBack.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delBack.Error);
                return true;
            }

            if (keyEvent.Key == EditorKey.Delete)
            {
                if (!Session.LyricsState.HasTargetCluster)
                {
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
                }

                var delFwd = Session.DeleteLyricsForward();
                result = delFwd.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delFwd.Error);
                return true;
            }
        }

        if (keyEvent.Modifiers == EditorKeyModifiers.Shift && keyEvent.Key == EditorKey.Tab)
        {
            var prevRes = Session.CommitAndMoveToPreviousLyrics();
            result = prevRes.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, prevRes.Error);
            return true;
        }

        if (!hasAlt && !hasCtrlOrMeta && Session.LyricsState.HasTargetCluster)
        {
            switch (keyEvent.Key)
            {
                case EditorKey.Left:
                    Session.MoveLyricsCaretLeft(hasShift);
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
                case EditorKey.Right:
                    Session.MoveLyricsCaretRight(hasShift);
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
                case EditorKey.Home:
                    Session.MoveLyricsCaretHome(hasShift);
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
                case EditorKey.End:
                    Session.MoveLyricsCaretEnd(hasShift);
                    result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    return true;
            }
        }

        result = default!;
        return false;
    }

    private void SetActiveNeumeMenu(NeumeMenuState? state)
    {
        ActiveNeumeMenu = state;
        NeumeMenuChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryHandleActiveNeumeMenuKeyDown(EditorKeyEvent keyEvent, out EditorInputDispatchResult result)
    {
        var current = ActiveNeumeMenu!;
        var hasAlt = (keyEvent.Modifiers & EditorKeyModifiers.Alt) == EditorKeyModifiers.Alt;
        var hasCtrlOrMeta = (keyEvent.Modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Meta)) != 0;
        var hasShift = (keyEvent.Modifiers & EditorKeyModifiers.Shift) == EditorKeyModifiers.Shift;

        if (hasAlt || hasCtrlOrMeta)
        {
            DismissNeumeMenu();
            result = default!;
            return false;
        }

        var effectivePhysical = ResolveEffectivePhysicalKey(keyEvent.PhysicalKey, keyEvent.Key);

        // Two-step placement prompt stage (Above / Below)
        if (current.PlacementPrompt is { } prompt)
        {
            if (keyEvent.Key == EditorKey.Escape)
            {
                DismissNeumeMenu();
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            if (keyEvent.Key == EditorKey.Left)
            {
                SetActiveNeumeMenu(current with { PlacementPrompt = null });
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            if (keyEvent.Key is EditorKey.Up or EditorKey.Down)
            {
                var nextIdx = (prompt.SelectedIndex + 1) % NeumePlacementPromptState.Options.Length;
                SetActiveNeumeMenu(current with { PlacementPrompt = prompt with { SelectedIndex = nextIdx } });
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            if (keyEvent.Key is EditorKey.Enter or EditorKey.Space)
            {
                DismissNeumeMenu();
                result = ApplyNeumeSignCore(prompt.SignId, prompt.ReplaceConflicting || hasShift, prompt.SelectedAnchorRole);
                return true;
            }

            if (effectivePhysical == EditorPhysicalKey.Digit1)
            {
                DismissNeumeMenu();
                result = ApplyNeumeSignCore(prompt.SignId, prompt.ReplaceConflicting || hasShift, AnchorRole.Above);
                return true;
            }

            if (effectivePhysical == EditorPhysicalKey.Digit2)
            {
                DismissNeumeMenu();
                result = ApplyNeumeSignCore(prompt.SignId, prompt.ReplaceConflicting || hasShift, AnchorRole.Below);
                return true;
            }

            if (effectivePhysical is
                EditorPhysicalKey.Digit0 or EditorPhysicalKey.Digit3 or EditorPhysicalKey.Digit4 or
                EditorPhysicalKey.Digit5 or EditorPhysicalKey.Digit6 or EditorPhysicalKey.Digit7 or
                EditorPhysicalKey.Digit8 or EditorPhysicalKey.Digit9)
            {
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            if (effectivePhysical != EditorPhysicalKey.None &&
                effectivePhysical != current.Menu.TriggerKey &&
                NeumeMenus.TryGetMenu(effectivePhysical, out var nextMenuFromPrompt) &&
                nextMenuFromPrompt is not null)
            {
                SetActiveNeumeMenu(new NeumeMenuState(nextMenuFromPrompt, nextMenuFromPrompt.InitialSelectedIndex));
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            DismissNeumeMenu();
            result = default!;
            return false;
        }

        if (keyEvent.Key == EditorKey.Escape)
        {
            DismissNeumeMenu();
            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        if (keyEvent.Key == EditorKey.Down)
        {
            if (current.IsSubmenuOpen)
            {
                var subCount = current.ActiveTopItem.SubItems.Length;
                if (subCount > 0)
                {
                    var nextSub = (current.SubmenuSelectedIndex!.Value + 1) % subCount;
                    SetActiveNeumeMenu(current with { SubmenuSelectedIndex = nextSub });
                }
            }
            else
            {
                var nextIdx = (current.SelectedIndex + 1) % current.Menu.Items.Length;
                SetActiveNeumeMenu(new NeumeMenuState(current.Menu, nextIdx));
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        if (keyEvent.Key == EditorKey.Up)
        {
            if (current.IsSubmenuOpen)
            {
                var subCount = current.ActiveTopItem.SubItems.Length;
                if (subCount > 0)
                {
                    var prevSub = (current.SubmenuSelectedIndex!.Value - 1 + subCount) % subCount;
                    SetActiveNeumeMenu(current with { SubmenuSelectedIndex = prevSub });
                }
            }
            else
            {
                var prevIdx = (current.SelectedIndex - 1 + current.Menu.Items.Length) % current.Menu.Items.Length;
                SetActiveNeumeMenu(new NeumeMenuState(current.Menu, prevIdx));
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        if (keyEvent.Key == EditorKey.Right)
        {
            if (!current.IsSubmenuOpen && current.ActiveTopItem.IsSubmenu && current.ActiveTopItem.HasSubItems)
            {
                SetActiveNeumeMenu(current with { SubmenuSelectedIndex = 0 });
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        if (keyEvent.Key == EditorKey.Left)
        {
            if (current.IsSubmenuOpen)
            {
                SetActiveNeumeMenu(current with { SubmenuSelectedIndex = null });
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        if (keyEvent.Key is EditorKey.Enter or EditorKey.Space)
        {
            if (current.IsSubmenuOpen)
            {
                if (current.ActiveSubItem is { SignId: not null } subItem)
                {
                    result = CommitOrPromptMenuItem(current, subItem, hasShift);
                    return true;
                }
            }
            else if (current.ActiveTopItem is { SignId: not null } topItem)
            {
                result = CommitOrPromptMenuItem(current, topItem, hasShift);
                return true;
            }
            else if (current.ActiveTopItem.IsSubmenu && current.ActiveTopItem.HasSubItems)
            {
                SetActiveNeumeMenu(current with { SubmenuSelectedIndex = 0 });
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }
            else if (current.ActiveTopItem.Action is { } topAction)
            {
                DismissNeumeMenu();
                result = ExecuteMenuAction(topAction);
                return true;
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        // Pressing the same trigger key again commits/prompts the initial item (or executes its action).
        if (effectivePhysical == current.Menu.TriggerKey &&
            current.Menu.Items.Length > current.Menu.InitialSelectedIndex)
        {
            var initialItem = current.Menu.Items[current.Menu.InitialSelectedIndex];
            if (initialItem.SignId is not null)
            {
                result = CommitOrPromptMenuItem(current, initialItem, hasShift);
                return true;
            }

            if (initialItem.Action is { } initialAction)
            {
                DismissNeumeMenu();
                result = ExecuteMenuAction(initialAction);
                return true;
            }
        }

        // Quick-pick non-digit item shortcuts (e.g. O -> P for Oligon over Petaste, I -> O -> O/1 for Ison over Oligon) before switching menus.
        if (effectivePhysical != EditorPhysicalKey.None &&
            effectivePhysical is not (
                EditorPhysicalKey.Digit0 or EditorPhysicalKey.Digit1 or EditorPhysicalKey.Digit2 or
                EditorPhysicalKey.Digit3 or EditorPhysicalKey.Digit4 or EditorPhysicalKey.Digit5 or
                EditorPhysicalKey.Digit6 or EditorPhysicalKey.Digit7 or EditorPhysicalKey.Digit8 or
                EditorPhysicalKey.Digit9))
        {
            if (current.IsSubmenuOpen)
            {
                foreach (var subItem in current.ActiveTopItem.SubItems)
                {
                    if (subItem.QuickKey == effectivePhysical && subItem.SignId is not null)
                    {
                        result = CommitOrPromptMenuItem(current, subItem, hasShift);
                        return true;
                    }
                }
            }
            else
            {
                for (var i = 0; i < current.Menu.Items.Length; i++)
                {
                    var topItem = current.Menu.Items[i];
                    if (topItem.QuickKey != effectivePhysical)
                    {
                        continue;
                    }

                    if (topItem.SignId is not null)
                    {
                        result = CommitOrPromptMenuItem(current, topItem, hasShift);
                        return true;
                    }

                    if (topItem.IsSubmenu && topItem.HasSubItems)
                    {
                        SetActiveNeumeMenu(new NeumeMenuState(current.Menu, i, 0));
                        result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                        return true;
                    }
                }
            }
        }

        // Quick-pick digits inside the open submenu or top-level menu.
        // Single match -> commit/prompt immediately; multiple matches -> highlight and cycle.
        if (effectivePhysical is
            EditorPhysicalKey.Digit0 or EditorPhysicalKey.Digit1 or EditorPhysicalKey.Digit2 or
            EditorPhysicalKey.Digit3 or EditorPhysicalKey.Digit4 or EditorPhysicalKey.Digit5 or
            EditorPhysicalKey.Digit6 or EditorPhysicalKey.Digit7 or EditorPhysicalKey.Digit8 or
            EditorPhysicalKey.Digit9)
        {
            var itemsToSearch = current.IsSubmenuOpen
                ? current.ActiveTopItem.SubItems
                : current.Menu.Items;

            var matchingIndices = new List<int>();
            for (var i = 0; i < itemsToSearch.Length; i++)
            {
                if (itemsToSearch[i].QuickKey == effectivePhysical &&
                    (itemsToSearch[i].SignId is not null || itemsToSearch[i].Action is not null))
                {
                    matchingIndices.Add(i);
                }
            }

            if (matchingIndices.Count == 1)
            {
                var matchedItem = itemsToSearch[matchingIndices[0]];
                if (matchedItem.Action is { } matchedAction)
                {
                    DismissNeumeMenu();
                    result = ExecuteMenuAction(matchedAction);
                    return true;
                }

                result = CommitOrPromptMenuItem(current, matchedItem, hasShift);
                return true;
            }

            if (matchingIndices.Count > 1)
            {
                var currentIdx = current.IsSubmenuOpen
                    ? current.SubmenuSelectedIndex!.Value
                    : current.SelectedIndex;
                var pos = matchingIndices.IndexOf(currentIdx);
                var nextIdx = pos < 0
                    ? matchingIndices[0]
                    : matchingIndices[(pos + 1) % matchingIndices.Count];

                SetActiveNeumeMenu(current.IsSubmenuOpen
                    ? current with { SubmenuSelectedIndex = nextIdx }
                    : new NeumeMenuState(current.Menu, nextIdx));
                result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                return true;
            }

            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        // Pressing another menu trigger switches directly to that menu.
        if (effectivePhysical != EditorPhysicalKey.None &&
            NeumeMenus.TryGetMenu(effectivePhysical, out var nextMenu) &&
            nextMenu is not null)
        {
            SetActiveNeumeMenu(new NeumeMenuState(nextMenu, nextMenu.InitialSelectedIndex));
            result = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            return true;
        }

        // Any other key dismisses the menu and falls through to normal dispatch.
        DismissNeumeMenu();
        result = default!;
        return false;
    }

    private EditorInputDispatchResult RecordAndReturn(EditorInputDispatchResult result)
    {
        LastResult = result;
        InputDispatched?.Invoke(this, result);
        return result;
    }

    private static EditorPhysicalKey ResolveEffectivePhysicalKey(EditorPhysicalKey physicalKey, EditorKey key)
    {
        if (physicalKey != EditorPhysicalKey.None)
        {
            return physicalKey;
        }

        return key switch
        {
            EditorKey.D0 => EditorPhysicalKey.Digit0,
            EditorKey.D1 => EditorPhysicalKey.Digit1,
            EditorKey.D2 => EditorPhysicalKey.Digit2,
            EditorKey.D3 => EditorPhysicalKey.Digit3,
            EditorKey.D4 => EditorPhysicalKey.Digit4,
            EditorKey.D5 => EditorPhysicalKey.Digit5,
            EditorKey.D6 => EditorPhysicalKey.Digit6,
            EditorKey.D7 => EditorPhysicalKey.Digit7,
            EditorKey.D8 => EditorPhysicalKey.Digit8,
            EditorKey.D9 => EditorPhysicalKey.Digit9,
            EditorKey.A => EditorPhysicalKey.KeyA,
            EditorKey.B => EditorPhysicalKey.KeyB,
            EditorKey.C => EditorPhysicalKey.KeyC,
            EditorKey.D => EditorPhysicalKey.KeyD,
            EditorKey.E => EditorPhysicalKey.KeyE,
            EditorKey.F => EditorPhysicalKey.KeyF,
            EditorKey.G => EditorPhysicalKey.KeyG,
            EditorKey.H => EditorPhysicalKey.KeyH,
            EditorKey.I => EditorPhysicalKey.KeyI,
            EditorKey.J => EditorPhysicalKey.KeyJ,
            EditorKey.K => EditorPhysicalKey.KeyK,
            EditorKey.L => EditorPhysicalKey.KeyL,
            EditorKey.M => EditorPhysicalKey.KeyM,
            EditorKey.N => EditorPhysicalKey.KeyN,
            EditorKey.O => EditorPhysicalKey.KeyO,
            EditorKey.P => EditorPhysicalKey.KeyP,
            EditorKey.Q => EditorPhysicalKey.KeyQ,
            EditorKey.R => EditorPhysicalKey.KeyR,
            EditorKey.S => EditorPhysicalKey.KeyS,
            EditorKey.T => EditorPhysicalKey.KeyT,
            EditorKey.U => EditorPhysicalKey.KeyU,
            EditorKey.V => EditorPhysicalKey.KeyV,
            EditorKey.W => EditorPhysicalKey.KeyW,
            EditorKey.X => EditorPhysicalKey.KeyX,
            EditorKey.Y => EditorPhysicalKey.KeyY,
            EditorKey.Z => EditorPhysicalKey.KeyZ,
            EditorKey.OemCloseBrackets => EditorPhysicalKey.OemCloseBrackets,
            EditorKey.OemQuotes => EditorPhysicalKey.OemQuotes,
            EditorKey.OemComma => EditorPhysicalKey.OemComma,
            EditorKey.OemPeriod => EditorPhysicalKey.Period,
            EditorKey.OemBackslash => EditorPhysicalKey.Backslash,
            EditorKey.OemEqual => EditorPhysicalKey.Equal,
            _ => EditorPhysicalKey.None,
        };
    }
}
