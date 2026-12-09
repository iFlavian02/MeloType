using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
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

    private static readonly Typeface PreeditTypeface = new("Times New Roman", FontStyle.Normal, FontWeight.Normal);
    private static readonly Typeface IsonBadgeTypeface = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);
    private static readonly IBrush ActiveClusterFill = new SolidColorBrush(Color.FromArgb(32, 37, 99, 235));
    private static readonly IPen ActiveClusterPen = new Pen(new SolidColorBrush(Color.FromArgb(140, 37, 99, 235)), 1.0);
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

    private const double DragThresholdDip = 1.0;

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
    private EditorTextInputMethodClient? _imeClient;
    private double _zoomFactor = 1.0;
    private double _paddingPt = 8.0;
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
            }

            _inputController = value;
            _imeClient = null;

            if (_inputController is not null)
            {
                _inputController.Session.StateChanged += OnSessionStateChanged;
                _imeClient = new EditorTextInputMethodClient(this, _inputController, () => CaretRectDip);
            }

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

    public bool IsLyricsFieldVisible => ComputeLyricsFieldRectDip().HasValue;

    public Rect? LyricsFieldRectDip => ComputeLyricsFieldRectDip();

    public string LyricsFieldText => _inputController?.Session.LyricsState.DraftText ?? string.Empty;

    public bool IsEndOfSectionIndicatorVisible => _inputController?.Session.IsEndOfSectionIndicatorVisible ?? false;

    protected override Size MeasureOverride(Size availableSize)
    {
        var scale = ViewportCoordinateTransform.DipPerPt * _zoomFactor;
        if (_layoutResult is null)
        {
            return new Size(320.0 * scale, 64.0 * scale);
        }

        var widthPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Width + (_paddingPt * 2.0));
        var heightPt = Math.Max(1.0, _layoutResult.Line.BoundsPt.Height + (_paddingPt * 2.0));
        var measuredWidth = widthPt * scale;
        var measuredHeight = heightPt * scale;

        if (ComputeLyricsFieldRectDip() is { } lyricsRect)
        {
            measuredWidth = Math.Max(measuredWidth, lyricsRect.Right + 16.0);
            measuredHeight = Math.Max(measuredHeight, lyricsRect.Bottom + 32.0);
        }

        return new Size(measuredWidth, measuredHeight);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        ArgumentNullException.ThrowIfNull(e);

        Focus();

        if (_inputController is not null &&
            _layoutResult is not null &&
            e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var session = _inputController.Session;
            var dip = e.GetPosition(this);
            var originOffset = new PointPt(
                _paddingPt - _layoutResult.Line.BoundsPt.Left,
                _paddingPt - _layoutResult.Line.BoundsPt.Top);
            var pointPt = ViewportCoordinateTransform.DipToPointPt(dip.X, dip.Y, _zoomFactor, originOffset);
            var exactHit = LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest: false);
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
                var hit = exactHit ?? LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest: true);
                if (hit is not null)
                {
                    var targetCaret = session.Mode == EditorMode.Lyrics &&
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
            _layoutResult is null ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var session = _inputController.Session;
        var dip = e.GetPosition(this);

        if (_pointerDragMode == PointerDragMode.SelectionDrag)
        {
            var originOffset = new PointPt(
                _paddingPt - _layoutResult.Line.BoundsPt.Left,
                _paddingPt - _layoutResult.Line.BoundsPt.Top);
            var pointPt = ViewportCoordinateTransform.DipToPointPt(dip.X, dip.Y, _zoomFactor, originOffset);
            var hit = LineHitTester.HitTest(_layoutResult, pointPt, snapToNearest: true);
            if (hit is not null && _selectionAnchor is not null)
            {
                session.SetSelection(new DocumentSelection(_selectionAnchor, hit.CaretPosition));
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
        var result = _inputController.HandleKeyDown(mapped);
        LastDispatchResult = result;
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

        var result = _inputController.HandleTextInput(new EditorTextInputEvent(e.Text ?? string.Empty));
        LastDispatchResult = result;
        if (result.Handled)
        {
            e.Handled = true;
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        ArgumentNullException.ThrowIfNull(context);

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

        var highlightedClusterId = _inputController.Session.Mode == EditorMode.Lyrics
            ? _inputController.Session.LyricsState.ClusterId
            : _inputController.Session.ActiveCluster?.Id;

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
        var caretBrush = GetCaretBrush(_inputController.Session.Mode);
        context.FillRectangle(caretBrush, caretRect);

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

    private Rect? ComputeLyricsFieldRectDip()
        => LyricsOverlayRenderer.ComputeFieldRectDip(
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

    private static IBrush GetCaretBrush(EditorMode mode)
        => mode switch
        {
            EditorMode.Neume => Brushes.RoyalBlue,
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
