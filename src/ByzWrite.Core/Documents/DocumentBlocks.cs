using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public abstract record DocumentBlock
{
    private protected DocumentBlock(BlockId id)
    {
        Id = id;
    }

    public BlockId Id { get; init; }
}

public sealed record FlowParagraph : DocumentBlock
{
    public FlowParagraph(
        BlockId id,
        StyleId paragraphStyleId,
        int? headingLevel = null,
        bool keepWithNext = false,
        ImmutableArray<InlineNode> inlines = default,
        ParagraphAlignment? alignment = null)
        : base(id)
    {
        ParagraphStyleId = paragraphStyleId;
        HeadingLevel = headingLevel;
        KeepWithNext = keepWithNext;
        Inlines = ImmutableArrayEquality.Normalize(inlines);
        Alignment = alignment;
    }

    public StyleId ParagraphStyleId { get; init; }

    public int? HeadingLevel { get; init; }

    public bool KeepWithNext { get; init; }

    public ImmutableArray<InlineNode> Inlines { get; init; }

    public ParagraphAlignment? Alignment { get; init; }

    public bool Equals(FlowParagraph? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return base.Equals(other)
            && ParagraphStyleId == other.ParagraphStyleId
            && HeadingLevel == other.HeadingLevel
            && KeepWithNext == other.KeepWithNext
            && Alignment == other.Alignment
            && ImmutableArrayEquality.SequenceEqual(Inlines, other.Inlines);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        hash.Add(ParagraphStyleId);
        hash.Add(HeadingLevel);
        hash.Add(KeepWithNext);
        hash.Add(Alignment);
        hash.Add(ImmutableArrayEquality.GetHashCode(Inlines));
        return hash.ToHashCode();
    }
}

public sealed record DecorationBlock : DocumentBlock
{
    public DecorationBlock(
        BlockId id,
        AssetId assetId,
        double widthPt,
        double heightPt,
        ParagraphAlignment alignment = ParagraphAlignment.Center,
        string? altText = null)
        : base(id)
    {
        AssetId = assetId;
        WidthPt = widthPt;
        HeightPt = heightPt;
        Alignment = alignment;
        AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim();
    }

    public AssetId AssetId { get; init; }

    public double WidthPt { get; init; }

    public double HeightPt { get; init; }

    public ParagraphAlignment Alignment { get; init; }

    public string? AltText { get; init; }
}

public sealed record PageBreakBlock : DocumentBlock
{
    public PageBreakBlock(BlockId id)
        : base(id)
    {
    }
}

public enum ChapterPagePolicy
{
    NextPage = 0,
    NextOddPage = 1,
    Inline = 2,
}

public sealed record ChapterBreakBlock : DocumentBlock
{
    public ChapterBreakBlock(
        BlockId id,
        string? title = null,
        ChapterPagePolicy pagePolicy = ChapterPagePolicy.NextPage,
        bool startsNewMusicSection = false)
        : base(id)
    {
        Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        PagePolicy = pagePolicy;
        StartsNewMusicSection = startsNewMusicSection;
    }

    public string? Title { get; init; }

    public ChapterPagePolicy PagePolicy { get; init; }

    public bool StartsNewMusicSection { get; init; }
}

public sealed record TocBlock : DocumentBlock
{
    public TocBlock(
        BlockId id,
        string title = "Table of Contents",
        int maxHeadingLevel = 3,
        bool includePageNumbers = true)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title.Trim();
        MaxHeadingLevel = maxHeadingLevel;
        IncludePageNumbers = includePageNumbers;
    }

    public string Title { get; init; }

    public int MaxHeadingLevel { get; init; }

    public bool IncludePageNumbers { get; init; }
}
