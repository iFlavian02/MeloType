using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public sealed record UndoHistoryOptions
{
    public int MaxEntries { get; init; } = 500;

    public long MaxEstimatedMemoryBytes { get; init; } = 32L * 1024 * 1024;

    public TimeSpan TypingCoalesceWindow { get; init; } = TimeSpan.FromMilliseconds(800);

    public int MaxCoalescedCharacters { get; init; } = 32;
}

public sealed record UndoEntry(
    string Description,
    BookDocument DocumentBefore,
    BookDocument DocumentAfter,
    DocumentSelection SelectionBefore,
    DocumentSelection SelectionAfter,
    DateTimeOffset TimestampUtc,
    bool IsTypingCoalesceable,
    string? CoalesceKey,
    int CoalescedCharacterCount,
    long EstimatedBytes,
    ChangeFlags ChangeFlags = ChangeFlags.Semantic | ChangeFlags.Layout);

public sealed record UndoTransition(
    string Description,
    BookDocument Document,
    DocumentSelection Selection,
    ChangeFlags ChangeFlags = ChangeFlags.Semantic | ChangeFlags.Layout);

/// <summary>
/// Transactional Undo/Redo history with typing coalescing and configurable count/memory eviction limits.
/// </summary>
public sealed class UndoRedoHistory
{
    private readonly UndoHistoryOptions _options;
    private readonly Func<DateTimeOffset> _clock;
    private readonly List<UndoEntry> _undoStack = [];
    private readonly List<UndoEntry> _redoStack = [];
    private bool _coalescingBroken;
    private long _totalEstimatedBytes;

    public UndoRedoHistory(UndoHistoryOptions? options = null, Func<DateTimeOffset>? clock = null)
    {
        _options = options ?? new UndoHistoryOptions();
        _clock = clock ?? (static () => DateTimeOffset.UtcNow);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxEntries);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxEstimatedMemoryBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxCoalescedCharacters);
    }

    public int UndoCount => _undoStack.Count;

    public int RedoCount => _redoStack.Count;

    public bool CanUndo => _undoStack.Count > 0;

    public bool CanRedo => _redoStack.Count > 0;

    public long TotalEstimatedMemoryBytes => _totalEstimatedBytes;

    public void BreakCoalescing() => _coalescingBroken = true;

    public void Record(
        UndoData undoData,
        BookDocument documentAfter,
        string? coalesceKey = null,
        int typedCharacterCount = 1,
        ChangeFlags changeFlags = ChangeFlags.Semantic | ChangeFlags.Layout)
    {
        ArgumentNullException.ThrowIfNull(undoData);
        ArgumentNullException.ThrowIfNull(documentAfter);

        var now = _clock();
        if (_redoStack.Count > 0)
        {
            foreach (var item in _redoStack)
            {
                _totalEstimatedBytes -= item.EstimatedBytes;
            }

            _redoStack.Clear();
        }

        var estimatedBytes = EstimateEntryBytes(undoData.PreviousDocument, documentAfter);

        if (!_coalescingBroken &&
            undoData.IsTypingCoalesceable &&
            !string.IsNullOrWhiteSpace(coalesceKey) &&
            _undoStack.Count > 0)
        {
            var top = _undoStack[^1];
            var withinWindow = now - top.TimestampUtc <= _options.TypingCoalesceWindow;
            var sameKey = string.Equals(top.CoalesceKey, coalesceKey, StringComparison.Ordinal);
            var combinedChars = top.CoalescedCharacterCount + Math.Max(1, typedCharacterCount);

            if (top.IsTypingCoalesceable &&
                sameKey &&
                withinWindow &&
                combinedChars <= _options.MaxCoalescedCharacters)
            {
                var merged = top with
                {
                    DocumentAfter = documentAfter,
                    SelectionAfter = undoData.SelectionAfter,
                    TimestampUtc = now,
                    CoalescedCharacterCount = combinedChars,
                    EstimatedBytes = EstimateEntryBytes(top.DocumentBefore, documentAfter),
                    ChangeFlags = top.ChangeFlags | changeFlags,
                };

                _totalEstimatedBytes = _totalEstimatedBytes - top.EstimatedBytes + merged.EstimatedBytes;
                _undoStack[^1] = merged;
                EnforceLimits();
                return;
            }
        }

        _coalescingBroken = false;
        var entry = new UndoEntry(
            undoData.Description,
            undoData.PreviousDocument,
            documentAfter,
            undoData.SelectionBefore,
            undoData.SelectionAfter,
            now,
            undoData.IsTypingCoalesceable,
            coalesceKey,
            undoData.IsTypingCoalesceable ? Math.Max(1, typedCharacterCount) : 0,
            estimatedBytes,
            changeFlags);

        _undoStack.Add(entry);
        _totalEstimatedBytes += estimatedBytes;
        EnforceLimits();
    }

    public UndoTransition? Undo()
    {
        if (_undoStack.Count == 0)
        {
            return null;
        }

        var entry = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        _redoStack.Add(entry);
        _coalescingBroken = true;

        return new UndoTransition(entry.Description, entry.DocumentBefore, entry.SelectionBefore, entry.ChangeFlags);
    }

    public UndoTransition? Redo()
    {
        if (_redoStack.Count == 0)
        {
            return null;
        }

        var entry = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        _undoStack.Add(entry);
        _coalescingBroken = true;

        return new UndoTransition(entry.Description, entry.DocumentAfter, entry.SelectionAfter, entry.ChangeFlags);
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        _totalEstimatedBytes = 0;
        _coalescingBroken = false;
    }

    public void RebindDocumentId(DocumentId newDocumentId)
    {
        for (var i = 0; i < _undoStack.Count; i++)
        {
            var entry = _undoStack[i];
            _undoStack[i] = entry with
            {
                DocumentBefore = entry.DocumentBefore with { DocumentId = newDocumentId },
                DocumentAfter = entry.DocumentAfter with { DocumentId = newDocumentId },
            };
        }

        for (var i = 0; i < _redoStack.Count; i++)
        {
            var entry = _redoStack[i];
            _redoStack[i] = entry with
            {
                DocumentBefore = entry.DocumentBefore with { DocumentId = newDocumentId },
                DocumentAfter = entry.DocumentAfter with { DocumentId = newDocumentId },
            };
        }
    }

    private void EnforceLimits()
    {
        while (_undoStack.Count > 1 &&
               (_undoStack.Count > _options.MaxEntries || _totalEstimatedBytes > _options.MaxEstimatedMemoryBytes))
        {
            var oldest = _undoStack[0];
            _undoStack.RemoveAt(0);
            _totalEstimatedBytes -= oldest.EstimatedBytes;
        }
    }

    private static long EstimateEntryBytes(BookDocument before, BookDocument after)
    {
        // Deterministic structural estimate for memory budgeting
        var beforeNodes = before.Blocks.Sum(static b => b is FlowParagraph fp ? fp.Inlines.Length + 1 : 1);
        var afterNodes = after.Blocks.Sum(static b => b is FlowParagraph fp ? fp.Inlines.Length + 1 : 1);
        var textChars = before.Blocks.OfType<FlowParagraph>().Sum(static p => p.Inlines.OfType<TextRun>().Sum(static t => t.Text.Length))
                        + after.Blocks.OfType<FlowParagraph>().Sum(static p => p.Inlines.OfType<TextRun>().Sum(static t => t.Text.Length));
        return 512L + ((beforeNodes + afterNodes) * 256L) + (textChars * 2L);
    }
}
