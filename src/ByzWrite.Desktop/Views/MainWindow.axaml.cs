using Avalonia.Controls;
using Avalonia.Interactivity;
using ByzWrite.Desktop.ViewModels;

namespace ByzWrite.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
    }

    private void OnExitMenuClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
