using System.Collections.Immutable;
using SkiaSharp;

namespace ByzWrite.Spikes.FontProbe.Models;

public sealed record PositionedGlyphRun(
    string RunType,
    string SubFontId,
    SKTypeface Typeface,
    float FontSizePt,
    SKColor Color,
    ImmutableArray<ushort> GlyphIds,
    ImmutableArray<SKPoint> PositionsPt,
    SKRect BoundsPt,
    int NotdefCount);

public sealed record GuideLine(
    float X1Pt,
    float Y1Pt,
    float X2Pt,
    float Y2Pt,
    SKColor Color,
    float StrokeWidthPt);

public sealed record MeasuredInlineItem(
    string Kind,
    string Label,
    SKRect BoundsPt);

public sealed record ProbeSummary(
    string ProfileId,
    string CompositionStrategy,
    string TextFontFamily,
    string TextFontFile,
    bool ScreenAndPdfUseSameDisplayList,
    int CombinationCount,
    int TotalGlyphCount,
    int NotdefCount,
    float ZeroAdvanceBackstrikeDriftPt,
    int MixedLineCollisionCount);

public sealed record ProbeDisplayList(
    float PageWidthPt,
    float PageHeightPt,
    ImmutableArray<PositionedGlyphRun> Runs,
    ImmutableArray<GuideLine> Guides,
    ImmutableArray<MeasuredInlineItem> MixedLineItems,
    ProbeSummary Summary);
