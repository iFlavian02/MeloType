using System.Text.Encodings.Web;
using System.Text.Json;
using Avalonia.Input;
using ByzWrite.Spikes.InputProbe.Models;

namespace ByzWrite.Spikes.InputProbe.Services;

public sealed record ScenarioResult(
    string Id,
    string Description,
    bool Passed,
    string Details);

public sealed record InputProbeReport(
    DateTimeOffset GeneratedAtUtc,
    string OsDescription,
    bool AllPassed,
    int PassedCount,
    int TotalCount,
    Dictionary<string, string[]> DefaultShortcuts,
    IReadOnlyList<ScenarioResult> Scenarios);

public static class HeadlessProbeRunner
{
    public static InputProbeReport RunAll(string outputDirectory)
    {
        List<ScenarioResult> results =
        [
            RunModeSwitchFKeysAndToolbar(),
            RunRemappableShortcuts(),
            RunEc13F11ThenF9Noop(),
            RunMixedLineRoElAndEnter(),
            RunDeadKeyAndImePreeditEc11(),
            RunGraphemeBackspaceEc02(),
            RunLyricsSpaceAdvanceEmptyAndEndEc10Ec12(),
            RunWindowsAltGrSafety(),
            RunNeumePhysicalKeyLayoutIndependence(),
            RunIsonModeSingleVoice()
        ];

        int passed = results.Count(r => r.Passed);
        var defaultShortcuts = ShortcutMap.CreateDefault().ToSummary();

        var report = new InputProbeReport(
            DateTimeOffset.UtcNow,
            System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            passed == results.Count,
            passed,
            results.Count,
            defaultShortcuts,
            results);

        Directory.CreateDirectory(outputDirectory);
        string reportPath = Path.Combine(outputDirectory, "input-probe-report.json");
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        File.WriteAllText(reportPath, JsonSerializer.Serialize(report, options));

        return report;
    }

    private static ScenarioResult RunModeSwitchFKeysAndToolbar()
    {
        var c = new InputProbeController();
        c.HandleKeyDown(Key.F10, PhysicalKey.F10, KeyModifiers.None);
        bool m10 = c.Mode == EditorMode.Ison;
        c.HandleKeyDown(Key.F11, PhysicalKey.F11, KeyModifiers.None);
        bool m11 = c.Mode == EditorMode.FreeText;
        c.HandleKeyDown(Key.F12, PhysicalKey.F12, KeyModifiers.None);
        bool m12 = c.Mode == EditorMode.Lyrics;
        c.HandleKeyDown(Key.F9, PhysicalKey.F9, KeyModifiers.None);
        bool m9 = c.Mode == EditorMode.Neume;

        c.SwitchMode(EditorMode.FreeText, "Toolbar");
        bool tb11 = c.Mode == EditorMode.FreeText;
        c.SwitchMode(EditorMode.Neume, "Toolbar");
        bool tb9 = c.Mode == EditorMode.Neume;

        bool ok = m10 && m11 && m12 && m9 && tb11 && tb9;
        return new ScenarioResult(
            "mode_switch_fkeys_and_toolbar",
            "F9-F12 and Toolbar buttons switch all 4 modes identically",
            ok,
            $"F10={m10}, F11={m11}, F12={m12}, F9={m9}, ToolbarFreeText={tb11}, ToolbarNeume={tb9}");
    }

    private static ScenarioResult RunRemappableShortcuts()
    {
        var c = new InputProbeController();
        c.Shortcuts.Rebind(EditorMode.FreeText, new KeyChord(Key.T, KeyModifiers.Control | KeyModifiers.Shift));

        bool oldF11Matched = c.HandleKeyDown(Key.F11, PhysicalKey.F11, KeyModifiers.None);
        bool stillNeume = c.Mode == EditorMode.Neume;
        bool newChordMatched = c.HandleKeyDown(Key.T, PhysicalKey.T, KeyModifiers.Control | KeyModifiers.Shift);
        bool nowFreeText = c.Mode == EditorMode.FreeText;

        bool ok = !oldF11Matched && stillNeume && newChordMatched && nowFreeText;
        return new ScenarioResult(
            "remappable_shortcuts",
            "Mode shortcuts are remappable at runtime",
            ok,
            $"OldF11Ignored={!oldF11Matched && stillNeume}, CtrlShiftTMatched={newChordMatched && nowFreeText}");
    }

    private static ScenarioResult RunEc13F11ThenF9Noop()
    {
        var c = new InputProbeController();
        c.HandleKeyDown(Key.D1, PhysicalKey.Digit1, KeyModifiers.None);
        int revBefore = c.DocumentRevision;
        int undoBefore = c.UndoCount;
        int nodesBefore = c.Paragraphs[0].Nodes.Length;

        c.HandleKeyDown(Key.F11, PhysicalKey.F11, KeyModifiers.None);
        c.HandleKeyDown(Key.F9, PhysicalKey.F9, KeyModifiers.None);

        bool ok = c.Mode == EditorMode.Neume &&
                  c.DocumentRevision == revBefore &&
                  c.UndoCount == undoBefore &&
                  c.Paragraphs[0].Nodes.Length == nodesBefore &&
                  !c.PendingFreeTextEntry;

        return new ScenarioResult(
            "ec13_f11_then_f9_noop",
            "EC13: F11 then F9 without typing creates no empty TextRun or Undo entry",
            ok,
            $"Rev {revBefore}->{c.DocumentRevision}, Undo {undoBefore}->{c.UndoCount}, Nodes {nodesBefore}->{c.Paragraphs[0].Nodes.Length}");
    }

    private static ScenarioResult RunMixedLineRoElAndEnter()
    {
        var c = new InputProbeController();
        c.HandleKeyDown(Key.D1, PhysicalKey.Digit1, KeyModifiers.None);
        c.HandleKeyDown(Key.D2, PhysicalKey.Digit2, KeyModifiers.None);
        c.HandleKeyDown(Key.F11, PhysicalKey.F11, KeyModifiers.None);
        const string sample = "(Glas 1 — ăâîșț ĂÂÎȘȚ, Κύριε ἐλέησον ψυχῶν ἡμῶν)";
        c.HandleTextInput(sample);
        c.HandleKeyDown(Key.F9, PhysicalKey.F9, KeyModifiers.None);
        c.HandleKeyDown(Key.D0, PhysicalKey.Digit0, KeyModifiers.None);

        bool sameParagraph = c.Paragraphs.Count == 1 &&
                             c.Paragraphs[0].Nodes.Length == 4 &&
                             c.Paragraphs[0].Nodes[0] is ProbeNeumeNode &&
                             c.Paragraphs[0].Nodes[1] is ProbeNeumeNode &&
                             c.Paragraphs[0].Nodes[2] is ProbeTextNode tn && tn.Text == sample &&
                             c.Paragraphs[0].Nodes[3] is ProbeNeumeNode;

        c.HandleKeyDown(Key.F11, PhysicalKey.F11, KeyModifiers.None);
        c.HandleKeyDown(Key.Enter, PhysicalKey.Enter, KeyModifiers.None);
        bool enterCreatedParagraph = c.Paragraphs.Count == 2;

        bool ok = sameParagraph && enterCreatedParagraph;
        return new ScenarioResult(
            "mixed_line_ro_el_and_enter",
            "R03: Neume -> F11 Romanian/Greek Polytonic -> F9 Neume on same line, then Enter starts new paragraph",
            ok,
            $"SameParagraphMixed={sameParagraph}, ParagraphCountAfterEnter={c.Paragraphs.Count}");
    }

    private static ScenarioResult RunDeadKeyAndImePreeditEc11()
    {
        var c = new InputProbeController();
        c.SeedSampleChant();
        c.SwitchMode(EditorMode.Lyrics, "Test");

        c.SetPreeditText("΄", 1);
        bool spaceConsumedByEditor = c.HandleKeyDown(Key.Space, PhysicalKey.Space, KeyModifiers.None);
        bool stayedOnFirstCluster = c.ActiveNodeIndex == 0 && c.GetActiveNeumeNode()?.Lyrics is null;

        c.HandleTextInput("ά");
        bool committedCleanly = !c.IsComposing && c.GetActiveNeumeNode()?.Lyrics == "ά";

        bool ok = !spaceConsumedByEditor && stayedOnFirstCluster && committedCleanly;
        return new ScenarioResult(
            "dead_key_and_ime_preedit_ec11",
            "EC11: Space during active IME/dead-key preedit does not advance; TextInput commits composed char",
            ok,
            $"SpaceIgnored={!spaceConsumedByEditor}, StayedCluster0={stayedOnFirstCluster}, Committed=\"{c.GetActiveNeumeNode()?.Lyrics}\"");
    }

    private static ScenarioResult RunGraphemeBackspaceEc02()
    {
        var c = new InputProbeController();
        c.SwitchMode(EditorMode.FreeText, "Test");

        // Decomposed Greek polytonic: α + U+0313 + U+0301 (3 UTF-16 chars, 1 grapheme) + β + s + U+0326 (2 UTF-16 chars, 1 grapheme)
        const string input = "α\u0313\u0301βs\u0326";
        c.HandleTextInput(input);

        c.HandleKeyDown(Key.Back, PhysicalKey.Backspace, KeyModifiers.None);
        string after1 = (c.Paragraphs[0].Nodes[0] as ProbeTextNode)?.Text ?? "";
        bool step1 = after1 == "α\u0313\u0301β";

        c.HandleKeyDown(Key.Back, PhysicalKey.Backspace, KeyModifiers.None);
        string after2 = (c.Paragraphs[0].Nodes[0] as ProbeTextNode)?.Text ?? "";
        bool step2 = after2 == "α\u0313\u0301";

        c.HandleKeyDown(Key.Back, PhysicalKey.Backspace, KeyModifiers.None);
        bool step3 = c.Paragraphs[0].Nodes.Length == 0;

        bool ok = step1 && step2 && step3;
        return new ScenarioResult(
            "grapheme_backspace_ec02",
            "EC02: Backspace deletes full grapheme clusters (combining Greek polytonic & Romanian diacritics)",
            ok,
            $"Step1={step1}, Step2={step2}, Step3Empty={step3}");
    }

    private static ScenarioResult RunLyricsSpaceAdvanceEmptyAndEndEc10Ec12()
    {
        var c = new InputProbeController();
        c.SeedSampleChant();
        c.SwitchMode(EditorMode.Lyrics, "Test");

        c.HandleTextInput("Doam");
        c.HandleKeyDown(Key.Space, PhysicalKey.Space, KeyModifiers.None);
        bool atCluster1 = c.ActiveNodeIndex == 1;
        int undoBeforeEmptySpace = c.UndoCount;

        // EC10: Space on empty cluster #1 must NOT write " " and must NOT increment UndoCount.
        c.HandleKeyDown(Key.Space, PhysicalKey.Space, KeyModifiers.None);
        bool atCluster2 = c.ActiveNodeIndex == 2;
        bool cluster1RemainedNull = (c.Paragraphs[0].Nodes[1] as ProbeNeumeNode)?.Lyrics is null;
        bool undoUnchanged = c.UndoCount == undoBeforeEmptySpace;

        // EC12: Space on last cluster #2 commits and stays on #2 with ReachedEndOfSection=true.
        c.HandleTextInput("ne");
        c.HandleKeyDown(Key.Space, PhysicalKey.Space, KeyModifiers.None);
        bool stayedAtLast = c.ActiveNodeIndex == 2 &&
                            c.Paragraphs[0].Nodes.Length == 3 &&
                            (c.Paragraphs[0].Nodes[2] as ProbeNeumeNode)?.Lyrics == "ne" &&
                            c.ReachedEndOfSection;

        bool ok = atCluster1 && atCluster2 && cluster1RemainedNull && undoUnchanged && stayedAtLast;
        return new ScenarioResult(
            "lyrics_space_advance_empty_and_end_ec10_ec12",
            "R05, EC10, EC12: Lyrics Space commits & advances, skips empty without Undo, stops at section end",
            ok,
            $"At1={atCluster1}, At2={atCluster2}, EmptyNull={cluster1RemainedNull}, UndoUnchanged={undoUnchanged}, EndOfSection={stayedAtLast}");
    }

    private static ScenarioResult RunWindowsAltGrSafety()
    {
        var c = new InputProbeController();
        c.SwitchMode(EditorMode.FreeText, "Test");

        bool altGrKeyDownHandled = c.HandleKeyDown(Key.A, PhysicalKey.A, KeyModifiers.Control | KeyModifiers.Alt);
        bool textInserted = c.HandleTextInput("ă");
        string text = (c.Paragraphs[0].Nodes[0] as ProbeTextNode)?.Text ?? "";

        bool ok = !altGrKeyDownHandled && textInserted && text == "ă";
        return new ScenarioResult(
            "windows_altgr_safety",
            "Windows AltGr (Ctrl+Alt) is deferred to TextInput and inserts diacritic cleanly",
            ok,
            $"AltGrDeferred={!altGrKeyDownHandled}, Text=\"{text}\"");
    }

    private static ScenarioResult RunNeumePhysicalKeyLayoutIndependence()
    {
        var c = new InputProbeController();
        // Simulate Greek keyboard layout where Key might be None/non-Latin while PhysicalKey is Digit2
        bool handled = c.HandleKeyDown(Key.None, PhysicalKey.Digit2, KeyModifiers.None, "ς");
        bool insertedPetaste = c.Paragraphs[0].Nodes.Length == 1 &&
                               c.Paragraphs[0].Nodes[0] is ProbeNeumeNode n &&
                               n.SignId == "neume.petaste";

        bool ok = handled && insertedPetaste;
        return new ScenarioResult(
            "neume_physical_key_layout_independence",
            "Neume Mode resolves PhysicalKey regardless of active OS keyboard layout",
            ok,
            $"Handled={handled}, SignId={(c.Paragraphs[0].Nodes.FirstOrDefault() as ProbeNeumeNode)?.SignId}");
    }

    private static ScenarioResult RunIsonModeSingleVoice()
    {
        var c = new InputProbeController();
        c.SeedSampleChant();
        c.SwitchMode(EditorMode.Ison, "Test");

        c.HandleKeyDown(Key.D2, PhysicalKey.Digit2, KeyModifiers.None); // Pa on cluster 0
        c.HandleKeyDown(Key.Space, PhysicalKey.Space, KeyModifiers.None); // advance to cluster 1
        c.HandleKeyDown(Key.D0, PhysicalKey.Digit0, KeyModifiers.None); // Stop on cluster 1

        string? ison0 = (c.Paragraphs[0].Nodes[0] as ProbeNeumeNode)?.Ison;
        string? ison1 = (c.Paragraphs[0].Nodes[1] as ProbeNeumeNode)?.Ison;
        bool noExtraNeumes = c.Paragraphs[0].Nodes.Length == 3;

        bool ok = ison0 == "Pa" && ison1 == "Stop" && noExtraNeumes;
        return new ScenarioResult(
            "ison_mode_single_voice",
            "R08: Ison Mode sets single-voice Pa/Stop and navigates without inserting neumes",
            ok,
            $"Cluster0={ison0}, Cluster1={ison1}, NodeCount={c.Paragraphs[0].Nodes.Length}");
    }
}
