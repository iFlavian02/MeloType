using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public enum NeumeMenuAction
{
    ClearAccidentals = 1,
}

/// <summary>
/// A single entry inside a Melodos-style Neume Mode popup menu or submenu.
/// </summary>
public sealed record NeumeMenuItem(
    string Label,
    string ShortcutHint,
    SignId? SignId,
    AnchorRole? AnchorRole,
    EditorPhysicalKey? QuickKey,
    ImmutableArray<NeumeMenuItem> SubItems,
    NeumeMenuAction? Action = null)
{
    public bool IsSubmenu => SignId is null && Action is null;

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
        ImmutableArray<NeumeMenuItem> subItems,
        string shortcutHint = "→",
        EditorPhysicalKey? quickKey = null)
        => new(label, shortcutHint, null, null, quickKey, subItems.IsDefault ? ImmutableArray<NeumeMenuItem>.Empty : subItems);

    public static NeumeMenuItem ActionItem(
        string label,
        string shortcutHint,
        NeumeMenuAction action,
        EditorPhysicalKey? quickKey = null)
        => new(label, shortcutHint, null, null, quickKey, ImmutableArray<NeumeMenuItem>.Empty, action);
}

/// <summary>
/// Top-level Melodos-style popup menu bound to a single physical trigger key in Neume Mode.
/// </summary>
public sealed record NeumeMenuDefinition(
    EditorPhysicalKey TriggerKey,
    string TriggerLabel,
    string Title,
    ImmutableArray<NeumeMenuItem> Items,
    int InitialSelectedIndex = 0);

/// <summary>
/// State for the compact two-step placement prompt (<c>Above</c> / <c>Below</c>).
/// </summary>
public sealed record NeumePlacementPromptState(
    SignId SignId,
    string SignLabel,
    int SelectedIndex,
    bool ReplaceConflicting = false)
{
    public static readonly ImmutableArray<NeumeMenuItem> Options =
    [
        new NeumeMenuItem("Above", "1", null, AnchorRole.Above, EditorPhysicalKey.Digit1, ImmutableArray<NeumeMenuItem>.Empty),
        new NeumeMenuItem("Below", "2", null, AnchorRole.Below, EditorPhysicalKey.Digit2, ImmutableArray<NeumeMenuItem>.Empty),
    ];

    public AnchorRole SelectedAnchorRole => SelectedIndex == 1 ? AnchorRole.Below : AnchorRole.Above;
}

/// <summary>
/// Immutable state of an open Melodos-style Neume Mode popup menu.
/// </summary>
public sealed record NeumeMenuState(
    NeumeMenuDefinition Menu,
    int SelectedIndex,
    int? SubmenuSelectedIndex = null,
    NeumePlacementPromptState? PlacementPrompt = null)
{
    public bool IsSubmenuOpen => SubmenuSelectedIndex.HasValue;

    public bool IsPlacementPromptOpen => PlacementPrompt is not null;

    public NeumeMenuItem ActiveTopItem => Menu.Items[SelectedIndex];

    public NeumeMenuItem? ActiveSubItem =>
        SubmenuSelectedIndex is { } subIdx &&
        subIdx >= 0 &&
        subIdx < ActiveTopItem.SubItems.Length
            ? ActiveTopItem.SubItems[subIdx]
            : null;
}

/// <summary>
/// Central placement rules for Neume Mode component attachment and two-step prompting.
/// </summary>
public static class NeumePlacementRules
{
    public static AnchorRole? ResolvePredeterminedAnchor(CatalogSignEntry entry, bool targetIsMartyria)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Category == SignCategory.Accidental)
        {
            if (entry.SignId.Value.Contains("diesis", StringComparison.OrdinalIgnoreCase))
            {
                return AnchorRole.Below;
            }

            if (entry.SignId.Value.Contains("yfesis", StringComparison.OrdinalIgnoreCase))
            {
                return AnchorRole.Above;
            }
        }

        if (entry.SignId.Value is "time.hapli" or "time.dipli" or "time.tripli")
        {
            return AnchorRole.Below;
        }

        if (targetIsMartyria &&
            entry.Category is SignCategory.Fthora or SignCategory.TempoSign or SignCategory.TimeSign or SignCategory.QualitySign)
        {
            return AnchorRole.Above;
        }

        return null;
    }

    public static bool RequiresPlacementPrompt(
        CatalogSignEntry entry,
        bool targetIsMartyria,
        AnchorRole? explicitAnchorRole = null)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (explicitAnchorRole.HasValue || ResolvePredeterminedAnchor(entry, targetIsMartyria).HasValue)
        {
            return false;
        }

        return entry.Category is SignCategory.TimeSign or SignCategory.Fthora or SignCategory.QualitySign &&
               entry.AllowedAnchorRoles.Contains(AnchorRole.Above) &&
               entry.AllowedAnchorRoles.Contains(AnchorRole.Below);
    }

    public static AnchorRole ResolveEffectiveAnchor(
        CatalogSignEntry entry,
        bool targetIsMartyria,
        AnchorRole? explicitAnchorRole = null)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (explicitAnchorRole is { } explicitRole)
        {
            return explicitRole;
        }

        if (ResolvePredeterminedAnchor(entry, targetIsMartyria) is { } predetermined)
        {
            return predetermined;
        }

        return entry.AllowedAnchorRoles.Length > 0
            ? entry.AllowedAnchorRoles[0]
            : AnchorRole.Above;
    }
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
                (entry.Status.Editing == EditingSupportStatus.Supported ||
                 entry.Status.Display == DisplaySupportStatus.Validated))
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

        void AddCompound(
            ImmutableArray<NeumeMenuItem>.Builder builder,
            string signIdValue,
            string label)
        {
            if (!IsSupported(signIdValue, out var entry) || entry is null)
            {
                return;
            }

            var netSteps = ComputeNetSteps(entry);
            var stepDigit = Math.Clamp(Math.Abs(netSteps), 0, 9);
            var (quickKey, hint) = DigitToKeyAndHint(stepDigit);
            builder.Add(NeumeMenuItem.Sign(label, hint, new SignId(signIdValue), quickKey));
        }

        void AddCompoundWithDigit(
            ImmutableArray<NeumeMenuItem>.Builder builder,
            string signIdValue,
            string label,
            int stepDigit)
        {
            if (!IsSupported(signIdValue, out _))
            {
                return;
            }

            var (quickKey, hint) = DigitToKeyAndHint(Math.Clamp(stepDigit, 0, 9));
            builder.Add(NeumeMenuItem.Sign(label, hint, new SignId(signIdValue), quickKey));
        }

        void AddBasicNeumeMenu(
            EditorPhysicalKey triggerKey,
            string triggerLabel,
            string baseSignId,
            string baseLabel,
            Action<ImmutableArray<NeumeMenuItem>.Builder>? buildAscending = null,
            Action<ImmutableArray<NeumeMenuItem>.Builder>? buildDescending = null,
            Action<ImmutableArray<NeumeMenuItem>.Builder>? buildExtraTopItems = null)
        {
            if (!IsSupported(baseSignId, out _))
            {
                return;
            }

            var topBuilder = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            topBuilder.Add(NeumeMenuItem.Sign(baseLabel, triggerLabel, new SignId(baseSignId), triggerKey));
            buildExtraTopItems?.Invoke(topBuilder);

            var ascBuilder = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            buildAscending?.Invoke(ascBuilder);

            var descBuilder = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            buildDescending?.Invoke(descBuilder);

            topBuilder.Add(NeumeMenuItem.Submenu("Ascending", ascBuilder.ToImmutable()));
            topBuilder.Add(NeumeMenuItem.Submenu("Descending", descBuilder.ToImmutable()));

            menus[triggerKey] = new NeumeMenuDefinition(triggerKey, triggerLabel, baseLabel, topBuilder.ToImmutable());
        }

        // 1. Basic neumes (Melodos letters) with interval-step mapping for all validated compounds
        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyI,
            "I",
            "neume.ison",
            "Ison (0)",
            buildExtraTopItems: top =>
            {
                var overOligon = ImmutableArray.CreateBuilder<NeumeMenuItem>();
                AddIfSupported(overOligon, "neume.ison_over_oligon", "Ison over Oligon (0)", "O / 0", EditorPhysicalKey.KeyO);
                AddCompoundWithDigit(overOligon, "neume.ison_kentemata_over_oligon", "Ison + Kentemata over Oligon (+1)", 1);
                if (overOligon.Count > 0)
                {
                    top.Add(NeumeMenuItem.Submenu("over Oligon", overOligon.ToImmutable(), "O →", EditorPhysicalKey.KeyO));
                }

                AddIfSupported(top, "neume.ison_over_petaste", "Ison over Petaste (0)", "P", EditorPhysicalKey.KeyP);
            },
            buildAscending: asc =>
            {
                AddCompound(asc, "neume.micro_ison", "Micro Ison (0)");
            },
            buildDescending: desc =>
            {
                AddCompound(desc, "neume.ison_apostrophos", "Ison + Apostrophos (-1)");
            });

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyO,
            "O",
            "neume.oligon",
            "Oligon (+1)",
            buildExtraTopItems: top =>
            {
                AddIfSupported(top, "neume.oligon_over_petaste", "Oligon over Petaste (+2)", "P", EditorPhysicalKey.KeyP);
            },
            buildAscending: asc =>
            {
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_above", "Oligon + Kentemata Above (+1, +1)", 1);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_below", "Oligon + Kentemata Below (+1, +1)", 1);
                AddCompoundWithDigit(asc, "neume.oligon_kentima_below", "Oligon + Kentima Below (+2)", 2);
                AddCompoundWithDigit(asc, "neume.oligon_kentima_above", "Oligon + Kentima Above (+3)", 3);
                AddCompoundWithDigit(asc, "neume.oligon_hypsili", "Oligon + Hypsili Right (+4)", 4);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_hypsili", "Oligon + Hypsili Right + Kentemata (+4, +1)", 4);
                AddCompoundWithDigit(asc, "neume.oligon_hypsili_left", "Oligon + Hypsili Left (+5)", 5);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_hypsili_left", "Oligon + Hypsili Left + Kentemata (+5, +1)", 5);
                AddCompoundWithDigit(asc, "neume.oligon_kentima_hypsili_right", "Oligon + Hypsili + Kentima (+6)", 6);
                AddCompoundWithDigit(asc, "neume.oligon_kentima_hypsili_left", "Oligon + Hypsili over Kentima (+7)", 7);
                AddCompoundWithDigit(asc, "neume.oligon_double_hypsili", "Oligon + Double Hypsili (+8)", 8);
                AddCompoundWithDigit(asc, "neume.oligon_kentima_double_hypsili", "Oligon + Double Hypsili + Kentemata (+9)", 9);
            });

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyK,
            "K",
            "neume.kentemata",
            "Kentemata (+1)",
            buildAscending: asc =>
            {
                AddCompound(asc, "neume.ison_kentemata_over_oligon", "Ison + Kentemata over Oligon (+1)");
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_above", "Oligon + Kentemata Above (+1, +1)", 1);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_below", "Oligon + Kentemata Below (+1, +1)", 1);
                AddCompoundWithDigit(asc, "neume.kentima", "Kentima (+2)", 2);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_hypsili", "Oligon + Hypsili Right + Kentemata (+4, +1)", 4);
                AddCompoundWithDigit(asc, "neume.oligon_kentemata_hypsili_left", "Oligon + Hypsili Left + Kentemata (+5, +1)", 5);
                AddCompoundWithDigit(asc, "neume.petaste_kentemata_double_hypsili", "Petaste + Double Hypsili + Kentemata (+9)", 9);
            },
            buildDescending: desc =>
            {
                AddCompound(desc, "neume.apostrophos_kentemata_over_oligon", "Apostrophos + Kentemata over Oligon (0)");
                AddCompound(desc, "neume.elafron_kentemata_over_oligon", "Elafron + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.hyporrhoe_kentemata_over_oligon", "Hyporrhoe + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.syneches_elafron_kentemata_over_oligon", "Syneches Elafron + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.elafron_apostrophos_kentemata_over_oligon", "Elafron + Apostrophos + Kentemata over Oligon (-2)");
                AddCompound(desc, "neume.chamilis_kentemata_over_oligon", "Chamilis + Kentemata over Oligon (-3)");
            });

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyP,
            "P",
            "neume.petaste",
            "Petaste (+1)",
            buildExtraTopItems: top =>
            {
                AddIfSupported(top, "neume.oligon_over_petaste", "Oligon over Petaste (+2)", "O", EditorPhysicalKey.KeyO);
            },
            buildAscending: asc =>
            {
                AddCompoundWithDigit(asc, "neume.petaste_kentima_above", "Petaste + Kentima Above (+3)", 3);
                AddCompoundWithDigit(asc, "neume.petaste_hypsili_right", "Petaste + Hypsili Right (+4)", 4);
                AddCompoundWithDigit(asc, "neume.petaste_hypsili_left", "Petaste + Hypsili Left (+5)", 5);
                AddCompoundWithDigit(asc, "neume.petaste_kentima_hypsili_right", "Petaste + Hypsili + Kentima (+6)", 6);
                AddCompoundWithDigit(asc, "neume.petaste_kentima_hypsili_left", "Petaste + Hypsili over Kentima (+7)", 7);
                AddCompoundWithDigit(asc, "neume.petaste_double_hypsili", "Petaste + Double Hypsili (+8)", 8);
                AddCompoundWithDigit(asc, "neume.petaste_kentemata_double_hypsili", "Petaste + Double Hypsili + Kentemata (+9)", 9);
            });

        // Apostrophos (A): Melodos schema (A, 2, S, I, O -> Oligon, P -> Petaste; J, E, X skipped)
        if (IsSupported("neume.apostrophos", out _))
        {
            var apostrophosItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            apostrophosItems.Add(NeumeMenuItem.Sign("Apostrophos (-1)", "A", new SignId("neume.apostrophos"), EditorPhysicalKey.KeyA));
            AddIfSupported(apostrophosItems, "neume.apostrophos_double", "Double Apostrophos (-1, -1)", "2", EditorPhysicalKey.Digit2);
            AddIfSupported(apostrophosItems, "neume.syneches_elafron", "Syneches Elafron (-1, -1)", "S", EditorPhysicalKey.KeyS);
            AddIfSupported(apostrophosItems, "neume.ison_apostrophos", "Ison + Apostrophos (0, -1)", "I", EditorPhysicalKey.KeyI);

            var apostrophosOligon = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            AddCompoundWithDigit(apostrophosOligon, "neume.apostrophos_over_oligon", "Apostrophos over Oligon (1)", 1);
            AddCompoundWithDigit(apostrophosOligon, "neume.apostrophos_kentemata_over_oligon", "Apostrophos + Kentemata over Oligon (1 + 1)", 1);
            AddCompoundWithDigit(apostrophosOligon, "neume.syneches_elafron_kentemata_over_oligon", "Syneches Elafron + Kentemata over Oligon (1 - 1 + 1)", 2);
            AddCompoundWithDigit(apostrophosOligon, "neume.elafron_apostrophos_over_oligon", "Elafron + Apostrophos over Oligon (3)", 3);
            AddCompoundWithDigit(apostrophosOligon, "neume.elafron_apostrophos_kentemata_over_oligon", "Elafron + Apostrophos + Kentemata over Oligon (3 + 1)", 3);
            if (apostrophosOligon.Count > 0)
            {
                apostrophosItems.Add(NeumeMenuItem.Submenu("Oligon", apostrophosOligon.ToImmutable(), "O →", EditorPhysicalKey.KeyO));
            }

            var apostrophosPetaste = ImmutableArray.CreateBuilder<NeumeMenuItem>();
            AddCompoundWithDigit(apostrophosPetaste, "neume.apostrophos_over_petaste", "Apostrophos over Petaste (1)", 1);
            AddCompoundWithDigit(apostrophosPetaste, "neume.syneches_elafron_over_petaste", "Syneches Elafron over Petaste (1 - 1)", 2);
            AddCompoundWithDigit(apostrophosPetaste, "neume.elafron_apostrophos_over_petaste", "Elafron + Apostrophos over Petaste (3)", 3);
            if (apostrophosPetaste.Count > 0)
            {
                apostrophosItems.Add(NeumeMenuItem.Submenu("Petaste", apostrophosPetaste.ToImmutable(), "P →", EditorPhysicalKey.KeyP));
            }

            menus[EditorPhysicalKey.KeyA] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyA,
                "A",
                "Apostrophos (-1)",
                apostrophosItems.ToImmutable());
        }

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyE,
            "E",
            "neume.elafron",
            "Elafron (-2)",
            buildDescending: desc =>
            {
                AddCompound(desc, "neume.elafron_kentemata_over_oligon", "Elafron + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.syneches_elafron_kentemata_over_oligon", "Syneches Elafron + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.syneches_elafron", "Syneches Elafron (-1, -1)");
                AddCompound(desc, "neume.elafron_over_oligon", "Elafron over Oligon (-2)");
                AddCompound(desc, "neume.elafron_over_petaste", "Elafron over Petaste (-2)");
                AddCompound(desc, "neume.syneches_elafron_over_petaste", "Syneches Elafron over Petaste (-2)");
                AddCompound(desc, "neume.elafron_apostrophos_kentemata_over_oligon", "Elafron + Apostrophos + Kentemata over Oligon (-2)");
                AddCompound(desc, "neume.elafron_apostrophos", "Elafron + Apostrophos (-3)");
                AddCompound(desc, "neume.elafron_apostrophos_over_oligon", "Elafron + Apostrophos over Oligon (-3)");
                AddCompound(desc, "neume.elafron_apostrophos_over_petaste", "Elafron + Apostrophos over Petaste (-3)");
            });

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyU,
            "U",
            "neume.hyporrhoe",
            "Hyporrhoe (-1, -1)",
            buildDescending: desc =>
            {
                AddCompound(desc, "neume.hyporrhoe_kentemata_over_oligon", "Hyporrhoe + Kentemata over Oligon (-1)");
                AddCompound(desc, "neume.hyporrhoe_over_oligon", "Hyporrhoe over Oligon (-2)");
                AddCompound(desc, "neume.hyporrhoe_over_petaste", "Hyporrhoe over Petaste (-2)");
            });

        AddBasicNeumeMenu(EditorPhysicalKey.KeyJ, "J", "neume.oxeia", "Oxeia (+1)");

        AddBasicNeumeMenu(
            EditorPhysicalKey.KeyX,
            "X",
            "neume.chamilis",
            "Chamilis (-4)",
            buildDescending: desc =>
            {
                AddCompound(desc, "neume.chamilis_kentemata_over_oligon", "Chamilis + Kentemata over Oligon (-3)");
                AddCompound(desc, "neume.chamilis_over_oligon", "Chamilis over Oligon (-4)");
                AddCompound(desc, "neume.chamilis_over_petaste", "Chamilis over Petaste (-4)");
                AddCompound(desc, "neume.chamilis_apostrophos", "Chamilis + Apostrophos (-5)");
                AddCompound(desc, "neume.chamilis_apostrophos_over_petaste", "Chamilis + Apostrophos over Petaste (-5)");
                AddCompound(desc, "neume.chamilis_elafron", "Chamilis + Elafron (-6)");
                AddCompound(desc, "neume.chamilis_elafron_over_petaste", "Chamilis + Elafron over Petaste (-6)");
                AddCompound(desc, "neume.chamilis_elafron_apostrophos", "Chamilis + Elafron + Apostrophos (-7)");
                AddCompound(desc, "neume.chamilis_elafron_apostrophos_over_petaste", "Chamilis + Elafron + Apostrophos over Petaste (-7)");
                AddCompound(desc, "neume.double_chamilis", "Double Chamilis (-8)");
                AddCompound(desc, "neume.double_chamilis_over_petaste", "Double Chamilis over Petaste (-8)");
                AddCompound(desc, "neume.double_chamilis_apostrophos", "Double Chamilis + Apostrophos (-9)");
                AddCompound(desc, "neume.double_chamilis_apostrophos_over_petaste", "Double Chamilis + Apostrophos over Petaste (-9)");
            });

        // 2. Temporal signs (deduplicated; Above/Below handled by two-step placement prompt)
        var gorgonItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(gorgonItems, "time.gorgon", "Gorgon", "G / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(gorgonItems, "time.digorgon", "Digorgon", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(gorgonItems, "time.digorgon_dotted", "Dotted Digorgon", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(gorgonItems, "time.digorgon_dotted_second", "Digorgon (apli 2nd)", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(gorgonItems, "time.digorgon_dotted_third", "Digorgon (apli 3rd)", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(gorgonItems, "time.trigorgon", "Trigorgon", "6", EditorPhysicalKey.Digit6);
        AddIfSupported(gorgonItems, "time.trigorgon_alt", "Trigorgon (Alt)", "7", EditorPhysicalKey.Digit7);
        AddIfSupported(gorgonItems, "time.trigorgon_dotted_first", "Trigorgon (apli 1st)", "8", EditorPhysicalKey.Digit8);
        AddIfSupported(gorgonItems, "time.trigorgon_dotted_fourth", "Trigorgon (apli 4th)", "9", EditorPhysicalKey.Digit9);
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
        AddIfSupported(hapliItems, "time.tripli", "Tripli", "3", EditorPhysicalKey.Digit3);
        if (hapliItems.Count > 0)
        {
            menus[EditorPhysicalKey.Period] = new NeumeMenuDefinition(
                EditorPhysicalKey.Period, ".", "Hapli", hapliItems.ToImmutable());
        }

        var argonItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(argonItems, "time.argon", "Argon", "R / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(argonItems, "time.diargon", "Diargon / Hemiolion", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(argonItems, "time.triargon", "Triargon", "3", EditorPhysicalKey.Digit3);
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
        AddIfSupported(decorativeItems, "quality.antikenoma_short", "Short Antikenoma", "7", EditorPhysicalKey.Digit7);
        AddIfSupported(decorativeItems, "quality.lygisma", "Lygisma", "8", EditorPhysicalKey.Digit8);
        AddIfSupported(decorativeItems, "quality.psifiston_inclined", "Inclined Psifiston", "9", EditorPhysicalKey.Digit9);
        AddIfSupported(decorativeItems, "quality.tsakisma", "Tsakisma", "0", EditorPhysicalKey.Digit0);
        if (decorativeItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyW] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyW, "W", "Decorative & Quality", decorativeItems.ToImmutable());
        }

        // 4. Fthorai (F)
        var fthoraItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(fthoraItems, "fthora.diatonic_ni", "Diatonic Ni", "F / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(fthoraItems, "fthora.diatonic_pa", "Diatonic Pa", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(fthoraItems, "fthora.diatonic_vu", "Diatonic Vu", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(fthoraItems, "fthora.diatonic_ga", "Diatonic Ga", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(fthoraItems, "fthora.diatonic_di", "Diatonic Di", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(fthoraItems, "fthora.diatonic_ke", "Diatonic Ke", "6", EditorPhysicalKey.Digit6);
        AddIfSupported(fthoraItems, "fthora.diatonic_zo", "Diatonic Zo", "7", EditorPhysicalKey.Digit7);
        AddIfSupported(fthoraItems, "fthora.diatonic_ni_high", "Diatonic Ni'", "8", EditorPhysicalKey.Digit8);

        var chromaticFthoraItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(chromaticFthoraItems, "fthora.chromatic_soft_di", "Soft Chromatic Di", "1", EditorPhysicalKey.Digit1);
        AddIfSupported(chromaticFthoraItems, "fthora.chromatic_soft_ni", "Soft Chromatic Ni", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(chromaticFthoraItems, "fthora.chromatic_hard_di", "Hard Chromatic Di", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(chromaticFthoraItems, "fthora.chromatic_hard_pa", "Hard Chromatic Pa", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(chromaticFthoraItems, "fthora.enharmonic_ajemi", "Enharmonic (Ajemi)", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(chromaticFthoraItems, "fthora.spathi", "Spathi", "6", EditorPhysicalKey.Digit6);
        AddIfSupported(chromaticFthoraItems, "fthora.mustaar", "Mustaar", "7", EditorPhysicalKey.Digit7);
        AddIfSupported(chromaticFthoraItems, "fthora.nisabur", "Nisabur", "8", EditorPhysicalKey.Digit8);
        if (chromaticFthoraItems.Count > 0)
        {
            fthoraItems.Add(NeumeMenuItem.Submenu("Chromatic & Chroai", chromaticFthoraItems.ToImmutable()));
        }

        if (fthoraItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyF] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyF, "F", "Fthora", fthoraItems.ToImmutable());
        }

        // 5. Accidentals (Q) — ifes variants above, neutral 0 in the middle (initial selection), dies variants below
        var accidentalItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(accidentalItems, "accidental.yfesis_micro", "Micro Yfesis", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(accidentalItems, "accidental.yfesis_general", "General Yfesis", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(accidentalItems, "accidental.yfesis_double", "Double Yfesis", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(accidentalItems, "accidental.yfesis", "Yfesis (Flat)", "1", EditorPhysicalKey.Digit1);
        var neutralIndex = accidentalItems.Count;
        accidentalItems.Add(NeumeMenuItem.ActionItem("0 (Clear Accidentals)", "0", NeumeMenuAction.ClearAccidentals, EditorPhysicalKey.Digit0));
        AddIfSupported(accidentalItems, "accidental.diesis", "Diesis (Sharp)", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(accidentalItems, "accidental.diesis_general", "General Diesis", "6", EditorPhysicalKey.Digit6);
        AddIfSupported(accidentalItems, "accidental.diesis_micro", "Micro Diesis", "7", EditorPhysicalKey.Digit7);
        if (accidentalItems.Count > 1)
        {
            menus[EditorPhysicalKey.KeyQ] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyQ,
                "Q",
                "Accidentals",
                accidentalItems.ToImmutable(),
                InitialSelectedIndex: neutralIndex);
        }

        // 6. Tempo signs (C)
        var tempoItems = ImmutableArray.CreateBuilder<NeumeMenuItem>();
        AddIfSupported(tempoItems, "tempo.medium", "Medium", "C / 1", EditorPhysicalKey.Digit1);
        AddIfSupported(tempoItems, "tempo.troparesc", "Troparesc", "2", EditorPhysicalKey.Digit2);
        AddIfSupported(tempoItems, "tempo.stihiraric", "Stihiraric", "3", EditorPhysicalKey.Digit3);
        AddIfSupported(tempoItems, "tempo.papadic", "Papadic", "4", EditorPhysicalKey.Digit4);
        AddIfSupported(tempoItems, "tempo.super_papadic", "Super Papadic", "5", EditorPhysicalKey.Digit5);
        AddIfSupported(tempoItems, "tempo.recitativ", "Recitativ", "6", EditorPhysicalKey.Digit6);
        if (tempoItems.Count > 0)
        {
            menus[EditorPhysicalKey.KeyC] = new NeumeMenuDefinition(
                EditorPhysicalKey.KeyC, "C", "Tempo", tempoItems.ToImmutable());
        }

        // 7. Direct measure & breath keys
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

    private static int ComputeNetSteps(CatalogSignEntry entry)
    {
        if (entry.MinimalPlaybackHint is not { } hint)
        {
            return 0;
        }

        if (hint.StepDelta is { } delta)
        {
            return delta;
        }

        if (!hint.StepSequence.IsEmpty)
        {
            var sum = 0;
            foreach (var step in hint.StepSequence)
            {
                sum += step;
            }

            return sum;
        }

        return 0;
    }

    private static (EditorPhysicalKey Key, string Hint) DigitToKeyAndHint(int digit)
        => digit switch
        {
            0 => (EditorPhysicalKey.Digit0, "0"),
            1 => (EditorPhysicalKey.Digit1, "1"),
            2 => (EditorPhysicalKey.Digit2, "2"),
            3 => (EditorPhysicalKey.Digit3, "3"),
            4 => (EditorPhysicalKey.Digit4, "4"),
            5 => (EditorPhysicalKey.Digit5, "5"),
            6 => (EditorPhysicalKey.Digit6, "6"),
            7 => (EditorPhysicalKey.Digit7, "7"),
            8 => (EditorPhysicalKey.Digit8, "8"),
            9 => (EditorPhysicalKey.Digit9, "9"),
            _ => (EditorPhysicalKey.Digit0, "0"),
        };
}
