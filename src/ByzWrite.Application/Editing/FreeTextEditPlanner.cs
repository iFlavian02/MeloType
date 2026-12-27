using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Editing;

public sealed record StyledTextInsertPlan(
    BlockId TargetBlockId,
    ImmutableArray<EditOperation> Operations,
    bool IsCoalesceable);

public sealed record FreeTextStylePlan(
    ImmutableArray<EditOperation> Operations,
    DocumentSelection? SelectionAfter,
    bool HasChanges);

/// <summary>
/// Pure transaction planner and caret/selection query helpers for Free Text Mode.
/// </summary>
public static class FreeTextEditPlanner
{
    public static TextStyle ResolveTextStyleAtCaret(BookDocument document, CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);

        var normalized = CaretNavigator.Normalize(document, caret);
        if (TryFindParagraph(document, normalized.BlockId, out var paragraph))
        {
            if (normalized.InlineId is { } inlineId)
            {
                var idx = IndexOfInline(paragraph, inlineId);
                if (idx >= 0)
                {
                    if (paragraph.Inlines[idx] is TextRun directRun &&
                        document.Styles.ResolveTextStyle(directRun.TextStyleId) is { } directStyle)
                    {
                        return directStyle;
                    }

                    var insertIdx = normalized.Boundary == InlineBoundary.Before ? idx : idx + 1;
                    if (insertIdx > 0 &&
                        paragraph.Inlines[insertIdx - 1] is TextRun prevRun &&
                        document.Styles.ResolveTextStyle(prevRun.TextStyleId) is { } prevStyle)
                    {
                        return prevStyle;
                    }

                    if (insertIdx < paragraph.Inlines.Length &&
                        paragraph.Inlines[insertIdx] is TextRun nextRun &&
                        document.Styles.ResolveTextStyle(nextRun.TextStyleId) is { } nextStyle)
                    {
                        return nextStyle;
                    }
                }
            }
            else if (paragraph.Inlines.Length > 0)
            {
                var boundaryRun = normalized.Boundary == InlineBoundary.Before
                    ? paragraph.Inlines[0] as TextRun
                    : paragraph.Inlines[^1] as TextRun;
                if (boundaryRun is not null &&
                    document.Styles.ResolveTextStyle(boundaryRun.TextStyleId) is { } boundaryStyle)
                {
                    return boundaryStyle;
                }
            }

            if (document.Styles.ResolveParagraphStyle(paragraph.ParagraphStyleId) is { DefaultTextStyleId: { } paraTextStyleId } &&
                document.Styles.ResolveTextStyle(paraTextStyleId) is { } paraTextStyle)
            {
                return paraTextStyle;
            }
        }

        return FreeTextStyleModel.ResolveDefaultTextStyle(document.Styles);
    }

    public static Result<StyledTextInsertPlan, Diagnostic> PlanInsertStyledText(
        BookDocument document,
        CaretPosition caret,
        string text,
        TextStyle targetStyle)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(caret);
        ArgumentNullException.ThrowIfNull(targetStyle);

        if (string.IsNullOrEmpty(text))
        {
            return Result.Fail<StyledTextInsertPlan>(
                DiagnosticCodes.EditInvalidRange,
                "Inserted text cannot be empty.");
        }

        var normalized = CaretNavigator.Normalize(document, caret);
        if (!TryFindParagraph(document, normalized.BlockId, out var paragraph))
        {
            return Result.Fail<StyledTextInsertPlan>(
                DiagnosticCodes.EditInvalidTargetType,
                $"Block '{normalized.BlockId.Value}' is not a FlowParagraph.",
                normalized.BlockId.Value);
        }

        var updatedStyles = FreeTextStyleModel.EnsureStyleInDocument(document.Styles, targetStyle, out var styleAdded);
        var ops = ImmutableArray.CreateBuilder<EditOperation>();
        if (styleAdded)
        {
            ops.Add(new UpdateDocumentStylesOperation(updatedStyles));
        }

        var coalesceable = !styleAdded;

        if (normalized.InlineId is { } inlineId)
        {
            var idx = IndexOfInline(paragraph, inlineId);
            if (idx >= 0)
            {
                var inline = paragraph.Inlines[idx];
                if (inline is TextRun run)
                {
                    var len = GraphemeHelper.GetGraphemeLength(run.Text);
                    var offset = normalized.Boundary switch
                    {
                        InlineBoundary.Before => 0,
                        InlineBoundary.After => len,
                        _ => Math.Clamp(normalized.GraphemeOffset, 0, len),
                    };

                    if (run.TextStyleId == targetStyle.Id)
                    {
                        ops.Add(new InsertTextOperation(paragraph.Id, run.Id, idx, offset, text));
                        return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                    }

                    if (offset == 0)
                    {
                        if (idx > 0 && paragraph.Inlines[idx - 1] is TextRun prevRun && prevRun.TextStyleId == targetStyle.Id)
                        {
                            ops.Add(new InsertTextOperation(
                                paragraph.Id,
                                prevRun.Id,
                                idx - 1,
                                GraphemeHelper.GetGraphemeLength(prevRun.Text),
                                text));
                            return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                        }

                        ops.Add(new InsertTextOperation(paragraph.Id, null, idx, 0, text, targetStyle.Id));
                        return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                    }

                    if (offset == len)
                    {
                        if (idx + 1 < paragraph.Inlines.Length &&
                            paragraph.Inlines[idx + 1] is TextRun nextRun &&
                            nextRun.TextStyleId == targetStyle.Id)
                        {
                            ops.Add(new InsertTextOperation(paragraph.Id, nextRun.Id, idx + 1, 0, text));
                            return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                        }

                        ops.Add(new InsertTextOperation(paragraph.Id, null, idx + 1, 0, text, targetStyle.Id));
                        return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                    }

                    // Mid-run insertion with a different style splits the run atomically.
                    var styledRun = new TextRun(InlineId.New(), text, targetStyle.Id);
                    ops.Add(new InsertInlinesAtCaretOperation(
                        CaretPosition.InText(paragraph.Id, run.Id, offset),
                        [styledRun],
                        remapMusicalSectionToContext: false));
                    return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), IsCoalesceable: false));
                }

                var insertIdx = normalized.Boundary == InlineBoundary.Before ? idx : idx + 1;
                if (insertIdx > 0 &&
                    paragraph.Inlines[insertIdx - 1] is TextRun prevAdjacent &&
                    prevAdjacent.TextStyleId == targetStyle.Id)
                {
                    ops.Add(new InsertTextOperation(
                        paragraph.Id,
                        prevAdjacent.Id,
                        insertIdx - 1,
                        GraphemeHelper.GetGraphemeLength(prevAdjacent.Text),
                        text));
                    return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                }

                if (insertIdx < paragraph.Inlines.Length &&
                    paragraph.Inlines[insertIdx] is TextRun nextAdjacent &&
                    nextAdjacent.TextStyleId == targetStyle.Id)
                {
                    ops.Add(new InsertTextOperation(paragraph.Id, nextAdjacent.Id, insertIdx, 0, text));
                    return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
                }

                ops.Add(new InsertTextOperation(paragraph.Id, null, insertIdx, 0, text, targetStyle.Id));
                return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
            }
        }

        if (paragraph.Inlines.Length > 0)
        {
            if (normalized.Boundary == InlineBoundary.Before &&
                paragraph.Inlines[0] is TextRun firstRun &&
                firstRun.TextStyleId == targetStyle.Id)
            {
                ops.Add(new InsertTextOperation(paragraph.Id, firstRun.Id, 0, 0, text));
                return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
            }

            if (normalized.Boundary == InlineBoundary.After &&
                paragraph.Inlines[^1] is TextRun lastRun &&
                lastRun.TextStyleId == targetStyle.Id)
            {
                ops.Add(new InsertTextOperation(
                    paragraph.Id,
                    lastRun.Id,
                    paragraph.Inlines.Length - 1,
                    GraphemeHelper.GetGraphemeLength(lastRun.Text),
                    text));
                return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
            }
        }

        var fallbackIdx = normalized.Boundary == InlineBoundary.Before ? 0 : paragraph.Inlines.Length;
        ops.Add(new InsertTextOperation(paragraph.Id, null, fallbackIdx, 0, text, targetStyle.Id));
        return Result.Ok(new StyledTextInsertPlan(paragraph.Id, ops.ToImmutable(), coalesceable));
    }

    public static Result<FreeTextStylePlan, Diagnostic> PlanApplyTextStyleToSelection(
        BookDocument document,
        DocumentSelection selection,
        TextStyle targetStyle)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(targetStyle);

        if (selection.IsCollapsed)
        {
            return Result.Ok(new FreeTextStylePlan(ImmutableArray<EditOperation>.Empty, null, HasChanges: false));
        }

        if (!TryOrderSelection(document, selection, out var startCaret, out var endCaret))
        {
            return Result.Fail<FreeTextStylePlan>(
                DiagnosticCodes.EditInvalidCaret,
                "Selection endpoints could not be resolved in the document.");
        }

        var startBlockIdx = IndexOfBlock(document, startCaret.BlockId);
        var endBlockIdx = IndexOfBlock(document, endCaret.BlockId);
        var slices = new List<TextRunSlice>();

        for (var b = startBlockIdx; b <= endBlockIdx; b++)
        {
            if (document.Blocks[b] is not FlowParagraph para || para.Inlines.IsEmpty)
            {
                continue;
            }

            var startInlineIdx = b == startBlockIdx && startCaret.InlineId is { } sId
                ? IndexOfInline(para, sId)
                : -1;
            var endInlineIdx = b == endBlockIdx && endCaret.InlineId is { } eId
                ? IndexOfInline(para, eId)
                : -1;

            for (var i = 0; i < para.Inlines.Length; i++)
            {
                if (para.Inlines[i] is not TextRun run)
                {
                    continue;
                }

                var graphemeLen = GraphemeHelper.GetGraphemeLength(run.Text);
                if (graphemeLen == 0)
                {
                    continue;
                }

                var sliceStart = ComputeSliceStart(b, startBlockIdx, i, startInlineIdx, startCaret, graphemeLen);
                var sliceEnd = ComputeSliceEnd(b, endBlockIdx, i, endInlineIdx, endCaret, graphemeLen);
                if (sliceStart < sliceEnd && run.TextStyleId != targetStyle.Id)
                {
                    slices.Add(new TextRunSlice(para.Id, run, sliceStart, sliceEnd, graphemeLen));
                }
            }
        }

        if (slices.Count == 0)
        {
            return Result.Ok(new FreeTextStylePlan(ImmutableArray<EditOperation>.Empty, null, HasChanges: false));
        }

        var updatedStyles = FreeTextStyleModel.EnsureStyleInDocument(document.Styles, targetStyle, out var styleAdded);
        var ops = ImmutableArray.CreateBuilder<EditOperation>();
        if (styleAdded)
        {
            ops.Add(new UpdateDocumentStylesOperation(updatedStyles));
        }

        CaretPosition? firstStyledStart = null;
        CaretPosition? lastStyledEnd = null;

        foreach (var slice in slices)
        {
            if (slice.Start == 0 && slice.End == slice.GraphemeLength)
            {
                ops.Add(new SetTextStyleOperation(slice.BlockId, slice.Run.Id, targetStyle.Id));
                firstStyledStart ??= CaretPosition.InText(slice.BlockId, slice.Run.Id, 0, TextAffinity.Leading);
                lastStyledEnd = CaretPosition.InText(slice.BlockId, slice.Run.Id, slice.GraphemeLength, TextAffinity.Trailing);
            }
            else
            {
                var selectedCount = slice.End - slice.Start;
                var selectedText = GraphemeHelper.SubstringByGraphemes(slice.Run.Text, slice.Start, selectedCount);
                var styledRun = new TextRun(InlineId.New(), selectedText, targetStyle.Id);

                ops.Add(new DeleteTextOperation(slice.BlockId, slice.Run.Id, slice.Start, selectedCount));
                ops.Add(new InsertInlinesAtCaretOperation(
                    CaretPosition.InText(slice.BlockId, slice.Run.Id, slice.Start),
                    [styledRun],
                    remapMusicalSectionToContext: false));

                firstStyledStart ??= CaretPosition.InText(slice.BlockId, styledRun.Id, 0, TextAffinity.Leading);
                lastStyledEnd = CaretPosition.InText(slice.BlockId, styledRun.Id, selectedCount, TextAffinity.Trailing);
            }
        }

        DocumentSelection? selectionAfter = firstStyledStart is not null && lastStyledEnd is not null
            ? new DocumentSelection(firstStyledStart, lastStyledEnd)
            : null;

        return Result.Ok(new FreeTextStylePlan(ops.ToImmutable(), selectionAfter, HasChanges: true));
    }

    public static bool TryOrderSelection(
        BookDocument document,
        DocumentSelection selection,
        out CaretPosition start,
        out CaretPosition end)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);

        var normAnchor = CaretNavigator.Normalize(document, selection.Anchor);
        var normActive = CaretNavigator.Normalize(document, selection.Active);

        if (!TryGetCaretOrderKey(document, normAnchor, out var anchorKey) ||
            !TryGetCaretOrderKey(document, normActive, out var activeKey))
        {
            start = normAnchor;
            end = normActive;
            return false;
        }

        if (anchorKey.CompareTo(activeKey) <= 0)
        {
            start = normAnchor;
            end = normActive;
        }
        else
        {
            start = normActive;
            end = normAnchor;
        }

        return true;
    }

    public static string GetSurroundingTextAndSelectionForIme(
        BookDocument document,
        EditorMode activeMode,
        DocumentSelection selection,
        out int selectionStartUtf16,
        out int selectionEndUtf16)
    {
        selectionStartUtf16 = 0;
        selectionEndUtf16 = 0;

        var normAnchor = CaretNavigator.Normalize(document, selection.Anchor);
        var normActive = CaretNavigator.Normalize(document, selection.Active);

        if (!TryFindParagraph(document, normActive.BlockId, out var paragraph))
        {
            return string.Empty;
        }

        if (activeMode == EditorMode.Lyrics)
        {
            if (normActive.InlineId is { } inlineId)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline.Id == inlineId && inline is NeumeCluster cluster)
                    {
                        var lyrics = cluster.Lyrics?.Text ?? string.Empty;
                        selectionStartUtf16 = lyrics.Length;
                        selectionEndUtf16 = lyrics.Length;
                        return lyrics;
                    }
                }
            }

            return string.Empty;
        }

        if (activeMode == EditorMode.FreeText)
        {
            TextRun? targetRun = null;
            var activeGrapheme = 0;

            if (normActive.InlineId is { } inlineId)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline.Id == inlineId && inline is TextRun tr)
                    {
                        targetRun = tr;
                        activeGrapheme = ResolveGraphemeOffsetInRun(normActive, tr);
                        break;
                    }
                }
            }
            else if (paragraph.Inlines.Length > 0)
            {
                if (normActive.Boundary == InlineBoundary.After && paragraph.Inlines[^1] is TextRun lastRun)
                {
                    targetRun = lastRun;
                    activeGrapheme = GraphemeHelper.GetGraphemeLength(lastRun.Text);
                }
                else if (normActive.Boundary == InlineBoundary.Before && paragraph.Inlines[0] is TextRun firstRun)
                {
                    targetRun = firstRun;
                    activeGrapheme = 0;
                }
            }

            if (targetRun is not null)
            {
                selectionEndUtf16 = GraphemeHelper.GraphemeToUtf16Index(targetRun.Text, activeGrapheme);
                if (normAnchor.BlockId == normActive.BlockId && normAnchor.InlineId == targetRun.Id)
                {
                    var anchorGrapheme = ResolveGraphemeOffsetInRun(normAnchor, targetRun);
                    selectionStartUtf16 = GraphemeHelper.GraphemeToUtf16Index(targetRun.Text, anchorGrapheme);
                }
                else
                {
                    selectionStartUtf16 = selectionEndUtf16;
                }

                return targetRun.Text;
            }
        }

        return string.Empty;
    }

    public static (int ParagraphIndex, int ParagraphCount) GetParagraphPosition(BookDocument document, BlockId activeBlockId)
    {
        var count = 0;
        var currentIndex = 0;

        foreach (var block in document.Blocks)
        {
            if (block is FlowParagraph)
            {
                count++;
                if (block.Id == activeBlockId)
                {
                    currentIndex = count;
                }
            }
        }

        if (count > 0 && currentIndex == 0)
        {
            currentIndex = 1;
        }

        return (currentIndex, count);
    }

    private static int ResolveGraphemeOffsetInRun(CaretPosition caret, TextRun run)
    {
        var len = GraphemeHelper.GetGraphemeLength(run.Text);
        return caret.Boundary switch
        {
            InlineBoundary.Before => 0,
            InlineBoundary.After => len,
            _ => Math.Clamp(caret.GraphemeOffset, 0, len),
        };
    }

    private static int ComputeSliceStart(
        int blockIdx,
        int startBlockIdx,
        int inlineIdx,
        int startInlineIdx,
        CaretPosition startCaret,
        int graphemeLen)
    {
        if (blockIdx > startBlockIdx)
        {
            return 0;
        }

        if (startCaret.InlineId is null)
        {
            return startCaret.Boundary == InlineBoundary.Before ? 0 : graphemeLen;
        }

        if (inlineIdx > startInlineIdx)
        {
            return 0;
        }

        if (inlineIdx < startInlineIdx)
        {
            return graphemeLen;
        }

        return startCaret.Boundary switch
        {
            InlineBoundary.Before => 0,
            InlineBoundary.After => graphemeLen,
            _ => Math.Clamp(startCaret.GraphemeOffset, 0, graphemeLen),
        };
    }

    private static int ComputeSliceEnd(
        int blockIdx,
        int endBlockIdx,
        int inlineIdx,
        int endInlineIdx,
        CaretPosition endCaret,
        int graphemeLen)
    {
        if (blockIdx < endBlockIdx)
        {
            return graphemeLen;
        }

        if (endCaret.InlineId is null)
        {
            return endCaret.Boundary == InlineBoundary.After ? graphemeLen : 0;
        }

        if (inlineIdx < endInlineIdx)
        {
            return graphemeLen;
        }

        if (inlineIdx > endInlineIdx)
        {
            return 0;
        }

        return endCaret.Boundary switch
        {
            InlineBoundary.Before => 0,
            InlineBoundary.After => graphemeLen,
            _ => Math.Clamp(endCaret.GraphemeOffset, 0, graphemeLen),
        };
    }

    private static bool TryGetCaretOrderKey(
        BookDocument doc,
        CaretPosition caret,
        out (int Block, int Inline, int BoundaryOrder, int Grapheme) key)
    {
        var blockIdx = IndexOfBlock(doc, caret.BlockId);
        if (blockIdx < 0)
        {
            key = default;
            return false;
        }

        if (doc.Blocks[blockIdx] is not FlowParagraph para || caret.InlineId is null)
        {
            var bOrder = caret.Boundary == InlineBoundary.Before ? -1 : int.MaxValue;
            key = (blockIdx, bOrder, 0, 0);
            return true;
        }

        var inlineIdx = IndexOfInline(para, caret.InlineId.Value);
        if (inlineIdx < 0)
        {
            key = default;
            return false;
        }

        var boundaryOrder = caret.Boundary switch
        {
            InlineBoundary.Before => 0,
            InlineBoundary.TextOffset => 1,
            InlineBoundary.After => 2,
            _ => 0,
        };
        key = (blockIdx, inlineIdx, boundaryOrder, caret.GraphemeOffset);
        return true;
    }

    private static bool TryFindParagraph(BookDocument doc, BlockId blockId, out FlowParagraph paragraph)
    {
        foreach (var block in doc.Blocks)
        {
            if (block.Id == blockId && block is FlowParagraph fp)
            {
                paragraph = fp;
                return true;
            }
        }

        paragraph = null!;
        return false;
    }

    private static int IndexOfBlock(BookDocument doc, BlockId blockId)
    {
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id == blockId)
            {
                return i;
            }
        }

        return -1;
    }

    private static int IndexOfInline(FlowParagraph para, InlineId inlineId)
    {
        for (var i = 0; i < para.Inlines.Length; i++)
        {
            if (para.Inlines[i].Id == inlineId)
            {
                return i;
            }
        }

        return -1;
    }

    private readonly record struct TextRunSlice(
        BlockId BlockId,
        TextRun Run,
        int Start,
        int End,
        int GraphemeLength);
}
