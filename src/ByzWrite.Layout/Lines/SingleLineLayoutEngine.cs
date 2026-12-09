using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Lines;

/// <summary>
/// Deterministic single-line mixed-row layout engine that converts <see cref="FlowParagraph"/>
/// inlines (<see cref="NeumeCluster"/>, <see cref="TextRun"/>, <see cref="MartyriaNode"/>)
/// into a UI-independent <see cref="LineLayout"/> display list in <c>pt</c>.
/// </summary>
public sealed class SingleLineLayoutEngine
{
    private readonly IFontResolver _fontResolver;
    private readonly ITextShaper _textShaper;
    private readonly ClusterComposer _clusterComposer;

    public SingleLineLayoutEngine(
        IFontResolver fontResolver,
        ITextShaper textShaper,
        ClusterComposer clusterComposer)
    {
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(textShaper);
        ArgumentNullException.ThrowIfNull(clusterComposer);

        _fontResolver = fontResolver;
        _textShaper = textShaper;
        _clusterComposer = clusterComposer;
    }

    public Result<SingleLineLayoutResult, Diagnostic> LayoutParagraph(
        FlowParagraph paragraph,
        DocumentStyles styles,
        double originXPt = 0.0,
        int lineIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(paragraph);
        ArgumentNullException.ThrowIfNull(styles);

        var paragraphStyle = styles.FindParagraphStyle(paragraph.ParagraphStyleId)
            ?? styles.FindParagraphStyle(styles.DefaultParagraphStyleId);

        var defaultMusicStyleId = paragraphStyle?.DefaultMusicStyleId ?? styles.DefaultMusicStyleId;
        var defaultMusicStyle = styles.FindMusicStyle(defaultMusicStyleId)
            ?? styles.MusicStyles[0];

        var defaultTextStyleId = paragraphStyle?.DefaultTextStyleId ?? styles.DefaultTextStyleId;
        var defaultTextStyle = styles.FindTextStyle(defaultTextStyleId)
            ?? styles.TextStyles[0];

        var lyricsTextStyle = defaultMusicStyle.LyricsTextStyleId is { } lsid
            ? styles.FindTextStyle(lsid)
            : null;

        var allRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>();
        var allFragments = ImmutableArray.CreateBuilder<LineFragment>();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        var lineHeightMultiplier = paragraphStyle is not null && paragraphStyle.LineHeightMultiplier > 0.0
            ? paragraphStyle.LineHeightMultiplier
            : 1.35;
        var minRowHeightPt = Math.Max(defaultTextStyle.FontSizePt * lineHeightMultiplier, 14.0);
        var defaultRowAnchorYPt = ComputeDefaultRowAnchorYPt(defaultMusicStyle, defaultTextStyle);
        var textRunBaselineOffsetY = ComputeNeumeVisualBaselineOffsetYPt(defaultMusicStyle);

        var rowRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>();
        var rowFragments = ImmutableArray.CreateBuilder<LineFragment>();

        var cursorX = originXPt;
        var prevRightExtent = originXPt;
        var prevMinGapAfter = 0.0;
        SignId? previousSignId = null;
        var previousWasCluster = false;
        var hasItems = false;

        var currentTopY = 0.0;
        var firstRowBaselineYPt = 0.0;
        var hasFlushedAnyRow = false;
        var maxLineRight = originXPt;
        var maxLineBottom = defaultMusicStyle.FontSizePt;

        void FlushRow(SoftLineBreak? trailingBreak)
        {
            var rowMinTop = 0.0;
            var rowMaxBottom = defaultMusicStyle.FontSizePt;
            if (rowFragments.Count > 0)
            {
                rowMinTop = rowFragments.Min(static f => f.BoundsPt.Top);
                rowMaxBottom = rowFragments.Max(static f => f.BoundsPt.Bottom);
            }

            var rowAnchorY = Math.Max(defaultRowAnchorYPt, -rowMinTop);
            var deltaY = currentTopY + rowAnchorY;

            var normalizedRowRuns = ShiftRunsVertically(rowRuns, deltaY);
            var normalizedRowFragments = ShiftFragmentsVertically(rowFragments, deltaY);

            allRuns.AddRange(normalizedRowRuns);
            allFragments.AddRange(normalizedRowFragments);

            if (!hasFlushedAnyRow)
            {
                firstRowBaselineYPt = rowAnchorY + textRunBaselineOffsetY;
            }

            var rowRight = normalizedRowFragments.Length > 0
                ? Math.Max(cursorX, normalizedRowFragments.Max(static f => f.BoundsPt.Right))
                : originXPt;
            var rowBottom = normalizedRowFragments.Length > 0
                ? Math.Max(deltaY, rowMaxBottom + deltaY)
                : currentTopY + Math.Max(rowAnchorY, trailingBreak is not null ? minRowHeightPt : defaultMusicStyle.FontSizePt);

            maxLineRight = Math.Max(maxLineRight, rowRight);
            maxLineBottom = hasFlushedAnyRow ? Math.Max(maxLineBottom, rowBottom) : rowBottom;

            if (trailingBreak is not null)
            {
                var rowHeight = Math.Max(rowBottom - currentTopY, minRowHeightPt);
                var nextTopY = currentTopY + rowHeight + 4.0;
                var breakMarkerRect = new RectPt(rowRight, currentTopY, 4.0, Math.Max(12.0, rowHeight));

                allFragments.Add(new LineFragment(
                    LineFragmentKind.SoftLineBreak,
                    paragraph.Id,
                    trailingBreak.Id,
                    new PointPt(originXPt, nextTopY),
                    breakMarkerRect,
                    breakMarkerRect,
                    0.0));

                currentTopY = nextTopY;
                maxLineBottom = Math.Max(maxLineBottom, currentTopY + minRowHeightPt);
            }

            hasFlushedAnyRow = true;
            rowRuns.Clear();
            rowFragments.Clear();
            cursorX = originXPt;
            prevRightExtent = originXPt;
            prevMinGapAfter = 0.0;
            previousWasCluster = false;
            hasItems = false;
        }

        foreach (var inline in paragraph.Inlines)
        {
            switch (inline)
            {
                case NeumeCluster cluster:
                {
                    var musicStyle = cluster.MusicStyleId is { } msid
                        ? styles.FindMusicStyle(msid) ?? defaultMusicStyle
                        : defaultMusicStyle;
                    var clusterLyricsStyle = musicStyle.LyricsTextStyleId is { } clsid
                        ? styles.FindTextStyle(clsid) ?? lyricsTextStyle
                        : lyricsTextStyle;

                    var composedResult = _clusterComposer.Compose(cluster, musicStyle, clusterLyricsStyle, previousSignId);
                    if (composedResult.IsFailure)
                    {
                        return Result.Fail<SingleLineLayoutResult>(composedResult.Error);
                    }

                    var composed = composedResult.Value;
                    diagnostics.AddRange(composed.Diagnostics);

                    var extraBefore = cluster.VisualOverrides.ExtraSpaceBeforeEm * musicStyle.FontSizePt;
                    var extraAfter = cluster.VisualOverrides.ExtraSpaceAfterEm * musicStyle.FontSizePt;

                    double itemOriginX;
                    if (!hasItems)
                    {
                        itemOriginX = originXPt + composed.LeftOverhangPt + extraBefore;
                    }
                    else
                    {
                        var effectiveGap = previousWasCluster
                            ? prevMinGapAfter
                            : Math.Max(prevMinGapAfter, 0.25 * musicStyle.FontSizePt);
                        itemOriginX = Math.Max(
                            cursorX + effectiveGap + extraBefore,
                            prevRightExtent + effectiveGap + composed.LeftOverhangPt + extraBefore);
                    }

                    EmitComposedClusterRuns(
                        paragraph.Id,
                        cluster.Id,
                        composed,
                        musicStyle.FontSizePt,
                        itemOriginX,
                        rowRuns);

                    var fragment = BuildClusterFragment(
                        paragraph.Id,
                        cluster.Id,
                        LineFragmentKind.NeumeCluster,
                        cluster.BaseSignId,
                        composed,
                        itemOriginX);
                    rowFragments.Add(fragment);

                    cursorX = itemOriginX + composed.AdvanceWidthPt + extraAfter;
                    prevRightExtent = Math.Max(itemOriginX + composed.AdvanceWidthPt + composed.RightOverhangPt, cursorX);
                    prevMinGapAfter = musicStyle.ClusterGapEm * musicStyle.FontSizePt;
                    previousSignId = cluster.BaseSignId;
                    previousWasCluster = true;
                    hasItems = true;
                    break;
                }

                case TextRun textRun:
                {
                    var textStyle = styles.FindTextStyle(textRun.TextStyleId) ?? defaultTextStyle;
                    var resolvedTextResult = _fontResolver.ResolveTextFont(
                        textStyle.FontFamily,
                        textStyle.FontSizePt,
                        textStyle.IsBold,
                        textStyle.IsItalic,
                        textStyle.Language);
                    if (resolvedTextResult.IsFailure)
                    {
                        return Result.Fail<SingleLineLayoutResult>(resolvedTextResult.Error);
                    }

                    var resolvedText = resolvedTextResult.Value;
                    diagnostics.AddRange(resolvedText.Diagnostics);

                    var shapedResult = _textShaper.Shape(textRun.Text, resolvedText.EffectiveFont, textStyle.Language);
                    if (shapedResult.IsFailure)
                    {
                        return Result.Fail<SingleLineLayoutResult>(shapedResult.Error);
                    }

                    var shaped = shapedResult.Value;
                    var leftOverhang = Math.Max(0.0, -shaped.BoundingBoxPt.Left);

                    double itemOriginX;
                    if (!hasItems)
                    {
                        itemOriginX = originXPt + leftOverhang;
                    }
                    else if (previousWasCluster)
                    {
                        var textGap = Math.Max(prevMinGapAfter, 0.20 * textStyle.FontSizePt);
                        itemOriginX = Math.Max(
                            cursorX + textGap,
                            prevRightExtent + textGap + leftOverhang);
                    }
                    else
                    {
                        itemOriginX = cursorX;
                    }

                    var displayGlyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(shaped.Glyphs.Length);
                    var penX = itemOriginX;
                    foreach (var sg in shaped.Glyphs)
                    {
                        displayGlyphs.Add(new DisplayGlyph(
                            sg.GlyphId,
                            new PointPt(penX + sg.OffsetXPt, textRunBaselineOffsetY + sg.OffsetYPt),
                            sg.AdvanceXPt));
                        penX += sg.AdvanceXPt;
                    }

                    var runBounds = TranslateRect(shaped.BoundingBoxPt, itemOriginX, textRunBaselineOffsetY);
                    rowRuns.Add(new DisplayGlyphRun(
                        paragraph.Id,
                        textRun.Id,
                        resolvedText.EffectiveFont,
                        textStyle.ColorHex,
                        new PointPt(itemOriginX, textRunBaselineOffsetY),
                        displayGlyphs.MoveToImmutable(),
                        runBounds));

                    rowFragments.Add(new LineFragment(
                        LineFragmentKind.TextRun,
                        paragraph.Id,
                        textRun.Id,
                        new PointPt(itemOriginX, textRunBaselineOffsetY),
                        runBounds,
                        runBounds,
                        shaped.TotalAdvancePt,
                        shapedText: shaped,
                        graphemeLength: shaped.GraphemeToFirstGlyphIndex.Length));

                    cursorX = itemOriginX + shaped.TotalAdvancePt;
                    prevRightExtent = Math.Max(runBounds.Right, cursorX);
                    prevMinGapAfter = 0.0;
                    previousWasCluster = false;
                    hasItems = true;
                    break;
                }

                case MartyriaNode martyria:
                {
                    var musicStyle = styles.FindMusicStyle(martyria.MusicStyleId) ?? defaultMusicStyle;
                    var composedResult = _clusterComposer.ComposeMartyria(martyria, musicStyle);
                    if (composedResult.IsFailure)
                    {
                        return Result.Fail<SingleLineLayoutResult>(composedResult.Error);
                    }

                    var composed = composedResult.Value;
                    diagnostics.AddRange(composed.Diagnostics);

                    double itemOriginX;
                    if (!hasItems)
                    {
                        itemOriginX = originXPt + composed.LeftOverhangPt;
                    }
                    else
                    {
                        var gap = Math.Max(prevMinGapAfter, 0.25 * musicStyle.FontSizePt);
                        itemOriginX = Math.Max(
                            cursorX + gap,
                            prevRightExtent + gap + composed.LeftOverhangPt);
                    }

                    EmitComposedClusterRuns(
                        paragraph.Id,
                        martyria.Id,
                        composed,
                        musicStyle.FontSizePt,
                        itemOriginX,
                        rowRuns);

                    var fragment = BuildClusterFragment(
                        paragraph.Id,
                        martyria.Id,
                        LineFragmentKind.Martyria,
                        martyria.NoteSignId,
                        composed,
                        itemOriginX);
                    rowFragments.Add(fragment);

                    cursorX = itemOriginX + composed.AdvanceWidthPt;
                    prevRightExtent = Math.Max(itemOriginX + composed.CombinedBoundsPt.Right, cursorX);
                    prevMinGapAfter = musicStyle.ClusterGapEm * musicStyle.FontSizePt;
                    previousSignId = martyria.NoteSignId;
                    previousWasCluster = true;
                    hasItems = true;
                    break;
                }

                case InlineImage image:
                {
                    var widthPt = Math.Max(1.0, image.WidthPt);
                    var heightPt = Math.Max(1.0, image.HeightPt);
                    var itemOriginX = hasItems
                        ? Math.Max(cursorX + 4.0, prevRightExtent + 4.0)
                        : originXPt;
                    var imageBounds = new RectPt(itemOriginX, -heightPt, widthPt, heightPt);

                    rowFragments.Add(new LineFragment(
                        LineFragmentKind.InlineImage,
                        paragraph.Id,
                        image.Id,
                        new PointPt(itemOriginX, 0.0),
                        imageBounds,
                        imageBounds,
                        widthPt,
                        assetId: image.AssetId));

                    cursorX = itemOriginX + widthPt;
                    prevRightExtent = cursorX;
                    prevMinGapAfter = 0.0;
                    previousWasCluster = false;
                    hasItems = true;
                    break;
                }

                case SoftLineBreak softBreak:
                {
                    FlushRow(softBreak);
                    break;
                }
            }
        }

        if (!hasFlushedAnyRow || rowFragments.Count > 0)
        {
            FlushRow(trailingBreak: null);
        }

        var normalizedRuns = allRuns.ToImmutable();
        var normalizedFragments = allFragments.ToImmutable();

        var lineBounds = new RectPt(originXPt, 0.0, Math.Max(0.0, maxLineRight - originXPt), maxLineBottom);
        var line = new LineLayout(lineIndex, lineBounds, firstRowBaselineYPt, normalizedRuns);

        var hitTargets = normalizedFragments
            .Select(static f => new HitTestTarget(
                PageIndex: 0,
                BoundsPt: f.BoundsPt,
                CaretPosition: CaretPosition.AfterInline(f.BlockId, f.InlineId)))
            .ToImmutableArray();

        return Result.Ok(new SingleLineLayoutResult(
            line,
            normalizedFragments,
            new HitTestIndex(hitTargets),
            diagnostics.ToImmutable()));
    }

    private static void EmitComposedClusterRuns(
        BlockId blockId,
        InlineId inlineId,
        ComposedCluster composed,
        double musicFontSizePt,
        double itemOriginX,
        ImmutableArray<DisplayGlyphRun>.Builder runs)
    {
        foreach (var part in composed.NotationParts)
        {
            var pos = new PointPt(itemOriginX + part.PositionPt.X, part.PositionPt.Y);
            var bounds = TranslateRect(part.BoundsPt, itemOriginX, 0.0);
            var fontRef = new ResolvedFontRef(
                FontFamily: part.SubFontId,
                FontSizePt: musicFontSizePt,
                SubFontId: part.SubFontId,
                FontVersion: composed.ProfileVersion);

            runs.Add(new DisplayGlyphRun(
                blockId,
                inlineId,
                fontRef,
                part.ColorHex,
                pos,
                [new DisplayGlyph(part.GlyphId, pos, part.AdvanceXPt)],
                bounds));
        }

        if (composed.Lyrics is { } lyrics)
        {
            var lyricsOrigin = new PointPt(itemOriginX + lyrics.OriginPt.X, lyrics.OriginPt.Y);
            var lyricsGlyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(lyrics.Shaped.Glyphs.Length);
            var penX = lyricsOrigin.X;
            foreach (var sg in lyrics.Shaped.Glyphs)
            {
                lyricsGlyphs.Add(new DisplayGlyph(
                    sg.GlyphId,
                    new PointPt(penX + sg.OffsetXPt, lyricsOrigin.Y + sg.OffsetYPt),
                    sg.AdvanceXPt));
                penX += sg.AdvanceXPt;
            }

            var lyricsBounds = TranslateRect(lyrics.BoundsPt, itemOriginX, 0.0);
            runs.Add(new DisplayGlyphRun(
                blockId,
                inlineId,
                lyrics.Font,
                lyrics.ColorHex,
                lyricsOrigin,
                lyricsGlyphs.MoveToImmutable(),
                lyricsBounds));
        }
    }

    private static LineFragment BuildClusterFragment(
        BlockId blockId,
        InlineId inlineId,
        LineFragmentKind kind,
        SignId baseSignId,
        ComposedCluster composed,
        double itemOriginX)
    {
        var components = composed.NotationParts
            .Where(static p => p.Kind == ClusterPartKind.Component && p.ComponentId.HasValue)
            .Select(p => new ComponentHitBox(
                p.ComponentId!.Value,
                p.SignId,
                p.AnchorRole ?? AnchorRole.Above,
                TranslateRect(p.BoundsPt, itemOriginX, 0.0)))
            .ToImmutableArray();

        var isonPart = composed.NotationParts.FirstOrDefault(static p => p.Kind == ClusterPartKind.Ison);

        return new LineFragment(
            kind,
            blockId,
            inlineId,
            new PointPt(itemOriginX, 0.0),
            TranslateRect(composed.CombinedBoundsPt, itemOriginX, 0.0),
            TranslateRect(composed.NeumeBoundsPt, itemOriginX, 0.0),
            composed.AdvanceWidthPt,
            baseSignId: baseSignId,
            components: components,
            isonSignId: isonPart?.SignId,
            isonBoundsPt: composed.IsonBoundsPt is { } ib ? TranslateRect(ib, itemOriginX, 0.0) : null,
            lyricsText: composed.Lyrics?.Text,
            lyricsBoundsPt: composed.LyricsBoundsPt is { } lb ? TranslateRect(lb, itemOriginX, 0.0) : null);
    }

    private static ImmutableArray<DisplayGlyphRun> ShiftRunsVertically(
        ImmutableArray<DisplayGlyphRun>.Builder runs,
        double deltaY)
    {
        if (Math.Abs(deltaY) < 1e-9)
        {
            return runs.ToImmutable();
        }

        var shifted = ImmutableArray.CreateBuilder<DisplayGlyphRun>(runs.Count);
        foreach (var run in runs)
        {
            var glyphs = run.Glyphs
                .Select(g => g with { PositionPt = new PointPt(g.PositionPt.X, g.PositionPt.Y + deltaY) })
                .ToImmutableArray();

            shifted.Add(run with
            {
                OriginPt = new PointPt(run.OriginPt.X, run.OriginPt.Y + deltaY),
                Glyphs = glyphs,
                BoundsPt = TranslateRect(run.BoundsPt, 0.0, deltaY),
            });
        }

        return shifted.MoveToImmutable();
    }

    private static ImmutableArray<LineFragment> ShiftFragmentsVertically(
        ImmutableArray<LineFragment>.Builder fragments,
        double deltaY)
    {
        if (Math.Abs(deltaY) < 1e-9)
        {
            return fragments.ToImmutable();
        }

        var shifted = ImmutableArray.CreateBuilder<LineFragment>(fragments.Count);
        foreach (var frag in fragments)
        {
            var shiftedComponents = frag.Components
                .Select(c => c with { BoundsPt = TranslateRect(c.BoundsPt, 0.0, deltaY) })
                .ToImmutableArray();

            shifted.Add(frag with
            {
                OriginPt = new PointPt(frag.OriginPt.X, frag.OriginPt.Y + deltaY),
                BoundsPt = TranslateRect(frag.BoundsPt, 0.0, deltaY),
                CoreBoundsPt = TranslateRect(frag.CoreBoundsPt, 0.0, deltaY),
                Components = shiftedComponents,
                IsonBoundsPt = frag.IsonBoundsPt is { } ib ? TranslateRect(ib, 0.0, deltaY) : null,
                LyricsBoundsPt = frag.LyricsBoundsPt is { } lb ? TranslateRect(lb, 0.0, deltaY) : null,
            });
        }

        return shifted.MoveToImmutable();
    }

    private double ComputeDefaultRowAnchorYPt(MusicStyle defaultMusicStyle, TextStyle defaultTextStyle)
    {
        var resolvedProfile = _fontResolver.ResolveNotationProfile(defaultMusicStyle.FontProfileId);
        var maxAscenderPt = 0.0;
        if (resolvedProfile.Profile is { } profile)
        {
            foreach (var subFont in profile.SubFonts)
            {
                if (subFont.UnitsPerEm > 0 && subFont.AscenderUnits is > 0)
                {
                    var ascenderPt = (double)subFont.AscenderUnits.Value
                        / subFont.UnitsPerEm
                        * subFont.ScaleFactor
                        * defaultMusicStyle.FontSizePt;
                    if (ascenderPt > maxAscenderPt)
                    {
                        maxAscenderPt = ascenderPt;
                    }
                }
            }
        }

        // Reserve consistent ascender headroom for base neumes, stacked components, and ison marks
        // so adding taller signs above or below a cluster does not shift existing elements vertically.
        return Math.Max(
            Math.Max(maxAscenderPt, defaultMusicStyle.FontSizePt * 2.25),
            defaultTextStyle.FontSizePt);
    }

    private double ComputeNeumeVisualBaselineOffsetYPt(MusicStyle defaultMusicStyle)
    {
        var resolvedProfile = _fontResolver.ResolveNotationProfile(defaultMusicStyle.FontProfileId);
        if (resolvedProfile.Profile is not { } profile || profile.Signs.IsDefaultOrEmpty)
        {
            return 0.0;
        }

        SignId? referenceSignId = null;
        SignId[] preferredSigns =
        [
            new SignId("neume.oligon"),
            new SignId("neume.ison"),
        ];

        foreach (var candidate in preferredSigns)
        {
            if (profile.TryGetSign(candidate, out _))
            {
                referenceSignId = candidate;
                break;
            }
        }

        referenceSignId ??= profile.Signs[0].SignId;

        var referenceCluster = new NeumeCluster(
            new InlineId("__baseline_ref__"),
            new MusicSectionId("__baseline_sec__"),
            referenceSignId.Value,
            musicFontProfileId: defaultMusicStyle.FontProfileId,
            musicStyleId: defaultMusicStyle.Id);

        var measured = _clusterComposer.Compose(referenceCluster, defaultMusicStyle);
        if (measured.IsFailure || measured.Value.NeumeBoundsPt.Height <= 0.0)
        {
            return 0.0;
        }

        return measured.Value.NeumeBoundsPt.Bottom;
    }

    private static RectPt TranslateRect(RectPt rect, double dx, double dy)
        => new(rect.X + dx, rect.Y + dy, rect.Width, rect.Height);
}
