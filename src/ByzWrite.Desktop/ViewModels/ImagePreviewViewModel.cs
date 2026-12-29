using System.Globalization;
using Avalonia.Media.Imaging;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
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
    private readonly IOperationLogger _logger;
    private bool _disposed;

    public ImagePreviewViewModel(
        IImageSourceDecoder? imageSourceDecoder,
        IProjectFileDialogService? fileDialogService,
        IClipboardImageService? clipboardImageService,
        IOperationLogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _imageSourceDecoder = imageSourceDecoder;
        _fileDialogService = fileDialogService;
        _clipboardImageService = clipboardImageService;
        _logger = logger;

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

        LoadFromOriginalAndTransform(OriginalPayload, transform);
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
        ClearError();
        IsOpen = false;
        UpdateDerivedDisplayText();
    }

    private void ApplyDecodedImage(DecodedSourceImage decoded)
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
    }

    private void ReplaceBitmap(Bitmap? next)
    {
        var previous = CurrentDisplayBitmap;
        CurrentDisplayBitmap = next;
        previous?.Dispose();
    }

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
    }
}
