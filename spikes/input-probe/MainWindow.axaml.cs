using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ByzWrite.Spikes.InputProbe.Models;
using ByzWrite.Spikes.InputProbe.Services;

namespace ByzWrite.Spikes.InputProbe;

public partial class MainWindow : Window
{
    private readonly InputProbeController _controller;

    public MainWindow() : this(new InputProbeController())
    {
    }

    public MainWindow(InputProbeController controller)
    {
        _controller = controller;
        InitializeComponent();

        EditorSurface.Controller = _controller;
        _controller.StateChanged += RefreshUi;
        Opened += (_, _) => EditorSurface.Focus();
        RefreshUi();
    }

    private void OnModeButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse<EditorMode>(tag, out var mode))
        {
            _controller.SwitchMode(mode, "Toolbar");
        }

        // Return focus immediately so typing continues in the editor surface.
        EditorSurface.Focus();
    }

    private void OnPresetChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_controller is null || PresetCombo is null)
        {
            return;
        }

        var preset = PresetCombo.SelectedIndex == 1
            ? ShortcutPreset.MacSafeWithChords
            : ShortcutPreset.StandardFunctionKeys;
        _controller.ApplyPreset(preset);
        EditorSurface.Focus();
    }

    private void OnSeedClick(object? sender, RoutedEventArgs e)
    {
        _controller.SeedSampleChant();
        EditorSurface.Focus();
    }

    private void OnResetClick(object? sender, RoutedEventArgs e)
    {
        _controller.Reset();
        EditorSurface.Focus();
    }

    private void RefreshUi()
    {
        StatusText.Text = _controller.StatusMessage;
        TelemetryText.Text =
            $"Mode: {_controller.Mode} | Rev: {_controller.DocumentRevision} | Undo: {_controller.UndoCount} | " +
            $"Composing: {_controller.IsComposing} | EOS: {_controller.ReachedEndOfSection}";

        UpdateModeButtonStyle(BtnNeume, _controller.Mode == EditorMode.Neume);
        UpdateModeButtonStyle(BtnIson, _controller.Mode == EditorMode.Ison);
        UpdateModeButtonStyle(BtnFreeText, _controller.Mode == EditorMode.FreeText);
        UpdateModeButtonStyle(BtnLyrics, _controller.Mode == EditorMode.Lyrics);

        var items = _controller.EventLog
            .Reverse()
            .Take(30)
            .Select(e =>
                $"#{e.Sequence:D3} [{e.Source}] ({e.Mode}) {e.InputDetail} => {e.Action}" +
                (string.IsNullOrEmpty(e.Codepoints) ? string.Empty : $" [{e.Codepoints}]"))
            .ToList();

        EventLogList.ItemsSource = items;
    }

    private static void UpdateModeButtonStyle(Button button, bool active)
    {
        button.Background = active ? Brush.Parse("#2563EB") : Brush.Parse("#E2E8F0");
        button.Foreground = active ? Brushes.White : Brush.Parse("#0F172A");
    }
}
