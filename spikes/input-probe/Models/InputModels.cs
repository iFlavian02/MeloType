using System.Collections.Immutable;
using Avalonia.Input;

namespace ByzWrite.Spikes.InputProbe.Models;

public enum EditorMode
{
    Neume,
    Ison,
    FreeText,
    Lyrics
}

public enum ShortcutPreset
{
    StandardFunctionKeys,
    MacSafeWithChords
}

public readonly record struct KeyChord(Key Key, KeyModifiers Modifiers)
{
    public override string ToString() =>
        Modifiers == KeyModifiers.None ? Key.ToString() : $"{Modifiers}+{Key}";
}

public sealed class ShortcutMap
{
    private readonly Dictionary<EditorMode, List<KeyChord>> _bindings;

    private ShortcutMap(ShortcutPreset preset, Dictionary<EditorMode, List<KeyChord>> bindings)
    {
        Preset = preset;
        _bindings = bindings;
    }

    public ShortcutPreset Preset { get; }

    public static ShortcutMap CreateDefault(ShortcutPreset preset = ShortcutPreset.StandardFunctionKeys)
    {
        var primaryModifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

        var bindings = new Dictionary<EditorMode, List<KeyChord>>
        {
            [EditorMode.Neume] = [new KeyChord(Key.F9, KeyModifiers.None)],
            [EditorMode.Ison] = [new KeyChord(Key.F10, KeyModifiers.None)],
            [EditorMode.FreeText] = [new KeyChord(Key.F11, KeyModifiers.None)],
            [EditorMode.Lyrics] = [new KeyChord(Key.F12, KeyModifiers.None)]
        };

        if (preset == ShortcutPreset.MacSafeWithChords)
        {
            bindings[EditorMode.Neume].Add(new KeyChord(Key.D1, primaryModifier));
            bindings[EditorMode.Ison].Add(new KeyChord(Key.D2, primaryModifier));
            bindings[EditorMode.FreeText].Add(new KeyChord(Key.D3, primaryModifier));
            bindings[EditorMode.Lyrics].Add(new KeyChord(Key.D4, primaryModifier));
        }

        return new ShortcutMap(preset, bindings);
    }

    public IReadOnlyList<KeyChord> GetBindings(EditorMode mode) =>
        _bindings.TryGetValue(mode, out var list) ? list : [];

    public void Rebind(EditorMode mode, params KeyChord[] chords)
    {
        _bindings[mode] = [.. chords];
    }

    public bool TryMatchMode(Key key, KeyModifiers modifiers, out EditorMode mode)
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

    public Dictionary<string, string[]> ToSummary()
    {
        var summary = new Dictionary<string, string[]>();
        foreach (var pair in _bindings)
        {
            summary[pair.Key.ToString()] = [.. pair.Value.Select(c => c.ToString())];
        }
        return summary;
    }
}

public interface IProbeNode
{
    Guid Id { get; }
}

public sealed record ProbeNeumeNode(
    Guid Id,
    string SignId,
    string DisplayLabel,
    ImmutableArray<string> Components,
    string? Lyrics,
    string? Ison) : IProbeNode;

public sealed record ProbeTextNode(
    Guid Id,
    string Text) : IProbeNode;

public sealed record ProbeParagraph(
    Guid Id,
    ImmutableArray<IProbeNode> Nodes);

public sealed record ProbeEventLogEntry(
    int Sequence,
    string Source,
    EditorMode Mode,
    string InputDetail,
    string Action,
    string Codepoints);
