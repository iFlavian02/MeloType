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
        bool? isMacOs = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        Session = session;
        _clipboard = clipboard;
        _isMacOs = isMacOs ?? OperatingSystem.IsMacOS();
        Shortcuts = shortcuts ?? EditorShortcutMap.CreateDefault(ShortcutPreset.StandardFunctionKeys, _isMacOs);
    }

    public EditorSession Session { get; }

    public EditorShortcutMap Shortcuts { get; private set; }

    public void ApplyShortcutMap(EditorShortcutMap shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        Shortcuts = shortcuts;
    }

    public EditorInputDispatchResult HandleKeyDown(EditorKeyEvent keyEvent)
    {
        // 1. Explicit remappable mode shortcuts (F9-F12, or MacSafe Cmd/Ctrl+1..4).
        if (Shortcuts.TryMatchMode(keyEvent.Key, keyEvent.Modifiers, out var targetMode))
        {
            Session.SwitchMode(targetMode);
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
        }

        // 2. Windows AltGr is reported as Control | Alt. Never treat it as a command chord.
        if ((keyEvent.Modifiers & (EditorKeyModifiers.Control | EditorKeyModifiers.Alt)) ==
            (EditorKeyModifiers.Control | EditorKeyModifiers.Alt))
        {
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.DeferredAltGr, false);
        }

        // 3. EC11: While IME/dead-key composition is active, editing/navigation keys belong to IME.
        if (Session.IsComposing && keyEvent.Key is
                EditorKey.Space or
                EditorKey.Backspace or
                EditorKey.Delete or
                EditorKey.Enter or
                EditorKey.Left or
                EditorKey.Right or
                EditorKey.Home or
                EditorKey.End)
        {
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.DeferredToIme, false);
        }

        var primaryModifier = _isMacOs ? EditorKeyModifiers.Meta : EditorKeyModifiers.Control;
        var hasPrimaryOnly = keyEvent.Modifiers == primaryModifier;
        var hasPrimaryShift = keyEvent.Modifiers == (primaryModifier | EditorKeyModifiers.Shift);

        // 4. Undo / Redo.
        if (hasPrimaryOnly && keyEvent.Key == EditorKey.Z)
        {
            var undoResult = Session.Undo();
            return undoResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true, undoResult.Error);
        }

        if ((hasPrimaryOnly && keyEvent.Key == EditorKey.Y) ||
            (hasPrimaryShift && keyEvent.Key == EditorKey.Z))
        {
            var redoResult = Session.Redo();
            return redoResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true, redoResult.Error);
        }

        // 5. Clipboard commands (when clipboard service is attached).
        if (_clipboard is not null && hasPrimaryOnly)
        {
            if (keyEvent.Key == EditorKey.C)
            {
                var copyRes = Session.Copy(_clipboard);
                return copyRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, copyRes.Error);
            }

            if (keyEvent.Key == EditorKey.X)
            {
                var cutRes = Session.Cut(_clipboard);
                return cutRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, cutRes.Error);
            }

            if (keyEvent.Key == EditorKey.V)
            {
                var pasteRes = Session.Paste(_clipboard);
                return pasteRes.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, pasteRes.Error);
            }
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
                    return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                }

                if (!Session.Selection.IsCollapsed)
                {
                    Session.CollapseSelection();
                    return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                }

                return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            }

            if (!hasCtrlOrMeta)
            {
                switch (keyEvent.Key)
                {
                    case EditorKey.Left:
                        Session.MoveCaretLeft(hasShift);
                        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    case EditorKey.Right:
                        Session.MoveCaretRight(hasShift);
                        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    case EditorKey.Home:
                        Session.MoveCaretHome(hasShift);
                        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                    case EditorKey.End:
                        Session.MoveCaretEnd(hasShift);
                        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                }
            }
            else if ((keyEvent.Modifiers & ~EditorKeyModifiers.Shift) == primaryModifier)
            {
                if (keyEvent.Key == EditorKey.Home)
                {
                    Session.MoveCaretToDocumentStart(hasShift);
                    return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                }

                if (keyEvent.Key == EditorKey.End)
                {
                    Session.MoveCaretToDocumentEnd(hasShift);
                    return new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
                }
            }
        }

        // 7. Deletion (EC01-EC05).
        if (keyEvent.Modifiers == EditorKeyModifiers.None)
        {
            if (keyEvent.Key == EditorKey.Backspace)
            {
                var delBack = Session.DeleteBackward();
                return delBack.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delBack.Error);
            }

            if (keyEvent.Key == EditorKey.Delete)
            {
                var delFwd = Session.DeleteForward();
                return delFwd.IsSuccess
                    ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                    : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, delFwd.Error);
            }
        }

        // Never reconstruct Unicode characters from KeyDown.
        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false);
    }

    public EditorInputDispatchResult HandleTextInput(EditorTextInputEvent textEvent)
    {
        if (string.IsNullOrEmpty(textEvent.Text))
        {
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false);
        }

        // Ignore ASCII control characters emitted alongside KeyDown on some platforms.
        if (textEvent.Text.Length == 1 && char.IsControl(textEvent.Text[0]))
        {
            return new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false);
        }

        Session.ClearPreedit();

        if (Session.Mode == EditorMode.FreeText)
        {
            var insertResult = Session.InsertText(textEvent.Text);
            return insertResult.IsSuccess
                ? new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true)
                : new EditorInputDispatchResult(EditorInputDispatchOutcome.RejectedWithDiagnostic, true, insertResult.Error);
        }

        // In Neume, Ison, and (prior to S04.3) Lyrics modes, raw TextInput does not insert into document.
        return new EditorInputDispatchResult(EditorInputDispatchOutcome.Unhandled, false);
    }

    public void HandlePreedit(string? preeditText, int? cursorOffset = null)
        => Session.SetPreeditText(preeditText, cursorOffset);
}
