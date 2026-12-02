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
        Selection = DocumentSelection.Collapsed(CaretPosition.AtBlockStart(firstBlockId));
        ActiveMode = EditorMode.Neume;
    }

    public DocumentSnapshot CurrentSnapshot { get; private set; }

    public DocumentSelection Selection { get; private set; }

    public EditorMode ActiveMode { get; private set; }

    public UndoRedoHistory History => _history;

    public bool IsEndOfSectionIndicatorVisible { get; private set; }

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    public event EventHandler<DocumentSnapshot>? SnapshotChanged;

    /// <summary>
    /// Switches the active editing mode without modifying the document or creating an Undo entry (EC13).
    /// </summary>
    public void SwitchMode(EditorMode mode)
    {
        if (ActiveMode == mode)
        {
            return;
        }

        ActiveMode = mode;
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
    }

    /// <summary>
    /// Moves the caret without modifying the document or creating an Undo entry.
    /// </summary>
    public void MoveCaret(CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(caret);
        Selection = DocumentSelection.Collapsed(caret);
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
    }

    public void SetSelection(DocumentSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        Selection = selection;
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
    }

    public void HandleClick(CaretPosition caret) => MoveCaret(caret);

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
                return new LyricsNavigationResult(LyricsNavigationOutcome.Moved, nextCaret, false);
            }

            IsEndOfSectionIndicatorVisible = false;
            return new LyricsNavigationResult(LyricsNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        // EC12: On last cluster of the section -> remain on last cluster and show end-of-section indicator
        var last = sectionClusters[^1];
        var lastCaret = CaretPosition.AfterInline(last.BlockId, last.Cluster.Id);
        Selection = DocumentSelection.Collapsed(lastCaret);
        IsEndOfSectionIndicatorVisible = true;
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
        CurrentSnapshot = new DocumentSnapshot(transition.Document, CurrentSnapshot.Revision.Next());
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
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
        CurrentSnapshot = new DocumentSnapshot(transition.Document, CurrentSnapshot.Revision.Next());
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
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
