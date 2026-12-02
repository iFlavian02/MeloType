using System.Collections.Immutable;
using System.Globalization;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Desktop.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ByzWrite.Desktop.ViewModels;

public sealed partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IEditorShellController _shellController;
    private readonly IBackendRuntimeRegistry _backendRegistry;
    private readonly IOperationLogger _logger;

    public MainViewModel(
        IEditorShellController shellController,
        IBackendRuntimeRegistry backendRegistry,
        IOperationLogger logger)
    {
        ArgumentNullException.ThrowIfNull(shellController);
        ArgumentNullException.ThrowIfNull(backendRegistry);
        ArgumentNullException.ThrowIfNull(logger);

        _shellController = shellController;
        _backendRegistry = backendRegistry;
        _logger = logger;

        _shellController.StateChanged += OnShellStateChanged;
        ApplyState(_shellController.CurrentState);
        RegisteredBackends = _backendRegistry.GetAllBackends();
    }

    public ImmutableArray<BackendRuntimeInfo> RegisteredBackends { get; }

    [ObservableProperty]
    public partial EditorMode ActiveMode { get; private set; }

    [ObservableProperty]
    public partial string ActiveModeLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveModeDescription { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveModeStatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsNeumeMode { get; private set; }

    [ObservableProperty]
    public partial bool IsIsonMode { get; private set; }

    [ObservableProperty]
    public partial bool IsFreeTextMode { get; private set; }

    [ObservableProperty]
    public partial bool IsLyricsMode { get; private set; }

    [ObservableProperty]
    public partial bool IsSidePanelOpen { get; private set; }

    [ObservableProperty]
    public partial bool HasOpenDocument { get; private set; }

    [ObservableProperty]
    public partial long DocumentRevision { get; private set; }

    [ObservableProperty]
    public partial string DocumentStatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string RevisionStatusText { get; private set; } = string.Empty;

    [RelayCommand]
    private void SwitchMode(EditorMode mode)
    {
        _shellController.SwitchMode(mode);
    }

    [RelayCommand]
    private void ToggleSidePanel()
    {
        _shellController.ToggleSidePanel();
    }

    private void OnShellStateChanged(object? sender, EditorShellState state)
    {
        ApplyState(state);
    }

    private void ApplyState(EditorShellState state)
    {
        ActiveMode = state.ActiveMode;
        ActiveModeLabel = UiStrings.GetModeLabel(state.ActiveMode);
        ActiveModeDescription = UiStrings.GetModeDescription(state.ActiveMode);
        ActiveModeStatusText = $"{UiStrings.StatusModePrefix} {ActiveModeLabel}";

        IsNeumeMode = state.ActiveMode == EditorMode.Neume;
        IsIsonMode = state.ActiveMode == EditorMode.Ison;
        IsFreeTextMode = state.ActiveMode == EditorMode.FreeText;
        IsLyricsMode = state.ActiveMode == EditorMode.Lyrics;

        IsSidePanelOpen = state.IsSidePanelOpen;
        HasOpenDocument = state.HasOpenDocument;
        DocumentRevision = state.DocumentRevision;
        DocumentStatusText = state.HasOpenDocument && !string.IsNullOrWhiteSpace(state.DocumentTitle)
            ? state.DocumentTitle
            : UiStrings.DocumentStatusNone;
        RevisionStatusText = $"{UiStrings.StatusRevisionPrefix} {state.DocumentRevision.ToString(CultureInfo.InvariantCulture)}";
    }

    public void Dispose()
    {
        _shellController.StateChanged -= OnShellStateChanged;
        _ = _logger;
    }
}
