using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Editing;

/// <summary>
/// Platform-agnostic input controller enforcing strict separation between
/// <c>KeyDown</c> (commands, mode switches, navigation, deletion) and <c>TextInput</c> (composed text).
/// </summary>
public sealed class EditorInputController
{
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
        IsonKeys = isonKeys ?? IsonKeyMap.FromCatalog(session.Catalog);
    }

    public EditorSession Session { get; }

    public EditorShortcutMap Shortcuts { get; private set; }

    public NeumeKeyMap NeumeKeys { get; }

    public IsonKeyMap IsonKeys { get; }

    public IInternalClipboard? Clipboard => _clipboard;

    public EditorInputDispatchResult? LastResult { get; private set; }

    public event EventHandler<EditorInputDispatchResult>? InputDispatched;

    public void ApplyShortcutMap(EditorShortcutMap shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        Shortcuts = shortcuts;
    }

    public EditorInputDispatchResult ApplyNeumeSign(SignId signId, bool replaceConflicting = false)
    {
        var result = Session.ApplyNeumeSign(signId, replaceConflicting);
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

        // 9. Neume Mode mapped PhysicalKey dispatch (layout-independent).
        if (Session.Mode == EditorMode.Neume &&
            (keyEvent.Modifiers == EditorKeyModifiers.None || keyEvent.Modifiers == EditorKeyModifiers.Shift))
        {
            var effectivePhysical = ResolveEffectivePhysicalKey(keyEvent.PhysicalKey, keyEvent.Key);
            if (effectivePhysical != EditorPhysicalKey.None &&
                NeumeKeys.TryResolve(effectivePhysical, EditorKeyModifiers.None, out var signEntry) &&
                signEntry is not null)
            {
                return ApplyNeumeSign(
                    signEntry.SignId,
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
            EditorKey.OemBackslash => EditorPhysicalKey.Backslash,
            EditorKey.OemEqual => EditorPhysicalKey.Equal,
            _ => EditorPhysicalKey.None,
        };
    }
}
