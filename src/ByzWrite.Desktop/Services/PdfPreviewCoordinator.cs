using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Pdf;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Desktop.Services;

/// <summary>
/// Coordinates asynchronous on-demand PDF inspection and page rendering for the Desktop preview UI.
/// Cancels obsolete in-flight work on open/navigation/zoom/rotation/cancel/close, enforces bounded LRU caching,
/// marshals results onto the UI thread, and rejects stale generations.
/// </summary>
public sealed class PdfPreviewCoordinator : IDisposable
{
    public const int DefaultDpi = 144;
    public const int DefaultMaxCachedPages = PdfPreviewPageCache.DefaultMaxCachedPages;

    private readonly IPdfRasterizer _rasterizer;
    private readonly PdfPreviewPageCache _pageCache;
    private readonly IOperationLogger _logger;
    private readonly IUiThreadDispatcher _uiDispatcher;
    private readonly Lock _sync = new();
    private readonly HashSet<Task> _inFlightTasks = [];

    private CancellationTokenSource? _activeCts;
    private long _requestGeneration;
    private string? _activePassword;
    private bool _disposed;

    public PdfPreviewCoordinator(
        IPdfRasterizer rasterizer,
        IOperationLogger logger,
        IUiThreadDispatcher? uiDispatcher = null,
        int maxCachedPages = DefaultMaxCachedPages,
        long maxTotalBytes = PdfPreviewPageCache.DefaultMaxTotalBytes)
    {
        ArgumentNullException.ThrowIfNull(rasterizer);
        ArgumentNullException.ThrowIfNull(logger);

        _rasterizer = rasterizer;
        _pageCache = new PdfPreviewPageCache(rasterizer, maxCachedPages, maxTotalBytes);
        _logger = logger;
        _uiDispatcher = uiDispatcher ?? new SynchronizationContextUiDispatcher();
    }

    public PdfDocumentInfo? CurrentDocument { get; private set; }

    public int CurrentPageIndex { get; private set; }

    public int CurrentDpi { get; private set; } = DefaultDpi;

    public int CurrentViewRotationDegrees { get; private set; }

    public RasterizedPageResult? CurrentPageResult { get; private set; }

    public PdfPageMetrics? CurrentPageMetrics { get; private set; }

    public Diagnostic? LastError { get; private set; }

    public bool IsLoading { get; private set; }

    public PdfPageCacheMetrics CacheMetrics => _pageCache.GetMetrics();

    internal string? ActivePassword
    {
        get
        {
            lock (_sync)
            {
                return _activePassword;
            }
        }
    }

    public event EventHandler<PdfDocumentInfo>? DocumentOpened;

    public event EventHandler<RasterizedPageResult>? PageRendered;

    public event EventHandler<Diagnostic>? OperationFailed;

    public event EventHandler? StateChanged;

    public Task OpenDocumentAsync(
        string pdfFilePath,
        int initialPageIndex = 0,
        int dpi = DefaultDpi,
        int viewRotationDegrees = 0,
        string? password = null)
    {
        ArgumentNullException.ThrowIfNull(pdfFilePath);

        CancellationTokenSource cts;
        long generation;
        lock (_sync)
        {
            if (_disposed)
            {
                return Task.CompletedTask;
            }

            CancelActiveLocked();
            _requestGeneration++;
            generation = _requestGeneration;
            cts = new CancellationTokenSource();
            _activeCts = cts;
            _activePassword = password;
        }

        IsLoading = true;
        LastError = null;
        StateChanged?.Invoke(this, EventArgs.Empty);

        var task = RunOpenAsync(pdfFilePath, initialPageIndex, dpi, NormalizeRotation(viewRotationDegrees), password, generation, cts);
        TrackTask(task);
        return task;
    }

    public Task RequestPageAsync(
        int pageIndex,
        int? dpi = null,
        int? viewRotationDegrees = null)
    {
        PdfDocumentInfo? document;
        string? password;
        int effectiveDpi;
        int effectiveRotation;
        CancellationTokenSource cts;
        long generation;

        lock (_sync)
        {
            if (_disposed || CurrentDocument is null)
            {
                return Task.CompletedTask;
            }

            document = CurrentDocument;
            password = _activePassword;
            effectiveDpi = dpi ?? CurrentDpi;
            effectiveRotation = NormalizeRotation(viewRotationDegrees ?? CurrentViewRotationDegrees);

            CancelActiveLocked();
            _requestGeneration++;
            generation = _requestGeneration;
            cts = new CancellationTokenSource();
            _activeCts = cts;
        }

        CurrentPageIndex = pageIndex;
        CurrentDpi = effectiveDpi;
        CurrentViewRotationDegrees = effectiveRotation;
        IsLoading = true;
        LastError = null;
        StateChanged?.Invoke(this, EventArgs.Empty);

        var task = RunRenderAsync(document.FilePath, pageIndex, effectiveDpi, effectiveRotation, password, generation, cts);
        TrackTask(task);
        return task;
    }

    public void CancelPendingWork()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _requestGeneration++;
            CancelActiveLocked();
        }

        if (IsLoading)
        {
            IsLoading = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Close()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _requestGeneration++;
            CancelActiveLocked();
            _activePassword = null;
        }

        CurrentDocument = null;
        CurrentPageIndex = 0;
        CurrentDpi = DefaultDpi;
        CurrentViewRotationDegrees = 0;
        CurrentPageResult = null;
        CurrentPageMetrics = null;
        LastError = null;
        IsLoading = false;
        _pageCache.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task WaitForIdleAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            Task[] snapshot;
            lock (_sync)
            {
                if (_inFlightTasks.Count == 0)
                {
                    return;
                }

                snapshot = [.. _inFlightTasks];
            }

            await Task.WhenAll(snapshot).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RunOpenAsync(
        string pdfFilePath,
        int initialPageIndex,
        int dpi,
        int rotationDegrees,
        string? password,
        long generation,
        CancellationTokenSource cts)
    {
        var token = cts.Token;
        var opId = _logger.BeginOperation("PdfPreview.Open");
        try
        {
            var inspectResult = await _rasterizer
                .InspectDocumentAsync(pdfFilePath, password, token)
                .ConfigureAwait(false);

            if (inspectResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "PdfPreview.Open", inspectResult.Error);
                await MarshalToUiAsync(() => ApplyFailureOnUiThread(generation, inspectResult.Error)).ConfigureAwait(false);
                return;
            }

            var doc = inspectResult.Value;
            var targetPageIndex = doc.PageCount > 0
                ? Math.Clamp(initialPageIndex, 0, doc.PageCount - 1)
                : 0;

            await MarshalToUiAsync(() => ApplyDocumentOpenedOnUiThread(generation, doc, targetPageIndex, dpi, rotationDegrees))
                .ConfigureAwait(false);

            if (!IsCurrentGeneration(generation) || token.IsCancellationRequested || doc.PageCount == 0)
            {
                _logger.CompleteOperation(opId, "PdfPreview.Open");
                return;
            }

            var renderResult = await _pageCache
                .GetOrRenderPageAsync(doc.FilePath, targetPageIndex, dpi, rotationDegrees, password, token)
                .ConfigureAwait(false);

            if (renderResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "PdfPreview.Open", renderResult.Error);
                await MarshalToUiAsync(() => ApplyFailureOnUiThread(generation, renderResult.Error)).ConfigureAwait(false);
                return;
            }

            _logger.CompleteOperation(opId, "PdfPreview.Open");
            await MarshalToUiAsync(() => ApplyPageRenderedOnUiThread(generation, targetPageIndex, dpi, rotationDegrees, renderResult.Value))
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, "PdfPreview.Open");
            await MarshalToUiAsync(() => ClearLoadingIfCurrentOnUiThread(generation)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(opId, "PdfPreview.Open", DiagnosticCodes.PdfRasterizationFailed, ex);
            var error = Diagnostic.Error(DiagnosticCodes.PdfRasterizationFailed, "Failed to open the PDF document.");
            await MarshalToUiAsync(() => ApplyFailureOnUiThread(generation, error)).ConfigureAwait(false);
        }
        finally
        {
            ReleaseCtsIfCurrent(cts);
        }
    }

    private async Task RunRenderAsync(
        string pdfFilePath,
        int pageIndex,
        int dpi,
        int rotationDegrees,
        string? password,
        long generation,
        CancellationTokenSource cts)
    {
        var token = cts.Token;
        var opId = _logger.BeginOperation("PdfPreview.RenderPage");
        try
        {
            var renderResult = await _pageCache
                .GetOrRenderPageAsync(pdfFilePath, pageIndex, dpi, rotationDegrees, password, token)
                .ConfigureAwait(false);

            if (renderResult.IsFailure)
            {
                _logger.LogDiagnostic(opId, "PdfPreview.RenderPage", renderResult.Error);
                await MarshalToUiAsync(() => ApplyFailureOnUiThread(generation, renderResult.Error)).ConfigureAwait(false);
                return;
            }

            _logger.CompleteOperation(opId, "PdfPreview.RenderPage");
            await MarshalToUiAsync(() => ApplyPageRenderedOnUiThread(generation, pageIndex, dpi, rotationDegrees, renderResult.Value))
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.CompleteOperation(opId, "PdfPreview.RenderPage");
            await MarshalToUiAsync(() => ClearLoadingIfCurrentOnUiThread(generation)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(opId, "PdfPreview.RenderPage", DiagnosticCodes.PdfRasterizationFailed, ex);
            var error = Diagnostic.Error(DiagnosticCodes.PdfRasterizationFailed, "Failed to render the requested PDF page.");
            await MarshalToUiAsync(() => ApplyFailureOnUiThread(generation, error)).ConfigureAwait(false);
        }
        finally
        {
            ReleaseCtsIfCurrent(cts);
        }
    }

    private void ApplyDocumentOpenedOnUiThread(
        long generation,
        PdfDocumentInfo document,
        int pageIndex,
        int dpi,
        int rotationDegrees)
    {
        if (!IsCurrentGeneration(generation))
        {
            return;
        }

        CurrentDocument = document;
        CurrentPageIndex = pageIndex;
        CurrentDpi = dpi;
        CurrentViewRotationDegrees = rotationDegrees;
        CurrentPageMetrics = pageIndex >= 0 && pageIndex < document.Pages.Length
            ? document.Pages[pageIndex]
            : null;
        LastError = null;
        IsLoading = document.PageCount > 0;
        DocumentOpened?.Invoke(this, document);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyPageRenderedOnUiThread(
        long generation,
        int pageIndex,
        int dpi,
        int rotationDegrees,
        RasterizedPageResult result)
    {
        if (!IsCurrentGeneration(generation))
        {
            return;
        }

        CurrentPageIndex = pageIndex;
        CurrentDpi = dpi;
        CurrentViewRotationDegrees = rotationDegrees;
        CurrentPageResult = result;
        CurrentPageMetrics = result.PageMetrics
            ?? (CurrentDocument is { } doc && pageIndex >= 0 && pageIndex < doc.Pages.Length
                ? doc.Pages[pageIndex]
                : CurrentPageMetrics);
        LastError = null;
        IsLoading = false;
        PageRendered?.Invoke(this, result);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyFailureOnUiThread(long generation, Diagnostic error)
    {
        if (!IsCurrentGeneration(generation))
        {
            return;
        }

        LastError = error;
        IsLoading = false;
        OperationFailed?.Invoke(this, error);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClearLoadingIfCurrentOnUiThread(long generation)
    {
        if (!IsCurrentGeneration(generation))
        {
            return;
        }

        IsLoading = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool IsCurrentGeneration(long generation)
    {
        lock (_sync)
        {
            return !_disposed && generation == _requestGeneration;
        }
    }

    private void CancelActiveLocked()
    {
        if (_activeCts is null)
        {
            return;
        }

        var cts = _activeCts;
        _activeCts = null;
        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void ReleaseCtsIfCurrent(CancellationTokenSource cts)
    {
        lock (_sync)
        {
            if (ReferenceEquals(_activeCts, cts))
            {
                _activeCts = null;
            }
        }

        cts.Dispose();
    }

    private void TrackTask(Task task)
    {
        lock (_sync)
        {
            if (!task.IsCompleted)
            {
                _inFlightTasks.Add(task);
            }
        }

        _ = task.ContinueWith(
            (t, state) =>
            {
                var self = (PdfPreviewCoordinator)state!;
                lock (self._sync)
                {
                    self._inFlightTasks.Remove(t);
                }
            },
            this,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private Task MarshalToUiAsync(Action action)
    {
        if (_uiDispatcher.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _uiDispatcher.Post(() =>
        {
            try
            {
                action();
                tcs.TrySetResult();
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
        return tcs.Task;
    }

    private static int NormalizeRotation(int degrees)
    {
        if (degrees % 90 != 0)
        {
            return 0;
        }

        return ((degrees % 360) + 360) % 360;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _requestGeneration++;
            CancelActiveLocked();
            _activePassword = null;
        }

        CurrentDocument = null;
        CurrentPageResult = null;
        CurrentPageMetrics = null;
        LastError = null;
        IsLoading = false;
        _pageCache.Clear();
    }
}
