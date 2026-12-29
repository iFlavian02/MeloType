using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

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
        MusicSectionId? musicSectionId = null,
        int? textGraphemeOffset = null)
    {
        if (textGraphemeOffset is { } off)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(off, nameof(textGraphemeOffset));
        }

        DocumentId = documentId;
        InitialRevision = initialRevision;
        BlockId = blockId;
        LeftInlineId = leftInlineId;
        RightInlineId = rightInlineId;
        Affinity = affinity;
        MusicSectionId = musicSectionId;
        TextGraphemeOffset = textGraphemeOffset;
    }

    public DocumentId DocumentId { get; init; }

    public DocumentRevision InitialRevision { get; init; }

    public BlockId BlockId { get; init; }

    public InlineId? LeftInlineId { get; init; }

    public InlineId? RightInlineId { get; init; }

    public TextAffinity Affinity { get; init; }

    public MusicSectionId? MusicSectionId { get; init; }

    public int? TextGraphemeOffset { get; init; }
}

public enum BookmarkResolutionStatus
{
    Resolved = 0,
    DocumentMismatch = 1,
    BlockMissing = 2,
    InvalidTargetBlock = 3,
    AnchorMissing = 4,
}

public sealed record BookmarkResolutionResult(
    BookmarkResolutionStatus Status,
    CaretPosition? ResolvedCaret = null,
    MusicSectionId? ResolvedMusicSectionId = null,
    Diagnostic? Diagnostic = null)
{
    public bool IsResolved => Status == BookmarkResolutionStatus.Resolved && ResolvedCaret is not null;

    public bool RequiresUserSelection => !IsResolved;
}

public static class InsertionBookmarkResolver
{
    public static InsertionBookmark Capture(
        DocumentSnapshot snapshot,
        CaretPosition caret,
        MusicSectionId? activeMusicSectionId = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(caret);

        var doc = snapshot.Document;
        var normalized = CaretNavigator.Normalize(doc, caret);
        var musicSectionId = activeMusicSectionId
            ?? (doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : (MusicSectionId?)null);

        InlineId? left = null;
        InlineId? right = null;
        var affinity = normalized.Affinity;
        int? textOffset = null;

        var block = doc.Blocks.FirstOrDefault(b => b.Id == normalized.BlockId);
        if (block is FlowParagraph paragraph)
        {
            if (paragraph.Inlines.IsEmpty)
            {
                left = null;
                right = null;
                textOffset = null;
            }
            else if (normalized.InlineId is null)
            {
                if (normalized.Boundary == InlineBoundary.After)
                {
                    left = paragraph.Inlines[^1].Id;
                    right = null;
                    affinity = TextAffinity.Trailing;
                }
                else
                {
                    left = null;
                    right = paragraph.Inlines[0].Id;
                    affinity = TextAffinity.Leading;
                }
            }
            else
            {
                var idx = IndexOfInline(paragraph, normalized.InlineId.Value);
                if (idx >= 0)
                {
                    var inline = paragraph.Inlines[idx];
                    switch (normalized.Boundary)
                    {
                        case InlineBoundary.Before:
                            left = idx > 0 ? paragraph.Inlines[idx - 1].Id : null;
                            right = inline.Id;
                            affinity = TextAffinity.Leading;
                            textOffset = null;
                            break;

                        case InlineBoundary.After:
                            left = inline.Id;
                            right = idx + 1 < paragraph.Inlines.Length ? paragraph.Inlines[idx + 1].Id : null;
                            affinity = TextAffinity.Trailing;
                            textOffset = null;
                            break;

                        case InlineBoundary.TextOffset when inline is TextRun run:
                        {
                            var len = GraphemeHelper.GetGraphemeLength(run.Text);
                            if (normalized.GraphemeOffset <= 0)
                            {
                                left = idx > 0 ? paragraph.Inlines[idx - 1].Id : null;
                                right = inline.Id;
                                affinity = TextAffinity.Leading;
                                textOffset = null;
                            }
                            else if (normalized.GraphemeOffset >= len)
                            {
                                left = inline.Id;
                                right = idx + 1 < paragraph.Inlines.Length ? paragraph.Inlines[idx + 1].Id : null;
                                affinity = TextAffinity.Trailing;
                                textOffset = null;
                            }
                            else
                            {
                                left = inline.Id;
                                right = idx + 1 < paragraph.Inlines.Length ? paragraph.Inlines[idx + 1].Id : null;
                                affinity = normalized.Affinity;
                                textOffset = normalized.GraphemeOffset;
                            }

                            break;
                        }

                        default:
                            left = idx > 0 ? paragraph.Inlines[idx - 1].Id : null;
                            right = inline.Id;
                            affinity = normalized.Affinity;
                            textOffset = null;
                            break;
                    }
                }
            }
        }

        return new InsertionBookmark(
            doc.DocumentId,
            snapshot.Revision,
            normalized.BlockId,
            left,
            right,
            affinity,
            musicSectionId,
            textOffset);
    }

    public static BookmarkResolutionResult Resolve(BookDocument document, InsertionBookmark bookmark)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(bookmark);

        if (document.DocumentId != bookmark.DocumentId)
        {
            return new BookmarkResolutionResult(
                BookmarkResolutionStatus.DocumentMismatch,
                Diagnostic: Diagnostic.Error(
                    DiagnosticCodes.TranscriptionBookmarkUnresolved,
                    "Insertion bookmark belongs to a different document.",
                    bookmark.DocumentId.Value));
        }

        var block = document.Blocks.FirstOrDefault(b => b.Id == bookmark.BlockId);
        if (block is null)
        {
            return new BookmarkResolutionResult(
                BookmarkResolutionStatus.BlockMissing,
                Diagnostic: Diagnostic.Error(
                    DiagnosticCodes.TranscriptionBookmarkUnresolved,
                    "The bookmarked paragraph no longer exists in the document.",
                    bookmark.BlockId.Value));
        }

        if (block is not FlowParagraph paragraph)
        {
            return new BookmarkResolutionResult(
                BookmarkResolutionStatus.InvalidTargetBlock,
                Diagnostic: Diagnostic.Error(
                    DiagnosticCodes.TranscriptionBookmarkUnresolved,
                    "The bookmarked block is not a flow paragraph.",
                    bookmark.BlockId.Value));
        }

        CaretPosition resolvedCaret;
        if (bookmark.LeftInlineId is null && bookmark.RightInlineId is null)
        {
            resolvedCaret = paragraph.Inlines.IsEmpty || bookmark.Affinity == TextAffinity.Leading
                ? CaretPosition.AtBlockStart(paragraph.Id)
                : CaretPosition.AtBlockEnd(paragraph.Id);
        }
        else
        {
            var leftInline = bookmark.LeftInlineId is { } lId
                ? paragraph.Inlines.FirstOrDefault(i => i.Id == lId)
                : null;
            var rightInline = bookmark.RightInlineId is { } rId
                ? paragraph.Inlines.FirstOrDefault(i => i.Id == rId)
                : null;

            if (bookmark.LeftInlineId is not null && bookmark.RightInlineId is not null)
            {
                if (leftInline is not null && rightInline is not null)
                {
                    resolvedCaret = bookmark.TextGraphemeOffset is { } off && leftInline is TextRun tr
                        ? CaretPosition.InText(
                            paragraph.Id,
                            leftInline.Id,
                            Math.Clamp(off, 0, GraphemeHelper.GetGraphemeLength(tr.Text)),
                            bookmark.Affinity)
                        : bookmark.Affinity == TextAffinity.Leading
                            ? CaretPosition.BeforeInline(paragraph.Id, rightInline.Id)
                            : CaretPosition.AfterInline(paragraph.Id, leftInline.Id);
                }
                else if (leftInline is not null)
                {
                    resolvedCaret = ResolveAtLeftInline(paragraph.Id, leftInline, bookmark);
                }
                else if (rightInline is not null)
                {
                    resolvedCaret = CaretPosition.BeforeInline(paragraph.Id, rightInline.Id);
                }
                else
                {
                    return new BookmarkResolutionResult(
                        BookmarkResolutionStatus.AnchorMissing,
                        Diagnostic: Diagnostic.Error(
                            DiagnosticCodes.TranscriptionBookmarkUnresolved,
                            "Both logical neighbor anchors for the insertion bookmark were removed.",
                            bookmark.BlockId.Value));
                }
            }
            else if (bookmark.LeftInlineId is not null)
            {
                if (leftInline is null)
                {
                    return new BookmarkResolutionResult(
                        BookmarkResolutionStatus.AnchorMissing,
                        Diagnostic: Diagnostic.Error(
                            DiagnosticCodes.TranscriptionBookmarkUnresolved,
                            "The left logical neighbor anchor for the insertion bookmark was removed.",
                            bookmark.LeftInlineId.Value.Value));
                }

                resolvedCaret = ResolveAtLeftInline(paragraph.Id, leftInline, bookmark);
            }
            else
            {
                if (rightInline is null)
                {
                    return new BookmarkResolutionResult(
                        BookmarkResolutionStatus.AnchorMissing,
                        Diagnostic: Diagnostic.Error(
                            DiagnosticCodes.TranscriptionBookmarkUnresolved,
                            "The right logical neighbor anchor for the insertion bookmark was removed.",
                            bookmark.RightInlineId!.Value.Value));
                }

                resolvedCaret = CaretPosition.BeforeInline(paragraph.Id, rightInline.Id);
            }
        }

        var resolvedSectionId = bookmark.MusicSectionId is { } secId && document.MusicSections.Any(s => s.Id == secId)
            ? bookmark.MusicSectionId
            : document.MusicSections.Length > 0 ? document.MusicSections[0].Id : null;

        return new BookmarkResolutionResult(
            BookmarkResolutionStatus.Resolved,
            resolvedCaret,
            resolvedSectionId);
    }

    private static CaretPosition ResolveAtLeftInline(BlockId blockId, InlineNode leftInline, InsertionBookmark bookmark)
        => bookmark.TextGraphemeOffset is { } off && leftInline is TextRun tr
            ? CaretPosition.InText(
                blockId,
                leftInline.Id,
                Math.Clamp(off, 0, GraphemeHelper.GetGraphemeLength(tr.Text)),
                bookmark.Affinity)
            : CaretPosition.AfterInline(blockId, leftInline.Id);

    private static int IndexOfInline(FlowParagraph paragraph, InlineId inlineId)
    {
        for (var i = 0; i < paragraph.Inlines.Length; i++)
        {
            if (paragraph.Inlines[i].Id == inlineId)
            {
                return i;
            }
        }

        return -1;
    }
}
