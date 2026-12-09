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
        AssetId? assetId = null)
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
        GraphemeLength = graphemeLength;
        AssetId = assetId;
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

    public int GraphemeLength { get; init; }

    public AssetId? AssetId { get; init; }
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
