using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Lines;

public enum LineFragmentKind
{
    NeumeCluster = 0,
    TextRun = 1,
    Martyria = 2,
    SoftLineBreak = 3,
    InlineImage = 4,
}

public sealed record ComponentHitBox(
    ComponentId ComponentId,
    SignId SignId,
    AnchorRole AnchorRole,
    RectPt BoundsPt);

public sealed record LineFragment
{
    public LineFragment(
        LineFragmentKind kind,
        BlockId blockId,
        InlineId inlineId,
        PointPt originPt,
        RectPt boundsPt,
        RectPt coreBoundsPt,
        double advanceWidthPt,
        SignId? baseSignId = null,
        ImmutableArray<ComponentHitBox> components = default,
        SignId? isonSignId = null,
        RectPt? isonBoundsPt = null,
        string? lyricsText = null,
        RectPt? lyricsBoundsPt = null,
        ShapedTextResult? shapedText = null,
        int graphemeLength = 0,
        AssetId? assetId = null,
        int graphemeStartOffset = 0,
        MusicSectionId? musicSectionId = null,
        int lineIndex = -1)
    {
        Kind = kind;
        BlockId = blockId;
        InlineId = inlineId;
        OriginPt = originPt;
        BoundsPt = boundsPt;
        CoreBoundsPt = coreBoundsPt;
        AdvanceWidthPt = advanceWidthPt;
        BaseSignId = baseSignId;
        Components = components.IsDefault ? ImmutableArray<ComponentHitBox>.Empty : components;
        IsonSignId = isonSignId;
        IsonBoundsPt = isonBoundsPt;
        LyricsText = lyricsText;
        LyricsBoundsPt = lyricsBoundsPt;
        ShapedText = shapedText;
        GraphemeStartOffset = graphemeStartOffset;
        GraphemeLength = graphemeLength;
        AssetId = assetId;
        MusicSectionId = musicSectionId;
        LineIndex = lineIndex;
    }

    public LineFragmentKind Kind { get; init; }

    public BlockId BlockId { get; init; }

    public InlineId InlineId { get; init; }

    public PointPt OriginPt { get; init; }

    public RectPt BoundsPt { get; init; }

    public RectPt CoreBoundsPt { get; init; }

    public double AdvanceWidthPt { get; init; }

    public SignId? BaseSignId { get; init; }

    public ImmutableArray<ComponentHitBox> Components { get; init; }

    public SignId? IsonSignId { get; init; }

    public RectPt? IsonBoundsPt { get; init; }

    public string? LyricsText { get; init; }

    public RectPt? LyricsBoundsPt { get; init; }

    public ShapedTextResult? ShapedText { get; init; }

    public int GraphemeStartOffset { get; init; }

    public int GraphemeLength { get; init; }

    public int GraphemeEndOffset => GraphemeStartOffset + GraphemeLength;

    public AssetId? AssetId { get; init; }

    public MusicSectionId? MusicSectionId { get; init; }

    public int LineIndex { get; init; }
}

public sealed record WrappedRowLayout
{
    public WrappedRowLayout(
        LineLayout line,
        ImmutableArray<LineFragment> fragments,
        bool hasOverflow = false,
        bool endsWithSoftLineBreak = false)
    {
        ArgumentNullException.ThrowIfNull(line);

        Line = line;
        Fragments = fragments.IsDefault ? ImmutableArray<LineFragment>.Empty : fragments;
        HasOverflow = hasOverflow;
        EndsWithSoftLineBreak = endsWithSoftLineBreak;
    }

    public LineLayout Line { get; init; }

    public ImmutableArray<LineFragment> Fragments { get; init; }

    public bool HasOverflow { get; init; }

    public bool EndsWithSoftLineBreak { get; init; }
}

public sealed record ParagraphLayoutResult
{
    public ParagraphLayoutResult(
        BlockId blockId,
        RectPt boundsPt,
        double maxWidthPt,
        ImmutableArray<WrappedRowLayout> rows,
        HitTestIndex hitTestIndex,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentNullException.ThrowIfNull(hitTestIndex);

        BlockId = blockId;
        BoundsPt = boundsPt;
        MaxWidthPt = maxWidthPt;
        Rows = rows.IsDefault ? ImmutableArray<WrappedRowLayout>.Empty : rows;
        HitTestIndex = hitTestIndex;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public BlockId BlockId { get; init; }

    public RectPt BoundsPt { get; init; }

    public double MaxWidthPt { get; init; }

    public ImmutableArray<WrappedRowLayout> Rows { get; init; }

    public HitTestIndex HitTestIndex { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}

public sealed record SingleLineLayoutResult
{
    public SingleLineLayoutResult(
        LineLayout line,
        ImmutableArray<LineFragment> fragments,
        HitTestIndex hitTestIndex,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(hitTestIndex);

        Line = line;
        Fragments = fragments.IsDefault ? ImmutableArray<LineFragment>.Empty : fragments;
        HitTestIndex = hitTestIndex;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public LineLayout Line { get; init; }

    public ImmutableArray<LineFragment> Fragments { get; init; }

    public HitTestIndex HitTestIndex { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}
