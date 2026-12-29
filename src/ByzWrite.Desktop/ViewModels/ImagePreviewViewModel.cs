using System.Collections.Immutable;
using System.Globalization;
using Avalonia;
using Avalonia.Media.Imaging;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Selection;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ByzWrite.Desktop.ViewModels;

/// <summary>
/// ViewModel for previewing original PNG/JPEG photos and clipboard snippets with EXIF-correct
/// orientation, non-destructive view rotation, zoom, and safe bitmap lifetime management.
/// </summary>
public sealed partial class ImagePreviewViewModel : ViewModelBase, IDisposable
{
    public const double MinZoomPercent = 50.0;
    public const double MaxZoomPercent = 250.0;
    public const double ZoomStepPercent = 25.0;
    public const double DefaultZoomPercent = 100.0;

    private readonly IImageSourceDecoder? _imageSourceDecoder;
    private readonly IProjectFileDialogService? _fileDialogService;
    private readonly IClipboardImageService? _clipboardImageService;
    private readonly ISourceCropPreparer? _sourceCropPreparer;
    private readonly IOperationLogger _logger;
    private readonly Func<EditorSession?>? _getActiveSession;
    private SelectionRectD? _selectedExifOrientedRectPx;
    private PixelRoundingPolicy _selectionRoundingPolicy = PixelRoundingPolicy.Outward;
    private double _lastViewportRenderScale = 1.0;
    private bool _disposed;

    public ImagePreviewViewModel(
        IImageSourceDecoder? imageSourceDecoder,
        IProjectFileDialogService? fileDialogService,
        IClipboardImageService? clipboardImageService,
        IOperationLogger logger,
        ISourceCropPreparer? sourceCropPreparer = null,
        Func<EditorSession?>? getActiveSession = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _imageSourceDecoder = imageSourceDecoder;
        _fileDialogService = fileDialogService;
        _clipboardImageService = clipboardImageService;
        _logger = logger;
        _sourceCropPreparer = sourceCropPreparer;
        _getActiveSession = getActiveSession;

        UpdateDerivedDisplayText();
    }

    public double ZoomFactor => ZoomPercent / 100.0;

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial bool HasImage { get; private set; }

    [ObservableProperty]
    public partial string SourceName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string? SourceFilePath { get; private set; }

    [ObservableProperty]
    public partial SourceImageOrigin SourceOrigin { get; private set; } = SourceImageOrigin.File;

    [ObservableProperty]
    public partial string SourceOriginText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial OriginalImagePayload? OriginalPayload { get; private set; }

    [ObservableProperty]
    public partial ImageSourceTransform CurrentTransform { get; private set; } = ImageSourceTransform.Default;

    [ObservableProperty]
    public partial DecodedSourceImage? CurrentDecodedImage { get; private set; }

    [ObservableProperty]
    public partial Bitmap? CurrentDisplayBitmap { get; private set; }

    [ObservableProperty]
    public partial int DisplayedPixelWidth { get; private set; }

    [ObservableProperty]
    public partial int DisplayedPixelHeight { get; private set; }

    [ObservableProperty]
    public partial double ZoomPercent { get; set; } = DefaultZoomPercent;

    [ObservableProperty]
    public partial string ZoomPercentText { get; private set; } = "100%";

    [ObservableProperty]
    public partial double RenderedDisplayWidthDip { get; private set; }

    [ObservableProperty]
    public partial double RenderedDisplayHeightDip { get; private set; }

    [ObservableProperty]
    public partial string ImageMetricsSummaryText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial Diagnostic? LastDiagnostic { get; private set; }

    [ObservableProperty]
    public partial Rect? SelectionOverlayRectDip { get; private set; }

    [ObservableProperty]
    public partial ImageSelectionMapping? CurrentSelectionMapping { get; private set; }

    [ObservableProperty]
    public partial bool HasSelection { get; private set; }

    [ObservableProperty]
    public partial string SelectionSummaryText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial double DeskewAngleDegrees { get; set; }

    [ObservableProperty]
    public partial PerspectiveQuad? ActivePerspectiveQuad { get; set; }

    [ObservableProperty]
    public partial int MaxOutputEdgePixels { get; set; } = CropCorrectionParameters.DefaultMaxOutputEdgePixels;

    [ObservableProperty]
    public partial bool HasPreparedCrop { get; private set; }

    [ObservableProperty]
    public partial Bitmap? PreparedCropBitmap { get; private set; }

    [ObservableProperty]
    public partial PreparedCropResult? CurrentPreparedCrop { get; private set; }

    [ObservableProperty]
    public partial ImageCropPreparationRecipe? CurrentCropRecipe { get; private set; }

    [ObservableProperty]
    public partial string PreparedCropSummaryText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasActiveCorrections { get; private set; }

    [ObservableProperty]
    public partial TranscriptionRequestSubmission? LastCapturedSubmission { get; private set; }

    [ObservableProperty]
    public partial bool HasCapturedSubmission { get; private set; }

    [ObservableProperty]
    public partial string CapturedSubmissionSummaryText { get; private set; } = string.Empty;

    public event EventHandler<TranscriptionRequestSubmission>? SubmissionCaptured;

    partial void OnDeskewAngleDegreesChanged(double value)
    {
        var clamped = double.IsFinite(value)
            ? Math.Clamp(value, CropCorrectionParameters.MinDeskewAngleDegrees, CropCorrectionParameters.MaxDeskewAngleDegrees)
            : 0.0;
        if (Math.Abs(clamped - value) > 1e-6 || (!double.IsFinite(value) && value != clamped))
        {
            DeskewAngleDegrees = clamped;
            return;
        }

        UpdateHasActiveCorrections();
    }

    partial void OnActivePerspectiveQuadChanged(PerspectiveQuad? value) => UpdateHasActiveCorrections();

    partial void OnMaxOutputEdgePixelsChanged(int value)
    {
        var clamped = Math.Clamp(value, CropCorrectionParameters.MinMaxOutputEdgePixels, CropCorrectionParameters.MaxAllowedOutputEdgePixels);
        if (clamped != value)
        {
            MaxOutputEdgePixels = clamped;
        }
    }

    partial void OnZoomPercentChanged(double value)
    {
        var clamped = Math.Clamp(value, MinZoomPercent, MaxZoomPercent);
        if (Math.Abs(clamped - value) > 1e-6)
        {
            ZoomPercent = clamped;
            return;
        }

        OnPropertyChanged(nameof(ZoomFactor));
        ZoomPercentText = $"{Math.Round(clamped).ToString(CultureInfo.InvariantCulture)}%";
        UpdateRenderedDimensions();
        ReprojectCurrentSelection();
    }

    [RelayCommand]
    public async Task OpenImageAsync()
    {
        IsOpen = true;

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            return;
        }

        var path = await _fileDialogService.PickOpenSourceImageFileAsync(
            new ProjectFileDialogRequest(UiStrings.DialogOpenSourceImageTitle)).ConfigureAwait(true);

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        OpenFile(path);
    }

    public void OpenFile(string filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        IsOpen = true;

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        var opId = _logger.BeginOperation("ImagePreview.OpenFile");
        var result = _imageSourceDecoder.LoadFromFile(filePath);
        if (result.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.OpenFile", result.Error);
            SetError(result.Error);
            return;
        }

        _logger.CompleteOperation(opId, "ImagePreview.OpenFile");
        ApplyDecodedImage(result.Value);
    }

    [RelayCommand]
    public async Task PasteFromClipboardAsync()
    {
        IsOpen = true;

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        if (_clipboardImageService is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageClipboardUnavailable,
                UiStrings.ImageClipboardServiceUnavailableMessage));
            return;
        }

        var opId = _logger.BeginOperation("ImagePreview.PasteClipboard");
        var clipboardResult = await _clipboardImageService.TryReadImageAsync().ConfigureAwait(true);
        if (clipboardResult.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.PasteClipboard", clipboardResult.Error);
            SetError(clipboardResult.Error);
            return;
        }

        var data = clipboardResult.Value;
        var decodeResult = _imageSourceDecoder.LoadFromBytes(
            data.Bytes.AsSpan(),
            data.SuggestedFileName,
            SourceImageOrigin.Clipboard,
            data.SourceFilePath);

        if (decodeResult.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.PasteClipboard", decodeResult.Error);
            SetError(decodeResult.Error);
            return;
        }

        _logger.CompleteOperation(opId, "ImagePreview.PasteClipboard");
        ApplyDecodedImage(decodeResult.Value);
    }

    public void LoadFromBytes(
        ReadOnlySpan<byte> bytes,
        string sourceName,
        SourceImageOrigin origin = SourceImageOrigin.Clipboard,
        string? sourceFilePath = null)
    {
        IsOpen = true;

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        var opId = _logger.BeginOperation("ImagePreview.LoadBytes");
        var result = _imageSourceDecoder.LoadFromBytes(bytes, sourceName, origin, sourceFilePath);
        if (result.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.LoadBytes", result.Error);
            SetError(result.Error);
            return;
        }

        _logger.CompleteOperation(opId, "ImagePreview.LoadBytes");
        ApplyDecodedImage(result.Value);
    }

    public void LoadFromOriginalAndTransform(OriginalImagePayload original, ImageSourceTransform transform)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(transform);
        IsOpen = true;

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        var opId = _logger.BeginOperation("ImagePreview.RenderTransformed");
        var result = _imageSourceDecoder.RenderTransformed(original, transform);
        if (result.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.RenderTransformed", result.Error);
            SetError(result.Error);
            return;
        }

        _logger.CompleteOperation(opId, "ImagePreview.RenderTransformed");
        ApplyDecodedImage(result.Value);
    }

    public void ApplyTransform(ImageSourceTransform transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        if (OriginalPayload is null)
        {
            return;
        }

        if (_imageSourceDecoder is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.ImageDecodeFailed,
                UiStrings.ImageSourceDecoderUnavailableMessage));
            return;
        }

        var opId = _logger.BeginOperation("ImagePreview.RenderTransformed");
        var result = _imageSourceDecoder.RenderTransformed(OriginalPayload, transform);
        if (result.IsFailure)
        {
            _logger.LogDiagnostic(opId, "ImagePreview.RenderTransformed", result.Error);
            SetError(result.Error);
            return;
        }

        _logger.CompleteOperation(opId, "ImagePreview.RenderTransformed");
        ApplyDecodedImage(result.Value, preserveSelection: true);
    }

    public Result<ImageSelectionMapping, Diagnostic> SetSelectionFromViewportRect(
        SelectionRectD viewportRectDip,
        double? renderScale = null,
        PixelRoundingPolicy roundingPolicy = PixelRoundingPolicy.Outward)
    {
        if (OriginalPayload is not { } original || DisplayedPixelWidth <= 0 || DisplayedPixelHeight <= 0)
        {
            ClearSelection();
            return Result.Fail<ImageSelectionMapping>(
                DiagnosticCodes.SelectionInvalidGeometry,
                "No image is loaded for selection mapping.");
        }

        var effectiveRenderScale = renderScale is { } rs && double.IsFinite(rs) && rs > 0.0
            ? rs
            : _lastViewportRenderScale;

        var context = ViewportMappingContext.ForSourceImage(
            DisplayedPixelWidth,
            DisplayedPixelHeight,
            ZoomFactor,
            renderScale: effectiveRenderScale,
            roundingPolicy: roundingPolicy);

        var mapResult = SourceSelectionCoordinateMapper.MapImageViewportSelection(
            viewportRectDip,
            original.RawPixelWidth,
            original.RawPixelHeight,
            CurrentTransform,
            context);

        if (mapResult.IsFailure)
        {
            ClearSelection();
            return mapResult;
        }

        var mapping = mapResult.Value;
        _selectedExifOrientedRectPx = mapping.FractionalExifOrientedPixels;
        _selectionRoundingPolicy = roundingPolicy;
        _lastViewportRenderScale = effectiveRenderScale;

        ApplySelectionMapping(mapping);
        return mapResult;
    }

    [RelayCommand]
    public void ClearSelection()
    {
        _selectedExifOrientedRectPx = null;
        CurrentSelectionMapping = null;
        SelectionOverlayRectDip = null;
        HasSelection = false;
        SelectionSummaryText = string.Empty;
        ClearPreparedCrop();
    }

    public ImageCropPreparationRecipe? BuildCurrentCropRecipe()
    {
        if (OriginalPayload is not { } original || CurrentSelectionMapping is not { } mapping)
        {
            return null;
        }

        var parameters = new CropCorrectionParameters(
            MaxOutputEdgePixels: MaxOutputEdgePixels,
            DeskewAngleDegrees: DeskewAngleDegrees,
            PerspectiveQuad: ActivePerspectiveQuad,
            ColorPolicy: CropColorPolicy.PreserveColor,
            RoundingPolicy: _selectionRoundingPolicy);

        return ImageCropPreparationRecipe.FromSelectionMapping(original, mapping, parameters);
    }

    [RelayCommand]
    public void PrepareCrop()
    {
        if (_sourceCropPreparer is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.CropPreparationFailed,
                UiStrings.CropPreparerUnavailableMessage));
            return;
        }

        if (OriginalPayload is not { } original || BuildCurrentCropRecipe() is not { } recipe)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.SelectionEmpty,
                "Select a region before preparing a crop."));
            return;
        }

        var result = _sourceCropPreparer.PrepareImageCrop(original, recipe);
        if (result.IsFailure)
        {
            SetError(result.Error);
            return;
        }

        ApplyPreparedCrop(result.Value, recipe);
    }

    [RelayCommand]
    public void AutoDeskew()
    {
        if (_sourceCropPreparer is null)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.CropPreparationFailed,
                UiStrings.CropPreparerUnavailableMessage));
            return;
        }

        if (OriginalPayload is not { } original || BuildCurrentCropRecipe() is not { } recipe)
        {
            SetError(Diagnostic.Error(
                DiagnosticCodes.SelectionEmpty,
                "Select a region before running auto-deskew."));
            return;
        }

        var estimateResult = _sourceCropPreparer.EstimateImageCropDeskew(original, recipe);
        if (estimateResult.IsFailure)
        {
            SetError(estimateResult.Error);
            return;
        }

        DeskewAngleDegrees = estimateResult.Value.EstimatedAngleDegrees;
        PrepareCrop();
    }

    [RelayCommand]
    public void RevertCorrections()
    {
        DeskewAngleDegrees = 0.0;
        ActivePerspectiveQuad = null;
        UpdateHasActiveCorrections();

        if (HasPreparedCrop && HasSelection && _sourceCropPreparer is not null)
        {
            PrepareCrop();
        }
    }

    public Result<PreparedCropResult, Diagnostic> ReplayCropFromRecipe(ImageCropPreparationRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        if (_sourceCropPreparer is null)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.CropPreparationFailed,
                UiStrings.CropPreparerUnavailableMessage);
            SetError(error);
            return Result.Fail<PreparedCropResult>(error);
        }

        if (OriginalPayload is not { } original)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.CropInvalidParameters,
                "No original image is loaded to replay the crop recipe.");
            SetError(error);
            return Result.Fail<PreparedCropResult>(error);
        }

        var result = _sourceCropPreparer.PrepareImageCrop(original, recipe);
        if (result.IsFailure)
        {
            SetError(result.Error);
            return result;
        }

        DeskewAngleDegrees = recipe.Parameters.DeskewAngleDegrees;
        ActivePerspectiveQuad = recipe.Parameters.PerspectiveQuad;
        if (recipe.Parameters.MaxOutputEdgePixels is { } maxEdge)
        {
            MaxOutputEdgePixels = maxEdge;
        }

        ApplyPreparedCrop(result.Value, recipe);
        return result;
    }

    [RelayCommand]
    public void CaptureRequest() => _ = CaptureTranscriptionRequest();

    public Result<TranscriptionRequestSubmission, ImmutableArray<Diagnostic>> CaptureTranscriptionRequest(
        TranscriptionRequestCaptureOptions? options = null)
    {
        if (OriginalPayload is not { } original || BuildCurrentCropRecipe() is not { } recipe)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.SelectionEmpty,
                "Select an image region before capturing a transcription request.");
            SetError(error);
            return Result.FailMulti<TranscriptionRequestSubmission>([error]);
        }

        var session = _getActiveSession?.Invoke();
        if (session is null || session.IsDisposed)
        {
            var error = Diagnostic.Error(
                DiagnosticCodes.TranscriptionSessionUnavailable,
                UiStrings.TranscriptionSessionUnavailableMessage);
            SetError(error);
            return Result.FailMulti<TranscriptionRequestSubmission>([error]);
        }

        PreparedCropResult preparedCrop;
        if (CurrentPreparedCrop is not null && Equals(CurrentCropRecipe, recipe))
        {
            preparedCrop = CurrentPreparedCrop;
        }
        else
        {
            if (_sourceCropPreparer is null)
            {
                var error = Diagnostic.Error(
                    DiagnosticCodes.CropPreparationFailed,
                    UiStrings.CropPreparerUnavailableMessage);
                SetError(error);
                return Result.FailMulti<TranscriptionRequestSubmission>([error]);
            }

            var cropResult = _sourceCropPreparer.PrepareImageCrop(original, recipe);
            if (cropResult.IsFailure)
            {
                SetError(cropResult.Error);
                return Result.FailMulti<TranscriptionRequestSubmission>([cropResult.Error]);
            }

            ApplyPreparedCrop(cropResult.Value, recipe);
            preparedCrop = cropResult.Value;
        }

        var sourceKind = original.Origin == SourceImageOrigin.Clipboard
            ? TranscriptionSourceKind.ClipboardImage
            : TranscriptionSourceKind.ImageFile;

        var opId = _logger.BeginOperation("Transcription.CaptureImageRequest");
        var submissionResult = TranscriptionRequestBuilder.CaptureSubmission(
            preparedCrop,
            session,
            sourceKind,
            options: options);

        if (submissionResult.IsFailure)
        {
            foreach (var diag in submissionResult.Error)
            {
                _logger.LogDiagnostic(opId, "Transcription.CaptureImageRequest", diag);
            }

            SetError(submissionResult.Error[0]);
            return submissionResult;
        }

        var submission = submissionResult.Value;
        LastCapturedSubmission = submission;
        HasCapturedSubmission = true;
        CapturedSubmissionSummaryText =
            $"{submission.Request.RequestId} · {submission.CropPixelWidth}×{submission.CropPixelHeight} px · anchor {submission.InsertionBookmark.BlockId.Value}";
        ClearError();
        _logger.CompleteOperation(opId, "Transcription.CaptureImageRequest");
        SubmissionCaptured?.Invoke(this, submission);
        return submissionResult;
    }

    [RelayCommand]
    public void RotateClockwise()
    {
        if (OriginalPayload is null)
        {
            return;
        }

        ApplyTransform(CurrentTransform.WithViewRotationClockwise());
    }

    [RelayCommand]
    public void ResetRotation()
    {
        if (OriginalPayload is null)
        {
            return;
        }

        ApplyTransform(CurrentTransform.WithResetViewRotation());
    }

    [RelayCommand]
    public void ZoomIn() => ApplyZoom(ZoomPercent + ZoomStepPercent);

    [RelayCommand]
    public void ZoomOut() => ApplyZoom(ZoomPercent - ZoomStepPercent);

    [RelayCommand]
    public void ResetZoom() => ApplyZoom(DefaultZoomPercent);

    public void ApplyZoom(double targetZoomPercent)
    {
        ZoomPercent = Math.Clamp(targetZoomPercent, MinZoomPercent, MaxZoomPercent);
    }

    [RelayCommand]
    public void ClosePreview()
    {
        ReplaceBitmap(null);
        HasImage = false;
        SourceName = string.Empty;
        SourceFilePath = null;
        SourceOrigin = SourceImageOrigin.File;
        SourceOriginText = string.Empty;
        OriginalPayload = null;
        CurrentTransform = ImageSourceTransform.Default;
        CurrentDecodedImage = null;
        DisplayedPixelWidth = 0;
        DisplayedPixelHeight = 0;
        RenderedDisplayWidthDip = 0;
        RenderedDisplayHeightDip = 0;
        DeskewAngleDegrees = 0.0;
        ActivePerspectiveQuad = null;
        ClearSelection();
        ClearError();
        IsOpen = false;
        UpdateDerivedDisplayText();
        UpdateHasActiveCorrections();
    }

    private void ApplyDecodedImage(DecodedSourceImage decoded, bool preserveSelection = false)
    {
        using var ms = new MemoryStream(decoded.DisplayPngBytes.ToArray(), writable: false);
        var bitmap = new Bitmap(ms);

        ReplaceBitmap(bitmap);
        OriginalPayload = decoded.Original;
        CurrentTransform = decoded.Transform;
        CurrentDecodedImage = decoded;
        SourceName = decoded.Original.SourceName;
        SourceFilePath = decoded.Original.SourceFilePath;
        SourceOrigin = decoded.Original.Origin;
        SourceOriginText = decoded.Original.Origin == SourceImageOrigin.Clipboard
            ? UiStrings.ImagePreviewOriginClipboard
            : UiStrings.ImagePreviewOriginFile;
        DisplayedPixelWidth = decoded.DisplayedPixelWidth;
        DisplayedPixelHeight = decoded.DisplayedPixelHeight;
        HasImage = true;
        ClearError();
        UpdateRenderedDimensions();
        UpdateDerivedDisplayText();

        if (preserveSelection)
        {
            ReprojectCurrentSelection();
        }
        else
        {
            ClearSelection();
            ClearPreparedCrop();
        }
    }

    private void ReprojectCurrentSelection()
    {
        if (_selectedExifOrientedRectPx is not { } canonicalExifRect ||
            OriginalPayload is not { } original ||
            DisplayedPixelWidth <= 0 ||
            DisplayedPixelHeight <= 0)
        {
            return;
        }

        var context = ViewportMappingContext.ForSourceImage(
            DisplayedPixelWidth,
            DisplayedPixelHeight,
            ZoomFactor,
            renderScale: _lastViewportRenderScale,
            roundingPolicy: _selectionRoundingPolicy);

        var viewportResult = SourceSelectionCoordinateMapper.MapImageExifRectToViewportDip(
            canonicalExifRect,
            original.RawPixelWidth,
            original.RawPixelHeight,
            CurrentTransform,
            context);

        if (viewportResult.IsFailure)
        {
            return;
        }

        var mapResult = SourceSelectionCoordinateMapper.MapImageViewportSelection(
            viewportResult.Value,
            original.RawPixelWidth,
            original.RawPixelHeight,
            CurrentTransform,
            context);

        if (mapResult.IsFailure)
        {
            return;
        }

        ApplySelectionMapping(mapResult.Value);
    }

    private void ApplySelectionMapping(ImageSelectionMapping mapping)
    {
        CurrentSelectionMapping = mapping;
        SelectionOverlayRectDip = new Rect(
            mapping.ClippedViewportRectDip.X,
            mapping.ClippedViewportRectDip.Y,
            mapping.ClippedViewportRectDip.Width,
            mapping.ClippedViewportRectDip.Height);
        HasSelection = true;
        SelectionSummaryText =
            $"Sel {mapping.ExifOrientedCropPixels.Width}×{mapping.ExifOrientedCropPixels.Height} px (raw {mapping.RawCropPixels.X},{mapping.RawCropPixels.Y} {mapping.RawCropPixels.Width}×{mapping.RawCropPixels.Height})";
    }

    private void ReplaceBitmap(Bitmap? next)
    {
        var previous = CurrentDisplayBitmap;
        CurrentDisplayBitmap = next;
        previous?.Dispose();
    }

    private void ReplacePreparedBitmap(Bitmap? next)
    {
        var previous = PreparedCropBitmap;
        PreparedCropBitmap = next;
        previous?.Dispose();
    }

    private void ApplyPreparedCrop(PreparedCropResult result, ImageCropPreparationRecipe recipe)
    {
        using var ms = new MemoryStream(result.PngBytes.ToArray(), writable: false);
        var bitmap = new Bitmap(ms);

        ReplacePreparedBitmap(bitmap);
        CurrentPreparedCrop = result;
        CurrentCropRecipe = recipe;
        HasPreparedCrop = true;
        ClearError();

        var skewTag = result.AppliedDeskew
            ? $" · skew {recipe.Parameters.DeskewAngleDegrees:0.0}°"
            : string.Empty;
        var perspTag = result.AppliedPerspectiveCorrection ? " · perspective" : string.Empty;
        PreparedCropSummaryText =
            $"{result.PixelWidth}×{result.PixelHeight} px · color{skewTag}{perspTag}";
    }

    private void ClearPreparedCrop()
    {
        ReplacePreparedBitmap(null);
        CurrentPreparedCrop = null;
        CurrentCropRecipe = null;
        HasPreparedCrop = false;
        PreparedCropSummaryText = string.Empty;
        LastCapturedSubmission = null;
        HasCapturedSubmission = false;
        CapturedSubmissionSummaryText = string.Empty;
    }

    private void UpdateHasActiveCorrections()
        => HasActiveCorrections =
            Math.Abs(DeskewAngleDegrees) >= 1e-6 ||
            ActivePerspectiveQuad is { IsIdentity: false };

    private void SetError(Diagnostic diagnostic)
    {
        LastDiagnostic = diagnostic;
        ErrorMessage = $"{diagnostic.Code}: {diagnostic.Message}";
        HasError = true;
    }

    private void ClearError()
    {
        LastDiagnostic = null;
        ErrorMessage = string.Empty;
        HasError = false;
    }

    private void UpdateRenderedDimensions()
    {
        if (DisplayedPixelWidth <= 0 || DisplayedPixelHeight <= 0)
        {
            RenderedDisplayWidthDip = 0;
            RenderedDisplayHeightDip = 0;
            return;
        }

        RenderedDisplayWidthDip = DisplayedPixelWidth * ZoomFactor;
        RenderedDisplayHeightDip = DisplayedPixelHeight * ZoomFactor;
    }

    private void UpdateDerivedDisplayText()
    {
        ZoomPercentText = $"{Math.Round(ZoomPercent).ToString(CultureInfo.InvariantCulture)}%";

        if (OriginalPayload is { } orig)
        {
            ImageMetricsSummaryText =
                $"{DisplayedPixelWidth}×{DisplayedPixelHeight} px (raw {orig.RawPixelWidth}×{orig.RawPixelHeight}) · EXIF {CurrentTransform.ExifOrientation} · view {CurrentTransform.ViewRotationDegrees}° · {SourceOriginText} · {orig.MediaType}";
        }
        else
        {
            ImageMetricsSummaryText = string.Empty;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReplaceBitmap(null);
        ReplacePreparedBitmap(null);
    }
}
