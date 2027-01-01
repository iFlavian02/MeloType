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
    Accidental = 7,
    TempoSign = 8,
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
/// Maps catalog supported and display-validated signs for Neume Mode to palette groups and physical keyboard shortcuts.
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
            if ((entry.Status.Editing != EditingSupportStatus.Supported &&
                 entry.Status.Display != DisplaySupportStatus.Validated) ||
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

            var defaultAnchor = NeumePlacementRules.ResolveEffectiveAnchor(entry, targetIsMartyria: false);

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
            SignCategory.Accidental => NeumePaletteGroup.Accidental,
            SignCategory.TempoSign => NeumePaletteGroup.TempoSign,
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
            // Base neumes
            "neume.ison" => "I I",
            "neume.oligon" => "O O",
            "neume.petaste" => "P P",
            "neume.kentemata" => "K K",
            "neume.kentima" => "K ↓ → 2",
            "neume.apostrophos" => "A A",
            "neume.hyporrhoe" => "U U",
            "neume.elafron" => "E E",
            "neume.chamilis" => "X X",
            "neume.oxeia" => "J J",

            // Compound neumes (step-number mapped)
            "neume.micro_ison" => "I ↓ → 0",
            "neume.ison_over_oligon" => "I ↓ → 0",
            "neume.ison_over_petaste" => "I ↓ → 0",
            "neume.ison_kentemata_over_oligon" => "I ↓ → 1",
            "neume.ison_apostrophos" => "A ↓↓ → 1",
            "neume.oligon_kentemata_above" => "O ↓↓ → 1",
            "neume.oligon_kentemata_below" => "O ↓↓ → 1",
            "neume.oligon_kentima_below" => "O ↓↓ → 2",
            "neume.oligon_kentima_above" => "O ↓↓ → 3",
            "neume.oligon_hypsili" => "O ↓↓ → 4",
            "neume.oligon_kentemata_hypsili" => "O ↓↓ → 4",
            "neume.oligon_hypsili_left" => "O ↓↓ → 5",
            "neume.oligon_kentemata_hypsili_left" => "O ↓↓ → 5",
            "neume.oligon_kentima_hypsili_right" => "O ↓↓ → 6",
            "neume.oligon_kentima_hypsili_left" => "O ↓↓ → 7",
            "neume.oligon_double_hypsili" => "O ↓↓ → 8",
            "neume.oligon_kentima_double_hypsili" => "O ↓↓ → 9",
            "neume.oligon_over_petaste" => "O P",
            "neume.apostrophos_kentemata_over_oligon" => "A ↓↓ → 0",
            "neume.apostrophos_over_oligon" => "A ↓↓ → 1",
            "neume.apostrophos_over_petaste" => "A ↓↓ → 1",
            "neume.elafron_kentemata_over_oligon" => "E ↓↓ → 1",
            "neume.hyporrhoe_kentemata_over_oligon" => "U ↓↓ → 1",
            "neume.syneches_elafron_kentemata_over_oligon" => "E ↓↓ → 1",
            "neume.elafron_over_oligon" => "E ↓↓ → 2",
            "neume.elafron_over_petaste" => "E ↓↓ → 2",
            "neume.hyporrhoe_over_oligon" => "U ↓↓ → 2",
            "neume.hyporrhoe_over_petaste" => "U ↓↓ → 2",
            "neume.syneches_elafron_over_petaste" => "E ↓↓ → 2",
            "neume.elafron_apostrophos_kentemata_over_oligon" => "E ↓↓ → 2",
            "neume.elafron_apostrophos_over_oligon" => "E ↓↓ → 3",
            "neume.elafron_apostrophos_over_petaste" => "E ↓↓ → 3",
            "neume.chamilis_kentemata_over_oligon" => "X ↓↓ → 3",
            "neume.chamilis_over_oligon" => "X ↓↓ → 4",
            "neume.chamilis_over_petaste" => "X ↓↓ → 4",
            "neume.petaste_kentima_above" => "P ↓↓ → 3",
            "neume.petaste_hypsili_right" => "P ↓↓ → 4",
            "neume.petaste_hypsili_left" => "P ↓↓ → 5",
            "neume.petaste_kentima_hypsili_right" => "P ↓↓ → 6",
            "neume.petaste_kentima_hypsili_left" => "P ↓↓ → 7",
            "neume.petaste_double_hypsili" => "P ↓↓ → 8",
            "neume.petaste_kentemata_double_hypsili" => "P ↓↓ → 9",
            "neume.chamilis_apostrophos_over_petaste" => "X ↓↓ → 5",
            "neume.chamilis_elafron_over_petaste" => "X ↓↓ → 6",
            "neume.chamilis_elafron_apostrophos_over_petaste" => "X ↓↓ → 7",
            "neume.double_chamilis_over_petaste" => "X ↓↓ → 8",
            "neume.double_chamilis_apostrophos_over_petaste" => "X ↓↓ → 9",
            "neume.apostrophos_double" => "A ↓↓ → 2",
            "neume.syneches_elafron" => "E ↓↓ → 2",
            "neume.elafron_apostrophos" => "E ↓↓ → 3",
            "neume.chamilis_apostrophos" => "X ↓↓ → 5",
            "neume.chamilis_elafron" => "X ↓↓ → 6",
            "neume.chamilis_elafron_apostrophos" => "X ↓↓ → 7",
            "neume.double_chamilis" => "X ↓↓ → 8",
            "neume.double_chamilis_apostrophos" => "X ↓↓ → 9",

            // Temporal signs
            "time.gorgon" => "G G 1/2",
            "time.digorgon" => "G 2",
            "time.digorgon_dotted" => "G 3",
            "time.digorgon_dotted_second" => "G 4",
            "time.digorgon_dotted_third" => "G 5",
            "time.trigorgon" => "G 6",
            "time.trigorgon_alt" => "G 7",
            "time.trigorgon_dotted_first" => "G 8",
            "time.trigorgon_dotted_fourth" => "G 9",
            "time.klasma" => "T T 1/2",
            "time.hapli" => ". .",
            "time.dipli" => ". 2",
            "time.tripli" => ". 3",
            "time.argon" => "R R",
            "time.diargon" => "R 2",
            "time.triargon" => "R 3",

            // Quality & decorative
            "quality.psifiston" => "W 1",
            "quality.omalon" => "W 2",
            "quality.heteron" => "W 3",
            "quality.vareia" => "W 4",
            "quality.antikenoma" => "W 5",
            "time.korona" => "W 6",
            "quality.antikenoma_short" => "W 7",
            "quality.lygisma" => "W 8",
            "quality.psifiston_inclined" => "W 9",
            "quality.tsakisma" => "W 0",

            // Fthorai
            "fthora.diatonic_ni" => "F 1",
            "fthora.diatonic_pa" => "F 2",
            "fthora.diatonic_vu" => "F 3",
            "fthora.diatonic_ga" => "F 4",
            "fthora.diatonic_di" => "F 5",
            "fthora.diatonic_ke" => "F 6",
            "fthora.diatonic_zo" => "F 7",
            "fthora.diatonic_ni_high" => "F 8",
            "fthora.chromatic_soft_di" => "F → 1",
            "fthora.chromatic_soft_ni" => "F → 2",
            "fthora.chromatic_hard_di" => "F → 3",
            "fthora.chromatic_hard_pa" => "F → 4",
            "fthora.enharmonic_ajemi" => "F → 5",
            "fthora.spathi" => "F → 6",
            "fthora.mustaar" => "F → 7",
            "fthora.nisabur" => "F → 8",

            // Accidentals (Q)
            "accidental.diesis" => "Q 1",
            "accidental.diesis_general" => "Q 2",
            "accidental.diesis_micro" => "Q 3",
            "accidental.yfesis" => "Q 4",
            "accidental.yfesis_double" => "Q 5",
            "accidental.yfesis_general" => "Q 6",
            "accidental.yfesis_micro" => "Q 7",

            // Tempo (C)
            "tempo.medium" => "C 1",
            "tempo.troparesc" => "C 2",
            "tempo.stihiraric" => "C 3",
            "tempo.papadic" => "C 4",
            "tempo.super_papadic" => "C 5",
            "tempo.recitativ" => "C 6",

            // Martyria & measure marks
            "martyria.ni_note" or "martyria.pa_note" or "martyria.vu_note" or "martyria.ga_note" or "martyria.di_note" or "martyria.ke_note" or "martyria.zo_note" => "M",
            "measure.single_bar" => "\\",
            "measure.stavros" => "=",
            _ => string.Empty,
        };
}
