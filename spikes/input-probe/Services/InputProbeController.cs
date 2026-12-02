using System.Collections.Immutable;
using Avalonia.Input;
using ByzWrite.Spikes.InputProbe.Models;

namespace ByzWrite.Spikes.InputProbe.Services;

public sealed class InputProbeController
{
    private static readonly Dictionary<PhysicalKey, (string SignId, string Label, bool IsComponent)> NeumeKeyMap = new()
    {
        [PhysicalKey.Digit0] = ("neume.ison", "Ison", false),
        [PhysicalKey.Digit1] = ("neume.oligon", "Oligon", false),
        [PhysicalKey.Digit2] = ("neume.petaste", "Petaste", false),
        [PhysicalKey.Digit3] = ("neume.apostrophos", "Apostr", false),
        [PhysicalKey.Digit4] = ("neume.klasma", "Klasma", true),
        [PhysicalKey.Digit5] = ("neume.gorgon", "Gorgon", true)
    };

    private static readonly Dictionary<PhysicalKey, string> IsonKeyMap = new()
    {
        [PhysicalKey.Digit0] = "Stop",
        [PhysicalKey.Digit1] = "Ni",
        [PhysicalKey.Digit2] = "Pa",
        [PhysicalKey.Digit3] = "Vu",
        [PhysicalKey.Digit4] = "Ga",
        [PhysicalKey.Digit5] = "Di",
        [PhysicalKey.Digit6] = "Ke",
        [PhysicalKey.Digit7] = "Zo"
    };

    private readonly List<ProbeParagraph> _paragraphs = [];
    private readonly List<ProbeEventLogEntry> _eventLog = [];
    private int _sequence;
    private bool _lyricsDirtyForCurrentCluster;

    public InputProbeController(ShortcutPreset preset = ShortcutPreset.StandardFunctionKeys)
    {
        Shortcuts = ShortcutMap.CreateDefault(preset);
        Reset();
    }

    public EditorMode Mode { get; private set; } = EditorMode.Neume;

    public ShortcutMap Shortcuts { get; private set; }

    public IReadOnlyList<ProbeParagraph> Paragraphs => _paragraphs;

    public int ActiveParagraphIndex { get; private set; }

    /// <summary>
    /// Insertion / active node index inside the active paragraph (-1..Nodes.Length-1).
    /// Caret is positioned immediately after Nodes[ActiveNodeIndex] when >= 0.
    /// </summary>
    public int ActiveNodeIndex { get; private set; } = -1;

    public int DocumentRevision { get; private set; }

    public int UndoCount { get; private set; }

    public string PreeditText { get; private set; } = string.Empty;

    public int? PreeditCursorOffset { get; private set; }

    public bool IsComposing => !string.IsNullOrEmpty(PreeditText);

    public bool PendingFreeTextEntry { get; private set; }

    public bool ReachedEndOfSection { get; private set; }

    public string StatusMessage { get; private set; } = "Ready in Neume mode (F9).";

    public IReadOnlyList<ProbeEventLogEntry> EventLog => _eventLog;

    public event Action? StateChanged;

    public void Reset(ShortcutPreset? preset = null)
    {
        if (preset.HasValue)
        {
            Shortcuts = ShortcutMap.CreateDefault(preset.Value);
        }

        _paragraphs.Clear();
        _paragraphs.Add(new ProbeParagraph(Guid.NewGuid(), []));
        _eventLog.Clear();
        _sequence = 0;

        Mode = EditorMode.Neume;
        ActiveParagraphIndex = 0;
        ActiveNodeIndex = -1;
        DocumentRevision = 0;
        UndoCount = 0;
        PreeditText = string.Empty;
        PreeditCursorOffset = null;
        PendingFreeTextEntry = false;
        ReachedEndOfSection = false;
        _lyricsDirtyForCurrentCluster = false;
        StatusMessage = "Reset to empty document in Neume mode (F9).";

        StateChanged?.Invoke();
    }

    public void ApplyPreset(ShortcutPreset preset)
    {
        Shortcuts = ShortcutMap.CreateDefault(preset);
        Log("Preset", $"ShortcutPreset={preset}", "Applied shortcut preset");
        StatusMessage = $"Shortcut preset: {preset}";
        StateChanged?.Invoke();
    }

    public void SeedSampleChant()
    {
        _paragraphs.Clear();
        _paragraphs.Add(new ProbeParagraph(Guid.NewGuid(),
        [
            new ProbeNeumeNode(Guid.NewGuid(), "neume.ison", "Ison", [], null, "Ni"),
            new ProbeNeumeNode(Guid.NewGuid(), "neume.oligon", "Oligon", [], null, null),
            new ProbeNeumeNode(Guid.NewGuid(), "neume.petaste", "Petaste", ["Klasma"], null, null)
        ]));
        ActiveParagraphIndex = 0;
        ActiveNodeIndex = 0;
        DocumentRevision++;
        UndoCount++;
        ReachedEndOfSection = false;
        PendingFreeTextEntry = false;
        _lyricsDirtyForCurrentCluster = false;
        Log("Seed", "3 NeumeClusters", "Seeded sample chant");
        StatusMessage = "Seeded 3 sample neumes.";
        StateChanged?.Invoke();
    }

    public void SwitchMode(EditorMode targetMode, string source)
    {
        if (IsComposing)
        {
            PreeditText = string.Empty;
            PreeditCursorOffset = null;
        }

        EditorMode previous = Mode;
        Mode = targetMode;
        ReachedEndOfSection = false;
        _lyricsDirtyForCurrentCluster = false;

        if (targetMode == EditorMode.FreeText)
        {
            // EC13: entering FreeText does not mutate document until actual text arrives.
            PendingFreeTextEntry = true;
            StatusMessage = "Free Text mode (F11): type Romanian/Greek or Enter for new paragraph.";
        }
        else
        {
            PendingFreeTextEntry = false;
            if (targetMode == EditorMode.Lyrics)
            {
                EnsureActiveNeumeSelected();
                StatusMessage = "Lyrics mode (F12): type syllable, Space confirms & advances.";
            }
            else if (targetMode == EditorMode.Ison)
            {
                EnsureActiveNeumeSelected();
                StatusMessage = "Ison mode (F10): 1-7 sets Ni..Zo, 0 sets Stop, Space advances.";
            }
            else
            {
                StatusMessage = "Neume mode (F9): 0-5 inserts signs via PhysicalKey.";
            }
        }

        Log(source, $"{previous} -> {targetMode}", $"Switched mode to {targetMode}");
        StateChanged?.Invoke();
    }

    public void SetPreeditText(string? preeditText, int? cursorOffset = null)
    {
        PreeditText = preeditText ?? string.Empty;
        PreeditCursorOffset = cursorOffset;
        Log("IME", $"preedit=\"{PreeditText}\" cursor={cursorOffset?.ToString() ?? "null"}",
            IsComposing ? "IME preedit active" : "IME preedit cleared",
            GraphemeHelper.FormatCodepoints(PreeditText));
        StateChanged?.Invoke();
    }

    public bool HandleKeyDown(Key key, PhysicalKey physicalKey, KeyModifiers modifiers, string? keySymbol = null)
    {
        // 1. Check explicit remappable mode shortcuts first.
        if (Shortcuts.TryMatchMode(key, modifiers, out EditorMode matchedMode))
        {
            SwitchMode(matchedMode, $"KeyDown({key})");
            return true;
        }

        // 2. Windows AltGr is reported as Control | Alt. Never treat it as a command chord.
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == (KeyModifiers.Control | KeyModifiers.Alt))
        {
            Log("KeyDown", $"Key={key} Phys={physicalKey} Mod={modifiers} (AltGr)",
                "Deferred AltGr chord to TextInput");
            return false;
        }

        // 3. EC11: While IME/dead-key composition is active, Space/Backspace/Enter belong to IME.
        if (IsComposing && key is Key.Space or Key.Back or Key.Delete or Key.Enter or Key.Return)
        {
            Log("KeyDown", $"Key={key} (Preedit=\"{PreeditText}\")",
                "Ignored during active IME preedit (EC11)");
            return false;
        }

        // 4. Navigation across nodes.
        if (key == Key.Left && modifiers == KeyModifiers.None)
        {
            MoveSelection(-1);
            return true;
        }

        if (key == Key.Right && modifiers == KeyModifiers.None)
        {
            MoveSelection(1);
            return true;
        }

        if (key == Key.Home && modifiers == KeyModifiers.None)
        {
            ActiveNodeIndex = _paragraphs[ActiveParagraphIndex].Nodes.Length > 0 ? 0 : -1;
            ReachedEndOfSection = false;
            Log("KeyDown", "Home", "Moved caret to start of paragraph");
            StateChanged?.Invoke();
            return true;
        }

        if (key == Key.End && modifiers == KeyModifiers.None)
        {
            ActiveNodeIndex = _paragraphs[ActiveParagraphIndex].Nodes.Length - 1;
            ReachedEndOfSection = false;
            Log("KeyDown", "End", "Moved caret to end of paragraph");
            StateChanged?.Invoke();
            return true;
        }

        // 5. Mode-specific KeyDown dispatch.
        return Mode switch
        {
            EditorMode.Neume => HandleNeumeKeyDown(key, physicalKey, modifiers, keySymbol),
            EditorMode.Ison => HandleIsonKeyDown(key, physicalKey, modifiers, keySymbol),
            EditorMode.FreeText => HandleFreeTextKeyDown(key, modifiers),
            EditorMode.Lyrics => HandleLyricsKeyDown(key, modifiers),
            _ => false
        };
    }

    public bool HandleTextInput(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        // Ignore ASCII control characters (Enter/Backspace/Tab/Escape) that some platforms emit.
        if (text.Length == 1 && char.IsControl(text[0]))
        {
            return false;
        }

        // Composition committed when TextInput arrives.
        if (IsComposing)
        {
            PreeditText = string.Empty;
            PreeditCursorOffset = null;
        }

        string codepoints = GraphemeHelper.FormatCodepoints(text);

        if (Mode == EditorMode.FreeText)
        {
            InsertFreeText(text, codepoints);
            return true;
        }

        if (Mode == EditorMode.Lyrics)
        {
            if (text == " ")
            {
                // Space in Lyrics mode is handled on KeyDown (commit & advance / EC10).
                return true;
            }

            AppendLyricsText(text, codepoints);
            return true;
        }

        Log("TextInput", $"\"{text}\"", $"Ignored raw TextInput in {Mode} mode", codepoints);
        StateChanged?.Invoke();
        return false;
    }

    public ProbeNeumeNode? GetActiveNeumeNode()
    {
        var nodes = _paragraphs[ActiveParagraphIndex].Nodes;
        if (ActiveNodeIndex >= 0 && ActiveNodeIndex < nodes.Length && nodes[ActiveNodeIndex] is ProbeNeumeNode neume)
        {
            return neume;
        }
        return null;
    }

    public string GetSurroundingTextForIme()
    {
        var nodes = _paragraphs[ActiveParagraphIndex].Nodes;
        if (Mode == EditorMode.Lyrics && GetActiveNeumeNode() is { } neume)
        {
            return neume.Lyrics ?? string.Empty;
        }

        if (Mode == EditorMode.FreeText && ActiveNodeIndex >= 0 && ActiveNodeIndex < nodes.Length &&
            nodes[ActiveNodeIndex] is ProbeTextNode textNode)
        {
            return textNode.Text;
        }

        return string.Empty;
    }

    private bool HandleNeumeKeyDown(Key key, PhysicalKey physicalKey, KeyModifiers modifiers, string? keySymbol)
    {
        if (key == Key.Back && modifiers == KeyModifiers.None)
        {
            return DeletePrecedingNeumeCluster();
        }

        PhysicalKey effective = ResolvePhysicalKey(key, physicalKey);
        if (modifiers == KeyModifiers.None && NeumeKeyMap.TryGetValue(effective, out var sign))
        {
            if (sign.IsComponent)
            {
                return AddComponentToActiveNeume(sign.Label, effective, keySymbol);
            }

            InsertNeumeCluster(sign.SignId, sign.Label, effective, keySymbol);
            return true;
        }

        return false;
    }

    private bool HandleIsonKeyDown(Key key, PhysicalKey physicalKey, KeyModifiers modifiers, string? keySymbol)
    {
        if ((key == Key.Space || key == Key.Right) && modifiers == KeyModifiers.None)
        {
            bool moved = MoveToNextNeume();
            Log("KeyDown", $"Key={key}", moved ? "Advanced to next neume in Ison mode" : "At last neume (Ison)");
            StateChanged?.Invoke();
            return true;
        }

        if (key is Key.Back or Key.Delete && modifiers == KeyModifiers.None)
        {
            return SetIsonOnActiveNeume(null, "Cleared local Ison");
        }

        PhysicalKey effective = ResolvePhysicalKey(key, physicalKey);
        if (modifiers == KeyModifiers.None && IsonKeyMap.TryGetValue(effective, out string? isonValue))
        {
            return SetIsonOnActiveNeume(isonValue, $"Set Ison={isonValue} (Phys={effective}, Sym={keySymbol ?? "-"})");
        }

        return false;
    }

    private bool HandleFreeTextKeyDown(Key key, KeyModifiers modifiers)
    {
        if (key is Key.Enter or Key.Return)
        {
            if ((modifiers & KeyModifiers.Shift) == KeyModifiers.Shift)
            {
                InsertFreeText("\n", "U+000A");
                return true;
            }

            if (modifiers == KeyModifiers.None)
            {
                SplitOrCreateNewParagraph();
                return true;
            }
        }

        if (key == Key.Back && modifiers == KeyModifiers.None)
        {
            return BackspaceInFreeText();
        }

        return false;
    }

    private bool HandleLyricsKeyDown(Key key, KeyModifiers modifiers)
    {
        if (key == Key.Space && modifiers == KeyModifiers.None)
        {
            return HandleLyricsSpace();
        }

        if (key == Key.Back && modifiers == KeyModifiers.None)
        {
            return BackspaceInLyrics();
        }

        return false;
    }

    private void InsertNeumeCluster(string signId, string label, PhysicalKey physicalKey, string? keySymbol)
    {
        var para = _paragraphs[ActiveParagraphIndex];
        int insertAt = Math.Clamp(ActiveNodeIndex + 1, 0, para.Nodes.Length);
        var node = new ProbeNeumeNode(Guid.NewGuid(), signId, label, [], null, null);
        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.Insert(insertAt, node) };
        ActiveNodeIndex = insertAt;
        DocumentRevision++;
        UndoCount++;
        ReachedEndOfSection = false;
        StatusMessage = $"Inserted {label} ({signId}).";
        Log("KeyDown", $"Phys={physicalKey} Sym={keySymbol ?? "-"}", $"Inserted NeumeCluster {label}");
        StateChanged?.Invoke();
    }

    private bool AddComponentToActiveNeume(string componentLabel, PhysicalKey physicalKey, string? keySymbol)
    {
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode neume)
        {
            StatusMessage = "Select a NeumeCluster first to add a component.";
            return false;
        }

        if (neume.Components.Contains(componentLabel))
        {
            return true;
        }

        var updated = neume with { Components = neume.Components.Add(componentLabel) };
        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
        DocumentRevision++;
        UndoCount++;
        Log("KeyDown", $"Phys={physicalKey} Sym={keySymbol ?? "-"}", $"Added component {componentLabel} to {neume.DisplayLabel}");
        StateChanged?.Invoke();
        return true;
    }

    private bool DeletePrecedingNeumeCluster()
    {
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode neume)
        {
            return false;
        }

        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.RemoveAt(ActiveNodeIndex) };
        ActiveNodeIndex--;
        DocumentRevision++;
        UndoCount++;
        StatusMessage = $"Deleted entire NeumeCluster {neume.DisplayLabel} (EC01).";
        Log("KeyDown", "Backspace", $"Deleted entire NeumeCluster {neume.DisplayLabel} (EC01)");
        StateChanged?.Invoke();
        return true;
    }

    private bool SetIsonOnActiveNeume(string? isonValue, string action)
    {
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode neume)
        {
            EnsureActiveNeumeSelected();
            para = _paragraphs[ActiveParagraphIndex];
            if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode resolved)
            {
                StatusMessage = "No NeumeCluster available for Ison.";
                return false;
            }
            neume = resolved;
        }

        var updated = neume with { Ison = isonValue };
        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
        DocumentRevision++;
        UndoCount++;
        StatusMessage = isonValue is null ? "Cleared Ison." : $"Set Ison: {isonValue}";
        Log("KeyDown", $"Ison={isonValue ?? "null"}", action);
        StateChanged?.Invoke();
        return true;
    }

    private void InsertFreeText(string text, string codepoints)
    {
        PendingFreeTextEntry = false;
        var para = _paragraphs[ActiveParagraphIndex];

        if (ActiveNodeIndex >= 0 && ActiveNodeIndex < para.Nodes.Length && para.Nodes[ActiveNodeIndex] is ProbeTextNode existingText)
        {
            var updated = existingText with { Text = existingText.Text + text };
            _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
        }
        else
        {
            int insertAt = Math.Clamp(ActiveNodeIndex + 1, 0, para.Nodes.Length);
            var node = new ProbeTextNode(Guid.NewGuid(), text);
            _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.Insert(insertAt, node) };
            ActiveNodeIndex = insertAt;
        }

        DocumentRevision++;
        UndoCount++;
        StatusMessage = $"Free Text: \"{text}\"";
        Log("TextInput", $"\"{text}\"", "Inserted Free Text", codepoints);
        StateChanged?.Invoke();
    }

    private bool BackspaceInFreeText()
    {
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex >= 0 && ActiveNodeIndex < para.Nodes.Length)
        {
            if (para.Nodes[ActiveNodeIndex] is ProbeTextNode textNode)
            {
                string remaining = GraphemeHelper.RemoveLastGrapheme(textNode.Text);
                if (remaining.Length == 0)
                {
                    _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.RemoveAt(ActiveNodeIndex) };
                    ActiveNodeIndex--;
                }
                else
                {
                    var updated = textNode with { Text = remaining };
                    _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
                }

                DocumentRevision++;
                UndoCount++;
                StatusMessage = "Deleted 1 grapheme cluster (EC02).";
                Log("KeyDown", "Backspace", "Removed 1 grapheme cluster from TextRun (EC02)");
                StateChanged?.Invoke();
                return true;
            }

            if (para.Nodes[ActiveNodeIndex] is ProbeNeumeNode)
            {
                // EC01: Backspace immediately after NeumeCluster in FreeText deletes entire cluster.
                return DeletePrecedingNeumeCluster();
            }
        }

        // Merge with previous paragraph if at start of a non-first paragraph.
        if (ActiveNodeIndex < 0 && ActiveParagraphIndex > 0)
        {
            var prev = _paragraphs[ActiveParagraphIndex - 1];
            int prevLast = prev.Nodes.Length - 1;
            var merged = prev with { Nodes = prev.Nodes.AddRange(para.Nodes) };
            _paragraphs[ActiveParagraphIndex - 1] = merged;
            _paragraphs.RemoveAt(ActiveParagraphIndex);
            ActiveParagraphIndex--;
            ActiveNodeIndex = prevLast;
            DocumentRevision++;
            UndoCount++;
            Log("KeyDown", "Backspace", "Merged paragraph with previous (EC03)");
            StateChanged?.Invoke();
            return true;
        }

        return false;
    }

    private void SplitOrCreateNewParagraph()
    {
        PendingFreeTextEntry = false;
        var para = _paragraphs[ActiveParagraphIndex];
        int splitAfter = ActiveNodeIndex + 1;

        var leftNodes = splitAfter > 0 ? para.Nodes.Take(splitAfter).ToImmutableArray() : ImmutableArray<IProbeNode>.Empty;
        var rightNodes = splitAfter < para.Nodes.Length ? para.Nodes.Skip(splitAfter).ToImmutableArray() : ImmutableArray<IProbeNode>.Empty;

        _paragraphs[ActiveParagraphIndex] = para with { Nodes = leftNodes };
        _paragraphs.Insert(ActiveParagraphIndex + 1, new ProbeParagraph(Guid.NewGuid(), rightNodes));
        ActiveParagraphIndex++;
        ActiveNodeIndex = -1;
        DocumentRevision++;
        UndoCount++;
        StatusMessage = $"New paragraph #{ActiveParagraphIndex + 1} (Enter).";
        Log("KeyDown", "Enter", $"Created new paragraph #{ActiveParagraphIndex + 1}");
        StateChanged?.Invoke();
    }

    private void AppendLyricsText(string text, string codepoints)
    {
        EnsureActiveNeumeSelected();
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode neume)
        {
            StatusMessage = "Add a NeumeCluster before typing Lyrics.";
            return;
        }

        string nextLyrics = (neume.Lyrics ?? string.Empty) + text;
        var updated = neume with { Lyrics = nextLyrics };
        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
        _lyricsDirtyForCurrentCluster = true;
        ReachedEndOfSection = false;
        DocumentRevision++;
        UndoCount++;
        StatusMessage = $"Syllable: \"{nextLyrics}\"";
        Log("TextInput", $"\"{text}\"", $"Appended to syllable -> \"{nextLyrics}\"", codepoints);
        StateChanged?.Invoke();
    }

    private bool HandleLyricsSpace()
    {
        EnsureActiveNeumeSelected();
        var neume = GetActiveNeumeNode();
        if (neume is null)
        {
            return false;
        }

        bool isEmptyField = string.IsNullOrEmpty(neume.Lyrics);
        bool moved = MoveToNextNeume();

        if (!moved)
        {
            // EC12: Last cluster in section — commit if modified, stay on last cluster, show indicator.
            ReachedEndOfSection = true;
            _lyricsDirtyForCurrentCluster = false;
            StatusMessage = "End of section reached (EC12).";
            Log("KeyDown", "Space", "Committed/stayed on last NeumeCluster (EC12)");
            StateChanged?.Invoke();
            return true;
        }

        if (isEmptyField && !_lyricsDirtyForCurrentCluster)
        {
            // EC10: Space on empty field does NOT write " " and does NOT create Undo entry.
            StatusMessage = "Skipped empty syllable without Undo entry (EC10).";
            Log("KeyDown", "Space", "Empty field advance without writing space or Undo (EC10)");
        }
        else
        {
            _lyricsDirtyForCurrentCluster = false;
            StatusMessage = "Confirmed syllable and advanced (R05).";
            Log("KeyDown", "Space", "Confirmed syllable and advanced to next NeumeCluster");
        }

        StateChanged?.Invoke();
        return true;
    }

    private bool BackspaceInLyrics()
    {
        var para = _paragraphs[ActiveParagraphIndex];
        if (ActiveNodeIndex < 0 || ActiveNodeIndex >= para.Nodes.Length || para.Nodes[ActiveNodeIndex] is not ProbeNeumeNode neume)
        {
            return false;
        }

        if (string.IsNullOrEmpty(neume.Lyrics))
        {
            return true;
        }

        string remaining = GraphemeHelper.RemoveLastGrapheme(neume.Lyrics);
        var updated = neume with { Lyrics = remaining.Length == 0 ? null : remaining };
        _paragraphs[ActiveParagraphIndex] = para with { Nodes = para.Nodes.SetItem(ActiveNodeIndex, updated) };
        _lyricsDirtyForCurrentCluster = true;
        DocumentRevision++;
        UndoCount++;
        StatusMessage = $"Lyrics Backspace -> \"{updated.Lyrics ?? ""}\" (EC02).";
        Log("KeyDown", "Backspace", "Removed 1 grapheme cluster from Lyrics (EC02)");
        StateChanged?.Invoke();
        return true;
    }

    private void MoveSelection(int delta)
    {
        var nodes = _paragraphs[ActiveParagraphIndex].Nodes;
        if (delta < 0)
        {
            if (ActiveNodeIndex > -1)
            {
                ActiveNodeIndex--;
            }
            else if (ActiveParagraphIndex > 0)
            {
                ActiveParagraphIndex--;
                ActiveNodeIndex = _paragraphs[ActiveParagraphIndex].Nodes.Length - 1;
            }
        }
        else if (delta > 0)
        {
            if (ActiveNodeIndex < nodes.Length - 1)
            {
                ActiveNodeIndex++;
            }
            else if (ActiveParagraphIndex < _paragraphs.Count - 1)
            {
                ActiveParagraphIndex++;
                ActiveNodeIndex = -1;
            }
        }

        ReachedEndOfSection = false;
        StateChanged?.Invoke();
    }

    private void EnsureActiveNeumeSelected()
    {
        if (GetActiveNeumeNode() is not null)
        {
            return;
        }

        for (int p = 0; p < _paragraphs.Count; p++)
        {
            var nodes = _paragraphs[p].Nodes;
            for (int n = 0; n < nodes.Length; n++)
            {
                if (nodes[n] is ProbeNeumeNode)
                {
                    ActiveParagraphIndex = p;
                    ActiveNodeIndex = n;
                    return;
                }
            }
        }
    }

    private bool MoveToNextNeume()
    {
        for (int p = ActiveParagraphIndex; p < _paragraphs.Count; p++)
        {
            var nodes = _paragraphs[p].Nodes;
            int start = p == ActiveParagraphIndex ? ActiveNodeIndex + 1 : 0;
            for (int n = start; n < nodes.Length; n++)
            {
                if (nodes[n] is ProbeNeumeNode)
                {
                    ActiveParagraphIndex = p;
                    ActiveNodeIndex = n;
                    ReachedEndOfSection = false;
                    return true;
                }
            }
        }

        return false;
    }

    private static PhysicalKey ResolvePhysicalKey(Key key, PhysicalKey physicalKey)
    {
        if (physicalKey != PhysicalKey.None)
        {
            return physicalKey;
        }

        return key switch
        {
            Key.D0 or Key.NumPad0 => PhysicalKey.Digit0,
            Key.D1 or Key.NumPad1 => PhysicalKey.Digit1,
            Key.D2 or Key.NumPad2 => PhysicalKey.Digit2,
            Key.D3 or Key.NumPad3 => PhysicalKey.Digit3,
            Key.D4 or Key.NumPad4 => PhysicalKey.Digit4,
            Key.D5 or Key.NumPad5 => PhysicalKey.Digit5,
            Key.D6 or Key.NumPad6 => PhysicalKey.Digit6,
            Key.D7 or Key.NumPad7 => PhysicalKey.Digit7,
            _ => PhysicalKey.None
        };
    }

    private void Log(string source, string detail, string action, string codepoints = "")
    {
        _eventLog.Add(new ProbeEventLogEntry(
            ++_sequence,
            source,
            Mode,
            detail,
            action,
            codepoints));
        if (_eventLog.Count > 200)
        {
            _eventLog.RemoveAt(0);
        }
    }
}
