using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Editing;

/// <summary>
/// Pure, atomic transaction reducer for <see cref="DocumentSnapshot"/>.
/// Either the entire transaction succeeds and increments <see cref="DocumentRevision"/>, or it fails with no partial changes.
/// </summary>
public static class DocumentReducer
{
    public static Result<DocumentEditResult, Diagnostic> Apply(
        DocumentSnapshot snapshot,
        EditTransaction transaction,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(catalog);

        if (transaction.Operations.Length == 0)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditEmptyTransaction,
                "EditTransaction must contain at least one operation.");
        }

        var ctx = new ReducerContext(snapshot.Document, transaction.SelectionBefore);

        foreach (var operation in transaction.Operations)
        {
            var stepResult = ApplyOperation(ctx, operation);
            if (stepResult.IsFailure)
            {
                return Result.Fail<DocumentEditResult>(stepResult.Error);
            }
        }

        CleanupSectionsEmptiedByDeletions(ctx);

        var validationErrors = DocumentValidator.Validate(ctx.Document, catalog);
        var firstError = validationErrors.FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error);
        if (firstError is not null)
        {
            return Result.Fail<DocumentEditResult>(firstError);
        }

        var nextRevision = snapshot.Revision.Next();
        var nextSnapshot = new DocumentSnapshot(ctx.Document, nextRevision);
        var changeSet = ctx.BuildChangeSet(snapshot.Revision);
        var selectionRemap = new SelectionRemap(
            ctx.SelectionAfter,
            ctx.SplitRightInlineIds.ToImmutableDictionary());
        var undoData = new UndoData(
            transaction.Description,
            snapshot.Document,
            transaction.SelectionBefore,
            ctx.SelectionAfter,
            transaction.IsTypingCoalesceable);

        return Result.Ok(new DocumentEditResult(
            nextSnapshot,
            changeSet,
            undoData,
            selectionRemap));
    }

    private static Result<Unit, Diagnostic> ApplyOperation(ReducerContext ctx, EditOperation op)
    {
        return op switch
        {
            InsertTextOperation insertText => ApplyInsertText(ctx, insertText),
            DeleteTextOperation deleteText => ApplyDeleteText(ctx, deleteText),
            ReplaceTextOperation replaceText => ApplyReplaceText(ctx, replaceText),
            InsertClusterOperation insertCluster => ApplyInsertCluster(ctx, insertCluster),
            InsertInlineOperation insertInline => ApplyInsertInline(ctx, insertInline),
            DeleteInlineOperation deleteInline => ApplyDeleteInline(ctx, deleteInline),
            InsertInlinesAtCaretOperation insertAtCaret => ApplyInsertInlinesAtCaret(ctx, insertAtCaret),
            SetLyricsOperation setLyrics => ApplySetLyrics(ctx, setLyrics),
            SetIsonOperation setIson => ApplySetIson(ctx, setIson),
            UpdateComponentOperation updateComp => ApplyUpdateComponent(ctx, updateComp),
            SetParagraphStyleOperation setParaStyle => ApplySetParagraphStyle(ctx, setParaStyle),
            SetTextStyleOperation setTextStyle => ApplySetTextStyle(ctx, setTextStyle),
            SetMusicStyleOperation setMusicStyle => ApplySetMusicStyle(ctx, setMusicStyle),
            UpdateDocumentStylesOperation updateStyles => ApplyUpdateDocumentStyles(ctx, updateStyles),
            UpdatePageSettingsOperation updatePageSettings => ApplyUpdatePageSettings(ctx, updatePageSettings),
            UpdateDecorationBlockOperation updateDecoration => ApplyUpdateDecorationBlock(ctx, updateDecoration),
            SplitParagraphOperation splitPara => ApplySplitParagraph(ctx, splitPara),
            MergeParagraphOperation mergePara => ApplyMergeParagraph(ctx, mergePara),
            StartNewChantOperation startChant => ApplyStartNewChant(ctx, startChant),
            UpdateChapterBreakOperation updateChapter => ApplyUpdateChapterBreak(ctx, updateChapter),
            UpdateTocBlockOperation updateToc => ApplyUpdateTocBlock(ctx, updateToc),
            InsertBlockOperation insertBlock => ApplyInsertBlock(ctx, insertBlock),
            DeleteBlockOperation deleteBlock => ApplyDeleteBlock(ctx, deleteBlock),
            ImportAssetsOperation importAssets => ApplyImportAssets(ctx, importAssets),
            DeleteBackwardOperation delBack => ApplyDeleteBackward(ctx, delBack),
            DeleteForwardOperation delFwd => ApplyDeleteForward(ctx, delFwd),
            DeleteSelectionOperation delSel => ApplyDeleteSelection(ctx, delSel),
            _ => Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, $"Unsupported operation '{op.GetType().Name}'."),
        };
    }

    private static Result<Unit, Diagnostic> ApplyInsertText(ReducerContext ctx, InsertTextOperation op)
    {
        if (string.IsNullOrEmpty(op.Text))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "InsertText text cannot be empty.");
        }

        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        if (op.TargetTextRunId is { } targetId)
        {
            var inlineIndex = IndexOfInline(paragraph, targetId);
            if (inlineIndex < 0 || paragraph.Inlines[inlineIndex] is not TextRun textRun)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"TextRun '{targetId.Value}' not found.", targetId.Value);
            }

            var graphemeLen = GraphemeHelper.GetGraphemeLength(textRun.Text);
            if (op.GraphemeOffset < 0 || op.GraphemeOffset > graphemeLen)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, $"GraphemeOffset {op.GraphemeOffset} out of range [0..{graphemeLen}].", targetId.Value);
            }

            var updatedText = GraphemeHelper.InsertAtGrapheme(textRun.Text, op.GraphemeOffset, op.Text);
            var updatedRun = textRun with { Text = updatedText };
            var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedRun) };
            ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
            ctx.MarkBlock(paragraph.Id);
            ctx.MarkInline(updatedRun.Id);
            ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;

            var newOffset = op.GraphemeOffset + GraphemeHelper.GetGraphemeLength(op.Text);
            ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.InText(paragraph.Id, updatedRun.Id, newOffset, TextAffinity.Trailing));
            return Result.Ok();
        }

        if (op.InsertAtInlineIndex < 0 || op.InsertAtInlineIndex > paragraph.Inlines.Length)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, $"InsertAtInlineIndex {op.InsertAtInlineIndex} out of range.", op.BlockId.Value);
        }

        var styleId = op.NewTextStyleId ?? ctx.Document.Styles.DefaultTextStyleId;
        var newRun = new TextRun(InlineId.New(), op.Text, styleId);
        var nextPara = paragraph with { Inlines = paragraph.Inlines.Insert(op.InsertAtInlineIndex, newRun) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, nextPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(newRun.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(
            CaretPosition.InText(paragraph.Id, newRun.Id, GraphemeHelper.GetGraphemeLength(op.Text), TextAffinity.Trailing));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyDeleteText(ReducerContext ctx, DeleteTextOperation op)
    {
        if (op.GraphemeCount <= 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "DeleteText GraphemeCount must be positive.");
        }

        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var inlineIndex = IndexOfInline(paragraph, op.TextRunId);
        if (inlineIndex < 0 || paragraph.Inlines[inlineIndex] is not TextRun textRun)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"TextRun '{op.TextRunId.Value}' not found.", op.TextRunId.Value);
        }

        var graphemeLen = GraphemeHelper.GetGraphemeLength(textRun.Text);
        if (op.StartGrapheme < 0 || op.StartGrapheme + op.GraphemeCount > graphemeLen)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "DeleteText grapheme range is out of bounds.", op.TextRunId.Value);
        }

        var remaining = GraphemeHelper.RemoveGraphemes(textRun.Text, op.StartGrapheme, op.GraphemeCount);
        FlowParagraph updatedPara;
        if (remaining.Length == 0)
        {
            updatedPara = paragraph with { Inlines = paragraph.Inlines.RemoveAt(inlineIndex) };
            ctx.SelectionAfter = DocumentSelection.Collapsed(
                inlineIndex > 0
                    ? CaretPosition.AfterInline(paragraph.Id, updatedPara.Inlines[inlineIndex - 1].Id)
                    : CaretPosition.AtBlockStart(paragraph.Id));
        }
        else
        {
            var updatedRun = textRun with { Text = remaining };
            updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedRun) };
            ctx.SelectionAfter = DocumentSelection.Collapsed(
                CaretPosition.InText(paragraph.Id, updatedRun.Id, op.StartGrapheme, TextAffinity.Leading));
        }

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(op.TextRunId);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyReplaceText(ReducerContext ctx, ReplaceTextOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var inlineIndex = IndexOfInline(paragraph, op.TextRunId);
        if (inlineIndex < 0 || paragraph.Inlines[inlineIndex] is not TextRun textRun)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"TextRun '{op.TextRunId.Value}' not found.", op.TextRunId.Value);
        }

        var graphemeLen = GraphemeHelper.GetGraphemeLength(textRun.Text);
        if (op.StartGrapheme < 0 || op.GraphemeCount < 0 || op.StartGrapheme + op.GraphemeCount > graphemeLen)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "ReplaceText grapheme range is out of bounds.", op.TextRunId.Value);
        }

        var withoutOld = GraphemeHelper.RemoveGraphemes(textRun.Text, op.StartGrapheme, op.GraphemeCount);
        var replaced = GraphemeHelper.InsertAtGrapheme(withoutOld, op.StartGrapheme, op.ReplacementText);

        FlowParagraph updatedPara;
        if (replaced.Length == 0)
        {
            updatedPara = paragraph with { Inlines = paragraph.Inlines.RemoveAt(inlineIndex) };
            ctx.SelectionAfter = DocumentSelection.Collapsed(
                inlineIndex > 0
                    ? CaretPosition.AfterInline(paragraph.Id, updatedPara.Inlines[inlineIndex - 1].Id)
                    : CaretPosition.AtBlockStart(paragraph.Id));
        }
        else
        {
            var updatedRun = textRun with { Text = replaced };
            updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedRun) };
            var newOffset = op.StartGrapheme + GraphemeHelper.GetGraphemeLength(op.ReplacementText);
            ctx.SelectionAfter = DocumentSelection.Collapsed(
                CaretPosition.InText(paragraph.Id, updatedRun.Id, newOffset, TextAffinity.Trailing));
        }

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(op.TextRunId);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyInsertCluster(ReducerContext ctx, InsertClusterOperation op)
        => ApplyInsertInline(ctx, new InsertInlineOperation(op.BlockId, op.InsertAtInlineIndex, op.Cluster));

    private static Result<Unit, Diagnostic> ApplyInsertInline(ReducerContext ctx, InsertInlineOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        if (op.InsertAtInlineIndex < 0 || op.InsertAtInlineIndex > paragraph.Inlines.Length)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, $"InsertAtInlineIndex {op.InsertAtInlineIndex} out of range.", op.BlockId.Value);
        }

        var updatedPara = paragraph with { Inlines = paragraph.Inlines.Insert(op.InsertAtInlineIndex, op.Inline) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(op.Inline.Id);
        if (TryGetMusicSectionId(op.Inline, out var secId))
        {
            ctx.MarkSection(secId);
        }

        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AfterInline(paragraph.Id, op.Inline.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyDeleteInline(ReducerContext ctx, DeleteInlineOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var inlineIndex = IndexOfInline(paragraph, op.InlineId);
        if (inlineIndex < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Inline '{op.InlineId.Value}' not found.", op.InlineId.Value);
        }

        var removed = paragraph.Inlines[inlineIndex];
        ctx.RecordRemovedInline(removed);

        var updatedPara = paragraph with { Inlines = paragraph.Inlines.RemoveAt(inlineIndex) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(removed.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;

        ctx.SelectionAfter = DocumentSelection.Collapsed(
            inlineIndex > 0
                ? CaretPosition.AfterInline(paragraph.Id, updatedPara.Inlines[inlineIndex - 1].Id)
                : CaretPosition.AtBlockStart(paragraph.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyInsertInlinesAtCaret(ReducerContext ctx, InsertInlinesAtCaretOperation op)
    {
        if (op.Inlines.Length == 0)
        {
            return Result.Ok();
        }

        if (!TryFindParagraph(ctx.Document, op.Caret.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.Caret.BlockId.Value}' not found.", op.Caret.BlockId.Value);
        }

        var contextSectionId = ResolveSectionContext(ctx.Document, blockIndex, op.Caret);
        var inlinesToInsert = op.RemapMusicalSectionToContext && contextSectionId is not null
            ? [.. op.Inlines.Select(n => RemapNodeSection(n, contextSectionId.Value))]
            : op.Inlines;

        var newInlines = paragraph.Inlines.ToBuilder();
        var insertIndex = ResolveInsertIndex(paragraph, op.Caret);
        if (insertIndex < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, "Caret inline reference not found in paragraph.", op.Caret.BlockId.Value);
        }

        // EC08: Split TextRun when inserting mid-run
        if (op.Caret.InlineId is { } caretInlineId &&
            op.Caret.Boundary == InlineBoundary.TextOffset)
        {
            var runIdx = IndexOfInline(paragraph, caretInlineId);
            if (runIdx < 0 || paragraph.Inlines[runIdx] is not TextRun targetRun)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, $"TextRun '{caretInlineId.Value}' not found.", caretInlineId.Value);
            }

            var graphemeLen = GraphemeHelper.GetGraphemeLength(targetRun.Text);
            if (op.Caret.GraphemeOffset < 0 || op.Caret.GraphemeOffset > graphemeLen)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "Caret grapheme offset out of range.", caretInlineId.Value);
            }

            if (op.Caret.GraphemeOffset == 0)
            {
                insertIndex = runIdx;
            }
            else if (op.Caret.GraphemeOffset == graphemeLen)
            {
                insertIndex = runIdx + 1;
            }
            else
            {
                var (leftText, rightText) = GraphemeHelper.SplitAtGrapheme(targetRun.Text, op.Caret.GraphemeOffset);
                var leftRun = targetRun with { Text = leftText };
                var rightRun = new TextRun(InlineId.New(), rightText, targetRun.TextStyleId);
                newInlines[runIdx] = leftRun;
                newInlines.Insert(runIdx + 1, rightRun);
                ctx.SplitRightInlineIds[targetRun.Id] = rightRun.Id;
                ctx.MarkInline(leftRun.Id);
                ctx.MarkInline(rightRun.Id);
                insertIndex = runIdx + 1;
            }
        }

        for (var i = 0; i < inlinesToInsert.Length; i++)
        {
            var node = inlinesToInsert[i];
            newInlines.Insert(insertIndex + i, node);
            ctx.MarkInline(node.Id);
            if (TryGetMusicSectionId(node, out var secId))
            {
                ctx.MarkSection(secId);
            }
        }

        var updatedPara = paragraph with { Inlines = newInlines.ToImmutable() };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;

        var lastInserted = inlinesToInsert[^1];
        ctx.SelectionAfter = DocumentSelection.Collapsed(
            lastInserted is TextRun tr
                ? CaretPosition.InText(paragraph.Id, tr.Id, GraphemeHelper.GetGraphemeLength(tr.Text), TextAffinity.Trailing)
                : CaretPosition.AfterInline(paragraph.Id, lastInserted.Id));

        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySetLyrics(ReducerContext ctx, SetLyricsOperation op)
    {
        if (!TryFindCluster(ctx.Document, op.BlockId, op.ClusterId, out var blockIndex, out var paragraph, out var inlineIndex, out var cluster))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"NeumeCluster '{op.ClusterId.Value}' not found.", op.ClusterId.Value);
        }

        var updatedCluster = cluster with { Lyrics = op.Lyrics };
        var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedCluster) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(cluster.Id);
        ctx.MarkSection(cluster.MusicSectionId);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AfterInline(paragraph.Id, cluster.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySetIson(ReducerContext ctx, SetIsonOperation op)
    {
        if (!TryFindCluster(ctx.Document, op.BlockId, op.ClusterId, out var blockIndex, out var paragraph, out var inlineIndex, out var cluster))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"NeumeCluster '{op.ClusterId.Value}' not found.", op.ClusterId.Value);
        }

        var updatedCluster = cluster with { IsonChange = op.IsonChange };
        var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedCluster) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(cluster.Id);
        ctx.MarkSection(cluster.MusicSectionId);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AfterInline(paragraph.Id, cluster.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdateComponent(ReducerContext ctx, UpdateComponentOperation op)
    {
        if (!TryFindCluster(ctx.Document, op.BlockId, op.ClusterId, out var blockIndex, out var paragraph, out var inlineIndex, out var cluster))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"NeumeCluster '{op.ClusterId.Value}' not found.", op.ClusterId.Value);
        }

        NeumeCluster updatedCluster;
        switch (op.Kind)
        {
            case ComponentUpdateKind.Add:
                if (op.Component is null)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, "Component is required for Add.");
                }

                updatedCluster = cluster with { Components = cluster.Components.Add(op.Component) };
                break;

            case ComponentUpdateKind.Replace:
                if (op.Component is null || op.TargetComponentId is null)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, "TargetComponentId and Component are required for Replace.");
                }

                var repIdx = IndexOfComponent(cluster, op.TargetComponentId.Value);
                if (repIdx < 0)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Component '{op.TargetComponentId.Value.Value}' not found.", op.TargetComponentId.Value.Value);
                }

                updatedCluster = cluster with { Components = cluster.Components.SetItem(repIdx, op.Component) };
                break;

            case ComponentUpdateKind.Remove:
                if (op.TargetComponentId is null)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, "TargetComponentId is required for Remove.");
                }

                var remIdx = IndexOfComponent(cluster, op.TargetComponentId.Value);
                if (remIdx < 0)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Component '{op.TargetComponentId.Value.Value}' not found.", op.TargetComponentId.Value.Value);
                }

                var filteredOverrides = cluster.VisualOverrides.ComponentOverrides
                    .Where(co => co.ComponentId != op.TargetComponentId.Value)
                    .ToImmutableArray();
                updatedCluster = cluster with
                {
                    Components = cluster.Components.RemoveAt(remIdx),
                    VisualOverrides = cluster.VisualOverrides with { ComponentOverrides = filteredOverrides },
                };
                break;

            case ComponentUpdateKind.UpdateVisualOverrides:
                if (op.VisualOverrides is null)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, "VisualOverrides is required for UpdateVisualOverrides.");
                }

                updatedCluster = cluster with { VisualOverrides = op.VisualOverrides };
                break;

            default:
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, $"Unknown ComponentUpdateKind '{op.Kind}'.");
        }

        var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updatedCluster) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(cluster.Id);
        ctx.MarkSection(cluster.MusicSectionId);
        ctx.Flags |= op.Kind == ComponentUpdateKind.UpdateVisualOverrides
            ? ChangeFlags.Layout
            : ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AfterInline(paragraph.Id, cluster.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySetParagraphStyle(ReducerContext ctx, SetParagraphStyleOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var updated = paragraph with
        {
            ParagraphStyleId = op.ParagraphStyleId,
            HeadingLevel = op.UpdateHeadingLevel ? op.HeadingLevel : paragraph.HeadingLevel,
            KeepWithNext = op.KeepWithNext ?? paragraph.KeepWithNext,
            Alignment = op.UpdateAlignment ? op.Alignment : paragraph.Alignment,
        };

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updated) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkStyle(op.ParagraphStyleId);
        ctx.Flags |= ChangeFlags.Styles | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySetTextStyle(ReducerContext ctx, SetTextStyleOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var inlineIndex = IndexOfInline(paragraph, op.TextRunId);
        if (inlineIndex < 0 || paragraph.Inlines[inlineIndex] is not TextRun tr)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"TextRun '{op.TextRunId.Value}' not found.", op.TextRunId.Value);
        }

        var updated = tr with { TextStyleId = op.TextStyleId };
        var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updated) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(tr.Id);
        ctx.MarkStyle(op.TextStyleId);
        ctx.Flags |= ChangeFlags.Styles | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySetMusicStyle(ReducerContext ctx, SetMusicStyleOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var inlineIndex = IndexOfInline(paragraph, op.MusicalNodeId);
        if (inlineIndex < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Inline '{op.MusicalNodeId.Value}' not found.", op.MusicalNodeId.Value);
        }

        InlineNode updated = paragraph.Inlines[inlineIndex] switch
        {
            NeumeCluster nc => nc with
            {
                MusicStyleId = op.MusicStyleId,
                MusicFontProfileId = op.MusicFontProfileId ?? nc.MusicFontProfileId,
            },
            MartyriaNode m => m with
            {
                MusicStyleId = op.MusicStyleId,
                MusicFontProfileId = op.MusicFontProfileId ?? m.MusicFontProfileId,
            },
            _ => throw new InvalidOperationException("Handled below"),
        };

        if (paragraph.Inlines[inlineIndex] is not (NeumeCluster or MartyriaNode))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, $"Inline '{op.MusicalNodeId.Value}' is not a styled musical node.", op.MusicalNodeId.Value);
        }

        var updatedPara = paragraph with { Inlines = paragraph.Inlines.SetItem(inlineIndex, updated) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(paragraph.Id);
        ctx.MarkInline(updated.Id);
        ctx.MarkStyle(op.MusicStyleId);
        ctx.Flags |= ChangeFlags.Styles | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdateDocumentStyles(ReducerContext ctx, UpdateDocumentStylesOperation op)
    {
        ArgumentNullException.ThrowIfNull(op.Styles);
        ctx.Document = ctx.Document with { Styles = op.Styles };
        ctx.ForceFullReflow = true;
        ctx.Flags |= ChangeFlags.Styles | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdatePageSettings(ReducerContext ctx, UpdatePageSettingsOperation op)
    {
        ArgumentNullException.ThrowIfNull(op.PageSettings);
        ctx.Document = ctx.Document with { PageSettings = op.PageSettings };
        ctx.ForceFullReflow = true;
        ctx.Flags |= ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdateDecorationBlock(ReducerContext ctx, UpdateDecorationBlockOperation op)
    {
        var idx = IndexOfBlock(ctx.Document, op.BlockId);
        if (idx < 0 || ctx.Document.Blocks[idx] is not DecorationBlock decoration)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"DecorationBlock '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var updated = decoration with
        {
            WidthPt = op.WidthPt ?? decoration.WidthPt,
            HeightPt = op.HeightPt ?? decoration.HeightPt,
            Alignment = op.Alignment ?? decoration.Alignment,
            AltText = op.UpdateAltText
                ? (string.IsNullOrWhiteSpace(op.AltText) ? null : op.AltText.Trim())
                : decoration.AltText,
        };

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(idx, updated) };
        ctx.MarkBlock(updated.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplySplitParagraph(ReducerContext ctx, SplitParagraphOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var leftInlines = ImmutableArray.CreateBuilder<InlineNode>();
        var rightInlines = ImmutableArray.CreateBuilder<InlineNode>();

        if (op.SplitCaret.InlineId is null)
        {
            if (op.SplitCaret.Boundary == InlineBoundary.Before)
            {
                rightInlines.AddRange(paragraph.Inlines);
            }
            else
            {
                leftInlines.AddRange(paragraph.Inlines);
            }
        }
        else
        {
            var idx = IndexOfInline(paragraph, op.SplitCaret.InlineId.Value);
            if (idx < 0)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, $"Inline '{op.SplitCaret.InlineId.Value.Value}' not found in paragraph.", op.BlockId.Value);
            }

            for (var i = 0; i < idx; i++)
            {
                leftInlines.Add(paragraph.Inlines[i]);
            }

            var target = paragraph.Inlines[idx];
            if (target is TextRun tr && op.SplitCaret.Boundary == InlineBoundary.TextOffset)
            {
                var len = GraphemeHelper.GetGraphemeLength(tr.Text);
                if (op.SplitCaret.GraphemeOffset < 0 || op.SplitCaret.GraphemeOffset > len)
                {
                    return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "SplitCaret grapheme offset out of range.", tr.Id.Value);
                }

                if (op.SplitCaret.GraphemeOffset == 0)
                {
                    rightInlines.Add(tr);
                }
                else if (op.SplitCaret.GraphemeOffset == len)
                {
                    leftInlines.Add(tr);
                }
                else
                {
                    var (lText, rText) = GraphemeHelper.SplitAtGrapheme(tr.Text, op.SplitCaret.GraphemeOffset);
                    leftInlines.Add(tr with { Text = lText });
                    var rightRun = new TextRun(InlineId.New(), rText, tr.TextStyleId);
                    rightInlines.Add(rightRun);
                    ctx.SplitRightInlineIds[tr.Id] = rightRun.Id;
                }
            }
            else if (op.SplitCaret.Boundary == InlineBoundary.Before)
            {
                rightInlines.Add(target);
            }
            else
            {
                leftInlines.Add(target);
            }

            for (var i = idx + 1; i < paragraph.Inlines.Length; i++)
            {
                rightInlines.Add(paragraph.Inlines[i]);
            }
        }

        var leftPara = paragraph with { Inlines = leftInlines.ToImmutable() };
        var newParaId = op.NewParagraphId ?? BlockId.New();
        var rightPara = new FlowParagraph(
            newParaId,
            op.NewParagraphStyleId ?? paragraph.ParagraphStyleId,
            headingLevel: null,
            keepWithNext: false,
            inlines: rightInlines.ToImmutable(),
            alignment: paragraph.Alignment);

        var blocks = ctx.Document.Blocks.SetItem(blockIndex, leftPara).Insert(blockIndex + 1, rightPara);
        ctx.Document = ctx.Document with { Blocks = blocks };
        ctx.MarkBlock(leftPara.Id);
        ctx.MarkBlock(rightPara.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(
            rightPara.Inlines.Length > 0
                ? CaretPosition.BeforeInline(rightPara.Id, rightPara.Inlines[0].Id)
                : CaretPosition.AtBlockStart(rightPara.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyMergeParagraph(ReducerContext ctx, MergeParagraphOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.TargetParagraphId, out var targetIndex, out var targetPara))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Target FlowParagraph '{op.TargetParagraphId.Value}' not found.", op.TargetParagraphId.Value);
        }

        if (!TryFindParagraph(ctx.Document, op.SourceParagraphId, out var sourceIndex, out var sourcePara))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Source FlowParagraph '{op.SourceParagraphId.Value}' not found.", op.SourceParagraphId.Value);
        }

        if (targetIndex == sourceIndex)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditCannotMergeParagraphs, "Cannot merge a paragraph with itself.");
        }

        var mergedInlines = targetPara.Inlines.AddRange(sourcePara.Inlines);
        var updatedTarget = targetPara with { Inlines = mergedInlines };

        var caretAfter = targetPara.Inlines.Length > 0
            ? CaretPosition.AfterInline(updatedTarget.Id, targetPara.Inlines[^1].Id)
            : sourcePara.Inlines.Length > 0
                ? CaretPosition.BeforeInline(updatedTarget.Id, sourcePara.Inlines[0].Id)
                : CaretPosition.AtBlockStart(updatedTarget.Id);

        var blocks = ctx.Document.Blocks.SetItem(targetIndex, updatedTarget).RemoveAt(sourceIndex);
        ctx.Document = ctx.Document with { Blocks = blocks };
        ctx.MarkBlock(updatedTarget.Id);
        ctx.MarkBlock(sourcePara.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(caretAfter);
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyStartNewChant(ReducerContext ctx, StartNewChantOperation op)
    {
        if (!TryFindParagraph(ctx.Document, op.BlockId, out var blockIndex, out var paragraph))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"FlowParagraph '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        ctx.AddedSectionIds.Add(op.NewSection.Id);
        ctx.Document = ctx.Document with { MusicSections = ctx.Document.MusicSections.Add(op.NewSection) };
        ctx.MarkSection(op.NewSection.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;

        if (op.InsertContextNode)
        {
            var contextNode = new MusicContextNode(
                op.ContextNodeId ?? InlineId.New(),
                op.NewSection.Id,
                MusicContextChangeKind.SectionStart,
                op.NewSection.InitialPitch,
                op.NewSection.ScaleProfile,
                op.NewSection.TempoBpm,
                op.NewSection.IsonPolicy.IsEnabled && op.NewSection.IsonPolicy.InitialIsonPitch is { } p ? IsonChange.Set(p) : null);

            var insertResult = ApplyInsertInlinesAtCaret(
                ctx,
                new InsertInlinesAtCaretOperation(op.Caret, [contextNode], remapMusicalSectionToContext: false));
            if (insertResult.IsFailure)
            {
                return insertResult;
            }
        }
        else
        {
            ctx.MarkBlock(paragraph.Id);
            ctx.SelectionAfter = DocumentSelection.Collapsed(op.Caret);
        }

        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdateChapterBreak(ReducerContext ctx, UpdateChapterBreakOperation op)
    {
        var idx = IndexOfBlock(ctx.Document, op.BlockId);
        if (idx < 0 || ctx.Document.Blocks[idx] is not ChapterBreakBlock chapter)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"ChapterBreakBlock '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        var updated = chapter with
        {
            Title = op.UpdateTitle
                ? (string.IsNullOrWhiteSpace(op.Title) ? null : op.Title.Trim())
                : chapter.Title,
            PagePolicy = op.PagePolicy ?? chapter.PagePolicy,
        };

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(idx, updated) };
        ctx.MarkBlock(updated.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyUpdateTocBlock(ReducerContext ctx, UpdateTocBlockOperation op)
    {
        var idx = IndexOfBlock(ctx.Document, op.BlockId);
        if (idx < 0 || ctx.Document.Blocks[idx] is not TocBlock toc)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"TocBlock '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        string nextTitle;
        if (op.Title is not null)
        {
            if (string.IsNullOrWhiteSpace(op.Title))
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "TocBlock title cannot be empty or whitespace.", op.BlockId.Value);
            }

            nextTitle = op.Title.Trim();
        }
        else
        {
            nextTitle = toc.Title;
        }

        var updated = toc with
        {
            Title = nextTitle,
            MaxHeadingLevel = op.MaxHeadingLevel ?? toc.MaxHeadingLevel,
            IncludePageNumbers = op.IncludePageNumbers ?? toc.IncludePageNumbers,
        };

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(idx, updated) };
        ctx.MarkBlock(updated.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyInsertBlock(ReducerContext ctx, InsertBlockOperation op)
    {
        if (op.InsertAtIndex < 0 || op.InsertAtIndex > ctx.Document.Blocks.Length)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, $"InsertAtIndex {op.InsertAtIndex} out of range.");
        }

        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.Insert(op.InsertAtIndex, op.Block) };
        ctx.MarkBlock(op.Block.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AtBlockStart(op.Block.Id));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyDeleteBlock(ReducerContext ctx, DeleteBlockOperation op)
    {
        var idx = IndexOfBlock(ctx.Document, op.BlockId);
        if (idx < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Block '{op.BlockId.Value}' not found.", op.BlockId.Value);
        }

        if (ctx.Document.Blocks.Length <= 1)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditCannotDeleteLastBlock, "Cannot delete the last remaining block in a document.");
        }

        var removed = ctx.Document.Blocks[idx];
        ctx.RecordRemovedBlock(removed);

        var remaining = ctx.Document.Blocks.RemoveAt(idx);
        ctx.Document = ctx.Document with { Blocks = remaining };
        ctx.MarkBlock(removed.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;

        var nextFocus = idx < remaining.Length ? remaining[idx].Id : remaining[^1].Id;
        ctx.SelectionAfter = DocumentSelection.Collapsed(CaretPosition.AtBlockStart(nextFocus));
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyImportAssets(ReducerContext ctx, ImportAssetsOperation op)
    {
        if (op.Assets.Length == 0)
        {
            return Result.Ok();
        }

        var existingIds = ctx.Document.Assets.Select(static a => a.Id).ToHashSet();
        var updated = ctx.Document.Assets.ToBuilder();
        foreach (var asset in op.Assets)
        {
            if (existingIds.Add(asset.Id))
            {
                updated.Add(asset);
                ctx.MarkAsset(asset.Id);
            }
        }

        ctx.Document = ctx.Document with { Assets = updated.ToImmutable() };
        ctx.Flags |= ChangeFlags.Assets;
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> ApplyDeleteBackward(ReducerContext ctx, DeleteBackwardOperation op)
    {
        var caret = op.Caret;
        var blockIndex = IndexOfBlock(ctx.Document, caret.BlockId);
        if (blockIndex < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Block '{caret.BlockId.Value}' not found.", caret.BlockId.Value);
        }

        if (ctx.Document.Blocks[blockIndex] is not FlowParagraph paragraph)
        {
            return ApplyDeleteBlock(ctx, new DeleteBlockOperation(caret.BlockId));
        }

        // Case A: Caret is inside a TextRun at GraphemeOffset > 0 (EC02)
        if (caret.InlineId is { } inlineId && caret.Boundary == InlineBoundary.TextOffset && caret.GraphemeOffset > 0)
        {
            var runIdx = IndexOfInline(paragraph, inlineId);
            if (runIdx < 0 || paragraph.Inlines[runIdx] is not TextRun tr)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, $"TextRun '{inlineId.Value}' not found.", inlineId.Value);
            }

            return ApplyDeleteText(ctx, new DeleteTextOperation(paragraph.Id, tr.Id, caret.GraphemeOffset - 1, 1));
        }

        // Determine index of inline immediately before the caret
        var prevInlineIdx = ResolvePreviousInlineIndex(paragraph, caret);
        if (prevInlineIdx == int.MinValue)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, "Caret inline reference not found.", caret.BlockId.Value);
        }

        if (prevInlineIdx >= 0)
        {
            var prevInline = paragraph.Inlines[prevInlineIdx];
            if (prevInline is TextRun prevRun)
            {
                var len = GraphemeHelper.GetGraphemeLength(prevRun.Text);
                if (len > 0)
                {
                    return ApplyDeleteText(ctx, new DeleteTextOperation(paragraph.Id, prevRun.Id, len - 1, 1));
                }
            }

            // EC01: Backspace immediately after NeumeCluster (or other atomic inline) deletes entire node
            return ApplyDeleteInline(ctx, new DeleteInlineOperation(paragraph.Id, prevInline.Id));
        }

        // At start of paragraph: inspect preceding block (EC03 / EC04)
        if (blockIndex == 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "Nothing before the start of the first block to delete.");
        }

        var prevBlock = ctx.Document.Blocks[blockIndex - 1];
        if (prevBlock is FlowParagraph prevPara)
        {
            // EC03: Merge with preceding paragraph
            return ApplyMergeParagraph(ctx, new MergeParagraphOperation(prevPara.Id, paragraph.Id));
        }

        if (prevBlock is PageBreakBlock or DecorationBlock or ChapterBreakBlock or TocBlock)
        {
            // EC04: Delete preceding non-paragraph block while keeping current paragraph intact
            var blockToKeepId = paragraph.Id;
            var delResult = ApplyDeleteBlock(ctx, new DeleteBlockOperation(prevBlock.Id));
            if (delResult.IsSuccess)
            {
                ctx.SelectionAfter = DocumentSelection.Collapsed(
                    paragraph.Inlines.Length > 0
                        ? CaretPosition.BeforeInline(blockToKeepId, paragraph.Inlines[0].Id)
                        : CaretPosition.AtBlockStart(blockToKeepId));
            }

            return delResult;
        }

        return Result.Fail<Unit>(DiagnosticCodes.EditInvalidTargetType, $"Cannot backspace into block '{prevBlock.Id.Value}'.");
    }

    private static Result<Unit, Diagnostic> ApplyDeleteForward(ReducerContext ctx, DeleteForwardOperation op)
    {
        var caret = op.Caret;
        var blockIndex = IndexOfBlock(ctx.Document, caret.BlockId);
        if (blockIndex < 0)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditTargetNotFound, $"Block '{caret.BlockId.Value}' not found.", caret.BlockId.Value);
        }

        if (ctx.Document.Blocks[blockIndex] is not FlowParagraph paragraph)
        {
            return ApplyDeleteBlock(ctx, new DeleteBlockOperation(caret.BlockId));
        }

        if (caret.InlineId is { } inlineId && caret.Boundary == InlineBoundary.TextOffset)
        {
            var runIdx = IndexOfInline(paragraph, inlineId);
            if (runIdx < 0 || paragraph.Inlines[runIdx] is not TextRun tr)
            {
                return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, $"TextRun '{inlineId.Value}' not found.", inlineId.Value);
            }

            var len = GraphemeHelper.GetGraphemeLength(tr.Text);
            if (caret.GraphemeOffset < len)
            {
                return ApplyDeleteText(ctx, new DeleteTextOperation(paragraph.Id, tr.Id, caret.GraphemeOffset, 1));
            }
        }

        var nextInlineIdx = ResolveNextInlineIndex(paragraph, caret);
        if (nextInlineIdx == int.MinValue)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, "Caret inline reference not found.", caret.BlockId.Value);
        }

        if (nextInlineIdx >= 0 && nextInlineIdx < paragraph.Inlines.Length)
        {
            var nextInline = paragraph.Inlines[nextInlineIdx];
            if (nextInline is TextRun nextRun && GraphemeHelper.GetGraphemeLength(nextRun.Text) > 0)
            {
                return ApplyDeleteText(ctx, new DeleteTextOperation(paragraph.Id, nextRun.Id, 0, 1));
            }

            // EC05: Delete at end of TextRun followed by NeumeCluster deletes entire NeumeCluster
            return ApplyDeleteInline(ctx, new DeleteInlineOperation(paragraph.Id, nextInline.Id));
        }

        // At end of paragraph: merge with next paragraph or delete next non-paragraph block
        if (blockIndex >= ctx.Document.Blocks.Length - 1)
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidRange, "Nothing after the end of the last block to delete.");
        }

        var nextBlock = ctx.Document.Blocks[blockIndex + 1];
        if (nextBlock is FlowParagraph nextPara)
        {
            return ApplyMergeParagraph(ctx, new MergeParagraphOperation(paragraph.Id, nextPara.Id));
        }

        var currentParaId = paragraph.Id;
        var delResult = ApplyDeleteBlock(ctx, new DeleteBlockOperation(nextBlock.Id));
        if (delResult.IsSuccess)
        {
            ctx.SelectionAfter = DocumentSelection.Collapsed(
                paragraph.Inlines.Length > 0
                    ? CaretPosition.AfterInline(currentParaId, paragraph.Inlines[^1].Id)
                    : CaretPosition.AtBlockStart(currentParaId));
        }

        return delResult;
    }

    private static Result<Unit, Diagnostic> ApplyDeleteSelection(ReducerContext ctx, DeleteSelectionOperation op)
    {
        var selection = op.Selection;
        if (selection.IsCollapsed)
        {
            return Result.Ok();
        }

        var doc = ctx.Document;
        if (!TryGetCaretOrderKey(doc, selection.Anchor, out var anchorKey) ||
            !TryGetCaretOrderKey(doc, selection.Active, out var activeKey))
        {
            return Result.Fail<Unit>(DiagnosticCodes.EditInvalidCaret, "Selection endpoints could not be resolved in document.");
        }

        var (startCaret, endCaret) = anchorKey.CompareTo(activeKey) <= 0
            ? (selection.Anchor, selection.Active)
            : (selection.Active, selection.Anchor);

        var startBlockIdx = IndexOfBlock(doc, startCaret.BlockId);
        var endBlockIdx = IndexOfBlock(doc, endCaret.BlockId);

        // Single-block selection
        if (startBlockIdx == endBlockIdx)
        {
            if (doc.Blocks[startBlockIdx] is not FlowParagraph singlePara)
            {
                return ApplyDeleteBlock(ctx, new DeleteBlockOperation(startCaret.BlockId));
            }

            return DeleteRangeWithinSingleParagraph(ctx, startBlockIdx, singlePara, startCaret, endCaret);
        }

        // Multi-block selection (EC06, EC07)
        var startBlock = doc.Blocks[startBlockIdx];
        var endBlock = doc.Blocks[endBlockIdx];

        ImmutableArray<InlineNode> startPrefix = ImmutableArray<InlineNode>.Empty;
        if (startBlock is FlowParagraph startPara)
        {
            var split = ExtractPrefixInlines(ctx, startPara, startCaret);
            if (split.IsFailure)
            {
                return Result.Fail<Unit>(split.Error);
            }

            startPrefix = split.Value.KeptPrefix;
            foreach (var removed in split.Value.RemovedInlines)
            {
                ctx.RecordRemovedInline(removed);
            }
        }
        else
        {
            ctx.RecordRemovedBlock(startBlock);
        }

        for (var i = startBlockIdx + 1; i < endBlockIdx; i++)
        {
            ctx.RecordRemovedBlock(doc.Blocks[i]);
            ctx.MarkBlock(doc.Blocks[i].Id);
        }

        ImmutableArray<InlineNode> endSuffix = ImmutableArray<InlineNode>.Empty;
        if (endBlock is FlowParagraph endPara)
        {
            ctx.MarkBlock(endPara.Id);
            var split = ExtractSuffixInlines(ctx, endPara, endCaret);
            if (split.IsFailure)
            {
                return Result.Fail<Unit>(split.Error);
            }

            endSuffix = split.Value.KeptSuffix;
            foreach (var removed in split.Value.RemovedInlines)
            {
                ctx.RecordRemovedInline(removed);
            }
        }
        else
        {
            ctx.RecordRemovedBlock(endBlock);
        }

        var newBlocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        for (var i = 0; i < startBlockIdx; i++)
        {
            newBlocks.Add(doc.Blocks[i]);
        }

        CaretPosition newCaret;
        if (startBlock is FlowParagraph sp)
        {
            var merged = sp with { Inlines = startPrefix.AddRange(endSuffix) };
            newBlocks.Add(merged);
            ctx.MarkBlock(merged.Id);
            newCaret = startPrefix.Length > 0
                ? CaretPosition.AfterInline(merged.Id, startPrefix[^1].Id)
                : endSuffix.Length > 0
                    ? CaretPosition.BeforeInline(merged.Id, endSuffix[0].Id)
                    : CaretPosition.AtBlockStart(merged.Id);
        }
        else if (endBlock is FlowParagraph ep)
        {
            var updatedEnd = ep with { Inlines = endSuffix };
            newBlocks.Add(updatedEnd);
            ctx.MarkBlock(updatedEnd.Id);
            newCaret = endSuffix.Length > 0
                ? CaretPosition.BeforeInline(updatedEnd.Id, endSuffix[0].Id)
                : CaretPosition.AtBlockStart(updatedEnd.Id);
        }
        else
        {
            var fallbackPara = new FlowParagraph(BlockId.New(), doc.Styles.DefaultParagraphStyleId);
            newBlocks.Add(fallbackPara);
            ctx.MarkBlock(fallbackPara.Id);
            newCaret = CaretPosition.AtBlockStart(fallbackPara.Id);
        }

        for (var i = endBlockIdx + 1; i < doc.Blocks.Length; i++)
        {
            newBlocks.Add(doc.Blocks[i]);
        }

        ctx.Document = doc with { Blocks = newBlocks.ToImmutable() };
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(newCaret);
        return Result.Ok();
    }

    private static Result<Unit, Diagnostic> DeleteRangeWithinSingleParagraph(
        ReducerContext ctx,
        int blockIndex,
        FlowParagraph para,
        CaretPosition startCaret,
        CaretPosition endCaret)
    {
        var prefix = ExtractPrefixInlines(ctx, para, startCaret);
        if (prefix.IsFailure)
        {
            return Result.Fail<Unit>(prefix.Error);
        }

        var suffix = ExtractSuffixInlines(ctx, para, endCaret);
        if (suffix.IsFailure)
        {
            return Result.Fail<Unit>(suffix.Error);
        }

        // Special case: both carets are inside the exact same TextRun
        if (startCaret.InlineId is { } sId &&
            endCaret.InlineId is { } eId &&
            sId == eId &&
            startCaret.Boundary == InlineBoundary.TextOffset &&
            endCaret.Boundary == InlineBoundary.TextOffset)
        {
            var runIdx = IndexOfInline(para, sId);
            var tr = (TextRun)para.Inlines[runIdx];
            var count = endCaret.GraphemeOffset - startCaret.GraphemeOffset;
            if (count > 0)
            {
                return ApplyDeleteText(ctx, new DeleteTextOperation(para.Id, tr.Id, startCaret.GraphemeOffset, count));
            }

            return Result.Ok();
        }

        var startPos = ResolveInlineOffset(para, startCaret);
        var endPos = ResolveInlineOffset(para, endCaret);
        for (var i = startPos.InlineIndex; i <= Math.Min(endPos.InlineIndex, para.Inlines.Length - 1); i++)
        {
            if (i < 0)
            {
                continue;
            }

            if (i == startPos.InlineIndex && startCaret.Boundary == InlineBoundary.After)
            {
                continue;
            }

            if (i == endPos.InlineIndex && endCaret.Boundary == InlineBoundary.Before)
            {
                continue;
            }

            ctx.RecordRemovedInline(para.Inlines[i]);
        }

        var updatedPara = para with { Inlines = prefix.Value.KeptPrefix.AddRange(suffix.Value.KeptSuffix) };
        ctx.Document = ctx.Document with { Blocks = ctx.Document.Blocks.SetItem(blockIndex, updatedPara) };
        ctx.MarkBlock(para.Id);
        ctx.Flags |= ChangeFlags.Semantic | ChangeFlags.Layout;
        ctx.SelectionAfter = DocumentSelection.Collapsed(
            prefix.Value.KeptPrefix.Length > 0
                ? CaretPosition.AfterInline(para.Id, prefix.Value.KeptPrefix[^1].Id)
                : suffix.Value.KeptSuffix.Length > 0
                    ? CaretPosition.BeforeInline(para.Id, suffix.Value.KeptSuffix[0].Id)
                    : CaretPosition.AtBlockStart(para.Id));
        return Result.Ok();
    }

    private static Result<(ImmutableArray<InlineNode> KeptPrefix, ImmutableArray<InlineNode> RemovedInlines), Diagnostic> ExtractPrefixInlines(
        ReducerContext ctx,
        FlowParagraph para,
        CaretPosition caret)
    {
        var kept = ImmutableArray.CreateBuilder<InlineNode>();
        var removed = ImmutableArray.CreateBuilder<InlineNode>();

        if (caret.InlineId is null)
        {
            if (caret.Boundary == InlineBoundary.Before)
            {
                removed.AddRange(para.Inlines);
                return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
            }

            kept.AddRange(para.Inlines);
            return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        if (idx < 0)
        {
            return Result.Fail<(ImmutableArray<InlineNode>, ImmutableArray<InlineNode>)>(
                DiagnosticCodes.EditInvalidCaret,
                $"Inline '{caret.InlineId.Value.Value}' not found.",
                para.Id.Value);
        }

        for (var i = 0; i < idx; i++)
        {
            kept.Add(para.Inlines[i]);
        }

        var target = para.Inlines[idx];
        if (target is TextRun tr && caret.Boundary == InlineBoundary.TextOffset)
        {
            var len = GraphemeHelper.GetGraphemeLength(tr.Text);
            if (caret.GraphemeOffset < 0 || caret.GraphemeOffset > len)
            {
                return Result.Fail<(ImmutableArray<InlineNode>, ImmutableArray<InlineNode>)>(
                    DiagnosticCodes.EditInvalidRange,
                    "GraphemeOffset out of range.",
                    tr.Id.Value);
            }

            if (caret.GraphemeOffset > 0)
            {
                var (leftText, _) = GraphemeHelper.SplitAtGrapheme(tr.Text, caret.GraphemeOffset);
                kept.Add(tr with { Text = leftText });
            }
        }
        else if (caret.Boundary == InlineBoundary.After)
        {
            kept.Add(target);
        }
        else
        {
            removed.Add(target);
        }

        for (var i = idx + 1; i < para.Inlines.Length; i++)
        {
            removed.Add(para.Inlines[i]);
        }

        return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
    }

    private static Result<(ImmutableArray<InlineNode> KeptSuffix, ImmutableArray<InlineNode> RemovedInlines), Diagnostic> ExtractSuffixInlines(
        ReducerContext ctx,
        FlowParagraph para,
        CaretPosition caret)
    {
        var kept = ImmutableArray.CreateBuilder<InlineNode>();
        var removed = ImmutableArray.CreateBuilder<InlineNode>();

        if (caret.InlineId is null)
        {
            if (caret.Boundary == InlineBoundary.Before)
            {
                kept.AddRange(para.Inlines);
                return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
            }

            removed.AddRange(para.Inlines);
            return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        if (idx < 0)
        {
            return Result.Fail<(ImmutableArray<InlineNode>, ImmutableArray<InlineNode>)>(
                DiagnosticCodes.EditInvalidCaret,
                $"Inline '{caret.InlineId.Value.Value}' not found.",
                para.Id.Value);
        }

        for (var i = 0; i < idx; i++)
        {
            removed.Add(para.Inlines[i]);
        }

        var target = para.Inlines[idx];
        if (target is TextRun tr && caret.Boundary == InlineBoundary.TextOffset)
        {
            var len = GraphemeHelper.GetGraphemeLength(tr.Text);
            if (caret.GraphemeOffset < 0 || caret.GraphemeOffset > len)
            {
                return Result.Fail<(ImmutableArray<InlineNode>, ImmutableArray<InlineNode>)>(
                    DiagnosticCodes.EditInvalidRange,
                    "GraphemeOffset out of range.",
                    tr.Id.Value);
            }

            if (caret.GraphemeOffset < len)
            {
                var (_, rightText) = GraphemeHelper.SplitAtGrapheme(tr.Text, caret.GraphemeOffset);
                var rightRun = new TextRun(InlineId.New(), rightText, tr.TextStyleId);
                kept.Add(rightRun);
                ctx.SplitRightInlineIds[tr.Id] = rightRun.Id;
            }
        }
        else if (caret.Boundary == InlineBoundary.Before)
        {
            kept.Add(target);
        }
        else
        {
            removed.Add(target);
        }

        for (var i = idx + 1; i < para.Inlines.Length; i++)
        {
            kept.Add(para.Inlines[i]);
        }

        return Result.Ok((kept.ToImmutable(), removed.ToImmutable()));
    }

    private static void CleanupSectionsEmptiedByDeletions(ReducerContext ctx)
    {
        if (ctx.SectionsPotentiallyEmptied.Count == 0)
        {
            return;
        }

        var referencedSections = new HashSet<MusicSectionId>();
        foreach (var block in ctx.Document.Blocks)
        {
            if (block is FlowParagraph p)
            {
                foreach (var inline in p.Inlines)
                {
                    if (TryGetMusicSectionId(inline, out var secId))
                    {
                        referencedSections.Add(secId);
                    }
                }
            }
        }

        var sectionsToRemove = new HashSet<MusicSectionId>();
        foreach (var secId in ctx.SectionsPotentiallyEmptied)
        {
            if (!ctx.AddedSectionIds.Contains(secId) && !referencedSections.Contains(secId))
            {
                sectionsToRemove.Add(secId);
            }
        }

        if (sectionsToRemove.Count > 0 && ctx.Document.MusicSections.Length > sectionsToRemove.Count)
        {
            ctx.Document = ctx.Document with
            {
                MusicSections = [.. ctx.Document.MusicSections.Where(s => !sectionsToRemove.Contains(s.Id))],
            };
            foreach (var removed in sectionsToRemove)
            {
                ctx.MarkSection(removed);
            }
        }
    }

    private static MusicSectionId? ResolveSectionContext(BookDocument doc, int blockIndex, CaretPosition caret)
    {
        if (doc.Blocks[blockIndex] is FlowParagraph p && p.Inlines.Length > 0)
        {
            var insertIdx = ResolveInsertIndex(p, caret);
            for (var i = Math.Min(insertIdx - 1, p.Inlines.Length - 1); i >= 0; i--)
            {
                if (TryGetMusicSectionId(p.Inlines[i], out var sec))
                {
                    return sec;
                }
            }
        }

        for (var b = blockIndex - 1; b >= 0; b--)
        {
            if (doc.Blocks[b] is FlowParagraph prevP)
            {
                for (var i = prevP.Inlines.Length - 1; i >= 0; i--)
                {
                    if (TryGetMusicSectionId(prevP.Inlines[i], out var sec))
                    {
                        return sec;
                    }
                }
            }
        }

        return doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : null;
    }

    private static InlineNode RemapNodeSection(InlineNode node, MusicSectionId targetSectionId)
        => node switch
        {
            NeumeCluster nc => nc with { MusicSectionId = targetSectionId },
            MartyriaNode m => m with { MusicSectionId = targetSectionId },
            MusicContextNode mc => mc with { MusicSectionId = targetSectionId },
            _ => node,
        };

    private static bool TryGetMusicSectionId(InlineNode node, out MusicSectionId sectionId)
    {
        switch (node)
        {
            case NeumeCluster nc:
                sectionId = nc.MusicSectionId;
                return true;
            case MartyriaNode m:
                sectionId = m.MusicSectionId;
                return true;
            case MusicContextNode mc:
                sectionId = mc.MusicSectionId;
                return true;
            default:
                sectionId = default;
                return false;
        }
    }

    private static int ResolveInsertIndex(FlowParagraph para, CaretPosition caret)
    {
        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.Before ? 0 : para.Inlines.Length;
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        if (idx < 0)
        {
            return -1;
        }

        return caret.Boundary == InlineBoundary.Before ? idx : idx + 1;
    }

    private static int ResolvePreviousInlineIndex(FlowParagraph para, CaretPosition caret)
    {
        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.Before ? -1 : para.Inlines.Length - 1;
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        if (idx < 0)
        {
            return int.MinValue;
        }

        return caret.Boundary == InlineBoundary.After ? idx : idx - 1;
    }

    private static int ResolveNextInlineIndex(FlowParagraph para, CaretPosition caret)
    {
        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.Before ? 0 : para.Inlines.Length;
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        if (idx < 0)
        {
            return int.MinValue;
        }

        return caret.Boundary == InlineBoundary.Before ? idx : idx + 1;
    }

    private static (int InlineIndex, int GraphemeOffset) ResolveInlineOffset(FlowParagraph para, CaretPosition caret)
    {
        if (caret.InlineId is null)
        {
            return caret.Boundary == InlineBoundary.Before ? (-1, 0) : (para.Inlines.Length, 0);
        }

        var idx = IndexOfInline(para, caret.InlineId.Value);
        return (idx, caret.GraphemeOffset);
    }

    private static bool TryGetCaretOrderKey(BookDocument doc, CaretPosition caret, out (int Block, int Inline, int BoundaryOrder, int Grapheme) key)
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

    private static bool TryFindParagraph(BookDocument doc, BlockId blockId, out int index, out FlowParagraph paragraph)
    {
        index = IndexOfBlock(doc, blockId);
        if (index >= 0 && doc.Blocks[index] is FlowParagraph fp)
        {
            paragraph = fp;
            return true;
        }

        paragraph = null!;
        return false;
    }

    private static bool TryFindCluster(
        BookDocument doc,
        BlockId blockId,
        InlineId clusterId,
        out int blockIndex,
        out FlowParagraph paragraph,
        out int inlineIndex,
        out NeumeCluster cluster)
    {
        if (TryFindParagraph(doc, blockId, out blockIndex, out paragraph))
        {
            inlineIndex = IndexOfInline(paragraph, clusterId);
            if (inlineIndex >= 0 && paragraph.Inlines[inlineIndex] is NeumeCluster nc)
            {
                cluster = nc;
                return true;
            }
        }

        inlineIndex = -1;
        cluster = null!;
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

    private static int IndexOfComponent(NeumeCluster cluster, ComponentId componentId)
    {
        for (var i = 0; i < cluster.Components.Length; i++)
        {
            if (cluster.Components[i].Id == componentId)
            {
                return i;
            }
        }

        return -1;
    }

    private sealed class ReducerContext
    {
        private readonly BookDocument _initialDocument;
        private readonly HashSet<BlockId> _affectedBlocks = [];
        private readonly HashSet<InlineId> _affectedInlines = [];
        private readonly HashSet<MusicSectionId> _affectedSections = [];
        private readonly HashSet<StyleId> _affectedStyles = [];
        private readonly HashSet<AssetId> _affectedAssets = [];

        public ReducerContext(BookDocument initialDocument, DocumentSelection selectionBefore)
        {
            _initialDocument = initialDocument;
            Document = initialDocument;
            SelectionAfter = selectionBefore;
        }

        public BookDocument Document { get; set; }

        public DocumentSelection SelectionAfter { get; set; }

        public ChangeFlags Flags { get; set; }

        public bool ForceFullReflow { get; set; }

        public HashSet<MusicSectionId> SectionsPotentiallyEmptied { get; } = [];

        public HashSet<MusicSectionId> AddedSectionIds { get; } = [];

        public Dictionary<InlineId, InlineId> SplitRightInlineIds { get; } = [];

        public void MarkBlock(BlockId id) => _affectedBlocks.Add(id);

        public void MarkInline(InlineId id) => _affectedInlines.Add(id);

        public void MarkSection(MusicSectionId id) => _affectedSections.Add(id);

        public void MarkStyle(StyleId id) => _affectedStyles.Add(id);

        public void MarkAsset(AssetId id) => _affectedAssets.Add(id);

        public void RecordRemovedInline(InlineNode inline)
        {
            MarkInline(inline.Id);
            if (TryGetMusicSectionId(inline, out var secId))
            {
                SectionsPotentiallyEmptied.Add(secId);
                MarkSection(secId);
            }
        }

        public void RecordRemovedBlock(DocumentBlock block)
        {
            MarkBlock(block.Id);
            if (block is FlowParagraph p)
            {
                foreach (var inline in p.Inlines)
                {
                    RecordRemovedInline(inline);
                }
            }
        }

        public ChangeSet BuildChangeSet(DocumentRevision baseRevision)
        {
            var orderedBlocks = BuildOrderedAffectedBlocks();
            var reflowRange = ForceFullReflow || orderedBlocks.IsEmpty
                ? ReflowRange.Full
                : new ReflowRange(orderedBlocks[0], orderedBlocks[^1], false);

            return new ChangeSet(
                Flags,
                reflowRange,
                orderedBlocks,
                [.. _affectedInlines],
                [.. _affectedSections],
                [.. _affectedStyles],
                [.. _affectedAssets],
                baseRevision);
        }

        private ImmutableArray<BlockId> BuildOrderedAffectedBlocks()
        {
            if (_affectedBlocks.Count == 0)
            {
                return ImmutableArray<BlockId>.Empty;
            }

            var newIndexById = new Dictionary<BlockId, int>(Document.Blocks.Length);
            for (var i = 0; i < Document.Blocks.Length; i++)
            {
                newIndexById[Document.Blocks[i].Id] = i;
            }

            var oldIndexById = new Dictionary<BlockId, int>(_initialDocument.Blocks.Length);
            for (var i = 0; i < _initialDocument.Blocks.Length; i++)
            {
                oldIndexById[_initialDocument.Blocks[i].Id] = i;
            }

            var ordered = _affectedBlocks.ToArray();
            Array.Sort(ordered, (a, b) =>
            {
                var newA = newIndexById.TryGetValue(a, out var na) ? na : -1;
                var newB = newIndexById.TryGetValue(b, out var nb) ? nb : -1;
                var oldA = oldIndexById.TryGetValue(a, out var oa) ? oa : -1;
                var oldB = oldIndexById.TryGetValue(b, out var ob) ? ob : -1;

                var primaryA = newA >= 0 ? newA : (oldA >= 0 ? oldA : int.MaxValue);
                var primaryB = newB >= 0 ? newB : (oldB >= 0 ? oldB : int.MaxValue);
                var cmp = primaryA.CompareTo(primaryB);
                if (cmp != 0)
                {
                    return cmp;
                }

                var secondaryA = oldA >= 0 ? oldA : int.MaxValue;
                var secondaryB = oldB >= 0 ? oldB : int.MaxValue;
                cmp = secondaryA.CompareTo(secondaryB);
                return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Value, b.Value);
            });

            return [.. ordered];
        }
    }
}
