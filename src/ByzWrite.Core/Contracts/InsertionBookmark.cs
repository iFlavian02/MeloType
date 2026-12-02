using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Semantic anchor for inserting AI transcription results without relying on stale layout coordinates.
/// </summary>
public sealed record InsertionBookmark
{
    public InsertionBookmark(
        DocumentId documentId,
        DocumentRevision initialRevision,
        BlockId blockId,
        InlineId? leftInlineId = null,
        InlineId? rightInlineId = null,
        TextAffinity affinity = TextAffinity.Leading,
        MusicSectionId? musicSectionId = null)
    {
        DocumentId = documentId;
        InitialRevision = initialRevision;
        BlockId = blockId;
        LeftInlineId = leftInlineId;
        RightInlineId = rightInlineId;
        Affinity = affinity;
        MusicSectionId = musicSectionId;
    }

    public DocumentId DocumentId { get; init; }

    public DocumentRevision InitialRevision { get; init; }

    public BlockId BlockId { get; init; }

    public InlineId? LeftInlineId { get; init; }

    public InlineId? RightInlineId { get; init; }

    public TextAffinity Affinity { get; init; }

    public MusicSectionId? MusicSectionId { get; init; }
}
