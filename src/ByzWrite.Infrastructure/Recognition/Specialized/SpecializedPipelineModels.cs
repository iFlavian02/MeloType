using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

internal sealed record PixelMask(
    int Width,
    int Height,
    float[] Ink,
    bool[] IsRed);

internal sealed record PixelRect(int MinX, int MinY, int MaxX, int MaxY)
{
    public int Width => Math.Max(1, MaxX - MinX + 1);

    public int Height => Math.Max(1, MaxY - MinY + 1);

    public double CenterX => (MinX + MaxX + 1) * 0.5;

    public double CenterY => (MinY + MaxY + 1) * 0.5;

    public BoundingBox ToBoundingBox() => new(MinX, MinY, Width, Height);

    public static PixelRect Union(PixelRect a, PixelRect b)
        => new(
            Math.Min(a.MinX, b.MinX),
            Math.Min(a.MinY, b.MinY),
            Math.Max(a.MaxX, b.MaxX),
            Math.Max(a.MaxY, b.MaxY));
}

internal sealed record ConnectedComponent(
    int Id,
    PixelRect Bounds,
    bool IsRed,
    int PixelCount,
    int[] PixelIndices,
    double CentroidX,
    double CentroidY);

internal sealed record SegmentedChantLine(
    int LineIndex,
    PixelRect MusicBandBounds,
    PixelRect? LyricBandBounds,
    int IsonZoneMaxY,
    double MusicBaselineY,
    double EstimatedMusicScalePx,
    double? LyricBaselineY,
    double? LyricCapHeightPx,
    ImmutableArray<ConnectedComponent> BlackMusicComponents,
    ImmutableArray<ConnectedComponent> RedMusicComponents,
    ImmutableArray<ConnectedComponent> RedIsonComponents,
    ImmutableArray<ConnectedComponent> LyricComponents,
    ImmutableArray<PixelRect> SuppressedRubricRuns);

internal enum TemplateDomain
{
    BaseNeume = 0,
    AttachedComponent = 1,
    Martyria = 2,
    IsonIndicator = 3,
}

internal sealed record GlyphTemplate(
    string TemplateId,
    SignId SignId,
    SignId? SecondarySignId,
    TemplateDomain Domain,
    SemanticRole SemanticRole,
    SignCategory Category,
    bool IsRubricRed,
    double CanonicalWidthPx,
    double CanonicalHeightPx,
    double AspectRatio,
    float[] Normalized24x24,
    bool[] Binary24x24,
    float InkDensity,
    PitchDescriptor? PitchHint,
    string? VariantNote = null);

internal sealed record TextGlyphTemplate(
    string Grapheme,
    bool IsGreek,
    bool IsLatin,
    bool IsPunctuationOrHyphen,
    double TopRelToBaseline,
    double BottomRelToBaseline,
    double AspectRatio,
    double WidthRatioToCap,
    double HeightRatioToCap,
    float[] Normalized24x24,
    bool[] Binary24x24);

internal sealed record ClassifiedSymbol(
    ConnectedComponent Source,
    GlyphTemplate? Template,
    double Confidence,
    double MarginToSecond,
    bool IsUnknown,
    string? UnknownReason);

internal sealed record ResolvedClusterCandidate(
    int OrderIndex,
    SignId BaseSignId,
    BoundingBox Bounds,
    double Confidence,
    ImmutableArray<TranscriptionComponentProposal> Components,
    IsonChange? IsonChange,
    string? Lyrics);

internal sealed record ResolvedMartyriaCandidate(
    int OrderIndex,
    SignId NoteSignId,
    SignId? ModeSignId,
    PitchDescriptor TargetPitch,
    MartyriaRole MusicalRole,
    BoundingBox Bounds,
    double Confidence);
