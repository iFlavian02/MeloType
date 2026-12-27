using System.Collections.Immutable;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Editing;

public enum EditorKey
{
    None = 0,
    F9 = 1,
    F10 = 2,
    F11 = 3,
    F12 = 4,
    Left = 5,
    Right = 6,
    Up = 7,
    Down = 8,
    Home = 9,
    End = 10,
    Backspace = 11,
    Delete = 12,
    Enter = 13,
    Space = 14,
    Escape = 15,
    Tab = 16,
    OemCloseBrackets = 17,
    OemQuotes = 18,
    OemComma = 19,
    OemPeriod = 34,
    OemBackslash = 30,
    OemEqual = 31,
    PageUp = 32,
    PageDown = 33,
    D0 = 20,
    D1 = 21,
    D2 = 22,
    D3 = 23,
    D4 = 24,
    D5 = 25,
    D6 = 26,
    D7 = 27,
    D8 = 28,
    D9 = 29,
    A = 40,
    B = 41,
    C = 42,
    D = 43,
    E = 44,
    F = 45,
    G = 46,
    H = 47,
    I = 48,
    J = 49,
    K = 50,
    L = 51,
    M = 52,
    N = 53,
    O = 54,
    P = 55,
    Q = 56,
    R = 57,
    S = 58,
    T = 59,
    U = 60,
    V = 61,
    W = 62,
    X = 63,
    Y = 64,
    Z = 65,
}

public enum EditorPhysicalKey
{
    None = 0,
    F9 = 1,
    F10 = 2,
    F11 = 3,
    F12 = 4,
    OemCloseBrackets = 17,
    OemQuotes = 18,
    OemComma = 19,
    Period = 34,
    Backslash = 30,
    Equal = 31,
    Digit0 = 20,
    Digit1 = 21,
    Digit2 = 22,
    Digit3 = 23,
    Digit4 = 24,
    Digit5 = 25,
    Digit6 = 26,
    Digit7 = 27,
    Digit8 = 28,
    Digit9 = 29,
    KeyA = 40,
    KeyB = 41,
    KeyC = 42,
    KeyD = 43,
    KeyE = 44,
    KeyF = 45,
    KeyG = 46,
    KeyH = 47,
    KeyI = 48,
    KeyJ = 49,
    KeyK = 50,
    KeyL = 51,
    KeyM = 52,
    KeyN = 53,
    KeyO = 54,
    KeyP = 55,
    KeyQ = 56,
    KeyR = 57,
    KeyS = 58,
    KeyT = 59,
    KeyU = 60,
    KeyV = 61,
    KeyW = 62,
    KeyX = 63,
    KeyY = 64,
    KeyZ = 65,
}

[Flags]
public enum EditorKeyModifiers
{
    None = 0,
    Control = 1,
    Shift = 2,
    Alt = 4,
    Meta = 8,
}

public readonly record struct EditorKeyChord(EditorKey Key, EditorKeyModifiers Modifiers)
{
    public override string ToString()
        => Modifiers == EditorKeyModifiers.None ? Key.ToString() : $"{Modifiers}+{Key}";
}

public readonly record struct EditorKeyEvent(
    EditorKey Key,
    EditorPhysicalKey PhysicalKey,
    EditorKeyModifiers Modifiers,
    string? KeySymbol = null);

public readonly record struct EditorTextInputEvent(string Text);

public enum ShortcutPreset
{
    StandardFunctionKeys = 0,
    MacSafeWithChords = 1,
}

public sealed class EditorShortcutMap
{
    private readonly ImmutableDictionary<EditorMode, ImmutableArray<EditorKeyChord>> _bindings;

    private EditorShortcutMap(
        ShortcutPreset preset,
        ImmutableDictionary<EditorMode, ImmutableArray<EditorKeyChord>> bindings)
    {
        Preset = preset;
        _bindings = bindings;
    }

    public ShortcutPreset Preset { get; }

    public static EditorShortcutMap CreateDefault(
        ShortcutPreset preset = ShortcutPreset.StandardFunctionKeys,
        bool? isMacOs = null)
    {
        var primaryModifier = (isMacOs ?? OperatingSystem.IsMacOS())
            ? EditorKeyModifiers.Meta
            : EditorKeyModifiers.Control;

        var builder = ImmutableDictionary.CreateBuilder<EditorMode, ImmutableArray<EditorKeyChord>>();
        if (preset == ShortcutPreset.MacSafeWithChords)
        {
            builder[EditorMode.Neume] = [new(EditorKey.F9, EditorKeyModifiers.None), new(EditorKey.D1, primaryModifier)];
            builder[EditorMode.Ison] = [new(EditorKey.F10, EditorKeyModifiers.None), new(EditorKey.D2, primaryModifier)];
            builder[EditorMode.FreeText] = [new(EditorKey.F11, EditorKeyModifiers.None), new(EditorKey.D3, primaryModifier)];
            builder[EditorMode.Lyrics] = [new(EditorKey.F12, EditorKeyModifiers.None), new(EditorKey.D4, primaryModifier)];
        }
        else
        {
            builder[EditorMode.Neume] = [new(EditorKey.F9, EditorKeyModifiers.None)];
            builder[EditorMode.Ison] = [new(EditorKey.F10, EditorKeyModifiers.None)];
            builder[EditorMode.FreeText] = [new(EditorKey.F11, EditorKeyModifiers.None)];
            builder[EditorMode.Lyrics] = [new(EditorKey.F12, EditorKeyModifiers.None)];
        }

        return new EditorShortcutMap(preset, builder.ToImmutable());
    }

    public ImmutableArray<EditorKeyChord> GetBindings(EditorMode mode)
        => _bindings.TryGetValue(mode, out var chords) ? chords : ImmutableArray<EditorKeyChord>.Empty;

    public EditorShortcutMap WithBindings(EditorMode mode, ImmutableArray<EditorKeyChord> chords)
    {
        var normalized = chords.IsDefault ? ImmutableArray<EditorKeyChord>.Empty : chords;
        return new EditorShortcutMap(Preset, _bindings.SetItem(mode, normalized));
    }

    public bool TryMatchMode(EditorKey key, EditorKeyModifiers modifiers, out EditorMode mode)
    {
        foreach (var pair in _bindings)
        {
            foreach (var chord in pair.Value)
            {
                if (chord.Key == key && chord.Modifiers == modifiers)
                {
                    mode = pair.Key;
                    return true;
                }
            }
        }

        mode = default;
        return false;
    }
}

public enum EditorInputDispatchOutcome
{
    Unhandled = 0,
    Handled = 1,
    DeferredToIme = 2,
    DeferredAltGr = 3,
    RejectedWithDiagnostic = 4,
}

public sealed record EditorInputDispatchResult(
    EditorInputDispatchOutcome Outcome,
    bool Handled,
    Diagnostic? Diagnostic = null);
