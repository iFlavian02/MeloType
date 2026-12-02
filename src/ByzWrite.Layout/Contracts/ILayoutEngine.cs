using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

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
        ImmutableArray<DisplayGlyphRun> glyphRuns)
    {
        LineIndex = lineIndex;
        BoundsPt = boundsPt;
        BaselineYPt = baselineYPt;
        GlyphRuns = glyphRuns.IsDefault ? ImmutableArray<DisplayGlyphRun>.Empty : glyphRuns;
    }

    public int LineIndex { get; init; }

    public RectPt BoundsPt { get; init; }

    public double BaselineYPt { get; init; }

    public ImmutableArray<DisplayGlyphRun> GlyphRuns { get; init; }
}

public sealed record PageLayout
{
    public PageLayout(
        int pageIndex,
        SizePt sizePt,
        ImmutableArray<LineLayout> lines)
    {
        PageIndex = pageIndex;
        SizePt = sizePt;
        Lines = lines.IsDefault ? ImmutableArray<LineLayout>.Empty : lines;
    }

    public int PageIndex { get; init; }

    public SizePt SizePt { get; init; }

    public ImmutableArray<LineLayout> Lines { get; init; }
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

public sealed record LayoutSnapshot
{
    public LayoutSnapshot(
        DocumentRevision revision,
        ImmutableDictionary<FontProfileId, string> fontProfileVersions,
        ImmutableArray<PageLayout> pages,
        HitTestIndex hitTestIndex,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentNullException.ThrowIfNull(fontProfileVersions);
        ArgumentNullException.ThrowIfNull(hitTestIndex);

        Revision = revision;
        FontProfileVersions = fontProfileVersions;
        Pages = pages.IsDefault ? ImmutableArray<PageLayout>.Empty : pages;
        HitTestIndex = hitTestIndex;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public DocumentRevision Revision { get; init; }

    public ImmutableDictionary<FontProfileId, string> FontProfileVersions { get; init; }

    public ImmutableArray<PageLayout> Pages { get; init; }

    public HitTestIndex HitTestIndex { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}

public interface ILayoutEngine
{
    Task<Result<LayoutSnapshot, Diagnostic>> LayoutAsync(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet = null,
        CancellationToken cancellationToken = default);
}
