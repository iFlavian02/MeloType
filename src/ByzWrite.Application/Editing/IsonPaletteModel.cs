using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Editing;

public enum IsonLocalMarkerState
{
    None = 0,
    Set = 1,
    Stop = 2,
}

public enum IsonNavigationOutcome
{
    Moved = 0,
    ReachedEndOfSection = 1,
    ReachedStartOfSection = 2,
    NoClusterInSection = 3,
}

public sealed record IsonNavigationResult(
    IsonNavigationOutcome Outcome,
    CaretPosition Caret,
    bool SectionEndIndicatorVisible);

public sealed record ActiveIsonStatus(
    bool HasActiveCluster,
    IsonLocalMarkerState LocalState,
    PitchDescriptor? LocalPitch,
    SignId? LocalSignId,
    PitchDescriptor? EffectivePitch,
    bool IsEffectiveStopped)
{
    public static ActiveIsonStatus Empty { get; } = new(
        HasActiveCluster: false,
        LocalState: IsonLocalMarkerState.None,
        LocalPitch: null,
        LocalSignId: null,
        EffectivePitch: null,
        IsEffectiveStopped: false);
}

public sealed record IsonPaletteItem(
    SignId SignId,
    IsonChangeKind ChangeKind,
    PitchDescriptor? Pitch,
    string NameEn,
    string NameRo,
    string NameEl,
    string ShortLabel,
    string ShortcutLabel,
    EditorPhysicalKey? PhysicalKey,
    EditorKeyModifiers Modifiers);

/// <summary>
/// Maps catalog <c>MinimalVertical</c> <see cref="SignCategory.IsonIndicator"/> signs
/// to Ison Mode palette entries, physical shortcuts, and pure active-ison queries.
/// </summary>
public sealed class IsonKeyMap
{
    private static readonly string[] CanonicalPitchOrder = ["Ni", "Pa", "Vu", "Ga", "Di", "Ke", "Zo"];

    private readonly FrozenDictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), IsonPaletteItem> _byKey;
    private readonly FrozenDictionary<SignId, IsonPaletteItem> _bySignId;

    private IsonKeyMap(
        ImmutableArray<IsonPaletteItem> paletteItems,
        FrozenDictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), IsonPaletteItem> byKey,
        FrozenDictionary<SignId, IsonPaletteItem> bySignId)
    {
        PaletteItems = paletteItems;
        _byKey = byKey;
        _bySignId = bySignId;
    }

    public ImmutableArray<IsonPaletteItem> PaletteItems { get; }

    public static IsonKeyMap FromCatalog(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var paletteBuilder = ImmutableArray.CreateBuilder<IsonPaletteItem>();
        var keyMap = new Dictionary<(EditorPhysicalKey Key, EditorKeyModifiers Modifiers), IsonPaletteItem>();
        var signMap = new Dictionary<SignId, IsonPaletteItem>();

        foreach (var entry in catalog.Signs)
        {
            if (entry.Tier != CatalogTier.MinimalVertical ||
                entry.Status.Editing != EditingSupportStatus.Supported ||
                entry.Category != SignCategory.IsonIndicator)
            {
                continue;
            }

            var isStop = string.Equals(entry.SignId.Value, "ison.stop", StringComparison.Ordinal) ||
                         string.Equals(entry.MinimalPlaybackHint?.IsonPitch, "Stop", StringComparison.OrdinalIgnoreCase);

            var changeKind = isStop ? IsonChangeKind.Stop : IsonChangeKind.Set;
            PitchDescriptor? pitch = null;
            if (!isStop)
            {
                var rawPitch = entry.MinimalPlaybackHint?.IsonPitch;
                if (!TryResolvePitchDescriptor(rawPitch, out pitch))
                {
                    var suffix = entry.SignId.Value.StartsWith("ison.", StringComparison.Ordinal)
                        ? entry.SignId.Value["ison.".Length..]
                        : null;
                    TryResolvePitchDescriptor(suffix, out pitch);
                }

                if (pitch is null)
                {
                    continue;
                }
            }

            EditorPhysicalKey? physicalKey = null;
            var modifiers = EditorKeyModifiers.None;
            var shortcutLabel = string.Empty;

            if (entry.DefaultShortcut is { } shortcut &&
                string.Equals(shortcut.Mode, "Ison", StringComparison.OrdinalIgnoreCase) &&
                TryParsePhysicalKey(shortcut.PhysicalKey, out var parsedKey, out var label))
            {
                physicalKey = parsedKey;
                modifiers = ParseModifiers(shortcut.Modifiers);
                shortcutLabel = label;
            }

            var shortLabel = isStop ? "Stop" : pitch!.StepName;
            var item = new IsonPaletteItem(
                entry.SignId,
                changeKind,
                pitch,
                entry.NameEn,
                entry.NameRo,
                entry.NameEl,
                shortLabel,
                shortcutLabel,
                physicalKey,
                modifiers);

            paletteBuilder.Add(item);
            signMap.TryAdd(item.SignId, item);
            if (physicalKey is { } key)
            {
                keyMap.TryAdd((key, modifiers), item);
            }
        }

        paletteBuilder.Sort(static (a, b) => GetSortOrder(a).CompareTo(GetSortOrder(b)));
        return new IsonKeyMap(
            paletteBuilder.ToImmutable(),
            keyMap.ToFrozenDictionary(),
            signMap.ToFrozenDictionary());
    }

    public bool TryResolve(
        EditorPhysicalKey physicalKey,
        EditorKeyModifiers modifiers,
        out IsonPaletteItem? item)
        => _byKey.TryGetValue((physicalKey, modifiers), out item);

    public bool TryGetBySignId(SignId signId, out IsonPaletteItem? item)
        => _bySignId.TryGetValue(signId, out item);

    public static Result<IsonChange, Diagnostic> ResolveIsonChange(NotationCatalog catalog, SignId signId)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        if (!catalog.TryGetSign(signId, out var entry) || entry is null)
        {
            return Result.Fail<IsonChange>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown ison sign '{signId.Value}'.",
                signId.Value);
        }

        if (entry.Category != SignCategory.IsonIndicator)
        {
            return Result.Fail<IsonChange>(
                DiagnosticCodes.CatInvalidIsonChange,
                $"Sign '{signId.Value}' is not a valid IsonIndicator sign.",
                signId.Value);
        }

        if (string.Equals(signId.Value, "ison.stop", StringComparison.Ordinal) ||
            string.Equals(entry.MinimalPlaybackHint?.IsonPitch, "Stop", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Ok(IsonChange.Stop(signId));
        }

        var rawPitch = entry.MinimalPlaybackHint?.IsonPitch;
        if (!TryResolvePitchDescriptor(rawPitch, out var pitch))
        {
            var suffix = signId.Value.StartsWith("ison.", StringComparison.Ordinal)
                ? signId.Value["ison.".Length..]
                : null;
            TryResolvePitchDescriptor(suffix, out pitch);
        }

        if (pitch is null)
        {
            return Result.Fail<IsonChange>(
                DiagnosticCodes.CatInvalidIsonChange,
                $"Ison sign '{signId.Value}' does not define a valid pitch.",
                signId.Value);
        }

        return Result.Ok(IsonChange.Set(pitch, signId));
    }

    /// <summary>
    /// Computes both the local ison marker state on <paramref name="activeCluster"/> and the effective
    /// carried-over ison state within its <see cref="MusicSection"/> without mutating the document.
    /// </summary>
    public static ActiveIsonStatus ResolveActiveIsonStatus(BookDocument document, NeumeCluster? activeCluster)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (activeCluster is null)
        {
            return ActiveIsonStatus.Empty;
        }

        var localState = activeCluster.IsonChange switch
        {
            null => IsonLocalMarkerState.None,
            { Kind: IsonChangeKind.Set } => IsonLocalMarkerState.Set,
            { Kind: IsonChangeKind.Stop } => IsonLocalMarkerState.Stop,
            _ => IsonLocalMarkerState.None,
        };

        MusicSection? section = null;
        foreach (var candidate in document.MusicSections)
        {
            if (candidate.Id == activeCluster.MusicSectionId)
            {
                section = candidate;
                break;
            }
        }

        PitchDescriptor? effectivePitch = section?.IsonPolicy.IsEnabled == true
            ? section.IsonPolicy.InitialIsonPitch
            : null;
        var isStopped = false;

        var reachedTarget = false;
        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is MusicContextNode ctx &&
                    ctx.MusicSectionId == activeCluster.MusicSectionId &&
                    ctx.IsonChange is { } ctxIson)
                {
                    ApplyEffectiveChange(ctxIson, ref effectivePitch, ref isStopped);
                }
                else if (inline is NeumeCluster cluster &&
                         cluster.MusicSectionId == activeCluster.MusicSectionId)
                {
                    if (cluster.IsonChange is { } clusterIson)
                    {
                        ApplyEffectiveChange(clusterIson, ref effectivePitch, ref isStopped);
                    }

                    if (cluster.Id == activeCluster.Id)
                    {
                        reachedTarget = true;
                        break;
                    }
                }
            }

            if (reachedTarget)
            {
                break;
            }
        }

        return new ActiveIsonStatus(
            HasActiveCluster: true,
            LocalState: localState,
            LocalPitch: activeCluster.IsonChange?.Pitch,
            LocalSignId: activeCluster.IsonChange?.SignId,
            EffectivePitch: effectivePitch,
            IsEffectiveStopped: isStopped);
    }

    public static bool TryResolvePitchDescriptor(string? pitchName, out PitchDescriptor? pitch)
    {
        if (string.IsNullOrWhiteSpace(pitchName))
        {
            pitch = null;
            return false;
        }

        pitch = pitchName.Trim().ToLowerInvariant() switch
        {
            "ni" => PitchDescriptor.Ni,
            "pa" => PitchDescriptor.Pa,
            "vu" => PitchDescriptor.Vu,
            "ga" => PitchDescriptor.Ga,
            "di" => PitchDescriptor.Di,
            "ke" => PitchDescriptor.Ke,
            "zo" => PitchDescriptor.Zo,
            "low_di" => new PitchDescriptor("Di", -1),
            "low_ke" => new PitchDescriptor("Ke", -1),
            "high_zo" => new PitchDescriptor("Zo", +1),
            _ => null,
        };

        return pitch is not null;
    }

    private static void ApplyEffectiveChange(
        IsonChange change,
        ref PitchDescriptor? effectivePitch,
        ref bool isStopped)
    {
        if (change.Kind == IsonChangeKind.Set)
        {
            effectivePitch = change.Pitch;
            isStopped = false;
        }
        else if (change.Kind == IsonChangeKind.Stop)
        {
            effectivePitch = null;
            isStopped = true;
        }
    }

    private static int GetSortOrder(IsonPaletteItem item)
    {
        if (item.ChangeKind == IsonChangeKind.Stop)
        {
            return CanonicalPitchOrder.Length;
        }

        if (item.Pitch is { } pitch)
        {
            for (var i = 0; i < CanonicalPitchOrder.Length; i++)
            {
                if (string.Equals(CanonicalPitchOrder[i], pitch.StepName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        return CanonicalPitchOrder.Length + 1;
    }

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
}
