using ByzWrite.Application.Contracts;
using ByzWrite.Application.Selection;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using Xunit;

namespace ByzWrite.UnitTests.Selection;

public sealed class SourceSelectionCoordinateMapperTests
{
    private static readonly PdfBoxPt MediaBox = new(0, 0, 600, 800);
    private static readonly PdfBoxPt TranslatedCropBox = new(50, 100, 450, 700); // 400 x 600 pt
    private static readonly PdfBoxPt TargetPassageBox = new(110, 420, 260, 560); // asymmetric inside CropBox

    [Fact]
    public void ViewportCoordinateTransform_rectangle_render_scale_and_clipping_helpers_work_deterministically()
    {
        var pxPt = ViewportCoordinateTransform.DipToPhysicalPixels(120, 80, renderScale: 1.5);
        Assert.Equal(180, pxPt.X, precision: 9);
        Assert.Equal(120, pxPt.Y, precision: 9);

        var dipPt = ViewportCoordinateTransform.PhysicalPixelsToDip(180, 120, renderScale: 1.5);
        Assert.Equal(120, dipPt.X, precision: 9);
        Assert.Equal(80, dipPt.Y, precision: 9);

        var normalizedDip = ViewportCoordinateTransform.PhysicalRectToViewportRectDip(300, 225, -150, -75, renderScale: 1.5);
        Assert.Equal(100, normalizedDip.X, precision: 9);
        Assert.Equal(100, normalizedDip.Y, precision: 9);
        Assert.Equal(100, normalizedDip.Width, precision: 9);
        Assert.Equal(50, normalizedDip.Height, precision: 9);

        var origin = new ViewportPointDip(20, 10);
        var pageRect = ViewportCoordinateTransform.ViewportRectDipToPageRectPt(normalizedDip, origin, zoomFactor: 1.5);
        var backToDip = ViewportCoordinateTransform.PageRectPtToViewportRectDip(pageRect, origin, zoomFactor: 1.5);
        Assert.Equal(normalizedDip.X, backToDip.X, precision: 9);
        Assert.Equal(normalizedDip.Y, backToDip.Y, precision: 9);
        Assert.Equal(normalizedDip.Width, backToDip.Width, precision: 9);
        Assert.Equal(normalizedDip.Height, backToDip.Height, precision: 9);

        var bounds = new ViewportRectDip(0, 0, 200, 150);
        var clipped = ViewportCoordinateTransform.NormalizeAndClipRect(
            new ViewportRectDip(-10, 20, 100, 200),
            bounds,
            out var wasClipped);
        Assert.True(wasClipped);
        Assert.Equal(0, clipped.X, precision: 9);
        Assert.Equal(20, clipped.Y, precision: 9);
        Assert.Equal(90, clipped.Width, precision: 9);
        Assert.Equal(130, clipped.Height, precision: 9);

        var disjoint = ViewportCoordinateTransform.NormalizeAndClipRect(
            new ViewportRectDip(250, 20, 50, 50),
            bounds,
            out var disjointClipped);
        Assert.True(disjointClipped);
        Assert.Equal(0, disjoint.Width, precision: 9);
        Assert.Equal(0, disjoint.Height, precision: 9);
    }

    [Fact]
    public void Pdf_selection_maps_identically_across_zooms_and_render_scales_with_translated_CropBox()
    {
        var metrics = CreateMetrics(intrinsicRotation: 0, cropBox: TranslatedCropBox);
        double[] zooms = [0.5, 0.75, 1.0, 1.5, 2.0, 2.5];
        double[] renderScales = [1.0, 1.25, 1.5, 2.0];

        PdfSelectionMapping? baseline = null;
        foreach (var zoom in zooms)
        {
            foreach (var scale in renderScales)
            {
                var context = ViewportMappingContext.ForPdfPage(
                    metrics,
                    viewRotationDegrees: 0,
                    zoomFactor: zoom,
                    renderScale: scale,
                    roundingPolicy: PixelRoundingPolicy.Outward);

                var dipResult = SourceSelectionCoordinateMapper.MapPdfPageBoxToViewportDip(
                    TargetPassageBox,
                    metrics,
                    viewRotationDegrees: 0,
                    context);
                Assert.True(dipResult.IsSuccess);

                var physicalRect = new SelectionRectD(
                    dipResult.Value.X * scale,
                    dipResult.Value.Y * scale,
                    dipResult.Value.Width * scale,
                    dipResult.Value.Height * scale);

                var mappedResult = SourceSelectionCoordinateMapper.MapPdfPhysicalViewportSelection(
                    physicalRect,
                    metrics,
                    context,
                    viewRotationDegrees: 0,
                    targetDpi: 144);
                Assert.True(mappedResult.IsSuccess);

                var mapped = mappedResult.Value;
                Assert.False(mapped.WasClipped);
                Assert.Equal(TargetPassageBox.LeftPt, mapped.PageBoxPt.LeftPt, precision: 6);
                Assert.Equal(TargetPassageBox.BottomPt, mapped.PageBoxPt.BottomPt, precision: 6);
                Assert.Equal(TargetPassageBox.RightPt, mapped.PageBoxPt.RightPt, precision: 6);
                Assert.Equal(TargetPassageBox.TopPt, mapped.PageBoxPt.TopPt, precision: 6);

                if (baseline is null)
                {
                    baseline = mapped;
                }
                else
                {
                    Assert.Equal(baseline.CropPixels, mapped.CropPixels);
                    Assert.Equal(baseline.ToCropPixelTranscriptionRegion(), mapped.ToCropPixelTranscriptionRegion());
                }
            }
        }
    }

    [Theory]
    [InlineData(72)]
    [InlineData(144)]
    [InlineData(216)]
    [InlineData(300)]
    public void Pdf_projection_scales_crop_pixels_proportionally_across_dpi(int targetDpi)
    {
        var metrics = CreateMetrics(intrinsicRotation: 0, cropBox: TranslatedCropBox);
        var projResult = SourceSelectionCoordinateMapper.MapPdfPageBoxToCropPixels(
            TargetPassageBox,
            metrics,
            targetDpi,
            targetViewRotationDegrees: 0,
            roundingPolicy: PixelRoundingPolicy.Outward);

        Assert.True(projResult.IsSuccess);
        var proj = projResult.Value;
        var expectedScale = targetDpi / 72.0;
        Assert.Equal((int)Math.Round(400 * expectedScale, MidpointRounding.AwayFromZero), proj.TargetPixelWidth);
        Assert.Equal((int)Math.Round(600 * expectedScale, MidpointRounding.AwayFromZero), proj.TargetPixelHeight);
        Assert.InRange(proj.CropPixels.Width, 150 * expectedScale - 1, 150 * expectedScale + 2);
        Assert.InRange(proj.CropPixels.Height, 140 * expectedScale - 1, 140 * expectedScale + 2);
    }

    public static TheoryData<int, int> AllPdfRotationCombinations()
    {
        var data = new TheoryData<int, int>();
        foreach (var intrinsic in new[] { 0, 90, 180, 270 })
        {
            foreach (var view in new[] { 0, 90, 180, 270 })
            {
                data.Add(intrinsic, view);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllPdfRotationCombinations))]
    public void Pdf_mapping_round_trips_identically_across_all_16_intrinsic_and_view_rotations(
        int intrinsicRotation,
        int viewRotation)
    {
        var metrics = CreateMetrics(intrinsicRotation, TranslatedCropBox);
        var context = ViewportMappingContext.ForPdfPage(metrics, viewRotation, zoomFactor: 1.25, renderScale: 1.5);

        var dipResult = SourceSelectionCoordinateMapper.MapPdfPageBoxToViewportDip(
            TargetPassageBox,
            metrics,
            viewRotation,
            context);
        Assert.True(dipResult.IsSuccess);

        var mappedResult = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            dipResult.Value,
            metrics,
            context,
            viewRotation,
            targetDpi: 144,
            targetViewRotationDegrees: 0);
        Assert.True(mappedResult.IsSuccess);

        var mapped = mappedResult.Value;
        Assert.Equal(TargetPassageBox.LeftPt, mapped.PageBoxPt.LeftPt, precision: 6);
        Assert.Equal(TargetPassageBox.BottomPt, mapped.PageBoxPt.BottomPt, precision: 6);
        Assert.Equal(TargetPassageBox.RightPt, mapped.PageBoxPt.RightPt, precision: 6);
        Assert.Equal(TargetPassageBox.TopPt, mapped.PageBoxPt.TopPt, precision: 6);

        var roundTripDip = SourceSelectionCoordinateMapper.MapPdfPageBoxToViewportDip(
            mapped.PageBoxPt,
            metrics,
            viewRotation,
            context);
        Assert.True(roundTripDip.IsSuccess);
        Assert.Equal(dipResult.Value.X, roundTripDip.Value.X, precision: 6);
        Assert.Equal(dipResult.Value.Y, roundTripDip.Value.Y, precision: 6);
        Assert.Equal(dipResult.Value.Width, roundTripDip.Value.Width, precision: 6);
        Assert.Equal(dipResult.Value.Height, roundTripDip.Value.Height, precision: 6);
    }

    [Fact]
    public void Pdf_effective_CropBox_handles_inverted_and_oversized_boxes()
    {
        var inverted = new PdfBoxPt(450, 700, 50, 100);
        var metricsInverted = new PdfPageMetrics(0, MediaBox, inverted, 0, 400, 600, true);
        Assert.Equal(TranslatedCropBox, metricsInverted.EffectiveCropBoxPt);

        var oversized = new PdfBoxPt(-50, -50, 900, 1200);
        var metricsOversized = new PdfPageMetrics(0, MediaBox, oversized, 0, 600, 800, true);
        Assert.Equal(MediaBox, metricsOversized.EffectiveCropBoxPt);
    }

    [Fact]
    public void Pixel_rounding_policies_handle_fractional_and_subpixel_rectangles_explicitly()
    {
        var rect = new SelectionRectD(10.2, 20.6, 5.4, 3.1); // [10.2..15.6] x [20.6..23.7]

        var outward = SourceSelectionCoordinateMapper.RoundAndClipPixels(rect, 100, 100, PixelRoundingPolicy.Outward);
        Assert.True(outward.IsSuccess);
        Assert.Equal(new PixelCropRect(10, 20, 6, 4), outward.Value);

        var nearest = SourceSelectionCoordinateMapper.RoundAndClipPixels(rect, 100, 100, PixelRoundingPolicy.Nearest);
        Assert.True(nearest.IsSuccess);
        Assert.Equal(new PixelCropRect(10, 21, 6, 3), nearest.Value);

        var inward = SourceSelectionCoordinateMapper.RoundAndClipPixels(rect, 100, 100, PixelRoundingPolicy.Inward);
        Assert.True(inward.IsSuccess);
        Assert.Equal(new PixelCropRect(11, 21, 4, 2), inward.Value);

        var subpixel = new SelectionRectD(10.2, 10.2, 0.2, 0.2);
        Assert.True(SourceSelectionCoordinateMapper.RoundAndClipPixels(subpixel, 100, 100, PixelRoundingPolicy.Outward).IsSuccess);
        Assert.Equal(DiagnosticCodes.SelectionEmpty,
            SourceSelectionCoordinateMapper.RoundAndClipPixels(subpixel, 100, 100, PixelRoundingPolicy.Nearest).Error.Code);
        Assert.Equal(DiagnosticCodes.SelectionEmpty,
            SourceSelectionCoordinateMapper.RoundAndClipPixels(subpixel, 100, 100, PixelRoundingPolicy.Inward).Error.Code);

        // Exact integer coordinates must not expand by ±1 pixel.
        var exact = new SelectionRectD(10.0, 20.0, 30.0, 40.0);
        Assert.Equal(new PixelCropRect(10, 20, 30, 40),
            SourceSelectionCoordinateMapper.RoundAndClipPixels(exact, 100, 100, PixelRoundingPolicy.Outward).Value);
        Assert.Equal(new PixelCropRect(10, 20, 30, 40),
            SourceSelectionCoordinateMapper.RoundAndClipPixels(exact, 100, 100, PixelRoundingPolicy.Inward).Value);
    }

    [Fact]
    public void Empty_out_of_bounds_reverse_drag_and_non_finite_selections_return_expected_results()
    {
        var metrics = CreateMetrics(0, TranslatedCropBox);
        var context = ViewportMappingContext.ForPdfPage(metrics, 0, zoomFactor: 1.0);
        var bounds = context.ContentBoundsDip;

        // Empty selection
        var zeroW = SourceSelectionCoordinateMapper.MapPdfViewportSelection(new SelectionRectD(10, 10, 0, 20), metrics, context);
        Assert.Equal(DiagnosticCodes.SelectionEmpty, zeroW.Error.Code);
        var zeroH = SourceSelectionCoordinateMapper.MapPdfViewportSelection(new SelectionRectD(10, 10, 20, 0), metrics, context);
        Assert.Equal(DiagnosticCodes.SelectionEmpty, zeroH.Error.Code);

        // Completely out of bounds
        var oob = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            new SelectionRectD(bounds.Right + 10, 10, 50, 50), metrics, context);
        Assert.Equal(DiagnosticCodes.SelectionOutOfBounds, oob.Error.Code);

        // Non-finite coordinates
        var nan = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            new SelectionRectD(double.NaN, 10, 20, 20), metrics, context);
        Assert.Equal(DiagnosticCodes.SelectionInvalidGeometry, nan.Error.Code);

        // Overshoot clipped to edge
        var clipped = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            new SelectionRectD(-25, -15, bounds.Width + 50, bounds.Height + 30), metrics, context, targetDpi: 72);
        Assert.True(clipped.IsSuccess);
        Assert.True(clipped.Value.WasClipped);
        Assert.Equal(new PixelCropRect(0, 0, 400, 600), clipped.Value.CropPixels);

        // Reverse drag normalizes cleanly
        var reverse = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            new SelectionRectD(100, 120, -40, -60), metrics, context, targetDpi: 72);
        var forward = SourceSelectionCoordinateMapper.MapPdfViewportSelection(
            new SelectionRectD(60, 60, 40, 60), metrics, context, targetDpi: 72);
        Assert.True(reverse.IsSuccess);
        Assert.True(forward.IsSuccess);
        Assert.Equal(forward.Value.PageBoxPt, reverse.Value.PageBoxPt);
        Assert.Equal(forward.Value.CropPixels, reverse.Value.CropPixels);
    }

    public static TheoryData<ImageExifOrientation, int> AllImageOrientationsAndRotations()
    {
        var data = new TheoryData<ImageExifOrientation, int>();
        foreach (var orientation in Enum.GetValues<ImageExifOrientation>())
        {
            foreach (var view in new[] { 0, 90, 180, 270 })
            {
                data.Add(orientation, view);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllImageOrientationsAndRotations))]
    public void Image_mapping_preserves_ExifOrientedCropPixels_and_RawCropPixels_across_all_32_combinations(
        ImageExifOrientation exifOrientation,
        int viewRotation)
    {
        const int uprightW = 120;
        const int uprightH = 80;
        var transform = new ImageSourceTransform(exifOrientation, viewRotation);
        var rawW = transform.SwapsDimensionsFromExif ? uprightH : uprightW;
        var rawH = transform.SwapsDimensionsFromExif ? uprightW : uprightH;
        var (dispW, dispH) = transform.GetDisplayedSize(rawW, rawH);

        var targetExifRect = new SelectionRectD(16, 12, 34, 26);
        var baselineTransform = new ImageSourceTransform(exifOrientation, 0);
        var baselineContext = ViewportMappingContext.ForSourceImage(uprightW, uprightH, zoomFactor: 1.0);
        var baselineMap = SourceSelectionCoordinateMapper.MapImageViewportSelection(
            targetExifRect, rawW, rawH, baselineTransform, baselineContext);
        Assert.True(baselineMap.IsSuccess);

        foreach (var zoom in new[] { 0.5, 1.0, 1.5, 2.5 })
        {
            var context = ViewportMappingContext.ForSourceImage(dispW, dispH, zoomFactor: zoom, renderScale: 1.5);
            var dipResult = SourceSelectionCoordinateMapper.MapImageExifRectToViewportDip(
                targetExifRect, rawW, rawH, transform, context);
            Assert.True(dipResult.IsSuccess);

            var physicalRect = new SelectionRectD(
                dipResult.Value.X * 1.5,
                dipResult.Value.Y * 1.5,
                dipResult.Value.Width * 1.5,
                dipResult.Value.Height * 1.5);

            var mapResult = SourceSelectionCoordinateMapper.MapImagePhysicalViewportSelection(
                physicalRect, rawW, rawH, transform, context);
            Assert.True(mapResult.IsSuccess);

            Assert.Equal(baselineMap.Value.ExifOrientedCropPixels, mapResult.Value.ExifOrientedCropPixels);
            Assert.Equal(baselineMap.Value.RawCropPixels, mapResult.Value.RawCropPixels);

            var roundTrip = SourceSelectionCoordinateMapper.MapImageRawRectToViewportDip(
                mapResult.Value.FractionalRawPixels, rawW, rawH, transform, context);
            Assert.True(roundTrip.IsSuccess);
            Assert.Equal(dipResult.Value.X, roundTrip.Value.X, precision: 6);
            Assert.Equal(dipResult.Value.Y, roundTrip.Value.Y, precision: 6);
            Assert.Equal(dipResult.Value.Width, roundTrip.Value.Width, precision: 6);
            Assert.Equal(dipResult.Value.Height, roundTrip.Value.Height, precision: 6);
        }
    }

    private static PdfPageMetrics CreateMetrics(int intrinsicRotation, PdfBoxPt cropBox)
    {
        var swap = intrinsicRotation is 90 or 270;
        var displayedW = swap ? cropBox.HeightPt : cropBox.WidthPt;
        var displayedH = swap ? cropBox.WidthPt : cropBox.HeightPt;
        return new PdfPageMetrics(0, MediaBox, cropBox, intrinsicRotation, displayedW, displayedH, true);
    }
}
