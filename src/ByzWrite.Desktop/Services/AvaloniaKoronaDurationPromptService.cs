using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using ByzWrite.Application.Services;
using ByzWrite.Desktop.Resources;

namespace ByzWrite.Desktop.Services;

/// <summary>
/// Avalonia modal dialog implementation of <see cref="IKoronaDurationPromptService"/>.
/// </summary>
public sealed class AvaloniaKoronaDurationPromptService : IKoronaDurationPromptService
{
    private Window? _attachedWindow;

    public void AttachTopLevel(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _attachedWindow = window;
    }

    public void DetachTopLevel(Window window)
    {
        if (ReferenceEquals(_attachedWindow, window))
        {
            _attachedWindow = null;
        }
    }

    public async Task<int?> PromptAddedBeatsAsync(
        KoronaDurationPromptRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var owner = ResolveOwnerWindow();
        if (owner is null)
        {
            return null;
        }

        var minBeats = Math.Max(1, request.MinimumAddedBeats);
        var initialBeats = Math.Clamp(request.InitialAddedBeats, minBeats, 16);

        var numericInput = new NumericUpDown
        {
            Minimum = minBeats,
            Maximum = 16,
            Increment = 1,
            FormatString = "0",
            Value = initialBeats,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinWidth = 140,
        };

        var applyButton = new Button
        {
            Content = UiStrings.KoronaDialogConfirmButton,
            IsDefault = true,
            MinWidth = 80,
        };

        var cancelButton = new Button
        {
            Content = UiStrings.KoronaDialogCancelButton,
            IsCancel = true,
            MinWidth = 80,
        };

        var dialog = new Window
        {
            Title = UiStrings.KoronaDialogTitle,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            SizeToContent = SizeToContent.WidthAndHeight,
            ShowInTaskbar = false,
            Content = new StackPanel
            {
                Margin = new Thickness(18),
                Spacing = 12,
                Children =
                {
                    new TextBlock
                    {
                        Text = UiStrings.KoronaDialogPrompt,
                    },
                    numericInput,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Spacing = 8,
                        Children =
                        {
                            cancelButton,
                            applyButton,
                        },
                    },
                },
            },
        };

        applyButton.Click += (_, _) =>
        {
            var raw = numericInput.Value ?? initialBeats;
            var rounded = (int)Math.Round(raw, MidpointRounding.AwayFromZero);
            dialog.Close(Math.Max(minBeats, rounded));
        };

        cancelButton.Click += (_, _) => dialog.Close(null);

        using var registration = cancellationToken.Register(() => dialog.Close(null));
        var result = await dialog.ShowDialog<int?>(owner).ConfigureAwait(true);
        return result;
    }

    private Window? ResolveOwnerWindow()
    {
        if (_attachedWindow is not null)
        {
            return _attachedWindow;
        }

        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow;
        }

        return null;
    }
}
