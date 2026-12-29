using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Editing;

public sealed record EditTransaction
{
    public EditTransaction(
        string description,
        ImmutableArray<EditOperation> operations,
        DocumentSelection selectionBefore,
        bool isTypingCoalesceable = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(selectionBefore);

        Description = description;
        Operations = ImmutableArrayEquality.Normalize(operations);
        SelectionBefore = selectionBefore;
        IsTypingCoalesceable = isTypingCoalesceable;
    }

    public string Description { get; init; }

    public ImmutableArray<EditOperation> Operations { get; init; }

    public DocumentSelection SelectionBefore { get; init; }

    public bool IsTypingCoalesceable { get; init; }

    public bool Equals(EditTransaction? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(Description, other.Description, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Operations, other.Operations)
            && Equals(SelectionBefore, other.SelectionBefore)
            && IsTypingCoalesceable == other.IsTypingCoalesceable;
    }

    public override int GetHashCode()
        => HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(Description),
            ImmutableArrayEquality.GetHashCode(Operations),
            SelectionBefore,
            IsTypingCoalesceable);
}

public sealed record SelectionRemap
{
    public SelectionRemap(
        DocumentSelection selectionAfter,
        ImmutableDictionary<InlineId, InlineId>? splitRightInlineIds = null)
    {
        ArgumentNullException.ThrowIfNull(selectionAfter);
        SelectionAfter = selectionAfter;
        SplitRightInlineIds = splitRightInlineIds ?? ImmutableDictionary<InlineId, InlineId>.Empty;
    }

    public DocumentSelection SelectionAfter { get; init; }

    public ImmutableDictionary<InlineId, InlineId> SplitRightInlineIds { get; init; }

    public CaretPosition RemapCaret(CaretPosition caret, BookDocument updatedDocument)
    {
        ArgumentNullException.ThrowIfNull(caret);
        ArgumentNullException.ThrowIfNull(updatedDocument);

        var block = updatedDocument.Blocks.FirstOrDefault(b => b.Id == caret.BlockId);
        if (block is null)
        {
            return updatedDocument.Blocks.Length > 0
                ? CaretPosition.AtBlockStart(updatedDocument.Blocks[0].Id)
                : caret;
        }

        if (block is not FlowParagraph paragraph)
        {
            return CaretPosition.AtBlockStart(block.Id);
        }

        if (caret.InlineId is null)
        {
            return caret;
        }

        var inline = paragraph.Inlines.FirstOrDefault(i => i.Id == caret.InlineId.Value);
        if (inline is null && SplitRightInlineIds.TryGetValue(caret.InlineId.Value, out var splitRightId))
        {
            inline = paragraph.Inlines.FirstOrDefault(i => i.Id == splitRightId);
        }

        if (inline is null)
        {
            return paragraph.Inlines.Length > 0
                ? CaretPosition.AfterInline(paragraph.Id, paragraph.Inlines[^1].Id)
                : CaretPosition.AtBlockStart(paragraph.Id);
        }

        if (inline is TextRun tr && caret.Boundary == InlineBoundary.TextOffset)
        {
            var maxGrapheme = GraphemeHelper.GetGraphemeLength(tr.Text);
            var clamped = Math.Clamp(caret.GraphemeOffset, 0, maxGrapheme);
            return caret with { GraphemeOffset = clamped };
        }

        return caret;
    }

    public InsertionBookmark RemapBookmark(InsertionBookmark bookmark, BookDocument updatedDocument, DocumentRevision newRevision)
    {
        ArgumentNullException.ThrowIfNull(bookmark);
        ArgumentNullException.ThrowIfNull(updatedDocument);

        var block = updatedDocument.Blocks.FirstOrDefault(b => b.Id == bookmark.BlockId);
        if (block is null)
        {
            var fallbackBlockId = updatedDocument.Blocks.Length > 0 ? updatedDocument.Blocks[0].Id : bookmark.BlockId;
            return bookmark with { InitialRevision = newRevision, BlockId = fallbackBlockId, LeftInlineId = null, RightInlineId = null };
        }

        if (block is not FlowParagraph paragraph)
        {
            return bookmark with { InitialRevision = newRevision, LeftInlineId = null, RightInlineId = null };
        }

        var left = bookmark.LeftInlineId is { } lId && paragraph.Inlines.Any(i => i.Id == lId) ? bookmark.LeftInlineId : null;
        var right = bookmark.RightInlineId is { } rId && paragraph.Inlines.Any(i => i.Id == rId) ? bookmark.RightInlineId : null;

        if (right is null && bookmark.LeftInlineId is { } origLeft && SplitRightInlineIds.TryGetValue(origLeft, out var splitRight))
        {
            if (paragraph.Inlines.Any(i => i.Id == splitRight))
            {
                right = splitRight;
            }
        }

        int? remappedOffset = null;
        if (left is { } preservedLeftId
            && bookmark.TextGraphemeOffset is { } origOffset
            && !(bookmark.LeftInlineId is { } oLeft && SplitRightInlineIds.ContainsKey(oLeft)))
        {
            var leftInline = paragraph.Inlines.FirstOrDefault(i => i.Id == preservedLeftId);
            if (leftInline is TextRun tr)
            {
                var len = GraphemeHelper.GetGraphemeLength(tr.Text);
                var clamped = Math.Clamp(origOffset, 0, len);
                if (clamped > 0 && clamped < len)
                {
                    remappedOffset = clamped;
                }
            }
        }

        return bookmark with
        {
            InitialRevision = newRevision,
            LeftInlineId = left,
            RightInlineId = right,
            TextGraphemeOffset = remappedOffset,
        };
    }
}

public sealed record DocumentEditResult(
    DocumentSnapshot Snapshot,
    ChangeSet ChangeSet,
    UndoData UndoData,
    SelectionRemap SelectionRemap);
