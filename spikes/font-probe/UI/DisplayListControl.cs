using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using ByzWrite.Spikes.FontProbe.Models;
using ByzWrite.Spikes.FontProbe.Rendering;

namespace ByzWrite.Spikes.FontProbe.UI;

public sealed class DisplayListControl : Control
{
    private ProbeDisplayList? _displayList;

    public ProbeDisplayList? DisplayList
    {
        get => _displayList;
        set
        {
            _displayList = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_displayList is null)
        {
            return new Size(600, 840);
        }

        // 1 pt = 96/72 DIP
        double dipScale = 96.0 / 72.0;
        return new Size(_displayList.PageWidthPt * dipScale, _displayList.PageHeightPt * dipScale);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_displayList is null)
        {
            return;
        }

        context.Custom(new DisplayListDrawOp(new Rect(Bounds.Size), _displayList));
    }

    private sealed class DisplayListDrawOp : ICustomDrawOperation
    {
        private readonly ProbeDisplayList _displayList;

        public DisplayListDrawOp(Rect bounds, ProbeDisplayList displayList)
        {
            Bounds = bounds;
            _displayList = displayList;
        }

        public Rect Bounds { get; }

        public void Dispose()
        {
        }

        public bool Equals(ICustomDrawOperation? other) =>
            other is DisplayListDrawOp op && ReferenceEquals(op._displayList, _displayList) && op.Bounds == Bounds;

        public bool HitTest(Point p) => Bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            ISkiaSharpApiLeaseFeature? leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null)
            {
                return;
            }

            using ISkiaSharpApiLease lease = leaseFeature.Lease();
            SkiaSharp.SKCanvas canvas = lease.SkCanvas;
            canvas.Save();
            float ptToDip = 96f / 72f;
            canvas.Scale(ptToDip);
            DisplayListRenderer.Draw(canvas, _displayList);
            canvas.Restore();
        }
    }
}
