using System.Collections.Immutable;
using System.Text;

namespace ByzWrite.Core.Documents;

public enum BookOutlineEntryKind
{
    ChapterBreak = 0,
    Heading = 1,
}

public sealed record BookOutlineEntry(
    BlockId BlockId,
    BookOutlineEntryKind Kind,
    int Level,
    string Title,
    int BlockIndex,
    ChapterPagePolicy? PagePolicy = null,
    StyleId? ParagraphStyleId = null);

public sealed record TocSourceEntry(
    BlockId TargetBlockId,
    int HeadingLevel,
    string Title,
    int BlockIndex);

public sealed record ChantSectionSummary(
    MusicSectionId SectionId,
    string Name,
    PitchDescriptor InitialPitch,
    PitchDescriptor? InitialIsonPitch,
    bool IsIsonEnabled,
    BlockId? FirstBlockId,
    InlineId? FirstInlineId,
    int ClusterCount);

/// <summary>
/// Pure structural queries over <see cref="BookDocument"/> for chapter outlines,
/// chant sections, and effective paragraph alignment.
/// </summary>
public static class BookStructureQuery
{
    public static ImmutableArray<BookOutlineEntry> BuildOutline(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var entries = ImmutableArray.CreateBuilder<BookOutlineEntry>();
        var chapterCounter = 0;

        for (var i = 0; i < document.Blocks.Length; i++)
        {
            switch (document.Blocks[i])
            {
                case ChapterBreakBlock chapter:
                    chapterCounter++;
                    var chapterTitle = string.IsNullOrWhiteSpace(chapter.Title)
                        ? $"Chapter {chapterCounter}"
                        : chapter.Title;
                    entries.Add(new BookOutlineEntry(
                        chapter.Id,
                        BookOutlineEntryKind.ChapterBreak,
                        Level: 0,
                        chapterTitle,
                        i,
                        PagePolicy: chapter.PagePolicy));
                    break;

                case FlowParagraph para when para.HeadingLevel is >= 1 and <= 6:
                    var headingTitle = ExtractParagraphText(para);
                    entries.Add(new BookOutlineEntry(
                        para.Id,
                        BookOutlineEntryKind.Heading,
                        para.HeadingLevel.Value,
                        string.IsNullOrWhiteSpace(headingTitle) ? "(Untitled Heading)" : headingTitle,
                        i,
                        ParagraphStyleId: para.ParagraphStyleId));
                    break;
            }
        }

        return entries.ToImmutable();
    }

    public static ImmutableArray<TocSourceEntry> BuildTocSourceEntries(
        BookDocument document,
        int maxHeadingLevel = 3)
    {
        ArgumentNullException.ThrowIfNull(document);

        var effectiveMaxLevel = Math.Clamp(maxHeadingLevel, 1, 6);
        var entries = ImmutableArray.CreateBuilder<TocSourceEntry>();

        for (var i = 0; i < document.Blocks.Length; i++)
        {
            if (document.Blocks[i] is FlowParagraph para &&
                para.HeadingLevel is >= 1 &&
                para.HeadingLevel.Value <= effectiveMaxLevel)
            {
                var headingTitle = ExtractParagraphText(para);
                entries.Add(new TocSourceEntry(
                    para.Id,
                    para.HeadingLevel.Value,
                    string.IsNullOrWhiteSpace(headingTitle) ? "(Untitled Heading)" : headingTitle,
                    i));
            }
        }

        return entries.ToImmutable();
    }

    public static ImmutableArray<ChantSectionSummary> BuildChantSections(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var firstNodeBySection = new Dictionary<MusicSectionId, (BlockId BlockId, InlineId InlineId)>();
        var clusterCountBySection = new Dictionary<MusicSectionId, int>();

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case NeumeCluster cluster:
                        firstNodeBySection.TryAdd(cluster.MusicSectionId, (paragraph.Id, cluster.Id));
                        clusterCountBySection[cluster.MusicSectionId] = clusterCountBySection.GetValueOrDefault(cluster.MusicSectionId) + 1;
                        break;

                    case MartyriaNode martyria:
                        firstNodeBySection.TryAdd(martyria.MusicSectionId, (paragraph.Id, martyria.Id));
                        break;

                    case MusicContextNode contextNode:
                        firstNodeBySection.TryAdd(contextNode.MusicSectionId, (paragraph.Id, contextNode.Id));
                        break;
                }
            }
        }

        var summaries = ImmutableArray.CreateBuilder<ChantSectionSummary>(document.MusicSections.Length);
        foreach (var section in document.MusicSections)
        {
            BlockId? firstBlockId = null;
            InlineId? firstInlineId = null;
            if (firstNodeBySection.TryGetValue(section.Id, out var first))
            {
                firstBlockId = first.BlockId;
                firstInlineId = first.InlineId;
            }

            summaries.Add(new ChantSectionSummary(
                section.Id,
                section.Name,
                section.InitialPitch,
                section.IsonPolicy.InitialIsonPitch,
                section.IsonPolicy.IsEnabled,
                firstBlockId,
                firstInlineId,
                clusterCountBySection.GetValueOrDefault(section.Id)));
        }

        return summaries.ToImmutable();
    }

    public static ParagraphAlignment ResolveEffectiveParagraphAlignment(BookDocument document, FlowParagraph paragraph)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(paragraph);

        return paragraph.Alignment
            ?? document.Styles.ResolveParagraphStyle(paragraph.ParagraphStyleId)?.Alignment
            ?? document.Styles.ResolveParagraphStyle(document.Styles.DefaultParagraphStyleId)?.Alignment
            ?? ParagraphAlignment.Left;
    }

    private static string ExtractParagraphText(FlowParagraph paragraph)
    {
        var sb = new StringBuilder();
        foreach (var inline in paragraph.Inlines)
        {
            if (inline is TextRun tr)
            {
                sb.Append(tr.Text);
            }
        }

        return sb.ToString().Trim();
    }
}
