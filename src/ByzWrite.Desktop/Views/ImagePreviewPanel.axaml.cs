using Avalonia.Controls;
using ByzWrite.Application.Contracts;
using ByzWrite.Desktop.ViewModels;

namespace ByzWrite.Desktop.Views;

public partial class ImagePreviewPanel : UserControl
{
    public ImagePreviewPanel()
    {
        InitializeComponent();
    }

    private void OnSelectionCompleted(object? sender, SelectionRectD rectDip)
    {
        if (DataContext is ImagePreviewViewModel vm)
        {
            vm.SetSelectionFromViewportRect(rectDip, renderScale: ImagePreviewSurface.EffectiveRenderScale);
        }
    }

    private void OnSelectionCleared(object? sender, EventArgs e)
    {
        if (DataContext is ImagePreviewViewModel vm)
        {
            vm.ClearSelection();
        }
    }
}
