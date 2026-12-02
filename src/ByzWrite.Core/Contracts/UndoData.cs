using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Immutable undo payload captured when applying an edit transaction.
/// </summary>
public sealed record UndoData
{
    public UndoData(
        string description,
        BookDocument previousDocument,
        DocumentSelection selectionBefore,
        DocumentSelection selectionAfter,
        bool isTypingCoalesceable = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(previousDocument);
        ArgumentNullException.ThrowIfNull(selectionBefore);
        ArgumentNullException.ThrowIfNull(selectionAfter);

        Description = description;
        PreviousDocument = previousDocument;
        SelectionBefore = selectionBefore;
        SelectionAfter = selectionAfter;
        IsTypingCoalesceable = isTypingCoalesceable;
    }

    public string Description { get; init; }

    public BookDocument PreviousDocument { get; init; }

    public DocumentSelection SelectionBefore { get; init; }

    public DocumentSelection SelectionAfter { get; init; }

    public bool IsTypingCoalesceable { get; init; }
}
