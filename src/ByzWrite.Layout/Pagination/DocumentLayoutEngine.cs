using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;

namespace ByzWrite.Layout.Pagination;

/// <summary>
/// Deterministic full document pagination engine converting a <see cref="DocumentSnapshot"/>
/// and <see cref="PageSettings"/> into page-local <see cref="PageLayout"/> display lists in points (<c>pt</c>).
/// </summary>
public sealed class DocumentLayoutEngine : ILayoutEngine
{
    private const double Epsilon = 1e-6;
    private const double DefaultDecorationSpaceAfterPt = 6.0;

    private readonly IFontResolver _fontResolver;
    private readonly SingleLineLayoutEngine _lineEngine;

    public DocumentLayoutEngine(
        IFontResolver fontResolver,
        SingleLineLayoutEngine lineEngine)
    {
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(lineEngine);

        _fontResolver = fontResolver;
        _lineEngine = lineEngine;
    }

    public Task<Result<LayoutSnapshot, Diagnostic>> LayoutAsync(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(pageSettings);

        cancellationToken.ThrowIfCancellationRequested();
        var result = Layout(snapshot, pageSettings, cancellationToken);
        return Task.FromResult(result);
    }

    public Result<LayoutSnapshot, Diagnostic> Layout(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(pageSettings);

        cancellationToken.ThrowIfCancellationRequested();

        var settingsError = ValidatePageSettings(pageSettings);
        if (settingsError is not null)
        {
            return Result.Fail<LayoutSnapshot>(settingsError);
        }

        var contentWidthPt = pageSettings.WidthPt - pageSettings.InnerMarginPt - pageSettings.OuterMarginPt;
        var contentHeightPt = pageSettings.HeightPt - pageSettings.TopMarginPt - pageSettings.BottomMarginPt;
        var pageSizePt = new SizePt(pageSettings.WidthPt, pageSettings.HeightPt);
        var pageBottomY = pageSettings.TopMarginPt + contentHeightPt;

        var document = snapshot.Document;
        var styles = document.Styles;
        var fontProfileVersions = CollectFontProfileVersions(document);

        var preparedBlocks = new List<PreparedBlock>(document.Blocks.Length);
        foreach (var block in document.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (block)
            {
                case FlowParagraph paragraph:
                {
                    var paraStyle = styles.FindParagraphStyle(paragraph.ParagraphStyleId)
                        ?? styles.FindParagraphStyle(styles.DefaultParagraphStyleId);

                    var firstLineIndentPt = paraStyle?.FirstLineIndentPt ?? 0.0;
                    var wrappedResult = _lineEngine.LayoutParagraphWrapped(
                        paragraph,
                        styles,
                        contentWidthPt,
                        originXPt: 0.0,
                        startingLineIndex: 0,
                        firstLineIndentPt: firstLineIndentPt);

                    if (wrappedResult.IsFailure)
                    {
                        return Result.Fail<LayoutSnapshot>(wrappedResult.Error);
                    }

                    var wrapped = wrappedResult.Value;
                    preparedBlocks.Add(new PreparedBlock(
                        Block: paragraph,
                        Paragraph: paragraph,
                        Wrapped: wrapped,
                        Alignment: paraStyle?.Alignment ?? ParagraphAlignment.Left,
                        SpaceBeforePt: Math.Max(0.0, paraStyle?.SpaceBeforePt ?? 0.0),
                        SpaceAfterPt: Math.Max(0.0, paraStyle?.SpaceAfterPt ?? 0.0),
                        KeepWithNext: paragraph.KeepWithNext,
                        HeadingLevel: paragraph.HeadingLevel,
                        Diagnostics: wrapped.Diagnostics,
                        TotalHeightPt: ComputeParagraphTotalHeight(wrapped.Rows),
                        FirstAtomicHeightPt: ComputeParagraphFirstAtomicHeight(wrapped.Rows)));
                    break;
                }

                case DecorationBlock decoration:
                {
                    var widthPt = Math.Max(1.0, decoration.WidthPt);
                    var heightPt = Math.Max(1.0, decoration.HeightPt);
                    var diagnostics = ImmutableArray<Diagnostic>.Empty;
                    if (widthPt > contentWidthPt + Epsilon)
                    {
                        diagnostics =
                        [
                            Diagnostic.Warning(
                                DiagnosticCodes.LayoutLineOverflow,
                                $"Block '{decoration.Id.Value}' (DecorationBlock) width {widthPt:F2}pt exceeds page content width {contentWidthPt:F2}pt and was placed at authored size.",
                                decoration.Id.Value),
                        ];
                    }

                    preparedBlocks.Add(new PreparedBlock(
                        Block: decoration,
                        Decoration: decoration,
                        Alignment: decoration.Alignment,
                        SpaceBeforePt: 0.0,
                        SpaceAfterPt: DefaultDecorationSpaceAfterPt,
                        KeepWithNext: false,
                        HeadingLevel: null,
                        Diagnostics: diagnostics,
                        DecorationWidthPt: widthPt,
                        DecorationHeightPt: heightPt,
                        TotalHeightPt: heightPt,
                        FirstAtomicHeightPt: heightPt));
                    break;
                }

                default:
                {
                    preparedBlocks.Add(new PreparedBlock(
                        Block: block,
                        Alignment: ParagraphAlignment.Left,
                        SpaceBeforePt: 0.0,
                        SpaceAfterPt: 0.0,
                        KeepWithNext: false,
                        HeadingLevel: null,
                        Diagnostics: ImmutableArray<Diagnostic>.Empty,
                        TotalHeightPt: 0.0,
                        FirstAtomicHeightPt: 0.0));
                    break;
                }
            }
        }

        var pages = ImmutableArray.CreateBuilder<PageLayout>();
        var allHitTargets = ImmutableArray.CreateBuilder<HitTestTarget>();
        var allDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        var currentPageIndex = 0;
        var currentContentBounds = ComputePageContentBounds(pageSettings, currentPageIndex);
        var currentPage = new PageBuilder(currentPageIndex, pageSizePt, currentContentBounds);
        var cursorY = pageSettings.TopMarginPt;
        var pageHasContent = false;
        var pendingSpaceAfterPt = 0.0;
        var brokenKeepChainEndIndex = -1;

        void StartNewPage()
        {
            pages.Add(currentPage.Build());
            currentPageIndex++;
            currentContentBounds = ComputePageContentBounds(pageSettings, currentPageIndex);
            currentPage = new PageBuilder(currentPageIndex, pageSizePt, currentContentBounds);
            cursorY = pageSettings.TopMarginPt;
            pageHasContent = false;
            pendingSpaceAfterPt = 0.0;
        }

        for (var i = 0; i < preparedBlocks.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var prepared = preparedBlocks[i];

            if (prepared.KeepWithNext &&
                i > brokenKeepChainEndIndex &&
                i + 1 < preparedBlocks.Count &&
                preparedBlocks[i + 1].IsFlowableContent)
            {
                var chainEnd = i;
                while (chainEnd + 1 < preparedBlocks.Count &&
                    preparedBlocks[chainEnd].KeepWithNext &&
                    preparedBlocks[chainEnd + 1].IsFlowableContent)
                {
                    chainEnd++;
                }

                var requiredChainHeight = 0.0;
                for (var j = i; j < chainEnd; j++)
                {
                    requiredChainHeight += preparedBlocks[j].TotalHeightPt;
                    requiredChainHeight += preparedBlocks[j].SpaceAfterPt + preparedBlocks[j + 1].SpaceBeforePt;
                }

                requiredChainHeight += preparedBlocks[chainEnd].FirstAtomicHeightPt;

                var effectiveTopGap = pageHasContent
                    ? Math.Max(0.0, pendingSpaceAfterPt + prepared.SpaceBeforePt)
                    : 0.0;

                if (requiredChainHeight > contentHeightPt + Epsilon)
                {
                    allDiagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.LayoutKeepChainBroken,
                        $"Keep-with-next chain starting at block '{prepared.Block.Id.Value}' requires {requiredChainHeight:F2}pt which exceeds page content height {contentHeightPt:F2}pt; breaking chain to maintain forward progress.",
                        prepared.Block.Id.Value));
                    brokenKeepChainEndIndex = chainEnd;
                }
                else if (pageHasContent && (cursorY + effectiveTopGap + requiredChainHeight) > pageBottomY + Epsilon)
                {
                    StartNewPage();
                }
            }

            if (!prepared.Diagnostics.IsDefaultOrEmpty)
            {
                allDiagnostics.AddRange(prepared.Diagnostics);
            }

            switch (prepared.Block)
            {
                case FlowParagraph paragraph:
                {
                    var wrapped = prepared.Wrapped!;
                    var rows = wrapped.Rows;

                    if (rows.IsEmpty)
                    {
                        var gapBefore = pageHasContent
                            ? Math.Max(0.0, pendingSpaceAfterPt + prepared.SpaceBeforePt)
                            : 0.0;
                        var anchorRect = new RectPt(currentContentBounds.Left, cursorY + gapBefore, currentContentBounds.Width, 0.0);
                        currentPage.Anchors.Add(new PageAnchor(
                            paragraph.HeadingLevel.HasValue ? PageAnchorKind.Heading : PageAnchorKind.Block,
                            currentPageIndex,
                            paragraph.Id,
                            anchorRect,
                            HeadingLevel: paragraph.HeadingLevel));
                        allHitTargets.Add(new HitTestTarget(
                            currentPageIndex,
                            anchorRect,
                            CaretPosition.AtBlockStart(paragraph.Id)));
                        pendingSpaceAfterPt = prepared.SpaceAfterPt;
                        break;
                    }

                    for (var r = 0; r < rows.Length; r++)
                    {
                        var row = rows[r];
                        var rowHeight = row.Line.BoundsPt.Height;
                        var gapBefore = r == 0
                            ? (pageHasContent ? Math.Max(0.0, pendingSpaceAfterPt + prepared.SpaceBeforePt) : 0.0)
                            : (pageHasContent ? Math.Max(0.0, row.Line.BoundsPt.Top - rows[r - 1].Line.BoundsPt.Bottom) : 0.0);

                        if (pageHasContent && (cursorY + gapBefore + rowHeight) > pageBottomY + Epsilon)
                        {
                            StartNewPage();
                            gapBefore = 0.0;
                        }

                        var targetY = cursorY + gapBefore;
                        var alignDx = ComputeHorizontalAlignmentOffset(prepared.Alignment, contentWidthPt, row.Line.BoundsPt.Width);
                        var dx = currentContentBounds.Left + alignDx;
                        var dy = targetY - row.Line.BoundsPt.Top;

                        var (translatedLine, translatedFragments) = TranslateRowToPage(
                            row,
                            paragraph.Id,
                            currentPage.Lines.Count,
                            dx,
                            dy);

                        currentPage.Lines.Add(translatedLine);
                        currentPage.Fragments.AddRange(translatedFragments);

                        if (r == 0)
                        {
                            currentPage.Anchors.Add(new PageAnchor(
                                paragraph.HeadingLevel.HasValue ? PageAnchorKind.Heading : PageAnchorKind.Block,
                                currentPageIndex,
                                paragraph.Id,
                                translatedLine.BoundsPt,
                                HeadingLevel: paragraph.HeadingLevel));
                        }

                        foreach (var frag in translatedFragments)
                        {
                            allHitTargets.Add(new HitTestTarget(
                                currentPageIndex,
                                frag.BoundsPt,
                                CaretPosition.AfterInline(frag.BlockId, frag.InlineId)));

                            if (frag.Kind == LineFragmentKind.NeumeCluster)
                            {
                                currentPage.Anchors.Add(new PageAnchor(
                                    PageAnchorKind.MusicCluster,
                                    currentPageIndex,
                                    frag.BlockId,
                                    frag.BoundsPt,
                                    frag.InlineId,
                                    frag.MusicSectionId));
                            }
                            else if (frag.Kind == LineFragmentKind.Martyria)
                            {
                                currentPage.Anchors.Add(new PageAnchor(
                                    PageAnchorKind.Martyria,
                                    currentPageIndex,
                                    frag.BlockId,
                                    frag.BoundsPt,
                                    frag.InlineId,
                                    frag.MusicSectionId));
                            }
                            else if (frag.Kind == LineFragmentKind.InlineImage && frag.AssetId.HasValue)
                            {
                                currentPage.Images.Add(new DisplayImageCommand(
                                    DisplayImageKind.InlineImage,
                                    frag.BlockId,
                                    frag.AssetId.Value,
                                    frag.BoundsPt,
                                    frag.InlineId));
                            }
                        }

                        if (rowHeight > contentHeightPt + Epsilon)
                        {
                            allDiagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.LayoutPageOverflow,
                                $"Block '{paragraph.Id.Value}' (FlowParagraph) row {r} height {rowHeight:F2}pt exceeds page content height {contentHeightPt:F2}pt and was placed at authored size.",
                                paragraph.Id.Value));
                        }

                        cursorY = targetY + rowHeight;
                        pageHasContent = true;
                        pendingSpaceAfterPt = 0.0;
                    }

                    pendingSpaceAfterPt = prepared.SpaceAfterPt;
                    break;
                }

                case DecorationBlock decoration:
                {
                    var widthPt = prepared.DecorationWidthPt;
                    var heightPt = prepared.DecorationHeightPt;
                    var gapBefore = pageHasContent ? Math.Max(0.0, pendingSpaceAfterPt) : 0.0;

                    if (pageHasContent && (cursorY + gapBefore + heightPt) > pageBottomY + Epsilon)
                    {
                        StartNewPage();
                        gapBefore = 0.0;
                    }

                    var targetY = cursorY + gapBefore;
                    var alignDx = ComputeHorizontalAlignmentOffset(decoration.Alignment, contentWidthPt, widthPt);
                    var rect = new RectPt(currentContentBounds.Left + alignDx, targetY, widthPt, heightPt);

                    currentPage.Images.Add(new DisplayImageCommand(
                        DisplayImageKind.DecorationBlock,
                        decoration.Id,
                        decoration.AssetId,
                        rect,
                        AltText: decoration.AltText));

                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.Decoration,
                        currentPageIndex,
                        decoration.Id,
                        rect));

                    allHitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        rect,
                        CaretPosition.AtBlockEnd(decoration.Id)));

                    if (heightPt > contentHeightPt + Epsilon)
                    {
                        allDiagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.LayoutPageOverflow,
                            $"Block '{decoration.Id.Value}' (DecorationBlock) height {heightPt:F2}pt exceeds page content height {contentHeightPt:F2}pt and was placed at authored size.",
                            decoration.Id.Value));
                    }

                    cursorY = targetY + heightPt;
                    pageHasContent = true;
                    pendingSpaceAfterPt = DefaultDecorationSpaceAfterPt;
                    break;
                }

                case PageBreakBlock pageBreak:
                {
                    var anchorRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.PageBreak,
                        currentPageIndex,
                        pageBreak.Id,
                        anchorRect));
                    allHitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        anchorRect,
                        CaretPosition.AtBlockEnd(pageBreak.Id)));
                    StartNewPage();
                    break;
                }

                case ChapterBreakBlock chapterBreak:
                {
                    if (chapterBreak.PagePolicy == ChapterPagePolicy.NextPage && pageHasContent)
                    {
                        StartNewPage();
                    }
                    else if (chapterBreak.PagePolicy == ChapterPagePolicy.NextOddPage)
                    {
                        if (pageHasContent)
                        {
                            StartNewPage();
                        }

                        if (currentPageIndex % 2 == 1)
                        {
                            StartNewPage();
                        }
                    }

                    var anchorRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.ChapterBreak,
                        currentPageIndex,
                        chapterBreak.Id,
                        anchorRect));
                    allHitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        anchorRect,
                        CaretPosition.AtBlockEnd(chapterBreak.Id)));
                    break;
                }

                case TocBlock toc:
                {
                    var anchorRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.TableOfContents,
                        currentPageIndex,
                        toc.Id,
                        anchorRect));
                    allHitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        anchorRect,
                        CaretPosition.AtBlockEnd(toc.Id)));
                    break;
                }
            }
        }

        pages.Add(currentPage.Build());

        return Result.Ok(new LayoutSnapshot(
            snapshot.Revision,
            fontProfileVersions,
            pages.ToImmutable(),
            new HitTestIndex(allHitTargets.ToImmutable()),
            allDiagnostics.ToImmutable()));
    }

    private static Diagnostic? ValidatePageSettings(PageSettings pageSettings)
    {
        if (!double.IsFinite(pageSettings.WidthPt) || pageSettings.WidthPt <= 0.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page width '{pageSettings.WidthPt}' must be a finite positive value.");
        }

        if (!double.IsFinite(pageSettings.HeightPt) || pageSettings.HeightPt <= 0.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page height '{pageSettings.HeightPt}' must be a finite positive value.");
        }

        if (!double.IsFinite(pageSettings.TopMarginPt) || pageSettings.TopMarginPt < 0.0 ||
            !double.IsFinite(pageSettings.BottomMarginPt) || pageSettings.BottomMarginPt < 0.0 ||
            !double.IsFinite(pageSettings.InnerMarginPt) || pageSettings.InnerMarginPt < 0.0 ||
            !double.IsFinite(pageSettings.OuterMarginPt) || pageSettings.OuterMarginPt < 0.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                "Page margins must be finite non-negative values.");
        }

        var contentWidthPt = pageSettings.WidthPt - pageSettings.InnerMarginPt - pageSettings.OuterMarginPt;
        var contentHeightPt = pageSettings.HeightPt - pageSettings.TopMarginPt - pageSettings.BottomMarginPt;

        if (!double.IsFinite(contentWidthPt) || contentWidthPt <= 0.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page content width '{contentWidthPt:F2}pt' must be positive after subtracting horizontal margins.");
        }

        if (!double.IsFinite(contentHeightPt) || contentHeightPt <= 0.0)
        {
            return Diagnostic.Error(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page content height '{contentHeightPt:F2}pt' must be positive after subtracting vertical margins.");
        }

        return null;
    }

    private ImmutableDictionary<FontProfileId, string> CollectFontProfileVersions(BookDocument document)
    {
        var profileIds = new HashSet<FontProfileId>();
        foreach (var musicStyle in document.Styles.MusicStyles)
        {
            profileIds.Add(musicStyle.FontProfileId);
        }

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case NeumeCluster cluster:
                        profileIds.Add(cluster.MusicFontProfileId);
                        break;
                    case MartyriaNode martyria:
                        profileIds.Add(martyria.MusicFontProfileId);
                        break;
                }
            }
        }

        var builder = ImmutableDictionary.CreateBuilder<FontProfileId, string>();
        foreach (var profileId in profileIds)
        {
            var resolved = _fontResolver.ResolveNotationProfile(profileId);
            if (resolved.Profile is { } profile)
            {
                builder[profileId] = profile.ProfileVersion;
            }
        }

        return builder.ToImmutable();
    }

    private static RectPt ComputePageContentBounds(PageSettings settings, int pageIndex)
    {
        var isVerso = settings.MirrorMargins && (pageIndex % 2 == 1);
        var leftMargin = isVerso ? settings.OuterMarginPt : settings.InnerMarginPt;
        var contentWidth = settings.WidthPt - settings.InnerMarginPt - settings.OuterMarginPt;
        var contentHeight = settings.HeightPt - settings.TopMarginPt - settings.BottomMarginPt;
        return new RectPt(leftMargin, settings.TopMarginPt, contentWidth, contentHeight);
    }

    private static double ComputeHorizontalAlignmentOffset(
        ParagraphAlignment alignment,
        double contentWidthPt,
        double itemWidthPt)
    {
        return alignment switch
        {
            ParagraphAlignment.Center => Math.Max(0.0, (contentWidthPt - itemWidthPt) * 0.5),
            ParagraphAlignment.Right => Math.Max(0.0, contentWidthPt - itemWidthPt),
            _ => 0.0,
        };
    }

    private static double ComputeParagraphTotalHeight(ImmutableArray<WrappedRowLayout> rows)
    {
        if (rows.IsEmpty)
        {
            return 0.0;
        }

        return Math.Max(0.0, rows[^1].Line.BoundsPt.Bottom - rows[0].Line.BoundsPt.Top);
    }

    private static double ComputeParagraphFirstAtomicHeight(ImmutableArray<WrappedRowLayout> rows)
    {
        if (rows.IsEmpty)
        {
            return 0.0;
        }

        return Math.Max(0.0, rows[0].Line.BoundsPt.Height);
    }

    private static (LineLayout Line, ImmutableArray<LineFragment> Fragments) TranslateRowToPage(
        WrappedRowLayout row,
        BlockId blockId,
        int pageLineIndex,
        double dx,
        double dy)
    {
        var shiftedRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>(row.Line.GlyphRuns.Length);
        foreach (var run in row.Line.GlyphRuns)
        {
            var shiftedGlyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(run.Glyphs.Length);
            foreach (var glyph in run.Glyphs)
            {
                shiftedGlyphs.Add(glyph with
                {
                    PositionPt = new PointPt(glyph.PositionPt.X + dx, glyph.PositionPt.Y + dy),
                });
            }

            shiftedRuns.Add(run with
            {
                OriginPt = new PointPt(run.OriginPt.X + dx, run.OriginPt.Y + dy),
                Glyphs = shiftedGlyphs.MoveToImmutable(),
                BoundsPt = TranslateRect(run.BoundsPt, dx, dy),
            });
        }

        var shiftedFragments = ImmutableArray.CreateBuilder<LineFragment>(row.Fragments.Length);
        foreach (var frag in row.Fragments)
        {
            var shiftedComponents = frag.Components.IsEmpty
                ? frag.Components
                : frag.Components
                    .Select(c => c with { BoundsPt = TranslateRect(c.BoundsPt, dx, dy) })
                    .ToImmutableArray();

            shiftedFragments.Add(frag with
            {
                OriginPt = new PointPt(frag.OriginPt.X + dx, frag.OriginPt.Y + dy),
                BoundsPt = TranslateRect(frag.BoundsPt, dx, dy),
                CoreBoundsPt = TranslateRect(frag.CoreBoundsPt, dx, dy),
                Components = shiftedComponents,
                IsonBoundsPt = frag.IsonBoundsPt is { } ib ? TranslateRect(ib, dx, dy) : null,
                LyricsBoundsPt = frag.LyricsBoundsPt is { } lb ? TranslateRect(lb, dx, dy) : null,
            });
        }

        var line = new LineLayout(
            pageLineIndex,
            TranslateRect(row.Line.BoundsPt, dx, dy),
            row.Line.BaselineYPt + dy,
            shiftedRuns.MoveToImmutable(),
            blockId);

        return (line, shiftedFragments.MoveToImmutable());
    }

    private static RectPt TranslateRect(RectPt rect, double dx, double dy)
        => new(rect.X + dx, rect.Y + dy, rect.Width, rect.Height);

    private sealed class PageBuilder(int pageIndex, SizePt sizePt, RectPt contentBoundsPt)
    {
        public ImmutableArray<LineLayout>.Builder Lines { get; } = ImmutableArray.CreateBuilder<LineLayout>();

        public ImmutableArray<DisplayImageCommand>.Builder Images { get; } = ImmutableArray.CreateBuilder<DisplayImageCommand>();

        public ImmutableArray<LineFragment>.Builder Fragments { get; } = ImmutableArray.CreateBuilder<LineFragment>();

        public ImmutableArray<PageAnchor>.Builder Anchors { get; } = ImmutableArray.CreateBuilder<PageAnchor>();

        public PageLayout Build()
            => new(
                pageIndex,
                sizePt,
                Lines.ToImmutable(),
                contentBoundsPt,
                Images.ToImmutable(),
                Fragments.ToImmutable(),
                Anchors.ToImmutable());
    }

    private sealed record PreparedBlock(
        DocumentBlock Block,
        ParagraphAlignment Alignment,
        double SpaceBeforePt,
        double SpaceAfterPt,
        bool KeepWithNext,
        int? HeadingLevel,
        ImmutableArray<Diagnostic> Diagnostics,
        double TotalHeightPt,
        double FirstAtomicHeightPt,
        FlowParagraph? Paragraph = null,
        ParagraphLayoutResult? Wrapped = null,
        DecorationBlock? Decoration = null,
        double DecorationWidthPt = 0.0,
        double DecorationHeightPt = 0.0)
    {
        public bool IsFlowableContent => Paragraph is not null || Decoration is not null;
    }
}
