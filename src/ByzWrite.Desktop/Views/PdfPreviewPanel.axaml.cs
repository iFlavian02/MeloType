using Avalonia.Controls;
using Avalonia.Input;
using ByzWrite.Application.Contracts;
using ByzWrite.Desktop.ViewModels;

namespace ByzWrite.Desktop.Views;

public partial class PdfPreviewPanel : UserControl
{
    public PdfPreviewPanel()
    {
        InitializeComponent();
    }

    private void OnPageInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is PdfPreviewViewModel vm)
        {
            vm.GoToPageNumberCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnPasswordBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is PdfPreviewViewModel vm)
        {
            vm.RetryWithPasswordCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnSelectionCompleted(object? sender, SelectionRectD rectDip)
    {
        if (DataContext is PdfPreviewViewModel vm)
        {
            vm.SetSelectionFromViewportRect(rectDip, renderScale: PdfPreviewSurface.EffectiveRenderScale);
        }
    }

    private void OnSelectionCleared(object? sender, EventArgs e)
    {
        if (DataContext is PdfPreviewViewModel vm)
        {
            vm.ClearSelection();
        }
    }
}
