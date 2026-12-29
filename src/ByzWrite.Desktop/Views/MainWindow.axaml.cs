using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;

namespace ByzWrite.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly IProjectFileDialogService? _fileDialogService;
    private readonly IClipboardImageService? _clipboardImageService;
    private readonly IKoronaDurationPromptService? _koronaPromptService;
    private MainViewModel? _subscribedViewModel;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Opened += OnWindowOpened;
        Closed += OnWindowClosed;
    }

    public MainWindow(
        MainViewModel viewModel,
        IProjectFileDialogService? fileDialogService = null,
        IKoronaDurationPromptService? koronaPromptService = null,
        IClipboardImageService? clipboardImageService = null)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _fileDialogService = fileDialogService;
        if (_fileDialogService is AvaloniaProjectFileDialogService avaloniaDialogs)
        {
            avaloniaDialogs.AttachTopLevel(this);
        }

        _clipboardImageService = clipboardImageService;
        if (_clipboardImageService is AvaloniaClipboardImageService avaloniaClipboard)
        {
            avaloniaClipboard.AttachTopLevel(this);
        }

        _koronaPromptService = koronaPromptService;
        if (_koronaPromptService is AvaloniaKoronaDurationPromptService avaloniaKorona)
        {
            avaloniaKorona.AttachTopLevel(this);
        }

        DataContext = viewModel;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.FocusEditorRequested -= OnFocusEditorRequested;
            _subscribedViewModel = null;
        }

        if (DataContext is MainViewModel vm)
        {
            _subscribedViewModel = vm;
            _subscribedViewModel.FocusEditorRequested += OnFocusEditorRequested;
        }
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            try
            {
                await vm.CheckForRecoveryAsync();
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        Opened -= OnWindowOpened;
        if (_fileDialogService is AvaloniaProjectFileDialogService avaloniaDialogs)
        {
            avaloniaDialogs.DetachTopLevel(this);
        }

        if (_clipboardImageService is AvaloniaClipboardImageService avaloniaClipboard)
        {
            avaloniaClipboard.DetachTopLevel(this);
        }

        if (_koronaPromptService is AvaloniaKoronaDurationPromptService avaloniaKorona)
        {
            avaloniaKorona.DetachTopLevel(this);
        }

        if (_subscribedViewModel is not null)
        {
            var vm = _subscribedViewModel;
            vm.FocusEditorRequested -= OnFocusEditorRequested;
            _subscribedViewModel = null;
            vm.Dispose();
        }
    }

    private void OnFocusEditorRequested(object? sender, EventArgs e)
    {
        if (EditorSurface is null)
        {
            return;
        }

        EditorSurface.Focus();
        Dispatcher.UIThread.Post(() => EditorSurface?.Focus(), DispatcherPriority.Loaded);
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed &&
            !IsInteractiveTitleBarSource(e.Source as Control))
        {
            BeginMoveDrag(e);
        }
    }

    private void OnTitleBarDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!IsInteractiveTitleBarSource(e.Source as Control))
        {
            ToggleMaximizeRestore();
        }
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeRestoreClick(object? sender, RoutedEventArgs e)
    {
        ToggleMaximizeRestore();
    }

    private void ToggleMaximizeRestore()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private static bool IsInteractiveTitleBarSource(Control? source)
    {
        while (source is not null)
        {
            if (source is Button or TextBox or Menu or MenuItem)
            {
                return true;
            }

            if (source.Name == "TitleBar")
            {
                return false;
            }

            source = source.GetVisualParent() as Control;
        }

        return false;
    }

    private void OnCommandSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            vm.ExecuteTopCommandSearchResultCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.ClearCommandSearchCommand.Execute(null);
            EditorSurface?.Focus();
            e.Handled = true;
        }
    }

    private void OnCommandSearchItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: CommandSearchItem item })
        {
            vm.ExecuteCommandSearchItemCommand.Execute(item);
        }
    }

    private void OnNeumeInkColorClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: string colorHex })
        {
            vm.SetNeumeInkColorCommand.Execute(colorHex);
        }
    }

    private void OnNudgeXDecClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.NudgeVisualXCommand.Execute(-0.05);
        }
    }

    private void OnNudgeXIncClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.NudgeVisualXCommand.Execute(0.05);
        }
    }

    private void OnNudgeYDecClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.NudgeVisualYCommand.Execute(-0.05);
        }
    }

    private void OnNudgeYIncClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.NudgeVisualYCommand.Execute(0.05);
        }
    }

    private void OnRibbonApplyParagraphStyleClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: string styleIdRaw })
        {
            vm.ApplyParagraphStyleCommand.Execute(new StyleId(styleIdRaw));
        }
    }

    private void OnPaletteSignClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: SignId signId })
        {
            vm.ApplyNeumeSignCommand.Execute(signId);
        }
    }

    private void OnIsonPaletteSignClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: SignId signId })
        {
            vm.ApplyIsonSignCommand.Execute(signId);
        }
    }

    private void OnRemoveComponentClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: ComponentId componentId })
        {
            vm.RemoveComponentCommand.Execute(componentId);
        }
    }

    private void OnEditKoronaDurationClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: ComponentId componentId })
        {
            vm.EditKoronaDurationCommand.Execute(componentId);
        }
    }

    private void OnFreeTextStylePresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: StyleId styleId })
        {
            vm.ApplyFreeTextStyleCommand.Execute(styleId);
        }
    }

    private void OnFreeTextColorClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: string colorHex })
        {
            vm.SetTextColorCommand.Execute(colorHex);
        }
    }

    private void OnBookParagraphStyleClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: StyleId styleId })
        {
            vm.ApplyParagraphStyleCommand.Execute(styleId);
        }
    }

    private void OnBookMusicStyleClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: StyleId styleId })
        {
            vm.ApplyMusicStyleCommand.Execute(styleId);
        }
    }

    private void OnAlignLeftClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetParagraphAlignmentCommand.Execute(ParagraphAlignment.Left);
        }
    }

    private void OnAlignCenterClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetParagraphAlignmentCommand.Execute(ParagraphAlignment.Center);
        }
    }

    private void OnAlignRightClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetParagraphAlignmentCommand.Execute(ParagraphAlignment.Right);
        }
    }

    private void OnAlignJustifyClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetParagraphAlignmentCommand.Execute(ParagraphAlignment.Justify);
        }
    }

    private void OnOutlineEntryClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control { Tag: BlockId blockId })
        {
            vm.NavigateToOutlineEntryCommand.Execute(blockId);
        }
    }

    private void OnExitMenuClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
