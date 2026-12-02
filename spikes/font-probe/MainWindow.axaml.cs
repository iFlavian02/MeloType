using Avalonia.Controls;
using ByzWrite.Spikes.FontProbe.Models;

namespace ByzWrite.Spikes.FontProbe;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(ProbeDisplayList displayList) : this()
    {
        ProbeCanvas.DisplayList = displayList;
    }
}
