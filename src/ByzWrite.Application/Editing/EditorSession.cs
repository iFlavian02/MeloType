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

public sealed record DocumentMutationNotification(
    SessionId SessionId,
    DocumentId DocumentId,
    DocumentRevision PreviousRevision,
    DocumentRevision NextRevision,
    ChangeFlags ChangeFlags);

public sealed class EditorSession : IDisposable
{
    private readonly NotationCatalog _catalog;
    private readonly UndoRedoHistory _history;
    private readonly System.Threading.Lock _layoutJobLock = new();
    private LayoutJobLease? _activeLayoutLease;
    private long _layoutSequence;
    private long _activeLayoutSequence;
    private bool _isDisposed;
    private TextStyle? _pendingTextStyleOverride;

    public EditorSession(
        BookDocument initialDocument,
        NotationCatalog catalog,
        UndoHistoryOptions? undoOptions = null,
        Func<DateTimeOffset>? clock = null,
        SessionId? sessionId = null,
        DocumentRevision? initialRevision = null)
    {
        ArgumentNullException.ThrowIfNull(initialDocument);
        ArgumentNullException.ThrowIfNull(catalog);

        _catalog = catalog;
        _history = new UndoRedoHistory(undoOptions, clock);
        SessionId = sessionId ?? SessionId.New();
        CurrentSnapshot = initialRevision is { } rev
            ? new DocumentSnapshot(initialDocument, rev)
            : DocumentSnapshot.CreateInitial(initialDocument);
        SemanticRevision = CurrentSnapshot.Revision;

        var firstBlockId = initialDocument.Blocks.Length > 0
            ? initialDocument.Blocks[0].Id
            : BlockId.New();
        Selection = DocumentSelection.Collapsed(
            CaretNavigator.Normalize(initialDocument, CaretPosition.AtBlockStart(firstBlockId)));
        ActiveMode = EditorMode.Neume;
    }

    public SessionId SessionId { get; }

    public DocumentSnapshot CurrentSnapshot { get; private set; }

    public DocumentSelection Selection { get; private set; }

    public EditorMode ActiveMode { get; private set; }

    public EditorMode Mode => ActiveMode;

    public CaretPosition Caret => Selection.Active;

    public DocumentRevision DocumentRevision => CurrentSnapshot.Revision;

    public DocumentRevision SemanticRevision { get; private set; }

    public ChangeSet? LastChangeSet { get; private set; }

    public bool IsDisposed
    {
        get
        {
            lock (_layoutJobLock)
            {
                return _isDisposed;
            }
        }
    }

    public NotationCatalog Catalog => _catalog;

    public NeumeCluster? ActiveCluster => TryResolveActiveCluster(out _, out var cluster) ? cluster : null;

    public MartyriaNode? ActiveMartyria => TryResolveActiveMartyria(out _, out var martyria) ? martyria : null;

    public NeumeCluster? PlaybackStartCluster => TryResolvePlaybackStartCluster(out _, out var cluster) ? cluster : null;

    public ActiveIsonStatus ActiveIsonStatus => IsonKeyMap.ResolveActiveIsonStatus(CurrentSnapshot.Document, ActiveCluster);

    public TextStyle ActiveTextStyle
        => _pendingTextStyleOverride ?? FreeTextEditPlanner.ResolveTextStyleAtCaret(CurrentSnapshot.Document, Caret);

    public StyleId ActiveTextStyleId => ActiveTextStyle.Id;

    public FlowParagraph? ActiveParagraph
    {
        get
        {
            var doc = CurrentSnapshot.Document;
            foreach (var block in doc.Blocks)
            {
                if (block.Id == Caret.BlockId && block is FlowParagraph fp)
                {
                    return fp;
                }
            }

            return doc.Blocks.OfType<FlowParagraph>().FirstOrDefault();
        }
    }

    public TocBlock? ActiveTocBlock => CurrentSnapshot.Document.Blocks.OfType<TocBlock>().FirstOrDefault();

    public bool HasTableOfContents => ActiveTocBlock is not null;

    public ParagraphStyle? ActiveParagraphStyle
    {
        get
        {
            var doc = CurrentSnapshot.Document;
            var para = ActiveParagraph;
            if (para is null)
            {
                return doc.Styles.ResolveParagraphStyle(doc.Styles.DefaultParagraphStyleId);
            }

            return doc.Styles.ResolveParagraphStyle(para.ParagraphStyleId)
                ?? doc.Styles.ResolveParagraphStyle(doc.Styles.DefaultParagraphStyleId);
        }
    }

    public ParagraphAlignment ActiveParagraphAlignment
    {
        get
        {
            var para = ActiveParagraph;
            return para is not null
                ? BookStructureQuery.ResolveEffectiveParagraphAlignment(CurrentSnapshot.Document, para)
                : ActiveParagraphStyle?.Alignment ?? ParagraphAlignment.Left;
        }
    }

    public MusicSection? ActiveMusicSection
    {
        get
        {
            var doc = CurrentSnapshot.Document;
            var sectionId = ResolveActiveSectionId(doc, Caret);
            if (sectionId is not { } id)
            {
                return doc.MusicSections.Length > 0 ? doc.MusicSections[0] : null;
            }

            return doc.MusicSections.FirstOrDefault(s => s.Id == id)
                ?? (doc.MusicSections.Length > 0 ? doc.MusicSections[0] : null);
        }
    }

    public System.Collections.Immutable.ImmutableArray<BookOutlineEntry> ChapterOutline
        => BookStructureQuery.BuildOutline(CurrentSnapshot.Document);

    public System.Collections.Immutable.ImmutableArray<ChantSectionSummary> ChantSections
        => BookStructureQuery.BuildChantSections(CurrentSnapshot.Document);

    public string PreeditText { get; private set; } = string.Empty;

    public int? PreeditCursorOffset { get; private set; }

    public bool IsComposing => !string.IsNullOrEmpty(PreeditText);

    public UndoRedoHistory History => _history;

    public LyricsEditState LyricsState { get; private set; } = LyricsEditState.Inactive;

    public bool IsEndOfSectionIndicatorVisible { get; private set; }

    public VisualAdjustmentTarget? SelectedVisualTarget { get; private set; }

    public VisualDragPreviewState? ActiveVisualDrag { get; private set; }

    public bool IsDraggingVisualAdjustment => ActiveVisualDrag is not null;

    public BookDocument PreviewDocument
        => ActiveVisualDrag is { } drag
            ? VisualAdjustmentHelper.WithClusterVisualOverrides(
                CurrentSnapshot.Document,
                drag.Target.BlockId,
                drag.Target.ClusterId,
                drag.PreviewOverrides)
            : CurrentSnapshot.Document;

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    /// <summary>
    /// When <see langword="true"/> (default), <see cref="MartyriaRole.Verification"/> and
    /// <see cref="MartyriaRole.Cadence"/> note martyrias are automatically recomputed inside the
    /// same transaction whenever preceding neumes or fthoras are modified.
    /// </summary>
    public bool AutoUpdateVerificationMartyrias { get; set; } = true;

    /// <summary>
    /// Raised synchronously after an edit/Undo/Redo succeeds and strictly before
    /// <see cref="CurrentSnapshot"/> advances to the new <see cref="DocumentRevision"/> (EC15).
    /// </summary>
    public event EventHandler<DocumentMutationNotification>? SnapshotPublishing;

    public event EventHandler<DocumentSnapshot>? SnapshotChanged;

    public event EventHandler? StateChanged;

    /// <summary>
    /// Rebinds the persistent <see cref="DocumentId"/> of the active document and its Undo/Redo entries
    /// (used when <c>Save As</c> creates an independent copy), keeping <see cref="SessionId"/> and <see cref="DocumentRevision"/> unchanged.
    /// </summary>
    public void RebindDocumentId(DocumentId newDocumentId)
    {
        if (CurrentSnapshot.Document.DocumentId == newDocumentId)
        {
            return;
        }

        CommitSnapshotAndInvalidateLayout(
            CurrentSnapshot with
            {
                Document = CurrentSnapshot.Document with { DocumentId = newDocumentId },
            },
            changeSet: null);
        _history.RebindDocumentId(newDocumentId);
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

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

        if (ActiveMode == EditorMode.Lyrics && LyricsState.IsDirty)
        {
            _ = CommitLyrics();
        }

        ActiveMode = mode;
        ClearActiveVisualDrag();
        _pendingTextStyleOverride = null;
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        PruneSelectedVisualTarget();
        SyncLyricsStateFromSelection();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Moves the caret without modifying the document or creating an Undo entry.
    /// </summary>
    public void MoveCaret(CaretPosition caret)
    {
        ArgumentNullException.ThrowIfNull(caret);
        ClearPreeditCore();
        ClearActiveVisualDrag();
        var preserveDraft = false;
        if (ActiveMode == EditorMode.Lyrics && LyricsState.HasTargetCluster)
        {
            if (TryResolveLyricsTargetCluster(CurrentSnapshot.Document, caret, out var nextBlockId, out var nextCluster) &&
                nextBlockId == LyricsState.BlockId &&
                nextCluster.Id == LyricsState.ClusterId)
            {
                preserveDraft = true;
            }
            else if (LyricsState.IsDirty)
            {
                _ = CommitLyrics();
            }
        }

        _pendingTextStyleOverride = null;
        Selection = DocumentSelection.Collapsed(CaretNavigator.Normalize(CurrentSnapshot.Document, caret));
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        PruneSelectedVisualTarget(requireSameClusterAsCaret: true);
        if (preserveDraft)
        {
            LyricsState = LyricsState with { IsEndOfSectionIndicatorVisible = false };
        }
        else
        {
            SyncLyricsStateFromSelection();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetSelection(DocumentSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ClearPreeditCore();
        ClearActiveVisualDrag();
        if (ActiveMode == EditorMode.Lyrics && LyricsState.IsDirty)
        {
            var sameTarget = TryResolveLyricsTargetCluster(
                    CurrentSnapshot.Document,
                    selection.Active,
                    out var nextBlockId,
                    out var nextCluster) &&
                nextBlockId == LyricsState.BlockId &&
                nextCluster.Id == LyricsState.ClusterId;

            if (!sameTarget)
            {
                _ = CommitLyrics();
            }
        }

        _pendingTextStyleOverride = null;
        Selection = CaretNavigator.NormalizeSelection(CurrentSnapshot.Document, selection);
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        PruneSelectedVisualTarget(requireSameClusterAsCaret: true);
        SyncLyricsStateFromSelection();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SelectAll()
    {
        ClearPreeditCore();
        ClearActiveVisualDrag();

        if (ActiveMode == EditorMode.Lyrics && LyricsState.HasTargetCluster)
        {
            var length = GraphemeHelper.GetGraphemeLength(LyricsState.DraftText);
            LyricsState = LyricsState with
            {
                SelectionAnchorGraphemeOffset = 0,
                CaretGraphemeOffset = length,
                IsEndOfSectionIndicatorVisible = false,
            };
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        var doc = CurrentSnapshot.Document;
        var start = CaretNavigator.MoveToDocumentStart(doc);
        var end = CaretNavigator.MoveToDocumentEnd(doc);
        SetSelection(new DocumentSelection(start, end));
    }

    public void SelectVisualTarget(VisualAdjustmentTarget? target)
    {
        if (target is not null && !ValidateVisualTarget(CurrentSnapshot.Document, target, out _, out _))
        {
            return;
        }

        if (Equals(SelectedVisualTarget, target))
        {
            return;
        }

        SelectedVisualTarget = target;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Result<VisualDragPreviewState, Diagnostic> BeginVisualDrag(
        VisualAdjustmentTarget target,
        double fontSizePt)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!double.IsFinite(fontSizePt) || fontSizePt <= 0.0)
        {
            return Result.Fail<VisualDragPreviewState>(
                DiagnosticCodes.EditInvalidRange,
                "Font size must be positive for visual drag.");
        }

        if (!ValidateVisualTarget(CurrentSnapshot.Document, target, out var cluster, out var error))
        {
            return Result.Fail<VisualDragPreviewState>(error!);
        }

        ClearPreeditCore();
        _history.BreakCoalescing();

        var initialOverrides = cluster.VisualOverrides;
        var initialOffset = VisualAdjustmentHelper.GetTargetOffsetEm(initialOverrides, target);
        var previewState = new VisualDragPreviewState(
            target,
            initialOverrides,
            initialOverrides,
            initialOffset,
            initialOffset,
            fontSizePt,
            0);

        SelectedVisualTarget = target;
        ActiveVisualDrag = previewState;
        CancelActiveLayout();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(previewState);
    }

    public Result<VisualDragPreviewState, Diagnostic> UpdateVisualDragDeltaPt(double deltaXPt, double deltaYPt)
    {
        if (ActiveVisualDrag is not { } drag)
        {
            return Result.Fail<VisualDragPreviewState>(
                DiagnosticCodes.EditTargetNotFound,
                "No active visual drag to update.");
        }

        if (!double.IsFinite(deltaXPt) || !double.IsFinite(deltaYPt))
        {
            return Result.Fail<VisualDragPreviewState>(
                DiagnosticCodes.EditInvalidRange,
                "Drag delta must be finite.");
        }

        var deltaXEm = deltaXPt / drag.FontSizePt;
        var deltaYEm = -deltaYPt / drag.FontSizePt;
        return UpdateVisualDragDeltaEm(deltaXEm, deltaYEm);
    }

    public Result<VisualDragPreviewState, Diagnostic> UpdateVisualDragDeltaEm(double deltaXEm, double deltaYEm)
    {
        if (ActiveVisualDrag is not { } drag)
        {
            return Result.Fail<VisualDragPreviewState>(
                DiagnosticCodes.EditTargetNotFound,
                "No active visual drag to update.");
        }

        if (!double.IsFinite(deltaXEm) || !double.IsFinite(deltaYEm))
        {
            return Result.Fail<VisualDragPreviewState>(
                DiagnosticCodes.EditInvalidRange,
                "Drag delta must be finite.");
        }

        var nextOffset = new OffsetEm(
            VisualAdjustmentHelper.RoundEm(drag.InitialTargetOffsetEm.X + deltaXEm),
            VisualAdjustmentHelper.RoundEm(drag.InitialTargetOffsetEm.Y + deltaYEm));
        var previewOverrides = VisualAdjustmentHelper.ApplyTargetOffsetEm(
            drag.InitialOverrides,
            drag.Target,
            nextOffset);

        var updated = drag with
        {
            PreviewOverrides = previewOverrides,
            CurrentTargetOffsetEm = nextOffset,
            UpdateCount = drag.UpdateCount + 1,
        };

        ActiveVisualDrag = updated;
        CancelActiveLayout();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(updated);
    }

    public bool CancelVisualDrag()
    {
        if (ActiveVisualDrag is null)
        {
            return false;
        }

        ClearActiveVisualDrag();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public Result<DocumentEditResult?, Diagnostic> CommitVisualDrag()
    {
        if (ActiveVisualDrag is not { } drag)
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        ClearActiveVisualDrag();

        if (Equals(drag.PreviewOverrides, drag.InitialOverrides))
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
            return Result.Ok<DocumentEditResult?>(null);
        }

        var result = ApplyTransaction(new EditTransaction(
            $"Adjust {drag.Target.Kind} Position",
            [
                new UpdateComponentOperation(
                    drag.Target.BlockId,
                    drag.Target.ClusterId,
                    ComponentUpdateKind.UpdateVisualOverrides,
                    VisualOverrides: drag.PreviewOverrides),
            ],
            Selection));

        return result.IsSuccess
            ? Result.Ok<DocumentEditResult?>(result.Value)
            : Result.Fail<DocumentEditResult?>(result.Error);
    }

    public Result<DocumentEditResult?, Diagnostic> ResetPosition(VisualAdjustmentTarget? target = null)
    {
        ClearActiveVisualDrag();
        ClearPreeditCore();

        BlockId blockId;
        NeumeCluster cluster;
        VisualOverrides resetOverrides;

        if (target is not null)
        {
            if (!ValidateVisualTarget(CurrentSnapshot.Document, target, out cluster, out var error))
            {
                return Result.Fail<DocumentEditResult?>(error!);
            }

            blockId = target.BlockId;
            resetOverrides = VisualAdjustmentHelper.ResetTargetPosition(cluster.VisualOverrides, target);
        }
        else if (TryResolveActiveCluster(out blockId, out cluster))
        {
            if (SelectedVisualTarget is { } selected &&
                selected.BlockId == blockId &&
                selected.ClusterId == cluster.Id &&
                VisualAdjustmentHelper.HasTargetPositionOverride(cluster.VisualOverrides, selected))
            {
                resetOverrides = VisualAdjustmentHelper.ResetTargetPosition(cluster.VisualOverrides, selected);
            }
            else
            {
                resetOverrides = VisualAdjustmentHelper.ResetAllPositions(cluster.VisualOverrides);
            }
        }
        else
        {
            return Result.Fail<DocumentEditResult?>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before resetting position.");
        }

        if (Equals(resetOverrides, cluster.VisualOverrides))
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        var result = ApplyTransaction(new EditTransaction(
            "Reset Position",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.UpdateVisualOverrides,
                    VisualOverrides: resetOverrides),
            ],
            Selection));

        return result.IsSuccess
            ? Result.Ok<DocumentEditResult?>(result.Value)
            : Result.Fail<DocumentEditResult?>(result.Error);
    }

    public Result<DocumentEditResult?, Diagnostic> ResetAllClusterPositions()
    {
        ClearActiveVisualDrag();
        ClearPreeditCore();

        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult?>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before resetting position.");
        }

        var resetOverrides = VisualAdjustmentHelper.ResetAllPositions(cluster.VisualOverrides);
        if (Equals(resetOverrides, cluster.VisualOverrides))
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        var result = ApplyTransaction(new EditTransaction(
            "Reset Position",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.UpdateVisualOverrides,
                    VisualOverrides: resetOverrides),
            ],
            Selection));

        return result.IsSuccess
            ? Result.Ok<DocumentEditResult?>(result.Value)
            : Result.Fail<DocumentEditResult?>(result.Error);
    }

    public void HandleClick(CaretPosition caret) => MoveCaret(caret);

    /// <summary>
    /// Captures a stable semantic <see cref="InsertionBookmark"/> at the specified (or current) caret position.
    /// Subsequent caret motion does not alter the returned bookmark.
    /// </summary>
    public InsertionBookmark CaptureInsertionBookmark(CaretPosition? caret = null)
    {
        var targetCaret = CaretNavigator.Normalize(CurrentSnapshot.Document, caret ?? Caret);
        var sectionId = ResolveActiveSectionId(CurrentSnapshot.Document, targetCaret);
        return InsertionBookmarkResolver.Capture(CurrentSnapshot, targetCaret, sectionId);
    }

    /// <summary>
    /// Resolves a previously captured <see cref="InsertionBookmark"/> against the current document snapshot.
    /// </summary>
    public BookmarkResolutionResult ResolveInsertionBookmark(InsertionBookmark bookmark)
    {
        ArgumentNullException.ThrowIfNull(bookmark);
        return InsertionBookmarkResolver.Resolve(CurrentSnapshot.Document, bookmark);
    }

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
        _pendingTextStyleOverride = null;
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
        if (ActiveMode == EditorMode.Lyrics)
        {
            if (LyricsState.HasTargetCluster)
            {
                caretUtf16Offset = GraphemeHelper.GraphemeToUtf16Index(
                    LyricsState.DraftText,
                    LyricsState.CaretGraphemeOffset);
                return LyricsState.DraftText;
            }

            caretUtf16Offset = 0;
            return string.Empty;
        }

        var text = GetSurroundingTextForIme(out _, out var endUtf16);
        caretUtf16Offset = endUtf16;
        return text;
    }

    public string GetSurroundingTextForIme(out int selectionStartUtf16, out int selectionEndUtf16)
    {
        if (ActiveMode == EditorMode.Lyrics)
        {
            if (LyricsState.HasTargetCluster)
            {
                selectionStartUtf16 = GraphemeHelper.GraphemeToUtf16Index(
                    LyricsState.DraftText,
                    LyricsState.SelectionStartGrapheme);
                selectionEndUtf16 = GraphemeHelper.GraphemeToUtf16Index(
                    LyricsState.DraftText,
                    LyricsState.SelectionEndGrapheme);
                return LyricsState.DraftText;
            }

            selectionStartUtf16 = 0;
            selectionEndUtf16 = 0;
            return string.Empty;
        }

        return FreeTextEditPlanner.GetSurroundingTextAndSelectionForIme(
            CurrentSnapshot.Document,
            ActiveMode,
            Selection,
            out selectionStartUtf16,
            out selectionEndUtf16);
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
        var targetStyle = ActiveTextStyle;

        if (!Selection.IsCollapsed)
        {
            if (Selection.Anchor.BlockId == Selection.Active.BlockId &&
                Selection.Anchor.InlineId is { } anchorInlineId &&
                Selection.Active.InlineId is { } activeInlineId &&
                anchorInlineId == activeInlineId &&
                Selection.Anchor.Boundary == InlineBoundary.TextOffset &&
                Selection.Active.Boundary == InlineBoundary.TextOffset &&
                TryFindTextRun(CurrentSnapshot.Document, Selection.Anchor.BlockId, anchorInlineId, out var existingRun) &&
                existingRun.TextStyleId == targetStyle.Id)
            {
                var start = Math.Min(Selection.Anchor.GraphemeOffset, Selection.Active.GraphemeOffset);
                var end = Math.Max(Selection.Anchor.GraphemeOffset, Selection.Active.GraphemeOffset);
                var replaceTx = new EditTransaction(
                    "Replace Text",
                    [new ReplaceTextOperation(Selection.Anchor.BlockId, anchorInlineId, start, end - start, text)],
                    Selection);
                var replaceResult = ApplyTransaction(replaceTx);
                if (replaceResult.IsSuccess)
                {
                    _pendingTextStyleOverride = null;
                }

                return replaceResult;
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

            var insertAfterDelete = FreeTextEditPlanner.PlanInsertStyledText(
                dryRun.Value.Snapshot.Document,
                dryRun.Value.SelectionRemap.SelectionAfter.Active,
                text,
                targetStyle);
            if (insertAfterDelete.IsFailure)
            {
                return Result.Fail<DocumentEditResult>(insertAfterDelete.Error);
            }

            var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
            foreach (var op in insertAfterDelete.Value.Operations)
            {
                if (op is UpdateDocumentStylesOperation)
                {
                    ops.Add(op);
                }
            }

            ops.Add(new DeleteSelectionOperation(Selection));
            foreach (var op in insertAfterDelete.Value.Operations)
            {
                if (op is not UpdateDocumentStylesOperation)
                {
                    ops.Add(op);
                }
            }

            var combinedResult = ApplyTransaction(new EditTransaction(
                "Replace Selection",
                ops.ToImmutable(),
                Selection));
            if (combinedResult.IsSuccess)
            {
                _pendingTextStyleOverride = null;
            }

            return combinedResult;
        }

        var insertPlan = FreeTextEditPlanner.PlanInsertStyledText(
            CurrentSnapshot.Document,
            Caret,
            text,
            targetStyle);
        if (insertPlan.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(insertPlan.Error);
        }

        var key = coalesceKey ?? $"typing:{insertPlan.Value.TargetBlockId.Value}:{ActiveMode}:{targetStyle.Id.Value}";
        var result = ApplyTransaction(
            new EditTransaction(
                "Insert Text",
                insertPlan.Value.Operations,
                Selection,
                isTypingCoalesceable: insertPlan.Value.IsCoalesceable),
            insertPlan.Value.IsCoalesceable ? key : null,
            typedGraphemes);
        if (result.IsSuccess)
        {
            _pendingTextStyleOverride = null;
        }

        return result;
    }

    public Result<DocumentEditResult, Diagnostic> InsertParagraphBreak()
    {
        ClearPreeditCore();
        _pendingTextStyleOverride = null;

        if (!Selection.IsCollapsed)
        {
            var deleteOnlyTx = new EditTransaction(
                "Delete Selection",
                [new DeleteSelectionOperation(Selection)],
                Selection);
            var dryRun = DocumentReducer.Apply(CurrentSnapshot, deleteOnlyTx, _catalog);
            if (dryRun.IsFailure)
            {
                return dryRun;
            }

            var postCaret = dryRun.Value.SelectionRemap.SelectionAfter.Active;
            return ApplyTransaction(new EditTransaction(
                "Split Paragraph",
                [
                    new DeleteSelectionOperation(Selection),
                    new SplitParagraphOperation(postCaret.BlockId, postCaret),
                ],
                Selection));
        }

        return ApplyTransaction(new EditTransaction(
            "Split Paragraph",
            [new SplitParagraphOperation(Caret.BlockId, Caret)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> InsertSoftLineBreak()
    {
        ClearPreeditCore();
        return InsertInlineNodeAtSelection("Insert Soft Line Break", new SoftLineBreak(InlineId.New()));
    }

    public Result<DocumentEditResult, Diagnostic> ApplyParagraphStyle(
        StyleId paragraphStyleId,
        bool resetAlignmentOverride = true,
        int? headingLevelOverride = null,
        bool? keepWithNextOverride = null,
        bool syncDefaultTextRuns = true)
    {
        ClearPreeditCore();
        _pendingTextStyleOverride = null;

        var doc = CurrentSnapshot.Document;
        if (ActiveParagraph is not { } paragraph)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "No FlowParagraph is active to apply paragraph style.");
        }

        var styles = BookStyleModel.EnsureBookStyles(doc.Styles, out var stylesChanged);
        var resolvedParaStyle = styles.ResolveParagraphStyle(paragraphStyleId);
        if (resolvedParaStyle is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.RefMissingStyle,
                $"Paragraph style '{paragraphStyleId.Value}' was not found.",
                paragraphStyleId.Value);
        }

        var (defaultHeadingLevel, defaultKeepWithNext) = BookStyleModel.GetDefaultHeadingAndKeep(paragraphStyleId);
        var effectiveHeadingLevel = headingLevelOverride ?? defaultHeadingLevel;
        var effectiveKeepWithNext = keepWithNextOverride ?? defaultKeepWithNext;

        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        if (stylesChanged)
        {
            ops.Add(new UpdateDocumentStylesOperation(styles));
        }

        ops.Add(new SetParagraphStyleOperation(
            paragraph.Id,
            paragraphStyleId,
            HeadingLevel: effectiveHeadingLevel,
            UpdateHeadingLevel: true,
            KeepWithNext: effectiveKeepWithNext,
            Alignment: null,
            UpdateAlignment: resetAlignmentOverride));

        if (syncDefaultTextRuns && resolvedParaStyle.DefaultTextStyleId is { } targetTextStyleId)
        {
            var prevParaStyle = doc.Styles.ResolveParagraphStyle(paragraph.ParagraphStyleId);
            var prevDefaultTextId = prevParaStyle?.DefaultTextStyleId ?? doc.Styles.DefaultTextStyleId;

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is TextRun tr &&
                    tr.TextStyleId != targetTextStyleId &&
                    (tr.TextStyleId == prevDefaultTextId || tr.TextStyleId == doc.Styles.DefaultTextStyleId))
                {
                    ops.Add(new SetTextStyleOperation(paragraph.Id, tr.Id, targetTextStyleId));
                }
            }
        }

        return ApplyTransaction(new EditTransaction(
            $"Apply Paragraph Style ({resolvedParaStyle.Name})",
            ops.ToImmutable(),
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> SetParagraphAlignment(ParagraphAlignment alignment)
    {
        ClearPreeditCore();

        if (ActiveParagraph is not { } paragraph)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "No FlowParagraph is active to align.");
        }

        return ApplyTransaction(new EditTransaction(
            $"Align Paragraph {alignment}",
            [
                new SetParagraphStyleOperation(
                    paragraph.Id,
                    paragraph.ParagraphStyleId,
                    Alignment: alignment,
                    UpdateAlignment: true),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> ClearParagraphAlignmentOverride()
    {
        ClearPreeditCore();

        if (ActiveParagraph is not { } paragraph)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "No FlowParagraph is active.");
        }

        return ApplyTransaction(new EditTransaction(
            "Reset Paragraph Alignment",
            [
                new SetParagraphStyleOperation(
                    paragraph.Id,
                    paragraph.ParagraphStyleId,
                    Alignment: null,
                    UpdateAlignment: true),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> ApplyMusicStyleToActiveCluster(StyleId musicStyleId)
    {
        ClearPreeditCore();

        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before applying a music style.");
        }

        var styles = BookStyleModel.EnsureBookStyles(CurrentSnapshot.Document.Styles, out var stylesChanged);
        var resolvedMusicStyle = styles.ResolveMusicStyle(musicStyleId);
        if (resolvedMusicStyle is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.RefMissingStyle,
                $"Music style '{musicStyleId.Value}' was not found.",
                musicStyleId.Value);
        }

        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        if (stylesChanged)
        {
            ops.Add(new UpdateDocumentStylesOperation(styles));
        }

        ops.Add(new SetMusicStyleOperation(blockId, cluster.Id, musicStyleId, resolvedMusicStyle.FontProfileId));
        return ApplyTransaction(new EditTransaction(
            $"Apply Music Style ({resolvedMusicStyle.Name})",
            ops.ToImmutable(),
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> UpdateParagraphStyleDefinition(
        StyleId styleId,
        ParagraphAlignment? alignment = null,
        double? lineHeightMultiplier = null,
        double? spaceBeforePt = null,
        double? spaceAfterPt = null,
        double? firstLineIndentPt = null,
        StyleId? defaultTextStyleId = null,
        StyleId? defaultMusicStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ClearPreeditCore();

        var baseStyles = CurrentSnapshot.Document.Styles;
        var updated = BookStyleModel.UpdateParagraphStyle(
            baseStyles,
            styleId,
            alignment,
            lineHeightMultiplier,
            spaceBeforePt,
            spaceAfterPt,
            firstLineIndentPt,
            defaultTextStyleId,
            defaultMusicStyleId,
            basedOnStyleId,
            updateBasedOn);
        if (updated is null)
        {
            baseStyles = BookStyleModel.EnsureBookStyles(baseStyles, out _);
            updated = BookStyleModel.UpdateParagraphStyle(
                baseStyles,
                styleId,
                alignment,
                lineHeightMultiplier,
                spaceBeforePt,
                spaceAfterPt,
                firstLineIndentPt,
                defaultTextStyleId,
                defaultMusicStyleId,
                basedOnStyleId,
                updateBasedOn);
        }

        if (updated is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.RefMissingStyle,
                $"Paragraph style '{styleId.Value}' was not found.",
                styleId.Value);
        }

        return ApplyTransaction(new EditTransaction(
            $"Update Paragraph Style ({styleId.Value})",
            [new UpdateDocumentStylesOperation(updated)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> UpdateTextStyleDefinition(
        StyleId styleId,
        string? fontFamily = null,
        double? fontSizePt = null,
        string? colorHex = null,
        bool? isBold = null,
        bool? isItalic = null,
        bool? isUnderline = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ClearPreeditCore();

        var baseStyles = CurrentSnapshot.Document.Styles;
        var updated = BookStyleModel.UpdateTextStyle(
            baseStyles,
            styleId,
            fontFamily,
            fontSizePt,
            colorHex,
            isBold,
            isItalic,
            isUnderline,
            basedOnStyleId,
            updateBasedOn);
        if (updated is null)
        {
            baseStyles = BookStyleModel.EnsureBookStyles(baseStyles, out _);
            updated = BookStyleModel.UpdateTextStyle(
                baseStyles,
                styleId,
                fontFamily,
                fontSizePt,
                colorHex,
                isBold,
                isItalic,
                isUnderline,
                basedOnStyleId,
                updateBasedOn);
        }

        if (updated is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.RefMissingStyle,
                $"Text style '{styleId.Value}' was not found.",
                styleId.Value);
        }

        return ApplyTransaction(new EditTransaction(
            $"Update Text Style ({styleId.Value})",
            [new UpdateDocumentStylesOperation(updated)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> ReplaceTextFontFamilies(
        IReadOnlySet<string> sourceFamilies,
        string replacementFamily)
    {
        ArgumentNullException.ThrowIfNull(sourceFamilies);
        if (string.IsNullOrWhiteSpace(replacementFamily))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.ContractInvalidFieldValue,
                "Replacement font family cannot be empty.");
        }

        ClearPreeditCore();

        var normalizedReplacement = replacementFamily.Trim();
        var baseStyles = CurrentSnapshot.Document.Styles;
        var updatedTextStyles = System.Collections.Immutable.ImmutableArray.CreateBuilder<TextStyle>(baseStyles.TextStyles.Length);
        var changedCount = 0;

        foreach (var style in baseStyles.TextStyles)
        {
            if (sourceFamilies.Contains(style.FontFamily)
                && !string.Equals(style.FontFamily, normalizedReplacement, StringComparison.Ordinal))
            {
                updatedTextStyles.Add(style with { FontFamily = normalizedReplacement });
                changedCount++;
            }
            else
            {
                updatedTextStyles.Add(style);
            }
        }

        if (changedCount == 0)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "No text styles matched the missing font families.");
        }

        var updatedStyles = baseStyles with { TextStyles = updatedTextStyles.MoveToImmutable() };
        return ApplyTransaction(new EditTransaction(
            $"Replace Missing Fonts ({normalizedReplacement})",
            [new UpdateDocumentStylesOperation(updatedStyles)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> UpdateMusicStyleDefinition(
        StyleId styleId,
        FontProfileId? fontProfileId = null,
        double? fontSizePt = null,
        string? primaryColorHex = null,
        string? rubricColorHex = null,
        double? clusterGapEm = null,
        StyleId? lyricsTextStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ClearPreeditCore();

        var baseStyles = CurrentSnapshot.Document.Styles;
        var updated = BookStyleModel.UpdateMusicStyle(
            baseStyles,
            styleId,
            fontProfileId,
            fontSizePt,
            primaryColorHex,
            rubricColorHex,
            clusterGapEm,
            lyricsTextStyleId,
            basedOnStyleId,
            updateBasedOn);
        if (updated is null)
        {
            baseStyles = BookStyleModel.EnsureBookStyles(baseStyles, out _);
            updated = BookStyleModel.UpdateMusicStyle(
                baseStyles,
                styleId,
                fontProfileId,
                fontSizePt,
                primaryColorHex,
                rubricColorHex,
                clusterGapEm,
                lyricsTextStyleId,
                basedOnStyleId,
                updateBasedOn);
        }

        if (updated is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.RefMissingStyle,
                $"Music style '{styleId.Value}' was not found.",
                styleId.Value);
        }

        return ApplyTransaction(new EditTransaction(
            $"Update Music Style ({styleId.Value})",
            [new UpdateDocumentStylesOperation(updated)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> InsertPageBreak()
        => InsertStructuralBreakBlock(new PageBreakBlock(BlockId.New()), "Insert Page Break");

    public Result<DocumentEditResult, Diagnostic> InsertChapterBreak(
        string? title = null,
        ChapterPagePolicy pagePolicy = ChapterPagePolicy.NextPage)
        => InsertStructuralBreakBlock(
            new ChapterBreakBlock(BlockId.New(), title, pagePolicy, startsNewMusicSection: false),
            "Insert Chapter Break");

    public Result<DocumentEditResult, Diagnostic> UpdateChapterBreak(
        BlockId blockId,
        string? title = null,
        bool updateTitle = false,
        ChapterPagePolicy? pagePolicy = null)
    {
        ClearPreeditCore();
        return ApplyTransaction(new EditTransaction(
            "Update Chapter Break",
            [new UpdateChapterBreakOperation(blockId, title, updateTitle, pagePolicy)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> UpdatePageSettings(PageSettings pageSettings)
    {
        ArgumentNullException.ThrowIfNull(pageSettings);
        ClearPreeditCore();
        return ApplyTransaction(new EditTransaction(
            "Update Page Settings",
            [new UpdatePageSettingsOperation(pageSettings)],
            Selection));
    }

    public Result<DocumentEditResult?, Diagnostic> SetTableOfContentsEnabled(
        bool enabled,
        string title = "Table of Contents",
        int maxHeadingLevel = 3,
        bool includePageNumbers = true)
    {
        ClearPreeditCore();

        var effectiveTitle = string.IsNullOrWhiteSpace(title) ? "Table of Contents" : title.Trim();
        var effectiveMaxLevel = Math.Clamp(maxHeadingLevel, 1, 6);

        if (enabled)
        {
            if (ActiveTocBlock is { } existing)
            {
                if (string.Equals(existing.Title, effectiveTitle, StringComparison.Ordinal) &&
                    existing.MaxHeadingLevel == effectiveMaxLevel &&
                    existing.IncludePageNumbers == includePageNumbers)
                {
                    return Result.Ok<DocumentEditResult?>(null);
                }

                var updateResult = ApplyTransaction(new EditTransaction(
                    "Update Table of Contents",
                    [new UpdateTocBlockOperation(existing.Id, effectiveTitle, effectiveMaxLevel, includePageNumbers)],
                    Selection));
                return updateResult.IsSuccess
                    ? Result.Ok<DocumentEditResult?>(updateResult.Value)
                    : Result.Fail<DocumentEditResult?>(updateResult.Error);
            }

            var previousSelection = Selection;
            var insertResult = ApplyTransaction(new EditTransaction(
                "Enable Table of Contents",
                [new InsertBlockOperation(0, new TocBlock(BlockId.New(), effectiveTitle, effectiveMaxLevel, includePageNumbers))],
                Selection));
            if (insertResult.IsFailure)
            {
                return Result.Fail<DocumentEditResult?>(insertResult.Error);
            }

            if (CurrentSnapshot.Document.Blocks.Any(b => b.Id == previousSelection.Active.BlockId))
            {
                MoveCaret(previousSelection.Active);
            }

            return Result.Ok<DocumentEditResult?>(insertResult.Value);
        }

        var tocBlocks = CurrentSnapshot.Document.Blocks.OfType<TocBlock>().ToArray();
        if (tocBlocks.Length == 0)
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        var doc = CurrentSnapshot.Document;
        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        if (doc.Blocks.Length <= tocBlocks.Length)
        {
            ops.Add(new InsertBlockOperation(
                doc.Blocks.Length,
                new FlowParagraph(BlockId.New(), doc.Styles.DefaultParagraphStyleId)));
        }

        foreach (var toc in tocBlocks)
        {
            ops.Add(new DeleteBlockOperation(toc.Id));
        }

        var disableResult = ApplyTransaction(new EditTransaction(
            "Disable Table of Contents",
            ops.ToImmutable(),
            Selection));
        return disableResult.IsSuccess
            ? Result.Ok<DocumentEditResult?>(disableResult.Value)
            : Result.Fail<DocumentEditResult?>(disableResult.Error);
    }

    public Result<DocumentEditResult?, Diagnostic> UpdateTableOfContents(
        string title,
        int maxHeadingLevel,
        bool includePageNumbers)
    {
        if (ActiveTocBlock is null)
        {
            return Result.Fail<DocumentEditResult?>(
                DiagnosticCodes.EditTargetNotFound,
                "Document does not contain a Table of Contents block.");
        }

        return SetTableOfContentsEnabled(true, title, maxHeadingLevel, includePageNumbers);
    }

    public Result<DocumentEditResult, Diagnostic> UpdateDecorationBlock(
        BlockId blockId,
        double? widthPt = null,
        double? heightPt = null,
        ParagraphAlignment? alignment = null,
        string? altText = null,
        bool updateAltText = false,
        bool preserveAspectRatio = true)
    {
        ClearPreeditCore();

        DecorationBlock? existing = null;
        foreach (var block in CurrentSnapshot.Document.Blocks)
        {
            if (block.Id == blockId && block is DecorationBlock dec)
            {
                existing = dec;
                break;
            }
        }

        if (existing is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                $"DecorationBlock '{blockId.Value}' not found.",
                blockId.Value);
        }

        var nextWidth = widthPt;
        var nextHeight = heightPt;
        if (preserveAspectRatio && (widthPt.HasValue || heightPt.HasValue) && !(widthPt.HasValue && heightPt.HasValue))
        {
            var (scaledW, scaledH) = ImageAssetImportData.ScaleRetainingAspectRatio(
                existing.WidthPt,
                existing.HeightPt,
                widthPt,
                heightPt);
            nextWidth = scaledW;
            nextHeight = scaledH;
        }

        return ApplyTransaction(new EditTransaction(
            "Update Decoration",
            [new UpdateDecorationBlockOperation(blockId, nextWidth, nextHeight, alignment, altText, updateAltText)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> StartNewChant(
        string? name = null,
        PitchDescriptor? initialPitch = null,
        ScaleProfileRef? scaleProfile = null,
        double tempoBpm = 72.0,
        IsonPolicy? isonPolicy = null,
        StyleId? defaultMusicStyleId = null,
        FontProfileId? defaultFontProfileId = null,
        bool insertContextNode = true)
    {
        ClearPreeditCore();
        _pendingTextStyleOverride = null;

        var doc = CurrentSnapshot.Document;
        var nextIndex = doc.MusicSections.Length + 1;
        var sectionName = string.IsNullOrWhiteSpace(name) ? $"Chant {nextIndex}" : name.Trim();
        var effectiveMusicStyleId = defaultMusicStyleId ?? doc.Styles.DefaultMusicStyleId;
        var effectiveFontProfileId = defaultFontProfileId
            ?? doc.Styles.ResolveMusicStyle(effectiveMusicStyleId)?.FontProfileId
            ?? FontProfileId.DefaultEzPsaltica;
        var section = new MusicSection(
            MusicSectionId.New(),
            sectionName,
            initialPitch ?? PitchDescriptor.Pa,
            scaleProfile ?? ScaleProfileRef.DiatonicDefault,
            tempoBpm,
            isonPolicy ?? IsonPolicy.Default,
            effectiveMusicStyleId,
            effectiveFontProfileId);

        var caret = CaretNavigator.Normalize(doc, Caret);
        var blockIdx = -1;
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id == caret.BlockId)
            {
                blockIdx = i;
                break;
            }
        }

        if (blockIdx >= 0 && doc.Blocks[blockIdx] is FlowParagraph targetPara)
        {
            return ApplyTransaction(new EditTransaction(
                $"Start New Chant ({sectionName})",
                [new StartNewChantOperation(targetPara.Id, caret, section, insertContextNode)],
                Selection));
        }

        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        BlockId targetBlockId;
        CaretPosition targetCaret;

        if (blockIdx >= 0 && blockIdx + 1 < doc.Blocks.Length && doc.Blocks[blockIdx + 1] is FlowParagraph nextPara)
        {
            targetBlockId = nextPara.Id;
            targetCaret = CaretPosition.AtBlockStart(nextPara.Id);
        }
        else
        {
            var newParaId = BlockId.New();
            var newPara = new FlowParagraph(newParaId, doc.Styles.DefaultParagraphStyleId);
            var insertAt = blockIdx >= 0 ? blockIdx + 1 : doc.Blocks.Length;
            ops.Add(new InsertBlockOperation(insertAt, newPara));
            targetBlockId = newParaId;
            targetCaret = CaretPosition.AtBlockStart(newParaId);
        }

        ops.Add(new StartNewChantOperation(targetBlockId, targetCaret, section, insertContextNode));
        return ApplyTransaction(new EditTransaction(
            $"Start New Chant ({sectionName})",
            ops.ToImmutable(),
            Selection));
    }

    public bool NavigateToBlock(BlockId blockId)
    {
        var doc = CurrentSnapshot.Document;
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id != blockId)
            {
                continue;
            }

            if (doc.Blocks[i] is FlowParagraph para)
            {
                MoveCaret(para.Inlines.Length > 0
                    ? CaretPosition.BeforeInline(para.Id, para.Inlines[0].Id)
                    : CaretPosition.AtBlockStart(para.Id));
                return true;
            }

            if (i + 1 < doc.Blocks.Length && doc.Blocks[i + 1] is FlowParagraph nextPara)
            {
                MoveCaret(nextPara.Inlines.Length > 0
                    ? CaretPosition.BeforeInline(nextPara.Id, nextPara.Inlines[0].Id)
                    : CaretPosition.AtBlockStart(nextPara.Id));
                return true;
            }

            MoveCaret(CaretPosition.AtBlockStart(blockId));
            return true;
        }

        return false;
    }

    private Result<DocumentEditResult, Diagnostic> InsertStructuralBreakBlock(
        DocumentBlock breakBlock,
        string description)
    {
        ClearPreeditCore();
        _pendingTextStyleOverride = null;

        var doc = CurrentSnapshot.Document;
        var caret = CaretNavigator.Normalize(doc, Caret);
        var blockIdx = -1;
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id == caret.BlockId)
            {
                blockIdx = i;
                break;
            }
        }

        if (blockIdx < 0)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                $"Block '{caret.BlockId.Value}' not found.");
        }

        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        BlockId? followingParaId = null;

        if (doc.Blocks[blockIdx] is FlowParagraph currentPara)
        {
            var isAtStart = CaretNavigator.AreLogicallyEquivalent(doc, caret, CaretNavigator.MoveToParagraphStart(doc, caret));
            var isAtEnd = CaretNavigator.AreLogicallyEquivalent(doc, caret, CaretNavigator.MoveToParagraphEnd(doc, caret));

            if (currentPara.Inlines.IsEmpty)
            {
                ops.Add(new InsertBlockOperation(blockIdx, breakBlock));
                followingParaId = currentPara.Id;
            }
            else if (isAtStart)
            {
                ops.Add(new InsertBlockOperation(blockIdx, breakBlock));
                followingParaId = currentPara.Id;
            }
            else if (isAtEnd)
            {
                ops.Add(new InsertBlockOperation(blockIdx + 1, breakBlock));
                if (blockIdx + 1 < doc.Blocks.Length && doc.Blocks[blockIdx + 1] is FlowParagraph existingNext)
                {
                    followingParaId = existingNext.Id;
                }
                else
                {
                    var newPara = new FlowParagraph(BlockId.New(), doc.Styles.DefaultParagraphStyleId);
                    ops.Add(new InsertBlockOperation(blockIdx + 2, newPara));
                    followingParaId = newPara.Id;
                }
            }
            else
            {
                var rightParaId = BlockId.New();
                ops.Add(new SplitParagraphOperation(currentPara.Id, caret, rightParaId));
                ops.Add(new InsertBlockOperation(blockIdx + 1, breakBlock));
                followingParaId = rightParaId;
            }
        }
        else
        {
            ops.Add(new InsertBlockOperation(blockIdx + 1, breakBlock));
            if (blockIdx + 1 < doc.Blocks.Length && doc.Blocks[blockIdx + 1] is FlowParagraph existingNext)
            {
                followingParaId = existingNext.Id;
            }
            else
            {
                var newPara = new FlowParagraph(BlockId.New(), doc.Styles.DefaultParagraphStyleId);
                ops.Add(new InsertBlockOperation(blockIdx + 2, newPara));
                followingParaId = newPara.Id;
            }
        }

        var result = ApplyTransaction(new EditTransaction(
            description,
            ops.ToImmutable(),
            Selection));

        if (result.IsSuccess && followingParaId is { } targetId)
        {
            var nextCaret = CaretPosition.AtBlockStart(targetId);
            Selection = DocumentSelection.Collapsed(CaretNavigator.Normalize(CurrentSnapshot.Document, nextCaret));
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    public Result<DocumentEditResult?, Diagnostic> ApplyTextStyle(TextStyle targetStyle)
    {
        ArgumentNullException.ThrowIfNull(targetStyle);
        ClearPreeditCore();

        if (!Selection.IsCollapsed)
        {
            var planResult = FreeTextEditPlanner.PlanApplyTextStyleToSelection(
                CurrentSnapshot.Document,
                Selection,
                targetStyle);
            if (planResult.IsFailure)
            {
                return Result.Fail<DocumentEditResult?>(planResult.Error);
            }

            var plan = planResult.Value;
            if (!plan.HasChanges)
            {
                _pendingTextStyleOverride = targetStyle;
                StateChanged?.Invoke(this, EventArgs.Empty);
                return Result.Ok<DocumentEditResult?>(null);
            }

            var editResult = ApplyTransaction(new EditTransaction(
                $"Apply Text Style ({targetStyle.Name})",
                plan.Operations,
                Selection));
            if (editResult.IsFailure)
            {
                return Result.Fail<DocumentEditResult?>(editResult.Error);
            }

            if (plan.SelectionAfter is { } styledSelection)
            {
                Selection = CaretNavigator.NormalizeSelection(CurrentSnapshot.Document, styledSelection);
            }

            _pendingTextStyleOverride = targetStyle;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return Result.Ok<DocumentEditResult?>(editResult.Value);
        }

        _pendingTextStyleOverride = targetStyle;
        _history.BreakCoalescing();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok<DocumentEditResult?>(null);
    }

    public Result<DocumentEditResult?, Diagnostic> ApplyTextStylePreset(StyleId styleId)
    {
        if (!FreeTextStyleModel.TryResolvePresetStyle(CurrentSnapshot.Document.Styles, styleId, out var style))
        {
            return Result.Fail<DocumentEditResult?>(
                DiagnosticCodes.RefMissingStyle,
                $"Text style '{styleId.Value}' was not found.",
                styleId.Value);
        }

        return ApplyTextStyle(style);
    }

    public Result<DocumentEditResult?, Diagnostic> ToggleBold()
    {
        var current = ActiveTextStyle;
        var next = FreeTextStyleModel.ResolveOrBuildVariantStyle(
            CurrentSnapshot.Document.Styles,
            current,
            isBold: !current.IsBold);
        return ApplyTextStyle(next);
    }

    public Result<DocumentEditResult?, Diagnostic> ToggleItalic()
    {
        var current = ActiveTextStyle;
        var next = FreeTextStyleModel.ResolveOrBuildVariantStyle(
            CurrentSnapshot.Document.Styles,
            current,
            isItalic: !current.IsItalic);
        return ApplyTextStyle(next);
    }

    public Result<DocumentEditResult?, Diagnostic> ToggleUnderline()
    {
        var current = ActiveTextStyle;
        var next = FreeTextStyleModel.ResolveOrBuildVariantStyle(
            CurrentSnapshot.Document.Styles,
            current,
            isUnderline: !current.IsUnderline);
        return ApplyTextStyle(next);
    }

    public Result<DocumentEditResult?, Diagnostic> SetTextColor(string colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return Result.Fail<DocumentEditResult?>(
                DiagnosticCodes.EditInvalidRange,
                "Text color cannot be empty.");
        }

        var current = ActiveTextStyle;
        var next = FreeTextStyleModel.ResolveOrBuildVariantStyle(
            CurrentSnapshot.Document.Styles,
            current,
            colorHex: colorHex);
        return ApplyTextStyle(next);
    }

    public Result<DocumentEditResult, Diagnostic> ApplyTextStyleToRun(
        BlockId blockId,
        InlineId textRunId,
        TextStyle targetStyle)
    {
        ArgumentNullException.ThrowIfNull(targetStyle);
        ClearPreeditCore();

        var updatedStyles = FreeTextStyleModel.EnsureStyleInDocument(CurrentSnapshot.Document.Styles, targetStyle, out var styleAdded);
        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        if (styleAdded)
        {
            ops.Add(new UpdateDocumentStylesOperation(updatedStyles));
        }

        ops.Add(new SetTextStyleOperation(blockId, textRunId, targetStyle.Id));
        return ApplyTransaction(new EditTransaction(
            $"Set Text Style ({targetStyle.Name})",
            ops.ToImmutable(),
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> InsertNeumeCluster(SignId baseSignId)
    {
        if (!_catalog.TryGetSign(baseSignId, out var entry) || entry is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown neume sign '{baseSignId.Value}'.",
                baseSignId.Value);
        }

        if (!entry.Compatibility.CanBeClusterBase || entry.SemanticRole == SemanticRole.MartyriaBase)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatInvalidClusterBase,
                $"Sign '{baseSignId.Value}' cannot be inserted as a NeumeCluster base.",
                baseSignId.Value);
        }

        ClearPreeditCore();

        var doc = CurrentSnapshot.Document;
        var sectionId = ResolveActiveSectionId(doc, Caret)
            ?? (doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : MusicSectionId.New());
        var effectiveFontProfileId = ResolveEffectiveMusicFontProfileId(doc, sectionId);
        var cluster = new NeumeCluster(
            InlineId.New(),
            sectionId,
            baseSignId,
            musicFontProfileId: effectiveFontProfileId);

        return InsertInlineNodeAtSelection($"Insert {entry.NameEn}", cluster);
    }

    public Result<DocumentEditResult, Diagnostic> InsertMartyria(
        SignId noteSignId,
        SignId? modeSignId = null,
        PitchDescriptor? targetPitchOverride = null)
    {
        if (!_catalog.TryGetSign(noteSignId, out var entry) || entry is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown martyria sign '{noteSignId.Value}'.",
                noteSignId.Value);
        }

        if (entry.Category != SignCategory.Martyria || entry.SemanticRole != SemanticRole.MartyriaBase)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatInvalidMartyriaSign,
                $"Sign '{noteSignId.Value}' is not a valid MartyriaBase sign.",
                noteSignId.Value);
        }

        ClearPreeditCore();

        var (defaultModeSign, defaultTargetPitch) = noteSignId.Value switch
        {
            "martyria.ni_note" => ((SignId?)new SignId("martyria.ni_sign"), PitchDescriptor.Ni),
            "martyria.pa_note" => ((SignId?)new SignId("martyria.pa_sign"), PitchDescriptor.Pa),
            "martyria.vu_note" => ((SignId?)new SignId("martyria.vu_sign"), PitchDescriptor.Vu),
            "martyria.ga_note" => ((SignId?)new SignId("martyria.ga_sign"), PitchDescriptor.Ga),
            "martyria.di_note" => ((SignId?)new SignId("martyria.di_sign"), PitchDescriptor.Di),
            "martyria.ke_note" => ((SignId?)new SignId("martyria.ke_sign"), PitchDescriptor.Ke),
            "martyria.zo_note" => ((SignId?)new SignId("martyria.zo_sign"), PitchDescriptor.Zo),
            "martyria.initial_diatonic_ni" => ((SignId?)null, PitchDescriptor.Ni),
            "martyria.initial_diatonic_pa" or "martyria.initial_hard_chromatic_pa" or "martyria.mode_pa" => ((SignId?)null, PitchDescriptor.Pa),
            "martyria.initial_diatonic_vu" or "martyria.initial_soft_chromatic_vu" or "martyria.mode_vu" => ((SignId?)null, PitchDescriptor.Vu),
            "martyria.initial_diatonic_ga" => ((SignId?)null, PitchDescriptor.Ga),
            "martyria.initial_diatonic_di" or "martyria.initial_soft_chromatic_di" or "martyria.mode_di" => ((SignId?)null, PitchDescriptor.Di),
            "martyria.initial_diatonic_ke" => ((SignId?)null, PitchDescriptor.Ke),
            "martyria.initial_diatonic_zo" or "martyria.mode_varys" => ((SignId?)null, PitchDescriptor.Zo),
            _ => ((SignId?)null, PitchDescriptor.Pa),
        };

        var doc = CurrentSnapshot.Document;
        var sectionId = ResolveActiveSectionId(doc, Caret)
            ?? (doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : MusicSectionId.New());
        var effectiveFontProfileId = ResolveEffectiveMusicFontProfileId(doc, sectionId);
        var martyria = new MartyriaNode(
            InlineId.New(),
            sectionId,
            noteSignId,
            modeSignId ?? defaultModeSign,
            targetPitchOverride ?? defaultTargetPitch,
            MartyriaRole.Verification,
            doc.Styles.DefaultMusicStyleId,
            musicFontProfileId: effectiveFontProfileId);

        return InsertInlineNodeAtSelection($"Insert {entry.NameEn}", martyria);
    }

    private FontProfileId ResolveEffectiveMusicFontProfileId(BookDocument doc, MusicSectionId sectionId)
    {
        StyleId? musicStyleId = doc.Styles.DefaultMusicStyleId;
        var activePara = doc.Blocks.OfType<FlowParagraph>().FirstOrDefault(b => b.Id == Caret.BlockId);
        if (activePara is not null)
        {
            var paraStyle = doc.Styles.ResolveParagraphStyle(activePara.ParagraphStyleId);
            if (paraStyle?.DefaultMusicStyleId is { } paraMusicStyleId)
            {
                musicStyleId = paraMusicStyleId;
            }
        }

        if (musicStyleId is { } resolvedStyleId &&
            doc.Styles.ResolveMusicStyle(resolvedStyleId) is { } musicStyle)
        {
            return musicStyle.FontProfileId;
        }

        var section = doc.MusicSections.FirstOrDefault(s => s.Id == sectionId);
        if (section?.DefaultFontProfileId is { } sectionProfileId)
        {
            return sectionProfileId;
        }

        return FontProfileId.DefaultEzPsaltica;
    }

    public Result<DocumentEditResult, Diagnostic> AddComponentToActiveCluster(
        SignId componentSignId,
        AnchorRole? anchorRole = null,
        int? addedBeats = null)
        => ApplyComponentToActiveCluster(componentSignId, anchorRole, replaceConflicting: false, addedBeats);

    public Result<DocumentEditResult, Diagnostic> ApplyComponentToActiveCluster(
        SignId componentSignId,
        AnchorRole? anchorRole = null,
        bool replaceConflicting = false,
        int? addedBeats = null)
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Insert or select a NeumeCluster before attaching a component.");
        }

        if (!_catalog.TryGetSign(componentSignId, out var entry) || entry is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown component sign '{componentSignId.Value}'.",
                componentSignId.Value);
        }

        if (!entry.Compatibility.CanBeComponent || entry.Category == SignCategory.IsonIndicator)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatInvalidComponentSign,
                $"Sign '{componentSignId.Value}' cannot be attached as a cluster component.",
                componentSignId.Value);
        }

        if (addedBeats is { } requestedAddedBeats && requestedAddedBeats < 1)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.ContractInvalidFieldValue,
                "AddedBeats must be at least 1.",
                componentSignId.Value);
        }

        ClearPreeditCore();

        var effectiveAnchor = anchorRole ?? (entry.AllowedAnchorRoles.Length > 0
            ? entry.AllowedAnchorRoles[0]
            : AnchorRole.Above);

        var newComponent = new SignComponent(
            ComponentId.New(),
            componentSignId,
            entry.SemanticRole,
            effectiveAnchor,
            addedBeats);

        if (replaceConflicting)
        {
            SignComponent? conflicting = null;
            foreach (var existing in cluster.Components)
            {
                if (existing.SignId == componentSignId ||
                    entry.Compatibility.MutuallyExclusiveWith.Contains(existing.SignId))
                {
                    conflicting = existing;
                    break;
                }
            }

            if (conflicting is not null)
            {
                return ApplyTransaction(new EditTransaction(
                    $"Replace {conflicting.SignId.Value} with {entry.NameEn}",
                    [
                        new UpdateComponentOperation(
                            blockId,
                            cluster.Id,
                            ComponentUpdateKind.Replace,
                            newComponent,
                            conflicting.Id),
                    ],
                    Selection));
            }
        }

        return ApplyTransaction(new EditTransaction(
            $"Add {entry.NameEn}",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Add,
                    newComponent),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> ReplaceComponentOnActiveCluster(
        ComponentId targetComponentId,
        SignId newComponentSignId,
        AnchorRole? anchorRole = null,
        int? addedBeats = null)
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before replacing a component.");
        }

        if (!_catalog.TryGetSign(newComponentSignId, out var entry) || entry is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown component sign '{newComponentSignId.Value}'.",
                newComponentSignId.Value);
        }

        if (!entry.Compatibility.CanBeComponent || entry.Category == SignCategory.IsonIndicator)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatInvalidComponentSign,
                $"Sign '{newComponentSignId.Value}' cannot be used as a cluster component.",
                newComponentSignId.Value);
        }

        if (addedBeats is { } requestedAddedBeats && requestedAddedBeats < 1)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.ContractInvalidFieldValue,
                "AddedBeats must be at least 1.",
                newComponentSignId.Value);
        }

        ClearPreeditCore();

        var effectiveAnchor = anchorRole ?? (entry.AllowedAnchorRoles.Length > 0
            ? entry.AllowedAnchorRoles[0]
            : AnchorRole.Above);

        var replacement = new SignComponent(
            ComponentId.New(),
            newComponentSignId,
            entry.SemanticRole,
            effectiveAnchor,
            addedBeats);

        return ApplyTransaction(new EditTransaction(
            $"Replace component with {entry.NameEn}",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Replace,
                    replacement,
                    targetComponentId),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> UpdateComponentAddedBeatsOnActiveCluster(
        ComponentId componentId,
        int addedBeats)
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before updating a component duration.");
        }

        if (addedBeats < 1)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.ContractInvalidFieldValue,
                "AddedBeats must be at least 1.",
                componentId.Value);
        }

        SignComponent? existing = null;
        foreach (var candidate in cluster.Components)
        {
            if (candidate.Id == componentId)
            {
                existing = candidate;
                break;
            }
        }

        if (existing is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                $"Component '{componentId.Value}' was not found on the active cluster.",
                componentId.Value);
        }

        ClearPreeditCore();

        var updated = existing with { AddedBeats = addedBeats };
        return ApplyTransaction(new EditTransaction(
            $"Update {existing.SignId.Value} duration (+{addedBeats})",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Replace,
                    updated,
                    componentId),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> RemoveComponentFromActiveCluster(ComponentId componentId)
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before removing a component.");
        }

        ClearPreeditCore();
        return ApplyTransaction(new EditTransaction(
            "Remove component",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Remove,
                    TargetComponentId: componentId),
            ],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> RemoveLastComponentFromActiveCluster()
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before removing a component.");
        }

        if (cluster.Components.IsEmpty)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Active NeumeCluster has no attached components to remove.",
                cluster.Id.Value);
        }

        ClearPreeditCore();
        var lastComponent = cluster.Components[^1];
        return ApplyTransaction(new EditTransaction(
            "Remove last component",
            [
                new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Remove,
                    TargetComponentId: lastComponent.Id),
            ],
            Selection));
    }

    public Result<DocumentEditResult?, Diagnostic> ClearAccidentalsOnActiveCluster()
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        var ops = System.Collections.Immutable.ImmutableArray.CreateBuilder<EditOperation>();
        foreach (var comp in cluster.Components)
        {
            if (_catalog.TryGetSign(comp.SignId, out var entry) &&
                entry is not null &&
                entry.Category == SignCategory.Accidental)
            {
                ops.Add(new UpdateComponentOperation(
                    blockId,
                    cluster.Id,
                    ComponentUpdateKind.Remove,
                    TargetComponentId: comp.Id));
            }
        }

        if (ops.Count == 0)
        {
            return Result.Ok<DocumentEditResult?>(null);
        }

        ClearPreeditCore();
        var result = ApplyTransaction(new EditTransaction(
            "Clear Accidentals",
            ops.ToImmutable(),
            Selection));

        return result.IsSuccess
            ? Result.Ok<DocumentEditResult?>(result.Value)
            : Result.Fail<DocumentEditResult?>(result.Error);
    }

    public Result<DocumentEditResult, Diagnostic> ApplyNeumeSign(SignId signId, bool replaceConflicting = false)
        => ApplyNeumeSign(signId, replaceConflicting, anchorRole: null, addedBeats: null);

    public Result<DocumentEditResult, Diagnostic> ApplyNeumeSign(
        SignId signId,
        bool replaceConflicting,
        AnchorRole? anchorRole,
        int? addedBeats = null)
    {
        if (!_catalog.TryGetSign(signId, out var entry) || entry is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown sign '{signId.Value}'.",
                signId.Value);
        }

        if (entry.SemanticRole == SemanticRole.MartyriaBase)
        {
            return InsertMartyria(signId);
        }

        if (entry.Compatibility.CanBeClusterBase)
        {
            return InsertNeumeCluster(signId);
        }

        if (entry.Compatibility.CanBeComponent && entry.Category != SignCategory.IsonIndicator)
        {
            return ApplyComponentToActiveCluster(signId, anchorRole: anchorRole, replaceConflicting: replaceConflicting, addedBeats: addedBeats);
        }

        return Result.Fail<DocumentEditResult>(
            DiagnosticCodes.CatInvalidComponentSign,
            $"Sign '{signId.Value}' cannot be applied in Neume mode.",
            signId.Value);
    }

    private enum ComputedMartyriaGenus
    {
        Diatonic = 0,
        SoftChromatic = 1,
        HardChromatic = 2,
        Enharmonic = 3,
    }

    /// <summary>
    /// Computes the current pitch at the caret by walking the active music section's
    /// initial pitch, scale profile, martyriai, neume interval steps, and attached fthoras up to the caret position.
    /// </summary>
    public PitchDescriptor ComputeCurrentPitchAtCaret()
        => ComputeCurrentPitchAndGenusAtCaret().Pitch;

    private (PitchDescriptor Pitch, ComputedMartyriaGenus Genus) ComputeCurrentPitchAndGenusAtCaret()
    {
        var doc = CurrentSnapshot.Document;
        var sectionId = ResolveActiveSectionId(doc, Caret)
            ?? (doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : (MusicSectionId?)null);

        var section = sectionId is { } sid
            ? doc.MusicSections.FirstOrDefault(s => s.Id == sid)
            : null;

        var initialPitch = section?.InitialPitch ?? PitchDescriptor.Pa;
        var absoluteStep = PitchToAbsoluteStep(initialPitch);
        var genus = ParseGenusFromScaleProfileId(section?.ScaleProfile.ProfileId);

        foreach (var block in doc.Blocks)
        {
            var isCaretBlock = block.Id == Caret.BlockId;
            if (block is FlowParagraph para)
            {
                if (isCaretBlock && Caret.InlineId is null && Caret.Boundary == InlineBoundary.Before)
                {
                    break;
                }

                foreach (var inline in para.Inlines)
                {
                    if (isCaretBlock &&
                        Caret.InlineId is { } targetId &&
                        inline.Id == targetId &&
                        Caret.Boundary == InlineBoundary.Before)
                    {
                        break;
                    }

                    if (inline is MusicContextNode ctxNode &&
                        (sectionId is null || ctxNode.MusicSectionId == sectionId))
                    {
                        if (ctxNode.ScaleProfile is { } sp)
                        {
                            genus = ParseGenusFromScaleProfileId(sp.ProfileId);
                        }

                        if (ctxNode.Pitch is { } p)
                        {
                            absoluteStep = PitchToAbsoluteStep(p);
                        }
                    }
                    else if (inline is MartyriaNode martyria &&
                        (sectionId is null || martyria.MusicSectionId == sectionId))
                    {
                        absoluteStep = PitchToAbsoluteStep(martyria.TargetPitch);
                        if (TryParseGenusFromMartyria(martyria, out var martyriaGenus))
                        {
                            genus = martyriaGenus;
                        }
                    }
                    else if (inline is NeumeCluster cluster &&
                        (sectionId is null || cluster.MusicSectionId == sectionId))
                    {
                        absoluteStep += GetSignStepDelta(cluster.BaseSignId);

                        foreach (var comp in cluster.Components)
                        {
                            if (TryApplyFthoraContext(comp.SignId, absoluteStep, out var nextStep, out var nextGenus))
                            {
                                absoluteStep = nextStep;
                                genus = nextGenus;
                            }
                        }
                    }

                    if (isCaretBlock &&
                        Caret.InlineId is { } afterTargetId &&
                        inline.Id == afterTargetId)
                    {
                        break;
                    }
                }
            }

            if (isCaretBlock)
            {
                break;
            }
        }

        return (AbsoluteStepToPitch(absoluteStep), genus);
    }

    /// <summary>
    /// Inserts the martyria matching the computed pitch and active fthora genus at the caret position.
    /// </summary>
    public Result<DocumentEditResult, Diagnostic> InsertComputedMartyria()
    {
        var (computedPitch, genus) = ComputeCurrentPitchAndGenusAtCaret();
        var noteSignId = computedPitch.StepName switch
        {
            "Ni" => (SignId?)new SignId("martyria.ni_note"),
            "Pa" => (SignId?)new SignId("martyria.pa_note"),
            "Vu" => (SignId?)new SignId("martyria.vu_note"),
            "Ga" => (SignId?)new SignId("martyria.ga_note"),
            "Di" => (SignId?)new SignId("martyria.di_note"),
            "Ke" => (SignId?)new SignId("martyria.ke_note"),
            "Zo" => (SignId?)new SignId("martyria.zo_note"),
            _ => null,
        };

        if (noteSignId is null ||
            !_catalog.TryGetSign(noteSignId.Value, out var entry) ||
            entry is null ||
            (entry.Status.Editing != EditingSupportStatus.Supported &&
             entry.Status.Display != DisplaySupportStatus.Validated))
        {
            return Result.Fail<DocumentEditResult>(Diagnostic.Warning(
                DiagnosticCodes.CatInvalidMartyriaSign,
                $"Computed pitch at caret is {computedPitch.StepName}, but no validated martyria sign is available."));
        }

        var modeSignId = ResolveMartyriaModeSignId(computedPitch, genus);
        if (modeSignId is { } candidateMode &&
            (!_catalog.TryGetSign(candidateMode, out var modeEntry) ||
             modeEntry is null ||
             (modeEntry.Status.Editing != EditingSupportStatus.Supported &&
              modeEntry.Status.Display != DisplaySupportStatus.Validated)))
        {
            modeSignId = null;
        }

        return InsertMartyria(noteSignId.Value, modeSignId, computedPitch);
    }

    private static ComputedMartyriaGenus ParseGenusFromScaleProfileId(string? profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            return ComputedMartyriaGenus.Diatonic;
        }

        return profileId.Trim() switch
        {
            "scale.chromatic.soft.byz72" => ComputedMartyriaGenus.SoftChromatic,
            "scale.chromatic.hard.byz72" => ComputedMartyriaGenus.HardChromatic,
            "scale.enharmonic.byz72" => ComputedMartyriaGenus.Enharmonic,
            _ => ComputedMartyriaGenus.Diatonic,
        };
    }

    private static bool TryParseGenusFromMartyria(MartyriaNode martyria, out ComputedMartyriaGenus genus)
    {
        var modeId = martyria.ModeSignId?.Value;
        var noteId = martyria.NoteSignId.Value;

        if ((modeId is not null && modeId.StartsWith("martyria.soft_chromatic_", StringComparison.Ordinal)) ||
            noteId.StartsWith("martyria.initial_soft_chromatic_", StringComparison.Ordinal))
        {
            genus = ComputedMartyriaGenus.SoftChromatic;
            return true;
        }

        if ((modeId is not null && modeId.StartsWith("martyria.hard_chromatic_", StringComparison.Ordinal)) ||
            noteId.StartsWith("martyria.initial_hard_chromatic_", StringComparison.Ordinal))
        {
            genus = ComputedMartyriaGenus.HardChromatic;
            return true;
        }

        if (noteId.StartsWith("martyria.initial_diatonic_", StringComparison.Ordinal))
        {
            genus = ComputedMartyriaGenus.Diatonic;
            return true;
        }

        genus = ComputedMartyriaGenus.Diatonic;
        return false;
    }

    private static bool TryApplyFthoraContext(
        SignId signId,
        int currentAbsoluteStep,
        out int nextAbsoluteStep,
        out ComputedMartyriaGenus nextGenus)
    {
        if (signId.Value == "fthora.diatonic_ni_high")
        {
            nextAbsoluteStep = 7; // Ni' (octave +1)
            nextGenus = ComputedMartyriaGenus.Diatonic;
            return true;
        }

        var mapped = signId.Value switch
        {
            "fthora.diatonic_ni" => ((int?)0, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_pa" => ((int?)1, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_vu" => ((int?)2, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_ga" => ((int?)3, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_di" => ((int?)4, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_ke" => ((int?)5, ComputedMartyriaGenus.Diatonic),
            "fthora.diatonic_zo" => ((int?)6, ComputedMartyriaGenus.Diatonic),
            "fthora.chromatic_soft_ni" => ((int?)0, ComputedMartyriaGenus.SoftChromatic),
            "fthora.chromatic_soft_di" => ((int?)4, ComputedMartyriaGenus.SoftChromatic),
            "fthora.chromatic_hard_pa" => ((int?)1, ComputedMartyriaGenus.HardChromatic),
            "fthora.chromatic_hard_di" => ((int?)4, ComputedMartyriaGenus.HardChromatic),
            "fthora.enharmonic_ajemi" => ((int?)3, ComputedMartyriaGenus.Enharmonic),
            _ => ((int?)null, ComputedMartyriaGenus.Diatonic),
        };

        if (mapped.Item1 is not { } targetStepInOctave)
        {
            nextAbsoluteStep = currentAbsoluteStep;
            nextGenus = ComputedMartyriaGenus.Diatonic;
            return false;
        }

        var stepInOctave = ((currentAbsoluteStep % 7) + 7) % 7;
        var octave = (currentAbsoluteStep - stepInOctave) / 7;
        nextAbsoluteStep = (octave * 7) + targetStepInOctave;
        nextGenus = mapped.Item2;
        return true;
    }

    private static SignId? ResolveMartyriaModeSignId(PitchDescriptor pitch, ComputedMartyriaGenus genus)
    {
        if (genus == ComputedMartyriaGenus.SoftChromatic)
        {
            return pitch.StepName switch
            {
                "Ni" => new SignId(pitch.OctaveOffset >= 1 ? "martyria.soft_chromatic_pa_sign" : "martyria.soft_chromatic_di_sign"),
                "Pa" => new SignId(pitch.OctaveOffset >= 1 ? "martyria.soft_chromatic_di_sign" : "martyria.soft_chromatic_pa_sign"),
                "Vu" or "Di" or "Zo" => new SignId("martyria.soft_chromatic_di_sign"),
                "Ga" or "Ke" => new SignId("martyria.soft_chromatic_pa_sign"),
                _ => null,
            };
        }

        if (genus == ComputedMartyriaGenus.HardChromatic)
        {
            return pitch.StepName switch
            {
                "Ni" => new SignId(pitch.OctaveOffset >= 1 ? "martyria.hard_chromatic_pa_sign" : "martyria.hard_chromatic_di_sign"),
                "Pa" => new SignId(pitch.OctaveOffset >= 1 ? "martyria.hard_chromatic_di_sign" : "martyria.hard_chromatic_pa_sign"),
                "Vu" or "Di" or "Zo" => new SignId("martyria.hard_chromatic_di_sign"),
                "Ga" or "Ke" => new SignId("martyria.hard_chromatic_pa_sign"),
                _ => null,
            };
        }

        return pitch.StepName switch
        {
            "Ni" => new SignId("martyria.ni_sign"),
            "Pa" => new SignId("martyria.pa_sign"),
            "Vu" => new SignId("martyria.vu_sign"),
            "Ga" => new SignId("martyria.ga_sign"),
            "Di" => new SignId("martyria.di_sign"),
            "Ke" => new SignId("martyria.ke_sign"),
            "Zo" => new SignId("martyria.zo_sign"),
            _ => null,
        };
    }

    private int GetSignStepDelta(SignId signId)
    {
        if (!_catalog.TryGetSign(signId, out var entry) || entry?.MinimalPlaybackHint is not { } hint)
        {
            return 0;
        }

        if (hint.StepDelta is { } delta)
        {
            return delta;
        }

        if (!hint.StepSequence.IsEmpty)
        {
            var sum = 0;
            foreach (var step in hint.StepSequence)
            {
                sum += step;
            }

            return sum;
        }

        return 0;
    }

    private static int PitchToAbsoluteStep(PitchDescriptor pitch)
    {
        var stepInOctave = pitch.StepName.ToUpperInvariant() switch
        {
            "NI" => 0,
            "PA" => 1,
            "VU" => 2,
            "GA" => 3,
            "DI" => 4,
            "KE" => 5,
            "ZO" => 6,
            _ => 1,
        };

        return (pitch.OctaveOffset * 7) + stepInOctave;
    }

    private static PitchDescriptor AbsoluteStepToPitch(int absoluteStep)
    {
        var stepInOctave = ((absoluteStep % 7) + 7) % 7;
        var octave = (absoluteStep - stepInOctave) / 7;
        var name = stepInOctave switch
        {
            0 => "Ni",
            1 => "Pa",
            2 => "Vu",
            3 => "Ga",
            4 => "Di",
            5 => "Ke",
            6 => "Zo",
            _ => "Pa",
        };

        return new PitchDescriptor(name, octave);
    }

    public Result<DocumentEditResult, Diagnostic> SetIsonOnActiveCluster(
        PitchDescriptor pitch,
        SignId? signId = null,
        bool advanceToNextCluster = false)
    {
        ArgumentNullException.ThrowIfNull(pitch);

        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before setting ison.");
        }

        var effectiveSignId = signId ?? new SignId($"ison.{pitch.StepName.ToLowerInvariant()}");
        var validation = ValidateIsonTargetCluster(cluster, effectiveSignId, IsonChangeKind.Set);
        if (validation.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(validation.Error);
        }

        ClearPreeditCore();
        var result = ApplyTransaction(new EditTransaction(
            $"Set Ison {pitch.StepName}",
            [new SetIsonOperation(blockId, cluster.Id, IsonChange.Set(pitch, effectiveSignId))],
            Selection));

        if (result.IsSuccess && advanceToNextCluster)
        {
            _ = MoveToNextClusterInSection();
        }

        return result;
    }

    public Result<DocumentEditResult, Diagnostic> StopIsonOnActiveCluster(
        SignId? signId = null,
        bool advanceToNextCluster = false)
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before stopping ison.");
        }

        var effectiveSignId = signId ?? new SignId("ison.stop");
        var validation = ValidateIsonTargetCluster(cluster, effectiveSignId, IsonChangeKind.Stop);
        if (validation.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(validation.Error);
        }

        ClearPreeditCore();
        var result = ApplyTransaction(new EditTransaction(
            "Stop Ison",
            [new SetIsonOperation(blockId, cluster.Id, IsonChange.Stop(effectiveSignId))],
            Selection));

        if (result.IsSuccess && advanceToNextCluster)
        {
            _ = MoveToNextClusterInSection();
        }

        return result;
    }

    public Result<DocumentEditResult, Diagnostic> ClearIsonOnActiveCluster()
    {
        if (!TryResolveActiveCluster(out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before clearing ison.");
        }

        if (cluster.IsonChange is null)
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Active NeumeCluster has no local ison marker to clear.",
                cluster.Id.Value);
        }

        ClearPreeditCore();
        return ApplyTransaction(new EditTransaction(
            "Clear Ison",
            [new SetIsonOperation(blockId, cluster.Id, null)],
            Selection));
    }

    public Result<DocumentEditResult, Diagnostic> ApplyIsonSign(
        SignId signId,
        bool advanceToNextCluster = false)
    {
        var resolved = IsonKeyMap.ResolveIsonChange(_catalog, signId);
        if (resolved.IsFailure)
        {
            return Result.Fail<DocumentEditResult>(resolved.Error);
        }

        var change = resolved.Value;
        return change.Kind == IsonChangeKind.Stop
            ? StopIsonOnActiveCluster(change.SignId, advanceToNextCluster)
            : SetIsonOnActiveCluster(change.Pitch!, change.SignId, advanceToNextCluster);
    }

    /// <summary>
    /// Advances to the next ison-eligible <see cref="NeumeCluster"/> in the active <see cref="MusicSection"/>
    /// without mutating the document or adding an Undo entry.
    /// </summary>
    public IsonNavigationResult MoveToNextClusterInSection()
    {
        ClearPreeditCore();
        _history.BreakCoalescing();

        var doc = CurrentSnapshot.Document;
        var currentCaret = CaretNavigator.Normalize(doc, Selection.Active);
        var sectionClusters = CollectIsonClustersInActiveSection(doc, currentCaret, out var currentIndexInSection);

        if (sectionClusters.Count == 0)
        {
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        if (currentIndexInSection >= 0 && currentIndexInSection < sectionClusters.Count - 1)
        {
            var next = sectionClusters[currentIndexInSection + 1];
            var nextCaret = CaretPosition.AfterInline(next.BlockId, next.Cluster.Id);
            Selection = DocumentSelection.Collapsed(nextCaret);
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.Moved, nextCaret, false);
        }

        if (currentIndexInSection < 0)
        {
            var following = FindFirstIsonClusterAfterCaret(doc, currentCaret, sectionClusters);
            if (following is not null)
            {
                var nextCaret = CaretPosition.AfterInline(following.Value.BlockId, following.Value.Cluster.Id);
                Selection = DocumentSelection.Collapsed(nextCaret);
                IsEndOfSectionIndicatorVisible = false;
                StateChanged?.Invoke(this, EventArgs.Empty);
                return new IsonNavigationResult(IsonNavigationOutcome.Moved, nextCaret, false);
            }

            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        var last = sectionClusters[^1];
        var lastCaret = CaretPosition.AfterInline(last.BlockId, last.Cluster.Id);
        Selection = DocumentSelection.Collapsed(lastCaret);
        IsEndOfSectionIndicatorVisible = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new IsonNavigationResult(IsonNavigationOutcome.ReachedEndOfSection, lastCaret, true);
    }

    /// <summary>
    /// Moves to the previous ison-eligible <see cref="NeumeCluster"/> in the active <see cref="MusicSection"/>
    /// without mutating the document or adding an Undo entry.
    /// </summary>
    public IsonNavigationResult MoveToPreviousClusterInSection()
    {
        ClearPreeditCore();
        _history.BreakCoalescing();

        var doc = CurrentSnapshot.Document;
        var currentCaret = CaretNavigator.Normalize(doc, Selection.Active);
        var sectionClusters = CollectIsonClustersInActiveSection(doc, currentCaret, out var currentIndexInSection);

        if (sectionClusters.Count == 0)
        {
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        if (currentIndexInSection > 0)
        {
            var prev = sectionClusters[currentIndexInSection - 1];
            var prevCaret = CaretPosition.AfterInline(prev.BlockId, prev.Cluster.Id);
            Selection = DocumentSelection.Collapsed(prevCaret);
            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.Moved, prevCaret, false);
        }

        if (currentIndexInSection < 0)
        {
            var preceding = FindLastIsonClusterBeforeCaret(doc, currentCaret, sectionClusters);
            if (preceding is not null)
            {
                var prevCaret = CaretPosition.AfterInline(preceding.Value.BlockId, preceding.Value.Cluster.Id);
                Selection = DocumentSelection.Collapsed(prevCaret);
                IsEndOfSectionIndicatorVisible = false;
                StateChanged?.Invoke(this, EventArgs.Empty);
                return new IsonNavigationResult(IsonNavigationOutcome.Moved, prevCaret, false);
            }

            IsEndOfSectionIndicatorVisible = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new IsonNavigationResult(IsonNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        var first = sectionClusters[0];
        var firstCaret = CaretPosition.AfterInline(first.BlockId, first.Cluster.Id);
        Selection = DocumentSelection.Collapsed(firstCaret);
        IsEndOfSectionIndicatorVisible = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new IsonNavigationResult(IsonNavigationOutcome.ReachedStartOfSection, firstCaret, false);
    }

    private Result<Unit, Diagnostic> ValidateIsonTargetCluster(
        NeumeCluster cluster,
        SignId isonSignId,
        IsonChangeKind expectedKind)
    {
        if (!_catalog.TryGetSign(isonSignId, out var isonEntry) || isonEntry is null)
        {
            return Result.Fail<Unit>(
                DiagnosticCodes.CatUnknownSignId,
                $"Unknown ison sign '{isonSignId.Value}'.",
                isonSignId.Value);
        }

        if (isonEntry.Category != SignCategory.IsonIndicator ||
            (expectedKind == IsonChangeKind.Set && string.Equals(isonSignId.Value, "ison.stop", StringComparison.Ordinal)) ||
            (expectedKind == IsonChangeKind.Stop && !string.Equals(isonSignId.Value, "ison.stop", StringComparison.Ordinal)))
        {
            return Result.Fail<Unit>(
                DiagnosticCodes.CatInvalidIsonChange,
                $"Sign '{isonSignId.Value}' is not valid for IsonChange.{expectedKind}.",
                isonSignId.Value);
        }

        if (_catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) && baseEntry is not null)
        {
            var baseAllowsIson = baseEntry.AllowedAnchorRoles.Contains(AnchorRole.Ison);
            var categoryAllowed = isonEntry.Compatibility.RequiredBaseCategories.IsEmpty ||
                                  isonEntry.Compatibility.RequiredBaseCategories.Contains(baseEntry.Category);
            if (!baseAllowsIson || !categoryAllowed)
            {
                return Result.Fail<Unit>(
                    DiagnosticCodes.CatIncompatibleBaseCategory,
                    $"Ison cannot be attached to '{cluster.BaseSignId.Value}' ({baseEntry.Category}).",
                    cluster.Id.Value);
            }
        }

        return Result.Ok();
    }

    private bool SupportsIsonAnchor(NeumeCluster cluster)
    {
        if (!_catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
        {
            return true;
        }

        return baseEntry.AllowedAnchorRoles.Contains(AnchorRole.Ison);
    }

    private List<(BlockId BlockId, NeumeCluster Cluster)> CollectIsonClustersInActiveSection(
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

        var activeClusterId = TryResolveActiveCluster(out _, out var activeCluster)
            ? (InlineId?)activeCluster.Id
            : null;

        foreach (var block in doc.Blocks)
        {
            if (block is not FlowParagraph para)
            {
                continue;
            }

            foreach (var inline in para.Inlines)
            {
                if (inline is NeumeCluster cluster &&
                    cluster.MusicSectionId == activeSectionId.Value &&
                    SupportsIsonAnchor(cluster))
                {
                    if (activeClusterId == cluster.Id)
                    {
                        currentIndexInSection = result.Count;
                    }

                    result.Add((para.Id, cluster));
                }
            }
        }

        return result;
    }

    private static (BlockId BlockId, NeumeCluster Cluster)? FindFirstIsonClusterAfterCaret(
        BookDocument doc,
        CaretPosition caret,
        List<(BlockId BlockId, NeumeCluster Cluster)> sectionClusters)
    {
        var eligibleIds = new HashSet<InlineId>(sectionClusters.Count);
        foreach (var item in sectionClusters)
        {
            eligibleIds.Add(item.Cluster.Id);
        }

        var caretPassed = false;
        foreach (var block in doc.Blocks)
        {
            var isCaretBlockWithoutInline = block.Id == caret.BlockId && caret.InlineId is null;
            if (isCaretBlockWithoutInline && caret.Boundary == InlineBoundary.Before)
            {
                caretPassed = true;
            }

            if (block is FlowParagraph para)
            {
                foreach (var inline in para.Inlines)
                {
                    var isCaretInline = block.Id == caret.BlockId && caret.InlineId == inline.Id;
                    if (isCaretInline && caret.Boundary == InlineBoundary.Before)
                    {
                        caretPassed = true;
                    }

                    if (caretPassed && inline is NeumeCluster nc && eligibleIds.Contains(nc.Id))
                    {
                        return (para.Id, nc);
                    }

                    if (isCaretInline)
                    {
                        caretPassed = true;
                    }
                }
            }

            if (isCaretBlockWithoutInline && caret.Boundary == InlineBoundary.After)
            {
                caretPassed = true;
            }
        }

        return null;
    }

    private static (BlockId BlockId, NeumeCluster Cluster)? FindLastIsonClusterBeforeCaret(
        BookDocument doc,
        CaretPosition caret,
        List<(BlockId BlockId, NeumeCluster Cluster)> sectionClusters)
    {
        var eligibleIds = new HashSet<InlineId>(sectionClusters.Count);
        foreach (var item in sectionClusters)
        {
            eligibleIds.Add(item.Cluster.Id);
        }

        (BlockId BlockId, NeumeCluster Cluster)? lastSeen = null;
        foreach (var block in doc.Blocks)
        {
            var isCaretBlockWithoutInline = block.Id == caret.BlockId && caret.InlineId is null;
            if (isCaretBlockWithoutInline && caret.Boundary == InlineBoundary.Before)
            {
                return lastSeen;
            }

            if (block is FlowParagraph para)
            {
                foreach (var inline in para.Inlines)
                {
                    var isCaretInline = block.Id == caret.BlockId && caret.InlineId == inline.Id;
                    if (isCaretInline && caret.Boundary == InlineBoundary.Before)
                    {
                        return lastSeen;
                    }

                    if (inline is NeumeCluster nc && eligibleIds.Contains(nc.Id))
                    {
                        lastSeen = (para.Id, nc);
                    }

                    if (isCaretInline)
                    {
                        return lastSeen;
                    }
                }
            }

            if (isCaretBlockWithoutInline && caret.Boundary == InlineBoundary.After)
            {
                return lastSeen;
            }
        }

        return lastSeen;
    }

    private Result<DocumentEditResult, Diagnostic> InsertInlineNodeAtSelection(string description, InlineNode node)
    {
        if (!Selection.IsCollapsed)
        {
            var deleteOnlyTx = new EditTransaction(
                "Delete Selection",
                [new DeleteSelectionOperation(Selection)],
                Selection);
            var dryRun = DocumentReducer.Apply(CurrentSnapshot, deleteOnlyTx, _catalog);
            if (dryRun.IsFailure)
            {
                return dryRun;
            }

            var postCaret = dryRun.Value.SelectionRemap.SelectionAfter.Active;
            return ApplyTransaction(new EditTransaction(
                description,
                [
                    new DeleteSelectionOperation(Selection),
                    new InsertInlinesAtCaretOperation(postCaret, [node], remapMusicalSectionToContext: true),
                ],
                Selection));
        }

        return ApplyTransaction(new EditTransaction(
            description,
            [new InsertInlinesAtCaretOperation(Caret, [node], remapMusicalSectionToContext: true)],
            Selection));
    }

    /// <summary>
    /// Resolves the deterministic starting <see cref="NeumeCluster"/> for Play-from-Neume playback:
    /// the first cluster inside a non-collapsed selection, or the active/targeted/immediately-following
    /// cluster for a collapsed caret.
    /// </summary>
    public bool TryResolvePlaybackStartCluster(out BlockId blockId, out NeumeCluster cluster)
    {
        var doc = CurrentSnapshot.Document;

        if (!Selection.IsCollapsed)
        {
            var extracted = ClipboardPlanner.ExtractFragment(doc, Selection);
            if (extracted.IsSuccess && extracted.Value.SemanticFragment is { } fragment)
            {
                foreach (var block in fragment.Blocks)
                {
                    if (block is not FlowParagraph fragmentPara)
                    {
                        continue;
                    }

                    foreach (var inline in fragmentPara.Inlines)
                    {
                        if (inline is NeumeCluster selectedCluster)
                        {
                            blockId = fragmentPara.Id;
                            cluster = selectedCluster;
                            return true;
                        }
                    }
                }
            }

            blockId = default;
            cluster = null!;
            return false;
        }

        if (SelectedVisualTarget is { } visualTarget &&
            ValidateVisualTarget(doc, visualTarget, out var visualCluster, out _))
        {
            blockId = visualTarget.BlockId;
            cluster = visualCluster;
            return true;
        }

        if (TryResolveActiveCluster(out blockId, out cluster))
        {
            return true;
        }

        var normalized = CaretNavigator.Normalize(doc, Caret);
        FlowParagraph? paragraph = null;
        foreach (var block in doc.Blocks)
        {
            if (block.Id == normalized.BlockId && block is FlowParagraph fp)
            {
                paragraph = fp;
                break;
            }
        }

        if (paragraph is null)
        {
            blockId = default;
            cluster = null!;
            return false;
        }

        if (normalized.InlineId is null)
        {
            if (normalized.Boundary == InlineBoundary.Before &&
                paragraph.Inlines.Length > 0 &&
                paragraph.Inlines[0] is NeumeCluster firstCluster)
            {
                blockId = paragraph.Id;
                cluster = firstCluster;
                return true;
            }

            blockId = default;
            cluster = null!;
            return false;
        }

        var idx = -1;
        for (var i = 0; i < paragraph.Inlines.Length; i++)
        {
            if (paragraph.Inlines[i].Id == normalized.InlineId.Value)
            {
                idx = i;
                break;
            }
        }

        if (idx >= 0)
        {
            if (normalized.Boundary == InlineBoundary.Before &&
                paragraph.Inlines[idx] is NeumeCluster directBefore)
            {
                blockId = paragraph.Id;
                cluster = directBefore;
                return true;
            }

            var isAtInlineEnd = normalized.Boundary == InlineBoundary.After ||
                (normalized.Boundary == InlineBoundary.TextOffset &&
                 paragraph.Inlines[idx] is TextRun run &&
                 normalized.GraphemeOffset >= GraphemeHelper.GetGraphemeLength(run.Text));

            if (isAtInlineEnd &&
                idx + 1 < paragraph.Inlines.Length &&
                paragraph.Inlines[idx + 1] is NeumeCluster nextCluster)
            {
                blockId = paragraph.Id;
                cluster = nextCluster;
                return true;
            }
        }

        blockId = default;
        cluster = null!;
        return false;
    }

    private bool TryResolveActiveCluster(out BlockId blockId, out NeumeCluster cluster)
        => TryResolveActiveCluster(CurrentSnapshot.Document, Caret, out blockId, out cluster);

    private static bool TryResolveActiveCluster(
        BookDocument doc,
        CaretPosition caret,
        out BlockId blockId,
        out NeumeCluster cluster)
    {
        var normalized = CaretNavigator.Normalize(doc, caret);

        FlowParagraph? paragraph = null;
        foreach (var block in doc.Blocks)
        {
            if (block.Id == normalized.BlockId && block is FlowParagraph fp)
            {
                paragraph = fp;
                break;
            }
        }

        if (paragraph is null)
        {
            blockId = default;
            cluster = null!;
            return false;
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
                if (normalized.Boundary == InlineBoundary.After && paragraph.Inlines[idx] is NeumeCluster directCluster)
                {
                    blockId = paragraph.Id;
                    cluster = directCluster;
                    return true;
                }

                if ((normalized.Boundary == InlineBoundary.Before ||
                     (normalized.Boundary == InlineBoundary.TextOffset && normalized.GraphemeOffset == 0)) &&
                    idx > 0 &&
                    paragraph.Inlines[idx - 1] is NeumeCluster prevCluster)
                {
                    blockId = paragraph.Id;
                    cluster = prevCluster;
                    return true;
                }
            }
        }
        else if (normalized.Boundary == InlineBoundary.After &&
                 paragraph.Inlines.Length > 0 &&
                 paragraph.Inlines[^1] is NeumeCluster lastCluster)
        {
            blockId = paragraph.Id;
            cluster = lastCluster;
            return true;
        }

        blockId = default;
        cluster = null!;
        return false;
    }

    private bool TryResolveActiveMartyria(out BlockId blockId, out MartyriaNode martyria)
        => TryResolveActiveMartyria(CurrentSnapshot.Document, Caret, out blockId, out martyria);

    private static bool TryResolveActiveMartyria(
        BookDocument doc,
        CaretPosition caret,
        out BlockId blockId,
        out MartyriaNode martyria)
    {
        var normalized = CaretNavigator.Normalize(doc, caret);

        FlowParagraph? paragraph = null;
        foreach (var block in doc.Blocks)
        {
            if (block.Id == normalized.BlockId && block is FlowParagraph fp)
            {
                paragraph = fp;
                break;
            }
        }

        if (paragraph is null)
        {
            blockId = default;
            martyria = null!;
            return false;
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
                if (normalized.Boundary == InlineBoundary.After && paragraph.Inlines[idx] is MartyriaNode directMartyria)
                {
                    blockId = paragraph.Id;
                    martyria = directMartyria;
                    return true;
                }

                if ((normalized.Boundary == InlineBoundary.Before ||
                     (normalized.Boundary == InlineBoundary.TextOffset && normalized.GraphemeOffset == 0)) &&
                    idx > 0 &&
                    paragraph.Inlines[idx - 1] is MartyriaNode prevMartyria)
                {
                    blockId = paragraph.Id;
                    martyria = prevMartyria;
                    return true;
                }
            }
        }
        else if (normalized.Boundary == InlineBoundary.After &&
                 paragraph.Inlines.Length > 0 &&
                 paragraph.Inlines[^1] is MartyriaNode lastMartyria)
        {
            blockId = paragraph.Id;
            martyria = lastMartyria;
            return true;
        }

        blockId = default;
        martyria = null!;
        return false;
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
            SyncLyricsStateFromSelection();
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
            SyncLyricsStateFromSelection();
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
                SyncLyricsStateFromSelection();
                StateChanged?.Invoke(this, EventArgs.Empty);
                return new LyricsNavigationResult(LyricsNavigationOutcome.Moved, nextCaret, false);
            }

            IsEndOfSectionIndicatorVisible = false;
            SyncLyricsStateFromSelection();
            StateChanged?.Invoke(this, EventArgs.Empty);
            return new LyricsNavigationResult(LyricsNavigationOutcome.NoClusterInSection, currentCaret, false);
        }

        // EC12: On last cluster of the section -> remain on last cluster and show end-of-section indicator
        var last = sectionClusters[^1];
        var lastCaret = CaretPosition.AfterInline(last.BlockId, last.Cluster.Id);
        Selection = DocumentSelection.Collapsed(lastCaret);
        IsEndOfSectionIndicatorVisible = true;
        SyncLyricsStateFromSelection();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new LyricsNavigationResult(LyricsNavigationOutcome.ReachedEndOfSection, lastCaret, true);
    }

    public Result<LyricsEditState, Diagnostic> InsertLyricsText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Result.Fail<LyricsEditState>(
                DiagnosticCodes.EditInvalidRange,
                "Lyrics text cannot be empty.");
        }

        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return Result.Fail<LyricsEditState>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before entering lyrics.");
        }

        ClearPreeditCore();

        var draft = LyricsState.DraftText;
        var startGrapheme = LyricsState.SelectionStartGrapheme;
        var endGrapheme = LyricsState.SelectionEndGrapheme;
        var startUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, startGrapheme);
        var endUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, endGrapheme);

        var updatedDraft = string.Concat(draft.AsSpan(0, startUtf16), text, draft.AsSpan(endUtf16));
        var nextCaret = startGrapheme + GraphemeHelper.GetGraphemeLength(text);

        IsEndOfSectionIndicatorVisible = false;
        LyricsState = LyricsState with
        {
            DraftText = updatedDraft,
            CaretGraphemeOffset = nextCaret,
            SelectionAnchorGraphemeOffset = nextCaret,
            IsEndOfSectionIndicatorVisible = false,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(LyricsState);
    }

    public Result<LyricsEditState, Diagnostic> SetLyricsDraftText(string? text)
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return Result.Fail<LyricsEditState>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before editing lyrics.");
        }

        ClearPreeditCore();
        var updated = text ?? string.Empty;
        var endGrapheme = GraphemeHelper.GetGraphemeLength(updated);

        IsEndOfSectionIndicatorVisible = false;
        LyricsState = LyricsState with
        {
            DraftText = updated,
            CaretGraphemeOffset = endGrapheme,
            SelectionAnchorGraphemeOffset = endGrapheme,
            IsEndOfSectionIndicatorVisible = false,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(LyricsState);
    }

    public Result<LyricsEditState, Diagnostic> DeleteLyricsBackward()
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return Result.Fail<LyricsEditState>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before editing lyrics.");
        }

        ClearPreeditCore();

        var draft = LyricsState.DraftText;
        int startGrapheme;
        int endGrapheme;

        if (LyricsState.HasSelection)
        {
            startGrapheme = LyricsState.SelectionStartGrapheme;
            endGrapheme = LyricsState.SelectionEndGrapheme;
        }
        else if (LyricsState.CaretGraphemeOffset > 0)
        {
            startGrapheme = LyricsState.CaretGraphemeOffset - 1;
            endGrapheme = LyricsState.CaretGraphemeOffset;
        }
        else
        {
            return Result.Ok(LyricsState);
        }

        var startUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, startGrapheme);
        var endUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, endGrapheme);
        var updatedDraft = string.Concat(draft.AsSpan(0, startUtf16), draft.AsSpan(endUtf16));

        IsEndOfSectionIndicatorVisible = false;
        LyricsState = LyricsState with
        {
            DraftText = updatedDraft,
            CaretGraphemeOffset = startGrapheme,
            SelectionAnchorGraphemeOffset = startGrapheme,
            IsEndOfSectionIndicatorVisible = false,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(LyricsState);
    }

    public Result<LyricsEditState, Diagnostic> DeleteLyricsForward()
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return Result.Fail<LyricsEditState>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before editing lyrics.");
        }

        ClearPreeditCore();

        var draft = LyricsState.DraftText;
        var length = GraphemeHelper.GetGraphemeLength(draft);
        int startGrapheme;
        int endGrapheme;

        if (LyricsState.HasSelection)
        {
            startGrapheme = LyricsState.SelectionStartGrapheme;
            endGrapheme = LyricsState.SelectionEndGrapheme;
        }
        else if (LyricsState.CaretGraphemeOffset < length)
        {
            startGrapheme = LyricsState.CaretGraphemeOffset;
            endGrapheme = LyricsState.CaretGraphemeOffset + 1;
        }
        else
        {
            return Result.Ok(LyricsState);
        }

        var startUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, startGrapheme);
        var endUtf16 = GraphemeHelper.GraphemeToUtf16Index(draft, endGrapheme);
        var updatedDraft = string.Concat(draft.AsSpan(0, startUtf16), draft.AsSpan(endUtf16));

        IsEndOfSectionIndicatorVisible = false;
        LyricsState = LyricsState with
        {
            DraftText = updatedDraft,
            CaretGraphemeOffset = startGrapheme,
            SelectionAnchorGraphemeOffset = startGrapheme,
            IsEndOfSectionIndicatorVisible = false,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(LyricsState);
    }

    public void MoveLyricsCaretLeft(bool extendSelection = false)
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return;
        }

        ClearPreeditCore();
        var nextCaret = (!extendSelection && LyricsState.HasSelection)
            ? LyricsState.SelectionStartGrapheme
            : Math.Max(0, LyricsState.CaretGraphemeOffset - 1);
        UpdateLyricsSelection(nextCaret, extendSelection);
    }

    public void MoveLyricsCaretRight(bool extendSelection = false)
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return;
        }

        ClearPreeditCore();
        var length = GraphemeHelper.GetGraphemeLength(LyricsState.DraftText);
        var nextCaret = (!extendSelection && LyricsState.HasSelection)
            ? LyricsState.SelectionEndGrapheme
            : Math.Min(length, LyricsState.CaretGraphemeOffset + 1);
        UpdateLyricsSelection(nextCaret, extendSelection);
    }

    public void MoveLyricsCaretHome(bool extendSelection = false)
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return;
        }

        ClearPreeditCore();
        UpdateLyricsSelection(0, extendSelection);
    }

    public void MoveLyricsCaretEnd(bool extendSelection = false)
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return;
        }

        ClearPreeditCore();
        var length = GraphemeHelper.GetGraphemeLength(LyricsState.DraftText);
        UpdateLyricsSelection(length, extendSelection);
    }

    public void CollapseLyricsSelection()
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster || !LyricsState.HasSelection)
        {
            return;
        }

        ClearPreeditCore();
        LyricsState = LyricsState with
        {
            SelectionAnchorGraphemeOffset = LyricsState.CaretGraphemeOffset,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void CancelLyricsDraft()
    {
        if (ActiveMode != EditorMode.Lyrics || !LyricsState.HasTargetCluster)
        {
            return;
        }

        ClearPreeditCore();
        var original = LyricsState.OriginalText ?? string.Empty;
        var length = GraphemeHelper.GetGraphemeLength(original);
        IsEndOfSectionIndicatorVisible = false;
        LyricsState = LyricsState with
        {
            DraftText = original,
            CaretGraphemeOffset = length,
            SelectionAnchorGraphemeOffset = length,
            IsEndOfSectionIndicatorVisible = false,
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Commits the current lyrics draft via <see cref="SetLyricsOperation"/> through <see cref="DocumentReducer.Apply"/>
    /// only when modified. Returns <see langword="false"/> without mutating the document or creating an Undo entry
    /// when the field is unchanged or empty on an already-empty cluster (EC10).
    /// </summary>
    public Result<bool, Diagnostic> CommitLyrics()
    {
        if (!LyricsState.HasTargetCluster ||
            LyricsState.BlockId is not { } blockId ||
            LyricsState.ClusterId is not { } clusterId)
        {
            return Result.Ok(false);
        }

        if (!LyricsState.IsDirty)
        {
            return Result.Ok(false);
        }

        var normalizedText = LyricsState.NormalizedDraftText;
        var existingCluster = FindClusterById(CurrentSnapshot.Document, blockId, clusterId);
        if (existingCluster is null)
        {
            return Result.Fail<bool>(
                DiagnosticCodes.EditTargetNotFound,
                $"NeumeCluster '{clusterId.Value}' not found.",
                clusterId.Value);
        }

        var updatedLyrics = normalizedText is null
            ? null
            : existingCluster.Lyrics is { } existing
                ? existing with { Text = normalizedText }
                : new LyricsAttachment(normalizedText);

        var beforeSelection = DocumentSelection.Collapsed(CaretPosition.AfterInline(blockId, clusterId));
        var applyResult = ApplyTransaction(new EditTransaction(
            updatedLyrics is null ? "Clear Lyrics" : "Set Lyrics",
            [new SetLyricsOperation(blockId, clusterId, updatedLyrics)],
            beforeSelection));

        if (applyResult.IsFailure)
        {
            return Result.Fail<bool>(applyResult.Error);
        }

        return Result.Ok(true);
    }

    /// <summary>
    /// Lyrics Mode Space workflow (EC10–EC12): applies <see cref="SetLyricsOperation"/> via Core BEFORE
    /// advancing to the next <see cref="NeumeCluster"/> in the same <see cref="MusicSection"/>.
    /// </summary>
    public Result<LyricsCommitAndAdvanceResult, Diagnostic> CommitAndAdvanceLyrics()
    {
        ClearPreeditCore();

        if (!LyricsState.HasTargetCluster ||
            LyricsState.BlockId is not { } targetBlockId ||
            LyricsState.ClusterId is not { } targetClusterId)
        {
            var fallbackNav = NavigateLyricsSpace();
            return Result.Ok(new LyricsCommitAndAdvanceResult(false, fallbackNav));
        }

        var commitResult = CommitLyrics();
        if (commitResult.IsFailure)
        {
            return Result.Fail<LyricsCommitAndAdvanceResult>(commitResult.Error);
        }

        // If caret was on preceding text while the anchored field targeted the nearest following cluster,
        // align caret to that cluster before advancing without creating an Undo entry.
        if (!commitResult.Value && Selection.Active.InlineId != targetClusterId)
        {
            Selection = DocumentSelection.Collapsed(CaretPosition.AfterInline(targetBlockId, targetClusterId));
        }

        var nav = NavigateLyricsSpace();
        return Result.Ok(new LyricsCommitAndAdvanceResult(commitResult.Value, nav));
    }

    public Result<LyricsCommitAndAdvanceResult, Diagnostic> CommitAndMoveToPreviousLyrics()
    {
        ClearPreeditCore();

        if (!LyricsState.HasTargetCluster ||
            LyricsState.BlockId is not { } targetBlockId ||
            LyricsState.ClusterId is not { } targetClusterId)
        {
            return Result.Ok(new LyricsCommitAndAdvanceResult(
                false,
                new LyricsNavigationResult(LyricsNavigationOutcome.NoClusterInSection, Selection.Active, false)));
        }

        var commitResult = CommitLyrics();
        if (commitResult.IsFailure)
        {
            return Result.Fail<LyricsCommitAndAdvanceResult>(commitResult.Error);
        }

        if (!commitResult.Value && Selection.Active.InlineId != targetClusterId)
        {
            Selection = DocumentSelection.Collapsed(CaretPosition.AfterInline(targetBlockId, targetClusterId));
        }

        _history.BreakCoalescing();
        var sectionClusters = CollectClustersInActiveSection(CurrentSnapshot.Document, Selection.Active, out var currentIndex);
        if (sectionClusters.Count == 0 || currentIndex < 0)
        {
            IsEndOfSectionIndicatorVisible = false;
            SyncLyricsStateFromSelection();
            StateChanged?.Invoke(this, EventArgs.Empty);
            return Result.Ok(new LyricsCommitAndAdvanceResult(
                commitResult.Value,
                new LyricsNavigationResult(LyricsNavigationOutcome.NoClusterInSection, Selection.Active, false)));
        }

        var prevIndex = Math.Max(0, currentIndex - 1);
        var target = sectionClusters[prevIndex];
        var prevCaret = CaretPosition.AfterInline(target.BlockId, target.Cluster.Id);
        Selection = DocumentSelection.Collapsed(prevCaret);
        IsEndOfSectionIndicatorVisible = false;
        SyncLyricsStateFromSelection();
        StateChanged?.Invoke(this, EventArgs.Empty);

        return Result.Ok(new LyricsCommitAndAdvanceResult(
            commitResult.Value,
            new LyricsNavigationResult(LyricsNavigationOutcome.Moved, prevCaret, false)));
    }

    public Result<bool, Diagnostic> ClearActiveClusterLyrics()
    {
        if (!TryResolveLyricsTargetCluster(CurrentSnapshot.Document, Caret, out var blockId, out var cluster))
        {
            return Result.Fail<bool>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before clearing lyrics.");
        }

        if (cluster.Lyrics is null)
        {
            if (ActiveMode == EditorMode.Lyrics && LyricsState.IsDirty)
            {
                CancelLyricsDraft();
            }

            return Result.Ok(false);
        }

        var beforeSelection = DocumentSelection.Collapsed(CaretPosition.AfterInline(blockId, cluster.Id));
        var applyResult = ApplyTransaction(new EditTransaction(
            "Clear Lyrics",
            [new SetLyricsOperation(blockId, cluster.Id, null)],
            beforeSelection));

        if (applyResult.IsFailure)
        {
            return Result.Fail<bool>(applyResult.Error);
        }

        return Result.Ok(true);
    }

    public Result<DocumentEditResult, Diagnostic> SetLyricsOnActiveCluster(string? text)
    {
        if (!TryResolveLyricsTargetCluster(CurrentSnapshot.Document, Caret, out var blockId, out var cluster))
        {
            return Result.Fail<DocumentEditResult>(
                DiagnosticCodes.EditTargetNotFound,
                "Select a NeumeCluster before setting lyrics.");
        }

        var normalized = LyricsEditState.NormalizeLyricsText(text);
        var updatedLyrics = normalized is null
            ? null
            : cluster.Lyrics is { } existing
                ? existing with { Text = normalized }
                : new LyricsAttachment(normalized);

        var beforeSelection = DocumentSelection.Collapsed(CaretPosition.AfterInline(blockId, cluster.Id));
        return ApplyTransaction(new EditTransaction(
            updatedLyrics is null ? "Clear Lyrics" : "Set Lyrics",
            [new SetLyricsOperation(blockId, cluster.Id, updatedLyrics)],
            beforeSelection));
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

        ClearPreeditCore();
        ActiveVisualDrag = null;
        var editResult = result.Value;

        if (AutoUpdateVerificationMartyrias &&
            (editResult.ChangeSet.Flags & ChangeFlags.Semantic) != 0 &&
            !IsManualMartyriaInsert(transaction) &&
            TryRecomputeVerificationMartyrias(
                editResult.Snapshot.Document,
                out var recomputedDoc,
                out var recomputedBlocks,
                out var recomputedInlines))
        {
            var mergedBlocks = MergeIds(editResult.ChangeSet.AffectedBlockIds, recomputedBlocks);
            var mergedInlines = MergeIds(editResult.ChangeSet.AffectedInlineIds, recomputedInlines);
            var mergedReflow = mergedBlocks.Length > 1 || editResult.ChangeSet.ReflowRange.FullDocument
                ? ReflowRange.Full
                : editResult.ChangeSet.ReflowRange;
            var mergedChangeSet = editResult.ChangeSet with
            {
                Flags = editResult.ChangeSet.Flags | ChangeFlags.Semantic | ChangeFlags.Layout,
                ReflowRange = mergedReflow,
                AffectedBlockIds = mergedBlocks,
                AffectedInlineIds = mergedInlines,
            };

            editResult = editResult with
            {
                Snapshot = new DocumentSnapshot(recomputedDoc, editResult.Snapshot.Revision),
                ChangeSet = mergedChangeSet,
            };
            result = Result.Ok(editResult);
        }

        _history.Record(
            editResult.UndoData,
            editResult.Snapshot.Document,
            coalesceKey,
            typedCharacterCount,
            editResult.ChangeSet.Flags);

        NotifySnapshotPublishing(editResult.Snapshot.Revision, editResult.ChangeSet.Flags);
        CommitSnapshotAndInvalidateLayout(editResult.Snapshot, editResult.ChangeSet, editResult.ChangeSet.Flags);
        Selection = editResult.SelectionRemap.SelectionAfter;
        IsEndOfSectionIndicatorVisible = false;
        PruneSelectedVisualTarget();
        SyncLyricsStateFromSelection();
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    private static bool IsManualMartyriaInsert(EditTransaction transaction)
    {
        if (transaction.Operations.Length != 1)
        {
            return false;
        }

        return transaction.Operations[0] switch
        {
            InsertInlineOperation { Inline: MartyriaNode } => true,
            InsertInlinesAtCaretOperation { Inlines: [MartyriaNode] } => true,
            _ => false,
        };
    }

    private static bool IsStandardNoteMartyria(SignId noteSignId)
        => noteSignId.Value is
            "martyria.ni_note" or
            "martyria.pa_note" or
            "martyria.vu_note" or
            "martyria.ga_note" or
            "martyria.di_note" or
            "martyria.ke_note" or
            "martyria.zo_note";

    private static System.Collections.Immutable.ImmutableArray<T> MergeIds<T>(
        System.Collections.Immutable.ImmutableArray<T> existing,
        List<T> added)
        where T : notnull
    {
        var set = new HashSet<T>(existing);
        var builder = existing.ToBuilder();
        foreach (var id in added)
        {
            if (set.Add(id))
            {
                builder.Add(id);
            }
        }

        return builder.ToImmutable();
    }

    private bool TryRecomputeVerificationMartyrias(
        BookDocument doc,
        out BookDocument updatedDoc,
        out List<BlockId> changedBlocks,
        out List<InlineId> changedInlines)
    {
        changedBlocks = [];
        changedInlines = [];

        var hasAnyMartyria = false;
        foreach (var block in doc.Blocks)
        {
            if (block is FlowParagraph fp && fp.Inlines.Any(static i => i is MartyriaNode))
            {
                hasAnyMartyria = true;
                break;
            }
        }

        if (!hasAnyMartyria)
        {
            updatedDoc = doc;
            return false;
        }

        var stateBySection = new Dictionary<MusicSectionId, (int AbsoluteStep, ComputedMartyriaGenus Genus)>();
        foreach (var section in doc.MusicSections)
        {
            stateBySection[section.Id] = (
                PitchToAbsoluteStep(section.InitialPitch),
                ParseGenusFromScaleProfileId(section.ScaleProfile.ProfileId));
        }

        (int AbsoluteStep, ComputedMartyriaGenus Genus) GetOrInitSectionState(MusicSectionId sectionId)
        {
            if (!stateBySection.TryGetValue(sectionId, out var state))
            {
                state = (PitchToAbsoluteStep(PitchDescriptor.Pa), ComputedMartyriaGenus.Diatonic);
                stateBySection[sectionId] = state;
            }

            return state;
        }

        System.Collections.Immutable.ImmutableArray<DocumentBlock>.Builder? blocksBuilder = null;

        for (var b = 0; b < doc.Blocks.Length; b++)
        {
            if (doc.Blocks[b] is not FlowParagraph para)
            {
                continue;
            }

            System.Collections.Immutable.ImmutableArray<InlineNode>.Builder? inlinesBuilder = null;

            for (var i = 0; i < para.Inlines.Length; i++)
            {
                var inline = para.Inlines[i];

                if (inline is MusicContextNode ctxNode)
                {
                    var state = GetOrInitSectionState(ctxNode.MusicSectionId);
                    var nextStep = ctxNode.Pitch is { } p ? PitchToAbsoluteStep(p) : state.AbsoluteStep;
                    var nextGenus = ctxNode.ScaleProfile is { } sp
                        ? ParseGenusFromScaleProfileId(sp.ProfileId)
                        : state.Genus;
                    stateBySection[ctxNode.MusicSectionId] = (nextStep, nextGenus);
                }
                else if (inline is NeumeCluster cluster)
                {
                    var state = GetOrInitSectionState(cluster.MusicSectionId);
                    var nextStep = state.AbsoluteStep + GetSignStepDelta(cluster.BaseSignId);
                    var nextGenus = state.Genus;

                    foreach (var comp in cluster.Components)
                    {
                        if (TryApplyFthoraContext(comp.SignId, nextStep, out var fthoraStep, out var fthoraGenus))
                        {
                            nextStep = fthoraStep;
                            nextGenus = fthoraGenus;
                        }
                    }

                    stateBySection[cluster.MusicSectionId] = (nextStep, nextGenus);
                }
                else if (inline is MartyriaNode martyria)
                {
                    if (martyria.MusicalRole is MartyriaRole.SectionOpening or MartyriaRole.ScaleReset ||
                        !IsStandardNoteMartyria(martyria.NoteSignId))
                    {
                        var state = GetOrInitSectionState(martyria.MusicSectionId);
                        var nextStep = PitchToAbsoluteStep(martyria.TargetPitch);
                        var nextGenus = TryParseGenusFromMartyria(martyria, out var parsedGenus)
                            ? parsedGenus
                            : state.Genus;
                        stateBySection[martyria.MusicSectionId] = (nextStep, nextGenus);
                        continue;
                    }

                    var currentState = GetOrInitSectionState(martyria.MusicSectionId);
                    var computedPitch = AbsoluteStepToPitch(currentState.AbsoluteStep);
                    var noteSignId = computedPitch.StepName switch
                    {
                        "Ni" => (SignId?)new SignId("martyria.ni_note"),
                        "Pa" => (SignId?)new SignId("martyria.pa_note"),
                        "Vu" => (SignId?)new SignId("martyria.vu_note"),
                        "Ga" => (SignId?)new SignId("martyria.ga_note"),
                        "Di" => (SignId?)new SignId("martyria.di_note"),
                        "Ke" => (SignId?)new SignId("martyria.ke_note"),
                        "Zo" => (SignId?)new SignId("martyria.zo_note"),
                        _ => null,
                    };

                    if (noteSignId is null ||
                        !_catalog.TryGetSign(noteSignId.Value, out var noteEntry) ||
                        noteEntry is null ||
                        (noteEntry.Status.Editing != EditingSupportStatus.Supported &&
                         noteEntry.Status.Display != DisplaySupportStatus.Validated))
                    {
                        continue;
                    }

                    var modeSignId = ResolveMartyriaModeSignId(computedPitch, currentState.Genus);
                    if (modeSignId is { } candidateMode &&
                        (!_catalog.TryGetSign(candidateMode, out var modeEntry) ||
                         modeEntry is null ||
                         (modeEntry.Status.Editing != EditingSupportStatus.Supported &&
                          modeEntry.Status.Display != DisplaySupportStatus.Validated)))
                    {
                        modeSignId = null;
                    }

                    if (martyria.NoteSignId != noteSignId.Value ||
                        martyria.ModeSignId != modeSignId ||
                        !Equals(martyria.TargetPitch, computedPitch))
                    {
                        inlinesBuilder ??= para.Inlines.ToBuilder();
                        inlinesBuilder[i] = martyria with
                        {
                            NoteSignId = noteSignId.Value,
                            ModeSignId = modeSignId,
                            TargetPitch = computedPitch,
                        };
                        changedInlines.Add(martyria.Id);
                    }
                }
            }

            if (inlinesBuilder is not null)
            {
                blocksBuilder ??= doc.Blocks.ToBuilder();
                blocksBuilder[b] = para with { Inlines = inlinesBuilder.ToImmutable() };
                changedBlocks.Add(para.Id);
            }
        }

        if (blocksBuilder is null)
        {
            updatedDoc = doc;
            return false;
        }

        updatedDoc = doc with { Blocks = blocksBuilder.ToImmutable() };
        return true;
    }

    public Result<DocumentSnapshot, Diagnostic> Undo()
    {
        var transition = _history.Undo();
        if (transition is null)
        {
            return Result.Fail<DocumentSnapshot>(DiagnosticCodes.EditInvalidRange, "Nothing to undo.");
        }

        ClearPreeditCore();
        ActiveVisualDrag = null;
        _pendingTextStyleOverride = null;
        var nextRevision = CurrentSnapshot.Revision.Next();
        NotifySnapshotPublishing(nextRevision, transition.ChangeFlags);
        CommitSnapshotAndInvalidateLayout(
            new DocumentSnapshot(transition.Document, nextRevision),
            changeSet: null,
            transition.ChangeFlags);
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        PruneSelectedVisualTarget();
        SyncLyricsStateFromSelection();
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

        ClearPreeditCore();
        ActiveVisualDrag = null;
        _pendingTextStyleOverride = null;
        var nextRevision = CurrentSnapshot.Revision.Next();
        NotifySnapshotPublishing(nextRevision, transition.ChangeFlags);
        CommitSnapshotAndInvalidateLayout(
            new DocumentSnapshot(transition.Document, nextRevision),
            changeSet: null,
            transition.ChangeFlags);
        Selection = transition.Selection;
        IsEndOfSectionIndicatorVisible = false;
        PruneSelectedVisualTarget();
        SyncLyricsStateFromSelection();
        SnapshotChanged?.Invoke(this, CurrentSnapshot);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Result.Ok(CurrentSnapshot);
    }

    public Result<ClipboardPayload, Diagnostic> Copy(IInternalClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        ClearActiveVisualDrag();

        var extracted = ClipboardPlanner.ExtractFragment(CurrentSnapshot.Document, Selection);
        if (extracted.IsFailure)
        {
            return extracted;
        }

        clipboard.SetPayload(extracted.Value);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return extracted;
    }

    public Result<DocumentEditResult, Diagnostic> Cut(IInternalClipboard clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        ClearActiveVisualDrag();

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
        ClearActiveVisualDrag();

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
    /// Starts a cancellable layout job bound to the current session, document identity,
    /// <see cref="DocumentRevision"/>, and a monotonically increasing request sequence (EC14).
    /// Disposing the returned lease never cancels or clears a newer request.
    /// </summary>
    public LayoutJobLease BeginLayoutRequest()
        => BeginLayoutRequestCore(autoDisposeOnCancel: false);

    /// <summary>
    /// Starts a cancellable layout job bound to the current <see cref="DocumentRevision"/> (EC14).
    /// </summary>
    public (DocumentRevision Revision, CancellationToken Token) BeginLayoutJob()
    {
        var lease = BeginLayoutRequestCore(autoDisposeOnCancel: true);
        return (lease.Identity.Revision, lease.Token);
    }

    public bool IsLayoutRevisionCurrent(DocumentRevision revision)
    {
        lock (_layoutJobLock)
        {
            return !_isDisposed && revision == CurrentSnapshot.Revision;
        }
    }

    public bool IsLayoutJobCurrent(LayoutJobIdentity identity)
    {
        lock (_layoutJobLock)
        {
            return !_isDisposed
                && identity.SessionId == SessionId
                && identity.DocumentId == CurrentSnapshot.Document.DocumentId
                && identity.Revision == CurrentSnapshot.Revision
                && identity.RequestSequence > 0
                && identity.RequestSequence == _layoutSequence
                && identity.RequestSequence == _activeLayoutSequence;
        }
    }

    public void CancelActiveLayout()
    {
        LayoutJobLease? previousLease;
        lock (_layoutJobLock)
        {
            _layoutSequence++;
            _activeLayoutSequence = 0;
            previousLease = _activeLayoutLease;
            _activeLayoutLease = null;
        }

        previousLease?.CancelFromSession();
    }

    internal void ReleaseLayoutJob(LayoutJobLease lease)
    {
        lock (_layoutJobLock)
        {
            if (ReferenceEquals(_activeLayoutLease, lease))
            {
                _activeLayoutLease = null;
            }
        }
    }

    public void Dispose()
    {
        LayoutJobLease? previousLease;
        lock (_layoutJobLock)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _layoutSequence++;
            _activeLayoutSequence = 0;
            previousLease = _activeLayoutLease;
            _activeLayoutLease = null;
        }

        previousLease?.CancelFromSession();
    }

    private LayoutJobLease BeginLayoutRequestCore(bool autoDisposeOnCancel)
    {
        LayoutJobLease? previousLease;
        LayoutJobLease newLease;
        lock (_layoutJobLock)
        {
            if (_isDisposed)
            {
                var disposedIdentity = new LayoutJobIdentity(
                    SessionId,
                    CurrentSnapshot.Document.DocumentId,
                    CurrentSnapshot.Revision,
                    RequestSequence: 0);
                return new LayoutJobLease(
                    this,
                    disposedIdentity,
                    cts: null,
                    autoDisposeOnCancel: false,
                    token: new CancellationToken(canceled: true));
            }

            _layoutSequence++;
            _activeLayoutSequence = _layoutSequence;
            previousLease = _activeLayoutLease;

            var cts = new CancellationTokenSource();
            var identity = new LayoutJobIdentity(
                SessionId,
                CurrentSnapshot.Document.DocumentId,
                CurrentSnapshot.Revision,
                _layoutSequence);
            newLease = new LayoutJobLease(this, identity, cts, autoDisposeOnCancel, cts.Token);
            _activeLayoutLease = newLease;
        }

        previousLease?.CancelFromSession();
        return newLease;
    }

    private void NotifySnapshotPublishing(DocumentRevision nextRevision, ChangeFlags changeFlags)
    {
        SnapshotPublishing?.Invoke(
            this,
            new DocumentMutationNotification(
                SessionId,
                CurrentSnapshot.Document.DocumentId,
                CurrentSnapshot.Revision,
                nextRevision,
                changeFlags));
    }

    private void CommitSnapshotAndInvalidateLayout(
        DocumentSnapshot nextSnapshot,
        ChangeSet? changeSet,
        ChangeFlags changeFlags = ChangeFlags.None)
    {
        LayoutJobLease? previousLease;
        lock (_layoutJobLock)
        {
            CurrentSnapshot = nextSnapshot;
            LastChangeSet = changeSet;
            if ((changeFlags & ChangeFlags.Semantic) != 0)
            {
                SemanticRevision = nextSnapshot.Revision;
            }

            _layoutSequence++;
            _activeLayoutSequence = 0;
            previousLease = _activeLayoutLease;
            _activeLayoutLease = null;
        }

        previousLease?.CancelFromSession();
    }

    private void ClearActiveVisualDrag()
    {
        if (ActiveVisualDrag is null)
        {
            return;
        }

        ActiveVisualDrag = null;
        CancelActiveLayout();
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
        _pendingTextStyleOverride = null;
        Selection = extendSelection
            ? new DocumentSelection(Selection.Anchor, nextActive)
            : DocumentSelection.Collapsed(nextActive);
        IsEndOfSectionIndicatorVisible = false;
        _history.BreakCoalescing();
        SyncLyricsStateFromSelection();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateLyricsSelection(int nextCaretGrapheme, bool extendSelection)
    {
        LyricsState = LyricsState with
        {
            CaretGraphemeOffset = nextCaretGrapheme,
            SelectionAnchorGraphemeOffset = extendSelection
                ? LyricsState.SelectionAnchorGraphemeOffset
                : nextCaretGrapheme,
            IsEndOfSectionIndicatorVisible = false,
        };
        IsEndOfSectionIndicatorVisible = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncLyricsStateFromSelection()
    {
        if (ActiveMode != EditorMode.Lyrics)
        {
            LyricsState = LyricsEditState.Inactive;
            return;
        }

        if (TryResolveLyricsTargetCluster(CurrentSnapshot.Document, Selection.Active, out var blockId, out var cluster))
        {
            LyricsState = LyricsEditState.ForCluster(blockId, cluster, IsEndOfSectionIndicatorVisible);
            return;
        }

        LyricsState = LyricsEditState.RequiringClusterSelection();
    }

    private static bool TryResolveLyricsTargetCluster(
        BookDocument doc,
        CaretPosition caret,
        out BlockId blockId,
        out NeumeCluster cluster)
    {
        if (TryResolveActiveCluster(doc, caret, out blockId, out cluster))
        {
            return true;
        }

        var normalized = CaretNavigator.Normalize(doc, caret);
        if (normalized.InlineId is { } inlineId && normalized.Boundary == InlineBoundary.Before)
        {
            foreach (var block in doc.Blocks)
            {
                if (block.Id == normalized.BlockId && block is FlowParagraph fp)
                {
                    foreach (var inline in fp.Inlines)
                    {
                        if (inline.Id == inlineId && inline is NeumeCluster directBefore)
                        {
                            blockId = fp.Id;
                            cluster = directBefore;
                            return true;
                        }
                    }

                    break;
                }
            }
        }

        var sectionClusters = CollectClustersInActiveSection(doc, normalized, out _);
        if (sectionClusters.Count > 0)
        {
            var following = FindFirstClusterAfterCaret(doc, normalized, sectionClusters);
            if (following is not null)
            {
                blockId = following.Value.BlockId;
                cluster = following.Value.Cluster;
                return true;
            }
        }

        blockId = default;
        cluster = null!;
        return false;
    }

    private void PruneSelectedVisualTarget(bool requireSameClusterAsCaret = false)
    {
        if (SelectedVisualTarget is not { } target)
        {
            return;
        }

        if (!ValidateVisualTarget(CurrentSnapshot.Document, target, out _, out _))
        {
            SelectedVisualTarget = null;
            return;
        }

        if (requireSameClusterAsCaret &&
            (!TryResolveActiveCluster(out var activeBlockId, out var activeCluster) ||
             activeBlockId != target.BlockId ||
             activeCluster.Id != target.ClusterId))
        {
            SelectedVisualTarget = null;
        }
    }

    private static bool ValidateVisualTarget(
        BookDocument doc,
        VisualAdjustmentTarget target,
        out NeumeCluster cluster,
        out Diagnostic? error)
    {
        var found = FindClusterById(doc, target.BlockId, target.ClusterId);
        if (found is null)
        {
            cluster = null!;
            error = Diagnostic.Error(
                DiagnosticCodes.EditTargetNotFound,
                $"NeumeCluster '{target.ClusterId.Value}' not found.",
                target.ClusterId.Value);
            return false;
        }

        switch (target.Kind)
        {
            case VisualAdjustmentTargetKind.Component:
                if (target.ComponentId is not { } compId || !found.Components.Any(c => c.Id == compId))
                {
                    cluster = null!;
                    error = Diagnostic.Error(
                        DiagnosticCodes.EditTargetNotFound,
                        "Target component was not found on the cluster.",
                        target.ClusterId.Value);
                    return false;
                }

                break;

            case VisualAdjustmentTargetKind.Ison when found.IsonChange is null:
                cluster = null!;
                error = Diagnostic.Error(
                    DiagnosticCodes.EditTargetNotFound,
                    "Target NeumeCluster has no local ison marker to adjust.",
                    target.ClusterId.Value);
                return false;

            case VisualAdjustmentTargetKind.Lyrics when found.Lyrics is null:
                cluster = null!;
                error = Diagnostic.Error(
                    DiagnosticCodes.EditTargetNotFound,
                    "Target NeumeCluster has no lyrics syllable to adjust.",
                    target.ClusterId.Value);
                return false;
        }

        cluster = found;
        error = null;
        return true;
    }

    private static NeumeCluster? FindClusterById(BookDocument doc, BlockId blockId, InlineId clusterId)
    {
        foreach (var block in doc.Blocks)
        {
            if (block.Id == blockId && block is FlowParagraph fp)
            {
                foreach (var inline in fp.Inlines)
                {
                    if (inline.Id == clusterId && inline is NeumeCluster cluster)
                    {
                        return cluster;
                    }
                }

                break;
            }
        }

        return null;
    }

    private static bool TryFindTextRun(BookDocument document, BlockId blockId, InlineId inlineId, out TextRun run)
    {
        foreach (var block in document.Blocks)
        {
            if (block.Id == blockId && block is FlowParagraph paragraph)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    if (inline.Id == inlineId && inline is TextRun found)
                    {
                        run = found;
                        return true;
                    }
                }
            }
        }

        run = null!;
        return false;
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
                if (caret.Boundary == InlineBoundary.Before)
                {
                    caretPassed = true;
                }
                else
                {
                    caretPassed = true;
                    continue;
                }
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
                    if (inline.Id == inlineId && caret.Boundary == InlineBoundary.Before)
                    {
                        foundTarget = true;
                        break;
                    }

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
            else if (caret.Boundary == InlineBoundary.After)
            {
                for (var i = targetPara.Inlines.Length - 1; i >= 0; i--)
                {
                    switch (targetPara.Inlines[i])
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

        for (var b = Math.Min(targetBlockIdx - 1, doc.Blocks.Length - 1); b >= 0; b--)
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
