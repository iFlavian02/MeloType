using Avalonia;
using Avalonia.Input.TextInput;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;

namespace ByzWrite.Desktop.Input;

/// <summary>
/// Avalonia <see cref="TextInputMethodClient"/> bridge for IME composition, dead keys, and surrounding text.
/// </summary>
public sealed class EditorTextInputMethodClient : TextInputMethodClient
{
    private readonly Visual _visual;
    private readonly EditorInputController _controller;
    private readonly Func<Rect> _cursorRectProvider;

    public EditorTextInputMethodClient(
        Visual visual,
        EditorInputController controller,
        Func<Rect> cursorRectProvider)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(cursorRectProvider);

        _visual = visual;
        _controller = controller;
        _cursorRectProvider = cursorRectProvider;
    }

    public override Visual TextViewVisual => _visual;

    public override bool SupportsPreedit => true;

    public override bool SupportsSurroundingText => true;

    public override string SurroundingText => _controller.Session.GetSurroundingTextForIme(out _);

    public override Rect CursorRectangle => _cursorRectProvider();

    public override TextSelection Selection
    {
        get
        {
            if (_controller.Session.Mode == EditorMode.Lyrics &&
                _controller.Session.LyricsState.HasTargetCluster)
            {
                var lyricsState = _controller.Session.LyricsState;
                var startUtf16 = GraphemeHelper.GraphemeToUtf16Index(
                    lyricsState.DraftText,
                    lyricsState.SelectionStartGrapheme);
                var endUtf16 = GraphemeHelper.GraphemeToUtf16Index(
                    lyricsState.DraftText,
                    lyricsState.SelectionEndGrapheme);
                return new TextSelection(startUtf16, endUtf16);
            }

            _ = _controller.Session.GetSurroundingTextForIme(out var caretUtf16);
            return new TextSelection(caretUtf16, caretUtf16);
        }
        set
        {
            RaiseSelectionChanged();
        }
    }

    public override void SetPreeditText(string? preeditText)
        => _controller.HandlePreedit(preeditText, preeditText?.Length);

    public override void SetPreeditText(string? preeditText, int? cursorPos)
        => _controller.HandlePreedit(preeditText, cursorPos);

    public void NotifyUpdated()
    {
        RaiseCursorRectangleChanged();
        RaiseSurroundingTextChanged();
        RaiseSelectionChanged();
    }
}
