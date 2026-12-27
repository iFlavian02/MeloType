using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Lines;

namespace ByzWrite.Layout.Contracts;

public enum DisplayImageKind
{
    DecorationBlock = 0,
    InlineImage = 1,
}

public sealed record DisplayImageCommand(
    DisplayImageKind Kind,
    BlockId BlockId,
    AssetId AssetId,
    RectPt BoundsPt,
    InlineId? InlineId = null,
    string? AltText = null);

public enum PageAnchorKind
{
    Block = 0,
    Heading = 1,
    MusicCluster = 2,
    Martyria = 3,
    Decoration = 4,
    PageBreak = 5,
    ChapterBreak = 6,
    TableOfContents = 7,
}

public sealed record PageAnchor(
    PageAnchorKind Kind,
    int PageIndex,
    BlockId BlockId,
    RectPt BoundsPt,
    InlineId? InlineId = null,
    MusicSectionId? MusicSectionId = null,
    int? HeadingLevel = null);

public sealed record DisplayGlyph(
    uint GlyphId,
    PointPt PositionPt,
    double AdvanceXPt);

public sealed record DisplayGlyphRun
{
    public DisplayGlyphRun(
        BlockId blockId,
        InlineId inlineId,
        ResolvedFontRef font,
        string colorHex,
        PointPt originPt,
        ImmutableArray<DisplayGlyph> glyphs,
        RectPt boundsPt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(colorHex);
        ArgumentNullException.ThrowIfNull(font);

        BlockId = blockId;
        InlineId = inlineId;
        Font = font;
        ColorHex = colorHex;
        OriginPt = originPt;
        Glyphs = glyphs.IsDefault ? ImmutableArray<DisplayGlyph>.Empty : glyphs;
        BoundsPt = boundsPt;
    }

    public BlockId BlockId { get; init; }

    public InlineId InlineId { get; init; }

    public ResolvedFontRef Font { get; init; }

    public string ColorHex { get; init; }

    public PointPt OriginPt { get; init; }

    public ImmutableArray<DisplayGlyph> Glyphs { get; init; }

    public RectPt BoundsPt { get; init; }
}

public sealed record LineLayout
{
    public LineLayout(
        int lineIndex,
        RectPt boundsPt,
        double baselineYPt,
        ImmutableArray<DisplayGlyphRun> glyphRuns,
        BlockId? blockId = null)
    {
        LineIndex = lineIndex;
        BoundsPt = boundsPt;
        BaselineYPt = baselineYPt;
        GlyphRuns = glyphRuns.IsDefault ? ImmutableArray<DisplayGlyphRun>.Empty : glyphRuns;
        BlockId = blockId;
    }

    public int LineIndex { get; init; }

    public RectPt BoundsPt { get; init; }

    public double BaselineYPt { get; init; }

    public ImmutableArray<DisplayGlyphRun> GlyphRuns { get; init; }

    public BlockId? BlockId { get; init; }
}

public enum PageFurnitureKind
{
    Header = 0,
    Footer = 1,
    PageNumber = 2,
}

public sealed record PageFurnitureElement(
    PageFurnitureKind Kind,
    string Text,
    RectPt BoundsPt,
    LineLayout Line,
    ParagraphAlignment Alignment);

public sealed record PageLayout
{
    public PageLayout(
        int pageIndex,
        SizePt sizePt,
        ImmutableArray<LineLayout> lines,
        RectPt contentBoundsPt = default,
        ImmutableArray<DisplayImageCommand> images = default,
        ImmutableArray<LineFragment> fragments = default,
        ImmutableArray<PageAnchor> anchors = default,
        ImmutableArray<PageFurnitureElement> furniture = default)
    {
        PageIndex = pageIndex;
        SizePt = sizePt;
        Lines = lines.IsDefault ? ImmutableArray<LineLayout>.Empty : lines;
        ContentBoundsPt = contentBoundsPt;
        Images = images.IsDefault ? ImmutableArray<DisplayImageCommand>.Empty : images;
        Fragments = fragments.IsDefault ? ImmutableArray<LineFragment>.Empty : fragments;
        Anchors = anchors.IsDefault ? ImmutableArray<PageAnchor>.Empty : anchors;
        Furniture = furniture.IsDefault ? ImmutableArray<PageFurnitureElement>.Empty : furniture;
    }

    public int PageIndex { get; init; }

    public SizePt SizePt { get; init; }

    public ImmutableArray<LineLayout> Lines { get; init; }

    public RectPt ContentBoundsPt { get; init; }

    public ImmutableArray<DisplayImageCommand> Images { get; init; }

    public ImmutableArray<LineFragment> Fragments { get; init; }

    public ImmutableArray<PageAnchor> Anchors { get; init; }

    public ImmutableArray<PageFurnitureElement> Furniture { get; init; }
}

public sealed record HitTestTarget(
    int PageIndex,
    RectPt BoundsPt,
    CaretPosition CaretPosition);

public sealed record HitTestIndex
{
    public HitTestIndex(ImmutableArray<HitTestTarget> targets)
    {
        Targets = targets.IsDefault ? ImmutableArray<HitTestTarget>.Empty : targets;
    }

    public ImmutableArray<HitTestTarget> Targets { get; init; }
}

public sealed record TocEntryLayout(
    BlockId TocBlockId,
    BlockId TargetBlockId,
    int HeadingLevel,
    string Title,
    int TargetPageIndex,
    int TargetPageNumber,
    int EntryPageIndex,
    RectPt BoundsPt,
    RectPt TitleBoundsPt,
    RectPt? PageNumberBoundsPt,
    double ReservedNumberColumnWidthPt);

public sealed record LayoutSnapshot
{
    public LayoutSnapshot(
        DocumentRevision revision,
        ImmutableDictionary<FontProfileId, string> fontProfileVersions,
        ImmutableArray<PageLayout> pages,
        HitTestIndex hitTestIndex,
        ImmutableArray<Diagnostic> diagnostics = default,
        ImmutableArray<TocEntryLayout> tocEntries = default,
        int tocIterations = 0,
        bool tocConverged = true)
    {
        ArgumentNullException.ThrowIfNull(fontProfileVersions);
        ArgumentNullException.ThrowIfNull(hitTestIndex);

        Revision = revision;
        FontProfileVersions = fontProfileVersions;
        Pages = pages.IsDefault ? ImmutableArray<PageLayout>.Empty : pages;
        HitTestIndex = hitTestIndex;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
        TocEntries = tocEntries.IsDefault ? ImmutableArray<TocEntryLayout>.Empty : tocEntries;
        TocIterations = tocIterations;
        TocConverged = tocConverged;
    }

    public DocumentRevision Revision { get; init; }

    public ImmutableDictionary<FontProfileId, string> FontProfileVersions { get; init; }

    public ImmutableArray<PageLayout> Pages { get; init; }

    public HitTestIndex HitTestIndex { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public ImmutableArray<TocEntryLayout> TocEntries { get; init; }

    public int TocIterations { get; init; }

    public bool TocConverged { get; init; }
}

public enum LayoutExecutionMode
{
    Full = 0,
    Incremental = 1,
}

public enum LayoutFullFallbackReason
{
    None = 0,
    NoPreviousCache = 1,
    MissingChangeSet = 2,
    UnknownBaseRevision = 3,
    BaseRevisionMismatch = 4,
    DocumentChanged = 5,
    PageSettingsChanged = 6,
    FontOrResourceChanged = 7,
    GlobalOrUnclassifiedChange = 8,
    DocumentStylesChanged = 9,
    DocumentAssetsChanged = 10,
    TableOfContentsPresent = 11,
}

public sealed record LayoutExecutionMetrics(
    LayoutExecutionMode Mode,
    LayoutFullFallbackReason FallbackReason,
    int TotalBlockCount,
    int ReusedPreparedBlockCount,
    int RecomputedPreparedBlockCount,
    int TotalPageCount,
    int ReusedPrefixPageCount,
    int ReusedSuffixPageCount,
    int RepaginatedPageCount);

public interface ILayoutEngine
{
    Task<Result<LayoutSnapshot, Diagnostic>> LayoutAsync(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet = null,
        CancellationToken cancellationToken = default);
}
