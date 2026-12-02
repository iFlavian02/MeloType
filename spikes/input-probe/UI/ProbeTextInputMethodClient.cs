using Avalonia;
using Avalonia.Input.TextInput;
using Avalonia.VisualTree;
using ByzWrite.Spikes.InputProbe.Services;

namespace ByzWrite.Spikes.InputProbe.UI;

public sealed class ProbeTextInputMethodClient : TextInputMethodClient
{
    private readonly Visual _visual;
    private readonly InputProbeController _controller;
    private readonly Func<Rect> _cursorRectProvider;

    public ProbeTextInputMethodClient(
        Visual visual,
        InputProbeController controller,
        Func<Rect> cursorRectProvider)
    {
        _visual = visual;
        _controller = controller;
        _cursorRectProvider = cursorRectProvider;
    }

    public override Visual TextViewVisual => _visual;

    public override bool SupportsPreedit => true;

    public override bool SupportsSurroundingText => true;

    public override string SurroundingText => _controller.GetSurroundingTextForIme();

    public override Rect CursorRectangle => _cursorRectProvider();

    public override TextSelection Selection
    {
        get
        {
            int len = SurroundingText.Length;
            return new TextSelection(len, len);
        }
        set
        {
            RaiseSelectionChanged();
        }
    }

    public override void SetPreeditText(string? preeditText)
    {
        _controller.SetPreeditText(preeditText, preeditText?.Length);
    }

    public override void SetPreeditText(string? preeditText, int? cursorPos)
    {
        _controller.SetPreeditText(preeditText, cursorPos);
    }

    public void NotifyUpdated()
    {
        RaiseCursorRectangleChanged();
        RaiseSurroundingTextChanged();
        RaiseSelectionChanged();
    }
}
