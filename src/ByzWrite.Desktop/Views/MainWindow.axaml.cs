using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;

namespace ByzWrite.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly IProjectFileDialogService? _fileDialogService;
    private MainViewModel? _subscribedViewModel;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Opened += OnWindowOpened;
        Closed += OnWindowClosed;
    }

    public MainWindow(MainViewModel viewModel, IProjectFileDialogService? fileDialogService = null)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _fileDialogService = fileDialogService;
        if (_fileDialogService is AvaloniaProjectFileDialogService avaloniaDialogs)
        {
            avaloniaDialogs.AttachTopLevel(this);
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

        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.FocusEditorRequested -= OnFocusEditorRequested;
            _subscribedViewModel = null;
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
