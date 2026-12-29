using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ByzWrite.Application.Contracts;

namespace ByzWrite.Desktop.Controls;

/// <summary>
/// Base control providing rectangular pointer drag selection and crisp overlay rendering
/// for source PDF and image preview surfaces.
/// </summary>
public abstract class SelectablePreviewControlBase : Control
{
    public static readonly StyledProperty<Rect?> SelectionRectDipProperty =
        AvaloniaProperty.Register<SelectablePreviewControlBase, Rect?>(nameof(SelectionRectDip));

    public static readonly StyledProperty<bool> IsSelectionEnabledProperty =
        AvaloniaProperty.Register<SelectablePreviewControlBase, bool>(nameof(IsSelectionEnabled), defaultValue: true);

    public static readonly StyledProperty<double?> RenderScaleOverrideProperty =
        AvaloniaProperty.Register<SelectablePreviewControlBase, double?>(nameof(RenderScaleOverride));

    private static readonly IBrush ScrimBrush = new SolidColorBrush(Color.FromArgb(0x52, 0x1A, 0x16, 0x14));
    private static readonly IPen SelectionBorderPen = new Pen(new SolidColorBrush(Color.FromArgb(0xE6, 0x9B, 0x1D, 0x2C)), 1.5);
    private static readonly IPen SelectionInnerPen = new Pen(new SolidColorBrush(Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF)), 0.75);

    private Point? _dragStartDip;
    private Point? _dragCurrentDip;

    static SelectablePreviewControlBase()
    {
        AffectsRender<SelectablePreviewControlBase>(SelectionRectDipProperty);
    }

    protected SelectablePreviewControlBase()
    {
        Cursor = new Cursor(StandardCursorType.Cross);
    }

    public Rect? SelectionRectDip
    {
        get => GetValue(SelectionRectDipProperty);
        set => SetValue(SelectionRectDipProperty, value);
    }

    public bool IsSelectionEnabled
    {
        get => GetValue(IsSelectionEnabledProperty);
        set => SetValue(IsSelectionEnabledProperty, value);
    }

    public double? RenderScaleOverride
    {
        get => GetValue(RenderScaleOverrideProperty);
        set => SetValue(RenderScaleOverrideProperty, value);
    }

    public double EffectiveRenderScale
    {
        get
        {
            if (RenderScaleOverride is { } overrideScale && double.IsFinite(overrideScale) && overrideScale > 0.0)
            {
                return overrideScale;
            }

            var topLevelScale = TopLevel.GetTopLevel(this)?.RenderScaling;
            return topLevelScale is { } s && double.IsFinite(s) && s > 0.0 ? s : 1.0;
        }
    }

    public abstract Rect DisplayedContentRectDip { get; }

    public bool IsDraggingSelection => _dragStartDip.HasValue && _dragCurrentDip.HasValue;

    public Rect? ActiveSelectionRectDip
    {
        get
        {
            if (_dragStartDip is { } start && _dragCurrentDip is { } current)
            {
                var left = Math.Min(start.X, current.X);
                var top = Math.Min(start.Y, current.Y);
                var width = Math.Abs(current.X - start.X);
                var height = Math.Abs(current.Y - start.Y);
                return new Rect(left, top, width, height);
            }

            return SelectionRectDip;
        }
    }

    public event EventHandler<SelectionRectD>? SelectionCompleted;

    public event EventHandler? SelectionCleared;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSelectionEnabledProperty)
        {
            var enabled = change.GetNewValue<bool>();
            Cursor = enabled ? new Cursor(StandardCursorType.Cross) : Cursor.Default;
            if (!enabled)
            {
                CancelSelectionDrag();
            }
        }
    }

    public void BeginSelectionDrag(Point pointDip)
    {
        if (!IsSelectionEnabled)
        {
            return;
        }

        _dragStartDip = pointDip;
        _dragCurrentDip = pointDip;
        InvalidateVisual();
    }

    public void UpdateSelectionDrag(Point pointDip)
    {
        if (!_dragStartDip.HasValue)
        {
            return;
        }

        _dragCurrentDip = pointDip;
        InvalidateVisual();
    }

    public void EndSelectionDrag(Point pointDip)
    {
        if (_dragStartDip is not { } start)
        {
            return;
        }

        _dragStartDip = null;
        _dragCurrentDip = null;

        var rawRect = SelectionRectD.FromCorners(start.X, start.Y, pointDip.X, pointDip.Y);
        InvalidateVisual();

        if (rawRect.Width <= 0.0 || rawRect.Height <= 0.0)
        {
            SelectionCleared?.Invoke(this, EventArgs.Empty);
            return;
        }

        SelectionCompleted?.Invoke(this, rawRect);
    }

    public void CancelSelectionDrag()
    {
        if (!_dragStartDip.HasValue && !_dragCurrentDip.HasValue)
        {
            return;
        }

        _dragStartDip = null;
        _dragCurrentDip = null;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsSelectionEnabled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        BeginSelectionDrag(e.GetPosition(this));
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!IsDraggingSelection)
        {
            return;
        }

        UpdateSelectionDrag(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!IsDraggingSelection)
        {
            return;
        }

        if (ReferenceEquals(e.Pointer.Captured, this))
        {
            e.Pointer.Capture(null);
        }

        EndSelectionDrag(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        CancelSelectionDrag();
    }

    protected void RenderSelectionOverlay(DrawingContext context, Rect contentBoundsDip)
    {
        if (ActiveSelectionRectDip is not { } rawOverlay ||
            rawOverlay.Width <= 0.0 ||
            rawOverlay.Height <= 0.0 ||
            contentBoundsDip.Width <= 0.0 ||
            contentBoundsDip.Height <= 0.0)
        {
            return;
        }

        var left = Math.Max(contentBoundsDip.Left, rawOverlay.Left);
        var top = Math.Max(contentBoundsDip.Top, rawOverlay.Top);
        var right = Math.Min(contentBoundsDip.Right, rawOverlay.Right);
        var bottom = Math.Min(contentBoundsDip.Bottom, rawOverlay.Bottom);
        if (right <= left || bottom <= top)
        {
            return;
        }

        var overlay = new Rect(left, top, right - left, bottom - top);

        // Subtle dimming scrim outside the selected passage.
        if (overlay.Top > contentBoundsDip.Top)
        {
            context.FillRectangle(
                ScrimBrush,
                new Rect(contentBoundsDip.Left, contentBoundsDip.Top, contentBoundsDip.Width, overlay.Top - contentBoundsDip.Top));
        }

        if (overlay.Bottom < contentBoundsDip.Bottom)
        {
            context.FillRectangle(
                ScrimBrush,
                new Rect(contentBoundsDip.Left, overlay.Bottom, contentBoundsDip.Width, contentBoundsDip.Bottom - overlay.Bottom));
        }

        if (overlay.Left > contentBoundsDip.Left)
        {
            context.FillRectangle(
                ScrimBrush,
                new Rect(contentBoundsDip.Left, overlay.Top, overlay.Left - contentBoundsDip.Left, overlay.Height));
        }

        if (overlay.Right < contentBoundsDip.Right)
        {
            context.FillRectangle(
                ScrimBrush,
                new Rect(overlay.Right, overlay.Top, contentBoundsDip.Right - overlay.Right, overlay.Height));
        }

        context.DrawRectangle(SelectionBorderPen, overlay);
        if (overlay.Width > 3.0 && overlay.Height > 3.0)
        {
            context.DrawRectangle(SelectionInnerPen, overlay.Deflate(1.5));
        }
    }
}
