namespace ByzWrite.Core.Documents;

/// <summary>
/// Pure, deterministic grapheme-safe caret normalization and navigation over <see cref="BookDocument"/>.
/// </summary>
public static class CaretNavigator
{
    public static CaretPosition Normalize(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        if (document.Blocks.IsEmpty)
        {
            return caret;
        }

        var blockIndex = IndexOfBlock(document, caret.BlockId);
        if (blockIndex < 0)
        {
            return CaretPosition.AtBlockStart(document.Blocks[0].Id);
        }

        var block = document.Blocks[blockIndex];
        if (block is not FlowParagraph paragraph)
        {
            return caret.Boundary == InlineBoundary.After
                ? CaretPosition.AtBlockEnd(block.Id)
                : CaretPosition.AtBlockStart(block.Id);
        }

        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.After
                ? CaretPosition.AtBlockEnd(paragraph.Id)
                : CaretPosition.AtBlockStart(paragraph.Id);
        }

        var inlineIndex = IndexOfInline(paragraph, caret.InlineId.Value);
        if (inlineIndex < 0)
        {
            return CaretPosition.AtBlockStart(paragraph.Id);
        }

        var inline = paragraph.Inlines[inlineIndex];
        if (inline is TextRun run)
        {
            if (caret.Boundary == InlineBoundary.TextOffset)
            {
                var graphemeLen = GraphemeHelper.GetGraphemeLength(run.Text);
                var clamped = Math.Clamp(caret.GraphemeOffset, 0, graphemeLen);
                return clamped == caret.GraphemeOffset
                    ? caret
                    : CaretPosition.InText(paragraph.Id, run.Id, clamped, caret.Affinity);
            }

            return caret.GraphemeOffset == 0
                ? caret
                : new CaretPosition(paragraph.Id, run.Id, caret.Boundary, 0, caret.Affinity);
        }

        if (caret.Boundary == InlineBoundary.TextOffset)
        {
            return caret.GraphemeOffset == 0
                ? CaretPosition.BeforeInline(paragraph.Id, inline.Id)
                : CaretPosition.AfterInline(paragraph.Id, inline.Id);
        }

        return caret.GraphemeOffset == 0
            ? caret
            : new CaretPosition(paragraph.Id, inline.Id, caret.Boundary, 0, caret.Affinity);
    }

    public static DocumentSelection NormalizeSelection(BookDocument document, DocumentSelection selection)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);

        var anchor = Normalize(document, selection.Anchor);
        var active = Normalize(document, selection.Active);
        return anchor == selection.Anchor && active == selection.Active
            ? selection
            : new DocumentSelection(anchor, active);
    }

    public static CaretPosition FromUtf16Offset(
        BookDocument document,
        BlockId blockId,
        InlineId textRunId,
        int utf16Offset,
        TextAffinity affinity = TextAffinity.Leading)
    {
        ArgumentNullException.ThrowIfNull(document);

        var blockIndex = IndexOfBlock(document, blockId);
        if (blockIndex < 0 || document.Blocks[blockIndex] is not FlowParagraph paragraph)
        {
            return Normalize(document, CaretPosition.AtBlockStart(blockId));
        }

        var inlineIndex = IndexOfInline(paragraph, textRunId);
        if (inlineIndex < 0 || paragraph.Inlines[inlineIndex] is not TextRun run)
        {
            return Normalize(document, CaretPosition.AtBlockStart(paragraph.Id));
        }

        var clampedUtf16 = Math.Clamp(utf16Offset, 0, run.Text.Length);
        var graphemeIndex = GraphemeHelper.Utf16ToGraphemeIndex(run.Text, clampedUtf16);
        return CaretPosition.InText(paragraph.Id, run.Id, graphemeIndex, affinity);
    }

    public static CaretPosition MoveLeft(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        if (document.Blocks.IsEmpty)
        {
            return caret;
        }

        var normalized = Normalize(document, caret);
        var blockIndex = IndexOfBlock(document, normalized.BlockId);
        if (blockIndex < 0)
        {
            return MoveToDocumentStart(document);
        }

        if (document.Blocks[blockIndex] is FlowParagraph paragraph)
        {
            var table = BuildStopTable(paragraph);
            var stopIndex = ResolveStopIndex(paragraph, table, normalized);
            if (stopIndex > 0)
            {
                return table.Stops[stopIndex - 1];
            }
        }

        for (var b = blockIndex - 1; b >= 0; b--)
        {
            if (document.Blocks[b] is FlowParagraph prevParagraph)
            {
                var prevTable = BuildStopTable(prevParagraph);
                return prevTable.Stops[^1];
            }
        }

        return normalized;
    }

    public static CaretPosition MoveRight(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        if (document.Blocks.IsEmpty)
        {
            return caret;
        }

        var normalized = Normalize(document, caret);
        var blockIndex = IndexOfBlock(document, normalized.BlockId);
        if (blockIndex < 0)
        {
            return MoveToDocumentStart(document);
        }

        if (document.Blocks[blockIndex] is FlowParagraph paragraph)
        {
            var table = BuildStopTable(paragraph);
            var stopIndex = ResolveStopIndex(paragraph, table, normalized);
            if (stopIndex < table.Stops.Count - 1)
            {
                return table.Stops[stopIndex + 1];
            }
        }

        for (var b = blockIndex + 1; b < document.Blocks.Length; b++)
        {
            if (document.Blocks[b] is FlowParagraph nextParagraph)
            {
                var nextTable = BuildStopTable(nextParagraph);
                return nextTable.Stops[0];
            }
        }

        return normalized;
    }

    public static CaretPosition MoveToParagraphStart(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        if (document.Blocks.IsEmpty)
        {
            return caret;
        }

        var normalized = Normalize(document, caret);
        var blockIndex = IndexOfBlock(document, normalized.BlockId);
        if (blockIndex < 0)
        {
            return MoveToDocumentStart(document);
        }

        return document.Blocks[blockIndex] is FlowParagraph paragraph
            ? BuildStopTable(paragraph).Stops[0]
            : CaretPosition.AtBlockStart(document.Blocks[blockIndex].Id);
    }

    public static CaretPosition MoveToParagraphEnd(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        if (document.Blocks.IsEmpty)
        {
            return caret;
        }

        var normalized = Normalize(document, caret);
        var blockIndex = IndexOfBlock(document, normalized.BlockId);
        if (blockIndex < 0)
        {
            return MoveToDocumentEnd(document);
        }

        return document.Blocks[blockIndex] is FlowParagraph paragraph
            ? BuildStopTable(paragraph).Stops[^1]
            : CaretPosition.AtBlockEnd(document.Blocks[blockIndex].Id);
    }

    public static CaretPosition MoveToDocumentStart(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.Blocks.IsEmpty)
        {
            return CaretPosition.AtBlockStart(BlockId.New());
        }

        foreach (var block in document.Blocks)
        {
            if (block is FlowParagraph paragraph)
            {
                return BuildStopTable(paragraph).Stops[0];
            }
        }

        return CaretPosition.AtBlockStart(document.Blocks[0].Id);
    }

    public static CaretPosition MoveToDocumentEnd(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.Blocks.IsEmpty)
        {
            return CaretPosition.AtBlockEnd(BlockId.New());
        }

        for (var i = document.Blocks.Length - 1; i >= 0; i--)
        {
            if (document.Blocks[i] is FlowParagraph paragraph)
            {
                return BuildStopTable(paragraph).Stops[^1];
            }
        }

        return CaretPosition.AtBlockEnd(document.Blocks[^1].Id);
    }

    public static int Compare(BookDocument document, CaretPosition left, CaretPosition right)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var normLeft = Normalize(document, left);
        var normRight = Normalize(document, right);

        var leftBlockIndex = IndexOfBlock(document, normLeft.BlockId);
        var rightBlockIndex = IndexOfBlock(document, normRight.BlockId);
        if (leftBlockIndex != rightBlockIndex)
        {
            return leftBlockIndex.CompareTo(rightBlockIndex);
        }

        if (leftBlockIndex < 0)
        {
            return normLeft.GraphemeOffset.CompareTo(normRight.GraphemeOffset);
        }

        if (document.Blocks[leftBlockIndex] is not FlowParagraph paragraph)
        {
            return normLeft.Boundary.CompareTo(normRight.Boundary);
        }

        var table = BuildStopTable(paragraph);
        return ResolveStopIndex(paragraph, table, normLeft).CompareTo(ResolveStopIndex(paragraph, table, normRight));
    }

    public static bool AreLogicallyEquivalent(BookDocument document, CaretPosition left, CaretPosition right)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var normLeft = Normalize(document, left);
        var normRight = Normalize(document, right);

        if (normLeft.BlockId != normRight.BlockId)
        {
            return false;
        }

        var blockIndex = IndexOfBlock(document, normLeft.BlockId);
        if (blockIndex < 0)
        {
            return normLeft == normRight;
        }

        if (document.Blocks[blockIndex] is not FlowParagraph paragraph)
        {
            return normLeft.Boundary == normRight.Boundary;
        }

        var table = BuildStopTable(paragraph);
        return ResolveStopIndex(paragraph, table, normLeft) == ResolveStopIndex(paragraph, table, normRight);
    }

    private static ParagraphStopTable BuildStopTable(FlowParagraph paragraph)
    {
        if (paragraph.Inlines.IsEmpty)
        {
            return new ParagraphStopTable([CaretPosition.AtBlockStart(paragraph.Id)], [], []);
        }

        var stops = new List<CaretPosition>(paragraph.Inlines.Length + 1);
        var startStops = new int[paragraph.Inlines.Length];
        var endStops = new int[paragraph.Inlines.Length];

        if (paragraph.Inlines[0] is TextRun firstRun)
        {
            stops.Add(CaretPosition.InText(paragraph.Id, firstRun.Id, 0, TextAffinity.Leading));
        }
        else
        {
            stops.Add(CaretPosition.AtBlockStart(paragraph.Id));
        }

        for (var i = 0; i < paragraph.Inlines.Length; i++)
        {
            startStops[i] = stops.Count - 1;
            var inline = paragraph.Inlines[i];
            if (inline is TextRun run)
            {
                var graphemeLen = GraphemeHelper.GetGraphemeLength(run.Text);
                for (var g = 1; g <= graphemeLen; g++)
                {
                    var affinity = g == graphemeLen ? TextAffinity.Trailing : TextAffinity.Leading;
                    stops.Add(CaretPosition.InText(paragraph.Id, run.Id, g, affinity));
                }
            }
            else
            {
                stops.Add(CaretPosition.AfterInline(paragraph.Id, inline.Id));
            }

            endStops[i] = stops.Count - 1;
        }

        return new ParagraphStopTable(stops, startStops, endStops);
    }

    private static int ResolveStopIndex(FlowParagraph paragraph, ParagraphStopTable table, CaretPosition caret)
    {
        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.After ? table.Stops.Count - 1 : 0;
        }

        var inlineIndex = IndexOfInline(paragraph, caret.InlineId.Value);
        if (inlineIndex < 0)
        {
            return 0;
        }

        if (caret.Boundary == InlineBoundary.Before)
        {
            return table.StartStops[inlineIndex];
        }

        if (caret.Boundary == InlineBoundary.After)
        {
            return table.EndStops[inlineIndex];
        }

        if (paragraph.Inlines[inlineIndex] is TextRun run)
        {
            var graphemeLen = GraphemeHelper.GetGraphemeLength(run.Text);
            return table.StartStops[inlineIndex] + Math.Clamp(caret.GraphemeOffset, 0, graphemeLen);
        }

        return caret.GraphemeOffset == 0
            ? table.StartStops[inlineIndex]
            : table.EndStops[inlineIndex];
    }

    private static int IndexOfBlock(BookDocument document, BlockId blockId)
    {
        for (var i = 0; i < document.Blocks.Length; i++)
        {
            if (document.Blocks[i].Id == blockId)
            {
                return i;
            }
        }

        return -1;
    }

    private static int IndexOfInline(FlowParagraph paragraph, InlineId inlineId)
    {
        for (var i = 0; i < paragraph.Inlines.Length; i++)
        {
            if (paragraph.Inlines[i].Id == inlineId)
            {
                return i;
            }
        }

        return -1;
    }

    private readonly record struct ParagraphStopTable(
        List<CaretPosition> Stops,
        int[] StartStops,
        int[] EndStops);
}
