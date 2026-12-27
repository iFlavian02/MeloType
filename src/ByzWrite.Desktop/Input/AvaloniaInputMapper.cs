using Avalonia.Input;
using ByzWrite.Application.Editing;

namespace ByzWrite.Desktop.Input;

/// <summary>
/// Maps Avalonia keyboard events into platform-agnostic <see cref="EditorKeyEvent"/> values.
/// </summary>
public static class AvaloniaInputMapper
{
    public static EditorKeyEvent FromKeyEvent(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new EditorKeyEvent(
            MapKey(e.Key),
            MapPhysicalKey(e.PhysicalKey),
            MapModifiers(e.KeyModifiers),
            e.KeySymbol);
    }

    public static EditorKeyModifiers MapModifiers(KeyModifiers modifiers)
    {
        var result = EditorKeyModifiers.None;
        if ((modifiers & KeyModifiers.Control) == KeyModifiers.Control)
        {
            result |= EditorKeyModifiers.Control;
        }

        if ((modifiers & KeyModifiers.Shift) == KeyModifiers.Shift)
        {
            result |= EditorKeyModifiers.Shift;
        }

        if ((modifiers & KeyModifiers.Alt) == KeyModifiers.Alt)
        {
            result |= EditorKeyModifiers.Alt;
        }

        if ((modifiers & KeyModifiers.Meta) == KeyModifiers.Meta)
        {
            result |= EditorKeyModifiers.Meta;
        }

        return result;
    }

    public static EditorKey MapKey(Key key)
        => key switch
        {
            Key.F9 => EditorKey.F9,
            Key.F10 => EditorKey.F10,
            Key.F11 => EditorKey.F11,
            Key.F12 => EditorKey.F12,
            Key.Left => EditorKey.Left,
            Key.Right => EditorKey.Right,
            Key.Up => EditorKey.Up,
            Key.Down => EditorKey.Down,
            Key.PageUp => EditorKey.PageUp,
            Key.PageDown => EditorKey.PageDown,
            Key.Home => EditorKey.Home,
            Key.End => EditorKey.End,
            Key.Back => EditorKey.Backspace,
            Key.Delete => EditorKey.Delete,
            Key.Enter or Key.Return => EditorKey.Enter,
            Key.Space => EditorKey.Space,
            Key.Escape => EditorKey.Escape,
            Key.Tab => EditorKey.Tab,
            Key.OemCloseBrackets => EditorKey.OemCloseBrackets,
            Key.OemQuotes => EditorKey.OemQuotes,
            Key.OemComma => EditorKey.OemComma,
            Key.OemPeriod => EditorKey.OemPeriod,
            Key.OemPipe or Key.OemBackslash => EditorKey.OemBackslash,
            Key.OemPlus => EditorKey.OemEqual,
            Key.D0 or Key.NumPad0 => EditorKey.D0,
            Key.D1 or Key.NumPad1 => EditorKey.D1,
            Key.D2 or Key.NumPad2 => EditorKey.D2,
            Key.D3 or Key.NumPad3 => EditorKey.D3,
            Key.D4 or Key.NumPad4 => EditorKey.D4,
            Key.D5 or Key.NumPad5 => EditorKey.D5,
            Key.D6 or Key.NumPad6 => EditorKey.D6,
            Key.D7 or Key.NumPad7 => EditorKey.D7,
            Key.D8 or Key.NumPad8 => EditorKey.D8,
            Key.D9 or Key.NumPad9 => EditorKey.D9,
            Key.A => EditorKey.A,
            Key.B => EditorKey.B,
            Key.C => EditorKey.C,
            Key.D => EditorKey.D,
            Key.E => EditorKey.E,
            Key.F => EditorKey.F,
            Key.G => EditorKey.G,
            Key.H => EditorKey.H,
            Key.I => EditorKey.I,
            Key.J => EditorKey.J,
            Key.K => EditorKey.K,
            Key.L => EditorKey.L,
            Key.M => EditorKey.M,
            Key.N => EditorKey.N,
            Key.O => EditorKey.O,
            Key.P => EditorKey.P,
            Key.Q => EditorKey.Q,
            Key.R => EditorKey.R,
            Key.S => EditorKey.S,
            Key.T => EditorKey.T,
            Key.U => EditorKey.U,
            Key.V => EditorKey.V,
            Key.W => EditorKey.W,
            Key.X => EditorKey.X,
            Key.Y => EditorKey.Y,
            Key.Z => EditorKey.Z,
            _ => EditorKey.None,
        };

    public static EditorPhysicalKey MapPhysicalKey(PhysicalKey physicalKey)
        => physicalKey switch
        {
            PhysicalKey.F9 => EditorPhysicalKey.F9,
            PhysicalKey.F10 => EditorPhysicalKey.F10,
            PhysicalKey.F11 => EditorPhysicalKey.F11,
            PhysicalKey.F12 => EditorPhysicalKey.F12,
            PhysicalKey.BracketRight => EditorPhysicalKey.OemCloseBrackets,
            PhysicalKey.Quote => EditorPhysicalKey.OemQuotes,
            PhysicalKey.Comma => EditorPhysicalKey.OemComma,
            PhysicalKey.Period => EditorPhysicalKey.Period,
            PhysicalKey.Backslash => EditorPhysicalKey.Backslash,
            PhysicalKey.Equal => EditorPhysicalKey.Equal,
            PhysicalKey.Digit0 or PhysicalKey.NumPad0 => EditorPhysicalKey.Digit0,
            PhysicalKey.Digit1 or PhysicalKey.NumPad1 => EditorPhysicalKey.Digit1,
            PhysicalKey.Digit2 or PhysicalKey.NumPad2 => EditorPhysicalKey.Digit2,
            PhysicalKey.Digit3 or PhysicalKey.NumPad3 => EditorPhysicalKey.Digit3,
            PhysicalKey.Digit4 or PhysicalKey.NumPad4 => EditorPhysicalKey.Digit4,
            PhysicalKey.Digit5 or PhysicalKey.NumPad5 => EditorPhysicalKey.Digit5,
            PhysicalKey.Digit6 or PhysicalKey.NumPad6 => EditorPhysicalKey.Digit6,
            PhysicalKey.Digit7 or PhysicalKey.NumPad7 => EditorPhysicalKey.Digit7,
            PhysicalKey.Digit8 or PhysicalKey.NumPad8 => EditorPhysicalKey.Digit8,
            PhysicalKey.Digit9 or PhysicalKey.NumPad9 => EditorPhysicalKey.Digit9,
            PhysicalKey.A => EditorPhysicalKey.KeyA,
            PhysicalKey.B => EditorPhysicalKey.KeyB,
            PhysicalKey.C => EditorPhysicalKey.KeyC,
            PhysicalKey.D => EditorPhysicalKey.KeyD,
            PhysicalKey.E => EditorPhysicalKey.KeyE,
            PhysicalKey.F => EditorPhysicalKey.KeyF,
            PhysicalKey.G => EditorPhysicalKey.KeyG,
            PhysicalKey.H => EditorPhysicalKey.KeyH,
            PhysicalKey.I => EditorPhysicalKey.KeyI,
            PhysicalKey.J => EditorPhysicalKey.KeyJ,
            PhysicalKey.K => EditorPhysicalKey.KeyK,
            PhysicalKey.L => EditorPhysicalKey.KeyL,
            PhysicalKey.M => EditorPhysicalKey.KeyM,
            PhysicalKey.N => EditorPhysicalKey.KeyN,
            PhysicalKey.O => EditorPhysicalKey.KeyO,
            PhysicalKey.P => EditorPhysicalKey.KeyP,
            PhysicalKey.Q => EditorPhysicalKey.KeyQ,
            PhysicalKey.R => EditorPhysicalKey.KeyR,
            PhysicalKey.S => EditorPhysicalKey.KeyS,
            PhysicalKey.T => EditorPhysicalKey.KeyT,
            PhysicalKey.U => EditorPhysicalKey.KeyU,
            PhysicalKey.V => EditorPhysicalKey.KeyV,
            PhysicalKey.W => EditorPhysicalKey.KeyW,
            PhysicalKey.X => EditorPhysicalKey.KeyX,
            PhysicalKey.Y => EditorPhysicalKey.KeyY,
            PhysicalKey.Z => EditorPhysicalKey.KeyZ,
            _ => EditorPhysicalKey.None,
        };
}
