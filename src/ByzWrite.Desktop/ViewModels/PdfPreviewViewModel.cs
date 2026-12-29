using System.Globalization;
using Avalonia.Media.Imaging;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Pdf;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Resources;
using ByzWrite.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ByzWrite.Desktop.ViewModels;

/// <summary>
/// ViewModel for the on-demand PDF preview pane.
/// Wraps <see cref="PdfPreviewCoordinator"/> with bounded zoom/DPI mapping, rotation,
/// page navigation, password retry, cancellation, and safe bitmap lifetime management.
/// </summary>
public sealed partial class PdfPreviewViewModel : ViewModelBase, IDisposable
{
    public const double MinZoomPercent = 50.0;
    public const double MaxZoomPercent = 250.0;
    public const double ZoomStepPercent = 25.0;
    public const double DefaultZoomPercent = 100.0;
    public const int BaseDpi = 144;
    public const int MinRasterDpi = 72;
    public const int MaxRasterDpi = 300;
    private const double DipPerPt = 96.0 / 72.0;

    private readonly IProjectFileDialogService? _fileDialogService;
    private readonly PdfPreviewCoordinator? _coordinator;
    private string? _pendingPasswordFilePath;
    private bool _disposed;

    public PdfPreviewViewModel(
        IPdfRasterizer? pdfRasterizer,
        IProjectFileDialogService? fileDialogService,
        IOperationLogger logger,
        IUiThreadDispatcher? uiDispatcher = null,
        int maxCachedPages = PdfPreviewCoordinator.DefaultMaxCachedPages)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _fileDialogService = fileDialogService;

        if (pdfRasterizer is not null)
        {
            _coordinator = new PdfPreviewCoordinator(pdfRasterizer, logger, uiDispatcher, maxCachedPages);
            _coordinator.DocumentOpened += OnDocumentOpened;
            _coordinator.PageRendered += OnPageRendered;
            _coordinator.OperationFailed += OnOperationFailed;
            _coordinator.StateChanged += OnCoordinatorStateChanged;
        }

        UpdateDerivedDisplayText();
    }

    public PdfPreviewCoordinator? Coordinator => _coordinator;

    public PdfPageCacheMetrics? CacheMetrics => _coordinator?.CacheMetrics;

    public double ZoomFactor => ZoomPercent / 100.0;

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial bool HasDocument { get; private set; }

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string DocumentFileName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string? CurrentFilePath { get; private set; }

    [ObservableProperty]
    public partial int PageCount { get; private set; }

    [ObservableProperty]
    public partial int CurrentPageIndex { get; private set; }

    [ObservableProperty]
    public partial string PageIndexInputText { get; set; } = "1";

    [ObservableProperty]
    public partial string PageCountText { get; private set; } = "/ 0";

    [ObservableProperty]
    public partial double ZoomPercent { get; set; } = DefaultZoomPercent;

    [ObservableProperty]
    public partial string ZoomPercentText { get; private set; } = "100%";

    [ObservableProperty]
    public partial int ViewRotationDegrees { get; private set; }

    [ObservableProperty]
    public partial Bitmap? CurrentPageBitmap { get; private set; }

    [ObservableProperty]
    public partial double RenderedDisplayWidthDip { get; private set; }

    [ObservableProperty]
    public partial double RenderedDisplayHeightDip { get; private set; }

    [ObservableProperty]
    public partial PdfPageMetrics? CurrentPageMetrics { get; private set; }

    [ObservableProperty]
    public partial string PageMetricsSummaryText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial Diagnostic? LastDiagnostic { get; private set; }

    [ObservableProperty]
    public partial bool RequiresPassword { get; private set; }

    [ObservableProperty]
    public partial string PasswordInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool CanNavigateFirst { get; private set; }

    [ObservableProperty]
    public partial bool CanNavigatePrevious { get; private set; }

    [ObservableProperty]
    public partial bool CanNavigateNext { get; private set; }

    [ObservableProperty]
    public partial bool CanNavigateLast { get; private set; }

    public int CurrentRasterDpi => ComputeRasterDpi(ZoomPercent);

    public static int ComputeRasterDpi(double zoomPercent)
    {
        var clampedZoom = Math.Clamp(zoomPercent, MinZoomPercent, MaxZoomPercent);
        var rawDpi = (int)Math.Round(BaseDpi * (clampedZoom / 100.0));
        return Math.Clamp(rawDpi, MinRasterDpi, MaxRasterDpi);
    }

    partial void OnZoomPercentChanged(double value)
    {
        var clamped = Math.Clamp(value, MinZoomPercent, MaxZoomPercent);
        if (Math.Abs(clamped - value) > 1e-6)
        {
            ZoomPercent = clamped;
            return;
        }

        ZoomPercentText = $"{Math.Round(clamped).ToString(CultureInfo.InvariantCulture)}%";
        UpdateRenderedDimensions();
    }

    [RelayCommand]
    public async Task OpenPdfAsync()
    {
        IsOpen = true;

        if (_coordinator is null)
        {
            SetLocalError(Diagnostic.Error(
                DiagnosticCodes.PdfRasterizationFailed,
                UiStrings.PdfRasterizerUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            return;
        }

        var path = await _fileDialogService.PickOpenPdfFileAsync(
            new ProjectFileDialogRequest(UiStrings.DialogOpenPdfTitle)).ConfigureAwait(true);

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await OpenFileAsync(path).ConfigureAwait(true);
    }

    public async Task OpenFileAsync(string pdfFilePath, string? password = null)
    {
        ArgumentNullException.ThrowIfNull(pdfFilePath);
        IsOpen = true;

        if (_coordinator is null)
        {
            SetLocalError(Diagnostic.Error(
                DiagnosticCodes.PdfRasterizationFailed,
                UiStrings.PdfRasterizerUnavailableMessage));
            return;
        }

        ClearError();
        _pendingPasswordFilePath = pdfFilePath;
        CurrentFilePath = pdfFilePath;
        DocumentFileName = Path.GetFileName(pdfFilePath);
        ViewRotationDegrees = 0;

        await _coordinator
            .OpenDocumentAsync(pdfFilePath, initialPageIndex: 0, dpi: CurrentRasterDpi, viewRotationDegrees: 0, password: password)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    public async Task RetryWithPasswordAsync()
    {
        var path = _pendingPasswordFilePath ?? CurrentFilePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var password = PasswordInput;
        PasswordInput = string.Empty;
        await OpenFileAsync(path, password).ConfigureAwait(true);
    }

    [RelayCommand]
    public Task FirstPageAsync() => GoToPageIndexAsync(0);

    [RelayCommand]
    public Task PreviousPageAsync() => GoToPageIndexAsync(CurrentPageIndex - 1);

    [RelayCommand]
    public Task NextPageAsync() => GoToPageIndexAsync(CurrentPageIndex + 1);

    [RelayCommand]
    public Task LastPageAsync() => GoToPageIndexAsync(Math.Max(0, PageCount - 1));

    [RelayCommand]
    public async Task GoToPageNumberAsync()
    {
        if (!HasDocument || PageCount <= 0)
        {
            return;
        }

        if (!int.TryParse(PageIndexInputText?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var oneBasedPage) ||
            oneBasedPage < 1 ||
            oneBasedPage > PageCount)
        {
            SetLocalError(Diagnostic.Error(
                DiagnosticCodes.PdfPageOutOfRange,
                UiStrings.PdfPreviewInvalidPageFormat.Replace("{0}", PageCount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)));
            return;
        }

        await GoToPageIndexAsync(oneBasedPage - 1).ConfigureAwait(true);
    }

    public async Task GoToPageIndexAsync(int pageIndex)
    {
        if (_coordinator is null || !HasDocument || PageCount <= 0)
        {
            return;
        }

        var clamped = Math.Clamp(pageIndex, 0, PageCount - 1);
        ClearError();
        CurrentPageIndex = clamped;
        PageIndexInputText = (clamped + 1).ToString(CultureInfo.InvariantCulture);
        UpdateNavigationState();

        await _coordinator
            .RequestPageAsync(clamped, CurrentRasterDpi, ViewRotationDegrees)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    public async Task ZoomInAsync()
    {
        var target = Math.Min(MaxZoomPercent, ZoomPercent + ZoomStepPercent);
        await ApplyZoomAsync(target).ConfigureAwait(true);
    }

    [RelayCommand]
    public async Task ZoomOutAsync()
    {
        var target = Math.Max(MinZoomPercent, ZoomPercent - ZoomStepPercent);
        await ApplyZoomAsync(target).ConfigureAwait(true);
    }

    [RelayCommand]
    public Task ResetZoomAsync() => ApplyZoomAsync(DefaultZoomPercent);

    public async Task ApplyZoomAsync(double targetZoomPercent)
    {
        var clamped = Math.Clamp(targetZoomPercent, MinZoomPercent, MaxZoomPercent);
        ZoomPercent = clamped;

        if (_coordinator is null || !HasDocument || PageCount <= 0)
        {
            return;
        }

        await _coordinator
            .RequestPageAsync(CurrentPageIndex, CurrentRasterDpi, ViewRotationDegrees)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    public async Task RotateClockwiseAsync()
    {
        ViewRotationDegrees = (ViewRotationDegrees + 90) % 360;
        UpdateRenderedDimensions();
        UpdateDerivedDisplayText();

        if (_coordinator is null || !HasDocument || PageCount <= 0)
        {
            return;
        }

        await _coordinator
            .RequestPageAsync(CurrentPageIndex, CurrentRasterDpi, ViewRotationDegrees)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    public async Task ResetRotationAsync()
    {
        ViewRotationDegrees = 0;
        UpdateRenderedDimensions();
        UpdateDerivedDisplayText();

        if (_coordinator is null || !HasDocument || PageCount <= 0)
        {
            return;
        }

        await _coordinator
            .RequestPageAsync(CurrentPageIndex, CurrentRasterDpi, 0)
            .ConfigureAwait(true);
    }

    [RelayCommand]
    public void CancelLoading()
    {
        _coordinator?.CancelPendingWork();
        IsLoading = false;
    }

    [RelayCommand]
    public void ClosePreview()
    {
        _coordinator?.Close();
        ReplaceBitmap(null);
        _pendingPasswordFilePath = null;
        PasswordInput = string.Empty;
        HasDocument = false;
        CurrentFilePath = null;
        DocumentFileName = string.Empty;
        PageCount = 0;
        CurrentPageIndex = 0;
        PageIndexInputText = "1";
        ViewRotationDegrees = 0;
        CurrentPageMetrics = null;
        RenderedDisplayWidthDip = 0;
        RenderedDisplayHeightDip = 0;
        ClearError();
        IsOpen = false;
        UpdateDerivedDisplayText();
        UpdateNavigationState();
    }

    public Task WaitForIdleAsync(CancellationToken cancellationToken = default)
        => _coordinator?.WaitForIdleAsync(cancellationToken) ?? Task.CompletedTask;

    private void OnDocumentOpened(object? sender, PdfDocumentInfo document)
    {
        HasDocument = true;
        CurrentFilePath = document.FilePath;
        DocumentFileName = Path.GetFileName(document.FilePath);
        PageCount = document.PageCount;
        CurrentPageIndex = _coordinator?.CurrentPageIndex ?? 0;
        PageIndexInputText = (CurrentPageIndex + 1).ToString(CultureInfo.InvariantCulture);
        CurrentPageMetrics = _coordinator?.CurrentPageMetrics;
        ClearError();
        UpdateRenderedDimensions();
        UpdateDerivedDisplayText();
        UpdateNavigationState();
    }

    private void OnPageRendered(object? sender, RasterizedPageResult result)
    {
        CurrentPageIndex = _coordinator?.CurrentPageIndex ?? CurrentPageIndex;
        PageIndexInputText = (CurrentPageIndex + 1).ToString(CultureInfo.InvariantCulture);
        CurrentPageMetrics = result.PageMetrics ?? _coordinator?.CurrentPageMetrics;

        Bitmap? decoded = null;
        if (!result.PngBytes.IsEmpty)
        {
            using var ms = new MemoryStream(result.PngBytes.ToArray(), writable: false);
            decoded = new Bitmap(ms);
        }

        ReplaceBitmap(decoded);
        ClearError();
        UpdateRenderedDimensions();
        UpdateDerivedDisplayText();
        UpdateNavigationState();
    }

    private void OnOperationFailed(object? sender, Diagnostic error)
    {
        SetLocalError(error);
    }

    private void OnCoordinatorStateChanged(object? sender, EventArgs e)
    {
        if (_coordinator is null)
        {
            return;
        }

        IsLoading = _coordinator.IsLoading;
    }

    private void ReplaceBitmap(Bitmap? next)
    {
        var previous = CurrentPageBitmap;
        CurrentPageBitmap = next;
        previous?.Dispose();
    }

    private void SetLocalError(Diagnostic diagnostic)
    {
        LastDiagnostic = diagnostic;
        ErrorMessage = $"{diagnostic.Code}: {diagnostic.Message}";
        HasError = true;
        RequiresPassword = string.Equals(diagnostic.Code, DiagnosticCodes.PdfPasswordProtected, StringComparison.Ordinal);
        IsLoading = false;
    }

    private void ClearError()
    {
        LastDiagnostic = null;
        ErrorMessage = string.Empty;
        HasError = false;
        RequiresPassword = false;
    }

    private void UpdateNavigationState()
    {
        var hasPages = HasDocument && PageCount > 0;
        CanNavigateFirst = hasPages && CurrentPageIndex > 0;
        CanNavigatePrevious = hasPages && CurrentPageIndex > 0;
        CanNavigateNext = hasPages && CurrentPageIndex < PageCount - 1;
        CanNavigateLast = hasPages && CurrentPageIndex < PageCount - 1;
    }

    private void UpdateRenderedDimensions()
    {
        if (CurrentPageMetrics is { } m)
        {
            var swap = ViewRotationDegrees is 90 or 270;
            var widthPt = swap ? m.DisplayedHeightPt : m.DisplayedWidthPt;
            var heightPt = swap ? m.DisplayedWidthPt : m.DisplayedHeightPt;
            RenderedDisplayWidthDip = widthPt * DipPerPt * ZoomFactor;
            RenderedDisplayHeightDip = heightPt * DipPerPt * ZoomFactor;
            return;
        }

        if (CurrentPageBitmap is { } bmp)
        {
            RenderedDisplayWidthDip = bmp.PixelSize.Width;
            RenderedDisplayHeightDip = bmp.PixelSize.Height;
            return;
        }

        RenderedDisplayWidthDip = 0;
        RenderedDisplayHeightDip = 0;
    }

    private void UpdateDerivedDisplayText()
    {
        PageCountText = $"/ {PageCount.ToString(CultureInfo.InvariantCulture)}";
        ZoomPercentText = $"{Math.Round(ZoomPercent).ToString(CultureInfo.InvariantCulture)}%";

        if (CurrentPageMetrics is { } m)
        {
            var cropFlag = m.HasExplicitCropBox ? " (cropped)" : string.Empty;
            var rotText = ViewRotationDegrees != 0
                ? $" · view {ViewRotationDegrees}°"
                : string.Empty;
            PageMetricsSummaryText =
                $"{Math.Round(m.DisplayedWidthPt)}×{Math.Round(m.DisplayedHeightPt)} pt · rot {m.IntrinsicRotationDegrees}°{rotText}{cropFlag}";
        }
        else
        {
            PageMetricsSummaryText = string.Empty;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_coordinator is not null)
        {
            _coordinator.DocumentOpened -= OnDocumentOpened;
            _coordinator.PageRendered -= OnPageRendered;
            _coordinator.OperationFailed -= OnOperationFailed;
            _coordinator.StateChanged -= OnCoordinatorStateChanged;
            _coordinator.Dispose();
        }

        ReplaceBitmap(null);
    }
}
