using ByzWrite.Application.Editing;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class UndoRedoHistoryTests
{
    private static BookDocument DocWithText(string text)
    {
        var doc = BookDocument.CreateEmpty();
        var para = (FlowParagraph)doc.Blocks[0];
        var run = new TextRun(new InlineId("inl_1"), text, DocumentStyles.BuiltinTextStyleId);
        return doc with { Blocks = [para with { Inlines = [run] }] };
    }

    [Fact]
    public void Repeated_undo_and_redo_restores_exact_document_and_selection_and_new_edit_clears_redo()
    {
        var history = new UndoRedoHistory();
        var d0 = DocWithText("a");
        var d1 = DocWithText("ab");
        var d2 = DocWithText("abc");
        var s0 = DocumentSelection.Collapsed(CaretPosition.InText(d0.Blocks[0].Id, new InlineId("inl_1"), 1));
        var s1 = DocumentSelection.Collapsed(CaretPosition.InText(d0.Blocks[0].Id, new InlineId("inl_1"), 2));
        var s2 = DocumentSelection.Collapsed(CaretPosition.InText(d0.Blocks[0].Id, new InlineId("inl_1"), 3));

        history.Record(new UndoData("Edit 1", d0, s0, s1), d1);
        history.Record(new UndoData("Edit 2", d1, s1, s2), d2);

        Assert.Equal(2, history.UndoCount);
        Assert.Equal(0, history.RedoCount);

        var u1 = history.Undo();
        Assert.NotNull(u1);
        Assert.Equal(d1, u1.Document);
        Assert.Equal(s1, u1.Selection);

        var u2 = history.Undo();
        Assert.NotNull(u2);
        Assert.Equal(d0, u2.Document);
        Assert.Equal(s0, u2.Selection);

        Assert.Null(history.Undo());

        var r1 = history.Redo();
        Assert.NotNull(r1);
        Assert.Equal(d1, r1.Document);
        Assert.Equal(s1, r1.Selection);

        // New edit after Undo invalidates remaining Redo branch
        var dNew = DocWithText("abX");
        history.Record(new UndoData("Edit X", d1, s1, s2), dNew);
        Assert.False(history.CanRedo);
        Assert.Equal(2, history.UndoCount);
    }

    [Fact]
    public void Typing_coalescing_merges_within_window_and_splits_on_break_window_or_max_chars()
    {
        var now = DateTimeOffset.UtcNow;
        var history = new UndoRedoHistory(
            new UndoHistoryOptions
            {
                TypingCoalesceWindow = TimeSpan.FromMilliseconds(500),
                MaxCoalescedCharacters = 3,
            },
            () => now);

        var d0 = DocWithText("x");
        var d1 = DocWithText("xa");
        var d2 = DocWithText("xab");
        var d3 = DocWithText("xabc");
        var d4 = DocWithText("xabcd");
        var sel = DocumentSelection.Collapsed(CaretPosition.AtBlockStart(d0.Blocks[0].Id));

        history.Record(new UndoData("Type", d0, sel, sel, isTypingCoalesceable: true), d1, "run1", 1);
        now = now.AddMilliseconds(100);
        history.Record(new UndoData("Type", d1, sel, sel, isTypingCoalesceable: true), d2, "run1", 1);
        now = now.AddMilliseconds(100);
        history.Record(new UndoData("Type", d2, sel, sel, isTypingCoalesceable: true), d3, "run1", 1);

        // All 3 characters coalesced into 1 Undo entry
        Assert.Equal(1, history.UndoCount);

        // 4th character exceeds MaxCoalescedCharacters=3 -> new entry
        now = now.AddMilliseconds(100);
        history.Record(new UndoData("Type", d3, sel, sel, isTypingCoalesceable: true), d4, "run1", 1);
        Assert.Equal(2, history.UndoCount);

        // BreakCoalescing forces split even within window
        history.BreakCoalescing();
        history.Record(new UndoData("Type", d4, sel, sel, isTypingCoalesceable: true), DocWithText("xabcde"), "run1", 1);
        Assert.Equal(3, history.UndoCount);
    }

    [Fact]
    public void Configurable_entry_and_memory_limits_evict_oldest_entries()
    {
        var d0 = DocWithText("a");
        var d1 = DocWithText("ab");
        var d2 = DocWithText("abc");
        var d3 = DocWithText("abcd");
        var sel = DocumentSelection.Collapsed(CaretPosition.AtBlockStart(d0.Blocks[0].Id));

        var countLimited = new UndoRedoHistory(new UndoHistoryOptions { MaxEntries = 2 });
        countLimited.Record(new UndoData("1", d0, sel, sel), d1);
        countLimited.Record(new UndoData("2", d1, sel, sel), d2);
        countLimited.Record(new UndoData("3", d2, sel, sel), d3);
        Assert.Equal(2, countLimited.UndoCount);

        var memoryLimited = new UndoRedoHistory(new UndoHistoryOptions { MaxEntries = 100, MaxEstimatedMemoryBytes = 3200 });
        memoryLimited.Record(new UndoData("1", d0, sel, sel), d1);
        memoryLimited.Record(new UndoData("2", d1, sel, sel), d2);
        memoryLimited.Record(new UndoData("3", d2, sel, sel), d3);
        Assert.True(memoryLimited.TotalEstimatedMemoryBytes <= 3200);
        Assert.True(memoryLimited.UndoCount < 3);
    }
}
