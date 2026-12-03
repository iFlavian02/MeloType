using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Editing;

public enum LyricsNavigationOutcome
{
    Moved = 0,
    ReachedEndOfSection = 1,
    NoClusterInSection = 2,
}

public sealed record LyricsNavigationResult(
    LyricsNavigationOutcome Outcome,
    CaretPosition Caret,
    bool SectionEndIndicatorVisible);

public sealed class EditorSession : IDisposable
{
    private readonly NotationCatalog _catalog;
    private readonly UndoRedoHistory _history;
    private CancellationTokenSource? _activeLayoutCts;

    public EditorSession(
        BookDocument initialDocument,
        NotationCatalog catalog,
        UndoHistoryOptions? undoOptions = null,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(initialDocument);
        ArgumentNullException.ThrowIfNull(catalog);

        _catalog = catalog;
        _history = new UndoRedoHistory(undoOptions, clock);
        CurrentSnapshot = DocumentSnapshot.CreateInitial(initialDocument);

        var firstBlockId = initialDocument.Blocks.Length > 0
            ? initialDocument.Blocks[0].Id
            : BlockId.New();
        Selection = DocumentSelection.Collapsed(
            CaretNavigator.Normalize(initialDocument, CaretPosition.AtBlockStart(firstBlockId)));
        ActiveMode = EditorMode.Neume;
    }

    public DocumentSnapshot CurrentSnapshot { get; private set; }

    public DocumentSelection Selection { get; private set; }

    public EditorMode ActiveMode { get; private set; }

    public EditorMode Mode => ActiveMode;

    public CaretPosition Caret => Selection.Active;

    public DocumentRevision DocumentRevision => CurrentSnapshot.Revision;

    public string PreeditText { get; private set; } = string.Empty;

    public int? PreeditCursorOffset { get; private set; }

    public bool IsComposing => !string.IsNullOrEmpty(PreeditText);

    public UndoRedoHistory History => _history;

    public bool IsEndOfSectionIndicatorVisible { get; private set; }

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    public event EventHandler<DocumentSnapshot>? SnapshotChanged;

    public event EventHandler? StateChanged;

    /// <summary>
    /// Switches the active editing mode without modifying the document or creating an Undo entry (EC13).
    /// </summary>
    public void SwitchMode(EditorMode mode)
    {
        var preeditCleared = ClearPreeditCore();
        if (ActiveMode == mode)
        {
            if (preeditCleared)
            {
                StateChanged?.Invoke(this, EventArgs.Empty);
            }

            return;
        }

        ActiveMode = mode;
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Moves the caret without modifying the document or creating an Undo entry.
    /// </summary>
    public void MoveCaret(CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(caret);
        ClearPreeditCore();
        Selection = DocumentSelection.Collapsed(CaretNavigator.Normalize(CurrentSnapshot.Document, caret));
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetSelection(DocumentSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ClearPreeditCore();
        Selection = CaretNavigator.NormalizeSelection(CurrentSnapshot.Document, selection);
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void HandleClick(CaretPosition caret) => MoveCaret(caret);

    public void MoveCaretLeft(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveLeft(CurrentSnapshot.Document, Selection.Active);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void MoveCaretRight(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveRight(CurrentSnapshot.Document, Selection.Active);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void MoveCaretHome(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveToParagraphStart(CurrentSnapshot.Document, Selection.Active);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void MoveCaretEnd(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveToParagraphEnd(CurrentSnapshot.Document, Selection.Active);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void MoveCaretToDocumentStart(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveToDocumentStart(CurrentSnapshot.Document);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void MoveCaretToDocumentEnd(bool extendSelection = false)
    {
        ClearPreeditCore();
        var nextActive = CaretNavigator.MoveToDocumentEnd(CurrentSnapshot.Document);
        UpdateNavigationSelection(nextActive, extendSelection);
    }

    public void SetCaretFromUtf16Offset(
        BlockId blockId,
        InlineId textRunId,
        int utf16Offset,
        TextAffinity affinity = TextAffinity.Leading)
    {
        var caret = CaretNavigator.FromUtf16Offset(CurrentSnapshot.Document, blockId, textRunId, utf16Offset, affinity);
        MoveCaret(caret);
    }

    public void CollapseSelection(bool toActive = true)
    {
        ClearPreeditCore();
        var target = toActive ? Selection.Active : Selection.Anchor;
        Selection = DocumentSelection.Collapsed(CaretNavigator.Normalize(CurrentSnapshot.Document, target));
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetPreeditText(string? preeditText, int? cursorOffset = null)
    {
        var normalized = preeditText ?? string.Empty;
        if (string.Equals(PreeditText, normalized, StringComparison.Ordinal) && PreeditCursorOffset == cursorOffset)
        {
            return;
        }

        PreeditText = normalized;
        PreeditCursorOffset = string.IsNullOrEmpty(normalized) ? null : cursorOffset;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearPreedit()
    {
        if (ClearPreeditCore())
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string GetSurroundingTextForIme(out int caretUtf16Offset)
    {
        caretUtf16Offset = 0;
        var doc = CurrentSnapshot.Document;
        var caret = CaretNavigator.Normalize(doc, Selection.Active);

        FlowParagraph? paragraph = null;
        foreach (var block in doc.Blocks)
        {
            if (block.Id == caret.BlockId && block is FlowParagraph fp)
            {
                paragraph = fp;
                break;
            }
        }

        if (paragraph is null)
        {
            return string.Empty;
        }

        if (ActiveMode == EditorMode.Lyrics)
        {
            if (caret.InlineId is { } inlineId)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline.Id == inlineId && inline is NeumeCluster cluster)
                    {
                        var lyrics = cluster.Lyrics?.Text ?? string.Empty;
                        caretUtf16Offset = lyrics.Length;
                        return lyrics;
                    }
                }
            }

            return string.Empty;
        }

        if (ActiveMode == EditorMode.FreeText)
        {
            TextRun? targetRun = null;
            var graphemeOffset = 0;

            if (caret.InlineId is { } inlineId)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline.Id == inlineId && inline is TextRun tr)
                    {
                        targetRun = tr;
                        var len = GraphemeHelper.GetGraphemeLength(tr.Text);
                        graphemeOffset = caret.Boundary switch
                        {
                            InlineBoundary.Before => 0,
                            InlineBoundary.After => len,
                            _ => Math.Clamp(caret.GraphemeOffset, 0, len),
                        };
                        break;
                    }
                }
            }
            else if (paragraph.Inlines.Length > 0)
            {
                if (caret.Boundary == InlineBoundary.After && paragraph.Inlines[^1] is TextRun lastRun)
                {
                    targetRun = lastRun;
                    graphemeOffset = GraphemeHelper.GetGraphemeLength(lastRun.Text);
                }
                else if (caret.Boundary == InlineBoundary.Before && paragraph.Inlines[0] is TextRun firstRun)
                {
                    targetRun = firstRun;
                    graphemeOffset = 0;
                }
            }

            if (targetRun is not null)
            {
                caretUtf16Offset = GraphemeHelper.GraphemeToUtf16Index(targetRun.Text, graphemeOffset);
                return targetRun.Text;
            }
        }

        return string.Empty;
    }

    public Result<DocumentEditResult, Diagnostic> DeleteBackward()
    {
        ClearPreeditCore();
        if (!Selection.IsCollapsed)
        {
            return ApplyTransaction(new EditTransaction(
                "Delete Selection",
                [new DeleteSelectionOperation(Selection)],
                Selection));
        }

        return ApplyTransaction(new EditTransaction(
            "Delete Backward",
            [new DeleteBackwardOperation(Caret)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> DeleteForward()
    {
        ClearPreeditCore();
        if (!Selection.IsCollapsed)
        {
            return ApplyTransaction(new EditTransaction(
                "Delete Selection",
                [new DeleteSelectionOperation(Selection)],
                Selection));
        }

        return ApplyTransaction(new EditTransaction(
            "Delete Forward",
            [new DeleteForwardOperation(Caret)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> InsertText(string text, string? coalesceKey = null)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditInvalidRange,
                "Inserted text cannot be empty.");
        }

        ClearPreeditCore();
        var typedGraphemes = GraphemeHelper.GetGraphemeLength(text);

        if (!Selection.IsCollapsed)
        {
            if (Selection.Anchor.BlockId == Selection.Active.BlockId &&
                Selection.Anchor.InlineId is { } anchorInlineId &&
                Selection.Active.InlineId is { } activeInlineId &&
                anchorInlineId == activeInlineId &&
                Selection.Anchor.Boundary == InlineBoundary.TextOffset &&
                Selection.Active.Boundary == InlineBoundary.TextOffset)
            {
                var start = Math.Min(Selection.Anchor.GraphemeOffset, Selection.Active.GraphemeOffset);
                var end = Math.Max(Selection.Anchor.GraphemeOffset, Selection.Active.GraphemeOffset);
                var replaceTx = new EditTransaction(
                    "Replace Text",
                    [new ReplaceTextOperation(Selection.Anchor.BlockId, anchorInlineId, start, end - start, text)],
                    Selection);
                return ApplyTransaction(replaceTx);
            }

            var deleteOnlyTx = new EditTransaction(
                "Delete Selection",
                [new DeleteSelectionOperation(Selection)],
                Selection);
            var dryRun = DocumentReducer.Apply(CurrentSnapshot, deleteOnlyTx, _catalog);
            if (dryRun.IsFailure)
            {
                return dryRun;
            }

            var insertAfterDelete = BuildInsertTextOperation(
                dryRun.Value.Snapshot.Document,
                dryRun.Value.SelectionRemap.SelectionAfter.Active,
                text);
            if (insertAfterDelete.IsFailure)
            {
                return Result.Fail<DocumentEditResult>(insertAfterDelete.Error);
            }

            return ApplyTransaction(new EditTransaction(
                "Replace Selection",
                [new DeleteSelectionOperation(Selection), insertAfterDelete.Value],
                Selection));
        }

        var insertOp = BuildInsertTextOperation(CurrentSnapshot.Document, Caret, text);
        if (insertOp.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(insertOp.Error);
        }

        var key = coalesceKey ?? $"typing:{insertOp.Value.BlockId.Value}:{ActiveMode}";
        return ApplyTransaction(
            new EditTransaction(
                "Insert Text",
                [insertOp.Value],
                Selection,
                isTypingCoalesceable: true),
            key,
            typedGraphemes);
    }

    /// <summary>
    /// Space navigation in Lyrics Mode (EC10, EC12): never inserts whitespace, never creates Undo entries,
    /// skips TextRuns/images/martyrias, and stays within the current MusicSection.
    /// </summary>
    public LyricsNavigationResult NavigateLyricsSpace()
    {
        _history.BreakCoalescing();

        var doc = CurrentSnapshot.Document;
        var currentCaret = Selection.Active;
        var sectionClusters = CollectClustersInActiveSection(doc, currentCaret, out var currentIndexInSection);

        if (sectionClusters.Count == 0)
        {
            IsEndOfSectionIndicatorVisible = false;
            return new LyricsNavigationResult(
                LyricsNavigationOutcome.NoClusterInSection,
                currentCaret,
                false);
        }

        if (currentIndexInSection >= 0 && currentIndexInSection < sectionClusters.Count - 1)
        {
            var next = sectionClusters[currentIndexInSection + 1];
            var nextCaret = CaretPosition.AfterInline(next.BlockId, next.Cluster.Id);
            Selection = DocumentSelection.Collapsed(nextCaret);
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new LyricsNavigationResult(LyricsNavigationOutcome.Moved, nextCaret, false);
        }

        if (currentIndexInSection < 0)
        {
            // Activate on text/non-cluster: move to nearest following cluster in current section
            var following = FindFirstClusterAfterCaret(doc, currentCaret, sectionClusters);
            if (following is not null)
            {
                var nextCaret = CaretPosition.AfterInline(following.Value.BlockId, following.Value.Cluster.Id);
                Selection = DocumentSelection.Collapsed(nextCaret);
                IsEndOfSectionIndicatorVisible = false;
                StateChanged?.Invoke(this, EventArgs.Empty);
                return new LyricsNavigationResult(LyricsNavigationOutcome.Moved, nextCaret, false);
            }

            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new LyricsNavigationResult(LyricsNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        // EC12: On last cluster of the section -> remain on last cluster and show end-of-section indicator
        var last = sectionClusters[^1];
        var lastCaret = CaretPosition.AfterInline(last.BlockId, last.Cluster.Id);
        Selection = DocumentSelection.Collapsed(lastCaret);
        IsEndOfSectionIndicatorVisible = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new LyricsNavigationResult(LyricsNavigationOutcome.ReachedEndOfSection, lastCaret, true);
    }

    public Result<DocumentEditResult, Diagnostic> ApplyTransaction(
        EditTransaction transaction,
        string? coalesceKey = null,
        int typedCharacterCount = 1)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var result = DocumentReducer.Apply(CurrentSnapshot, transaction, _catalog);
        if (result.IsFailure)
        {
            return result;
        }

        CancelActiveLayout();
        ClearPreeditCore();
        var editResult = result.Value;
        _history.Record(
            editResult.UndoData,
            editResult.Snapshot.Document,
            coalesceKey,
            typedCharacterCount);

        CurrentSnapshot = editResult.Snapshot;
        Selection = editResult.SelectionRemap.SelectionAfter;
        IsEndOfSectionIndicatorVisible = false;
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    public Result<DocumentSnapshot, Diagnostic> Undo()
    {
        var transition = _history.Undo();
        if (transition is null)
        {
            return Result.Fail<DocumentSnapshot>(DiagnosticCodes.EditInvalidRange, "Nothing to undo.");
        }

        CancelActiveLayout();
        ClearPreeditCore();
        CurrentSnapshot = new DocumentSnapshot(transition.Document, CurrentSnapshot.Revision.Next());
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(CurrentSnapshot);
    }

    public Result<DocumentSnapshot, Diagnostic> Redo()
    {
        var transition = _history.Redo();
        if (transition is null)
        {
            return Result.Fail<DocumentSnapshot>(DiagnosticCodes.EditInvalidRange, "Nothing to redo.");
        }

        CancelActiveLayout();
        ClearPreeditCore();
        CurrentSnapshot = new DocumentSnapshot(transition.Document, CurrentSnapshot.Revision.Next());
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(CurrentSnapshot);
    }

    public Result<ClipboardPayload, Diagnostic> Copy(IInternalClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);

        var extracted = ClipboardPlanner.ExtractFragment(CurrentSnapshot.Document, Selection);
        if (extracted.IsFailure)
        {
            return extracted;
        }

        clipboard.SetPayload(extracted.Value);
        return extracted;
    }

    public Result<DocumentEditResult, Diagnostic> Cut(IInternalClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);

        var copied = Copy(clipboard);
        if (copied.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(copied.Error);
        }

        return ApplyTransaction(new EditTransaction(
            "Cut",
            [new DeleteSelectionOperation(Selection)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> Paste(IInternalClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);

        var payload = clipboard.CurrentPayload;
        if (payload is null || payload.IsEmpty)
        {
            return Result.Fail<DocumentEditResult>(DiagnosticCodes.ClipEmptyPayload, "Clipboard is empty.");
        }

        var planned = ClipboardPlanner.PlanPasteTransaction(CurrentSnapshot.Document, Selection, payload);
        if (planned.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(planned.Error);
        }

        return ApplyTransaction(planned.Value);
    }

    /// <summary>
    /// Starts a cancellable layout job bound to the current <see cref="DocumentRevision"/> (EC14).
    /// </summary>
    public (DocumentRevision Revision, CancellationToken Token) BeginLayoutJob()
    {
        CancelActiveLayout();
        _activeLayoutCts = new CancellationTokenSource();
        return (CurrentSnapshot.Revision, _activeLayoutCts.Token);
    }

    public bool IsLayoutRevisionCurrent(DocumentRevision revision)
        => revision == CurrentSnapshot.Revision;

    public void Dispose()
    {
        _activeLayoutCts?.Cancel();
        _activeLayoutCts?.Dispose();
        _activeLayoutCts = null;
    }

    private void CancelActiveLayout()
    {
        if (_activeLayoutCts is not null)
        {
            _activeLayoutCts.Cancel();
            _activeLayoutCts.Dispose();
            _activeLayoutCts = null;
        }
    }

    private bool ClearPreeditCore()
    {
        if (string.IsNullOrEmpty(PreeditText) && PreeditCursorOffset is null)
        {
            return false;
        }

        PreeditText = string.Empty;
        PreeditCursorOffset = null;
        return true;
    }

    private void UpdateNavigationSelection(CaretPosition nextActive, bool extendSelection)
    {
        Selection = extendSelection
            ? new DocumentSelection(Selection.Anchor, nextActive)
            : DocumentSelection.Collapsed(nextActive);
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static Result<InsertTextOperation, Diagnostic> BuildInsertTextOperation(
        BookDocument document,
        CaretPosition caret,
        string text)
    {
        var normalized = CaretNavigator.Normalize(document, caret);

        FlowParagraph? paragraph = null;
        foreach (var block in document.Blocks)
        {
            if (block.Id == normalized.BlockId)
            {
                if (block is FlowParagraph fp)
                {
                    paragraph = fp;
                }

                break;
            }
        }

        if (paragraph is null)
        {
            return Result.Fail<InsertTextOperation>(
                DiagnosticCodes.EditInvalidTargetType,
                $"Block '{normalized.BlockId.Value}' is not a FlowParagraph.",
                normalized.BlockId.Value);
        }

        if (normalized.InlineId is { } inlineId)
        {
            var idx = -1;
            for (var i = 0; i < paragraph.Inlines.Length; i++)
            {
                if (paragraph.Inlines[i].Id == inlineId)
                {
                    idx = i;
                    break;
                }
            }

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

                    return Result.Ok(new InsertTextOperation(paragraph.Id, run.Id, idx, offset, text));
                }

                var insertIdx = normalized.Boundary == InlineBoundary.Before ? idx : idx + 1;
                if (insertIdx > 0 && paragraph.Inlines[insertIdx - 1] is TextRun prevRun)
                {
                    return Result.Ok(new InsertTextOperation(
                        paragraph.Id,
                        prevRun.Id,
                        insertIdx - 1,
                        GraphemeHelper.GetGraphemeLength(prevRun.Text),
                        text));
                }

                if (insertIdx < paragraph.Inlines.Length && paragraph.Inlines[insertIdx] is TextRun nextRun)
                {
                    return Result.Ok(new InsertTextOperation(
                        paragraph.Id,
                        nextRun.Id,
                        insertIdx,
                        0,
                        text));
                }

                return Result.Ok(new InsertTextOperation(paragraph.Id, null, insertIdx, 0, text));
            }
        }

        if (paragraph.Inlines.Length > 0)
        {
            if (normalized.Boundary == InlineBoundary.Before && paragraph.Inlines[0] is TextRun firstRun)
            {
                return Result.Ok(new InsertTextOperation(paragraph.Id, firstRun.Id, 0, 0, text));
            }

            if (normalized.Boundary == InlineBoundary.After && paragraph.Inlines[^1] is TextRun lastRun)
            {
                return Result.Ok(new InsertTextOperation(
                    paragraph.Id,
                    lastRun.Id,
                    paragraph.Inlines.Length - 1,
                    GraphemeHelper.GetGraphemeLength(lastRun.Text),
                    text));
            }
        }

        var fallbackIdx = normalized.Boundary == InlineBoundary.Before ? 0 : paragraph.Inlines.Length;
        return Result.Ok(new InsertTextOperation(paragraph.Id, null, fallbackIdx, 0, text));
    }

    private static List<(BlockId BlockId, NeumeCluster Cluster)> CollectClustersInActiveSection(
        BookDocument doc,
        CaretPosition caret,
        out int currentIndexInSection)
    {
        currentIndexInSection = -1;
        var activeSectionId = ResolveActiveSectionId(doc, caret);
        var result = new List<(BlockId BlockId, NeumeCluster Cluster)>();
        if (activeSectionId is null)
        {
            return result;
        }

        foreach (var block in doc.Blocks)
        {
            if (block is not FlowParagraph para)
            {
                continue;
            }

            foreach (var inline in para.Inlines)
            {
                if (inline is NeumeCluster cluster && cluster.MusicSectionId == activeSectionId.Value)
                {
                    if (caret.InlineId == cluster.Id)
                    {
                        currentIndexInSection = result.Count;
                    }

                    result.Add((para.Id, cluster));
                }
            }
        }

        return result;
    }

    private static (BlockId BlockId, NeumeCluster Cluster)? FindFirstClusterAfterCaret(
        BookDocument doc,
        CaretPosition caret,
        List<(BlockId BlockId, NeumeCluster Cluster)> sectionClusters)
    {
        var caretPassed = false;
        foreach (var block in doc.Blocks)
        {
            if (block.Id == caret.BlockId && caret.InlineId is null)
            {
                caretPassed = caret.Boundary == InlineBoundary.Before;
                continue;
            }

            if (block is not FlowParagraph para)
            {
                continue;
            }

            foreach (var inline in para.Inlines)
            {
                if (block.Id == caret.BlockId && caret.InlineId == inline.Id)
                {
                    caretPassed = true;
                    continue;
                }

                if (caretPassed &&
                    inline is NeumeCluster nc &&
                    sectionClusters.Any(sc => sc.Cluster.Id == nc.Id))
                {
                    return (para.Id, nc);
                }
            }
        }

        return null;
    }

    private static MusicSectionId? ResolveActiveSectionId(BookDocument doc, CaretPosition caret)
    {
        var targetBlockIdx = -1;
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id == caret.BlockId)
            {
                targetBlockIdx = i;
                break;
            }
        }

        if (targetBlockIdx >= 0 && doc.Blocks[targetBlockIdx] is FlowParagraph targetPara)
        {
            if (caret.InlineId is { } inlineId)
            {
                var foundTarget = false;
                MusicSectionId? lastSeenBefore = null;
                foreach (var inline in targetPara.Inlines)
                {
                    if (inline is NeumeCluster nc)
                    {
                        lastSeenBefore = nc.MusicSectionId;
                    }
                    else if (inline is MartyriaNode m)
                    {
                        lastSeenBefore = m.MusicSectionId;
                    }
                    else if (inline is MusicContextNode mc)
                    {
                        lastSeenBefore = mc.MusicSectionId;
                    }

                    if (inline.Id == inlineId)
                    {
                        foundTarget = true;
                        break;
                    }
                }

                if (foundTarget && lastSeenBefore is not null)
                {
                    return lastSeenBefore;
                }
            }
        }

        for (var b = Math.Min(targetBlockIdx, doc.Blocks.Length - 1); b >= 0; b--)
        {
            if (doc.Blocks[b] is FlowParagraph fp)
            {
                for (var i = fp.Inlines.Length - 1; i >= 0; i--)
                {
                    switch (fp.Inlines[i])
                    {
                        case NeumeCluster nc:
                            return nc.MusicSectionId;
                        case MartyriaNode m:
                            return m.MusicSectionId;
                        case MusicContextNode mc:
                            return mc.MusicSectionId;
                    }
                }
            }
        }

        return doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : null;
    }
}
