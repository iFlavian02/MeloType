using ByzWrite.Application.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Selection;

/// <summary>
/// Deterministic, pure coordinate mapper translating viewport rectangles into canonical
/// PDF user-space boxes, EXIF-oriented/raw image regions, and clipped integer crop pixels.
/// Handles zoom, display render scale, PDF CropBox offsets, intrinsic/view rotations, and explicit rounding.
/// </summary>
public static class SourceSelectionCoordinateMapper
{
    public const double DipPerPt = ViewportMappingContext.DipPerPt;
    private const double RoundingEpsilon = 1e-7;
    private const double ClipEpsilon = 1e-9;

    public static Result<SelectionRectD, Diagnostic> PhysicalViewportRectToDip(
        SelectionRectD physicalRectPx,
        double renderScale)
    {
        if (physicalRectPx is null || !physicalRectPx.IsFinite)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Selection rectangle coordinates must be finite.");
        }

        if (!double.IsFinite(renderScale) || renderScale <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Render scale ({renderScale}) must be a finite positive number.");
        }

        var normalized = physicalRectPx.Normalized();
        return Result.Ok(new SelectionRectD(
            normalized.X / renderScale,
            normalized.Y / renderScale,
            normalized.Width / renderScale,
            normalized.Height / renderScale));
    }

    public static Result<PixelCropRect, Diagnostic> RoundAndClipPixels(
        SelectionRectD fractionalPixels,
        int pixelWidth,
        int pixelHeight,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        if (fractionalPixels is null || !fractionalPixels.IsFinite)
        {
            return Result.Fail<PixelCropRect>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Fractional pixel rectangle coordinates must be finite.");
        }

        if (pixelWidth <= 0 || pixelHeight <= 0)
        {
            return Result.Fail<PixelCropRect>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Target pixel dimensions ({pixelWidth}x{pixelHeight}) must be positive.");
        }

        if (!Enum.IsDefined(roundingPolicy))
        {
            return Result.Fail<PixelCropRect>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Unsupported pixel rounding policy: {roundingPolicy}.");
        }

        var normalized = fractionalPixels.Normalized();
        if (normalized.Width <= 0.0 || normalized.Height <= 0.0)
        {
            return Result.Fail<PixelCropRect>(
                DiagnosticCodes.SelectionEmpty,
                "Selection rectangle has zero width or height.");
        }

        int x0;
        int y0;
        int x1;
        int y1;

        switch (roundingPolicy)
        {
            case PixelRoundingPolicy.Outward:
                x0 = (int)Math.Floor(normalized.Left + RoundingEpsilon);
                y0 = (int)Math.Floor(normalized.Top + RoundingEpsilon);
                x1 = (int)Math.Ceiling(normalized.Right - RoundingEpsilon);
                y1 = (int)Math.Ceiling(normalized.Bottom - RoundingEpsilon);
                break;

            case PixelRoundingPolicy.Nearest:
                x0 = (int)Math.Round(normalized.Left, MidpointRounding.AwayFromZero);
                y0 = (int)Math.Round(normalized.Top, MidpointRounding.AwayFromZero);
                x1 = (int)Math.Round(normalized.Right, MidpointRounding.AwayFromZero);
                y1 = (int)Math.Round(normalized.Bottom, MidpointRounding.AwayFromZero);
                break;

            case PixelRoundingPolicy.Inward:
                x0 = (int)Math.Ceiling(normalized.Left - RoundingEpsilon);
                y0 = (int)Math.Ceiling(normalized.Top - RoundingEpsilon);
                x1 = (int)Math.Floor(normalized.Right + RoundingEpsilon);
                y1 = (int)Math.Floor(normalized.Bottom + RoundingEpsilon);
                break;

            default:
                return Result.Fail<PixelCropRect>(
                    DiagnosticCodes.SelectionInvalidGeometry,
                    $"Unsupported pixel rounding policy: {roundingPolicy}.");
        }

        x0 = Math.Clamp(x0, 0, pixelWidth);
        y0 = Math.Clamp(y0, 0, pixelHeight);
        x1 = Math.Clamp(x1, 0, pixelWidth);
        y1 = Math.Clamp(y1, 0, pixelHeight);

        if (x1 <= x0 || y1 <= y0)
        {
            return Result.Fail<PixelCropRect>(
                DiagnosticCodes.SelectionEmpty,
                "Selection collapses to an empty pixel region after rounding and clipping.");
        }

        return Result.Ok(new PixelCropRect(x0, y0, x1 - x0, y1 - y0));
    }

    public static Result<PdfSelectionMapping, Diagnostic> MapPdfPhysicalViewportSelection(
        SelectionRectD physicalViewportRectPx,
        PdfPageMetrics pageMetrics,
        ViewportMappingContext viewportContext,
        int viewRotationDegrees = 0,
        int targetDpi = 144,
        int? targetViewRotationDegrees = null,
        int? targetPixelWidth = null,
        int? targetPixelHeight = null)
    {
        ArgumentNullException.ThrowIfNull(viewportContext);

        var dipResult = PhysicalViewportRectToDip(physicalViewportRectPx, viewportContext.RenderScale);
        if (dipResult.IsFailure)
        {
            return Result.Fail<PdfSelectionMapping>(dipResult.Error);
        }

        return MapPdfViewportSelection(
            dipResult.Value,
            pageMetrics,
            viewportContext,
            viewRotationDegrees,
            targetDpi,
            targetViewRotationDegrees,
            targetPixelWidth,
            targetPixelHeight);
    }

    public static Result<PdfSelectionMapping, Diagnostic> MapPdfViewportSelection(
        SelectionRectD viewportRectDip,
        PdfPageMetrics pageMetrics,
        ViewportMappingContext viewportContext,
        int viewRotationDegrees = 0,
        int targetDpi = 144,
        int? targetViewRotationDegrees = null,
        int? targetPixelWidth = null,
        int? targetPixelHeight = null)
    {
        if (viewportRectDip is null || !viewportRectDip.IsFinite)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Viewport selection rectangle coordinates must be finite.");
        }

        if (pageMetrics is null)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page metrics are required for selection mapping.");
        }

        if (viewportContext is null)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Viewport mapping context is required for selection mapping.");
        }

        if (viewRotationDegrees % 90 != 0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"View rotation ({viewRotationDegrees}) must be a multiple of 90 degrees.");
        }

        var effectiveTargetViewRotRaw = targetViewRotationDegrees ?? viewRotationDegrees;
        if (effectiveTargetViewRotRaw % 90 != 0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Target view rotation ({effectiveTargetViewRotRaw}) must be a multiple of 90 degrees.");
        }

        if (targetDpi <= 0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Target DPI ({targetDpi}) must be positive.");
        }

        if ((targetPixelWidth is { } tw && tw <= 0) || (targetPixelHeight is { } th && th <= 0))
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Explicit target pixel dimensions must be positive.");
        }

        var effectiveCrop = pageMetrics.EffectiveCropBoxPt;
        if (effectiveCrop.WidthPt <= 0.0 || effectiveCrop.HeightPt <= 0.0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page CropBox has zero or negative dimensions.");
        }

        var normalizedInput = viewportRectDip.Normalized();
        if (normalizedInput.Width <= 0.0 || normalizedInput.Height <= 0.0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionEmpty,
                "Selection rectangle has zero width or height.");
        }

        var bounds = viewportContext.ContentBoundsDip;
        if (!TryClipRect(normalizedInput, bounds, out var clippedViewport, out var wasClipped))
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionOutOfBounds,
                "Selection rectangle lies outside the displayed PDF page bounds.");
        }

        var normalizedViewRot = NormalizeRightAngle(viewRotationDegrees);
        var normalizedTargetViewRot = NormalizeRightAngle(effectiveTargetViewRotRaw);
        var intrinsicRot = NormalizeRightAngle(pageMetrics.IntrinsicRotationDegrees);
        var effectiveRot = pageMetrics.GetEffectiveRotationDegrees(normalizedViewRot);
        var (viewedWidthPt, viewedHeightPt) = pageMetrics.GetViewedSizePt(normalizedViewRot);

        var viewedPageRectPt = new SelectionRectD(
            ((clippedViewport.X - bounds.X) / bounds.Width) * viewedWidthPt,
            ((clippedViewport.Y - bounds.Y) / bounds.Height) * viewedHeightPt,
            (clippedViewport.Width / bounds.Width) * viewedWidthPt,
            (clippedViewport.Height / bounds.Height) * viewedHeightPt);

        var cropBoxLocalRectPt = RotateRectInverseClockwise(
            viewedPageRectPt,
            effectiveCrop.WidthPt,
            effectiveCrop.HeightPt,
            effectiveRot);

        var intrinsicDisplayedRectPt = RotateRectForwardClockwise(
            cropBoxLocalRectPt,
            effectiveCrop.WidthPt,
            effectiveCrop.HeightPt,
            intrinsicRot);

        var pageBoxPt = CropBoxLocalToPdfBoxPt(cropBoxLocalRectPt, effectiveCrop);
        if (pageBoxPt.WidthPt <= 0.0 || pageBoxPt.HeightPt <= 0.0)
        {
            return Result.Fail<PdfSelectionMapping>(
                DiagnosticCodes.SelectionEmpty,
                "Selection mapped to an empty PDF page region.");
        }

        var projectionResult = MapPdfPageBoxToCropPixels(
            pageBoxPt,
            pageMetrics,
            targetDpi,
            normalizedTargetViewRot,
            targetPixelWidth,
            targetPixelHeight,
            viewportContext.RoundingPolicy);

        if (projectionResult.IsFailure)
        {
            return Result.Fail<PdfSelectionMapping>(projectionResult.Error);
        }

        return Result.Ok(new PdfSelectionMapping(
            pageMetrics.PageIndex,
            pageMetrics,
            normalizedViewRot,
            effectiveRot,
            viewportContext.ZoomFactor,
            viewportContext.RenderScale,
            normalizedInput,
            clippedViewport,
            bounds,
            wasClipped,
            viewedPageRectPt,
            intrinsicDisplayedRectPt,
            cropBoxLocalRectPt,
            pageBoxPt,
            projectionResult.Value));
    }

    public static Result<PdfPixelProjection, Diagnostic> MapPdfPageBoxToCropPixels(
        PdfBoxPt pageBoxPt,
        PdfPageMetrics pageMetrics,
        int targetDpi,
        int targetViewRotationDegrees = 0,
        int? targetPixelWidth = null,
        int? targetPixelHeight = null,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        if (pageBoxPt is null ||
            !double.IsFinite(pageBoxPt.LeftPt) ||
            !double.IsFinite(pageBoxPt.BottomPt) ||
            !double.IsFinite(pageBoxPt.RightPt) ||
            !double.IsFinite(pageBoxPt.TopPt))
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page selection box coordinates must be finite.");
        }

        if (pageMetrics is null)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page metrics are required.");
        }

        if (targetDpi <= 0)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Target DPI ({targetDpi}) must be positive.");
        }

        if (targetViewRotationDegrees % 90 != 0)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Target view rotation ({targetViewRotationDegrees}) must be a multiple of 90 degrees.");
        }

        if ((targetPixelWidth is { } tw && tw <= 0) || (targetPixelHeight is { } th && th <= 0))
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Explicit target pixel dimensions must be positive.");
        }

        var effectiveCrop = pageMetrics.EffectiveCropBoxPt;
        if (effectiveCrop.WidthPt <= 0.0 || effectiveCrop.HeightPt <= 0.0)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page CropBox has zero or negative dimensions.");
        }

        var normalizedBox = pageBoxPt.Normalized();
        if (normalizedBox.WidthPt <= 0.0 || normalizedBox.HeightPt <= 0.0)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionEmpty,
                "PDF page selection box has zero width or height.");
        }

        var clippedBox = normalizedBox.Intersect(effectiveCrop);
        if (clippedBox.WidthPt <= 0.0 || clippedBox.HeightPt <= 0.0)
        {
            return Result.Fail<PdfPixelProjection>(
                DiagnosticCodes.SelectionOutOfBounds,
                "PDF page selection box lies outside the page CropBox.");
        }

        var normalizedTargetViewRot = NormalizeRightAngle(targetViewRotationDegrees);
        var effectiveRot = pageMetrics.GetEffectiveRotationDegrees(normalizedTargetViewRot);
        var (viewedWidthPt, viewedHeightPt) = pageMetrics.GetViewedSizePt(normalizedTargetViewRot);

        var cropBoxLocalRectPt = PdfBoxPtToCropBoxLocal(clippedBox, effectiveCrop);
        var targetViewedRectPt = RotateRectForwardClockwise(
            cropBoxLocalRectPt,
            effectiveCrop.WidthPt,
            effectiveCrop.HeightPt,
            effectiveRot);

        var (expectedPxW, expectedPxH) = pageMetrics.GetExpectedPixelSize(targetDpi, normalizedTargetViewRot);
        var pixelWidth = targetPixelWidth ?? expectedPxW;
        var pixelHeight = targetPixelHeight ?? expectedPxH;

        var fractionalCropPixels = new SelectionRectD(
            (targetViewedRectPt.X / viewedWidthPt) * pixelWidth,
            (targetViewedRectPt.Y / viewedHeightPt) * pixelHeight,
            (targetViewedRectPt.Width / viewedWidthPt) * pixelWidth,
            (targetViewedRectPt.Height / viewedHeightPt) * pixelHeight);

        var roundedResult = RoundAndClipPixels(fractionalCropPixels, pixelWidth, pixelHeight, roundingPolicy);
        if (roundedResult.IsFailure)
        {
            return Result.Fail<PdfPixelProjection>(roundedResult.Error);
        }

        return Result.Ok(new PdfPixelProjection(
            targetDpi,
            normalizedTargetViewRot,
            effectiveRot,
            pixelWidth,
            pixelHeight,
            targetViewedRectPt,
            fractionalCropPixels,
            roundedResult.Value,
            roundingPolicy));
    }

    public static Result<SelectionRectD, Diagnostic> MapPdfPageBoxToViewportDip(
        PdfBoxPt pageBoxPt,
        PdfPageMetrics pageMetrics,
        int viewRotationDegrees,
        ViewportMappingContext viewportContext)
    {
        if (pageBoxPt is null ||
            !double.IsFinite(pageBoxPt.LeftPt) ||
            !double.IsFinite(pageBoxPt.BottomPt) ||
            !double.IsFinite(pageBoxPt.RightPt) ||
            !double.IsFinite(pageBoxPt.TopPt))
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page selection box coordinates must be finite.");
        }

        if (pageMetrics is null || viewportContext is null)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page metrics and viewport context are required.");
        }

        if (viewRotationDegrees % 90 != 0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"View rotation ({viewRotationDegrees}) must be a multiple of 90 degrees.");
        }

        var effectiveCrop = pageMetrics.EffectiveCropBoxPt;
        if (effectiveCrop.WidthPt <= 0.0 || effectiveCrop.HeightPt <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "PDF page CropBox has zero or negative dimensions.");
        }

        var normalizedBox = pageBoxPt.Normalized();
        if (normalizedBox.WidthPt <= 0.0 || normalizedBox.HeightPt <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionEmpty,
                "PDF page selection box has zero width or height.");
        }

        var clippedBox = normalizedBox.Intersect(effectiveCrop);
        if (clippedBox.WidthPt <= 0.0 || clippedBox.HeightPt <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionOutOfBounds,
                "PDF page selection box lies outside the page CropBox.");
        }

        var normalizedViewRot = NormalizeRightAngle(viewRotationDegrees);
        var effectiveRot = pageMetrics.GetEffectiveRotationDegrees(normalizedViewRot);
        var (viewedWidthPt, viewedHeightPt) = pageMetrics.GetViewedSizePt(normalizedViewRot);

        var cropBoxLocalRectPt = PdfBoxPtToCropBoxLocal(clippedBox, effectiveCrop);
        var viewedRectPt = RotateRectForwardClockwise(
            cropBoxLocalRectPt,
            effectiveCrop.WidthPt,
            effectiveCrop.HeightPt,
            effectiveRot);

        var bounds = viewportContext.ContentBoundsDip;
        return Result.Ok(new SelectionRectD(
            bounds.X + ((viewedRectPt.X / viewedWidthPt) * bounds.Width),
            bounds.Y + ((viewedRectPt.Y / viewedHeightPt) * bounds.Height),
            (viewedRectPt.Width / viewedWidthPt) * bounds.Width,
            (viewedRectPt.Height / viewedHeightPt) * bounds.Height));
    }

    public static Result<ImageSelectionMapping, Diagnostic> MapImagePhysicalViewportSelection(
        SelectionRectD physicalViewportRectPx,
        int rawPixelWidth,
        int rawPixelHeight,
        ImageSourceTransform transform,
        ViewportMappingContext viewportContext)
    {
        ArgumentNullException.ThrowIfNull(viewportContext);

        var dipResult = PhysicalViewportRectToDip(physicalViewportRectPx, viewportContext.RenderScale);
        if (dipResult.IsFailure)
        {
            return Result.Fail<ImageSelectionMapping>(dipResult.Error);
        }

        return MapImageViewportSelection(
            dipResult.Value,
            rawPixelWidth,
            rawPixelHeight,
            transform,
            viewportContext);
    }

    public static Result<ImageSelectionMapping, Diagnostic> MapImageViewportSelection(
        SelectionRectD viewportRectDip,
        int rawPixelWidth,
        int rawPixelHeight,
        ImageSourceTransform transform,
        ViewportMappingContext viewportContext)
    {
        if (viewportRectDip is null || !viewportRectDip.IsFinite)
        {
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Viewport selection rectangle coordinates must be finite.");
        }

        if (rawPixelWidth <= 0 || rawPixelHeight <= 0)
        {
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                $"Raw image dimensions ({rawPixelWidth}x{rawPixelHeight}) must be positive.");
        }

        if (transform is null || viewportContext is null)
        {
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Image transform and viewport mapping context are required.");
        }

        var normalizedInput = viewportRectDip.Normalized();
        if (normalizedInput.Width <= 0.0 || normalizedInput.Height <= 0.0)
        {
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionEmpty,
                "Selection rectangle has zero width or height.");
        }

        var bounds = viewportContext.ContentBoundsDip;
        if (!TryClipRect(normalizedInput, bounds, out var clippedViewport, out var wasClipped))
        {
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionOutOfBounds,
                "Selection rectangle lies outside the displayed image bounds.");
        }

        var (exifW, exifH) = transform.GetExifOrientedSize(rawPixelWidth, rawPixelHeight);
        var (dispW, dispH) = transform.GetDisplayedSize(rawPixelWidth, rawPixelHeight);

        var fractionalDisplayed = new SelectionRectD(
            ((clippedViewport.X - bounds.X) / bounds.Width) * dispW,
            ((clippedViewport.Y - bounds.Y) / bounds.Height) * dispH,
            (clippedViewport.Width / bounds.Width) * dispW,
            (clippedViewport.Height / bounds.Height) * dispH);

        var fractionalExif = RotateRectInverseClockwise(
            fractionalDisplayed,
            exifW,
            exifH,
            transform.ViewRotationDegrees);

        var rawCorner1 = transform.MapDisplayedPointToRaw(
            fractionalDisplayed.Left,
            fractionalDisplayed.Top,
            rawPixelWidth,
            rawPixelHeight);
        var rawCorner2 = transform.MapDisplayedPointToRaw(
            fractionalDisplayed.Right,
            fractionalDisplayed.Bottom,
            rawPixelWidth,
            rawPixelHeight);
        var fractionalRaw = ClampRect(
            SelectionRectD.FromCorners(rawCorner1.X, rawCorner1.Y, rawCorner2.X, rawCorner2.Y),
            rawPixelWidth,
            rawPixelHeight);

        var displayedCropResult = RoundAndClipPixels(fractionalDisplayed, dispW, dispH, viewportContext.RoundingPolicy);
        if (displayedCropResult.IsFailure)
        {
            return Result.Fail<ImageSelectionMapping>(displayedCropResult.Error);
        }

        var exifCropResult = RoundAndClipPixels(fractionalExif, exifW, exifH, viewportContext.RoundingPolicy);
        if (exifCropResult.IsFailure)
        {
            return Result.Fail<ImageSelectionMapping>(exifCropResult.Error);
        }

        var rawCropResult = RoundAndClipPixels(fractionalRaw, rawPixelWidth, rawPixelHeight, viewportContext.RoundingPolicy);
        if (rawCropResult.IsFailure)
        {
            return Result.Fail<ImageSelectionMapping>(rawCropResult.Error);
        }

        return Result.Ok(new ImageSelectionMapping(
            rawPixelWidth,
            rawPixelHeight,
            exifW,
            exifH,
            dispW,
            dispH,
            transform,
            viewportContext.ZoomFactor,
            viewportContext.RenderScale,
            normalizedInput,
            clippedViewport,
            bounds,
            wasClipped,
            fractionalDisplayed,
            displayedCropResult.Value,
            fractionalExif,
            exifCropResult.Value,
            fractionalRaw,
            rawCropResult.Value,
            viewportContext.RoundingPolicy));
    }

    public static Result<SelectionRectD, Diagnostic> MapImageExifRectToViewportDip(
        SelectionRectD exifOrientedRectPx,
        int rawPixelWidth,
        int rawPixelHeight,
        ImageSourceTransform transform,
        ViewportMappingContext viewportContext)
    {
        if (exifOrientedRectPx is null || !exifOrientedRectPx.IsFinite)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "EXIF-oriented image selection rectangle coordinates must be finite.");
        }

        if (rawPixelWidth <= 0 || rawPixelHeight <= 0 || transform is null || viewportContext is null)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Valid raw image dimensions, transform, and viewport context are required.");
        }

        var (exifW, exifH) = transform.GetExifOrientedSize(rawPixelWidth, rawPixelHeight);
        var (dispW, dispH) = transform.GetDisplayedSize(rawPixelWidth, rawPixelHeight);
        var exifBounds = new SelectionRectD(0.0, 0.0, exifW, exifH);

        var normalized = exifOrientedRectPx.Normalized();
        if (normalized.Width <= 0.0 || normalized.Height <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionEmpty,
                "Image selection rectangle has zero width or height.");
        }

        if (!TryClipRect(normalized, exifBounds, out var clippedExif, out _))
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionOutOfBounds,
                "Image selection rectangle lies outside the image bounds.");
        }

        var displayedRect = RotateRectForwardClockwise(
            clippedExif,
            exifW,
            exifH,
            transform.ViewRotationDegrees);

        var bounds = viewportContext.ContentBoundsDip;
        return Result.Ok(new SelectionRectD(
            bounds.X + ((displayedRect.X / dispW) * bounds.Width),
            bounds.Y + ((displayedRect.Y / dispH) * bounds.Height),
            (displayedRect.Width / dispW) * bounds.Width,
            (displayedRect.Height / dispH) * bounds.Height));
    }

    public static Result<SelectionRectD, Diagnostic> MapImageRawRectToViewportDip(
        SelectionRectD rawRectPx,
        int rawPixelWidth,
        int rawPixelHeight,
        ImageSourceTransform transform,
        ViewportMappingContext viewportContext)
    {
        if (rawRectPx is null || !rawRectPx.IsFinite)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Raw image selection rectangle coordinates must be finite.");
        }

        if (rawPixelWidth <= 0 || rawPixelHeight <= 0 || transform is null || viewportContext is null)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "Valid raw image dimensions, transform, and viewport context are required.");
        }

        var rawBounds = new SelectionRectD(0.0, 0.0, rawPixelWidth, rawPixelHeight);
        var normalized = rawRectPx.Normalized();
        if (normalized.Width <= 0.0 || normalized.Height <= 0.0)
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionEmpty,
                "Raw image selection rectangle has zero width or height.");
        }

        if (!TryClipRect(normalized, rawBounds, out var clippedRaw, out _))
        {
            return Result.Fail<SelectionRectD>(
                DiagnosticCodes.SelectionOutOfBounds,
                "Raw image selection rectangle lies outside the image bounds.");
        }

        var (dispW, dispH) = transform.GetDisplayedSize(rawPixelWidth, rawPixelHeight);
        var d1 = transform.MapRawPointToDisplayed(clippedRaw.Left, clippedRaw.Top, rawPixelWidth, rawPixelHeight);
        var d2 = transform.MapRawPointToDisplayed(clippedRaw.Right, clippedRaw.Bottom, rawPixelWidth, rawPixelHeight);
        var displayedRect = ClampRect(
            SelectionRectD.FromCorners(d1.X, d1.Y, d2.X, d2.Y),
            dispW,
            dispH);

        var bounds = viewportContext.ContentBoundsDip;
        return Result.Ok(new SelectionRectD(
            bounds.X + ((displayedRect.X / dispW) * bounds.Width),
            bounds.Y + ((displayedRect.Y / dispH) * bounds.Height),
            (displayedRect.Width / dispW) * bounds.Width,
            (displayedRect.Height / dispH) * bounds.Height));
    }

    private static SelectionRectD PdfBoxPtToCropBoxLocal(PdfBoxPt pdfBox, PdfBoxPt effectiveCrop)
        => new(
            pdfBox.LeftPt - effectiveCrop.LeftPt,
            effectiveCrop.TopPt - pdfBox.TopPt,
            pdfBox.WidthPt,
            pdfBox.HeightPt);

    private static PdfBoxPt CropBoxLocalToPdfBoxPt(SelectionRectD localRect, PdfBoxPt effectiveCrop)
    {
        var leftPt = effectiveCrop.LeftPt + localRect.Left;
        var rightPt = effectiveCrop.LeftPt + localRect.Right;
        var bottomPt = effectiveCrop.TopPt - localRect.Bottom;
        var topPt = effectiveCrop.TopPt - localRect.Top;
        return new PdfBoxPt(leftPt, bottomPt, rightPt, topPt).Intersect(effectiveCrop);
    }

    private static SelectionRectD RotateRectForwardClockwise(
        SelectionRectD rect,
        double unrotatedWidth,
        double unrotatedHeight,
        int rotationDegrees)
    {
        var rot = NormalizeRightAngle(rotationDegrees);
        var (destW, destH) = rot is 90 or 270
            ? (unrotatedHeight, unrotatedWidth)
            : (unrotatedWidth, unrotatedHeight);

        var p1 = RotatePointForwardClockwise(rect.Left, rect.Top, unrotatedWidth, unrotatedHeight, rot);
        var p2 = RotatePointForwardClockwise(rect.Right, rect.Bottom, unrotatedWidth, unrotatedHeight, rot);
        return ClampRect(SelectionRectD.FromCorners(p1.X, p1.Y, p2.X, p2.Y), destW, destH);
    }

    private static SelectionRectD RotateRectInverseClockwise(
        SelectionRectD rect,
        double unrotatedWidth,
        double unrotatedHeight,
        int rotationDegrees)
    {
        var rot = NormalizeRightAngle(rotationDegrees);
        var p1 = RotatePointInverseClockwise(rect.Left, rect.Top, unrotatedWidth, unrotatedHeight, rot);
        var p2 = RotatePointInverseClockwise(rect.Right, rect.Bottom, unrotatedWidth, unrotatedHeight, rot);
        return ClampRect(SelectionRectD.FromCorners(p1.X, p1.Y, p2.X, p2.Y), unrotatedWidth, unrotatedHeight);
    }

    private static (double X, double Y) RotatePointForwardClockwise(
        double u,
        double v,
        double unrotatedWidth,
        double unrotatedHeight,
        int normalizedRotationDegrees)
        => normalizedRotationDegrees switch
        {
            0 => (u, v),
            90 => (unrotatedHeight - v, u),
            180 => (unrotatedWidth - u, unrotatedHeight - v),
            270 => (v, unrotatedWidth - u),
            _ => throw new ArgumentOutOfRangeException(nameof(normalizedRotationDegrees), normalizedRotationDegrees, null),
        };

    private static (double X, double Y) RotatePointInverseClockwise(
        double uPrime,
        double vPrime,
        double unrotatedWidth,
        double unrotatedHeight,
        int normalizedRotationDegrees)
        => normalizedRotationDegrees switch
        {
            0 => (uPrime, vPrime),
            90 => (vPrime, unrotatedHeight - uPrime),
            180 => (unrotatedWidth - uPrime, unrotatedHeight - vPrime),
            270 => (unrotatedWidth - vPrime, uPrime),
            _ => throw new ArgumentOutOfRangeException(nameof(normalizedRotationDegrees), normalizedRotationDegrees, null),
        };

    private static bool TryClipRect(
        SelectionRectD normalizedInput,
        SelectionRectD bounds,
        out SelectionRectD clipped,
        out bool wasClipped)
    {
        var left = Math.Max(normalizedInput.Left, bounds.Left);
        var top = Math.Max(normalizedInput.Top, bounds.Top);
        var right = Math.Min(normalizedInput.Right, bounds.Right);
        var bottom = Math.Min(normalizedInput.Bottom, bounds.Bottom);

        if (right <= left || bottom <= top)
        {
            clipped = new SelectionRectD(0.0, 0.0, 0.0, 0.0);
            wasClipped = true;
            return false;
        }

        clipped = new SelectionRectD(left, top, right - left, bottom - top);
        wasClipped =
            Math.Abs(clipped.X - normalizedInput.X) > ClipEpsilon ||
            Math.Abs(clipped.Y - normalizedInput.Y) > ClipEpsilon ||
            Math.Abs(clipped.Width - normalizedInput.Width) > ClipEpsilon ||
            Math.Abs(clipped.Height - normalizedInput.Height) > ClipEpsilon;
        return true;
    }

    private static SelectionRectD ClampRect(SelectionRectD rect, double maxWidth, double maxHeight)
    {
        var left = Math.Clamp(rect.Left, 0.0, maxWidth);
        var top = Math.Clamp(rect.Top, 0.0, maxHeight);
        var right = Math.Clamp(rect.Right, 0.0, maxWidth);
        var bottom = Math.Clamp(rect.Bottom, 0.0, maxHeight);
        return new SelectionRectD(left, top, Math.Max(0.0, right - left), Math.Max(0.0, bottom - top));
    }

    private static int NormalizeRightAngle(int degrees)
        => ((degrees % 360) + 360) % 360;
}
