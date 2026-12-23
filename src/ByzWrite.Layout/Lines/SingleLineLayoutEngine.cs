using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Text;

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
        var wrappedResult = LayoutParagraphCore(
            paragraph,
            styles,
            double.PositiveInfinity,
            originXPt,
            lineIndex);

        if (wrappedResult.IsFailure)
        {
            return Result.Fail<SingleLineLayoutResult>(wrappedResult.Error);
        }

        var wrapped = wrappedResult.Value;
        var allRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>();
        var allFragments = ImmutableArray.CreateBuilder<LineFragment>();

        foreach (var row in wrapped.Rows)
        {
            allRuns.AddRange(row.Line.GlyphRuns);
            allFragments.AddRange(row.Fragments);
        }

        var firstRowBaselineYPt = wrapped.Rows.IsEmpty
            ? 0.0
            : wrapped.Rows[0].Line.BaselineYPt;

        var line = new LineLayout(lineIndex, wrapped.BoundsPt, firstRowBaselineYPt, allRuns.ToImmutable(), paragraph.Id);

        return Result.Ok(new SingleLineLayoutResult(
            line,
            allFragments.ToImmutable(),
            wrapped.HitTestIndex,
            wrapped.Diagnostics));
    }

    /// <summary>
    /// Breaks a mixed <see cref="FlowParagraph"/> into deterministic visual rows constrained to
    /// <paramref name="maxWidthPt"/> (or unconstrained when <see cref="double.PositiveInfinity"/>).
    /// Overwide indivisible items stay on their own row at authored size with a
    /// <see cref="DiagnosticCodes.LayoutLineOverflow"/> warning diagnostic.
    /// </summary>
    public Result<ParagraphLayoutResult, Diagnostic> LayoutParagraphWrapped(
        FlowParagraph paragraph,
        DocumentStyles styles,
        double maxWidthPt,
        double originXPt = 0.0,
        int startingLineIndex = 0,
        double firstLineIndentPt = 0.0,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paragraph);
        ArgumentNullException.ThrowIfNull(styles);

        if (double.IsNaN(maxWidthPt) || maxWidthPt <= 0.0)
        {
            return Result.Fail<ParagraphLayoutResult>(
                DiagnosticCodes.DocInvalidDimensions,
                $"Max row width '{maxWidthPt}' must be positive or PositiveInfinity.",
                paragraph.Id.Value);
        }

        return LayoutParagraphCore(
            paragraph,
            styles,
            maxWidthPt,
            originXPt,
            startingLineIndex,
            firstLineIndentPt,
            cancellationToken);
    }

    private Result<ParagraphLayoutResult, Diagnostic> LayoutParagraphCore(
        FlowParagraph paragraph,
        DocumentStyles styles,
        double maxWidthPt,
        double originXPt,
        int startingLineIndex,
        double firstLineIndentPt = 0.0,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paragraph);
        ArgumentNullException.ThrowIfNull(styles);

        cancellationToken.ThrowIfCancellationRequested();

        const double widthEpsilon = 1e-6;
        const double rowSpacingPt = 4.0;
        var isWidthConstrained = !double.IsPositiveInfinity(maxWidthPt);
        var effectiveFirstLineIndent = firstLineIndentPt > 0.0 && double.IsFinite(firstLineIndentPt)
            ? (isWidthConstrained ? Math.Min(firstLineIndentPt, Math.Max(0.0, maxWidthPt - 1.0)) : firstLineIndentPt)
            : 0.0;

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

        var rows = ImmutableArray.CreateBuilder<WrappedRowLayout>();
        var allHitTargets = ImmutableArray.CreateBuilder<HitTestTarget>();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        var lineHeightMultiplier = paragraphStyle is not null && paragraphStyle.LineHeightMultiplier > 0.0
            ? paragraphStyle.LineHeightMultiplier
            : 1.35;
        var minRowHeightPt = Math.Max(defaultTextStyle.FontSizePt * lineHeightMultiplier, 14.0);
        var defaultRowAnchorYPt = ComputeDefaultRowAnchorYPt(defaultMusicStyle, defaultTextStyle);
        var textRunBaselineOffsetY = ComputeNeumeVisualBaselineOffsetYPt(defaultMusicStyle);

        var rowRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>();
        var rowFragments = ImmutableArray.CreateBuilder<LineFragment>();

        var rowStartX = originXPt + effectiveFirstLineIndent;
        var cursorX = rowStartX;
        var prevRightExtent = rowStartX;
        var prevMinGapAfter = 0.0;
        SignId? previousSignId = null;
        var previousWasCluster = false;
        var hasItems = false;
        var rowHasOverflow = false;

        var currentTopY = 0.0;
        var hasFlushedAnyRow = false;
        var maxLineRight = originXPt;
        var maxLineBottom = defaultMusicStyle.FontSizePt;

        void FlushRow(SoftLineBreak? trailingBreak, bool advanceToNextRow)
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

            var rowRight = normalizedRowFragments.Length > 0
                ? Math.Max(cursorX, normalizedRowFragments.Max(static f => f.BoundsPt.Right))
                : originXPt;
            var rowBottom = normalizedRowFragments.Length > 0
                ? Math.Max(deltaY, rowMaxBottom + deltaY)
                : currentTopY + Math.Max(rowAnchorY, trailingBreak is not null ? minRowHeightPt : defaultMusicStyle.FontSizePt);

            maxLineRight = Math.Max(maxLineRight, rowRight);
            maxLineBottom = hasFlushedAnyRow ? Math.Max(maxLineBottom, rowBottom) : rowBottom;

            var finalRowFragments = normalizedRowFragments;
            var rowHeight = Math.Max(rowBottom - currentTopY, minRowHeightPt);
            var nextTopY = currentTopY + rowHeight + rowSpacingPt;

            if (trailingBreak is not null)
            {
                var breakMarkerRect = new RectPt(rowRight, currentTopY, 4.0, Math.Max(12.0, rowHeight));

                var breakFragment = new LineFragment(
                    LineFragmentKind.SoftLineBreak,
                    paragraph.Id,
                    trailingBreak.Id,
                    new PointPt(originXPt, nextTopY),
                    breakMarkerRect,
                    breakMarkerRect,
                    0.0);

                finalRowFragments = normalizedRowFragments.Add(breakFragment);
                maxLineBottom = Math.Max(maxLineBottom, nextTopY + minRowHeightPt);
            }

            var rowBounds = new RectPt(
                originXPt,
                currentTopY,
                Math.Max(0.0, rowRight - originXPt),
                Math.Max(0.0, rowBottom - currentTopY));
            var rowLine = new LineLayout(
                startingLineIndex + rows.Count,
                rowBounds,
                deltaY + textRunBaselineOffsetY,
                normalizedRowRuns,
                paragraph.Id);

            rows.Add(new WrappedRowLayout(
                rowLine,
                finalRowFragments,
                hasOverflow: rowHasOverflow,
                endsWithSoftLineBreak: trailingBreak is not null));

            foreach (var fragment in finalRowFragments)
            {
                allHitTargets.Add(new HitTestTarget(
                    PageIndex: 0,
                    BoundsPt: fragment.BoundsPt,
                    CaretPosition: CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId)));
            }

            if (trailingBreak is not null || advanceToNextRow)
            {
                currentTopY = nextTopY;
            }

            hasFlushedAnyRow = true;
            rowRuns.Clear();
            rowFragments.Clear();
            rowStartX = originXPt;
            cursorX = rowStartX;
            prevRightExtent = rowStartX;
            prevMinGapAfter = 0.0;
            previousWasCluster = false;
            hasItems = false;
            rowHasOverflow = false;
        }

        void EnsureNonOverflowRow()
        {
            if (rowHasOverflow && hasItems)
            {
                FlushRow(trailingBreak: null, advanceToNextRow: true);
            }
        }

        void RecordOverflow(InlineId inlineId, string kindLabel, double actualWidthPt)
        {
            rowHasOverflow = true;
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.LayoutLineOverflow,
                $"Inline '{inlineId.Value}' ({kindLabel}) width {actualWidthPt:F2}pt exceeds max row width {maxWidthPt:F2}pt and was kept on its own row at authored size.",
                inlineId.Value));
        }

        double ComputeTextRunOriginX(double leftOverhang, double fontSizePt)
        {
            if (!hasItems)
            {
                return rowStartX + leftOverhang;
            }

            if (previousWasCluster)
            {
                var textGap = Math.Max(prevMinGapAfter, 0.20 * fontSizePt);
                return Math.Max(
                    cursorX + textGap,
                    prevRightExtent + textGap + leftOverhang);
            }

            return cursorX;
        }

        void CommitTextSlice(
            TextRun textRun,
            TextStyle textStyle,
            ResolvedFontRef effectiveFont,
            ShapedTextResult shaped,
            double itemOriginX,
            int graphemeStartOffset)
        {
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
                effectiveFont,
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
                graphemeLength: shaped.GraphemeToFirstGlyphIndex.Length,
                graphemeStartOffset: graphemeStartOffset));

            cursorX = itemOriginX + shaped.TotalAdvancePt;
            prevRightExtent = Math.Max(runBounds.Right, cursorX);
            prevMinGapAfter = 0.0;
            previousWasCluster = false;
            hasItems = true;
        }

        foreach (var inline in paragraph.Inlines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            switch (inline)
            {
                case NeumeCluster cluster:
                {
                    EnsureNonOverflowRow();

                    var musicStyle = cluster.MusicStyleId is { } msid
                        ? styles.FindMusicStyle(msid) ?? defaultMusicStyle
                        : defaultMusicStyle;
                    var clusterLyricsStyle = musicStyle.LyricsTextStyleId is { } clsid
                        ? styles.FindTextStyle(clsid) ?? lyricsTextStyle
                        : lyricsTextStyle;

                    var composedResult = _clusterComposer.Compose(cluster, musicStyle, clusterLyricsStyle, previousSignId);
                    if (composedResult.IsFailure)
                    {
                        return Result.Fail<ParagraphLayoutResult>(composedResult.Error);
                    }

                    var composed = composedResult.Value;
                    diagnostics.AddRange(composed.Diagnostics);

                    var extraBefore = cluster.VisualOverrides.ExtraSpaceBeforeEm * musicStyle.FontSizePt;
                    var extraAfter = cluster.VisualOverrides.ExtraSpaceAfterEm * musicStyle.FontSizePt;

                    double ComputeClusterOriginX()
                    {
                        if (!hasItems)
                        {
                            return rowStartX + composed.LeftOverhangPt + extraBefore;
                        }

                        var effectiveGap = previousWasCluster
                            ? prevMinGapAfter
                            : Math.Max(prevMinGapAfter, 0.25 * musicStyle.FontSizePt);
                        return Math.Max(
                            cursorX + effectiveGap + extraBefore,
                            prevRightExtent + effectiveGap + composed.LeftOverhangPt + extraBefore);
                    }

                    double ComputeClusterActualRight(double candidateOriginX)
                    {
                        var candidateCursorX = candidateOriginX + composed.AdvanceWidthPt + extraAfter;
                        var candidateOverhangRight = candidateOriginX + composed.AdvanceWidthPt + composed.RightOverhangPt;
                        var candidateCombinedRight = candidateOriginX + composed.CombinedBoundsPt.Right;
                        return Math.Max(candidateCombinedRight, Math.Max(candidateOverhangRight, candidateCursorX));
                    }

                    var itemOriginX = ComputeClusterOriginX();
                    var actualRight = ComputeClusterActualRight(itemOriginX);

                    if (isWidthConstrained && hasItems && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        FlushRow(trailingBreak: null, advanceToNextRow: true);
                        itemOriginX = ComputeClusterOriginX();
                        actualRight = ComputeClusterActualRight(itemOriginX);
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
                        itemOriginX,
                        cluster.MusicSectionId);
                    rowFragments.Add(fragment);

                    cursorX = itemOriginX + composed.AdvanceWidthPt + extraAfter;
                    prevRightExtent = Math.Max(itemOriginX + composed.AdvanceWidthPt + composed.RightOverhangPt, cursorX);
                    prevMinGapAfter = musicStyle.ClusterGapEm * musicStyle.FontSizePt;
                    previousSignId = cluster.BaseSignId;
                    previousWasCluster = true;
                    hasItems = true;

                    if (isWidthConstrained && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        RecordOverflow(cluster.Id, "NeumeCluster", actualRight - originXPt);
                    }

                    break;
                }

                case TextRun textRun:
                {
                    EnsureNonOverflowRow();

                    var textStyle = styles.FindTextStyle(textRun.TextStyleId) ?? defaultTextStyle;
                    var resolvedTextResult = _fontResolver.ResolveTextFont(
                        textStyle.FontFamily,
                        textStyle.FontSizePt,
                        textStyle.IsBold,
                        textStyle.IsItalic,
                        textStyle.Language);
                    if (resolvedTextResult.IsFailure)
                    {
                        return Result.Fail<ParagraphLayoutResult>(resolvedTextResult.Error);
                    }

                    var resolvedText = resolvedTextResult.Value;
                    diagnostics.AddRange(resolvedText.Diagnostics);

                    if (!isWidthConstrained)
                    {
                        var shapedResult = _textShaper.Shape(textRun.Text, resolvedText.EffectiveFont, textStyle.Language);
                        if (shapedResult.IsFailure)
                        {
                            return Result.Fail<ParagraphLayoutResult>(shapedResult.Error);
                        }

                        var shaped = shapedResult.Value;
                        var leftOverhang = Math.Max(0.0, -shaped.BoundingBoxPt.Left);
                        var itemOriginX = ComputeTextRunOriginX(leftOverhang, textStyle.FontSizePt);
                        CommitTextSlice(textRun, textStyle, resolvedText.EffectiveFont, shaped, itemOriginX, graphemeStartOffset: 0);
                        break;
                    }

                    var segments = TextBreakScanner.Segment(textRun.Text);
                    if (segments.IsEmpty)
                    {
                        var shapedResult = _textShaper.Shape(textRun.Text, resolvedText.EffectiveFont, textStyle.Language);
                        if (shapedResult.IsFailure)
                        {
                            return Result.Fail<ParagraphLayoutResult>(shapedResult.Error);
                        }

                        var shaped = shapedResult.Value;
                        var leftOverhang = Math.Max(0.0, -shaped.BoundingBoxPt.Left);
                        var itemOriginX = ComputeTextRunOriginX(leftOverhang, textStyle.FontSizePt);
                        CommitTextSlice(textRun, textStyle, resolvedText.EffectiveFont, shaped, itemOriginX, graphemeStartOffset: 0);
                        break;
                    }

                    Result<(ShapedTextResult Shaped, double ItemOriginX, double VisibleRightPt), Diagnostic> MeasureRange(
                        int startSegIndex,
                        int endSegIndex)
                    {
                        var startSeg = segments[startSegIndex];
                        var endSeg = segments[endSegIndex];
                        var utf16Len = (endSeg.Utf16Start + endSeg.Utf16Length) - startSeg.Utf16Start;
                        var sliceText = textRun.Text.Substring(startSeg.Utf16Start, utf16Len);

                        var shapedResult = _textShaper.Shape(sliceText, resolvedText.EffectiveFont, textStyle.Language);
                        if (shapedResult.IsFailure)
                        {
                            return Result.Fail<(ShapedTextResult, double, double)>(shapedResult.Error);
                        }

                        var shaped = shapedResult.Value;
                        var leftOverhang = Math.Max(0.0, -shaped.BoundingBoxPt.Left);
                        var candidateOriginX = ComputeTextRunOriginX(leftOverhang, textStyle.FontSizePt);

                        var totalGraphemes = (endSeg.GraphemeStart + endSeg.GraphemeLength) - startSeg.GraphemeStart;
                        var trimmedGraphemes = (endSeg.GraphemeStart + endSeg.TrimmedGraphemeLength) - startSeg.GraphemeStart;
                        var visibleRight = ComputeVisibleTextRightPt(
                            shaped,
                            candidateOriginX,
                            totalGraphemes,
                            trimmedGraphemes,
                            endSeg.IsWhitespaceOnly && startSegIndex == endSegIndex);

                        return Result.Ok((shaped, candidateOriginX, visibleRight));
                    }

                    var segIdx = 0;
                    while (segIdx < segments.Length)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        EnsureNonOverflowRow();

                        var lastIdx = segments.Length - 1;
                        var fullRemainingResult = MeasureRange(segIdx, lastIdx);
                        if (fullRemainingResult.IsFailure)
                        {
                            return Result.Fail<ParagraphLayoutResult>(fullRemainingResult.Error);
                        }

                        var fullRemaining = fullRemainingResult.Value;
                        if ((fullRemaining.VisibleRightPt - originXPt) <= maxWidthPt + widthEpsilon)
                        {
                            CommitTextSlice(
                                textRun,
                                textStyle,
                                resolvedText.EffectiveFont,
                                fullRemaining.Shaped,
                                fullRemaining.ItemOriginX,
                                segments[segIdx].GraphemeStart);
                            break;
                        }

                        var minAtomicEndIdx = segIdx;
                        if (!hasItems && segments[segIdx].IsWhitespaceOnly && segIdx + 1 < segments.Length)
                        {
                            minAtomicEndIdx = segIdx + 1;
                        }

                        var bestEndIdx = -1;
                        ShapedTextResult? bestShaped = null;
                        var bestOriginX = 0.0;

                        for (var endIdx = minAtomicEndIdx; endIdx < lastIdx; endIdx++)
                        {
                            var candidateResult = MeasureRange(segIdx, endIdx);
                            if (candidateResult.IsFailure)
                            {
                                return Result.Fail<ParagraphLayoutResult>(candidateResult.Error);
                            }

                            var candidate = candidateResult.Value;
                            if ((candidate.VisibleRightPt - originXPt) <= maxWidthPt + widthEpsilon)
                            {
                                bestEndIdx = endIdx;
                                bestShaped = candidate.Shaped;
                                bestOriginX = candidate.ItemOriginX;
                            }
                            else
                            {
                                break;
                            }
                        }

                        if (bestEndIdx >= segIdx && bestShaped is not null)
                        {
                            CommitTextSlice(
                                textRun,
                                textStyle,
                                resolvedText.EffectiveFont,
                                bestShaped,
                                bestOriginX,
                                segments[segIdx].GraphemeStart);

                            segIdx = bestEndIdx + 1;
                            if (segIdx < segments.Length)
                            {
                                FlushRow(trailingBreak: null, advanceToNextRow: true);
                            }

                            continue;
                        }

                        if (hasItems)
                        {
                            FlushRow(trailingBreak: null, advanceToNextRow: true);
                            continue;
                        }

                        var atomicResult = MeasureRange(segIdx, minAtomicEndIdx);
                        if (atomicResult.IsFailure)
                        {
                            return Result.Fail<ParagraphLayoutResult>(atomicResult.Error);
                        }

                        var atomic = atomicResult.Value;
                        CommitTextSlice(
                            textRun,
                            textStyle,
                            resolvedText.EffectiveFont,
                            atomic.Shaped,
                            atomic.ItemOriginX,
                            segments[segIdx].GraphemeStart);

                        if ((atomic.VisibleRightPt - originXPt) > maxWidthPt + widthEpsilon)
                        {
                            RecordOverflow(textRun.Id, "TextRun", atomic.VisibleRightPt - originXPt);
                        }

                        segIdx = minAtomicEndIdx + 1;
                        if (segIdx < segments.Length)
                        {
                            FlushRow(trailingBreak: null, advanceToNextRow: true);
                        }
                    }

                    break;
                }

                case MartyriaNode martyria:
                {
                    EnsureNonOverflowRow();

                    var musicStyle = styles.FindMusicStyle(martyria.MusicStyleId) ?? defaultMusicStyle;
                    var composedResult = _clusterComposer.ComposeMartyria(martyria, musicStyle);
                    if (composedResult.IsFailure)
                    {
                        return Result.Fail<ParagraphLayoutResult>(composedResult.Error);
                    }

                    var composed = composedResult.Value;
                    diagnostics.AddRange(composed.Diagnostics);

                    double ComputeMartyriaOriginX()
                    {
                        if (!hasItems)
                        {
                            return rowStartX + composed.LeftOverhangPt;
                        }

                        var gap = Math.Max(prevMinGapAfter, 0.25 * musicStyle.FontSizePt);
                        return Math.Max(
                            cursorX + gap,
                            prevRightExtent + gap + composed.LeftOverhangPt);
                    }

                    double ComputeMartyriaActualRight(double candidateOriginX)
                    {
                        var candidateCursorX = candidateOriginX + composed.AdvanceWidthPt;
                        return Math.Max(candidateOriginX + composed.CombinedBoundsPt.Right, candidateCursorX);
                    }

                    var itemOriginX = ComputeMartyriaOriginX();
                    var actualRight = ComputeMartyriaActualRight(itemOriginX);

                    if (isWidthConstrained && hasItems && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        FlushRow(trailingBreak: null, advanceToNextRow: true);
                        itemOriginX = ComputeMartyriaOriginX();
                        actualRight = ComputeMartyriaActualRight(itemOriginX);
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
                        itemOriginX,
                        martyria.MusicSectionId);
                    rowFragments.Add(fragment);

                    cursorX = itemOriginX + composed.AdvanceWidthPt;
                    prevRightExtent = Math.Max(itemOriginX + composed.CombinedBoundsPt.Right, cursorX);
                    prevMinGapAfter = musicStyle.ClusterGapEm * musicStyle.FontSizePt;
                    previousSignId = martyria.NoteSignId;
                    previousWasCluster = true;
                    hasItems = true;

                    if (isWidthConstrained && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        RecordOverflow(martyria.Id, "Martyria", actualRight - originXPt);
                    }

                    break;
                }

                case InlineImage image:
                {
                    EnsureNonOverflowRow();

                    var widthPt = Math.Max(1.0, image.WidthPt);
                    var heightPt = Math.Max(1.0, image.HeightPt);

                    var itemOriginX = hasItems
                        ? Math.Max(cursorX + 4.0, prevRightExtent + 4.0)
                        : rowStartX;
                    var actualRight = itemOriginX + widthPt;

                    if (isWidthConstrained && hasItems && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        FlushRow(trailingBreak: null, advanceToNextRow: true);
                        itemOriginX = rowStartX;
                        actualRight = itemOriginX + widthPt;
                    }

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

                    if (isWidthConstrained && (actualRight - originXPt) > maxWidthPt + widthEpsilon)
                    {
                        RecordOverflow(image.Id, "InlineImage", actualRight - originXPt);
                    }

                    break;
                }

                case SoftLineBreak softBreak:
                {
                    FlushRow(softBreak, advanceToNextRow: true);
                    break;
                }
            }
        }

        if (!hasFlushedAnyRow || rowFragments.Count > 0)
        {
            FlushRow(trailingBreak: null, advanceToNextRow: false);
        }

        var paragraphBounds = new RectPt(originXPt, 0.0, Math.Max(0.0, maxLineRight - originXPt), maxLineBottom);

        return Result.Ok(new ParagraphLayoutResult(
            paragraph.Id,
            paragraphBounds,
            maxWidthPt,
            rows.ToImmutable(),
            new HitTestIndex(allHitTargets.ToImmutable()),
            diagnostics.ToImmutable()));
    }

    private static double ComputeVisibleTextRightPt(
        ShapedTextResult shaped,
        double itemOriginX,
        int totalGraphemes,
        int trimmedGraphemes,
        bool isWhitespaceOnly)
    {
        if (isWhitespaceOnly || trimmedGraphemes >= totalGraphemes)
        {
            return Math.Max(itemOriginX + shaped.BoundingBoxPt.Right, itemOriginX + shaped.TotalAdvancePt);
        }

        var clampedTrimmed = Math.Clamp(trimmedGraphemes, 0, shaped.GraphemeToFirstGlyphIndex.Length);
        var trimmedAdvancePt = ShapedTextMetrics.GetCaretXPt(shaped, clampedTrimmed);
        var maxTrimmedInkRight = trimmedAdvancePt;

        foreach (var glyph in shaped.Glyphs)
        {
            if (glyph.GraphemeClusterIndex < clampedTrimmed && glyph.BoundsPt.Right > maxTrimmedInkRight)
            {
                maxTrimmedInkRight = glyph.BoundsPt.Right;
            }
        }

        return itemOriginX + maxTrimmedInkRight;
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
        double itemOriginX,
        MusicSectionId musicSectionId)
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
            lyricsBoundsPt: composed.LyricsBoundsPt is { } lb ? TranslateRect(lb, itemOriginX, 0.0) : null,
            musicSectionId: musicSectionId);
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
