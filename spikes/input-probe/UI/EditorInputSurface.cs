using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using ByzWrite.Spikes.InputProbe.Models;
using ByzWrite.Spikes.InputProbe.Services;

namespace ByzWrite.Spikes.InputProbe.UI;

public sealed class EditorInputSurface : Control
{
    private static readonly Typeface TextTypeface = new("Times New Roman", FontStyle.Normal, FontWeight.Normal);
    private static readonly Typeface UiTypeface = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);

    private InputProbeController? _controller;
    private ProbeTextInputMethodClient? _imeClient;
    private Rect _caretRect = new(24, 24, 2, 24);

    public EditorInputSurface()
    {
        Focusable = true;
        ClipToBounds = true;
        AddHandler(TextInputMethodClientRequestedEvent, OnTextInputMethodClientRequested);
    }

    public InputProbeController? Controller
    {
        get => _controller;
        set
        {
            if (_controller is not null)
            {
                _controller.StateChanged -= OnControllerStateChanged;
            }

            _controller = value;
            if (_controller is not null)
            {
                _controller.StateChanged += OnControllerStateChanged;
                _imeClient = new ProbeTextInputMethodClient(this, _controller, () => _caretRect);
            }

            InvalidateVisual();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_controller is null)
        {
            return;
        }

        if (_controller.HandleKeyDown(e.Key, e.PhysicalKey, e.KeyModifiers, e.KeySymbol))
        {
            e.Handled = true;
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (_controller is null)
        {
            return;
        }

        if (_controller.HandleTextInput(e.Text))
        {
            e.Handled = true;
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.White, bounds);
        context.DrawRectangle(new Pen(Brush.Parse("#CBD5E1"), 1), bounds.Deflate(0.5));

        if (_controller is null)
        {
            return;
        }

        double y = 20;
        const double leftMargin = 20;
        double maxWidth = Math.Max(200, Bounds.Width - 40);

        for (int p = 0; p < _controller.Paragraphs.Count; p++)
        {
            var para = _controller.Paragraphs[p];
            double x = leftMargin;
            double lineHeight = 76;

            if (p == _controller.ActiveParagraphIndex && _controller.ActiveNodeIndex < 0)
            {
                DrawCaret(context, x - 4, y + 18, 28, _controller.Mode);
            }

            for (int n = 0; n < para.Nodes.Length; n++)
            {
                bool isActiveNode = p == _controller.ActiveParagraphIndex && n == _controller.ActiveNodeIndex;
                IProbeNode node = para.Nodes[n];

                if (node is ProbeNeumeNode neume)
                {
                    double chipWidth = Math.Max(70, EstimateWidth(neume.Lyrics ?? neume.DisplayLabel, 14, TextTypeface) + 22);
                    if (x + chipWidth > leftMargin + maxWidth)
                    {
                        x = leftMargin;
                        y += lineHeight + 10;
                    }

                    var chipRect = new Rect(x, y + 12, chipWidth, 42);
                    IBrush fill = isActiveNode ? Brush.Parse("#DBEAFE") : Brush.Parse("#F8FAFC");
                    IPen border = new Pen(isActiveNode ? Brush.Parse("#2563EB") : Brush.Parse("#94A3B8"), isActiveNode ? 2 : 1);
                    context.DrawRectangle(fill, border, chipRect, 6, 6);

                    if (!string.IsNullOrEmpty(neume.Ison))
                    {
                        var isonText = MakeText(neume.Ison, 11, UiTypeface, Brush.Parse("#B91C1C"));
                        context.DrawText(isonText, new Point(x + (chipWidth - isonText.Width) / 2, y - 4));
                    }

                    string neumeLabel = neume.Components.Length > 0
                        ? $"{neume.DisplayLabel} +{string.Join("+", neume.Components)}"
                        : neume.DisplayLabel;
                    var mainText = MakeText(neumeLabel, 13, UiTypeface, Brush.Parse("#0F172A"));
                    context.DrawText(mainText, new Point(x + (chipWidth - mainText.Width) / 2, y + 24));

                    if (!string.IsNullOrEmpty(neume.Lyrics))
                    {
                        var lyrText = MakeText(neume.Lyrics, 15, TextTypeface, Brush.Parse("#1E293B"));
                        context.DrawText(lyrText, new Point(x + (chipWidth - lyrText.Width) / 2, y + 57));
                    }

                    if (isActiveNode && _controller.Mode == EditorMode.Lyrics && _controller.IsComposing)
                    {
                        DrawPreeditBadge(context, x + chipWidth / 2 - 12, y + 57, _controller.PreeditText);
                    }

                    if (isActiveNode && _controller.ReachedEndOfSection)
                    {
                        var eos = MakeText("EOS", 10, UiTypeface, Brush.Parse("#B45309"));
                        context.DrawText(eos, new Point(x + chipWidth - eos.Width - 4, y + 14));
                    }

                    if (isActiveNode)
                    {
                        _caretRect = new Rect(x + chipWidth + 2, y + 18, 2, 28);
                        if (_controller.Mode != EditorMode.Lyrics)
                        {
                            DrawCaret(context, _caretRect.X, _caretRect.Y, _caretRect.Height, _controller.Mode);
                        }
                    }

                    x += chipWidth + 10;
                }
                else if (node is ProbeTextNode textNode)
                {
                    var ft = MakeText(textNode.Text, 18, TextTypeface, Brush.Parse("#0F172A"));
                    double textWidth = Math.Max(12, ft.Width);
                    if (x + textWidth > leftMargin + maxWidth)
                    {
                        x = leftMargin;
                        y += lineHeight + 10;
                    }

                    if (isActiveNode)
                    {
                        context.DrawRectangle(Brush.Parse("#FEF9C3"), null, new Rect(x - 2, y + 18, textWidth + 4, 28), 3, 3);
                    }

                    context.DrawText(ft, new Point(x, y + 20));

                    if (isActiveNode)
                    {
                        double caretX = x + ft.Width + 1;
                        _caretRect = new Rect(caretX, y + 18, 2, 28);
                        DrawCaret(context, caretX, y + 18, 28, _controller.Mode);

                        if (_controller.IsComposing)
                        {
                            DrawPreeditBadge(context, caretX + 3, y + 20, _controller.PreeditText);
                        }
                    }

                    x += textWidth + 10;
                }
            }

            y += lineHeight + 14;
        }
    }

    private void OnTextInputMethodClientRequested(object? sender, TextInputMethodClientRequestedEventArgs e)
    {
        if (_controller is not null)
        {
            _imeClient ??= new ProbeTextInputMethodClient(this, _controller, () => _caretRect);
            e.Client = _imeClient;
        }
    }

    private void OnControllerStateChanged()
    {
        _imeClient?.NotifyUpdated();
        InvalidateVisual();
    }

    private static void DrawCaret(DrawingContext context, double x, double y, double height, EditorMode mode)
    {
        IBrush brush = mode switch
        {
            EditorMode.Neume => Brush.Parse("#2563EB"),
            EditorMode.Ison => Brush.Parse("#DC2626"),
            EditorMode.FreeText => Brush.Parse("#059669"),
            EditorMode.Lyrics => Brush.Parse("#7C3AED"),
            _ => Brushes.Black
        };
        context.FillRectangle(brush, new Rect(x, y, 2.5, height));
    }

    private static void DrawPreeditBadge(DrawingContext context, double x, double y, string preedit)
    {
        var ft = MakeText(preedit, 16, TextTypeface, Brush.Parse("#7C3AED"));
        var rect = new Rect(x, y, Math.Max(14, ft.Width + 6), 24);
        context.DrawRectangle(Brush.Parse("#F3E8FF"), new Pen(Brush.Parse("#7C3AED"), 1), rect, 3, 3);
        context.DrawText(ft, new Point(x + 3, y + 1));
    }

    private static FormattedText MakeText(string text, double size, Typeface typeface, IBrush brush) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, size, brush);

    private static double EstimateWidth(string text, double size, Typeface typeface) =>
        MakeText(text, size, typeface, Brushes.Black).Width;
}
