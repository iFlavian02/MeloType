using ByzWrite.Desktop.Controls;
using ByzWrite.Infrastructure.Rendering;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Desktop.Composition;

public sealed class SkiaLinePreviewPainter : ILinePreviewPainter
{
    private readonly SkiaDisplayListRenderer _renderer;

    public SkiaLinePreviewPainter(SkiaDisplayListRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        _renderer = renderer;
    }

    public void Paint(SKCanvas canvas, LineLayout line)
    {
        _renderer.DrawLine(canvas, line, new LineRenderOptions(ClearBackground: false));
    }
}
