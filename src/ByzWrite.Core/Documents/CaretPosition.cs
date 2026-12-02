namespace ByzWrite.Core.Documents;

public enum TextAffinity
{
    Leading = 0,
    Trailing = 1,
}

public enum InlineBoundary
{
    Before = 0,
    After = 1,
    TextOffset = 2,
}

public sealed record CaretPosition
{
    public CaretPosition(
        BlockId blockId,
        InlineId? inlineId = null,
        InlineBoundary boundary = InlineBoundary.Before,
        int graphemeOffset = 0,
        TextAffinity affinity = TextAffinity.Leading)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(graphemeOffset);

        BlockId = blockId;
        InlineId = inlineId;
        Boundary = boundary;
        GraphemeOffset = graphemeOffset;
        Affinity = affinity;
    }

    public BlockId BlockId { get; init; }

    public InlineId? InlineId { get; init; }

    public InlineBoundary Boundary { get; init; }

    /// <summary>
    /// Offset in Unicode grapheme clusters when <see cref="Boundary"/> is <see cref="InlineBoundary.TextOffset"/>.
    /// </summary>
    public int GraphemeOffset { get; init; }

    public TextAffinity Affinity { get; init; }

    public static CaretPosition AtBlockStart(BlockId blockId)
        => new(blockId, null, InlineBoundary.Before, 0, TextAffinity.Leading);

    public static CaretPosition AtBlockEnd(BlockId blockId)
        => new(blockId, null, InlineBoundary.After, 0, TextAffinity.Trailing);

    public static CaretPosition BeforeInline(BlockId blockId, InlineId inlineId)
        => new(blockId, inlineId, InlineBoundary.Before, 0, TextAffinity.Leading);

    public static CaretPosition AfterInline(BlockId blockId, InlineId inlineId)
        => new(blockId, inlineId, InlineBoundary.After, 0, TextAffinity.Trailing);

    public static CaretPosition InText(
        BlockId blockId,
        InlineId inlineId,
        int graphemeOffset,
        TextAffinity affinity = TextAffinity.Leading)
        => new(blockId, inlineId, InlineBoundary.TextOffset, graphemeOffset, affinity);
}

public sealed record DocumentSelection
{
    public DocumentSelection(CaretPosition anchor, CaretPosition active)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(active);

        Anchor = anchor;
        Active = active;
    }

    public CaretPosition Anchor { get; init; }

    public CaretPosition Active { get; init; }

    public bool IsCollapsed => Anchor == Active;

    public static DocumentSelection Collapsed(CaretPosition caret) => new(caret, caret);
}
