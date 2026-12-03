using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Editing;

/// <summary>
/// Immutable state of the anchored syllable editing field while <see cref="EditorMode.Lyrics"/> is active.
/// All text offsets are expressed in Unicode grapheme clusters.
/// </summary>
public sealed record LyricsEditState
{
    public static LyricsEditState Inactive { get; } = new(
        IsActive: false,
        BlockId: null,
        ClusterId: null,
        DraftText: string.Empty,
        CaretGraphemeOffset: 0,
        SelectionAnchorGraphemeOffset: 0,
        OriginalText: null,
        NeedsClusterSelection: false,
        IsEndOfSectionIndicatorVisible: false);

    public LyricsEditState(
        bool IsActive,
        BlockId? BlockId,
        InlineId? ClusterId,
        string DraftText,
        int CaretGraphemeOffset,
        int SelectionAnchorGraphemeOffset,
        string? OriginalText,
        bool NeedsClusterSelection,
        bool IsEndOfSectionIndicatorVisible)
    {
        ArgumentNullException.ThrowIfNull(DraftText);

        var graphemeLength = GraphemeHelper.GetGraphemeLength(DraftText);
        this.IsActive = IsActive;
        this.BlockId = BlockId;
        this.ClusterId = ClusterId;
        this.DraftText = DraftText;
        this.CaretGraphemeOffset = Math.Clamp(CaretGraphemeOffset, 0, graphemeLength);
        this.SelectionAnchorGraphemeOffset = Math.Clamp(SelectionAnchorGraphemeOffset, 0, graphemeLength);
        this.OriginalText = NormalizeLyricsText(OriginalText);
        this.NeedsClusterSelection = NeedsClusterSelection;
        this.IsEndOfSectionIndicatorVisible = IsEndOfSectionIndicatorVisible;
    }

    public bool IsActive { get; init; }

    public BlockId? BlockId { get; init; }

    public InlineId? ClusterId { get; init; }

    public string DraftText { get; init; }

    public int CaretGraphemeOffset { get; init; }

    public int SelectionAnchorGraphemeOffset { get; init; }

    public string? OriginalText { get; init; }

    public bool NeedsClusterSelection { get; init; }

    public bool IsEndOfSectionIndicatorVisible { get; init; }

    public bool HasTargetCluster => IsActive && BlockId.HasValue && ClusterId.HasValue;

    public bool HasSelection => SelectionAnchorGraphemeOffset != CaretGraphemeOffset;

    public int SelectionStartGrapheme => Math.Min(SelectionAnchorGraphemeOffset, CaretGraphemeOffset);

    public int SelectionEndGrapheme => Math.Max(SelectionAnchorGraphemeOffset, CaretGraphemeOffset);

    public string? NormalizedDraftText => NormalizeLyricsText(DraftText);

    /// <summary>
    /// True only when committing <see cref="DraftText"/> would produce a different normalized
    /// <see cref="LyricsAttachment"/> value than <see cref="OriginalText"/> (EC10).
    /// </summary>
    public bool IsDirty => !string.Equals(NormalizedDraftText, OriginalText, StringComparison.Ordinal);

    public static LyricsEditState ForCluster(
        BlockId blockId,
        NeumeCluster cluster,
        bool isEndOfSectionIndicatorVisible = false)
    {
        ArgumentNullException.ThrowIfNull(cluster);

        var text = cluster.Lyrics?.Text ?? string.Empty;
        var graphemeLength = GraphemeHelper.GetGraphemeLength(text);
        return new LyricsEditState(
            IsActive: true,
            BlockId: blockId,
            ClusterId: cluster.Id,
            DraftText: text,
            CaretGraphemeOffset: graphemeLength,
            SelectionAnchorGraphemeOffset: graphemeLength,
            OriginalText: cluster.Lyrics?.Text,
            NeedsClusterSelection: false,
            IsEndOfSectionIndicatorVisible: isEndOfSectionIndicatorVisible);
    }

    public static LyricsEditState RequiringClusterSelection()
        => new(
            IsActive: true,
            BlockId: null,
            ClusterId: null,
            DraftText: string.Empty,
            CaretGraphemeOffset: 0,
            SelectionAnchorGraphemeOffset: 0,
            OriginalText: null,
            NeedsClusterSelection: true,
            IsEndOfSectionIndicatorVisible: false);

    public static string? NormalizeLyricsText(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>
/// Result of committing the active syllable and advancing to the next/previous cluster in Lyrics Mode.
/// </summary>
public sealed record LyricsCommitAndAdvanceResult(
    bool CommittedToDocument,
    LyricsNavigationResult Navigation,
    Diagnostic? Diagnostic = null);
