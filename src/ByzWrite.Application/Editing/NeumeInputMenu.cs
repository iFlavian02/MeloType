using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

/// <summary>
/// A single entry inside a Melodos-style Neume Mode popup menu or submenu.
/// </summary>
public sealed record NeumeMenuItem(
    string Label,
    string ShortcutHint,
    SignId? SignId,
    AnchorRole? AnchorRole,
    EditorPhysicalKey? QuickKey,
    ImmutableArray<NeumeMenuItem> SubItems)
{
    public bool IsSubmenu => SignId is null;

    public bool HasSubItems => !SubItems.IsEmpty;

    public static NeumeMenuItem Sign(
        string label,
        string shortcutHint,
        SignId signId,
        EditorPhysicalKey? quickKey = null,
        AnchorRole? anchorRole = null)
        => new(label, shortcutHint, signId, anchorRole, quickKey, ImmutableArray<NeumeMenuItem>.Empty);

    public static NeumeMenuItem Submenu(
        string label,
        ImmutableArray<NeumeMenuItem> subItems)
        => new(label, "→", null, null, null, subItems.IsDefault ? ImmutableArray<NeumeMenuItem>.Empty : subItems);
}

/// <summary>
/// Top-level Melodos-style popup menu bound to a single physical trigger key in Neume Mode.
/// </summary>
public sealed record NeumeMenuDefinition(
    EditorPhysicalKey TriggerKey,
    string TriggerLabel,
    string Title,
    ImmutableArray<NeumeMenuItem> Items);

/// <summary>
/// Immutable state of an open Melodos-style Neume Mode popup menu.
/// </summary>
public sealed record NeumeMenuState(
    NeumeMenuDefinition Menu,
    int SelectedIndex,
    int? SubmenuSelectedIndex = null)
{
    public bool IsSubmenuOpen => SubmenuSelectedIndex.HasValue;

    public NeumeMenuItem ActiveTopItem => Menu.Items[SelectedIndex];

    public NeumeMenuItem? ActiveSubItem =>
        SubmenuSelectedIndex is { } subIdx &&
        subIdx >= 0 &&
        subIdx < ActiveTopItem.SubItems.Length
            ? ActiveTopItem.SubItems[subIdx]
            : null;
}

/// <summary>
/// Catalog-backed Melodos-style Neume Mode keyboard menu map.
/// </summary>
public sealed class NeumeInputMenuMap
{
    private readonly FrozenDictionary<EditorPhysicalKey, NeumeMenuDefinition> _menusByKey;
    private readonly FrozenDictionary<EditorPhysicalKey, SignId> _directSignsByKey;

    private NeumeInputMenuMap(
        FrozenDictionary<EditorPhysicalKey, NeumeMenuDefinition> menusByKey,
        FrozenDictionary<EditorPhysicalKey, SignId> directSignsByKey)
    {
        _menusByKey = menusByKey;
        _directSignsByKey = directSignsByKey;
    }

    public bool TryGetMenu(EditorPhysicalKey key, out NeumeMenuDefinition? menu)
        => _menusByKey.TryGetValue(key, out menu);

    public bool TryGetDirectSign(EditorPhysicalKey key, out SignId signId)
        => _directSignsByKey.TryGetValue(key, out signId);

    public static NeumeInputMenuMap FromCatalog(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var menus = new Dictionary<EditorPhysicalKey, NeumeMenuDefinition>();
        var direct = new Dictionary<EditorPhysicalKey, SignId>();

        bool IsSupported(string signIdValue, out CatalogSignEntry? entry)
        {
            if (catalog.TryGetSign(new SignId(signIdValue), out entry) &&
                entry is not null &&
                entry.Tier == CatalogTier.MinimalVertical &&
                entry.Status.Editing == EditingSupportStatus.Supported)
            {
                return true;
            }

            entry = null;
            return false;
        }

        void AddIfSupported(
            ImmutableArray<NeumeMenuItem>.Builder builder,
            string signIdValue,
            string label,
            string shortcutHint,
            EditorPhysicalKey? quickKey = null,
            AnchorRole? anchorRole = null)
        {
            if (IsSupported(signIdValue, out _))
            {
                builder.Add(NeumeMenuItem.Sign(label, shortcutHint, new SignId(signIdValue), quickKey, anchorRole));
            }
        }

        void AddBasicNeumeMenu(
            EditorPhysicalKey triggerKey,
            string triggerLabel,
            string baseSignId,
            string baseLabel,
            Action<ImmutableArray<NeumeMenuItem>.Builder>? buildAscending = null,
            Action<ImmutableArray<NeumeMenuItem>.Builder>? buildDescending = null)
        {
            if (!IsSupported(baseSignId, out _))
            {
                return;
            }

            var ascBuilder = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            buildAscending?.Invoke(ascBuilder);

            var descBuilder = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            buildDescending?.Invoke(descBuilder);

            var items = ImmutableArray.Create(
                NeumeMenuItem.Sign(baseLabel, triggerLabel, new SignId(baseSignId), triggerKey),
                NeumeMenuItem.Submenu("Ascending", ascBuilder.ToImmutable()),
                NeumeMenuItem.Submenu("Descending", descBuilder.ToImmutable()));

            menus[triggerKey] = new NeumeMenuDefinition(triggerKey, triggerLabel, baseLabel, items);
        }

        // 1. Basic neumes (Melodos letters)
        AddBasicNeumeMenu(EditorPhysicalKey.KeyI, "I", "neume.ison", "Ison (0)");

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyO,
            "O",
            "neume.oligon",
            "Oligon (+1)",
            buildAscending: asc =>
            {
                AddIfSupported(asc, "neume.oligon_kentemata_below", "Oligon + Kentemata Below (+1, +1)", "1", EditorPhysicalKey.Digit1);
                AddIfSupported(asc, "neume.oligon_kentima_below", "Oligon + Kentima Below (+2)", "2", EditorPhysicalKey.Digit2);
                AddIfSupported(asc, "neume.oligon_kentima_above", "Oligon + Kentima Above (+3)", "3", EditorPhysicalKey.Digit3);
                AddIfSupported(asc, "neume.oligon_hypsili", "Oligon + Hypsili (+4)", "4", EditorPhysicalKey.Digit4);
                AddIfSupported(asc, "neume.oligon_kentemata_above", "Oligon + Kentemata Above (+1, +1)", "5", EditorPhysicalKey.Digit5);
                AddIfSupported(asc, "neume.kentima", "Kentima (+2)", "6", EditorPhysicalKey.Digit6);
            });

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyK,
            "K",
            "neume.kentemata",
            "Kentemata (+1)",
            buildAscending: asc =>
            {
                AddIfSupported(asc, "neume.oligon_kentemata_below", "Oligon + Kentemata Below (+1, +1)", "1", EditorPhysicalKey.Digit1);
                AddIfSupported(asc, "neume.oligon_kentemata_above", "Oligon + Kentemata Above (+1, +1)", "2", EditorPhysicalKey.Digit2);
            });

        AddBasicNeumeMenu(EditorPhysicalKey.KeyP, "P", "neume.petaste", "Petaste (+1)");
        AddBasicNeumeMenu(EditorPhysicalKey.KeyA, "A", "neume.apostrophos", "Apostrophos (-1)");

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyE,
            "E",
            "neume.elafron",
            "Elafron (-2)",
            buildDescending: desc =>
            {
                AddIfSupported(desc, "neume.elafron_apostrophos", "Syneches Elafron (-3)", "3", EditorPhysicalKey.Digit3);
            });

        AddBasicNeumeMenu(EditorPhysicalKey.KeyU, "U", "neume.hyporrhoe", "Hyporrhoe (-1, -1)");
        AddBasicNeumeMenu(EditorPhysicalKey.KeyJ, "J", "neume.oxeia", "Oxeia (+1)");
        AddBasicNeumeMenu(EditorPhysicalKey.KeyX, "X", "neume.chamilis", "Chamilis (-4)");

        // 2. Temporal signs
        var gorgonItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(gorgonItems, "time.gorgon", "Gorgon (Above)", "G / 1", EditorPhysicalKey.Digit1, AnchorRole.Above);
        AddIfSupported(gorgonItems, "time.gorgon", "Gorgon (Below)", "2", EditorPhysicalKey.Digit2, AnchorRole.Below);
        AddIfSupported(gorgonItems, "time.digorgon", "Digorgon", "3", EditorPhysicalKey.Digit3, AnchorRole.Above);
        if (gorgonItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyG] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyG, "G", "Gorgon", gorgonItems.ToImmutable());
        }

        var klasmaItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(klasmaItems, "time.klasma", "Klasma (Above)", "T / 1", EditorPhysicalKey.Digit1, AnchorRole.Above);
        AddIfSupported(klasmaItems, "time.klasma", "Klasma (Below)", "2", EditorPhysicalKey.Digit2, AnchorRole.Below);
        if (klasmaItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyT] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyT, "T", "Klasma", klasmaItems.ToImmutable());
        }

        var hapliItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(hapliItems, "time.hapli", "Hapli (Apli)", ". / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(hapliItems, "time.dipli", "Dipli", "2", EditorPhysicalKey.Digit2);
        if (hapliItems.Count > 0)
        {
            menus[EditorPhysicalKey.Period] = new NeumeMenuDefinition(
                EditorPhysicalKey.Period, ".", "Hapli", hapliItems.ToImmutable());
        }

        var argonItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(argonItems, "time.argon", "Argon", "R / 1", EditorPhysicalKey.Digit1);
        if (argonItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyR] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyR, "R", "Argon", argonItems.ToImmutable());
        }

        // 3. Decorative / quality signs (W)
        var decorativeItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(decorativeItems, "quality.psifiston", "Psifiston", "W / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(decorativeItems, "quality.omalon", "Omalon", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(decorativeItems, "quality.heteron", "Heteron", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(decorativeItems, "quality.vareia", "Vareia", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(decorativeItems, "quality.antikenoma", "Antikenoma", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(decorativeItems, "time.korona", "Korona (Fermata)", "6", EditorPhysicalKey.Digit6);
        if (decorativeItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyW] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyW, "W", "Decorative & Quality", decorativeItems.ToImmutable());
        }

        // 4. Fthorai (F)
        var fthoraItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(fthoraItems, "fthora.diatonic_ni", "Diatonic Ni", "F / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(fthoraItems, "fthora.diatonic_pa", "Diatonic Pa", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(fthoraItems, "fthora.chromatic_soft_di", "Soft Chromatic Di", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(fthoraItems, "fthora.chromatic_hard_di", "Hard Chromatic Di", "4", EditorPhysicalKey.Digit4);
        if (fthoraItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyF] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyF, "F", "Fthora", fthoraItems.ToImmutable());
        }

        // 5. Direct measure & breath keys
        if (IsSupported("measure.single_bar", out _))
        {
            direct[EditorPhysicalKey.Backslash] = new SignId("measure.single_bar");
        }

        if (IsSupported("measure.stavros", out _))
        {
            direct[EditorPhysicalKey.Equal] = new SignId("measure.stavros");
        }

        return new NeumeInputMenuMap(
            menus.ToFrozenDictionary(),
            direct.ToFrozenDictionary());
    }
}
