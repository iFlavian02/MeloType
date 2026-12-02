using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public sealed record MeasuredNotationGlyph(
    string SubFontId,
    uint GlyphId,
    PointPt PositionPt,
    double AdvanceXPt,
    RectPt BoundsPt,
    string ColorHex);

public sealed record MeasuredClusterResult
{
    public MeasuredClusterResult(
        ImmutableArray<MeasuredNotationGlyph> glyphs,
        RectPt neumeBoundsPt,
        RectPt combinedBoundsPt,
        double advanceWidthPt,
        double leftOverhangPt,
        double rightOverhangPt,
        PointPt lyricsAnchorPt,
        PointPt isonAnchorPt)
    {
        Glyphs = glyphs.IsDefault ? ImmutableArray<MeasuredNotationGlyph>.Empty : glyphs;
        NeumeBoundsPt = neumeBoundsPt;
        CombinedBoundsPt = combinedBoundsPt;
        AdvanceWidthPt = advanceWidthPt;
        LeftOverhangPt = leftOverhangPt;
        RightOverhangPt = rightOverhangPt;
        LyricsAnchorPt = lyricsAnchorPt;
        IsonAnchorPt = isonAnchorPt;
    }

    public ImmutableArray<MeasuredNotationGlyph> Glyphs { get; init; }

    public RectPt NeumeBoundsPt { get; init; }

    public RectPt CombinedBoundsPt { get; init; }

    public double AdvanceWidthPt { get; init; }

    public double LeftOverhangPt { get; init; }

    public double RightOverhangPt { get; init; }

    public PointPt LyricsAnchorPt { get; init; }

    public PointPt IsonAnchorPt { get; init; }
}

public interface INotationMetrics
{
    Result<MeasuredClusterResult, Diagnostic> Measure(
        NeumeCluster cluster,
        MusicStyle musicStyle);
}
