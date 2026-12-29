using System.Collections.Immutable;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Input;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Layout.Text;
using SkiaSharp;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Interactive editor surface control bridging Avalonia keyboard, IME, and pointer events
/// to <see cref="EditorInputController"/> and rendering the line layout + caret.
/// </summary>
public sealed class EditorSurfaceControl : Control
{
    public static readonly DirectProperty<EditorSurfaceControl, EditorInputController?> InputControllerProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, EditorInputController?>(
            nameof(InputController),
            o => o.InputController,
            (o, v) => o.InputController = v);

    public static readonly DirectProperty<EditorSurfaceControl, SingleLineLayoutResult?> LayoutResultProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, SingleLineLayoutResult?>(
            nameof(LayoutResult),
            o => o.LayoutResult,
            (o, v) => o.LayoutResult = v);

    public static readonly DirectProperty<EditorSurfaceControl, ILinePreviewPainter?> PainterProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, ILinePreviewPainter?>(
            nameof(Painter),
            o => o.Painter,
            (o, v) => o.Painter = v);

    public static readonly DirectProperty<EditorSurfaceControl, double> ZoomFactorProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, double>(
            nameof(ZoomFactor),
            o => o.ZoomFactor,
            (o, v) => o.ZoomFactor = v);

    public static readonly DirectProperty<EditorSurfaceControl, double> PaddingPtProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, double>(
            nameof(PaddingPt),
            o => o.PaddingPt,
            (o, v) => o.PaddingPt = v);

    public static readonly DirectProperty<EditorSurfaceControl, LayoutSnapshot?> PagedLayoutProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, LayoutSnapshot?>(
            nameof(PagedLayout),
            o => o.PagedLayout,
            (o, v) => o.PagedLayout = v);

    public static readonly DirectProperty<EditorSurfaceControl, IPagedSurfacePainter?> PagedPainterProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, IPagedSurfacePainter?>(
            nameof(PagedPainter),
            o => o.PagedPainter,
            (o, v) => o.PagedPainter = v);

    public static readonly DirectProperty<EditorSurfaceControl, double> PageGapPtProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, double>(
            nameof(PageGapPt),
            o => o.PageGapPt,
            (o, v) => o.PageGapPt = v);

    public static readonly DirectProperty<EditorSurfaceControl, double> ViewportPaddingPtProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, double>(
            nameof(ViewportPaddingPt),
            o => o.ViewportPaddingPt,
            (o, v) => o.ViewportPaddingPt = v);

    public static readonly DirectProperty<EditorSurfaceControl, int> OverscanPagesProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, int>(
            nameof(OverscanPages),
            o => o.OverscanPages,
            (o, v) => o.OverscanPages = v);

    public static readonly DirectProperty<EditorSurfaceControl, Rect?> ExplicitViewportDipProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, Rect?>(
            nameof(ExplicitViewportDip),
            o => o.ExplicitViewportDip,
            (o, v) => o.ExplicitViewportDip = v);

    public static readonly DirectProperty<EditorSurfaceControl, InlineId?> PlaybackHighlightNodeIdProperty =
        AvaloniaProperty.RegisterDirect<EditorSurfaceControl, InlineId?>(
            nameof(PlaybackHighlightNodeId),
            o => o.PlaybackHighlightNodeId,
            (o, v) => o.PlaybackHighlightNodeId = v);

    private static readonly Typeface PreeditTypeface = new("Times New Roman", FontStyle.Normal, FontWeight.Normal);
    private static readonly Typeface IsonBadgeTypeface = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);
    private static readonly IBrush ActiveClusterFill = new SolidColorBrush(Color.FromArgb(26, 166, 38, 38));
    private static readonly IPen ActiveClusterPen = new Pen(new SolidColorBrush(Color.FromArgb(140, 166, 38, 38)), 1.0);
    private static readonly IBrush NeumeCaretBrush = new SolidColorBrush(Color.FromRgb(166, 38, 38));
    private static readonly IBrush IsonNoneFill = new SolidColorBrush(Color.FromArgb(24, 100, 116, 139));
    private static readonly IPen IsonNonePen = new Pen(new SolidColorBrush(Color.FromArgb(170, 100, 116, 139)), 1.2, DashStyle.Dash);
    private static readonly IBrush IsonNoneBadgeFill = new SolidColorBrush(Color.FromRgb(241, 245, 249));
    private static readonly IBrush IsonNoneBadgeText = new SolidColorBrush(Color.FromRgb(71, 85, 105));
    private static readonly IBrush IsonSetFill = new SolidColorBrush(Color.FromArgb(30, 185, 28, 28));
    private static readonly IPen IsonSetPen = new Pen(new SolidColorBrush(Color.FromArgb(180, 185, 28, 28)), 1.4);
    private static readonly IBrush IsonSetBadgeFill = new SolidColorBrush(Color.FromRgb(254, 226, 226));
    private static readonly IBrush IsonSetBadgeText = new SolidColorBrush(Color.FromRgb(153, 27, 27));
    private static readonly IBrush IsonStopFill = new SolidColorBrush(Color.FromArgb(34, 217, 119, 6));
    private static readonly IPen IsonStopPen = new Pen(new SolidColorBrush(Color.FromArgb(190, 217, 119, 6)), 1.4);
    private static readonly IBrush IsonStopBadgeFill = new SolidColorBrush(Color.FromRgb(254, 243, 199));
    private static readonly IBrush IsonStopBadgeText = new SolidColorBrush(Color.FromRgb(146, 64, 14));
    private static readonly IBrush SelectionFill = new SolidColorBrush(Color.FromArgb(64, 37, 99, 235));
    private static readonly IPen VisualTargetSelectedPen = new Pen(new SolidColorBrush(Color.FromArgb(200, 13, 148, 136)), 1.5);
    private static readonly IPen VisualTargetDraggingPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 217, 119, 6)), 1.8, DashStyle.Dash);
    private static readonly IBrush PlaybackHighlightFill = new SolidColorBrush(Color.FromArgb(64, 217, 155, 16));
    private static readonly IPen PlaybackHighlightPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 180, 120, 0)), 2.0);

    private const double DragThresholdDip = 1.0;
    private const int MaxOverscanPages = 4;
    private const double CaretScrollMarginDip = 24.0;

    private enum PointerDragMode
    {
        None = 0,
        SelectionDrag = 1,
        VisualAdjustmentPending = 2,
        VisualAdjustmentActive = 3,
    }

    private EditorInputController? _inputController;
    private SingleLineLayoutResult? _layoutResult;
    private ILinePreviewPainter? _painter;
    private LayoutSnapshot? _pagedLayout;
    private IPagedSurfacePainter? _pagedPainter;
    private PageViewportIndex _viewportIndex = PageViewportIndex.Empty;
    private ScrollViewer? _hostScrollViewer;
    private EditorTextInputMethodClient? _imeClient;
    private double _zoomFactor = 1.0;
    private double _paddingPt = 8.0;
    private double _pageGapPt = 16.0;
    private double _viewportPaddingPt = 20.0;
    private int _overscanPages = 1;
    private Rect? _explicitViewportDip;
    private InlineId? _playbackHighlightNodeId;
    private double? _desiredVerticalXPt;
    private bool _scrollToCaretPending;
    private bool _deferredScrollPosted;
    private PointerDragMode _pointerDragMode;
    private CaretPosition? _selectionAnchor;
    private VisualAdjustmentTarget? _pendingVisualTarget;
    private Point _dragStartDip;
    private double _dragFontSizePt = 24.0;
    private IPointer? _activePointer;

    public EditorSurfaceControl()
    {
        Focusable = true;
        ClipToBounds = true;
        AddHandler(TextInputMethodClientRequestedEvent, OnTextInputMethodClientRequested);
    }

    public EditorInputController? InputController
    {
        get => _inputController;
        set
        {
            if (ReferenceEquals(_inputController, value))
            {
                return;
            }

            if (_inputController is not null)
            {
                _inputController.Session.StateChanged -= OnSessionStateChanged;
                _inputController.NeumeMenuChanged -= OnNeumeMenuChanged;
            }

            _inputController = value;
            _imeClient = null;
            _desiredVerticalXPt = null;

            if (_inputController is not null)
            {
                _inputController.Session.StateChanged += OnSessionStateChanged;
                _inputController.NeumeMenuChanged += OnNeumeMenuChanged;
                _imeClient = new EditorTextInputMethodClient(this, _inputController, () => CaretRectDip);
            }

            InvalidateVisual();
        }
    }

    public LayoutSnapshot? PagedLayout
    {
        get => _pagedLayout;
        set
        {
            if (ReferenceEquals(_pagedLayout, value))
            {
                return;
            }

            _pagedLayout = value;
            RebuildViewportIndex();
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();

            if (_scrollToCaretPending && IsUsingPagedLayout)
            {
                _scrollToCaretPending = false;
                EnsureCaretVisible();
                ScheduleDeferredScrollToCaret();
            }
        }
    }

    public IPagedSurfacePainter? PagedPainter
    {
        get => _pagedPainter;
        set
        {
            if (ReferenceEquals(_pagedPainter, value))
            {
                return;
            }

            _pagedPainter = value;
            InvalidateVisual();
        }
    }

    public double PageGapPt
    {
        get => _pageGapPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "PageGapPt must be a finite non-negative number.");
            }

            if (_pageGapPt.Equals(value))
            {
                return;
            }

            _pageGapPt = value;
            RebuildViewportIndex();
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public double ViewportPaddingPt
    {
        get => _viewportPaddingPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "ViewportPaddingPt must be a finite non-negative number.");
            }

            if (_viewportPaddingPt.Equals(value))
            {
                return;
            }

            _viewportPaddingPt = value;
            RebuildViewportIndex();
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public int OverscanPages
    {
        get => _overscanPages;
        set
        {
            if (value is < 0 or > MaxOverscanPages)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"OverscanPages must be between 0 and {MaxOverscanPages}.");
            }

            if (_overscanPages == value)
            {
                return;
            }

            _overscanPages = value;
            InvalidateVisual();
        }
    }

    public Rect? ExplicitViewportDip
    {
        get => _explicitViewportDip;
        set
        {
            if (_explicitViewportDip == value)
            {
                return;
            }

            _explicitViewportDip = value;
            InvalidateVisual();
        }
    }

    public SingleLineLayoutResult? LayoutResult
    {
        get => _layoutResult;
        set
        {
            _layoutResult = value;
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public ILinePreviewPainter? Painter
    {
        get => _painter;
        set
        {
            _painter = value;
            InvalidateVisual();
        }
    }

    public double ZoomFactor
    {
        get => _zoomFactor;
        set
        {
            if (!double.IsFinite(value) || value <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "ZoomFactor must be positive.");
            }

            _zoomFactor = value;
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();
            if (IsUsingPagedLayout)
            {
                ScheduleDeferredScrollToCaret();
            }
        }
    }

    public double PaddingPt
    {
        get => _paddingPt;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "PaddingPt must be non-negative.");
            }

            _paddingPt = value;
            _imeClient?.NotifyUpdated();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public EditorInputDispatchResult? LastDispatchResult { get; private set; }

    public IsonLocalMarkerState? ActiveClusterIsonVisualState
        => _inputController?.Session.ActiveCluster is not null
            ? _inputController.Session.ActiveIsonStatus.LocalState
            : null;

    public Rect CaretRectDip => ComputeCaretRectDip();

    public bool IsCaretBarVisible
        => _inputController is not null && ShouldDrawCaretBar(_inputController.Session);

    public bool IsLyricsFieldVisible => ComputeLyricsFieldRectDip().HasValue;

    public Rect? LyricsFieldRectDip => ComputeLyricsFieldRectDip();

    public string LyricsFieldText => _inputController?.Session.LyricsState.DraftText ?? string.Empty;

    public bool IsEndOfSectionIndicatorVisible => _inputController?.Session.IsEndOfSectionIndicatorVisible ?? false;

    public bool IsUsingPagedLayout => _pagedLayout is not null && !_pagedLayout.Pages.IsEmpty;

    public PageViewportIndex ViewportIndex => _viewportIndex;

    public VisiblePageRange LastVisibleRange { get; private set; } = VisiblePageRange.Empty;

    public ImmutableArray<int> LastPaintedPageIndices { get; private set; } = ImmutableArray<int>.Empty;

    public int LastPaintedPageCount => LastPaintedPageIndices.Length;

    public double? DesiredVerticalXPt => _desiredVerticalXPt;

    public PagedCaretLocation? ResolveCaretLocationPt()
        => IsUsingPagedLayout && _inputController is not null
            ? PagedCaretNavigator.ResolveCaretLocation(_pagedLayout!, _inputController.Session.Caret)
            : null;

    public bool TryGetFragmentBoundsDip(BlockId blockId, InlineId inlineId, out Rect boundsDip)
    {
        if (IsUsingPagedLayout)
        {
            var found = PagedCaretNavigator.FindFragment(_pagedLayout!, blockId, inlineId);
            if (found is { } match && (uint)match.PageIndex < (uint)_viewportIndex.PageCount)
            {
                var ptRect = match.Fragment.Kind == LineFragmentKind.TextRun
                    ? match.Fragment.BoundsPt
                    : match.Fragment.CoreBoundsPt;
                var mapped = _viewportIndex.PageRectPtToDip(match.PageIndex, ptRect, _zoomFactor, ResolveSurfaceWidthDip());
                boundsDip = new Rect(mapped.X, mapped.Y, mapped.Width, mapped.Height);
                return true;
            }

            boundsDip = default;
            return false;
        }

        if (_layoutResult is not null)
        {
            var originOffset = new PointPt(
                _paddingPt - _layoutResult.Line.BoundsPt.Left,
                _paddingPt - _layoutResult.Line.BoundsPt.Top);
            foreach (var fragment in _layoutResult.Fragments)
            {
                if (fragment.BlockId == blockId && fragment.InlineId == inlineId)
                {
                    var ptRect = fragment.Kind == LineFragmentKind.TextRun
                        ? fragment.BoundsPt
                        : fragment.CoreBoundsPt;
                    var tl = ViewportCoordinateTransform.PointPtToDip(new PointPt(ptRect.Left, ptRect.Top), _zoomFactor, originOffset);
                    var br = ViewportCoordinateTransform.PointPtToDip(new PointPt(ptRect.Right, ptRect.Bottom), _zoomFactor, originOffset);
                    boundsDip = new Rect(tl.X, tl.Y, br.X - tl.X, br.Y - tl.Y);
                    return true;
                }
            }
        }

        boundsDip = default;
        return false;
    }

    public bool TryGetComponentBoundsDip(BlockId blockId, InlineId clusterId, ComponentId componentId, out Rect boundsDip)
    {
        if (IsUsingPagedLayout)
        {
            var found = PagedCaretNavigator.FindFragment(_pagedLayout!, blockId, clusterId);
            if (found is { } match && (uint)match.PageIndex < (uint)_viewportIndex.PageCount)
            {
                foreach (var comp in match.Fragment.Components)
                {
                    if (comp.ComponentId == componentId)
                    {
                        var mapped = _viewportIndex.PageRectPtToDip(match.PageIndex, comp.BoundsPt, _zoomFactor, ResolveSurfaceWidthDip());
                        boundsDip = new Rect(mapped.X, mapped.Y, mapped.Width, mapped.Height);
                        return true;
                    }
                }
            }

            boundsDip = default;
            return false;
        }

        if (_layoutResult is not null)
        {
            var originOffset = new PointPt(
                _paddingPt - _layoutResult.Line.BoundsPt.Left,
                _paddingPt - _layoutResult.Line.BoundsPt.Top);
            foreach (var fragment in _layoutResult.Fragments)
            {
                if (fragment.BlockId == blockId && fragment.InlineId == clusterId)
                {
                    foreach (var comp in fragment.Components)
                    {
                        if (comp.ComponentId == componentId)
                        {
                            var tl = ViewportCoordinateTransform.PointPtToDip(new PointPt(comp.BoundsPt.Left, comp.BoundsPt.Top), _zoomFactor, originOffset);
                            var br = ViewportCoordinateTransform.PointPtToDip(new PointPt(comp.BoundsPt.Right, comp.BoundsPt.Bottom), _zoomFactor, originOffset);
                            boundsDip = new Rect(tl.X, tl.Y, br.X - tl.X, br.Y - tl.Y);
                            return true;
                        }
                    }
                }
            }
        }

        boundsDip = default;
        return false;
    }

    public bool EnsureCaretVisible()
    {
        if (!IsUsingPagedLayout || _hostScrollViewer is null || _inputController is null)
        {
            return false;
        }

        var viewport = _hostScrollViewer.Viewport;
        if (viewport.Width <= 0.0 || viewport.Height <= 0.0)
        {
            return false;
        }

        var targetRect = _inputController.Session.Mode == EditorMode.Lyrics && ComputeLyricsFieldRectDip() is { } lyricsRect
            ? lyricsRect
            : CaretRectDip;

        var offset = _hostScrollViewer.Offset;
        var nextX = offset.X;
        var nextY = offset.Y;
        var marginY = Math.Min(CaretScrollMarginDip, viewport.Height * 0.25);
        var marginX = Math.Min(CaretScrollMarginDip, viewport.Width * 0.25);

        if (targetRect.Top - marginY < nextY)
        {
            nextY = Math.Max(0.0, targetRect.Top - marginY);
        }
        else if (targetRect.Bottom + marginY > nextY + viewport.Height)
        {
            nextY = Math.Max(0.0, targetRect.Bottom + marginY - viewport.Height);
        }

        if (targetRect.Left - marginX < nextX)
        {
            nextX = Math.Max(0.0, targetRect.Left - marginX);
        }
        else if (targetRect.Right + marginX > nextX + viewport.Width)
        {
            nextX = Math.Max(0.0, targetRect.Right + marginX - viewport.Width);
        }

        var maxY = Math.Max(0.0, _viewportIndex.GetTotalHeightDip(_zoomFactor) - viewport.Height);
        var maxX = Math.Max(0.0, ResolveSurfaceWidthDip() - viewport.Width);
        nextX = Math.Clamp(nextX, 0.0, maxX);
        nextY = Math.Clamp(nextY, 0.0, maxY);

        if (Math.Abs(nextX - offset.X) < 0.5 && Math.Abs(nextY - offset.Y) < 0.5)
        {
            return false;
        }

        _hostScrollViewer.Offset = new Vector(nextX, nextY);
        InvalidateVisual();
        return true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        DetachScrollViewer();

        _hostScrollViewer = this.FindAncestorOfType<ScrollViewer>();
        if (_hostScrollViewer is not null)
        {
            _hostScrollViewer.ScrollChanged += OnHostScrollChanged;
            _hostScrollViewer.PropertyChanged += OnHostScrollViewerPropertyChanged;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        DetachScrollViewer();
        base.OnDetachedFromVisualTree(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (IsUsingPagedLayout)
        {
            var contentWidthDip = _viewportIndex.GetContentWidthDip(_zoomFactor);
            var totalHeightDip = _viewportIndex.GetTotalHeightDip(_zoomFactor);
            var measuredWidth = double.IsFinite(availableSize.Width)
                ? Math.Max(contentWidthDip, availableSize.Width)
                : contentWidthDip;
            var measuredHeight = totalHeightDip;

            if (ComputeLyricsFieldRectDip() is { } pagedLyricsRect)
            {
                measuredWidth = Math.Max(measuredWidth, pagedLyricsRect.Right + 16.0);
                measuredHeight = Math.Max(measuredHeight, pagedLyricsRect.Bottom + 32.0);
            }

            return new Size(measuredWidth, measuredHeight);
        }

        var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        if (_layoutResult is null)
        {
            return new Size(320.0 * scale, 64.0 * scale);
        }

        var widthPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Width + (_paddingPt * 2.0));
        var heightPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Height + (_paddingPt * 2.0));
        var singleWidth = widthPt * scale;
        var singleHeight = heightPt * scale;

        if (ComputeLyricsFieldRectDip() is { } lyricsRect)
        {
            singleWidth = Math.Max(singleWidth, lyricsRect.Right + 16.0);
            singleHeight = Math.Max(singleHeight, lyricsRect.Bottom + 32.0);
        }

        return new Size(singleWidth, singleHeight);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        ArgumentNullException.ThrowIfNull(e);

        Focus();

        if (_inputController is not null &&
            (IsUsingPagedLayout || _layoutResult is not null) &&
            e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var dip = e.GetPosition(this);
            if (_inputController.ActiveNeumeMenu is { } openMenu)
            {
                var clickedItem = NeumeMenuOverlayRenderer.HitTest(openMenu, CaretRectDip, Bounds.Size, dip);
                if (clickedItem is not null)
                {
                    LastDispatchResult = _inputController.SelectNeumeMenuItem(
                        clickedItem,
                        replaceConflicting: (e.KeyModifiers & KeyModifiers.Shift) == KeyModifiers.Shift);
                    e.Handled = true;
                    return;
                }

                _inputController.DismissNeumeMenu();
            }

            _desiredVerticalXPt = null;
            var session = _inputController.Session;
            var exactHit = HitTestSurfaceDip(dip, snapToNearest: false);
            var hasShift = (e.KeyModifiers & KeyModifiers.Shift) == KeyModifiers.Shift;
            var hasAlt = (e.KeyModifiers & KeyModifiers.Alt) == KeyModifiers.Alt;

            VisualAdjustmentTarget? visualTarget = null;
            if (!hasShift && exactHit is not null)
            {
                visualTarget = exactHit.Kind switch
                {
                    HitTestKind.NeumeComponent when exactHit.ComponentId is { } compId =>
                        new VisualAdjustmentTarget(exactHit.BlockId, exactHit.InlineId, VisualAdjustmentTargetKind.Component, compId),
                    HitTestKind.Ison =>
                        new VisualAdjustmentTarget(exactHit.BlockId, exactHit.InlineId, VisualAdjustmentTargetKind.Ison),
                    HitTestKind.Lyrics when session.Mode != EditorMode.Lyrics =>
                        new VisualAdjustmentTarget(exactHit.BlockId, exactHit.InlineId, VisualAdjustmentTargetKind.Lyrics),
                    HitTestKind.NeumeCluster when hasAlt =>
                        new VisualAdjustmentTarget(exactHit.BlockId, exactHit.InlineId, VisualAdjustmentTargetKind.ClusterBase),
                    _ => null,
                };
            }

            if (visualTarget is not null)
            {
                session.HandleClick(CaretPosition.AfterInline(visualTarget.BlockId, visualTarget.ClusterId));
                session.SelectVisualTarget(visualTarget);
                _pointerDragMode = PointerDragMode.VisualAdjustmentPending;
                _pendingVisualTarget = visualTarget;
                _dragStartDip = dip;
                _dragFontSizePt = ResolveClusterFontSizePt(session.CurrentSnapshot.Document, visualTarget.BlockId, visualTarget.ClusterId);
                _activePointer = e.Pointer;
                e.Pointer.Capture(this);
            }
            else
            {
                var hit = exactHit ?? HitTestSurfaceDip(dip, snapToNearest: true);
                if (hit is not null)
                {
                    var targetCaret = !hasShift &&
                        session.Mode is EditorMode.Lyrics or EditorMode.Neume or EditorMode.Ison &&
                        hit.Kind is HitTestKind.NeumeCluster or HitTestKind.Lyrics or HitTestKind.NeumeComponent or HitTestKind.Ison
                        ? CaretPosition.AfterInline(hit.BlockId, hit.InlineId)
                        : hit.CaretPosition;

                    if (hasShift && session.Mode != EditorMode.Lyrics)
                    {
                        session.SetSelection(
                            new DocumentSelection(session.Selection.Anchor, targetCaret));
                        _selectionAnchor = session.Selection.Anchor;
                    }
                    else
                    {
                        session.HandleClick(targetCaret);
                        _selectionAnchor = targetCaret;
                    }

                    if (session.Mode != EditorMode.Lyrics)
                    {
                        _pointerDragMode = PointerDragMode.SelectionDrag;
                        _activePointer = e.Pointer;
                        e.Pointer.Capture(this);
                    }
                }
            }
        }

        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        ArgumentNullException.ThrowIfNull(e);

        if (_pointerDragMode == PointerDragMode.None ||
            _inputController is null ||
            (!IsUsingPagedLayout && _layoutResult is null) ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var session = _inputController.Session;
        var dip = e.GetPosition(this);

        if (_pointerDragMode == PointerDragMode.SelectionDrag)
        {
            var hit = HitTestSurfaceDip(dip, snapToNearest: true);
            if (hit is not null && _selectionAnchor is not null)
            {
                session.SetSelection(new DocumentSelection(_selectionAnchor, hit.CaretPosition));
                if (IsUsingPagedLayout)
                {
                    EnsureCaretVisible();
                }

                e.Handled = true;
            }

            return;
        }

        if (_pointerDragMode == PointerDragMode.VisualAdjustmentActive && !session.IsDraggingVisualAdjustment)
        {
            ResetPointerDrag(e.Pointer);
            return;
        }

        var dxDip = dip.X - _dragStartDip.X;
        var dyDip = dip.Y - _dragStartDip.Y;

        if (_pointerDragMode == PointerDragMode.VisualAdjustmentPending)
        {
            if (Math.Sqrt((dxDip * dxDip) + (dyDip * dyDip)) < DragThresholdDip)
            {
                return;
            }

            if (_pendingVisualTarget is null)
            {
                ResetPointerDrag(e.Pointer);
                return;
            }

            var beginResult = session.BeginVisualDrag(_pendingVisualTarget, _dragFontSizePt);
            if (beginResult.IsFailure)
            {
                ResetPointerDrag(e.Pointer);
                return;
            }

            _pointerDragMode = PointerDragMode.VisualAdjustmentActive;
        }

        var dipPerPtScaled = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        var deltaXPt = dxDip / dipPerPtScaled;
        var deltaYPt = dyDip / dipPerPtScaled;
        _ = session.UpdateVisualDragDeltaPt(deltaXPt, deltaYPt);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        ArgumentNullException.ThrowIfNull(e);

        if (_pointerDragMode == PointerDragMode.VisualAdjustmentActive &&
            _inputController is not null &&
            _inputController.Session.IsDraggingVisualAdjustment)
        {
            _ = _inputController.Session.CommitVisualDrag();
        }

        if (_pointerDragMode != PointerDragMode.None)
        {
            ResetPointerDrag(e.Pointer);
            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        if (_pointerDragMode == PointerDragMode.VisualAdjustmentActive &&
            _inputController?.Session.IsDraggingVisualAdjustment == true)
        {
            _inputController.Session.CancelVisualDrag();
        }

        ResetPointerDrag(null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        ArgumentNullException.ThrowIfNull(e);

        if (_inputController is null)
        {
            return;
        }

        var mapped = AvaloniaInputMapper.FromKeyEvent(e);
        if (IsUsingPagedLayout &&
            !_inputController.IsNeumeMenuOpen &&
            TryHandlePagedNavigationKeyDown(mapped))
        {
            LastDispatchResult = new EditorInputDispatchResult(EditorInputDispatchOutcome.Handled, true);
            e.Handled = true;
            return;
        }

        var isModifierOnly = mapped.Key == EditorKey.None;
        if (!isModifierOnly && !_inputController.Session.IsComposing)
        {
            _desiredVerticalXPt = null;
        }

        var result = _inputController.HandleKeyDown(mapped);
        LastDispatchResult = result;
        if (result.Handled)
        {
            _scrollToCaretPending = true;
            EnsureCaretVisible();
        }

        if (_pointerDragMode is PointerDragMode.VisualAdjustmentActive or PointerDragMode.VisualAdjustmentPending &&
            !_inputController.Session.IsDraggingVisualAdjustment &&
            mapped.Key == EditorKey.Escape)
        {
            ResetPointerDrag(_activePointer);
        }

        if (result.Handled)
        {
            e.Handled = true;
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        ArgumentNullException.ThrowIfNull(e);

        if (_inputController is null)
        {
            return;
        }

        _desiredVerticalXPt = null;
        var result = _inputController.HandleTextInput(new EditorTextInputEvent(e.Text ?? string.Empty));
        LastDispatchResult = result;
        if (result.Handled)
        {
            _scrollToCaretPending = true;
            EnsureCaretVisible();
            e.Handled = true;
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        ArgumentNullException.ThrowIfNull(context);

        if (IsUsingPagedLayout)
        {
            RenderPaged(context);
            return;
        }

        LastVisibleRange = VisiblePageRange.Empty;
        LastPaintedPageIndices = ImmutableArray<int>.Empty;

        if (_layoutResult is not null && _painter is not null)
        {
            context.Custom(new EditorSurfaceDrawOp(
                new Rect(Bounds.Size),
                _layoutResult.Line,
                _painter,
                _zoomFactor,
                _paddingPt));
        }

        if (_inputController is null)
        {
            return;
        }

        if (_layoutResult is not null && !_inputController.Session.Selection.IsCollapsed)
        {
            DrawSelectionHighlight(context, _layoutResult, _inputController.Session);
        }

        var highlightedClusterId = ResolveHighlightedClusterId(_inputController.Session);

        if (_layoutResult is not null && highlightedClusterId is { } activeClusterId)
        {
            foreach (var fragment in _layoutResult.Fragments)
            {
                if (fragment.InlineId == activeClusterId)
                {
                    var originOffset = new PointPt(
                        _paddingPt - _layoutResult.Line.BoundsPt.Left,
                        _paddingPt - _layoutResult.Line.BoundsPt.Top);
                    var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Left - 2.0, fragment.CoreBoundsPt.Top - 2.0),
                        _zoomFactor,
                        originOffset);
                    var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Right + 2.0, fragment.CoreBoundsPt.Bottom + 2.0),
                        _zoomFactor,
                        originOffset);
                    var highlightRect = new Rect(
                        topLeftDip.X,
                        topLeftDip.Y,
                        Math.Max(4.0, bottomRightDip.X - topLeftDip.X),
                        Math.Max(4.0, bottomRightDip.Y - topLeftDip.Y));

                    if (_inputController.Session.Mode == EditorMode.Ison)
                    {
                        var isonStatus = _inputController.Session.ActiveIsonStatus;
                        var (fill, pen, badgeFill, badgeTextBrush, badgeLabel) = isonStatus.LocalState switch
                        {
                            IsonLocalMarkerState.Set => (
                                IsonSetFill,
                                IsonSetPen,
                                IsonSetBadgeFill,
                                IsonSetBadgeText,
                                $"Set: {isonStatus.LocalPitch?.StepName ?? "?"}"),
                            IsonLocalMarkerState.Stop => (
                                IsonStopFill,
                                IsonStopPen,
                                IsonStopBadgeFill,
                                IsonStopBadgeText,
                                "Stop"),
                            _ => (
                                IsonNoneFill,
                                IsonNonePen,
                                IsonNoneBadgeFill,
                                IsonNoneBadgeText,
                                "No marker"),
                        };

                        context.DrawRectangle(fill, pen, highlightRect, 3, 3);

                        var badgeText = new FormattedText(
                            badgeLabel,
                            CultureInfo.CurrentUICulture,
                            FlowDirection.LeftToRight,
                            IsonBadgeTypeface,
                            10.0,
                            badgeTextBrush);
                        var badgeWidth = Math.Max(26.0, badgeText.Width + 8.0);
                        var badgeHeight = Math.Max(14.0, badgeText.Height + 2.0);
                        var badgeX = Math.Max(2.0, highlightRect.X);
                        var badgeY = Math.Max(2.0, highlightRect.Y - badgeHeight - 3.0);
                        var badgeRect = new Rect(badgeX, badgeY, badgeWidth, badgeHeight);
                        context.DrawRectangle(badgeFill, pen, badgeRect, 3, 3);
                        context.DrawText(badgeText, new Point(badgeRect.X + 4.0, badgeRect.Y + 1.0));
                    }
                    else
                    {
                        context.DrawRectangle(ActiveClusterFill, ActiveClusterPen, highlightRect, 3, 3);
                    }

                    break;
                }
            }
        }

        if (_layoutResult is not null && _playbackHighlightNodeId is { } playbackNodeId)
        {
            DrawSingleLinePlaybackHighlight(context, _layoutResult, playbackNodeId);
        }

        if (_inputController.Session.Mode == EditorMode.Lyrics)
        {
            LyricsOverlayRenderer.Render(context, _layoutResult, _inputController.Session, _zoomFactor, _paddingPt);
            return;
        }

        if (_layoutResult is not null &&
            (_inputController.Session.ActiveVisualDrag?.Target ?? _inputController.Session.SelectedVisualTarget) is { } visualTarget)
        {
            DrawVisualTargetHighlight(
                context,
                _layoutResult,
                visualTarget,
                _inputController.Session.IsDraggingVisualAdjustment);
        }

        var caretRect = CaretRectDip;
        if (ShouldDrawCaretBar(_inputController.Session))
        {
            var caretBrush = GetCaretBrush(_inputController.Session.Mode);
            context.FillRectangle(caretBrush, caretRect);
        }

        if (_inputController.Session.IsComposing)
        {
            var preeditText = new FormattedText(
                _inputController.Session.PreeditText,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                PreeditTypeface,
                14.0 * _zoomFactor,
                Brushes.Purple);
            var badgeRect = new Rect(
                caretRect.X + 3,
                caretRect.Y,
                Math.Max(12, preeditText.Width + 6),
                Math.Max(18, preeditText.Height + 2));
            context.DrawRectangle(Brushes.Lavender, new Pen(Brushes.Purple, 1), badgeRect, 2, 2);
            context.DrawText(preeditText, new Point(badgeRect.X + 3, badgeRect.Y + 1));
        }

        if (_inputController.ActiveNeumeMenu is { } activeNeumeMenu)
        {
            NeumeMenuOverlayRenderer.Render(context, activeNeumeMenu, caretRect, Bounds.Size);
        }
    }

    private void OnTextInputMethodClientRequested(object? sender, TextInputMethodClientRequestedEventArgs e)
    {
        if (_inputController is null)
        {
            return;
        }

        _imeClient ??= new EditorTextInputMethodClient(this, _inputController, () => CaretRectDip);
        e.Client = _imeClient;
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        _imeClient?.NotifyUpdated();
        if (_inputController?.Session.Mode == EditorMode.Lyrics)
        {
            InvalidateMeasure();
        }

        InvalidateVisual();
    }

    private void OnNeumeMenuChanged(object? sender, EventArgs e)
    {
        InvalidateVisual();
    }

    private Rect? ComputeLyricsFieldRectDip()
        => IsUsingPagedLayout
            ? LyricsOverlayRenderer.ComputePagedFieldRectDip(
                _pagedLayout,
                _viewportIndex,
                ResolveSurfaceWidthDip(),
                _inputController?.Session,
                _zoomFactor)
            : LyricsOverlayRenderer.ComputeFieldRectDip(
                _layoutResult,
                _inputController?.Session,
                _zoomFactor,
                _paddingPt);

    private void DrawSelectionHighlight(
        DrawingContext context,
        SingleLineLayoutResult layout,
        EditorSession session)
    {
        if (layout.Fragments.IsEmpty)
        {
            return;
        }

        var doc = session.CurrentSnapshot.Document;
        if (!FreeTextEditPlanner.TryOrderSelection(doc, session.Selection, out var startCaret, out var endCaret))
        {
            return;
        }

        var displayedBlockId = layout.Fragments[0].BlockId;
        var displayedBlockIdx = -1;
        var startBlockIdx = -1;
        var endBlockIdx = -1;
        FlowParagraph? displayedPara = null;

        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            var block = doc.Blocks[i];
            if (block.Id == displayedBlockId)
            {
                displayedBlockIdx = i;
                displayedPara = block as FlowParagraph;
            }

            if (block.Id == startCaret.BlockId)
            {
                startBlockIdx = i;
            }

            if (block.Id == endCaret.BlockId)
            {
                endBlockIdx = i;
            }
        }

        if (displayedPara is null || displayedBlockIdx < startBlockIdx || displayedBlockIdx > endBlockIdx)
        {
            return;
        }

        var startInlineIdx = displayedBlockIdx == startBlockIdx && startCaret.InlineId is { } sId
            ? IndexOfInline(displayedPara, sId)
            : -1;
        var endInlineIdx = displayedBlockIdx == endBlockIdx && endCaret.InlineId is { } eId
            ? IndexOfInline(displayedPara, eId)
            : -1;

        var originOffset = new PointPt(
            _paddingPt - layout.Line.BoundsPt.Left,
            _paddingPt - layout.Line.BoundsPt.Top);

        foreach (var fragment in layout.Fragments)
        {
            if (fragment.Kind == LineFragmentKind.SoftLineBreak || fragment.BlockId != displayedBlockId)
            {
                continue;
            }

            var inlineIdx = IndexOfInline(displayedPara, fragment.InlineId);
            if (inlineIdx < 0)
            {
                continue;
            }

            if (fragment.Kind == LineFragmentKind.TextRun && fragment.ShapedText is not null && fragment.GraphemeLength > 0)
            {
                var sliceStart = displayedBlockIdx > startBlockIdx
                    ? 0
                    : startCaret.InlineId is null
                        ? (startCaret.Boundary == InlineBoundary.Before ? 0 : fragment.GraphemeLength)
                        : inlineIdx > startInlineIdx
                            ? 0
                            : inlineIdx < startInlineIdx
                                ? fragment.GraphemeLength
                                : startCaret.Boundary switch
                                {
                                    InlineBoundary.Before => 0,
                                    InlineBoundary.After => fragment.GraphemeLength,
                                    _ => Math.Clamp(startCaret.GraphemeOffset, 0, fragment.GraphemeLength),
                                };

                var sliceEnd = displayedBlockIdx < endBlockIdx
                    ? fragment.GraphemeLength
                    : endCaret.InlineId is null
                        ? (endCaret.Boundary == InlineBoundary.After ? fragment.GraphemeLength : 0)
                        : inlineIdx < endInlineIdx
                            ? fragment.GraphemeLength
                            : inlineIdx > endInlineIdx
                                ? 0
                                : endCaret.Boundary switch
                                {
                                    InlineBoundary.Before => 0,
                                    InlineBoundary.After => fragment.GraphemeLength,
                                    _ => Math.Clamp(endCaret.GraphemeOffset, 0, fragment.GraphemeLength),
                                };

                if (sliceStart < sliceEnd)
                {
                    var leftPt = fragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fragment.ShapedText, sliceStart);
                    var rightPt = fragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fragment.ShapedText, sliceEnd);
                    var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(leftPt, fragment.BoundsPt.Top),
                        _zoomFactor,
                        originOffset);
                    var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(rightPt, fragment.BoundsPt.Bottom),
                        _zoomFactor,
                        originOffset);
                    context.FillRectangle(
                        SelectionFill,
                        new Rect(
                            topLeftDip.X,
                            topLeftDip.Y,
                            Math.Max(2.0, bottomRightDip.X - topLeftDip.X),
                            Math.Max(12.0, bottomRightDip.Y - topLeftDip.Y)));
                }
            }
            else
            {
                var afterStart = displayedBlockIdx > startBlockIdx
                    || (startCaret.InlineId is null && startCaret.Boundary == InlineBoundary.Before)
                    || (startInlineIdx >= 0 && (inlineIdx > startInlineIdx || (inlineIdx == startInlineIdx && startCaret.Boundary == InlineBoundary.Before)));
                var beforeEnd = displayedBlockIdx < endBlockIdx
                    || (endCaret.InlineId is null && endCaret.Boundary == InlineBoundary.After)
                    || (endInlineIdx >= 0 && (inlineIdx < endInlineIdx || (inlineIdx == endInlineIdx && endCaret.Boundary == InlineBoundary.After)));

                if (afterStart && beforeEnd)
                {
                    var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Left, fragment.CoreBoundsPt.Top),
                        _zoomFactor,
                        originOffset);
                    var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Right, fragment.CoreBoundsPt.Bottom),
                        _zoomFactor,
                        originOffset);
                    context.FillRectangle(
                        SelectionFill,
                        new Rect(
                            topLeftDip.X,
                            topLeftDip.Y,
                            Math.Max(4.0, bottomRightDip.X - topLeftDip.X),
                            Math.Max(12.0, bottomRightDip.Y - topLeftDip.Y)));
                }
            }
        }
    }

    private static int IndexOfInline(FlowParagraph paragraph, InlineId inlineId)
    {
        for (var i = 0; i < paragraph.Inlines.Length; i++)
        {
            if (paragraph.Inlines[i].Id == inlineId)
            {
                return i;
            }
        }

        return -1;
    }

    private Rect ComputeCaretRectDip()
    {
        if (_inputController is not null &&
            _inputController.Session.Mode == EditorMode.Lyrics &&
            ComputeLyricsFieldRectDip() is { } lyricsFieldRect)
        {
            return LyricsOverlayRenderer.ComputeCaretRectDip(
                lyricsFieldRect,
                _inputController.Session,
                _zoomFactor);
        }

        var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        if (IsUsingPagedLayout && _inputController is not null)
        {
            var location = PagedCaretNavigator.ResolveCaretLocation(_pagedLayout!, _inputController.Session.Caret);
            if (location is not null && (uint)location.PageIndex < (uint)_viewportIndex.PageCount)
            {
                var mapped = _viewportIndex.PageRectPtToDip(
                    location.PageIndex,
                    location.CaretRectPt,
                    _zoomFactor,
                    ResolveSurfaceWidthDip());
                return new Rect(
                    mapped.X,
                    mapped.Y,
                    Math.Max(2.0, mapped.Width),
                    Math.Max(12.0, mapped.Height));
            }
        }

        if (_layoutResult is null || _inputController is null)
        {
            return new Rect(_paddingPt * scale, _paddingPt * scale, Math.Max(2.0, 1.5 * scale), 16.0 * scale);
        }

        var originOffset = new PointPt(
            _paddingPt - _layoutResult.Line.BoundsPt.Left,
            _paddingPt - _layoutResult.Line.BoundsPt.Top);

        var rectPt = LineHitTester.ResolveCaretRectPt(_layoutResult, _inputController.Session.Caret);
        var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
            new PointPt(rectPt.Left, rectPt.Top),
            _zoomFactor,
            originOffset);

        return new Rect(
            topLeftDip.X,
            topLeftDip.Y,
            Math.Max(2.0, rectPt.Width * scale),
            Math.Max(12.0, rectPt.Height * scale));
    }

    private void ResetPointerDrag(IPointer? pointer)
    {
        if (pointer is not null && ReferenceEquals(pointer.Captured, this))
        {
            pointer.Capture(null);
        }

        _pointerDragMode = PointerDragMode.None;
        _selectionAnchor = null;
        _pendingVisualTarget = null;
        _activePointer = null;
    }

    private void DrawVisualTargetHighlight(
        DrawingContext context,
        SingleLineLayoutResult layout,
        VisualAdjustmentTarget target,
        bool isDragging)
    {
        foreach (var fragment in layout.Fragments)
        {
            if (fragment.BlockId != target.BlockId || fragment.InlineId != target.ClusterId)
            {
                continue;
            }

            RectPt? targetRectPt = target.Kind switch
            {
                VisualAdjustmentTargetKind.Component when target.ComponentId is { } compId =>
                    fragment.Components.FirstOrDefault(c => c.ComponentId == compId)?.BoundsPt,
                VisualAdjustmentTargetKind.Ison => fragment.IsonBoundsPt,
                VisualAdjustmentTargetKind.Lyrics => fragment.LyricsBoundsPt,
                VisualAdjustmentTargetKind.ClusterBase => fragment.CoreBoundsPt,
                _ => null,
            };

            if (targetRectPt is not { } rectPt)
            {
                break;
            }

            var originOffset = new PointPt(
                _paddingPt - layout.Line.BoundsPt.Left,
                _paddingPt - layout.Line.BoundsPt.Top);
            var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                new PointPt(rectPt.Left - 2.0, rectPt.Top - 2.0),
                _zoomFactor,
                originOffset);
            var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                new PointPt(rectPt.Right + 2.0, rectPt.Bottom + 2.0),
                _zoomFactor,
                originOffset);
            var rectDip = new Rect(
                topLeftDip.X,
                topLeftDip.Y,
                Math.Max(4.0, bottomRightDip.X - topLeftDip.X),
                Math.Max(4.0, bottomRightDip.Y - topLeftDip.Y));

            context.DrawRectangle(
                null,
                isDragging ? VisualTargetDraggingPen : VisualTargetSelectedPen,
                rectDip,
                2,
                2);
            break;
        }
    }

    private void RenderPaged(DrawingContext context)
    {
        var layout = _pagedLayout!;
        var viewport = ResolveCurrentViewportDip();
        var surfaceWidthDip = ResolveSurfaceWidthDip();
        var range = _viewportIndex.GetVisiblePageRange(viewport.Top, viewport.Bottom, _zoomFactor, _overscanPages);

        LastVisibleRange = range;
        LastPaintedPageIndices = range.ToRenderIndices();

        if (!range.IsEmpty && _pagedPainter is not null)
        {
            var slices = ImmutableArray.CreateBuilder<PagedDocumentSurfaceControl.PageDrawSlice>(range.RenderCount);
            for (var i = 0; i < LastPaintedPageIndices.Length; i++)
            {
                var pageIndex = LastPaintedPageIndices[i];
                if ((uint)pageIndex >= (uint)layout.Pages.Length)
                {
                    continue;
                }

                var page = layout.Pages[pageIndex];
                var pageRectDip = _viewportIndex.GetPageRectDip(pageIndex, _zoomFactor, surfaceWidthDip);
                slices.Add(new PagedDocumentSurfaceControl.PageDrawSlice(page, pageRectDip));
            }

            var sliceArray = slices.ToImmutable();
            if (!sliceArray.IsEmpty)
            {
                for (var i = 0; i < sliceArray.Length; i++)
                {
                    _pagedPainter.PreparePage(layout, sliceArray[i].Page);
                }

                context.Custom(new PagedDocumentSurfaceControl.PagedSurfaceDrawOp(
                    new Rect(Bounds.Size),
                    layout,
                    sliceArray,
                    _pagedPainter,
                    _zoomFactor));
            }
        }

        if (_inputController is null)
        {
            return;
        }

        var session = _inputController.Session;
        if (!session.Selection.IsCollapsed && !range.IsEmpty)
        {
            DrawPagedSelectionHighlight(context, layout, session, surfaceWidthDip);
        }

        var highlightedClusterId = ResolveHighlightedClusterId(session);

        if (highlightedClusterId is { } activeClusterId &&
            PagedCaretNavigator.FindClusterFragment(layout, activeClusterId) is { } activeMatch &&
            activeMatch.PageIndex >= range.FirstRenderPageIndex &&
            activeMatch.PageIndex <= range.LastRenderPageIndex)
        {
            var frag = activeMatch.Fragment;
            var highlightPt = new RectPt(
                frag.CoreBoundsPt.Left - 2.0,
                frag.CoreBoundsPt.Top - 2.0,
                Math.Max(4.0, frag.CoreBoundsPt.Width + 4.0),
                Math.Max(4.0, frag.CoreBoundsPt.Height + 4.0));
            var mapped = _viewportIndex.PageRectPtToDip(activeMatch.PageIndex, highlightPt, _zoomFactor, surfaceWidthDip);
            var highlightRect = new Rect(mapped.X, mapped.Y, Math.Max(4.0, mapped.Width), Math.Max(4.0, mapped.Height));

            if (session.Mode == EditorMode.Ison)
            {
                DrawIsonHighlight(context, session, highlightRect);
            }
            else
            {
                context.DrawRectangle(ActiveClusterFill, ActiveClusterPen, highlightRect, 3, 3);
            }
        }

        if (_playbackHighlightNodeId is { } pagedPlaybackNodeId && !range.IsEmpty)
        {
            DrawPagedPlaybackHighlight(context, layout, pagedPlaybackNodeId, range, surfaceWidthDip);
        }

        if (session.Mode == EditorMode.Lyrics)
        {
            LyricsOverlayRenderer.RenderPaged(context, layout, _viewportIndex, surfaceWidthDip, session, _zoomFactor, _paddingPt);
            return;
        }

        if ((session.ActiveVisualDrag?.Target ?? session.SelectedVisualTarget) is { } visualTarget)
        {
            DrawPagedVisualTargetHighlight(
                context,
                layout,
                visualTarget,
                session.IsDraggingVisualAdjustment,
                range,
                surfaceWidthDip);
        }

        var caretRect = CaretRectDip;
        if (ShouldDrawCaretBar(session))
        {
            context.FillRectangle(GetCaretBrush(session.Mode), caretRect);
        }

        if (session.IsComposing)
        {
            DrawPreeditBadge(context, session.PreeditText, caretRect);
        }

        if (_inputController.ActiveNeumeMenu is { } activePagedNeumeMenu)
        {
            NeumeMenuOverlayRenderer.Render(context, activePagedNeumeMenu, caretRect, Bounds.Size);
        }
    }

    private void DrawPagedSelectionHighlight(
        DrawingContext context,
        LayoutSnapshot layout,
        EditorSession session,
        double surfaceWidthDip)
    {
        var doc = session.CurrentSnapshot.Document;
        if (!FreeTextEditPlanner.TryOrderSelection(doc, session.Selection, out var startCaret, out var endCaret))
        {
            return;
        }

        for (var i = 0; i < LastPaintedPageIndices.Length; i++)
        {
            var pageIndex = LastPaintedPageIndices[i];
            if ((uint)pageIndex >= (uint)layout.Pages.Length)
            {
                continue;
            }

            var page = layout.Pages[pageIndex];
            foreach (var fragment in page.Fragments)
            {
                if (fragment.Kind == LineFragmentKind.SoftLineBreak)
                {
                    continue;
                }

                if (fragment.Kind == LineFragmentKind.TextRun && fragment.ShapedText is not null && fragment.GraphemeLength > 0)
                {
                    var fragStart = CaretPosition.InText(fragment.BlockId, fragment.InlineId, fragment.GraphemeStartOffset, TextAffinity.Leading);
                    var fragEnd = CaretPosition.InText(fragment.BlockId, fragment.InlineId, fragment.GraphemeEndOffset, TextAffinity.Trailing);

                    if (CaretNavigator.Compare(doc, fragEnd, startCaret) <= 0 ||
                        CaretNavigator.Compare(doc, fragStart, endCaret) >= 0)
                    {
                        continue;
                    }

                    var sliceStart = fragment.GraphemeStartOffset;
                    if (CaretNavigator.Compare(doc, fragStart, startCaret) < 0 &&
                        startCaret.BlockId == fragment.BlockId &&
                        startCaret.InlineId == fragment.InlineId &&
                        startCaret.Boundary == InlineBoundary.TextOffset)
                    {
                        sliceStart = Math.Clamp(startCaret.GraphemeOffset, fragment.GraphemeStartOffset, fragment.GraphemeEndOffset);
                    }

                    var sliceEnd = fragment.GraphemeEndOffset;
                    if (CaretNavigator.Compare(doc, fragEnd, endCaret) > 0 &&
                        endCaret.BlockId == fragment.BlockId &&
                        endCaret.InlineId == fragment.InlineId &&
                        endCaret.Boundary == InlineBoundary.TextOffset)
                    {
                        sliceEnd = Math.Clamp(endCaret.GraphemeOffset, fragment.GraphemeStartOffset, fragment.GraphemeEndOffset);
                    }

                    if (sliceStart < sliceEnd)
                    {
                        var localStart = sliceStart - fragment.GraphemeStartOffset;
                        var localEnd = sliceEnd - fragment.GraphemeStartOffset;
                        var leftPt = fragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fragment.ShapedText, localStart);
                        var rightPt = fragment.OriginPt.X + ShapedTextMetrics.GetCaretXPt(fragment.ShapedText, localEnd);
                        var mapped = _viewportIndex.PageRectPtToDip(
                            pageIndex,
                            new RectPt(leftPt, fragment.BoundsPt.Top, Math.Max(0.5, rightPt - leftPt), fragment.BoundsPt.Height),
                            _zoomFactor,
                            surfaceWidthDip);
                        context.FillRectangle(
                            SelectionFill,
                            new Rect(mapped.X, mapped.Y, Math.Max(2.0, mapped.Width), Math.Max(12.0, mapped.Height)));
                    }
                }
                else
                {
                    var fragBefore = CaretPosition.BeforeInline(fragment.BlockId, fragment.InlineId);
                    var fragAfter = CaretPosition.AfterInline(fragment.BlockId, fragment.InlineId);
                    if (CaretNavigator.Compare(doc, fragBefore, startCaret) >= 0 &&
                        CaretNavigator.Compare(doc, fragAfter, endCaret) <= 0)
                    {
                        var mapped = _viewportIndex.PageRectPtToDip(
                            pageIndex,
                            fragment.CoreBoundsPt,
                            _zoomFactor,
                            surfaceWidthDip);
                        context.FillRectangle(
                            SelectionFill,
                            new Rect(mapped.X, mapped.Y, Math.Max(4.0, mapped.Width), Math.Max(12.0, mapped.Height)));
                    }
                }
            }
        }
    }

    private void DrawPagedVisualTargetHighlight(
        DrawingContext context,
        LayoutSnapshot layout,
        VisualAdjustmentTarget target,
        bool isDragging,
        VisiblePageRange range,
        double surfaceWidthDip)
    {
        var found = PagedCaretNavigator.FindFragment(layout, target.BlockId, target.ClusterId);
        if (found is not { } match ||
            match.PageIndex < range.FirstRenderPageIndex ||
            match.PageIndex > range.LastRenderPageIndex)
        {
            return;
        }

        var fragment = match.Fragment;
        RectPt? targetRectPt = target.Kind switch
        {
            VisualAdjustmentTargetKind.Component when target.ComponentId is { } compId =>
                fragment.Components.FirstOrDefault(c => c.ComponentId == compId)?.BoundsPt,
            VisualAdjustmentTargetKind.Ison => fragment.IsonBoundsPt,
            VisualAdjustmentTargetKind.Lyrics => fragment.LyricsBoundsPt,
            VisualAdjustmentTargetKind.ClusterBase => fragment.CoreBoundsPt,
            _ => null,
        };

        if (targetRectPt is not { } rectPt)
        {
            return;
        }

        var expanded = new RectPt(rectPt.Left - 2.0, rectPt.Top - 2.0, rectPt.Width + 4.0, rectPt.Height + 4.0);
        var mapped = _viewportIndex.PageRectPtToDip(match.PageIndex, expanded, _zoomFactor, surfaceWidthDip);
        context.DrawRectangle(
            null,
            isDragging ? VisualTargetDraggingPen : VisualTargetSelectedPen,
            new Rect(mapped.X, mapped.Y, Math.Max(4.0, mapped.Width), Math.Max(4.0, mapped.Height)),
            2,
            2);
    }

    public InlineId? PlaybackHighlightNodeId
    {
        get => _playbackHighlightNodeId;
        set
        {
            if (_playbackHighlightNodeId == value)
            {
                return;
            }

            _playbackHighlightNodeId = value;
            InvalidateVisual();
        }
    }

    public Rect? PlaybackHighlightRectDip => ComputePlaybackHighlightRectDip();

    private Rect? ComputePlaybackHighlightRectDip()
    {
        if (_playbackHighlightNodeId is not { } nodeId)
        {
            return null;
        }

        if (IsUsingPagedLayout && _pagedLayout is not null)
        {
            var match = PagedCaretNavigator.FindClusterFragment(_pagedLayout, nodeId);
            if (match is not { } found)
            {
                return null;
            }

            var frag = found.Fragment;
            var highlightPt = new RectPt(
                frag.CoreBoundsPt.Left - 3.0,
                frag.CoreBoundsPt.Top - 3.0,
                Math.Max(6.0, frag.CoreBoundsPt.Width + 6.0),
                Math.Max(6.0, frag.CoreBoundsPt.Height + 6.0));
            var mapped = _viewportIndex.PageRectPtToDip(found.PageIndex, highlightPt, _zoomFactor, ResolveSurfaceWidthDip());
            return new Rect(mapped.X, mapped.Y, Math.Max(6.0, mapped.Width), Math.Max(6.0, mapped.Height));
        }

        if (_layoutResult is not null)
        {
            foreach (var fragment in _layoutResult.Fragments)
            {
                if (fragment.InlineId == nodeId)
                {
                    var originOffset = new PointPt(
                        _paddingPt - _layoutResult.Line.BoundsPt.Left,
                        _paddingPt - _layoutResult.Line.BoundsPt.Top);
                    var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Left - 3.0, fragment.CoreBoundsPt.Top - 3.0),
                        _zoomFactor,
                        originOffset);
                    var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                        new PointPt(fragment.CoreBoundsPt.Right + 3.0, fragment.CoreBoundsPt.Bottom + 3.0),
                        _zoomFactor,
                        originOffset);
                    return new Rect(
                        topLeftDip.X,
                        topLeftDip.Y,
                        Math.Max(6.0, bottomRightDip.X - topLeftDip.X),
                        Math.Max(6.0, bottomRightDip.Y - topLeftDip.Y));
                }
            }
        }

        return null;
    }

    private void DrawSingleLinePlaybackHighlight(
        DrawingContext context,
        SingleLineLayoutResult layout,
        InlineId nodeId)
    {
        foreach (var fragment in layout.Fragments)
        {
            if (fragment.InlineId != nodeId)
            {
                continue;
            }

            var originOffset = new PointPt(
                _paddingPt - layout.Line.BoundsPt.Left,
                _paddingPt - layout.Line.BoundsPt.Top);
            var topLeftDip = ViewportCoordinateTransform.PointPtToDip(
                new PointPt(fragment.CoreBoundsPt.Left - 3.0, fragment.CoreBoundsPt.Top - 3.0),
                _zoomFactor,
                originOffset);
            var bottomRightDip = ViewportCoordinateTransform.PointPtToDip(
                new PointPt(fragment.CoreBoundsPt.Right + 3.0, fragment.CoreBoundsPt.Bottom + 3.0),
                _zoomFactor,
                originOffset);
            var rect = new Rect(
                topLeftDip.X,
                topLeftDip.Y,
                Math.Max(6.0, bottomRightDip.X - topLeftDip.X),
                Math.Max(6.0, bottomRightDip.Y - topLeftDip.Y));
            context.DrawRectangle(PlaybackHighlightFill, PlaybackHighlightPen, rect, 4, 4);
            break;
        }
    }

    private void DrawPagedPlaybackHighlight(
        DrawingContext context,
        LayoutSnapshot layout,
        InlineId nodeId,
        VisiblePageRange range,
        double surfaceWidthDip)
    {
        if (PagedCaretNavigator.FindClusterFragment(layout, nodeId) is not { } match ||
            match.PageIndex < range.FirstRenderPageIndex ||
            match.PageIndex > range.LastRenderPageIndex)
        {
            return;
        }

        var frag = match.Fragment;
        var highlightPt = new RectPt(
            frag.CoreBoundsPt.Left - 3.0,
            frag.CoreBoundsPt.Top - 3.0,
            Math.Max(6.0, frag.CoreBoundsPt.Width + 6.0),
            Math.Max(6.0, frag.CoreBoundsPt.Height + 6.0));
        var mapped = _viewportIndex.PageRectPtToDip(match.PageIndex, highlightPt, _zoomFactor, surfaceWidthDip);
        var rect = new Rect(mapped.X, mapped.Y, Math.Max(6.0, mapped.Width), Math.Max(6.0, mapped.Height));
        context.DrawRectangle(PlaybackHighlightFill, PlaybackHighlightPen, rect, 4, 4);
    }

    private static void DrawIsonHighlight(DrawingContext context, EditorSession session, Rect highlightRect)
    {
        var isonStatus = session.ActiveIsonStatus;
        var (fill, pen, badgeFill, badgeTextBrush, badgeLabel) = isonStatus.LocalState switch
        {
            IsonLocalMarkerState.Set => (
                IsonSetFill,
                IsonSetPen,
                IsonSetBadgeFill,
                IsonSetBadgeText,
                $"Set: {isonStatus.LocalPitch?.StepName ?? "?"}"),
            IsonLocalMarkerState.Stop => (
                IsonStopFill,
                IsonStopPen,
                IsonStopBadgeFill,
                IsonStopBadgeText,
                "Stop"),
            _ => (
                IsonNoneFill,
                IsonNonePen,
                IsonNoneBadgeFill,
                IsonNoneBadgeText,
                "No marker"),
        };

        context.DrawRectangle(fill, pen, highlightRect, 3, 3);

        var badgeText = new FormattedText(
            badgeLabel,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            IsonBadgeTypeface,
            10.0,
            badgeTextBrush);
        var badgeWidth = Math.Max(26.0, badgeText.Width + 8.0);
        var badgeHeight = Math.Max(14.0, badgeText.Height + 2.0);
        var badgeX = Math.Max(2.0, highlightRect.X);
        var badgeY = Math.Max(2.0, highlightRect.Y - badgeHeight - 3.0);
        var badgeRect = new Rect(badgeX, badgeY, badgeWidth, badgeHeight);
        context.DrawRectangle(badgeFill, pen, badgeRect, 3, 3);
        context.DrawText(badgeText, new Point(badgeRect.X + 4.0, badgeRect.Y + 1.0));
    }

    private void DrawPreeditBadge(DrawingContext context, string preedit, Rect caretRect)
    {
        var preeditText = new FormattedText(
            preedit,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            PreeditTypeface,
            14.0 * _zoomFactor,
            Brushes.Purple);
        var badgeRect = new Rect(
            caretRect.X + 3,
            caretRect.Y,
            Math.Max(12, preeditText.Width + 6),
            Math.Max(18, preeditText.Height + 2));
        context.DrawRectangle(Brushes.Lavender, new Pen(Brushes.Purple, 1), badgeRect, 2, 2);
        context.DrawText(preeditText, new Point(badgeRect.X + 3, badgeRect.Y + 1));
    }

    private LineHitTestResult? HitTestSurfaceDip(Point dip, bool snapToNearest)
    {
        if (IsUsingPagedLayout)
        {
            return _viewportIndex.HitTestDip(
                _pagedLayout!,
                dip.X,
                dip.Y,
                _zoomFactor,
                ResolveSurfaceWidthDip(),
                snapToNearest)?.LineHit;
        }

        if (_layoutResult is null)
        {
            return null;
        }

        var originOffset = new PointPt(
            _paddingPt - _layoutResult.Line.BoundsPt.Left,
            _paddingPt - _layoutResult.Line.BoundsPt.Top);
        var pointPt = ViewportCoordinateTransform.DipToPointPt(dip.X, dip.Y, _zoomFactor, originOffset);
        return LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest);
    }

    private bool TryHandlePagedNavigationKeyDown(EditorKeyEvent mapped)
    {
        if (_inputController is null)
        {
            return false;
        }

        var session = _inputController.Session;
        if (session.IsComposing || session.Mode == EditorMode.Lyrics)
        {
            return false;
        }

        var hasShift = (mapped.Modifiers & EditorKeyModifiers.Shift) == EditorKeyModifiers.Shift;
        var hasDisallowedModifiers = (mapped.Modifiers & (EditorKeyModifiers.Alt | EditorKeyModifiers.Control | EditorKeyModifiers.Meta)) != 0;
        if (hasDisallowedModifiers)
        {
            return false;
        }

        CaretPosition? target = null;
        switch (mapped.Key)
        {
            case EditorKey.Up:
            case EditorKey.Down:
            {
                _desiredVerticalXPt ??= PagedCaretNavigator.ResolveCaretLocation(_pagedLayout!, session.Caret)?.CaretRectPt.Left ?? 0.0;
                var delta = mapped.Key == EditorKey.Up ? -1 : 1;
                target = PagedCaretNavigator.MoveVertical(_pagedLayout!, session.Caret, delta, _desiredVerticalXPt.Value);
                break;
            }

            case EditorKey.PageUp:
            case EditorKey.PageDown:
            {
                _desiredVerticalXPt ??= PagedCaretNavigator.ResolveCaretLocation(_pagedLayout!, session.Caret)?.CaretRectPt.Left ?? 0.0;
                var direction = mapped.Key == EditorKey.PageUp ? -1 : 1;
                var viewportHeightDip = ResolveCurrentViewportDip().Height;
                var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
                var viewportHeightPt = viewportHeightDip > 0.0 ? viewportHeightDip / scale : 600.0;
                target = PagedCaretNavigator.MovePage(
                    _pagedLayout!,
                    _viewportIndex,
                    session.Caret,
                    direction,
                    viewportHeightPt,
                    _desiredVerticalXPt.Value);
                break;
            }

            case EditorKey.Home:
            case EditorKey.End:
            {
                _desiredVerticalXPt = null;
                target = PagedCaretNavigator.MoveToVisualRowEdge(_pagedLayout!, session.Caret, toEnd: mapped.Key == EditorKey.End);
                break;
            }

            default:
                return false;
        }

        if (target is null)
        {
            return false;
        }

        if (!hasShift &&
            session.Mode is EditorMode.Neume or EditorMode.Ison &&
            mapped.Key is EditorKey.Up or EditorKey.Down or EditorKey.PageUp or EditorKey.PageDown)
        {
            target = SnapNeumeClusterCaretToActive(session.CurrentSnapshot.Document, target);
        }

        if (hasShift)
        {
            session.SetSelection(new DocumentSelection(session.Selection.Anchor, target));
        }
        else
        {
            session.MoveCaret(target);
        }

        EnsureCaretVisible();
        return true;
    }

    private void RebuildViewportIndex()
    {
        var options = new PageViewportLayoutOptions(_pageGapPt, _viewportPaddingPt);
        _viewportIndex = _pagedLayout is null
            ? PageViewportIndex.Empty
            : PageViewportIndex.Build(_pagedLayout, options);
    }

    private void DetachScrollViewer()
    {
        if (_hostScrollViewer is not null)
        {
            _hostScrollViewer.ScrollChanged -= OnHostScrollChanged;
            _hostScrollViewer.PropertyChanged -= OnHostScrollViewerPropertyChanged;
            _hostScrollViewer = null;
        }
    }

    private void OnHostScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (IsUsingPagedLayout)
        {
            InvalidateVisual();
        }
    }

    private void OnHostScrollViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (IsUsingPagedLayout &&
            (e.Property == ScrollViewer.ViewportProperty || e.Property == ScrollViewer.OffsetProperty))
        {
            InvalidateVisual();
        }
    }

    private double ResolveSurfaceWidthDip()
    {
        if (Bounds.Width > 0.0)
        {
            return Bounds.Width;
        }

        if (_explicitViewportDip is { Width: > 0.0 } explicitViewport)
        {
            return explicitViewport.Width;
        }

        if (_hostScrollViewer is { Viewport.Width: > 0.0 } scrollViewer)
        {
            return scrollViewer.Viewport.Width;
        }

        if (DesiredSize.Width > 0.0)
        {
            return DesiredSize.Width;
        }

        return _viewportIndex.GetContentWidthDip(_zoomFactor);
    }

    private Rect ResolveCurrentViewportDip()
    {
        if (_explicitViewportDip is { } explicitViewport)
        {
            return explicitViewport;
        }

        if (_hostScrollViewer is { } scrollViewer &&
            scrollViewer.Viewport.Width > 0.0 &&
            scrollViewer.Viewport.Height > 0.0)
        {
            var topLeft = scrollViewer.TranslatePoint(new Point(0.0, 0.0), this);
            if (topLeft is { } mapped)
            {
                return new Rect(mapped.X, mapped.Y, scrollViewer.Viewport.Width, scrollViewer.Viewport.Height);
            }

            return new Rect(
                scrollViewer.Offset.X,
                scrollViewer.Offset.Y,
                scrollViewer.Viewport.Width,
                scrollViewer.Viewport.Height);
        }

        return new Rect(0.0, 0.0, Bounds.Width, Bounds.Height);
    }

    private void ScheduleDeferredScrollToCaret()
    {
        if (_deferredScrollPosted)
        {
            return;
        }

        _deferredScrollPosted = true;
        Dispatcher.UIThread.Post(
            () =>
            {
                _deferredScrollPosted = false;
                if (IsUsingPagedLayout)
                {
                    EnsureCaretVisible();
                }
            },
            DispatcherPriority.Render);
    }

    private static double ResolveClusterFontSizePt(BookDocument document, BlockId blockId, InlineId clusterId)
    {
        foreach (var block in document.Blocks)
        {
            if (block.Id != blockId || block is not FlowParagraph paragraph)
            {
                continue;
            }

            var paraStyle = document.Styles.FindParagraphStyle(paragraph.ParagraphStyleId)
                ?? document.Styles.FindParagraphStyle(document.Styles.DefaultParagraphStyleId);
            var defaultMusicStyleId = paraStyle?.DefaultMusicStyleId ?? document.Styles.DefaultMusicStyleId;

            foreach (var inline in paragraph.Inlines)
            {
                if (inline.Id == clusterId && inline is NeumeCluster cluster)
                {
                    var musicStyleId = cluster.MusicStyleId ?? defaultMusicStyleId;
                    var musicStyle = document.Styles.FindMusicStyle(musicStyleId)
                        ?? document.Styles.FindMusicStyle(document.Styles.DefaultMusicStyleId)
                        ?? document.Styles.MusicStyles[0];
                    return musicStyle.FontSizePt > 0 ? musicStyle.FontSizePt : 24.0;
                }
            }
        }

        return 24.0;
    }

    private static bool ShouldDrawCaretBar(EditorSession session)
        => session.Mode == EditorMode.FreeText;

    private static InlineId? ResolveHighlightedClusterId(EditorSession session)
        => session.Mode switch
        {
            EditorMode.Lyrics => session.LyricsState.ClusterId,
            EditorMode.Neume or EditorMode.Ison => session.ActiveCluster?.Id,
            _ => null,
        };

    private static CaretPosition SnapNeumeClusterCaretToActive(BookDocument document, CaretPosition caret)
    {
        if (caret.Boundary != InlineBoundary.Before || caret.InlineId is not { } inlineId)
        {
            return caret;
        }

        foreach (var block in document.Blocks)
        {
            if (block.Id != caret.BlockId || block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline.Id == inlineId && inline is NeumeCluster)
                {
                    return CaretPosition.AfterInline(caret.BlockId, inlineId);
                }
            }

            break;
        }

        return caret;
    }

    private static IBrush GetCaretBrush(EditorMode mode)
        => mode switch
        {
            EditorMode.Neume => NeumeCaretBrush,
            EditorMode.Ison => Brushes.Crimson,
            EditorMode.FreeText => Brushes.SeaGreen,
            EditorMode.Lyrics => Brushes.BlueViolet,
            _ => Brushes.Black,
        };

    private sealed class EditorSurfaceDrawOp(
        Rect bounds,
        LineLayout line,
        ILinePreviewPainter painter,
        double zoomFactor,
        double paddingPt) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;

        private LineLayout Line { get; } = line;

        private ILinePreviewPainter Painter { get; } = painter;

        private double ZoomFactor { get; } = zoomFactor;

        private double PaddingPt { get; } = paddingPt;

        public void Dispose()
        {
        }

        public bool Equals(ICustomDrawOperation? other)
            => other is EditorSurfaceDrawOp op
                && ReferenceEquals(op.Line, Line)
                && ReferenceEquals(op.Painter, Painter)
                && op.ZoomFactor.Equals(ZoomFactor)
                && op.PaddingPt.Equals(PaddingPt)
                && op.Bounds == Bounds;

        public bool HitTest(Point p) => Bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null)
            {
                return;
            }

            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;
            canvas.Save();

            var scale = (float)(ViewportCoordinateTransform.DipPerPt * ZoomFactor);
            canvas.Scale(scale);
            canvas.Translate(
                (float)(PaddingPt - Line.BoundsPt.Left),
                (float)(PaddingPt - Line.BoundsPt.Top));

            Painter.Paint(canvas, Line);
            canvas.Restore();
        }
    }
}
