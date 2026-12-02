using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ByzWrite.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnExitMenuClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
