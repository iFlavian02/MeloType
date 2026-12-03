using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Composition;

public enum ClusterPartKind
{
    Base = 0,
    Component = 1,
    Ison = 2,
}

public sealed record ComposedClusterPart(
    ClusterPartKind Kind,
    ComponentId? ComponentId,
    SignId SignId,
    AnchorRole? AnchorRole,
    string SubFontId,
    uint GlyphId,
    PointPt PositionPt,
    double AdvanceXPt,
    RectPt BoundsPt,
    string ColorHex);

public sealed record ComposedLyrics(
    string Text,
    ResolvedFontRef Font,
    string ColorHex,
    PointPt OriginPt,
    ShapedTextResult Shaped,
    RectPt BoundsPt);

public sealed record ComposedCluster
{
    public ComposedCluster(
        InlineId clusterId,
        FontProfileId profileId,
        string profileVersion,
        CompositionStrategy strategy,
        ImmutableArray<ComposedClusterPart> notationParts,
        ComposedLyrics? lyrics,
        RectPt baseBoundsPt,
        RectPt neumeBoundsPt,
        RectPt? isonBoundsPt,
        RectPt? lyricsBoundsPt,
        RectPt combinedBoundsPt,
        double baseAdvancePt,
        double advanceWidthPt,
        double leftOverhangPt,
        double rightOverhangPt,
        PointPt lyricsAnchorPt,
        PointPt isonAnchorPt,
        double zeroAdvanceBackstrikeDriftPt,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileVersion);

        ClusterId = clusterId;
        ProfileId = profileId;
        ProfileVersion = profileVersion;
        Strategy = strategy;
        NotationParts = notationParts.IsDefault ? ImmutableArray<ComposedClusterPart>.Empty : notationParts;
        Lyrics = lyrics;
        BaseBoundsPt = baseBoundsPt;
        NeumeBoundsPt = neumeBoundsPt;
        IsonBoundsPt = isonBoundsPt;
        LyricsBoundsPt = lyricsBoundsPt;
        CombinedBoundsPt = combinedBoundsPt;
        BaseAdvancePt = baseAdvancePt;
        AdvanceWidthPt = advanceWidthPt;
        LeftOverhangPt = leftOverhangPt;
        RightOverhangPt = rightOverhangPt;
        LyricsAnchorPt = lyricsAnchorPt;
        IsonAnchorPt = isonAnchorPt;
        ZeroAdvanceBackstrikeDriftPt = zeroAdvanceBackstrikeDriftPt;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public InlineId ClusterId { get; init; }

    public FontProfileId ProfileId { get; init; }

    public string ProfileVersion { get; init; }

    public CompositionStrategy Strategy { get; init; }

    public ImmutableArray<ComposedClusterPart> NotationParts { get; init; }

    public ComposedLyrics? Lyrics { get; init; }

    public RectPt BaseBoundsPt { get; init; }

    public RectPt NeumeBoundsPt { get; init; }

    public RectPt? IsonBoundsPt { get; init; }

    public RectPt? LyricsBoundsPt { get; init; }

    public RectPt CombinedBoundsPt { get; init; }

    public double BaseAdvancePt { get; init; }

    public double AdvanceWidthPt { get; init; }

    public double LeftOverhangPt { get; init; }

    public double RightOverhangPt { get; init; }

    public PointPt LyricsAnchorPt { get; init; }

    public PointPt IsonAnchorPt { get; init; }

    public double ZeroAdvanceBackstrikeDriftPt { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}
