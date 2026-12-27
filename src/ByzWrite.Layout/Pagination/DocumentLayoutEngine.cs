using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.Lines;

namespace ByzWrite.Layout.Pagination;

/// <summary>
/// Deterministic document pagination engine converting a <see cref="DocumentSnapshot"/>
/// and <see cref="PageSettings"/> into page-local <see cref="PageLayout"/> display lists in points (<c>pt</c>).
/// Supports incremental reflow from a known base revision via <see cref="ChangeSet"/> with automatic
/// fallback to full layout when inputs, settings, or resolved font resources change.
/// </summary>
public sealed class DocumentLayoutEngine : ILayoutEngine
{
    public const int DefaultMaxTocIterations = 8;
    public const int MinReservedTocPageNumberDigits = 2;

    private const double Epsilon = 1e-6;
    private const double DefaultDecorationSpaceAfterPt = 6.0;
    private const string DefaultLyricsFallbackFontFamily = "Times New Roman";
    private const double DefaultLyricsFallbackFontSizePt = 10.0;
    private const double FurnitureMinEdgeInsetPt = 4.0;
    private const double FurnitureMinContentGapPt = 4.0;
    private const string FurnitureColorHex = "#475569";
    private const double TocIndentPerLevelPt = 14.0;
    private const double TocNumberColumnGapPt = 12.0;
    private const double TocTitleSpaceAfterPt = 8.0;
    private const double TocEntryRowSpacingPt = 4.0;
    private const double TocWrappedLineSpacingPt = 2.0;
    private const double TocBlockSpaceAfterPt = 12.0;

    private readonly IFontResolver _fontResolver;
    private readonly SingleLineLayoutEngine _lineEngine;
    private readonly int _maxTocIterations;
    private readonly System.Threading.Lock _cacheLock = new();
    private CachedLayoutState? _cachedState;
    private LayoutExecutionMetrics? _lastExecutionMetrics;

    public DocumentLayoutEngine(
        IFontResolver fontResolver,
        SingleLineLayoutEngine lineEngine)
        : this(fontResolver, lineEngine, DefaultMaxTocIterations)
    {
    }

    public DocumentLayoutEngine(
        IFontResolver fontResolver,
        SingleLineLayoutEngine lineEngine,
        int maxTocIterations)
    {
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(lineEngine);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTocIterations, 1);

        _fontResolver = fontResolver;
        _lineEngine = lineEngine;
        _maxTocIterations = maxTocIterations;
    }

    public LayoutExecutionMetrics? LastExecutionMetrics
    {
        get
        {
            lock (_cacheLock)
            {
                return _lastExecutionMetrics;
            }
        }
    }

    public void ClearCache()
    {
        lock (_cacheLock)
        {
            _cachedState = null;
            _lastExecutionMetrics = null;
        }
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
        return Task.Run(
            () => Layout(snapshot, pageSettings, changeSet, cancellationToken),
            cancellationToken);
    }

    public Result<LayoutSnapshot, Diagnostic> Layout(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        CancellationToken cancellationToken = default)
        => Layout(snapshot, pageSettings, changeSet: null, cancellationToken);

    public Result<LayoutSnapshot, Diagnostic> Layout(
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet,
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

        CachedLayoutState? cachedSnapshot;
        lock (_cacheLock)
        {
            cachedSnapshot = _cachedState;
        }

        var plan = TryPlanIncremental(cachedSnapshot, snapshot, pageSettings, changeSet, out var fallbackReason);

        var document = snapshot.Document;
        var styles = document.Styles;

        var defaultTextStyle = styles.ResolveTextStyle(styles.DefaultTextStyleId) ?? styles.TextStyles[0];
        var furnitureFontFamily = defaultTextStyle.FontFamily;
        var furnitureFontSizePt = Math.Clamp(defaultTextStyle.FontSizePt * 0.85, 8.0, 10.0);
        var furnitureBandHeightPt = Math.Ceiling(furnitureFontSizePt * 1.15);
        var requiredReservePt = furnitureBandHeightPt + FurnitureMinEdgeInsetPt + FurnitureMinContentGapPt;

        var hasHeader = !string.IsNullOrWhiteSpace(pageSettings.HeaderTemplate);
        var hasFooter = !string.IsNullOrWhiteSpace(pageSettings.FooterTemplate) || pageSettings.ShowPageNumbers;
        var effectiveTopMarginPt = hasHeader ? Math.Max(pageSettings.TopMarginPt, requiredReservePt) : pageSettings.TopMarginPt;
        var effectiveBottomMarginPt = hasFooter ? Math.Max(pageSettings.BottomMarginPt, requiredReservePt) : pageSettings.BottomMarginPt;

        var contentWidthPt = pageSettings.WidthPt - pageSettings.InnerMarginPt - pageSettings.OuterMarginPt;
        var contentHeightPt = pageSettings.HeightPt - effectiveTopMarginPt - effectiveBottomMarginPt;
        if (!double.IsFinite(contentHeightPt) || contentHeightPt <= 0.0)
        {
            return Result.Fail<LayoutSnapshot>(
                DiagnosticCodes.DocInvalidPageSettings,
                $"Page content height '{contentHeightPt:F2}pt' must be positive after reserving space for running header/footer.");
        }

        var pageSizePt = new SizePt(pageSettings.WidthPt, pageSettings.HeightPt);
        var pageBottomY = effectiveTopMarginPt + contentHeightPt;

        PreparedBlock[] preparedBlocks;
        var reusedPreparedBlockCount = 0;
        var recomputedPreparedBlockCount = 0;

        if (plan is not null && cachedSnapshot is not null)
        {
            preparedBlocks = new PreparedBlock[document.Blocks.Length];
            var oldBlocks = cachedSnapshot.Blocks;
            var oldPrepared = cachedSnapshot.PreparedBlocks;

            var dirtyStart = plan.PrefixLen;
            var dirtyNewEnd = document.Blocks.Length - plan.SuffixLen;

            for (var i = 0; i < plan.PrefixLen; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                preparedBlocks[i] = oldPrepared[i];
                reusedPreparedBlockCount++;
            }

            for (var i = dirtyStart; i < dirtyNewEnd; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var preparedResult = PrepareBlock(document.Blocks[i], styles, contentWidthPt, cancellationToken);
                if (preparedResult.IsFailure)
                {
                    return Result.Fail<LayoutSnapshot>(preparedResult.Error);
                }

                preparedBlocks[i] = preparedResult.Value;
                recomputedPreparedBlockCount++;
            }

            for (var s = 0; s < plan.SuffixLen; s++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var newIdx = dirtyNewEnd + s;
                var oldIdx = oldBlocks.Length - plan.SuffixLen + s;
                preparedBlocks[newIdx] = oldPrepared[oldIdx];
                reusedPreparedBlockCount++;
            }
        }
        else
        {
            preparedBlocks = new PreparedBlock[document.Blocks.Length];
            for (var i = 0; i < document.Blocks.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var preparedResult = PrepareBlock(document.Blocks[i], styles, contentWidthPt, cancellationToken);
                if (preparedResult.IsFailure)
                {
                    return Result.Fail<LayoutSnapshot>(preparedResult.Error);
                }

                preparedBlocks[i] = preparedResult.Value;
                recomputedPreparedBlockCount++;
            }
        }

        var hasTocBlocks = ContainsTocBlock(document.Blocks);
        var tocTitleFontSizePt = Math.Max(defaultTextStyle.FontSizePt + 3.0, 14.0);
        var tocEntryFontSizePt = defaultTextStyle.FontSizePt;

        var referencedMusicProfiles = CollectReferencedMusicProfiles(document, preparedBlocks);
        var resourceFingerprint = CaptureResourceFingerprint(
            styles,
            referencedMusicProfiles,
            furnitureFontFamily,
            furnitureFontSizePt,
            defaultTextStyle.Language,
            hasTocBlocks,
            defaultTextStyle.FontFamily,
            tocTitleFontSizePt,
            tocEntryFontSizePt,
            cancellationToken);

        var carriedFurnitureCache = ImmutableDictionary<FurnitureCacheKey, ImmutableArray<PageFurnitureElement>>.Empty;
        if (plan is not null && cachedSnapshot is not null &&
            !Equals(resourceFingerprint, cachedSnapshot.ResourceFingerprint))
        {
            // Font or resource resolution changed since cached state: re-prepare all blocks from scratch.
            plan = null;
            fallbackReason = LayoutFullFallbackReason.FontOrResourceChanged;
            reusedPreparedBlockCount = 0;
            recomputedPreparedBlockCount = 0;

            for (var i = 0; i < document.Blocks.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var preparedResult = PrepareBlock(document.Blocks[i], styles, contentWidthPt, cancellationToken);
                if (preparedResult.IsFailure)
                {
                    return Result.Fail<LayoutSnapshot>(preparedResult.Error);
                }

                preparedBlocks[i] = preparedResult.Value;
                recomputedPreparedBlockCount++;
            }

            referencedMusicProfiles = CollectReferencedMusicProfiles(document, preparedBlocks);
            resourceFingerprint = CaptureResourceFingerprint(
                styles,
                referencedMusicProfiles,
                furnitureFontFamily,
                furnitureFontSizePt,
                defaultTextStyle.Language,
                hasTocBlocks,
                defaultTextStyle.FontFamily,
                tocTitleFontSizePt,
                tocEntryFontSizePt,
                cancellationToken);
        }
        else if (cachedSnapshot is not null &&
                 Equals(resourceFingerprint, cachedSnapshot.ResourceFingerprint))
        {
            carriedFurnitureCache = cachedSnapshot.FurnitureCache;
        }

        var fontProfileVersions = CollectFontProfileVersions(resourceFingerprint);

        var isIncremental = plan is not null && cachedSnapshot is not null;
        var cachedPageRecords = ImmutableArray.CreateBuilder<CachedPageRecord>();
        var allHitTargets = ImmutableArray.CreateBuilder<HitTestTarget>();
        var allDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var finalTocEntries = ImmutableArray<TocEntryLayout>.Empty;
        var tocIterations = 0;
        var tocConverged = true;

        var reusedPrefixPageCount = 0;
        var reusedSuffixPageCount = 0;
        var repaginatedPageCount = 0;

        if (hasTocBlocks)
        {
            var tocBlocks = document.Blocks.OfType<TocBlock>().ToArray();
            var tocSourcesById = new Dictionary<BlockId, ImmutableArray<TocSourceEntry>>(tocBlocks.Length);
            var reservedDigitsByToc = new Dictionary<BlockId, int>(tocBlocks.Length);
            var inputPageByTargetBlock = new Dictionary<BlockId, int>();

            foreach (var tocBlock in tocBlocks)
            {
                var sourceEntries = BookStructureQuery.BuildTocSourceEntries(document, tocBlock.MaxHeadingLevel);
                tocSourcesById[tocBlock.Id] = sourceEntries;
                reservedDigitsByToc[tocBlock.Id] = tocBlock.IncludePageNumbers ? MinReservedTocPageNumberDigits : 0;
                foreach (var src in sourceEntries)
                {
                    inputPageByTargetBlock[src.TargetBlockId] = 1;
                }
            }

            var maxDigitWidthResult = MeasureMaxTocDigitWidthPt(
                defaultTextStyle.FontFamily,
                tocEntryFontSizePt,
                defaultTextStyle.Language);
            if (maxDigitWidthResult.IsFailure)
            {
                return Result.Fail<LayoutSnapshot>(maxDigitWidthResult.Error);
            }

            var maxDigitWidthPt = maxDigitWidthResult.Value;
            var preparedTocs = new Dictionary<BlockId, PreparedToc>(tocBlocks.Length);

            for (var iteration = 1; iteration <= _maxTocIterations; iteration++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                tocIterations = iteration;
                preparedTocs.Clear();

                foreach (var tocBlock in tocBlocks)
                {
                    var prepTocRes = PrepareToc(
                        tocBlock,
                        tocSourcesById[tocBlock.Id],
                        inputPageByTargetBlock,
                        reservedDigitsByToc[tocBlock.Id],
                        maxDigitWidthPt,
                        contentWidthPt,
                        defaultTextStyle.FontFamily,
                        tocTitleFontSizePt,
                        tocEntryFontSizePt,
                        defaultTextStyle.ColorHex,
                        defaultTextStyle.Language,
                        cancellationToken);
                    if (prepTocRes.IsFailure)
                    {
                        return Result.Fail<LayoutSnapshot>(prepTocRes.Error);
                    }

                    preparedTocs[tocBlock.Id] = prepTocRes.Value;
                }

                cachedPageRecords.Clear();
                allHitTargets.Clear();
                allDiagnostics.Clear();
                repaginatedPageCount = 0;

                var iterTocEntries = ImmutableArray.CreateBuilder<TocEntryLayout>();
                var actualPageByHeading = new Dictionary<BlockId, int>();

                PaginateBlocksPass(
                    preparedBlocks,
                    preparedTocs,
                    isIncremental: false,
                    plan: null,
                    cachedSnapshot: null,
                    pageSettings,
                    pageSizePt,
                    effectiveTopMarginPt,
                    effectiveBottomMarginPt,
                    contentWidthPt,
                    contentHeightPt,
                    pageBottomY,
                    cachedPageRecords,
                    allHitTargets,
                    allDiagnostics,
                    iterTocEntries,
                    actualPageByHeading,
                    ref reusedPrefixPageCount,
                    ref reusedSuffixPageCount,
                    ref repaginatedPageCount,
                    cancellationToken);

                var allConverged = true;
                var nonConvergedTocIds = new List<BlockId>();

                foreach (var tocBlock in tocBlocks)
                {
                    var sourceEntries = tocSourcesById[tocBlock.Id];
                    if (!tocBlock.IncludePageNumbers)
                    {
                        for (var eIdx = 0; eIdx < iterTocEntries.Count; eIdx++)
                        {
                            var item = iterTocEntries[eIdx];
                            if (item.TocBlockId == tocBlock.Id &&
                                actualPageByHeading.TryGetValue(item.TargetBlockId, out var actualPg))
                            {
                                iterTocEntries[eIdx] = item with
                                {
                                    TargetPageIndex = actualPg - 1,
                                    TargetPageNumber = actualPg,
                                };
                            }
                        }

                        continue;
                    }

                    var tocConvergedThis = true;
                    var currentReserved = reservedDigitsByToc[tocBlock.Id];
                    var actualMaxDigits = MinReservedTocPageNumberDigits;

                    foreach (var src in sourceEntries)
                    {
                        var renderedPage = inputPageByTargetBlock.GetValueOrDefault(src.TargetBlockId, 1);
                        var actualPage = actualPageByHeading.GetValueOrDefault(src.TargetBlockId, 1);
                        var digits = CountDecimalDigits(actualPage);
                        if (digits > actualMaxDigits)
                        {
                            actualMaxDigits = digits;
                        }

                        if (renderedPage != actualPage)
                        {
                            tocConvergedThis = false;
                        }
                    }

                    var nextReserved = Math.Max(currentReserved, actualMaxDigits);
                    if (nextReserved != currentReserved)
                    {
                        tocConvergedThis = false;
                    }

                    if (!tocConvergedThis)
                    {
                        allConverged = false;
                        nonConvergedTocIds.Add(tocBlock.Id);
                        reservedDigitsByToc[tocBlock.Id] = nextReserved;
                    }
                }

                finalTocEntries = iterTocEntries.ToImmutable();

                if (allConverged)
                {
                    tocConverged = true;
                    break;
                }

                if (iteration < _maxTocIterations)
                {
                    foreach (var kvp in actualPageByHeading)
                    {
                        inputPageByTargetBlock[kvp.Key] = kvp.Value;
                    }
                }
                else
                {
                    tocConverged = false;
                    foreach (var tocId in nonConvergedTocIds)
                    {
                        allDiagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.LayoutTocNonConvergence,
                            $"Table of contents '{tocId.Value}' did not stabilize within {_maxTocIterations} layout iteration(s).",
                            tocId.Value));
                    }
                }
            }
        }
        else if (isIncremental &&
                 plan!.PrefixLen == document.Blocks.Length &&
                 cachedSnapshot!.Blocks.Length == document.Blocks.Length)
        {
            // No-op revision where all blocks match and no settings/resources changed.
            foreach (var rec in cachedSnapshot.Pages)
            {
                cancellationToken.ThrowIfCancellationRequested();
                cachedPageRecords.Add(rec);
                if (!rec.HitTargets.IsEmpty)
                {
                    allHitTargets.AddRange(rec.HitTargets);
                }

                if (!rec.Diagnostics.IsEmpty)
                {
                    allDiagnostics.AddRange(rec.Diagnostics);
                }
            }

            reusedPrefixPageCount = cachedSnapshot.Pages.Length;
        }
        else
        {
            PaginateBlocksPass(
                preparedBlocks,
                preparedTocs: null,
                isIncremental,
                plan,
                cachedSnapshot,
                pageSettings,
                pageSizePt,
                effectiveTopMarginPt,
                effectiveBottomMarginPt,
                contentWidthPt,
                contentHeightPt,
                pageBottomY,
                cachedPageRecords,
                allHitTargets,
                allDiagnostics,
                tocEntriesOut: null,
                actualPageByHeadingOut: null,
                ref reusedPrefixPageCount,
                ref reusedSuffixPageCount,
                ref repaginatedPageCount,
                cancellationToken);
        }

        var finalPageRecords = cachedPageRecords.ToImmutable();
        var nextFurnitureCache = ImmutableDictionary.CreateBuilder<FurnitureCacheKey, ImmutableArray<PageFurnitureElement>>();
        var pages = ImmutableArray.CreateBuilder<PageLayout>(finalPageRecords.Length);
        var cleanPageByStartBlock = ImmutableDictionary.CreateBuilder<int, int>();

        var chapterTitlesByBlock = BuildChapterTitleMap(document.Blocks);
        var currentChapterTitle = string.Empty;
        var lastScannedBlock = -1;
        var totalPages = finalPageRecords.Length;
        var headerUsesPageToken = pageSettings.HeaderTemplate?.Contains("{page}", StringComparison.OrdinalIgnoreCase) == true;
        var footerUsesPageToken = pageSettings.FooterTemplate?.Contains("{page}", StringComparison.OrdinalIgnoreCase) == true;
        var emitStandalonePageNumber = pageSettings.ShowPageNumbers && !headerUsesPageToken && !footerUsesPageToken;

        foreach (var rec in finalPageRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            for (var b = lastScannedBlock + 1; b <= rec.MaxReferencedBlockIndex && b < document.Blocks.Length; b++)
            {
                if (chapterTitlesByBlock.TryGetValue(b, out var chTitle))
                {
                    currentChapterTitle = chTitle;
                }

                lastScannedBlock = b;
            }

            var page = rec.Page;
            var pageNumberOneBased = page.PageIndex + 1;
            var isVerso = pageSettings.MirrorMargins && (page.PageIndex % 2 == 1);

            var headerText = hasHeader
                ? ResolveFurnitureTemplate(pageSettings.HeaderTemplate!, document.Metadata, pageNumberOneBased, totalPages, currentChapterTitle)
                : string.Empty;
            var footerText = !string.IsNullOrWhiteSpace(pageSettings.FooterTemplate)
                ? ResolveFurnitureTemplate(pageSettings.FooterTemplate!, document.Metadata, pageNumberOneBased, totalPages, currentChapterTitle)
                : string.Empty;
            var pageNumberText = emitStandalonePageNumber
                ? pageNumberOneBased.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty;

            ImmutableArray<PageFurnitureElement> furniture;
            if (headerText.Length == 0 && footerText.Length == 0 && pageNumberText.Length == 0)
            {
                furniture = ImmutableArray<PageFurnitureElement>.Empty;
            }
            else
            {
                var fKey = new FurnitureCacheKey(
                    headerText,
                    footerText,
                    pageNumberText,
                    page.ContentBoundsPt,
                    page.SizePt.Height,
                    isVerso,
                    pageSettings.MirrorMargins,
                    furnitureFontFamily,
                    furnitureFontSizePt,
                    FurnitureColorHex);

                if (carriedFurnitureCache.TryGetValue(fKey, out var cachedFurniture))
                {
                    furniture = cachedFurniture;
                }
                else
                {
                    var builtFurnitureResult = BuildPageFurniture(
                        headerText,
                        footerText,
                        pageNumberText,
                        page.ContentBoundsPt,
                        page.SizePt.Height,
                        isVerso,
                        pageSettings.MirrorMargins,
                        furnitureFontFamily,
                        furnitureFontSizePt,
                        defaultTextStyle.Language);
                    if (builtFurnitureResult.IsFailure)
                    {
                        return Result.Fail<LayoutSnapshot>(builtFurnitureResult.Error);
                    }

                    furniture = builtFurnitureResult.Value;
                }

                nextFurnitureCache[fKey] = furniture;
            }

            pages.Add(page.Furniture.Equals(furniture) ? page : page with { Furniture = furniture });
            if (rec.StartsAtCleanBlockBoundary)
            {
                cleanPageByStartBlock[rec.StartBlockIndex] = page.PageIndex;
            }
        }

        var layoutSnapshot = new LayoutSnapshot(
            snapshot.Revision,
            fontProfileVersions,
            pages.MoveToImmutable(),
            new HitTestIndex(allHitTargets.ToImmutable()),
            allDiagnostics.ToImmutable(),
            finalTocEntries,
            tocIterations,
            tocConverged);

        var metrics = new LayoutExecutionMetrics(
            isIncremental ? LayoutExecutionMode.Incremental : LayoutExecutionMode.Full,
            isIncremental ? LayoutFullFallbackReason.None : fallbackReason,
            document.Blocks.Length,
            reusedPreparedBlockCount,
            recomputedPreparedBlockCount,
            finalPageRecords.Length,
            reusedPrefixPageCount,
            reusedSuffixPageCount,
            repaginatedPageCount);

        var newCache = new CachedLayoutState(
            document.DocumentId,
            snapshot.Revision,
            pageSettings,
            styles,
            document.Assets,
            resourceFingerprint,
            referencedMusicProfiles,
            document.Blocks,
            [.. preparedBlocks],
            finalPageRecords,
            cleanPageByStartBlock.ToImmutable(),
            nextFurnitureCache.ToImmutable());

        lock (_cacheLock)
        {
            _lastExecutionMetrics = metrics;
            if (_cachedState is null ||
                newCache.DocumentId != _cachedState.DocumentId ||
                !Equals(newCache.PageSettings, _cachedState.PageSettings) ||
                !Equals(newCache.ResourceFingerprint, _cachedState.ResourceFingerprint) ||
                newCache.Revision >= _cachedState.Revision)
            {
                _cachedState = newCache;
            }
        }

        return Result.Ok(layoutSnapshot);
    }

    private static void FlushDiagnostics(PageBuilder page, List<Diagnostic> pending, int blockIndex)
    {
        if (pending.Count == 0)
        {
            return;
        }

        page.NoteReferencedBlock(blockIndex);
        foreach (var diag in pending)
        {
            page.Diagnostics.Add(diag);
        }

        pending.Clear();
    }

    private static bool ContainsTocBlock(ImmutableArray<DocumentBlock> blocks)
    {
        for (var i = 0; i < blocks.Length; i++)
        {
            if (blocks[i] is TocBlock)
            {
                return true;
            }
        }

        return false;
    }

    private static int CountDecimalDigits(int value)
    {
        var n = Math.Abs(value);
        if (n < 10)
        {
            return 1;
        }

        var digits = 0;
        while (n > 0)
        {
            digits++;
            n /= 10;
        }

        return digits;
    }

    private Result<double, Diagnostic> MeasureMaxTocDigitWidthPt(
        string fontFamily,
        double fontSizePt,
        string? language)
    {
        var maxWidth = 0.0;
        foreach (var isBold in new[] { false, true })
        {
            for (var d = 0; d <= 9; d++)
            {
                var shapedRes = _lineEngine.ShapeStyledText(
                    d.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    fontFamily,
                    fontSizePt,
                    isBold,
                    isItalic: false,
                    language);
                if (shapedRes.IsFailure)
                {
                    return Result.Fail<double>(shapedRes.Error);
                }

                var shaped = shapedRes.Value.Shaped;
                var w = Math.Max(shaped.TotalAdvancePt, shaped.BoundingBoxPt.Width);
                if (w > maxWidth)
                {
                    maxWidth = w;
                }
            }
        }

        return Result.Ok(Math.Max(1.0, maxWidth));
    }

    private Result<PreparedToc, Diagnostic> PrepareToc(
        TocBlock tocBlock,
        ImmutableArray<TocSourceEntry> sourceEntries,
        Dictionary<BlockId, int> inputPageByTargetBlock,
        int reservedDigits,
        double maxDigitWidthPt,
        double contentWidthPt,
        string fontFamily,
        double titleFontSizePt,
        double entryFontSizePt,
        string textColorHex,
        string? language,
        CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        var titleShapedRes = _lineEngine.ShapeStyledText(
            tocBlock.Title,
            fontFamily,
            titleFontSizePt,
            isBold: true,
            isItalic: false,
            language);
        if (titleShapedRes.IsFailure)
        {
            return Result.Fail<PreparedToc>(titleShapedRes.Error);
        }

        var titleLine = BuildLineFromShapedRun(
            tocBlock.Id,
            new InlineId("__toc_title_hdr"),
            titleShapedRes.Value.Shaped,
            titleShapedRes.Value.Font,
            textColorHex,
            originX: 0.0);

        var reservedNumberColumnWidthPt = tocBlock.IncludePageNumbers && reservedDigits > 0
            ? (maxDigitWidthPt * reservedDigits) + TocNumberColumnGapPt
            : 0.0;

        var entries = ImmutableArray.CreateBuilder<PreparedTocEntry>(sourceEntries.Length);

        for (var eIdx = 0; eIdx < sourceEntries.Length; eIdx++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var src = sourceEntries[eIdx];
            var isLevel1 = src.HeadingLevel == 1;
            var indentPt = Math.Min((src.HeadingLevel - 1) * TocIndentPerLevelPt, Math.Max(0.0, contentWidthPt * 0.4));
            var titleMaxWidthPt = Math.Max(1.0, contentWidthPt - indentPt - reservedNumberColumnWidthPt);
            var targetPageNum = Math.Max(1, inputPageByTargetBlock.GetValueOrDefault(src.TargetBlockId, 1));

            var wrappedTitleLinesResult = WrapTocEntryTitle(
                src.Title,
                titleMaxWidthPt,
                contentWidthPt,
                tocBlock.Id,
                src.TargetBlockId,
                fontFamily,
                entryFontSizePt,
                isLevel1,
                language,
                diagnostics,
                cancellationToken);
            if (wrappedTitleLinesResult.IsFailure)
            {
                return Result.Fail<PreparedToc>(wrappedTitleLinesResult.Error);
            }

            var wrappedTitleLines = wrappedTitleLinesResult.Value;
            var preparedLines = ImmutableArray.CreateBuilder<PreparedTocLine>(wrappedTitleLines.Length);
            var entryTotalHeightPt = 0.0;

            for (var lineIdx = 0; lineIdx < wrappedTitleLines.Length; lineIdx++)
            {
                var (shapedTitle, titleFont) = wrappedTitleLines[lineIdx];
                var titleRun = BuildDisplayGlyphRun(
                    tocBlock.Id,
                    new InlineId($"__toc_title_{src.TargetBlockId.Value}_{lineIdx}"),
                    shapedTitle,
                    titleFont,
                    textColorHex,
                    originX: indentPt,
                    baselineY: 0.0);

                var runs = ImmutableArray.CreateBuilder<DisplayGlyphRun>(2);
                runs.Add(titleRun);
                var lineBounds = titleRun.BoundsPt;
                RectPt? pageNumBounds = null;

                var isLastLine = lineIdx == wrappedTitleLines.Length - 1;
                if (isLastLine && tocBlock.IncludePageNumbers)
                {
                    var pageText = targetPageNum.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    var numShapedRes = _lineEngine.ShapeStyledText(
                        pageText,
                        fontFamily,
                        entryFontSizePt,
                        isBold: isLevel1,
                        isItalic: false,
                        language);
                    if (numShapedRes.IsFailure)
                    {
                        return Result.Fail<PreparedToc>(numShapedRes.Error);
                    }

                    var (shapedNum, numFont) = numShapedRes.Value;
                    var numWidth = Math.Max(shapedNum.TotalAdvancePt, shapedNum.BoundingBoxPt.Width);
                    var numOriginX = Math.Max(0.0, contentWidthPt - numWidth);
                    var numRun = BuildDisplayGlyphRun(
                        tocBlock.Id,
                        new InlineId($"__toc_page_{src.TargetBlockId.Value}"),
                        shapedNum,
                        numFont,
                        textColorHex,
                        originX: numOriginX,
                        baselineY: 0.0);
                    runs.Add(numRun);
                    pageNumBounds = numRun.BoundsPt;
                    lineBounds = UnionRect(lineBounds, numRun.BoundsPt);
                }

                var normalizedBaselineY = -lineBounds.Top;
                var normalizedRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>(runs.Count);
                foreach (var r in runs)
                {
                    normalizedRuns.Add(TranslateGlyphRun(r, 0.0, normalizedBaselineY));
                }

                var normalizedTitleBounds = TranslateRect(titleRun.BoundsPt, 0.0, normalizedBaselineY);
                var normalizedPageNumBounds = pageNumBounds is { } pnb
                    ? TranslateRect(pnb, 0.0, normalizedBaselineY)
                    : (RectPt?)null;
                var normalizedLineBounds = TranslateRect(lineBounds, 0.0, normalizedBaselineY);

                var lineLayout = new LineLayout(
                    -1,
                    normalizedLineBounds,
                    normalizedBaselineY,
                    normalizedRuns.MoveToImmutable(),
                    tocBlock.Id);

                preparedLines.Add(new PreparedTocLine(
                    lineLayout,
                    normalizedTitleBounds,
                    normalizedPageNumBounds));

                if (lineIdx > 0)
                {
                    entryTotalHeightPt += TocWrappedLineSpacingPt;
                }

                entryTotalHeightPt += normalizedLineBounds.Height;
            }

            entries.Add(new PreparedTocEntry(
                src.TargetBlockId,
                src.HeadingLevel,
                src.Title,
                targetPageNum,
                preparedLines.MoveToImmutable(),
                entryTotalHeightPt));
        }

        return Result.Ok(new PreparedToc(
            tocBlock,
            titleLine,
            entries.MoveToImmutable(),
            reservedNumberColumnWidthPt,
            diagnostics.ToImmutable()));
    }

    private Result<ImmutableArray<(ShapedTextResult Shaped, ResolvedFontRef Font)>, Diagnostic> WrapTocEntryTitle(
        string title,
        double titleMaxWidthPt,
        double contentWidthPt,
        BlockId tocBlockId,
        BlockId targetBlockId,
        string fontFamily,
        double fontSizePt,
        bool isBold,
        string? language,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        CancellationToken cancellationToken)
    {
        var segments = TextBreakScanner.Segment(title);
        if (segments.IsEmpty)
        {
            var emptyRes = _lineEngine.ShapeStyledText(title, fontFamily, fontSizePt, isBold, isItalic: false, language);
            if (emptyRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<(ShapedTextResult, ResolvedFontRef)>>(emptyRes.Error);
            }

            return Result.Ok(ImmutableArray.Create(emptyRes.Value));
        }

        var lines = ImmutableArray.CreateBuilder<(ShapedTextResult Shaped, ResolvedFontRef Font)>();
        var idx = 0;

        while (idx < segments.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Skip leading whitespace-only segments on a wrapped line.
            while (idx < segments.Length && segments[idx].IsWhitespaceOnly)
            {
                idx++;
            }

            if (idx >= segments.Length)
            {
                break;
            }

            var lineStartUtf16 = segments[idx].Utf16Start;
            var bestEndSegmentIdx = idx;
            (ShapedTextResult Shaped, ResolvedFontRef Font)? bestShaped = null;

            for (var s = idx; s < segments.Length; s++)
            {
                var seg = segments[s];
                if (seg.IsWhitespaceOnly)
                {
                    continue;
                }

                var candidateEndUtf16 = seg.Utf16Start + seg.TrimmedUtf16Length;
                var candidateText = title[lineStartUtf16..candidateEndUtf16];
                var shapedRes = _lineEngine.ShapeStyledText(candidateText, fontFamily, fontSizePt, isBold, isItalic: false, language);
                if (shapedRes.IsFailure)
                {
                    return Result.Fail<ImmutableArray<(ShapedTextResult, ResolvedFontRef)>>(shapedRes.Error);
                }

                var width = Math.Max(shapedRes.Value.Shaped.TotalAdvancePt, shapedRes.Value.Shaped.BoundingBoxPt.Width);
                if (s == idx)
                {
                    bestShaped = shapedRes.Value;
                    bestEndSegmentIdx = s;
                    if (width > contentWidthPt + Epsilon)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.LayoutLineOverflow,
                            $"Table of contents entry for heading '{targetBlockId.Value}' contains an indivisible segment wider than content width {contentWidthPt:F2}pt.",
                            tocBlockId.Value));
                    }

                    if (width > titleMaxWidthPt + Epsilon)
                    {
                        break;
                    }
                }
                else if (width <= titleMaxWidthPt + Epsilon)
                {
                    bestShaped = shapedRes.Value;
                    bestEndSegmentIdx = s;
                }
                else
                {
                    break;
                }
            }

            if (bestShaped is not null)
            {
                lines.Add(bestShaped.Value);
            }

            idx = bestEndSegmentIdx + 1;
        }

        if (lines.Count == 0)
        {
            var fallbackRes = _lineEngine.ShapeStyledText(title, fontFamily, fontSizePt, isBold, isItalic: false, language);
            if (fallbackRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<(ShapedTextResult, ResolvedFontRef)>>(fallbackRes.Error);
            }

            lines.Add(fallbackRes.Value);
        }

        return Result.Ok(lines.ToImmutable());
    }

    private static LineLayout BuildLineFromShapedRun(
        BlockId blockId,
        InlineId inlineId,
        ShapedTextResult shaped,
        ResolvedFontRef fontRef,
        string colorHex,
        double originX)
    {
        var baselineY = -shaped.BoundingBoxPt.Top;
        var run = BuildDisplayGlyphRun(blockId, inlineId, shaped, fontRef, colorHex, originX, baselineY);
        return new LineLayout(-1, run.BoundsPt, baselineY, [run], blockId);
    }

    private static DisplayGlyphRun BuildDisplayGlyphRun(
        BlockId blockId,
        InlineId inlineId,
        ShapedTextResult shaped,
        ResolvedFontRef fontRef,
        string colorHex,
        double originX,
        double baselineY)
    {
        var glyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(shaped.Glyphs.Length);
        var penX = originX;
        foreach (var sg in shaped.Glyphs)
        {
            glyphs.Add(new DisplayGlyph(
                sg.GlyphId,
                new PointPt(penX + sg.OffsetXPt, baselineY + sg.OffsetYPt),
                sg.AdvanceXPt));
            penX += sg.AdvanceXPt;
        }

        var bounds = TranslateRect(shaped.BoundingBoxPt, originX, baselineY);
        return new DisplayGlyphRun(
            blockId,
            inlineId,
            fontRef,
            colorHex,
            new PointPt(originX, baselineY),
            glyphs.MoveToImmutable(),
            bounds);
    }

    private static DisplayGlyphRun TranslateGlyphRun(DisplayGlyphRun run, double dx, double dy)
    {
        if (Math.Abs(dx) <= Epsilon && Math.Abs(dy) <= Epsilon)
        {
            return run;
        }

        var shiftedGlyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(run.Glyphs.Length);
        foreach (var glyph in run.Glyphs)
        {
            shiftedGlyphs.Add(glyph with
            {
                PositionPt = new PointPt(glyph.PositionPt.X + dx, glyph.PositionPt.Y + dy),
            });
        }

        return run with
        {
            OriginPt = new PointPt(run.OriginPt.X + dx, run.OriginPt.Y + dy),
            Glyphs = shiftedGlyphs.MoveToImmutable(),
            BoundsPt = TranslateRect(run.BoundsPt, dx, dy),
        };
    }

    private static LineLayout TranslateLineLayout(LineLayout line, int pageLineIndex, double dx, double dy)
    {
        var shiftedRuns = ImmutableArray.CreateBuilder<DisplayGlyphRun>(line.GlyphRuns.Length);
        foreach (var run in line.GlyphRuns)
        {
            shiftedRuns.Add(TranslateGlyphRun(run, dx, dy));
        }

        return new LineLayout(
            pageLineIndex,
            TranslateRect(line.BoundsPt, dx, dy),
            line.BaselineYPt + dy,
            shiftedRuns.MoveToImmutable(),
            line.BlockId);
    }

    private static RectPt UnionRect(RectPt a, RectPt b)
    {
        var left = Math.Min(a.Left, b.Left);
        var top = Math.Min(a.Top, b.Top);
        var right = Math.Max(a.Right, b.Right);
        var bottom = Math.Max(a.Bottom, b.Bottom);
        return new RectPt(left, top, Math.Max(0.0, right - left), Math.Max(0.0, bottom - top));
    }

    private static void PaginateBlocksPass(
        PreparedBlock[] preparedBlocks,
        Dictionary<BlockId, PreparedToc>? preparedTocs,
        bool isIncremental,
        IncrementalPlan? plan,
        CachedLayoutState? cachedSnapshot,
        PageSettings pageSettings,
        SizePt pageSizePt,
        double effectiveTopMarginPt,
        double effectiveBottomMarginPt,
        double contentWidthPt,
        double contentHeightPt,
        double pageBottomY,
        ImmutableArray<CachedPageRecord>.Builder cachedPageRecords,
        ImmutableArray<HitTestTarget>.Builder allHitTargets,
        ImmutableArray<Diagnostic>.Builder allDiagnostics,
        ImmutableArray<TocEntryLayout>.Builder? tocEntriesOut,
        Dictionary<BlockId, int>? actualPageByHeadingOut,
        ref int reusedPrefixPageCount,
        ref int reusedSuffixPageCount,
        ref int repaginatedPageCount,
        CancellationToken cancellationToken)
    {
        var startBlockIndex = 0;
        var currentPageIndex = 0;
        var dirtyNewEndExclusive = 0;
        var blockIndexDelta = 0;
        var lastNextOddChapterBlockIndex = -1;

        if (isIncremental && plan is not null && cachedSnapshot is not null)
        {
            var firstDirtyBlockIndex = plan.PrefixLen;
            while (firstDirtyBlockIndex > 0)
            {
                var prevNewKeep = preparedBlocks[firstDirtyBlockIndex - 1].KeepWithNext;
                var prevOldKeep = (firstDirtyBlockIndex - 1) < cachedSnapshot.PreparedBlocks.Length &&
                    cachedSnapshot.PreparedBlocks[firstDirtyBlockIndex - 1].KeepWithNext;
                if (!prevNewKeep && !prevOldKeep)
                {
                    break;
                }

                firstDirtyBlockIndex--;
            }

            dirtyNewEndExclusive = preparedBlocks.Length - plan.SuffixLen;
            blockIndexDelta = preparedBlocks.Length - cachedSnapshot.Blocks.Length;
            lastNextOddChapterBlockIndex = FindLastNextOddChapterBlockIndex(preparedBlocks);

            var reusePrefixPages = ComputePrefixReusePageCount(cachedSnapshot.Pages, firstDirtyBlockIndex);
            for (var p = 0; p < reusePrefixPages; p++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var rec = cachedSnapshot.Pages[p];
                cachedPageRecords.Add(rec);
                if (!rec.HitTargets.IsEmpty)
                {
                    allHitTargets.AddRange(rec.HitTargets);
                }

                if (!rec.Diagnostics.IsEmpty)
                {
                    allDiagnostics.AddRange(rec.Diagnostics);
                }
            }

            reusedPrefixPageCount = reusePrefixPages;
            currentPageIndex = reusePrefixPages;
            startBlockIndex = reusePrefixPages < cachedSnapshot.Pages.Length
                ? cachedSnapshot.Pages[reusePrefixPages].StartBlockIndex
                : 0;
        }

        var currentContentBounds = ComputePageContentBounds(pageSettings, currentPageIndex, effectiveTopMarginPt, effectiveBottomMarginPt);
        var currentPage = new PageBuilder(
            currentPageIndex,
            pageSizePt,
            currentContentBounds,
            startBlockIndex,
            startsAtCleanBlockBoundary: true,
            startedByHardPageBreak: startBlockIndex > 0 &&
                cachedSnapshot is not null &&
                startBlockIndex <= cachedSnapshot.Blocks.Length &&
                isIncremental &&
                reusedPrefixPageCount > 0 &&
                cachedSnapshot.Pages[GetSafePrefixPageIndex(reusedPrefixPageCount, cachedSnapshot.Pages.Length)].StartedByHardPageBreak);
        var cursorY = effectiveTopMarginPt;
        var pageHasContent = false;
        var pendingSpaceAfterPt = 0.0;
        var brokenKeepChainEndIndex = -1;
        var paritySensitiveBase = pageSettings.MirrorMargins &&
            Math.Abs(pageSettings.InnerMarginPt - pageSettings.OuterMarginPt) > Epsilon;

        bool CanReuseSuffixFrom(int newBlockIdx, int newPageIdx, out int oldPageIdx)
        {
            oldPageIdx = -1;
            if (!isIncremental || cachedSnapshot is null || newBlockIdx < dirtyNewEndExclusive)
            {
                return false;
            }

            var oldBlockIdx = newBlockIdx - blockIndexDelta;
            if (!cachedSnapshot.CleanPageByStartBlockIndex.TryGetValue(oldBlockIdx, out oldPageIdx))
            {
                return false;
            }

            var paritySensitive = paritySensitiveBase || lastNextOddChapterBlockIndex >= newBlockIdx;
            if (paritySensitive && (newPageIdx % 2 != oldPageIdx % 2))
            {
                return false;
            }

            return true;
        }

        var localRepaginatedCount = repaginatedPageCount;
        var localReusedSuffixCount = reusedSuffixPageCount;

        void EmitCurrentPage()
        {
            var record = currentPage.BuildRecord();
            cachedPageRecords.Add(record);
            if (!record.HitTargets.IsEmpty)
            {
                allHitTargets.AddRange(record.HitTargets);
            }

            if (!record.Diagnostics.IsEmpty)
            {
                allDiagnostics.AddRange(record.Diagnostics);
            }

            localRepaginatedCount++;
        }

        void StartNewPage(int nextStartBlockIndex, bool startsAtCleanBlockBoundary, bool startedByHardPageBreak)
        {
            EmitCurrentPage();
            currentPageIndex++;
            currentContentBounds = ComputePageContentBounds(pageSettings, currentPageIndex, effectiveTopMarginPt, effectiveBottomMarginPt);
            currentPage = new PageBuilder(
                currentPageIndex,
                pageSizePt,
                currentContentBounds,
                nextStartBlockIndex,
                startsAtCleanBlockBoundary,
                startedByHardPageBreak);
            cursorY = effectiveTopMarginPt;
            pageHasContent = false;
            pendingSpaceAfterPt = 0.0;
        }

        void AppendReusedSuffix(int oldPageIndex)
        {
            var pageDelta = currentPageIndex - oldPageIndex;
            for (var oldP = oldPageIndex; oldP < cachedSnapshot!.Pages.Length; oldP++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var source = cachedSnapshot.Pages[oldP];
                var rebased = RebaseCachedPageRecord(source, pageDelta, blockIndexDelta);
                cachedPageRecords.Add(rebased);
                if (!rebased.HitTargets.IsEmpty)
                {
                    allHitTargets.AddRange(rebased.HitTargets);
                }

                if (!rebased.Diagnostics.IsEmpty)
                {
                    allDiagnostics.AddRange(rebased.Diagnostics);
                }
            }

            localReusedSuffixCount = cachedSnapshot.Pages.Length - oldPageIndex;
        }

        var reusedSuffix = false;
        var pendingBlockDiagnostics = new List<Diagnostic>();

        for (var i = startBlockIndex; i < preparedBlocks.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (currentPage.IsEmpty &&
                !pageHasContent &&
                brokenKeepChainEndIndex < i &&
                CanReuseSuffixFrom(i, currentPageIndex, out var topOldPageIdx))
            {
                AppendReusedSuffix(topOldPageIdx);
                reusedSuffix = true;
                break;
            }

            pendingBlockDiagnostics.Clear();
            var prepared = preparedBlocks[i];
            var brokenKeepChainEndIndexBeforeBlock = brokenKeepChainEndIndex;
            var pushedToNewPageForThisBlock = false;

            if (prepared.KeepWithNext &&
                i > brokenKeepChainEndIndex &&
                i + 1 < preparedBlocks.Length &&
                preparedBlocks[i + 1].IsFlowableContent)
            {
                var chainEnd = i;
                while (chainEnd + 1 < preparedBlocks.Length &&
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
                    pendingBlockDiagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.LayoutKeepChainBroken,
                        $"Keep-with-next chain starting at block '{prepared.Block.Id.Value}' requires {requiredChainHeight:F2}pt which exceeds page content height {contentHeightPt:F2}pt; breaking chain to maintain forward progress.",
                        prepared.Block.Id.Value));
                    brokenKeepChainEndIndex = chainEnd;
                }
                else if (pageHasContent && (cursorY + effectiveTopGap + requiredChainHeight) > pageBottomY + Epsilon)
                {
                    StartNewPage(
                        nextStartBlockIndex: i,
                        startsAtCleanBlockBoundary: brokenKeepChainEndIndexBeforeBlock < i,
                        startedByHardPageBreak: false);
                    pushedToNewPageForThisBlock = true;
                }
            }

            if (pushedToNewPageForThisBlock &&
                brokenKeepChainEndIndexBeforeBlock < i &&
                CanReuseSuffixFrom(i, currentPageIndex, out var keepOldPageIdx))
            {
                pendingBlockDiagnostics.Clear();
                AppendReusedSuffix(keepOldPageIdx);
                reusedSuffix = true;
                break;
            }

            if (!prepared.Diagnostics.IsDefaultOrEmpty)
            {
                pendingBlockDiagnostics.AddRange(prepared.Diagnostics);
            }

            switch (prepared.Block)
            {
                case FlowParagraph paragraph:
                {
                    var wrapped = prepared.Wrapped!;
                    var rows = wrapped.Rows;

                    if (rows.IsEmpty)
                    {
                        FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);
                        var gapBefore = pageHasContent
                            ? Math.Max(0.0, pendingSpaceAfterPt + prepared.SpaceBeforePt)
                            : 0.0;
                        var anchorRect = new RectPt(currentContentBounds.Left, cursorY + gapBefore, currentContentBounds.Width, 0.0);
                        currentPage.NoteReferencedBlock(i);
                        currentPage.Anchors.Add(new PageAnchor(
                            paragraph.HeadingLevel.HasValue ? PageAnchorKind.Heading : PageAnchorKind.Block,
                            currentPageIndex,
                            paragraph.Id,
                            anchorRect,
                            HeadingLevel: paragraph.HeadingLevel));
                        if (paragraph.HeadingLevel.HasValue && actualPageByHeadingOut is not null)
                        {
                            actualPageByHeadingOut[paragraph.Id] = currentPageIndex + 1;
                        }

                        currentPage.HitTargets.Add(new HitTestTarget(
                            currentPageIndex,
                            anchorRect,
                            CaretPosition.AtBlockStart(paragraph.Id)));
                        pendingSpaceAfterPt = prepared.SpaceAfterPt;
                        break;
                    }

                    var suffixReusedDuringRow0 = false;
                    for (var r = 0; r < rows.Length; r++)
                    {
                        var row = rows[r];
                        var rowHeight = row.Line.BoundsPt.Height;
                        var gapBefore = r == 0
                            ? (pageHasContent ? Math.Max(0.0, pendingSpaceAfterPt + prepared.SpaceBeforePt) : 0.0)
                            : (pageHasContent ? Math.Max(0.0, row.Line.BoundsPt.Top - rows[r - 1].Line.BoundsPt.Bottom) : 0.0);

                        if (pageHasContent && (cursorY + gapBefore + rowHeight) > pageBottomY + Epsilon)
                        {
                            StartNewPage(
                                nextStartBlockIndex: i,
                                startsAtCleanBlockBoundary: r == 0 && brokenKeepChainEndIndexBeforeBlock < i,
                                startedByHardPageBreak: false);
                            gapBefore = 0.0;

                            if (r == 0 &&
                                brokenKeepChainEndIndexBeforeBlock < i &&
                                CanReuseSuffixFrom(i, currentPageIndex, out var row0OldPageIdx))
                            {
                                pendingBlockDiagnostics.Clear();
                                AppendReusedSuffix(row0OldPageIdx);
                                reusedSuffix = true;
                                suffixReusedDuringRow0 = true;
                                break;
                            }
                        }

                        if (r == 0)
                        {
                            FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);
                        }

                        var targetY = cursorY + gapBefore;
                        var dx = currentContentBounds.Left;
                        var dy = targetY - row.Line.BoundsPt.Top;

                        var (translatedLine, translatedFragments) = TranslateRowToPage(
                            row,
                            paragraph.Id,
                            currentPage.Lines.Count,
                            dx,
                            dy);

                        currentPage.NoteReferencedBlock(i);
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
                            if (paragraph.HeadingLevel.HasValue && actualPageByHeadingOut is not null)
                            {
                                actualPageByHeadingOut[paragraph.Id] = currentPageIndex + 1;
                            }
                        }

                        foreach (var frag in translatedFragments)
                        {
                            currentPage.HitTargets.Add(new HitTestTarget(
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
                            currentPage.Diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.LayoutPageOverflow,
                                $"Block '{paragraph.Id.Value}' (FlowParagraph) row {r} height {rowHeight:F2}pt exceeds page content height {contentHeightPt:F2}pt and was placed at authored size.",
                                paragraph.Id.Value));
                        }

                        cursorY = targetY + rowHeight;
                        pageHasContent = true;
                        pendingSpaceAfterPt = 0.0;
                    }

                    if (suffixReusedDuringRow0)
                    {
                        break;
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
                        StartNewPage(
                            nextStartBlockIndex: i,
                            startsAtCleanBlockBoundary: brokenKeepChainEndIndexBeforeBlock < i,
                            startedByHardPageBreak: false);
                        gapBefore = 0.0;

                        if (brokenKeepChainEndIndexBeforeBlock < i &&
                            CanReuseSuffixFrom(i, currentPageIndex, out var decOldPageIdx))
                        {
                            pendingBlockDiagnostics.Clear();
                            AppendReusedSuffix(decOldPageIdx);
                            reusedSuffix = true;
                            break;
                        }
                    }

                    FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);

                    var targetY = cursorY + gapBefore;
                    var alignDx = ComputeHorizontalAlignmentOffset(decoration.Alignment, contentWidthPt, widthPt);
                    var rect = new RectPt(currentContentBounds.Left + alignDx, targetY, widthPt, heightPt);

                    currentPage.NoteReferencedBlock(i);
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

                    currentPage.HitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        rect,
                        CaretPosition.AtBlockEnd(decoration.Id)));

                    if (heightPt > contentHeightPt + Epsilon)
                    {
                        currentPage.Diagnostics.Add(Diagnostic.Warning(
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
                    FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);
                    var anchorRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                    currentPage.NoteReferencedBlock(i);
                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.PageBreak,
                        currentPageIndex,
                        pageBreak.Id,
                        anchorRect));
                    currentPage.HitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        anchorRect,
                        CaretPosition.AtBlockEnd(pageBreak.Id)));
                    StartNewPage(
                        nextStartBlockIndex: i + 1,
                        startsAtCleanBlockBoundary: brokenKeepChainEndIndex < i + 1,
                        startedByHardPageBreak: true);
                    break;
                }

                case ChapterBreakBlock chapterBreak:
                {
                    FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);
                    if (chapterBreak.PagePolicy == ChapterPagePolicy.NextPage && pageHasContent)
                    {
                        currentPage.NoteReferencedBlock(i);
                        StartNewPage(
                            nextStartBlockIndex: i,
                            startsAtCleanBlockBoundary: false,
                            startedByHardPageBreak: false);
                    }
                    else if (chapterBreak.PagePolicy == ChapterPagePolicy.NextOddPage)
                    {
                        if (pageHasContent)
                        {
                            currentPage.NoteReferencedBlock(i);
                            StartNewPage(
                                nextStartBlockIndex: i,
                                startsAtCleanBlockBoundary: false,
                                startedByHardPageBreak: false);
                        }

                        if (currentPageIndex % 2 == 1)
                        {
                            currentPage.NoteReferencedBlock(i);
                            StartNewPage(
                                nextStartBlockIndex: i,
                                startsAtCleanBlockBoundary: false,
                                startedByHardPageBreak: false);
                        }
                    }

                    var anchorRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                    currentPage.NoteReferencedBlock(i);
                    currentPage.Anchors.Add(new PageAnchor(
                        PageAnchorKind.ChapterBreak,
                        currentPageIndex,
                        chapterBreak.Id,
                        anchorRect));
                    currentPage.HitTargets.Add(new HitTestTarget(
                        currentPageIndex,
                        anchorRect,
                        CaretPosition.AtBlockEnd(chapterBreak.Id)));
                    break;
                }

                case TocBlock toc:
                {
                    FlushDiagnostics(currentPage, pendingBlockDiagnostics, i);
                    if (preparedTocs is null || !preparedTocs.TryGetValue(toc.Id, out var preparedToc))
                    {
                        var emptyRect = new RectPt(currentContentBounds.Left, cursorY, currentContentBounds.Width, 0.0);
                        currentPage.NoteReferencedBlock(i);
                        currentPage.Anchors.Add(new PageAnchor(
                            PageAnchorKind.TableOfContents,
                            currentPageIndex,
                            toc.Id,
                            emptyRect));
                        currentPage.HitTargets.Add(new HitTestTarget(
                            currentPageIndex,
                            emptyRect,
                            CaretPosition.AtBlockEnd(toc.Id)));
                        break;
                    }

                    if (!preparedToc.Diagnostics.IsEmpty)
                    {
                        foreach (var d in preparedToc.Diagnostics)
                        {
                            currentPage.Diagnostics.Add(d);
                        }
                    }

                    var titleHeight = preparedToc.TitleLine.BoundsPt.Height;
                    var firstEntryHeight = preparedToc.Entries.IsEmpty ? 0.0 : preparedToc.Entries[0].TotalHeightPt;
                    var keepHeaderHeight = preparedToc.Entries.IsEmpty
                        ? titleHeight
                        : titleHeight + TocTitleSpaceAfterPt + firstEntryHeight;
                    var initialGap = pageHasContent ? Math.Max(0.0, pendingSpaceAfterPt) : 0.0;

                    if (pageHasContent &&
                        (cursorY + initialGap + keepHeaderHeight) > pageBottomY + Epsilon &&
                        keepHeaderHeight <= contentHeightPt + Epsilon)
                    {
                        StartNewPage(
                            nextStartBlockIndex: i,
                            startsAtCleanBlockBoundary: false,
                            startedByHardPageBreak: false);
                        initialGap = 0.0;
                    }

                    var tocPageBounds = (RectPt?)null;

                    void RecordTocPageAnchorIfNeeded()
                    {
                        if (tocPageBounds is { } b)
                        {
                            currentPage.Anchors.Add(new PageAnchor(
                                PageAnchorKind.TableOfContents,
                                currentPageIndex,
                                toc.Id,
                                b));
                            currentPage.HitTargets.Add(new HitTestTarget(
                                currentPageIndex,
                                b,
                                CaretPosition.AtBlockEnd(toc.Id)));
                            tocPageBounds = null;
                        }
                    }

                    // Place TOC title line.
                    var titleTargetY = cursorY + initialGap;
                    var translatedTitle = TranslateLineLayout(
                        preparedToc.TitleLine,
                        currentPage.Lines.Count,
                        currentContentBounds.Left,
                        titleTargetY - preparedToc.TitleLine.BoundsPt.Top);
                    currentPage.NoteReferencedBlock(i);
                    currentPage.Lines.Add(translatedTitle);
                    tocPageBounds = translatedTitle.BoundsPt;
                    cursorY = titleTargetY + titleHeight;
                    pageHasContent = true;
                    pendingSpaceAfterPt = 0.0;

                    for (var eIdx = 0; eIdx < preparedToc.Entries.Length; eIdx++)
                    {
                        var entry = preparedToc.Entries[eIdx];
                        var gapBeforeEntry = eIdx == 0 ? TocTitleSpaceAfterPt : TocEntryRowSpacingPt;

                        if (pageHasContent &&
                            (cursorY + gapBeforeEntry + entry.TotalHeightPt) > pageBottomY + Epsilon &&
                            entry.TotalHeightPt <= contentHeightPt + Epsilon)
                        {
                            RecordTocPageAnchorIfNeeded();
                            StartNewPage(
                                nextStartBlockIndex: i,
                                startsAtCleanBlockBoundary: false,
                                startedByHardPageBreak: false);
                            gapBeforeEntry = 0.0;
                        }

                        var entryPageIndex = currentPageIndex;
                        RectPt? entryUnionBounds = null;
                        RectPt? entryTitleUnion = null;
                        RectPt? entryPageNumBounds = null;

                        for (var lIdx = 0; lIdx < entry.Lines.Length; lIdx++)
                        {
                            var pLine = entry.Lines[lIdx];
                            var lineGap = lIdx == 0 ? gapBeforeEntry : TocWrappedLineSpacingPt;
                            var lineHeight = pLine.Line.BoundsPt.Height;

                            if (pageHasContent && (cursorY + lineGap + lineHeight) > pageBottomY + Epsilon)
                            {
                                RecordTocPageAnchorIfNeeded();
                                StartNewPage(
                                    nextStartBlockIndex: i,
                                    startsAtCleanBlockBoundary: false,
                                    startedByHardPageBreak: false);
                                lineGap = 0.0;
                            }

                            var targetY = cursorY + lineGap;
                            var dx = currentContentBounds.Left;
                            var dy = targetY - pLine.Line.BoundsPt.Top;
                            var translatedLine = TranslateLineLayout(pLine.Line, currentPage.Lines.Count, dx, dy);

                            currentPage.NoteReferencedBlock(i);
                            currentPage.Lines.Add(translatedLine);

                            var shiftedTitleBounds = TranslateRect(pLine.TitleBoundsPt, dx, dy);
                            entryTitleUnion = entryTitleUnion is { } etu
                                ? UnionRect(etu, shiftedTitleBounds)
                                : shiftedTitleBounds;

                            if (pLine.PageNumberBoundsPt is { } pnb)
                            {
                                entryPageNumBounds = TranslateRect(pnb, dx, dy);
                            }

                            entryUnionBounds = entryUnionBounds is { } eub
                                ? UnionRect(eub, translatedLine.BoundsPt)
                                : translatedLine.BoundsPt;

                            tocPageBounds = tocPageBounds is { } tpb
                                ? UnionRect(tpb, translatedLine.BoundsPt)
                                : translatedLine.BoundsPt;

                            cursorY = targetY + lineHeight;
                            pageHasContent = true;
                        }

                        if (tocEntriesOut is not null && entryUnionBounds is { } finalEntryBounds && entryTitleUnion is { } finalTitleBounds)
                        {
                            tocEntriesOut.Add(new TocEntryLayout(
                                toc.Id,
                                entry.TargetBlockId,
                                entry.HeadingLevel,
                                entry.Title,
                                TargetPageIndex: entry.TargetPageNumber - 1,
                                TargetPageNumber: entry.TargetPageNumber,
                                EntryPageIndex: entryPageIndex,
                                BoundsPt: finalEntryBounds,
                                TitleBoundsPt: finalTitleBounds,
                                PageNumberBoundsPt: entryPageNumBounds,
                                ReservedNumberColumnWidthPt: preparedToc.ReservedNumberColumnWidthPt));
                        }
                    }

                    RecordTocPageAnchorIfNeeded();
                    pendingSpaceAfterPt = TocBlockSpaceAfterPt;
                    break;
                }
            }

            if (reusedSuffix)
            {
                break;
            }
        }

        if (!reusedSuffix)
        {
            EmitCurrentPage();
        }

        repaginatedPageCount = localRepaginatedCount;
        reusedSuffixPageCount = localReusedSuffixCount;
    }

    private static int GetSafePrefixPageIndex(int reusedPrefixPageCount, int pageCount)
        => reusedPrefixPageCount < pageCount ? reusedPrefixPageCount : Math.Max(0, pageCount - 1);

    private Result<PreparedBlock, Diagnostic> PrepareBlock(
        DocumentBlock block,
        DocumentStyles styles,
        double contentWidthPt,
        CancellationToken cancellationToken)
    {
        switch (block)
        {
            case FlowParagraph paragraph:
            {
                var paraStyle = styles.ResolveParagraphStyle(paragraph.ParagraphStyleId)
                    ?? styles.ResolveParagraphStyle(styles.DefaultParagraphStyleId);

                var effectiveAlignment = paragraph.Alignment ?? paraStyle?.Alignment ?? ParagraphAlignment.Left;
                var firstLineIndentPt = paraStyle?.FirstLineIndentPt ?? 0.0;
                var wrappedResult = _lineEngine.LayoutParagraphWrapped(
                    paragraph,
                    styles,
                    contentWidthPt,
                    originXPt: 0.0,
                    startingLineIndex: 0,
                    firstLineIndentPt: firstLineIndentPt,
                    cancellationToken: cancellationToken);

                if (wrappedResult.IsFailure)
                {
                    return Result.Fail<PreparedBlock>(wrappedResult.Error);
                }

                var wrapped = wrappedResult.Value;
                var musicProfiles = CollectParagraphMusicProfiles(paragraph);
                return Result.Ok(new PreparedBlock(
                    Block: paragraph,
                    Paragraph: paragraph,
                    Wrapped: wrapped,
                    Alignment: effectiveAlignment,
                    SpaceBeforePt: Math.Max(0.0, paraStyle?.SpaceBeforePt ?? 0.0),
                    SpaceAfterPt: Math.Max(0.0, paraStyle?.SpaceAfterPt ?? 0.0),
                    KeepWithNext: paragraph.KeepWithNext,
                    HeadingLevel: paragraph.HeadingLevel,
                    Diagnostics: wrapped.Diagnostics,
                    ReferencedMusicProfiles: musicProfiles,
                    TotalHeightPt: ComputeParagraphTotalHeight(wrapped.Rows),
                    FirstAtomicHeightPt: ComputeParagraphFirstAtomicHeight(wrapped.Rows)));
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

                return Result.Ok(new PreparedBlock(
                    Block: decoration,
                    Decoration: decoration,
                    Alignment: decoration.Alignment,
                    SpaceBeforePt: 0.0,
                    SpaceAfterPt: DefaultDecorationSpaceAfterPt,
                    KeepWithNext: false,
                    HeadingLevel: null,
                    Diagnostics: diagnostics,
                    ReferencedMusicProfiles: ImmutableArray<FontProfileId>.Empty,
                    DecorationWidthPt: widthPt,
                    DecorationHeightPt: heightPt,
                    TotalHeightPt: heightPt,
                    FirstAtomicHeightPt: heightPt));
            }

            default:
            {
                return Result.Ok(new PreparedBlock(
                    Block: block,
                    Alignment: ParagraphAlignment.Left,
                    SpaceBeforePt: 0.0,
                    SpaceAfterPt: 0.0,
                    KeepWithNext: false,
                    HeadingLevel: null,
                    Diagnostics: ImmutableArray<Diagnostic>.Empty,
                    ReferencedMusicProfiles: ImmutableArray<FontProfileId>.Empty,
                    TotalHeightPt: 0.0,
                    FirstAtomicHeightPt: 0.0));
            }
        }
    }

    private static IncrementalPlan? TryPlanIncremental(
        CachedLayoutState? cached,
        DocumentSnapshot snapshot,
        PageSettings pageSettings,
        ChangeSet? changeSet,
        out LayoutFullFallbackReason fallbackReason)
    {
        if (cached is null)
        {
            fallbackReason = LayoutFullFallbackReason.NoPreviousCache;
            return null;
        }

        if (changeSet is null)
        {
            fallbackReason = LayoutFullFallbackReason.MissingChangeSet;
            return null;
        }

        if (changeSet.BaseRevision is null)
        {
            fallbackReason = LayoutFullFallbackReason.UnknownBaseRevision;
            return null;
        }

        var document = snapshot.Document;
        if (document.DocumentId != cached.DocumentId)
        {
            fallbackReason = LayoutFullFallbackReason.DocumentChanged;
            return null;
        }

        if (ContainsTocBlock(cached.Blocks) || ContainsTocBlock(document.Blocks))
        {
            fallbackReason = LayoutFullFallbackReason.TableOfContentsPresent;
            return null;
        }

        if (changeSet.BaseRevision.Value != cached.Revision)
        {
            fallbackReason = LayoutFullFallbackReason.BaseRevisionMismatch;
            return null;
        }

        if (!Equals(pageSettings, cached.PageSettings))
        {
            fallbackReason = LayoutFullFallbackReason.PageSettingsChanged;
            return null;
        }

        if (changeSet.Flags.HasFlag(ChangeFlags.Assets) ||
            !ArraySequenceEqual(cached.Assets, document.Assets))
        {
            fallbackReason = LayoutFullFallbackReason.DocumentAssetsChanged;
            return null;
        }

        if (!Equals(cached.Styles, document.Styles))
        {
            fallbackReason = LayoutFullFallbackReason.DocumentStylesChanged;
            return null;
        }

        const ChangeFlags knownFlags = ChangeFlags.Semantic | ChangeFlags.Layout | ChangeFlags.Styles | ChangeFlags.Assets;
        if (changeSet.ReflowRange.FullDocument ||
            changeSet.Flags == ChangeFlags.None ||
            (changeSet.Flags & ~knownFlags) != 0)
        {
            fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
            return null;
        }

        var oldBlocks = cached.Blocks;
        var newBlocks = document.Blocks;

        var oldIndexById = new Dictionary<BlockId, int>(oldBlocks.Length);
        for (var i = 0; i < oldBlocks.Length; i++)
        {
            oldIndexById[oldBlocks[i].Id] = i;
        }

        var newIndexById = new Dictionary<BlockId, int>(newBlocks.Length);
        for (var i = 0; i < newBlocks.Length; i++)
        {
            newIndexById[newBlocks[i].Id] = i;
        }

        var invalidatedBlockIds = new HashSet<BlockId>();
        foreach (var id in changeSet.AffectedBlockIds)
        {
            invalidatedBlockIds.Add(id);
        }

        if (changeSet.ReflowRange.StartBlockId is { } rangeStartId)
        {
            invalidatedBlockIds.Add(rangeStartId);
        }

        if (changeSet.ReflowRange.EndBlockId is { } rangeEndId)
        {
            invalidatedBlockIds.Add(rangeEndId);
        }

        if (invalidatedBlockIds.Count == 0)
        {
            fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
            return null;
        }

        foreach (var id in invalidatedBlockIds)
        {
            if (!oldIndexById.ContainsKey(id) && !newIndexById.ContainsKey(id))
            {
                fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
                return null;
            }
        }

        // Expand ReflowRange span across both old and new block arrays.
        if (changeSet.ReflowRange.StartBlockId is { } rStart &&
            changeSet.ReflowRange.EndBlockId is { } rEnd)
        {
            if (newIndexById.TryGetValue(rStart, out var ns) &&
                newIndexById.TryGetValue(rEnd, out var ne))
            {
                var lo = Math.Min(ns, ne);
                var hi = Math.Max(ns, ne);
                for (var i = lo; i <= hi; i++)
                {
                    invalidatedBlockIds.Add(newBlocks[i].Id);
                }
            }

            if (oldIndexById.TryGetValue(rStart, out var os) &&
                oldIndexById.TryGetValue(rEnd, out var oe))
            {
                var lo = Math.Min(os, oe);
                var hi = Math.Max(os, oe);
                for (var i = lo; i <= hi; i++)
                {
                    invalidatedBlockIds.Add(oldBlocks[i].Id);
                }
            }
        }

        var minLen = Math.Min(oldBlocks.Length, newBlocks.Length);
        var prefixLen = 0;
        while (prefixLen < minLen)
        {
            var oldBlock = oldBlocks[prefixLen];
            var newBlock = newBlocks[prefixLen];
            if (oldBlock.Id != newBlock.Id ||
                invalidatedBlockIds.Contains(newBlock.Id) ||
                (!ReferenceEquals(oldBlock, newBlock) && !Equals(oldBlock, newBlock)))
            {
                break;
            }

            prefixLen++;
        }

        var suffixLen = 0;
        var maxSuffix = minLen - prefixLen;
        while (suffixLen < maxSuffix)
        {
            var oldBlock = oldBlocks[oldBlocks.Length - 1 - suffixLen];
            var newBlock = newBlocks[newBlocks.Length - 1 - suffixLen];
            if (oldBlock.Id != newBlock.Id ||
                invalidatedBlockIds.Contains(newBlock.Id) ||
                (!ReferenceEquals(oldBlock, newBlock) && !Equals(oldBlock, newBlock)))
            {
                break;
            }

            suffixLen++;
        }

        // Verify no block outside invalidatedBlockIds in the middle was silently mutated.
        var newMiddleEnd = newBlocks.Length - suffixLen;
        for (var i = prefixLen; i < newMiddleEnd; i++)
        {
            var nb = newBlocks[i];
            if (invalidatedBlockIds.Contains(nb.Id))
            {
                continue;
            }

            if (!oldIndexById.TryGetValue(nb.Id, out var oi))
            {
                fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
                return null;
            }

            var ob = oldBlocks[oi];
            if (!ReferenceEquals(ob, nb) && !Equals(ob, nb))
            {
                fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
                return null;
            }
        }

        var oldMiddleEnd = oldBlocks.Length - suffixLen;
        for (var i = prefixLen; i < oldMiddleEnd; i++)
        {
            var ob = oldBlocks[i];
            if (invalidatedBlockIds.Contains(ob.Id))
            {
                continue;
            }

            if (!newIndexById.TryGetValue(ob.Id, out var ni))
            {
                fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
                return null;
            }

            var nb = newBlocks[ni];
            if (!ReferenceEquals(ob, nb) && !Equals(ob, nb))
            {
                fallbackReason = LayoutFullFallbackReason.GlobalOrUnclassifiedChange;
                return null;
            }
        }

        fallbackReason = LayoutFullFallbackReason.None;
        return new IncrementalPlan(prefixLen, suffixLen);
    }

    private static int ComputePrefixReusePageCount(
        ImmutableArray<CachedPageRecord> cachedPages,
        int firstDirtyBlockIndex)
    {
        var best = 0;
        var priorMaxRef = -1;

        for (var p = 0; p < cachedPages.Length; p++)
        {
            var page = cachedPages[p];
            if (page.StartsAtCleanBlockBoundary && priorMaxRef < firstDirtyBlockIndex)
            {
                var strictlyBeforeDirty = page.StartBlockIndex < firstDirtyBlockIndex;
                var exactHardBreakBoundary = page.StartBlockIndex == firstDirtyBlockIndex && page.StartedByHardPageBreak;
                if (strictlyBeforeDirty || exactHardBreakBoundary)
                {
                    best = p;
                }
            }

            if (page.MaxReferencedBlockIndex > priorMaxRef)
            {
                priorMaxRef = page.MaxReferencedBlockIndex;
            }

            if (priorMaxRef >= firstDirtyBlockIndex)
            {
                break;
            }
        }

        return best;
    }

    private static int FindLastNextOddChapterBlockIndex(PreparedBlock[] preparedBlocks)
    {
        for (var i = preparedBlocks.Length - 1; i >= 0; i--)
        {
            if (preparedBlocks[i].Block is ChapterBreakBlock { PagePolicy: ChapterPagePolicy.NextOddPage })
            {
                return i;
            }
        }

        return -1;
    }

    private static CachedPageRecord RebaseCachedPageRecord(
        CachedPageRecord source,
        int pageDelta,
        int blockIndexDelta)
    {
        if (pageDelta == 0)
        {
            return blockIndexDelta == 0
                ? source
                : source with
                {
                    StartBlockIndex = source.StartBlockIndex + blockIndexDelta,
                    MaxReferencedBlockIndex = source.MaxReferencedBlockIndex + blockIndexDelta,
                };
        }

        var newPageIndex = source.Page.PageIndex + pageDelta;
        var newAnchors = source.Page.Anchors.IsEmpty
            ? source.Page.Anchors
            : [.. source.Page.Anchors.Select(a => a with { PageIndex = newPageIndex })];

        var newPage = source.Page with
        {
            PageIndex = newPageIndex,
            Anchors = newAnchors,
        };

        var newHitTargets = source.HitTargets.IsEmpty
            ? source.HitTargets
            : [.. source.HitTargets.Select(t => t with { PageIndex = newPageIndex })];

        return new CachedPageRecord(
            newPage,
            newHitTargets,
            source.Diagnostics,
            source.StartBlockIndex + blockIndexDelta,
            source.StartsAtCleanBlockBoundary,
            source.StartedByHardPageBreak,
            source.MaxReferencedBlockIndex + blockIndexDelta);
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

    private static ImmutableArray<FontProfileId> CollectParagraphMusicProfiles(FlowParagraph paragraph)
    {
        HashSet<FontProfileId>? ids = null;
        foreach (var inline in paragraph.Inlines)
        {
            switch (inline)
            {
                case NeumeCluster cluster:
                    ids ??= [];
                    ids.Add(cluster.MusicFontProfileId);
                    break;
                case MartyriaNode martyria:
                    ids ??= [];
                    ids.Add(martyria.MusicFontProfileId);
                    break;
            }
        }

        return ids is null ? ImmutableArray<FontProfileId>.Empty : [.. ids];
    }

    private static ImmutableArray<FontProfileId> CollectReferencedMusicProfiles(
        BookDocument document,
        PreparedBlock[] preparedBlocks)
    {
        var profileIds = new HashSet<FontProfileId>();
        foreach (var musicStyle in document.Styles.MusicStyles)
        {
            var resolvedMusic = document.Styles.ResolveMusicStyle(musicStyle.Id) ?? musicStyle;
            profileIds.Add(resolvedMusic.FontProfileId);
        }

        foreach (var prepared in preparedBlocks)
        {
            foreach (var profileId in prepared.ReferencedMusicProfiles)
            {
                profileIds.Add(profileId);
            }
        }

        var ordered = profileIds.ToArray();
        Array.Sort(ordered, static (a, b) => StringComparer.Ordinal.Compare(a.Value, b.Value));
        return [.. ordered];
    }

    private ResolvedResourceFingerprint CaptureResourceFingerprint(
        DocumentStyles styles,
        ImmutableArray<FontProfileId> orderedMusicProfileIds,
        string furnitureFontFamily,
        double furnitureFontSizePt,
        string? furnitureLanguage,
        bool hasTocBlocks,
        string tocFontFamily,
        double tocTitleFontSizePt,
        double tocEntryFontSizePt,
        CancellationToken cancellationToken)
    {
        var notationEntries = ImmutableArray.CreateBuilder<ResolvedNotationProfileEntry>(orderedMusicProfileIds.Length);
        foreach (var profileId in orderedMusicProfileIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resolved = _fontResolver.ResolveNotationProfile(profileId);
            notationEntries.Add(ResolvedNotationProfileEntry.From(resolved));
        }

        var textKeys = new HashSet<TextFontRequestKey>();
        foreach (var tsRaw in styles.TextStyles)
        {
            var ts = styles.ResolveTextStyle(tsRaw.Id) ?? tsRaw;
            textKeys.Add(new TextFontRequestKey(ts.FontFamily, ts.FontSizePt, ts.IsBold, ts.IsItalic, ts.Language));
        }

        textKeys.Add(new TextFontRequestKey(furnitureFontFamily, furnitureFontSizePt, false, false, furnitureLanguage));

        if (hasTocBlocks)
        {
            textKeys.Add(new TextFontRequestKey(tocFontFamily, tocTitleFontSizePt, true, false, furnitureLanguage));
            textKeys.Add(new TextFontRequestKey(tocFontFamily, tocEntryFontSizePt, true, false, furnitureLanguage));
            textKeys.Add(new TextFontRequestKey(tocFontFamily, tocEntryFontSizePt, false, false, furnitureLanguage));
        }

        if (styles.MusicStyles.Any(ms => (styles.ResolveMusicStyle(ms.Id) ?? ms).LyricsTextStyleId is null))
        {
            textKeys.Add(new TextFontRequestKey(
                DefaultLyricsFallbackFontFamily,
                DefaultLyricsFallbackFontSizePt,
                false,
                false,
                null));
        }

        var orderedTextKeys = textKeys.ToArray();
        Array.Sort(orderedTextKeys, TextFontRequestKey.Compare);

        var textEntries = ImmutableArray.CreateBuilder<ResolvedTextFontEntry>(orderedTextKeys.Length);
        foreach (var key in orderedTextKeys)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = _fontResolver.ResolveTextFont(key.FontFamily, key.FontSizePt, key.IsBold, key.IsItalic, key.Language);
            textEntries.Add(ResolvedTextFontEntry.From(key, result));
        }

        return new ResolvedResourceFingerprint(
            _fontResolver.LoadDiagnostics,
            notationEntries.MoveToImmutable(),
            textEntries.MoveToImmutable());
    }

    private static ImmutableDictionary<FontProfileId, string> CollectFontProfileVersions(
        ResolvedResourceFingerprint fingerprint)
    {
        var builder = ImmutableDictionary.CreateBuilder<FontProfileId, string>();
        foreach (var entry in fingerprint.NotationProfiles)
        {
            if (entry.Profile is { } profile)
            {
                builder[entry.RequestedProfileId] = profile.ProfileVersion;
            }
        }

        return builder.ToImmutable();
    }

    private static RectPt ComputePageContentBounds(
        PageSettings settings,
        int pageIndex,
        double effectiveTopMarginPt,
        double effectiveBottomMarginPt)
    {
        var isVerso = settings.MirrorMargins && (pageIndex % 2 == 1);
        var leftMargin = isVerso ? settings.OuterMarginPt : settings.InnerMarginPt;
        var contentWidth = settings.WidthPt - settings.InnerMarginPt - settings.OuterMarginPt;
        var contentHeight = settings.HeightPt - effectiveTopMarginPt - effectiveBottomMarginPt;
        return new RectPt(leftMargin, effectiveTopMarginPt, contentWidth, contentHeight);
    }

    private static Dictionary<int, string> BuildChapterTitleMap(ImmutableArray<DocumentBlock> blocks)
    {
        var map = new Dictionary<int, string>();
        for (var i = 0; i < blocks.Length; i++)
        {
            if (blocks[i] is ChapterBreakBlock cb && !string.IsNullOrWhiteSpace(cb.Title))
            {
                map[i] = cb.Title;
            }
        }

        return map;
    }

    private static string ResolveFurnitureTemplate(
        string template,
        DocumentMetadata metadata,
        int pageNumber,
        int totalPages,
        string chapterTitle)
    {
        var text = template
            .Replace("{page}", pageNumber.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("{pages}", totalPages.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("{title}", metadata.Title ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{subtitle}", metadata.Subtitle ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{author}", metadata.Author ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{composer}", metadata.Composer ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{chapter}", chapterTitle, StringComparison.OrdinalIgnoreCase);

        return text.Trim();
    }

    private Result<ImmutableArray<PageFurnitureElement>, Diagnostic> BuildPageFurniture(
        string headerText,
        string footerText,
        string pageNumberText,
        RectPt contentBounds,
        double pageHeightPt,
        bool isVerso,
        bool mirrorMargins,
        string fontFamily,
        double fontSizePt,
        string? language)
    {
        var builder = ImmutableArray.CreateBuilder<PageFurnitureElement>(3);

        if (headerText.Length > 0)
        {
            var headerAlign = mirrorMargins
                ? (isVerso ? ParagraphAlignment.Left : ParagraphAlignment.Right)
                : ParagraphAlignment.Center;
            var bandTop = FurnitureMinEdgeInsetPt;
            var bandBottom = Math.Max(bandTop + 1.0, contentBounds.Top - FurnitureMinContentGapPt);
            var elemResult = BuildFurnitureElement(
                PageFurnitureKind.Header,
                headerText,
                headerAlign,
                contentBounds,
                bandTop,
                bandBottom,
                fontFamily,
                fontSizePt,
                language);
            if (elemResult.IsFailure)
            {
                return Result.Fail<ImmutableArray<PageFurnitureElement>>(elemResult.Error);
            }

            builder.Add(elemResult.Value);
        }

        var footerBandTop = contentBounds.Bottom + FurnitureMinContentGapPt;
        var footerBandBottom = Math.Max(footerBandTop + 1.0, pageHeightPt - FurnitureMinEdgeInsetPt);

        if (footerText.Length > 0 && pageNumberText.Length > 0)
        {
            var footerAlign = mirrorMargins && isVerso ? ParagraphAlignment.Right : ParagraphAlignment.Left;
            var pageNumAlign = mirrorMargins && isVerso ? ParagraphAlignment.Left : ParagraphAlignment.Right;

            var footerRes = BuildFurnitureElement(
                PageFurnitureKind.Footer,
                footerText,
                footerAlign,
                contentBounds,
                footerBandTop,
                footerBandBottom,
                fontFamily,
                fontSizePt,
                language);
            if (footerRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<PageFurnitureElement>>(footerRes.Error);
            }

            var pageNumRes = BuildFurnitureElement(
                PageFurnitureKind.PageNumber,
                pageNumberText,
                pageNumAlign,
                contentBounds,
                footerBandTop,
                footerBandBottom,
                fontFamily,
                fontSizePt,
                language);
            if (pageNumRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<PageFurnitureElement>>(pageNumRes.Error);
            }

            builder.Add(footerRes.Value);
            builder.Add(pageNumRes.Value);
        }
        else if (footerText.Length > 0)
        {
            var footerAlign = mirrorMargins
                ? (isVerso ? ParagraphAlignment.Left : ParagraphAlignment.Right)
                : ParagraphAlignment.Center;
            var footerRes = BuildFurnitureElement(
                PageFurnitureKind.Footer,
                footerText,
                footerAlign,
                contentBounds,
                footerBandTop,
                footerBandBottom,
                fontFamily,
                fontSizePt,
                language);
            if (footerRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<PageFurnitureElement>>(footerRes.Error);
            }

            builder.Add(footerRes.Value);
        }
        else if (pageNumberText.Length > 0)
        {
            var pageNumAlign = mirrorMargins
                ? (isVerso ? ParagraphAlignment.Left : ParagraphAlignment.Right)
                : ParagraphAlignment.Center;
            var pageNumRes = BuildFurnitureElement(
                PageFurnitureKind.PageNumber,
                pageNumberText,
                pageNumAlign,
                contentBounds,
                footerBandTop,
                footerBandBottom,
                fontFamily,
                fontSizePt,
                language);
            if (pageNumRes.IsFailure)
            {
                return Result.Fail<ImmutableArray<PageFurnitureElement>>(pageNumRes.Error);
            }

            builder.Add(pageNumRes.Value);
        }

        return Result.Ok(builder.ToImmutable());
    }

    private Result<PageFurnitureElement, Diagnostic> BuildFurnitureElement(
        PageFurnitureKind kind,
        string text,
        ParagraphAlignment alignment,
        RectPt contentBounds,
        double bandTop,
        double bandBottom,
        string fontFamily,
        double fontSizePt,
        string? language)
    {
        var shapedResult = _lineEngine.ShapeFurnitureText(text, fontFamily, fontSizePt, language);
        if (shapedResult.IsFailure)
        {
            return Result.Fail<PageFurnitureElement>(shapedResult.Error);
        }

        var (shaped, fontRef) = shapedResult.Value;
        var textWidth = Math.Max(shaped.TotalAdvancePt, shaped.BoundingBoxPt.Width);
        var alignDx = ComputeHorizontalAlignmentOffset(alignment, contentBounds.Width, textWidth);
        var originX = contentBounds.Left + alignDx;

        var rawHeight = Math.Max(1.0, shaped.BoundingBoxPt.Height);
        var bandHeight = Math.Max(1.0, bandBottom - bandTop);
        var targetTop = bandTop + Math.Max(0.0, (bandHeight - rawHeight) * 0.5);
        var baselineY = targetTop - shaped.BoundingBoxPt.Top;

        var glyphs = ImmutableArray.CreateBuilder<DisplayGlyph>(shaped.Glyphs.Length);
        var penX = originX;
        foreach (var sg in shaped.Glyphs)
        {
            glyphs.Add(new DisplayGlyph(
                sg.GlyphId,
                new PointPt(penX + sg.OffsetXPt, baselineY + sg.OffsetYPt),
                sg.AdvanceXPt));
            penX += sg.AdvanceXPt;
        }

        var bounds = TranslateRect(shaped.BoundingBoxPt, originX, baselineY);
        var syntheticBlock = new BlockId($"__furniture_{kind}");
        var syntheticInline = new InlineId($"__furniture_{kind}");
        var run = new DisplayGlyphRun(
            syntheticBlock,
            syntheticInline,
            fontRef,
            FurnitureColorHex,
            new PointPt(originX, baselineY),
            glyphs.MoveToImmutable(),
            bounds);
        var line = new LineLayout(-1, bounds, baselineY, [run], syntheticBlock);

        return Result.Ok(new PageFurnitureElement(kind, text, bounds, line, alignment));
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
                LineIndex = pageLineIndex,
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

    private sealed class PageBuilder(
        int pageIndex,
        SizePt sizePt,
        RectPt contentBoundsPt,
        int startBlockIndex,
        bool startsAtCleanBlockBoundary,
        bool startedByHardPageBreak)
    {
        private int _maxReferencedBlockIndex = -1;

        public ImmutableArray<LineLayout>.Builder Lines { get; } = ImmutableArray.CreateBuilder<LineLayout>();

        public ImmutableArray<DisplayImageCommand>.Builder Images { get; } = ImmutableArray.CreateBuilder<DisplayImageCommand>();

        public ImmutableArray<LineFragment>.Builder Fragments { get; } = ImmutableArray.CreateBuilder<LineFragment>();

        public ImmutableArray<PageAnchor>.Builder Anchors { get; } = ImmutableArray.CreateBuilder<PageAnchor>();

        public ImmutableArray<HitTestTarget>.Builder HitTargets { get; } = ImmutableArray.CreateBuilder<HitTestTarget>();

        public ImmutableArray<Diagnostic>.Builder Diagnostics { get; } = ImmutableArray.CreateBuilder<Diagnostic>();

        public bool IsEmpty
            => Lines.Count == 0 && Images.Count == 0 && Fragments.Count == 0 && Anchors.Count == 0 && Diagnostics.Count == 0;

        public void NoteReferencedBlock(int blockIndex)
        {
            if (blockIndex > _maxReferencedBlockIndex)
            {
                _maxReferencedBlockIndex = blockIndex;
            }
        }

        public CachedPageRecord BuildRecord()
            => new(
                new PageLayout(
                    pageIndex,
                    sizePt,
                    Lines.ToImmutable(),
                    contentBoundsPt,
                    Images.ToImmutable(),
                    Fragments.ToImmutable(),
                    Anchors.ToImmutable()),
                HitTargets.ToImmutable(),
                Diagnostics.ToImmutable(),
                startBlockIndex,
                startsAtCleanBlockBoundary,
                startedByHardPageBreak,
                _maxReferencedBlockIndex);
    }

    private sealed record IncrementalPlan(int PrefixLen, int SuffixLen);

    private sealed record PreparedTocLine(
        LineLayout Line,
        RectPt TitleBoundsPt,
        RectPt? PageNumberBoundsPt);

    private sealed record PreparedTocEntry(
        BlockId TargetBlockId,
        int HeadingLevel,
        string Title,
        int TargetPageNumber,
        ImmutableArray<PreparedTocLine> Lines,
        double TotalHeightPt);

    private sealed record PreparedToc(
        TocBlock Block,
        LineLayout TitleLine,
        ImmutableArray<PreparedTocEntry> Entries,
        double ReservedNumberColumnWidthPt,
        ImmutableArray<Diagnostic> Diagnostics);

    private sealed record CachedPageRecord(
        PageLayout Page,
        ImmutableArray<HitTestTarget> HitTargets,
        ImmutableArray<Diagnostic> Diagnostics,
        int StartBlockIndex,
        bool StartsAtCleanBlockBoundary,
        bool StartedByHardPageBreak,
        int MaxReferencedBlockIndex);

    private sealed record FurnitureCacheKey(
        string HeaderText,
        string FooterText,
        string PageNumberText,
        RectPt ContentBoundsPt,
        double PageHeightPt,
        bool IsVerso,
        bool MirrorMargins,
        string FontFamily,
        double FontSizePt,
        string ColorHex);

    private sealed record CachedLayoutState(
        DocumentId DocumentId,
        DocumentRevision Revision,
        PageSettings PageSettings,
        DocumentStyles Styles,
        ImmutableArray<AssetReference> Assets,
        ResolvedResourceFingerprint ResourceFingerprint,
        ImmutableArray<FontProfileId> ReferencedMusicProfiles,
        ImmutableArray<DocumentBlock> Blocks,
        ImmutableArray<PreparedBlock> PreparedBlocks,
        ImmutableArray<CachedPageRecord> Pages,
        ImmutableDictionary<int, int> CleanPageByStartBlockIndex,
        ImmutableDictionary<FurnitureCacheKey, ImmutableArray<PageFurnitureElement>> FurnitureCache);

    private sealed record PreparedBlock(
        DocumentBlock Block,
        ParagraphAlignment Alignment,
        double SpaceBeforePt,
        double SpaceAfterPt,
        bool KeepWithNext,
        int? HeadingLevel,
        ImmutableArray<Diagnostic> Diagnostics,
        ImmutableArray<FontProfileId> ReferencedMusicProfiles,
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

    private readonly record struct TextFontRequestKey(
        string FontFamily,
        double FontSizePt,
        bool IsBold,
        bool IsItalic,
        string? Language)
    {
        public static int Compare(TextFontRequestKey a, TextFontRequestKey b)
        {
            var cmp = StringComparer.Ordinal.Compare(a.FontFamily, b.FontFamily);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = a.FontSizePt.CompareTo(b.FontSizePt);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = a.IsBold.CompareTo(b.IsBold);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = a.IsItalic.CompareTo(b.IsItalic);
            if (cmp != 0)
            {
                return cmp;
            }

            return StringComparer.Ordinal.Compare(a.Language, b.Language);
        }
    }

    private static ImmutableArray<T> NormalizeArray<T>(ImmutableArray<T> array)
        => array.IsDefault ? ImmutableArray<T>.Empty : array;

    private static bool ArraySequenceEqual<T>(ImmutableArray<T> left, ImmutableArray<T> right)
    {
        if (left.IsDefaultOrEmpty && right.IsDefaultOrEmpty)
        {
            return true;
        }

        if (left.Length != right.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < left.Length; i++)
        {
            if (!comparer.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static int ArrayHashCode<T>(ImmutableArray<T> array)
    {
        if (array.IsDefaultOrEmpty)
        {
            return 0;
        }

        var hash = new HashCode();
        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < array.Length; i++)
        {
            hash.Add(array[i], comparer);
        }

        return hash.ToHashCode();
    }

    private sealed record ResolvedSubFontEntry(
        SubFontDescriptor Descriptor,
        bool IsLoaded,
        HashVerificationStatus HashStatus,
        FontIdentity? ActualIdentity,
        ImmutableArray<Diagnostic> Diagnostics)
    {
        public static ResolvedSubFontEntry From(ResolvedSubFont subFont)
            => new(
                subFont.Descriptor,
                subFont.IsLoaded,
                subFont.HashStatus,
                subFont.ActualIdentity,
                NormalizeArray(subFont.Diagnostics));

        public bool Equals(ResolvedSubFontEntry? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Equals(Descriptor, other.Descriptor)
                && IsLoaded == other.IsLoaded
                && HashStatus == other.HashStatus
                && Equals(ActualIdentity, other.ActualIdentity)
                && ArraySequenceEqual(Diagnostics, other.Diagnostics);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Descriptor);
            hash.Add(IsLoaded);
            hash.Add(HashStatus);
            hash.Add(ActualIdentity);
            hash.Add(ArrayHashCode(Diagnostics));
            return hash.ToHashCode();
        }
    }

    private sealed record ResolvedNotationProfileEntry(
        FontProfileId RequestedProfileId,
        NotationFontProfile? Profile,
        bool IsFallback,
        NotationFallbackMode FallbackMode,
        CompositionStrategy? EffectiveCompositionStrategy,
        ImmutableArray<ResolvedSubFontEntry> SubFonts,
        ImmutableArray<Diagnostic> Diagnostics)
    {
        public static ResolvedNotationProfileEntry From(ResolvedNotationProfile resolved)
            => new(
                resolved.RequestedProfileId,
                resolved.Profile,
                resolved.IsFallback,
                resolved.FallbackMode,
                resolved.EffectiveCompositionStrategy,
                resolved.SubFonts.IsDefaultOrEmpty
                    ? ImmutableArray<ResolvedSubFontEntry>.Empty
                    : [.. resolved.SubFonts.Select(ResolvedSubFontEntry.From)],
                NormalizeArray(resolved.Diagnostics));

        public bool Equals(ResolvedNotationProfileEntry? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return RequestedProfileId == other.RequestedProfileId
                && Equals(Profile, other.Profile)
                && IsFallback == other.IsFallback
                && FallbackMode == other.FallbackMode
                && EffectiveCompositionStrategy == other.EffectiveCompositionStrategy
                && ArraySequenceEqual(SubFonts, other.SubFonts)
                && ArraySequenceEqual(Diagnostics, other.Diagnostics);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(RequestedProfileId);
            hash.Add(Profile);
            hash.Add(IsFallback);
            hash.Add(FallbackMode);
            hash.Add(EffectiveCompositionStrategy);
            hash.Add(ArrayHashCode(SubFonts));
            hash.Add(ArrayHashCode(Diagnostics));
            return hash.ToHashCode();
        }
    }

    private sealed record ResolvedTextFontEntry(
        TextFontRequestKey RequestKey,
        bool IsSuccess,
        ResolvedFontRef? EffectiveFont,
        FontIdentity? Identity,
        bool IsFallback,
        ImmutableArray<Diagnostic> Diagnostics,
        Diagnostic? Error)
    {
        public static ResolvedTextFontEntry From(
            TextFontRequestKey key,
            Result<ResolvedTextFont, Diagnostic> result)
            => result.IsSuccess
                ? new(
                    key,
                    true,
                    result.Value.EffectiveFont,
                    result.Value.Identity,
                    result.Value.IsFallback,
                    NormalizeArray(result.Value.Diagnostics),
                    null)
                : new(
                    key,
                    false,
                    null,
                    null,
                    false,
                    ImmutableArray<Diagnostic>.Empty,
                    result.Error);

        public bool Equals(ResolvedTextFontEntry? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return RequestKey == other.RequestKey
                && IsSuccess == other.IsSuccess
                && Equals(EffectiveFont, other.EffectiveFont)
                && Equals(Identity, other.Identity)
                && IsFallback == other.IsFallback
                && ArraySequenceEqual(Diagnostics, other.Diagnostics)
                && Equals(Error, other.Error);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(RequestKey);
            hash.Add(IsSuccess);
            hash.Add(EffectiveFont);
            hash.Add(Identity);
            hash.Add(IsFallback);
            hash.Add(ArrayHashCode(Diagnostics));
            hash.Add(Error);
            return hash.ToHashCode();
        }
    }

    private sealed record ResolvedResourceFingerprint(
        ImmutableArray<Diagnostic> LoadDiagnostics,
        ImmutableArray<ResolvedNotationProfileEntry> NotationProfiles,
        ImmutableArray<ResolvedTextFontEntry> TextFonts)
    {
        public bool Equals(ResolvedResourceFingerprint? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return ArraySequenceEqual(LoadDiagnostics, other.LoadDiagnostics)
                && ArraySequenceEqual(NotationProfiles, other.NotationProfiles)
                && ArraySequenceEqual(TextFonts, other.TextFonts);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(ArrayHashCode(LoadDiagnostics));
            hash.Add(ArrayHashCode(NotationProfiles));
            hash.Add(ArrayHashCode(TextFonts));
            return hash.ToHashCode();
        }
    }
}
