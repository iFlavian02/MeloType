using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

[Flags]
public enum ChangeFlags
{
    None = 0,
    Semantic = 1 << 0,
    Layout = 1 << 1,
    Styles = 1 << 2,
    Assets = 1 << 3,
}

public sealed record ReflowRange
{
    public ReflowRange(
        BlockId? startBlockId = null,
        BlockId? endBlockId = null,
        bool fullDocument = false)
    {
        StartBlockId = startBlockId;
        EndBlockId = endBlockId;
        FullDocument = fullDocument;
    }

    public BlockId? StartBlockId { get; init; }

    public BlockId? EndBlockId { get; init; }

    public bool FullDocument { get; init; }

    public static ReflowRange Full { get; } = new(null, null, true);

    public static ReflowRange ForBlock(BlockId blockId) => new(blockId, blockId, false);
}

public sealed record ChangeSet
{
    public ChangeSet(
        ChangeFlags flags,
        ReflowRange reflowRange,
        ImmutableArray<BlockId> affectedBlockIds = default,
        ImmutableArray<InlineId> affectedInlineIds = default,
        ImmutableArray<MusicSectionId> affectedSectionIds = default,
        ImmutableArray<StyleId> affectedStyleIds = default,
        ImmutableArray<AssetId> affectedAssetIds = default,
        DocumentRevision? baseRevision = null)
    {
        ArgumentNullException.ThrowIfNull(reflowRange);

        Flags = flags;
        ReflowRange = reflowRange;
        AffectedBlockIds = ImmutableArrayEquality.Normalize(affectedBlockIds);
        AffectedInlineIds = ImmutableArrayEquality.Normalize(affectedInlineIds);
        AffectedSectionIds = ImmutableArrayEquality.Normalize(affectedSectionIds);
        AffectedStyleIds = ImmutableArrayEquality.Normalize(affectedStyleIds);
        AffectedAssetIds = ImmutableArrayEquality.Normalize(affectedAssetIds);
        BaseRevision = baseRevision;
    }

    public ChangeFlags Flags { get; init; }

    public ReflowRange ReflowRange { get; init; }

    public ImmutableArray<BlockId> AffectedBlockIds { get; init; }

    public ImmutableArray<InlineId> AffectedInlineIds { get; init; }

    public ImmutableArray<MusicSectionId> AffectedSectionIds { get; init; }

    public ImmutableArray<StyleId> AffectedStyleIds { get; init; }

    public ImmutableArray<AssetId> AffectedAssetIds { get; init; }

    public DocumentRevision? BaseRevision { get; init; }

    public bool Equals(ChangeSet? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Flags == other.Flags
            && Equals(ReflowRange, other.ReflowRange)
            && BaseRevision == other.BaseRevision
            && ImmutableArrayEquality.SequenceEqual(AffectedBlockIds, other.AffectedBlockIds)
            && ImmutableArrayEquality.SequenceEqual(AffectedInlineIds, other.AffectedInlineIds)
            && ImmutableArrayEquality.SequenceEqual(AffectedSectionIds, other.AffectedSectionIds)
            && ImmutableArrayEquality.SequenceEqual(AffectedStyleIds, other.AffectedStyleIds)
            && ImmutableArrayEquality.SequenceEqual(AffectedAssetIds, other.AffectedAssetIds);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Flags);
        hash.Add(ReflowRange);
        hash.Add(BaseRevision);
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedBlockIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedInlineIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedSectionIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedStyleIds));
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedAssetIds));
        return hash.ToHashCode();
    }
}
