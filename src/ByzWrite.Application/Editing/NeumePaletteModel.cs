using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public enum NeumePaletteGroup
{
    IntervalBase = 0,
    IntervalCompound = 1,
    TimeSign = 2,
    QualitySign = 3,
    Fthora = 4,
    MeasureAndBreath = 5,
    Martyria = 6,
}

public sealed record NeumePaletteItem(
    SignId SignId,
    string NameEn,
    string NameRo,
    string NameEl,
    NeumePaletteGroup Group,
    SignCategory Category,
    SemanticRole SemanticRole,
    bool CanBeClusterBase,
    bool CanBeComponent,
    AnchorRole DefaultAnchorRole,
    string ShortcutLabel,
    EditorPhysicalKey? PhysicalKey,
    EditorKeyModifiers Modifiers);

/// <summary>
/// Maps catalog <c>MinimalVertical</c> signs for Neume Mode to palette groups and physical keyboard shortcuts.
/// </summary>
public sealed class NeumeKeyMap
{
    private readonly FrozenDictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), CatalogSignEntry> _byKey;

    private NeumeKeyMap(
        ImmutableArray<NeumePaletteItem> paletteItems,
        FrozenDictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), CatalogSignEntry> byKey)
    {
        PaletteItems = paletteItems;
        _byKey = byKey;
    }

    public ImmutableArray<NeumePaletteItem> PaletteItems { get; }

    public static NeumeKeyMap FromCatalog(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var paletteBuilder = ImmutableArray.CreateBuilder<NeumePaletteItem>();
        var keyMap = new Dictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), CatalogSignEntry>();

        foreach (var entry in catalog.Signs)
        {
            if (entry.Tier != CatalogTier.MinimalVertical ||
                entry.Status.Editing != EditingSupportStatus.Supported ||
                entry.Category == SignCategory.IsonIndicator ||
                entry.SemanticRole == SemanticRole.MartyriaComponent)
            {
                continue;
            }

            EditorPhysicalKey? physicalKey = null;
            var modifiers = EditorKeyModifiers.None;
            var shortcutLabel = GetMelodosShortcutLabel(entry.SignId);

            if (entry.DefaultShortcut is { } shortcut &&
                string.Equals(shortcut.Mode, "Neume", StringComparison.OrdinalIgnoreCase) &&
                TryParsePhysicalKey(shortcut.PhysicalKey, out var parsedKey, out var label))
            {
                physicalKey = parsedKey;
                modifiers = ParseModifiers(shortcut.Modifiers);
                if (string.IsNullOrEmpty(shortcutLabel))
                {
                    shortcutLabel = label;
                }

                keyMap.TryAdd((parsedKey, modifiers), entry);
            }

            var defaultAnchor = entry.AllowedAnchorRoles.Length > 0
                ? entry.AllowedAnchorRoles[0]
                : AnchorRole.Above;

            paletteBuilder.Add(new NeumePaletteItem(
                entry.SignId,
                entry.NameEn,
                entry.NameRo,
                entry.NameEl,
                MapGroup(entry.Category),
                entry.Category,
                entry.SemanticRole,
                entry.Compatibility.CanBeClusterBase,
                entry.Compatibility.CanBeComponent,
                defaultAnchor,
                shortcutLabel,
                physicalKey,
                modifiers));
        }

        paletteBuilder.Sort(static (a, b) => a.Group.CompareTo(b.Group));
        return new NeumeKeyMap(paletteBuilder.ToImmutable(), keyMap.ToFrozenDictionary());
    }

    public bool TryResolve(
        EditorPhysicalKey physicalKey,
        EditorKeyModifiers modifiers,
        out CatalogSignEntry? entry)
        => _byKey.TryGetValue((physicalKey, modifiers), out entry);

    private static NeumePaletteGroup MapGroup(SignCategory category)
        => category switch
        {
            SignCategory.IntervalBase => NeumePaletteGroup.IntervalBase,
            SignCategory.IntervalCompound => NeumePaletteGroup.IntervalCompound,
            SignCategory.TimeSign => NeumePaletteGroup.TimeSign,
            SignCategory.QualitySign => NeumePaletteGroup.QualitySign,
            SignCategory.Fthora => NeumePaletteGroup.Fthora,
            SignCategory.MeasureAndBreath => NeumePaletteGroup.MeasureAndBreath,
            SignCategory.Martyria => NeumePaletteGroup.Martyria,
            _ => NeumePaletteGroup.IntervalBase,
        };

    private static EditorKeyModifiers ParseModifiers(ImmutableArray<string> modifiers)
    {
        var result = EditorKeyModifiers.None;
        foreach (var mod in modifiers)
        {
            if (string.Equals(mod, "Control", StringComparison.OrdinalIgnoreCase))
            {
                result |= EditorKeyModifiers.Control;
            }
            else if (string.Equals(mod, "Shift", StringComparison.OrdinalIgnoreCase))
            {
                result |= EditorKeyModifiers.Shift;
            }
            else if (string.Equals(mod, "Alt", StringComparison.OrdinalIgnoreCase))
            {
                result |= EditorKeyModifiers.Alt;
            }
            else if (string.Equals(mod, "Meta", StringComparison.OrdinalIgnoreCase))
            {
                result |= EditorKeyModifiers.Meta;
            }
        }

        return result;
    }

    private static bool TryParsePhysicalKey(string raw, out EditorPhysicalKey key, out string label)
    {
        switch (raw)
        {
            case "Digit0": key = EditorPhysicalKey.Digit0; label = "0"; return true;
            case "Digit1": key = EditorPhysicalKey.Digit1; label = "1"; return true;
            case "Digit2": key = EditorPhysicalKey.Digit2; label = "2"; return true;
            case "Digit3": key = EditorPhysicalKey.Digit3; label = "3"; return true;
            case "Digit4": key = EditorPhysicalKey.Digit4; label = "4"; return true;
            case "Digit5": key = EditorPhysicalKey.Digit5; label = "5"; return true;
            case "Digit6": key = EditorPhysicalKey.Digit6; label = "6"; return true;
            case "Digit7": key = EditorPhysicalKey.Digit7; label = "7"; return true;
            case "Digit8": key = EditorPhysicalKey.Digit8; label = "8"; return true;
            case "Digit9": key = EditorPhysicalKey.Digit9; label = "9"; return true;
            case "OemCloseBrackets": key = EditorPhysicalKey.OemCloseBrackets; label = "]"; return true;
            case "OemQuotes": key = EditorPhysicalKey.OemQuotes; label = "'"; return true;
            case "OemComma": key = EditorPhysicalKey.OemComma; label = ","; return true;
            case "Period": key = EditorPhysicalKey.Period; label = "."; return true;
            case "Backslash": key = EditorPhysicalKey.Backslash; label = "\\"; return true;
            case "Equal": key = EditorPhysicalKey.Equal; label = "="; return true;
            default:
                if (raw.Length == 1 && raw[0] >= 'A' && raw[0] <= 'Z' &&
                    Enum.TryParse<EditorPhysicalKey>($"Key{raw}", out var letterKey))
                {
                    key = letterKey;
                    label = raw;
                    return true;
                }

                key = EditorPhysicalKey.None;
                label = string.Empty;
                return false;
        }
    }

    private static string GetMelodosShortcutLabel(SignId signId)
        => signId.Value switch
        {
            "neume.ison" => "I I",
            "neume.oligon" => "O O",
            "neume.petaste" => "P P",
            "neume.kentemata" => "K K",
            "neume.kentima" => "O ↓ → 6",
            "neume.apostrophos" => "A A",
            "neume.hyporrhoe" => "U U",
            "neume.elafron" => "E E",
            "neume.chamilis" => "X X",
            "neume.oxeia" => "J J",
            "neume.oligon_kentemata_below" => "O ↓ → 1",
            "neume.oligon_kentima_below" => "O ↓ → 2",
            "neume.oligon_kentima_above" => "O ↓ → 3",
            "neume.oligon_hypsili" => "O ↓ → 4",
            "neume.oligon_kentemata_above" => "O ↓ → 5",
            "neume.elafron_apostrophos" => "E ↓↓ → 3",
            "time.gorgon" => "G G",
            "time.digorgon" => "G 3",
            "time.klasma" => "T T",
            "time.hapli" => ". .",
            "time.dipli" => ". 2",
            "time.argon" => "R R",
            "quality.psifiston" => "W 1",
            "quality.omalon" => "W 2",
            "quality.heteron" => "W 3",
            "quality.vareia" => "W 4",
            "quality.antikenoma" => "W 5",
            "time.korona" => "W 6",
            "fthora.diatonic_ni" => "F 1",
            "fthora.diatonic_pa" => "F 2",
            "fthora.chromatic_soft_di" => "F 3",
            "fthora.chromatic_hard_di" => "F 4",
            "martyria.ni_note" or "martyria.pa_note" or "martyria.di_note" => "M",
            "measure.single_bar" => "\\",
            "measure.stavros" => "=",
            _ => string.Empty,
        };
}
