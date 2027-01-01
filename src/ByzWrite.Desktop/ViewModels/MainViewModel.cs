using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Resources;
using ByzWrite.Desktop.Services;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ByzWrite.Desktop.ViewModels;

public sealed record ActiveClusterComponentItem(
    ComponentId ComponentId,
    SignId SignId,
    string DisplayName,
    AnchorRole AnchorRole,
    int? AddedBeats = null)
{
    public bool IsKorona => SignId == new SignId("time.korona");
}

public sealed partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IEditorShellController _shellController;
    private readonly IBackendRuntimeRegistry _backendRegistry;
    private readonly IOperationLogger _logger;
    private readonly INotationCatalogProvider? _catalogProvider;
    private readonly SingleLineLayoutEngine? _lineLayoutEngine;
    private readonly IInternalClipboard _clipboard;
    private readonly IProjectStore? _projectStore;
    private readonly IProjectFileDialogService? _fileDialogService;
    private readonly IKoronaDurationPromptService? _koronaPromptService;
    private readonly IRecoveryStore? _recoveryStore;
    private readonly AutosaveOptions _autosaveOptions;
    private readonly IDocumentResourcePreflightService? _resourcePreflightService;
    private readonly IImageAssetLoader? _imageAssetLoader;
    private readonly ILayoutEngine? _pagedLayoutEngine;
    private readonly IPdfExporter? _pdfExporter;
    private readonly IFontResolver? _fontResolver;
    private readonly PagedLayoutCoordinator? _pagedLayoutCoordinator;
    private readonly PlaybackCoordinator? _playbackCoordinator;
    private readonly SynchronizationContext? _uiSyncContext;
    private ProjectDocumentWorkspace? _workspace;
    private CancellationTokenSource? _pdfExportCts;
    private string? _pendingLegacyMigrationPath;
    private bool _feedbackOwnedByPagedLayout;
    private bool _syncingMode;
    private bool _syncingZoom;
    private bool _refreshingStyleSelections;
    private bool _disposed;

    public MainViewModel(
        IEditorShellController shellController,
        IBackendRuntimeRegistry backendRegistry,
        IOperationLogger logger,
        INotationCatalogProvider? catalogProvider = null,
        SingleLineLayoutEngine? lineLayoutEngine = null,
        ILinePreviewPainter? linePreviewPainter = null,
        IInternalClipboard? clipboard = null,
        IProjectStore? projectStore = null,
        IProjectFileDialogService? fileDialogService = null,
        IRecoveryStore? recoveryStore = null,
        AutosaveOptions? autosaveOptions = null,
        IDocumentResourcePreflightService? resourcePreflightService = null,
        IImageAssetLoader? imageAssetLoader = null,
        ILayoutEngine? pagedLayoutEngine = null,
        IPagedSurfacePainter? pagedSurfacePainter = null,
        IUiThreadDispatcher? uiDispatcher = null,
        IPdfExporter? pdfExporter = null,
        IFontResolver? fontResolver = null,
        IScoreInterpreter? scoreInterpreter = null,
        ITimelineSynthesizer? timelineSynthesizer = null,
        IAudioOutput? audioOutput = null,
        IKoronaDurationPromptService? koronaPromptService = null,
        IPdfRasterizer? pdfRasterizer = null,
        IImageSourceDecoder? imageSourceDecoder = null,
        IClipboardImageService? clipboardImageService = null,
        ISourceCropPreparer? sourceCropPreparer = null)
    {
        ArgumentNullException.ThrowIfNull(shellController);
        ArgumentNullException.ThrowIfNull(backendRegistry);
        ArgumentNullException.ThrowIfNull(logger);

        _shellController = shellController;
        _backendRegistry = backendRegistry;
        _logger = logger;
        _catalogProvider = catalogProvider;
        _lineLayoutEngine = lineLayoutEngine;
        LinePreviewPainter = linePreviewPainter;
        PagedSurfacePainter = pagedSurfacePainter;
        _clipboard = clipboard ?? new InMemoryClipboard();
        _projectStore = projectStore;
        _fileDialogService = fileDialogService;
        _koronaPromptService = koronaPromptService;
        _recoveryStore = recoveryStore;
        _autosaveOptions = autosaveOptions ?? new AutosaveOptions();
        _resourcePreflightService = resourcePreflightService;
        _imageAssetLoader = imageAssetLoader;
        _pagedLayoutEngine = pagedLayoutEngine;
        _pdfExporter = pdfExporter;
        _fontResolver = fontResolver;
        _uiSyncContext = SynchronizationContext.Current;

        var resolvedUiDispatcher = uiDispatcher ?? new SynchronizationContextUiDispatcher(_uiSyncContext);

        if (pagedLayoutEngine is not null)
        {
            _pagedLayoutCoordinator = new PagedLayoutCoordinator(
                pagedLayoutEngine,
                _logger,
                resolvedUiDispatcher);
            _pagedLayoutCoordinator.LayoutPublished += OnPagedLayoutPublished;
            _pagedLayoutCoordinator.LayoutFailed += OnPagedLayoutFailed;
            _pagedLayoutCoordinator.StateChanged += OnPagedLayoutStateChanged;
        }

        if (scoreInterpreter is not null && timelineSynthesizer is not null && audioOutput is not null)
        {
            _playbackCoordinator = new PlaybackCoordinator(
                scoreInterpreter,
                timelineSynthesizer,
                audioOutput,
                _logger,
                resolvedUiDispatcher);
            _playbackCoordinator.PositionChanged += OnPlaybackPositionChanged;
            _playbackCoordinator.PlaybackFaulted += OnPlaybackFaulted;
        }

        SelectedPlaybackInitialPitch = PlaybackInitialPitchChoices[1]; // Pa default
        SelectedPlaybackScale = PlaybackScaleChoices[0]; // Diatonic (72-moria) default
        InitializePlaybackCoverage();

        PdfPreview = new PdfPreviewViewModel(
            pdfRasterizer,
            _fileDialogService,
            _logger,
            resolvedUiDispatcher,
            sourceCropPreparer: sourceCropPreparer,
            getActiveSession: () => ActiveSession);

        ImagePreview = new ImagePreviewViewModel(
            imageSourceDecoder,
            _fileDialogService,
            clipboardImageService,
            _logger,
            sourceCropPreparer,
            getActiveSession: () => ActiveSession);

        PdfPreview.PropertyChanged += OnPdfPreviewPropertyChanged;
        ImagePreview.PropertyChanged += OnImagePreviewPropertyChanged;
        PdfPreview.SubmissionCaptured += OnTranscriptionSubmissionCaptured;
        ImagePreview.SubmissionCaptured += OnTranscriptionSubmissionCaptured;

        _shellController.StateChanged += OnShellStateChanged;
        ApplyShellState(_shellController.CurrentState);
        RegisteredBackends = _backendRegistry.GetAllBackends();
        InitializeMusicFontOptions();
    }

    public ImmutableArray<BackendRuntimeInfo> RegisteredBackends { get; }

    public ILinePreviewPainter? LinePreviewPainter { get; }

    public IPagedSurfacePainter? PagedSurfacePainter { get; }

    public PdfPreviewViewModel PdfPreview { get; }

    public ImagePreviewViewModel ImagePreview { get; }

    public bool IsImportPreviewOpen => PdfPreview.IsOpen || ImagePreview.IsOpen;

    [ObservableProperty]
    public partial TranscriptionRequestSubmission? LastCapturedTranscriptionSubmission { get; private set; }

    [ObservableProperty]
    public partial bool HasCapturedTranscriptionSubmission { get; private set; }

    [ObservableProperty]
    public partial string CapturedTranscriptionSummaryText { get; private set; } = string.Empty;

    public PagedLayoutCoordinator? ActivePagedLayoutCoordinator => _pagedLayoutCoordinator;

    public PlaybackCoordinator? ActivePlaybackCoordinator => _playbackCoordinator;

    public EditorSession? ActiveSession { get; private set; }

    public ProjectDocumentWorkspace? ActiveWorkspace => _workspace;

    public AutosaveCoordinator? ActiveAutosaveCoordinator { get; private set; }

    public SessionId? ActiveSessionId => _workspace?.SessionId;

    public DocumentId? ActiveDocumentId => _workspace?.DocumentId;

    public event EventHandler? FocusEditorRequested;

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

    [ObservableProperty]
    public partial string? CurrentFilePath { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial string WindowTitle { get; private set; } = UiStrings.AppTitle;

    [ObservableProperty]
    public partial EditorInputController? ActiveInputController { get; private set; }

    [ObservableProperty]
    public partial SingleLineLayoutResult? ActiveLineLayout { get; private set; }

    [ObservableProperty]
    public partial LayoutSnapshot? ActivePagedLayout { get; private set; }

    [ObservableProperty]
    public partial LayoutJobIdentity? ActivePagedLayoutIdentity { get; private set; }

    [ObservableProperty]
    public partial bool IsPagedLayoutInProgress { get; private set; }

    [ObservableProperty]
    public partial bool IsPdfExportInProgress { get; private set; }

    [ObservableProperty]
    public partial Diagnostic? LastPagedLayoutError { get; private set; }

    [ObservableProperty]
    public partial double ZoomFactor { get; set; } = 1.0;

    [ObservableProperty]
    public partial double ZoomPercent { get; set; } = 100.0;

    [ObservableProperty]
    public partial string ZoomPercentLabel { get; private set; } = "100%";

    partial void OnZoomFactorChanged(double value)
    {
        if (!double.IsFinite(value) || value <= 0.0)
        {
            ZoomFactor = 1.0;
            return;
        }

        var clamped = Math.Clamp(value, 0.25, 4.0);
        if (Math.Abs(clamped - value) > 1e-9)
        {
            ZoomFactor = clamped;
            return;
        }

        if (!_syncingZoom)
        {
            _syncingZoom = true;
            try
            {
                var pct = Math.Round(clamped * 100.0);
                ZoomPercent = Math.Clamp(pct, 70.0, 140.0);
                ZoomPercentLabel = $"{pct.ToString(CultureInfo.InvariantCulture)}%";
            }
            finally
            {
                _syncingZoom = false;
            }
        }
    }

    partial void OnZoomPercentChanged(double value)
    {
        if (!double.IsFinite(value))
        {
            ZoomPercent = 100.0;
            return;
        }

        var clamped = Math.Clamp(Math.Round(value), 70.0, 140.0);
        if (Math.Abs(clamped - value) > 1e-9)
        {
            ZoomPercent = clamped;
            return;
        }

        if (!_syncingZoom)
        {
            _syncingZoom = true;
            try
            {
                ZoomFactor = Math.Round(clamped / 100.0, 2);
                ZoomPercentLabel = $"{clamped.ToString(CultureInfo.InvariantCulture)}%";
            }
            finally
            {
                _syncingZoom = false;
            }
        }
    }

    [RelayCommand]
    private void ZoomIn() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor + 0.25, 2), 0.25, 4.0);

    [RelayCommand]
    private void ZoomOut() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor - 0.25, 2), 0.25, 4.0);

    [RelayCommand]
    private void ZoomStepIn() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor + 0.10, 2), 0.70, 1.40);

    [RelayCommand]
    private void ZoomStepOut() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor - 0.10, 2), 0.70, 1.40);

    [RelayCommand]
    private void ResetZoom() => ZoomFactor = 1.0;

    // --- Ribbon, View Mode, Status Bar & Command Search ---

    [ObservableProperty]
    public partial RibbonTab ActiveRibbonTab { get; set; } = RibbonTab.NeumeEditing;

    [ObservableProperty]
    public partial bool IsNeumeEditingTab { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsTextFormattingTab { get; private set; }

    [ObservableProperty]
    public partial bool IsPageLayoutTab { get; private set; }

    [ObservableProperty]
    public partial bool IsPlaybackTab { get; private set; }

    [ObservableProperty]
    public partial bool IsAiTranscribeTab { get; private set; }

    partial void OnActiveRibbonTabChanged(RibbonTab value)
    {
        IsNeumeEditingTab = value == RibbonTab.NeumeEditing;
        IsTextFormattingTab = value == RibbonTab.TextFormatting;
        IsPageLayoutTab = value == RibbonTab.PageLayout;
        IsPlaybackTab = value == RibbonTab.Playback;
        IsAiTranscribeTab = value == RibbonTab.AiTranscribe;
    }

    [RelayCommand]
    private void SelectRibbonTab(RibbonTab tab) => ActiveRibbonTab = tab;

    [ObservableProperty]
    public partial bool IsReadView { get; private set; }

    [ObservableProperty]
    public partial bool IsSinglePageView { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsRibbonVisible { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsRulerVisible { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsSidePanelDisplayed { get; private set; } = true;

    [RelayCommand]
    private void SetSinglePageView()
    {
        IsReadView = false;
        UpdateChromeVisibility();
    }

    [RelayCommand]
    private void SetReadView()
    {
        IsReadView = true;
        UpdateChromeVisibility();
    }

    private void UpdateChromeVisibility()
    {
        IsSinglePageView = !IsReadView;
        IsRibbonVisible = !IsReadView;
        IsRulerVisible = !IsReadView;
        IsSidePanelDisplayed = IsSidePanelOpen && !IsReadView;
    }

    [ObservableProperty]
    public partial string PageStatusText { get; private set; } = "Page 1 of 1";

    [ObservableProperty]
    public partial string SectionStatusText { get; private set; } = UiStrings.StatusDefaultSection;

    [ObservableProperty]
    public partial string CommandSearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ImmutableArray<CommandSearchItem> CommandSearchResults { get; private set; } = ImmutableArray<CommandSearchItem>.Empty;

    [ObservableProperty]
    public partial bool IsCommandSearchOpen { get; private set; }

    partial void OnCommandSearchQueryChanged(string value)
    {
        RefreshCommandSearchResults(value);
    }

    [RelayCommand]
    private void ClearCommandSearch()
    {
        CommandSearchQuery = string.Empty;
        CommandSearchResults = ImmutableArray<CommandSearchItem>.Empty;
        IsCommandSearchOpen = false;
    }

    [RelayCommand]
    private void ExecuteTopCommandSearchResult()
    {
        if (!CommandSearchResults.IsEmpty)
        {
            ExecuteCommandSearchItem(CommandSearchResults[0]);
        }
    }

    [RelayCommand]
    private void ExecuteCommandSearchItem(CommandSearchItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearCommandSearch();

        if (item.NeumeSignId is { } neumeSignId)
        {
            ApplyNeumeSign(neumeSignId);
            return;
        }

        if (item.IsonSignId is { } isonSignId)
        {
            ApplyIsonSign(isonSignId);
            return;
        }

        switch (item.Id)
        {
            case "cmd.new":
                NewDocument();
                break;
            case "cmd.open":
                _ = OpenDocumentAsync();
                break;
            case "cmd.save":
                _ = SaveDocumentAsync();
                break;
            case "cmd.saveas":
                _ = SaveDocumentAsAsync();
                break;
            case "cmd.exportpdf":
                _ = ExportPdfAsync();
                break;
            case "cmd.undo":
                Undo();
                break;
            case "cmd.redo":
                Redo();
                break;
            case "cmd.validate":
                ValidateDocumentResources();
                break;
            case "cmd.pagebreak":
                InsertPageBreak();
                break;
            case "cmd.chapterbreak":
                InsertChapterBreak();
                break;
            case "cmd.newchant":
                StartNewChant();
                break;
            case "cmd.insertimage":
                _ = InsertImageAsync();
                break;
            case "cmd.insertdecoration":
                _ = InsertDecorationAsync();
                break;
            case "cmd.inspector":
                ToggleSidePanel();
                break;
            case "cmd.readview":
                SetReadView();
                break;
            case "cmd.singlepage":
                SetSinglePageView();
                break;
            case "cmd.mode.neume":
                SwitchMode(EditorMode.Neume);
                break;
            case "cmd.mode.ison":
                SwitchMode(EditorMode.Ison);
                break;
            case "cmd.mode.freetext":
                SwitchMode(EditorMode.FreeText);
                break;
            case "cmd.mode.lyrics":
                SwitchMode(EditorMode.Lyrics);
                break;
            case "cmd.tab.neume":
                SelectRibbonTab(RibbonTab.NeumeEditing);
                break;
            case "cmd.tab.text":
                SelectRibbonTab(RibbonTab.TextFormatting);
                break;
            case "cmd.tab.layout":
                SelectRibbonTab(RibbonTab.PageLayout);
                break;
            case "cmd.tab.playback":
                SelectRibbonTab(RibbonTab.Playback);
                break;
            case "cmd.tab.ai":
                SelectRibbonTab(RibbonTab.AiTranscribe);
                break;
            case "cmd.playback.play":
                _ = PlayChantAsync();
                break;
            case "cmd.playback.pause":
                _ = PauseChantAsync();
                break;
            case "cmd.playback.stop":
                _ = StopChantAsync();
                break;
            case "cmd.import.pdf":
                _ = ScanManuscriptPdfAsync();
                break;
            case "cmd.import.image":
                _ = OpenSourceImagePreviewAsync();
                break;
            case "cmd.import.clipboardimage":
                _ = PasteSourceImagePreviewAsync();
                break;
        }
    }

    private void RefreshCommandSearchResults(string? rawQuery)
    {
        if (string.IsNullOrWhiteSpace(rawQuery))
        {
            CommandSearchResults = ImmutableArray<CommandSearchItem>.Empty;
            IsCommandSearchOpen = false;
            return;
        }

        var query = rawQuery.Trim();
        var candidates = new List<CommandSearchItem>(32)
        {
            new("cmd.new", "New Document", "File", "Ctrl+N"),
            new("cmd.open", "Open Project...", "File", "Ctrl+O"),
            new("cmd.save", "Save", "File", "Ctrl+S"),
            new("cmd.saveas", "Save As...", "File", "Ctrl+Shift+S"),
            new("cmd.exportpdf", "Export PDF...", "File"),
            new("cmd.undo", "Undo", "Edit", "Ctrl+Z"),
            new("cmd.redo", "Redo", "Edit", "Ctrl+Y"),
            new("cmd.validate", "Validate Document", "Tools"),
            new("cmd.pagebreak", "Insert Page Break", "Layout"),
            new("cmd.chapterbreak", "Insert Chapter Break", "Layout"),
            new("cmd.newchant", "Start New Chant", "Structure"),
            new("cmd.insertimage", "Insert Image...", "Insert"),
            new("cmd.insertdecoration", "Insert Decoration...", "Insert"),
            new("cmd.inspector", "Toggle Inspector Panel", "View"),
            new("cmd.readview", "Read View", "View"),
            new("cmd.singlepage", "Single Page View", "View"),
            new("cmd.mode.neume", "Neume Mode", "Mode", "F9"),
            new("cmd.mode.ison", "Ison Mode", "Mode", "F10"),
            new("cmd.mode.freetext", "Free Text Mode", "Mode", "F11"),
            new("cmd.mode.lyrics", "Lyrics Mode", "Mode", "F12"),
            new("cmd.tab.neume", "Neume Editing Tab", "Ribbon"),
            new("cmd.tab.text", "Text Formatting Tab", "Ribbon"),
            new("cmd.tab.layout", "Page Layout Tab", "Ribbon"),
            new("cmd.tab.playback", "Playback Tab", "Ribbon"),
            new("cmd.tab.ai", "AI Transcribe Tab", "Ribbon"),
            new("cmd.playback.play", "Play Chant", "Playback"),
            new("cmd.playback.pause", "Pause Playback", "Playback"),
            new("cmd.playback.stop", "Stop Playback", "Playback"),
            new("cmd.import.pdf", "Open PDF Preview...", "Import"),
            new("cmd.import.image", "Open Photo / Image Preview...", "Import"),
            new("cmd.import.clipboardimage", "Paste Image Snippet...", "Import"),
        };

        if (HasOpenDocument)
        {
            foreach (var item in BaseNeumeItems)
            {
                candidates.Add(new CommandSearchItem(item.SignId.Value, item.NameEn, "Neume", item.ShortcutLabel, NeumeSignId: item.SignId));
            }

            foreach (var item in CompoundNeumeItems)
            {
                candidates.Add(new CommandSearchItem(item.SignId.Value, item.NameEn, "Compound", item.ShortcutLabel, NeumeSignId: item.SignId));
            }

            foreach (var item in ComponentNeumeItems)
            {
                candidates.Add(new CommandSearchItem(item.SignId.Value, item.NameEn, "Quality/Time", item.ShortcutLabel, NeumeSignId: item.SignId));
            }

            foreach (var item in FthoraAndMarkItems)
            {
                candidates.Add(new CommandSearchItem(item.SignId.Value, item.NameEn, "Mark", item.ShortcutLabel, NeumeSignId: item.SignId));
            }

            foreach (var item in IsonPaletteItems)
            {
                candidates.Add(new CommandSearchItem(item.SignId.Value, $"Ison {item.ShortLabel} ({item.NameEn})", "Ison", item.ShortcutLabel, IsonSignId: item.SignId));
            }
        }

        var matches = ImmutableArray.CreateBuilder<CommandSearchItem>();
        foreach (var candidate in candidates)
        {
            if (candidate.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                candidate.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                candidate.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(candidate);
                if (matches.Count >= 10)
                {
                    break;
                }
            }
        }

        CommandSearchResults = matches.ToImmutable();
        IsCommandSearchOpen = matches.Count > 0;
    }

    // --- Neume Editing Ribbon Controls ---

    [ObservableProperty]
    public partial ImmutableArray<MusicFontOption> AvailableMusicFonts { get; private set; } =
        [new MusicFontOption(FontProfileId.DefaultEzPsaltica, "EZ Psaltica")];

    [ObservableProperty]
    public partial MusicFontOption? SelectedMusicFontOption { get; set; }

    partial void OnSelectedMusicFontOptionChanged(MusicFontOption? value)
    {
        if (_refreshingStyleSelections || value is null || ActiveSession is null)
        {
            return;
        }

        var styleId = ActiveSession.CurrentSnapshot.Document.Styles.DefaultMusicStyleId;
        _ = UpdateMusicStyleDefinition(styleId, fontProfileId: value.ProfileId);
    }

    public ImmutableArray<double> MusicFontSizeChoices { get; } = [18.0, 20.0, 22.0, 24.0, 26.0, 30.0];

    [ObservableProperty]
    public partial double SelectedMusicFontSizePt { get; set; } = 24.0;

    partial void OnSelectedMusicFontSizePtChanged(double value)
    {
        if (_refreshingStyleSelections || ActiveSession is null || value <= 0.0)
        {
            return;
        }

        var styleId = ActiveSession.CurrentSnapshot.Document.Styles.DefaultMusicStyleId;
        _ = UpdateMusicStyleDefinition(styleId, fontSizePt: value);
    }

    [ObservableProperty]
    public partial bool IsNeumeInkBlack { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsNeumeInkRed { get; private set; }

    [ObservableProperty]
    public partial bool IsRubricMusicStyleActive { get; private set; }

    [RelayCommand]
    private void SetNeumeInkColor(string? colorHex)
    {
        if (ActiveSession is null || string.IsNullOrWhiteSpace(colorHex))
        {
            return;
        }

        var styleId = ActiveSession.CurrentSnapshot.Document.Styles.DefaultMusicStyleId;
        _ = UpdateMusicStyleDefinition(styleId, primaryColorHex: colorHex.Trim());
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ToggleRubricMusicStyle()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var doc = ActiveSession.CurrentSnapshot.Document;
        var targetStyleId = IsRubricMusicStyleActive
            ? doc.Styles.DefaultMusicStyleId
            : DocumentStyles.BuiltinRubricMusicStyleId;

        if (ActiveSession.ActiveCluster is not null)
        {
            ApplyMusicStyle(targetStyleId);
            return;
        }

        var defaultId = doc.Styles.DefaultMusicStyleId;
        var targetHex = IsRubricMusicStyleActive ? "#1F1F1F" : "#A62626";
        _ = UpdateMusicStyleDefinition(defaultId, primaryColorHex: targetHex);
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [ObservableProperty]
    public partial string RowSpacingLabel { get; private set; } = "1.35×";

    [ObservableProperty]
    public partial string ParagraphGapLabel { get; private set; } = "6 pt";

    [RelayCommand]
    private void IncreaseRowSpacing()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.ActiveParagraphStyle?.LineHeightMultiplier ?? 1.35;
        var next = Math.Clamp(Math.Round(current + 0.05, 2), 1.00, 2.20);
        _ = UpdateParagraphStyleDefinition(ActiveParagraphStyleId, lineHeightMultiplier: next);
    }

    [RelayCommand]
    private void DecreaseRowSpacing()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.ActiveParagraphStyle?.LineHeightMultiplier ?? 1.35;
        var next = Math.Clamp(Math.Round(current - 0.05, 2), 1.00, 2.20);
        _ = UpdateParagraphStyleDefinition(ActiveParagraphStyleId, lineHeightMultiplier: next);
    }

    [RelayCommand]
    private void IncreaseParagraphGap()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.ActiveParagraphStyle?.SpaceAfterPt ?? 6.0;
        var next = Math.Clamp(Math.Round(current + 2.0, 1), 0.0, 36.0);
        _ = UpdateParagraphStyleDefinition(ActiveParagraphStyleId, spaceAfterPt: next);
    }

    [RelayCommand]
    private void DecreaseParagraphGap()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.ActiveParagraphStyle?.SpaceAfterPt ?? 6.0;
        var next = Math.Clamp(Math.Round(current - 2.0, 1), 0.0, 36.0);
        _ = UpdateParagraphStyleDefinition(ActiveParagraphStyleId, spaceAfterPt: next);
    }

    public ImmutableArray<NeumeTrackingOption> NeumeTrackingChoices { get; } =
    [
        new NeumeTrackingOption("Compact (0.15 em)", 0.15),
        new NeumeTrackingOption("Normal (0.25 em)", 0.25),
        new NeumeTrackingOption("Wide (0.40 em)", 0.40),
    ];

    [ObservableProperty]
    public partial NeumeTrackingOption? SelectedNeumeTracking { get; set; }

    partial void OnSelectedNeumeTrackingChanged(NeumeTrackingOption? value)
    {
        if (_refreshingStyleSelections || value is null || ActiveSession is null)
        {
            return;
        }

        var styleId = ActiveSession.CurrentSnapshot.Document.Styles.DefaultMusicStyleId;
        _ = UpdateMusicStyleDefinition(styleId, clusterGapEm: value.ClusterGapEm);
    }

    [ObservableProperty]
    public partial string VisualOffsetXLabel { get; private set; } = "0";

    [ObservableProperty]
    public partial string VisualOffsetYLabel { get; private set; } = "0";

    [RelayCommand]
    private void NudgeVisualX(double deltaEm) => NudgeActiveVisualOffset(deltaEm, 0.0);

    [RelayCommand]
    private void NudgeVisualY(double deltaEm) => NudgeActiveVisualOffset(0.0, deltaEm);

    private void NudgeActiveVisualOffset(double deltaXEm, double deltaYEm)
    {
        if (ActiveSession?.ActiveCluster is not { } cluster)
        {
            return;
        }

        var blockId = ActiveSession.ActiveParagraph?.Id ?? ActiveSession.Caret.BlockId;
        var target = ActiveSession.SelectedVisualTarget is { } vt && vt.ClusterId == cluster.Id
            ? vt
            : new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.ClusterBase);

        var doc = ActiveSession.CurrentSnapshot.Document;
        var musicStyle = doc.Styles.ResolveMusicStyle(cluster.MusicStyleId ?? doc.Styles.DefaultMusicStyleId);
        var fontSizePt = musicStyle is { FontSizePt: > 0 } ? musicStyle.FontSizePt : 24.0;

        var beginResult = ActiveSession.BeginVisualDrag(target, fontSizePt);
        if (beginResult.IsFailure)
        {
            SetFeedback(beginResult.Error);
            return;
        }

        var updateResult = ActiveSession.UpdateVisualDragDeltaEm(deltaXEm, deltaYEm);
        if (updateResult.IsFailure)
        {
            ActiveSession.CancelVisualDrag();
            SetFeedback(updateResult.Error);
            return;
        }

        var commitResult = ActiveSession.CommitVisualDrag();
        if (commitResult.IsFailure)
        {
            SetFeedback(commitResult.Error);
            return;
        }

        ClearFeedback();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    // --- Text Formatting Ribbon Controls ---

    public ImmutableArray<string> TextFontFamilyChoices { get; private set; } = ["Noto Serif", "Times New Roman", "Georgia", "Palatino Linotype"];

    [ObservableProperty]
    public partial string? SelectedTextFontFamily { get; set; } = "Noto Serif";

    [ObservableProperty]
    public partial string? SelectedReplacementTextFont { get; set; } = "Noto Serif";

    [ObservableProperty]
    public partial bool HasMissingTextFonts { get; private set; }

    public ImmutableArray<string> MissingTextFontFamilies { get; private set; } = ImmutableArray<string>.Empty;

    partial void OnSelectedTextFontFamilyChanged(string? value)
    {
        if (_refreshingStyleSelections || string.IsNullOrWhiteSpace(value) || ActiveSession is null)
        {
            return;
        }

        _ = UpdateTextStyleDefinition(ActiveSession.ActiveTextStyle.Id, fontFamily: value);
    }

    public ImmutableArray<double> TextFontSizeChoices { get; } = [10.0, 11.0, 12.0, 14.0, 16.0, 18.0, 24.0];

    [ObservableProperty]
    public partial double SelectedTextFontSizePt { get; set; } = 11.0;

    partial void OnSelectedTextFontSizePtChanged(double value)
    {
        if (_refreshingStyleSelections || ActiveSession is null || value <= 0.0)
        {
            return;
        }

        _ = UpdateTextStyleDefinition(ActiveSession.ActiveTextStyle.Id, fontSizePt: value);
    }

    public ImmutableArray<double> LineHeightChoices { get; } = [1.15, 1.25, 1.35, 1.40, 1.60];

    [ObservableProperty]
    public partial double SelectedLineHeightMultiplier { get; set; } = 1.35;

    partial void OnSelectedLineHeightMultiplierChanged(double value)
    {
        if (_refreshingStyleSelections || ActiveSession is null || value <= 0.0)
        {
            return;
        }

        _ = UpdateParagraphStyleDefinition(ActiveParagraphStyleId, lineHeightMultiplier: value);
    }

    [ObservableProperty]
    public partial bool IsTextInkBlack { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsTextInkRed { get; private set; }

    // --- Page Layout Ribbon Controls ---

    public ImmutableArray<PageSizePreset> PageSizePresets { get; } =
    [
        new PageSizePreset("A4 (210 × 297 mm)", PageSettings.DefaultA4WidthPt, PageSettings.DefaultA4HeightPt),
        new PageSizePreset("Letter (8.5 × 11 in)", 612.0, 792.0),
        new PageSizePreset("Liturgical Quarto", 481.89, 680.31),
    ];

    [ObservableProperty]
    public partial PageSizePreset? SelectedPageSizePreset { get; set; }

    partial void OnSelectedPageSizePresetChanged(PageSizePreset? value)
    {
        if (_refreshingStyleSelections || value is null || ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.CurrentSnapshot.Document.PageSettings;
        _ = UpdatePageSettings(current with { WidthPt = value.WidthPt, HeightPt = value.HeightPt });
    }

    public ImmutableArray<MarginPreset> MarginPresets { get; } =
    [
        new MarginPreset("Normal (20 mm)", 56.69),
        new MarginPreset("Narrow (12 mm)", 34.02),
        new MarginPreset("Wide (28 mm)", 79.37),
    ];

    [ObservableProperty]
    public partial MarginPreset? SelectedMarginPreset { get; set; }

    partial void OnSelectedMarginPresetChanged(MarginPreset? value)
    {
        if (_refreshingStyleSelections || value is null || ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.CurrentSnapshot.Document.PageSettings;
        _ = UpdatePageSettings(current with
        {
            TopMarginPt = value.MarginPt,
            BottomMarginPt = value.MarginPt,
            InnerMarginPt = value.MarginPt,
            OuterMarginPt = value.MarginPt,
        });
    }

    // --- Playback & AI Transcribe Controls ---

    [ObservableProperty]
    public partial int PlaybackTempoBpm { get; set; } = 72;

    [ObservableProperty]
    public partial string PlaybackTempoLabel { get; private set; } = "72 BPM";

    partial void OnPlaybackTempoBpmChanged(int value)
    {
        var clamped = Math.Clamp(value, 30, 240);
        if (clamped != value)
        {
            PlaybackTempoBpm = clamped;
            return;
        }

        PlaybackTempoLabel = $"{clamped.ToString(CultureInfo.InvariantCulture)} BPM";
    }

    [RelayCommand]
    private void IncreaseTempo() => PlaybackTempoBpm = Math.Clamp(PlaybackTempoBpm + 4, 30, 240);

    [RelayCommand]
    private void DecreaseTempo() => PlaybackTempoBpm = Math.Clamp(PlaybackTempoBpm - 4, 30, 240);

    public ImmutableArray<PlaybackPitchOption> PlaybackInitialPitchChoices { get; } =
    [
        new("Ni", PitchDescriptor.Ni),
        new("Pa", PitchDescriptor.Pa),
        new("Vu", PitchDescriptor.Vu),
        new("Ga", PitchDescriptor.Ga),
        new("Di", PitchDescriptor.Di),
        new("Ke", PitchDescriptor.Ke),
        new("Zo", PitchDescriptor.Zo),
    ];

    [ObservableProperty]
    public partial PlaybackPitchOption? SelectedPlaybackInitialPitch { get; set; }

    [ObservableProperty]
    public partial double PlaybackMelodyVolume { get; set; } = 0.85;

    [ObservableProperty]
    public partial string PlaybackMelodyVolumeLabel { get; private set; } = "85%";

    partial void OnPlaybackMelodyVolumeChanged(double value)
    {
        var clamped = double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.0;
        if (Math.Abs(clamped - value) > 1e-9 || !double.IsFinite(value))
        {
            PlaybackMelodyVolume = clamped;
            return;
        }

        PlaybackMelodyVolumeLabel = $"{Math.Round(clamped * 100.0).ToString(CultureInfo.InvariantCulture)}%";
        _playbackCoordinator?.SetMelodyVolume(clamped);
    }

    [ObservableProperty]
    public partial double PlaybackIsonVolume { get; set; } = 0.55;

    [ObservableProperty]
    public partial string PlaybackIsonVolumeLabel { get; private set; } = "55%";

    partial void OnPlaybackIsonVolumeChanged(double value)
    {
        var clamped = double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.0;
        if (Math.Abs(clamped - value) > 1e-9 || !double.IsFinite(value))
        {
            PlaybackIsonVolume = clamped;
            return;
        }

        PlaybackIsonVolumeLabel = $"{Math.Round(clamped * 100.0).ToString(CultureInfo.InvariantCulture)}%";
        _playbackCoordinator?.SetIsonVolume(clamped);
    }

    [ObservableProperty]
    public partial PlaybackState PlaybackState { get; private set; } = PlaybackState.Stopped;

    [ObservableProperty]
    public partial bool IsPlaybackPlaying { get; private set; }

    [ObservableProperty]
    public partial bool IsPlaybackPaused { get; private set; }

    [ObservableProperty]
    public partial bool CanPlayOrResumePlayback { get; private set; }

    [ObservableProperty]
    public partial bool CanPlayFromSelectedNeume { get; private set; }

    [ObservableProperty]
    public partial bool CanPausePlayback { get; private set; }

    [ObservableProperty]
    public partial bool CanStopPlayback { get; private set; }

    [ObservableProperty]
    public partial string PlayButtonLabel { get; private set; } = UiStrings.TitleBarPlayLabel;

    [ObservableProperty]
    public partial InlineId? PlaybackHighlightNodeId { get; private set; }

    [ObservableProperty]
    public partial long PlaybackSamplePosition { get; private set; }

    [ObservableProperty]
    public partial long PlaybackTotalSamples { get; private set; }

    [ObservableProperty]
    public partial double PlaybackElapsedSeconds { get; private set; }

    [ObservableProperty]
    public partial double PlaybackTotalDurationSeconds { get; private set; }

    [ObservableProperty]
    public partial string PlaybackPositionText { get; private set; } = "00:00 / 00:00";

    [ObservableProperty]
    public partial ImmutableArray<Diagnostic> LastPlaybackDiagnostics { get; private set; } = ImmutableArray<Diagnostic>.Empty;

    [ObservableProperty]
    public partial Diagnostic? LastPlaybackError { get; private set; }

    partial void OnHasOpenDocumentChanged(bool value) => UpdatePlaybackActionFlags();

    public ImmutableArray<PlaybackScaleOption> PlaybackScaleChoices { get; } =
    [
        new("Diatonic (72-moria)", ScaleProfileRef.DiatonicByz72, UseMinimalProfile: false),
        new("Soft Chromatic (72-moria)", ScaleProfileRef.SoftChromaticByz72, UseMinimalProfile: false),
        new("Hard Chromatic (72-moria)", ScaleProfileRef.HardChromaticByz72, UseMinimalProfile: false),
        new("Enharmonic (72-moria)", ScaleProfileRef.EnharmonicByz72, UseMinimalProfile: false),
        new("Minimal Diatonic (12-TET)", ScaleProfileRef.DiatonicDefault, UseMinimalProfile: true),
    ];

    [ObservableProperty]
    public partial PlaybackScaleOption? SelectedPlaybackScale { get; set; }

    public PlaybackCoverageReport? PlaybackCoverage { get; private set; }

    [ObservableProperty]
    public partial string PlaybackCoverageSummaryText { get; private set; } = string.Empty;

    public ImmutableArray<CategoryCoverageSummary> PlaybackCoverageCategories { get; private set; } = ImmutableArray<CategoryCoverageSummary>.Empty;

    public ImmutableArray<SignCoverageEntry> PendingPlaybackSigns { get; private set; } = ImmutableArray<SignCoverageEntry>.Empty;

    private void InitializePlaybackCoverage()
    {
        if (_catalogProvider is null)
        {
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            return;
        }

        var report = PlaybackCoverageReporter.Build(catalogResult.Value);
        PlaybackCoverage = report;
        PlaybackCoverageSummaryText = PlaybackCoverageReporter.FormatShortSummary(report);
        PlaybackCoverageCategories = report.Categories;
        PendingPlaybackSigns =
        [
            .. report.Signs.Where(static s => s.ExtendedPlayback == PlaybackCoverageClassification.PendingAuthorEvidence),
        ];
    }

    [RelayCommand]
    public async Task PlayChantAsync()
    {
        if (_playbackCoordinator is null)
        {
            SetInfoFeedback(UiStrings.PlaybackUnavailableMessage);
            return;
        }

        if (ActiveSession is null)
        {
            return;
        }

        var snapshot = ActiveSession.CurrentSnapshot;
        var sectionId = ActiveSession.ActiveMusicSection?.Id
            ?? (snapshot.Document.MusicSections.IsEmpty ? (MusicSectionId?)null : snapshot.Document.MusicSections[0].Id);
        if (sectionId is not { } resolvedSectionId)
        {
            SetInfoFeedback(UiStrings.PlaybackEmptySectionMessage);
            return;
        }

        var initialPitch = SelectedPlaybackInitialPitch?.Pitch ?? PitchDescriptor.Pa;
        var selectedScale = SelectedPlaybackScale ?? PlaybackScaleChoices[0];
        var mix = new VoiceMixSettings(PlaybackMelodyVolume, PlaybackIsonVolume, MasterGain: 1.0);
        LastPlaybackError = null;

        var result = await _playbackCoordinator.PlayOrResumeAsync(
            snapshot,
            resolvedSectionId,
            PlaybackTempoBpm,
            initialPitch,
            mix,
            selectedScale.ScaleProfile,
            selectedScale.UseMinimalProfile);
        HandlePlaybackStartResult(result);
    }

    [RelayCommand]
    public async Task PlayFromSelectedNeumeAsync()
    {
        if (_playbackCoordinator is null)
        {
            SetInfoFeedback(UiStrings.PlaybackUnavailableMessage);
            return;
        }

        if (ActiveSession is null)
        {
            return;
        }

        var targetCluster = ActiveSession.PlaybackStartCluster;
        if (targetCluster is null)
        {
            SetInfoFeedback(UiStrings.PlaybackNoSelectedNeumeMessage);
            return;
        }

        var snapshot = ActiveSession.CurrentSnapshot;
        var initialPitch = SelectedPlaybackInitialPitch?.Pitch ?? PitchDescriptor.Pa;
        var selectedScale = SelectedPlaybackScale ?? PlaybackScaleChoices[0];
        var mix = new VoiceMixSettings(PlaybackMelodyVolume, PlaybackIsonVolume, MasterGain: 1.0);
        LastPlaybackError = null;

        var result = await _playbackCoordinator.PlayFromAsync(
            snapshot,
            targetCluster.MusicSectionId,
            targetCluster.Id,
            PlaybackTempoBpm,
            initialPitch,
            mix,
            selectedScale.ScaleProfile,
            selectedScale.UseMinimalProfile);
        HandlePlaybackStartResult(result);
    }

    private void HandlePlaybackStartResult(Result<PlaybackStartOutcome, Diagnostic> result)
    {
        if (result.IsFailure)
        {
            LastPlaybackError = result.Error;
            SetFeedback(result.Error);
            return;
        }

        var outcome = result.Value;
        LastPlaybackDiagnostics = outcome.Diagnostics;
        if (outcome.WasEmptyTimeline)
        {
            SetInfoFeedback(UiStrings.PlaybackEmptySectionMessage);
            return;
        }

        if (!outcome.Diagnostics.IsEmpty)
        {
            SetInfoFeedback(UiStrings.PlaybackDiagnosticsFormat
                .Replace("{0}", outcome.Diagnostics.Length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{1}", outcome.Diagnostics[0].Code, StringComparison.Ordinal));
        }
    }

    [RelayCommand]
    public async Task PauseChantAsync()
    {
        if (_playbackCoordinator is null)
        {
            return;
        }

        var result = await _playbackCoordinator.PauseAsync();
        if (result.IsFailure)
        {
            LastPlaybackError = result.Error;
            SetFeedback(result.Error);
        }
    }

    [RelayCommand]
    public async Task StopChantAsync()
    {
        if (_playbackCoordinator is null)
        {
            return;
        }

        var result = await _playbackCoordinator.StopAsync();
        if (result.IsFailure)
        {
            LastPlaybackError = result.Error;
            SetFeedback(result.Error);
        }
    }

    private void OnPlaybackPositionChanged(object? sender, PlaybackPositionSnapshot snapshot)
    {
        if (_disposed)
        {
            return;
        }

        if (snapshot.State != PlaybackState.Stopped)
        {
            if (ActiveSession is null)
            {
                return;
            }

            if (snapshot.Revision is { } rev && rev.Value < ActiveSession.SemanticRevision.Value)
            {
                return;
            }
        }

        ApplyPlaybackPositionSnapshot(snapshot);
    }

    private void OnPlaybackFaulted(object? sender, Diagnostic diagnostic)
    {
        if (_disposed)
        {
            return;
        }

        LastPlaybackError = diagnostic;
        SetFeedback(diagnostic);
        ApplyPlaybackPositionSnapshot(PlaybackPositionSnapshot.Stopped);
    }

    private void ApplyPlaybackPositionSnapshot(PlaybackPositionSnapshot snapshot)
    {
        PlaybackState = snapshot.State;
        IsPlaybackPlaying = snapshot.State == PlaybackState.Playing;
        IsPlaybackPaused = snapshot.State == PlaybackState.Paused;
        PlayButtonLabel = IsPlaybackPaused ? UiStrings.TitleBarResumeLabel : UiStrings.TitleBarPlayLabel;
        PlaybackHighlightNodeId = snapshot.ActiveSourceNodeId;
        PlaybackSamplePosition = snapshot.SamplePosition;
        PlaybackTotalSamples = snapshot.TotalSamples;
        PlaybackElapsedSeconds = snapshot.ElapsedSeconds;
        PlaybackTotalDurationSeconds = snapshot.TotalDurationSeconds;
        PlaybackPositionText = $"{FormatPlaybackTime(snapshot.ElapsedSeconds)} / {FormatPlaybackTime(snapshot.TotalDurationSeconds)}";
        UpdatePlaybackActionFlags();
    }

    private void UpdatePlaybackActionFlags()
    {
        var hasSession = HasOpenDocument && _playbackCoordinator is not null;
        CanPlayOrResumePlayback = hasSession && PlaybackState != PlaybackState.Playing;
        CanPlayFromSelectedNeume = hasSession && ActiveSession?.PlaybackStartCluster is not null;
        CanPausePlayback = hasSession && PlaybackState == PlaybackState.Playing;
        CanStopPlayback = hasSession && PlaybackState != PlaybackState.Stopped;
    }

    private static string FormatPlaybackTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0.0)
        {
            return "00:00";
        }

        var totalSeconds = (int)Math.Floor(seconds);
        var minutes = totalSeconds / 60;
        var secs = totalSeconds % 60;
        return $"{minutes:D2}:{secs:D2}";
    }

    [RelayCommand]
    private void ImportAudioRecording() => SetInfoFeedback(UiStrings.AiTranscribeStageNotice);

    [RelayCommand]
    private async Task ScanManuscriptPdfAsync()
    {
        PdfPreview.IsOpen = true;
        if (!PdfPreview.HasDocument)
        {
            await PdfPreview.OpenPdfAsync().ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task OpenSourceImagePreviewAsync()
    {
        ImagePreview.IsOpen = true;
        if (!ImagePreview.HasImage)
        {
            await ImagePreview.OpenImageAsync().ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task PasteSourceImagePreviewAsync()
    {
        ImagePreview.IsOpen = true;
        await ImagePreview.PasteFromClipboardAsync().ConfigureAwait(true);
    }

    private void OnPdfPreviewPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PdfPreviewViewModel.IsOpen))
        {
            return;
        }

        if (PdfPreview.IsOpen && ImagePreview.IsOpen)
        {
            ImagePreview.IsOpen = false;
        }

        OnPropertyChanged(nameof(IsImportPreviewOpen));
    }

    private void OnImagePreviewPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ImagePreviewViewModel.IsOpen))
        {
            return;
        }

        if (ImagePreview.IsOpen && PdfPreview.IsOpen)
        {
            PdfPreview.IsOpen = false;
        }

        OnPropertyChanged(nameof(IsImportPreviewOpen));
    }

    public Task<Result<TranscriptionRequestSubmission, ImmutableArray<Diagnostic>>> CapturePdfTranscriptionRequestAsync(
        TranscriptionRequestCaptureOptions? options = null,
        CancellationToken cancellationToken = default)
        => PdfPreview.CaptureTranscriptionRequestAsync(options, cancellationToken);

    public Result<TranscriptionRequestSubmission, ImmutableArray<Diagnostic>> CaptureImageTranscriptionRequest(
        TranscriptionRequestCaptureOptions? options = null)
        => ImagePreview.CaptureTranscriptionRequest(options);

    public BookmarkResolutionResult? ResolveCapturedSubmissionBookmark()
        => ActiveSession is not null && LastCapturedTranscriptionSubmission is { } sub
            ? ActiveSession.ResolveInsertionBookmark(sub.InsertionBookmark)
            : null;

    public void ClearCapturedTranscriptionSubmission()
    {
        LastCapturedTranscriptionSubmission = null;
        HasCapturedTranscriptionSubmission = false;
        CapturedTranscriptionSummaryText = string.Empty;
    }

    private void OnTranscriptionSubmissionCaptured(object? sender, TranscriptionRequestSubmission submission)
    {
        LastCapturedTranscriptionSubmission = submission;
        HasCapturedTranscriptionSubmission = true;
        CapturedTranscriptionSummaryText =
            $"{submission.Request.RequestId} · {submission.SourceKind} · {submission.CropPixelWidth}×{submission.CropPixelHeight} px · anchor {submission.InsertionBookmark.BlockId.Value}";
        SetInfoFeedback($"{UiStrings.PreviewCapturedRequestLabel}: {submission.Request.RequestId}");
    }

    private void InitializeMusicFontOptions()
    {
        var options = new List<MusicFontOption>();
        if (_fontResolver is not null)
        {
            foreach (var entry in _fontResolver.GetAvailableMusicFontProfiles())
            {
                options.Add(new MusicFontOption(entry.ProfileId, entry.DisplayName));
            }
        }

        if (options.Count == 0)
        {
            options.Add(new MusicFontOption(FontProfileId.DefaultEzPsaltica, "EZ Psaltica"));
        }

        AvailableMusicFonts = [.. options];

        var textFamilies = _fontResolver?.GetAvailableTextFontFamilies() ?? ImmutableArray<string>.Empty;
        if (!textFamilies.IsDefaultOrEmpty)
        {
            TextFontFamilyChoices = textFamilies;
        }

        _refreshingStyleSelections = true;
        try
        {
            SelectedMusicFontOption = AvailableMusicFonts[0];
            SelectedTextFontFamily = TextFontFamilyChoices[0];
            SelectedReplacementTextFont = TextFontFamilyChoices[0];
            SelectedNeumeTracking = NeumeTrackingChoices[1];
            SelectedPageSizePreset = PageSizePresets[0];
            SelectedMarginPreset = MarginPresets[0];
        }
        finally
        {
            _refreshingStyleSelections = false;
        }
    }

    [ObservableProperty]
    public partial bool CanUndo { get; private set; }

    [ObservableProperty]
    public partial bool CanRedo { get; private set; }

    [ObservableProperty]
    public partial bool HasFeedback { get; private set; }

    [ObservableProperty]
    public partial string FeedbackMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasPendingLegacyMigration { get; private set; }

    [ObservableProperty]
    public partial bool HasPendingRecovery { get; private set; }

    [ObservableProperty]
    public partial string PendingRecoveryMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial RecoverySnapshotCandidate? PendingRecoveryCandidate { get; private set; }

    [ObservableProperty]
    public partial int PendingRecoveryCount { get; private set; }

    [ObservableProperty]
    public partial string AutosaveStatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial DocumentResourceReport? ActiveResourceReport { get; private set; }

    [ObservableProperty]
    public partial bool HasResourceWarnings { get; private set; }

    [ObservableProperty]
    public partial bool HasMissingFonts { get; private set; }

    [ObservableProperty]
    public partial string ResourceWarningSummary { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial int EmbeddedImageCount { get; private set; }

    [ObservableProperty]
    public partial string EmbeddedImagesStatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool ReplaceConflictingComponents { get; set; }

    [ObservableProperty]
    public partial ImmutableArray<NeumePaletteItem> BaseNeumeItems { get; private set; } = ImmutableArray<NeumePaletteItem>.Empty;

    [ObservableProperty]
    public partial ImmutableArray<NeumePaletteItem> CompoundNeumeItems { get; private set; } = ImmutableArray<NeumePaletteItem>.Empty;

    [ObservableProperty]
    public partial ImmutableArray<NeumePaletteItem> ComponentNeumeItems { get; private set; } = ImmutableArray<NeumePaletteItem>.Empty;

    [ObservableProperty]
    public partial ImmutableArray<NeumePaletteItem> FthoraAndMarkItems { get; private set; } = ImmutableArray<NeumePaletteItem>.Empty;

    [ObservableProperty]
    public partial bool HasActiveCluster { get; private set; }

    [ObservableProperty]
    public partial string ActiveClusterLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial ImmutableArray<ActiveClusterComponentItem> ActiveClusterComponents { get; private set; } = ImmutableArray<ActiveClusterComponentItem>.Empty;

    [ObservableProperty]
    public partial bool HasLyricsTarget { get; private set; }

    [ObservableProperty]
    public partial string LyricsDraftText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLyricsEndOfSectionVisible { get; private set; }

    [ObservableProperty]
    public partial string LyricsStatusHint { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool AdvanceAfterIsonChange { get; set; }

    [ObservableProperty]
    public partial ImmutableArray<IsonPaletteItem> IsonPaletteItems { get; private set; } = ImmutableArray<IsonPaletteItem>.Empty;

    [ObservableProperty]
    public partial IsonLocalMarkerState ActiveIsonLocalState { get; private set; }

    [ObservableProperty]
    public partial bool IsLocalIsonNone { get; private set; }

    [ObservableProperty]
    public partial bool IsLocalIsonSet { get; private set; }

    [ObservableProperty]
    public partial bool IsLocalIsonStop { get; private set; }

    [ObservableProperty]
    public partial bool HasLocalIsonMarker { get; private set; }

    [ObservableProperty]
    public partial string ActiveIsonLocalStateLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveIsonEffectiveStateLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsIsonEndOfSectionVisible { get; private set; }

    [ObservableProperty]
    public partial ImmutableArray<FreeTextStylePreset> FreeTextStylePresets { get; private set; } = FreeTextStyleModel.DefaultStylePresets;

    public ImmutableArray<FreeTextColorPreset> FreeTextColorPresets { get; } = FreeTextStyleModel.DefaultColorPresets;

    [ObservableProperty]
    public partial string ActiveTextStyleName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveTextColorHex { get; private set; } = "#1A1A1A";

    [ObservableProperty]
    public partial bool IsActiveTextBold { get; private set; }

    [ObservableProperty]
    public partial bool IsActiveTextItalic { get; private set; }

    [ObservableProperty]
    public partial bool IsActiveTextUnderline { get; private set; }

    [ObservableProperty]
    public partial string ActiveParagraphStatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasSelection { get; private set; }

    [ObservableProperty]
    public partial bool CanCopy { get; private set; }

    [ObservableProperty]
    public partial bool CanCut { get; private set; }

    [ObservableProperty]
    public partial bool CanPaste { get; private set; }

    [ObservableProperty]
    public partial bool CanResetPosition { get; private set; }

    [ObservableProperty]
    public partial bool IsDraggingVisualAdjustment { get; private set; }

    [ObservableProperty]
    public partial string SelectedVisualTargetLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ActiveVisualOffsetSummary { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial ImmutableArray<BookParagraphStyleOption> BookParagraphStyles { get; private set; } = ImmutableArray<BookParagraphStyleOption>.Empty;

    [ObservableProperty]
    public partial ImmutableArray<BookMusicStyleOption> BookMusicStyles { get; private set; } = ImmutableArray<BookMusicStyleOption>.Empty;

    [ObservableProperty]
    public partial StyleId ActiveParagraphStyleId { get; private set; } = DocumentStyles.BuiltinParagraphStyleId;

    [ObservableProperty]
    public partial string ActiveParagraphStyleName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial int? ActiveParagraphHeadingLevel { get; private set; }

    [ObservableProperty]
    public partial ParagraphAlignment ActiveParagraphAlignment { get; private set; }

    [ObservableProperty]
    public partial bool IsAlignLeft { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsAlignCenter { get; private set; }

    [ObservableProperty]
    public partial bool IsAlignRight { get; private set; }

    [ObservableProperty]
    public partial bool IsAlignJustify { get; private set; }

    [ObservableProperty]
    public partial ImmutableArray<BookOutlineEntry> ChapterOutline { get; private set; } = ImmutableArray<BookOutlineEntry>.Empty;

    [ObservableProperty]
    public partial bool HasChapterOutline { get; private set; }

    [ObservableProperty]
    public partial ImmutableArray<ChantSectionSummary> ChantSections { get; private set; } = ImmutableArray<ChantSectionSummary>.Empty;

    [ObservableProperty]
    public partial string ActiveChantName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial int ActiveChantCount { get; private set; }

    [ObservableProperty]
    public partial string NewChapterTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ChapterPagePolicy SelectedChapterPagePolicy { get; set; } = ChapterPagePolicy.NextPage;

    [ObservableProperty]
    public partial string NewChantName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PageHeaderTemplate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PageFooterTemplate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowPageNumbers { get; set; } = true;

    [ObservableProperty]
    public partial bool MirrorMargins { get; set; }

    [ObservableProperty]
    public partial double InnerMarginPt { get; set; } = PageSettings.DefaultA4.InnerMarginPt;

    [ObservableProperty]
    public partial double OuterMarginPt { get; set; } = PageSettings.DefaultA4.OuterMarginPt;

    [ObservableProperty]
    public partial double TopMarginPt { get; set; } = PageSettings.DefaultA4.TopMarginPt;

    [ObservableProperty]
    public partial double BottomMarginPt { get; set; } = PageSettings.DefaultA4.BottomMarginPt;

    [ObservableProperty]
    public partial bool NewProjectIncludeToc { get; set; }

    [ObservableProperty]
    public partial bool IsTocEnabled { get; private set; }

    [ObservableProperty]
    public partial string TocTitle { get; set; } = "Table of Contents";

    [ObservableProperty]
    public partial int TocMaxHeadingLevel { get; set; } = 3;

    [ObservableProperty]
    public partial bool TocIncludePageNumbers { get; set; } = true;

    [ObservableProperty]
    public partial ImmutableArray<TocEntryLayout> TocEntries { get; private set; } = ImmutableArray<TocEntryLayout>.Empty;

    [ObservableProperty]
    public partial bool HasTocEntries { get; private set; }

    [ObservableProperty]
    public partial bool HasTocConvergenceWarning { get; private set; }

    [ObservableProperty]
    public partial string TocWarningMessage { get; private set; } = string.Empty;

    public ImmutableArray<int> TocHeadingLevelChoices { get; } = [1, 2, 3, 4, 5, 6];

    [RelayCommand]
    private void SwitchMode(EditorMode mode)
    {
        _shellController.SwitchMode(mode);
        if (HasOpenDocument)
        {
            FocusEditorRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private void ToggleSidePanel()
    {
        _shellController.ToggleSidePanel();
    }

    [RelayCommand]
    private void NewDocument()
    {
        if (_catalogProvider is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_CATALOG", "Notation catalog provider is not configured."));
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            SetFeedback(catalogResult.Error);
            return;
        }

        FontProfileId? defaultFontProfileId = null;
        if (_fontResolver is not null)
        {
            var ezProfile = _fontResolver.ResolveNotationProfile(FontProfileId.DefaultEzPsaltica);
            if (ezProfile.IsFallback)
            {
                var firstComplete = _fontResolver.GetAvailableMusicFontProfiles()
                    .FirstOrDefault(static p => p.IsComplete);
                if (firstComplete is not null)
                {
                    defaultFontProfileId = firstComplete.ProfileId;
                }
            }
        }

        var workspace = ProjectDocumentWorkspace.CreateNew(
            UiStrings.UntitledDocumentTitle,
            catalogResult.Value,
            includeTableOfContents: NewProjectIncludeToc,
            defaultFontProfileId: defaultFontProfileId);
        AttachWorkspace(workspace);
    }

    [RelayCommand]
    private async Task OpenDocumentAsync()
    {
        if (_catalogProvider is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_CATALOG", "Notation catalog provider is not configured."));
            return;
        }

        if (_projectStore is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_PROJECT_STORE", UiStrings.ProjectStoreUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_FILE_DIALOG", UiStrings.ProjectDialogUnavailableMessage));
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            SetFeedback(catalogResult.Error);
            return;
        }

        var initialDirectory = string.IsNullOrWhiteSpace(CurrentFilePath)
            ? null
            : Path.GetDirectoryName(CurrentFilePath);

        var selectedPath = await _fileDialogService.PickOpenProjectFileAsync(
            new ProjectFileDialogRequest(UiStrings.DialogOpenProjectTitle, InitialDirectory: initialDirectory));

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return;
        }

        var openResult = await ProjectDocumentWorkspace.OpenAsync(
            selectedPath,
            _projectStore,
            catalogResult.Value,
            ProjectLoadOptions.Default);

        if (openResult.IsFailure)
        {
            SetFeedback(openResult.Error);
            if (openResult.Error.Code == DiagnosticCodes.PackageMigrationRequired)
            {
                _pendingLegacyMigrationPath = selectedPath;
                HasPendingLegacyMigration = true;
            }

            return;
        }

        ClearPendingLegacyMigration();
        AttachWorkspace(openResult.Value);
    }

    [RelayCommand]
    private async Task MigratePendingLegacyDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(_pendingLegacyMigrationPath) ||
            _catalogProvider is null ||
            _projectStore is null)
        {
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            SetFeedback(catalogResult.Error);
            return;
        }

        var openResult = await ProjectDocumentWorkspace.OpenAsync(
            _pendingLegacyMigrationPath,
            _projectStore,
            catalogResult.Value,
            ProjectLoadOptions.WithExplicitMigration);

        if (openResult.IsFailure)
        {
            SetFeedback(openResult.Error);
            return;
        }

        var workspace = openResult.Value;
        ClearPendingLegacyMigration();
        AttachWorkspace(workspace);

        if (workspace.MigrationReport is { } report)
        {
            var notice = UiStrings.MigratedLegacyNoticeFormat
                .Replace("{0}", report.SourcePackageSchemaVersion, StringComparison.Ordinal)
                .Replace("{1}", report.TargetPackageSchemaVersion, StringComparison.Ordinal);
            SetInfoFeedback(notice);
        }
    }

    [RelayCommand]
    private async Task SaveDocumentAsync()
    {
        if (_workspace is null)
        {
            return;
        }

        if (_workspace.RequiresSaveAs || string.IsNullOrWhiteSpace(_workspace.CurrentFilePath))
        {
            await SaveDocumentAsAsync();
            return;
        }

        if (_projectStore is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_PROJECT_STORE", UiStrings.ProjectStoreUnavailableMessage));
            return;
        }

        var saveResult = await _workspace.SaveAsync(_projectStore);
        if (saveResult.IsFailure)
        {
            SetFeedback(saveResult.Error);
            return;
        }

        if (ActiveAutosaveCoordinator is not null)
        {
            await ActiveAutosaveCoordinator.WaitForIdleAsync();
        }

        AutosaveStatusText = string.Empty;
        ClearFeedback();
        RefreshDocumentIdentityDisplay();
        RefreshResourceReport();
    }

    [RelayCommand]
    private async Task SaveDocumentAsAsync()
    {
        if (_workspace is null)
        {
            return;
        }

        if (_projectStore is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_PROJECT_STORE", UiStrings.ProjectStoreUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_FILE_DIALOG", UiStrings.ProjectDialogUnavailableMessage));
            return;
        }

        var initialDirectory = !string.IsNullOrWhiteSpace(_workspace.CurrentFilePath)
            ? Path.GetDirectoryName(_workspace.CurrentFilePath)
            : !string.IsNullOrWhiteSpace(_workspace.MigratedFromFilePath)
                ? Path.GetDirectoryName(_workspace.MigratedFromFilePath)
                : null;

        var suggestedName = !string.IsNullOrWhiteSpace(_workspace.CurrentFilePath)
            ? Path.GetFileName(_workspace.CurrentFilePath)
            : !string.IsNullOrWhiteSpace(_workspace.MigratedFromFilePath)
                ? $"{Path.GetFileNameWithoutExtension(_workspace.MigratedFromFilePath)}-v1{ProjectPackagePath.FileExtension}"
                : BuildSuggestedFileName(_workspace.Session.CurrentSnapshot.Document.Metadata.Title);

        var selectedPath = await _fileDialogService.PickSaveProjectFileAsync(
            new ProjectFileDialogRequest(
                UiStrings.DialogSaveProjectAsTitle,
                SuggestedFileName: suggestedName,
                InitialDirectory: initialDirectory));

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return;
        }

        var saveResult = await _workspace.SaveAsAsync(selectedPath, _projectStore);
        if (saveResult.IsFailure)
        {
            SetFeedback(saveResult.Error);
            return;
        }

        if (ActiveAutosaveCoordinator is not null)
        {
            await ActiveAutosaveCoordinator.WaitForIdleAsync();
        }

        AutosaveStatusText = string.Empty;
        ClearFeedback();
        RefreshDocumentIdentityDisplay();
        RefreshResourceReport();
    }

    public async Task CheckForRecoveryAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed || _recoveryStore is null)
        {
            ClearPendingRecovery();
            return;
        }

        var listResult = await _recoveryStore.ListSnapshotsAsync(cancellationToken);
        if (listResult.IsFailure)
        {
            ClearPendingRecovery();
            return;
        }

        var activeRecoveredId = _workspace?.RecoveredFromSnapshot?.RecoveryId;
        var activeSessionId = _workspace?.SessionId.Value;

        var actionable = new List<RecoverySnapshotCandidate>();
        foreach (var candidate in listResult.Value)
        {
            if (candidate.Freshness == RecoveryFreshnessStatus.SupersededByNewerManualSave)
            {
                _ = await _recoveryStore.DeleteSnapshotAsync(candidate.Metadata.RecoveryId, cancellationToken);
                continue;
            }

            if (string.Equals(candidate.Metadata.RecoveryId, activeRecoveredId, StringComparison.Ordinal) ||
                string.Equals(candidate.Metadata.RecoveryId, activeSessionId, StringComparison.Ordinal))
            {
                continue;
            }

            if (candidate.IsActionable)
            {
                actionable.Add(candidate);
            }
        }

        if (actionable.Count == 0)
        {
            ClearPendingRecovery();
            return;
        }

        var primary = actionable[0];
        var displayName = !string.IsNullOrWhiteSpace(primary.Metadata.OriginalFilePath)
            ? Path.GetFileName(primary.Metadata.OriginalFilePath)
            : string.IsNullOrWhiteSpace(primary.Metadata.DocumentTitle)
                ? UiStrings.UntitledDocumentTitle
                : primary.Metadata.DocumentTitle;

        PendingRecoveryCandidate = primary;
        PendingRecoveryCount = actionable.Count;
        PendingRecoveryMessage = UiStrings.RecoveryBannerMessageFormat
            .Replace("{0}", displayName, StringComparison.Ordinal)
            .Replace("{1}", primary.Metadata.DocumentRevision.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{2}", primary.Metadata.AutosavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), StringComparison.Ordinal);
        HasPendingRecovery = true;
    }

    [RelayCommand]
    private async Task RecoverPendingSnapshotAsync()
    {
        var candidate = PendingRecoveryCandidate;
        if (candidate is null || _recoveryStore is null || _catalogProvider is null)
        {
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            SetFeedback(catalogResult.Error);
            return;
        }

        var recoverResult = await ProjectDocumentWorkspace.RecoverAsync(
            candidate.Metadata.RecoveryId,
            _recoveryStore,
            catalogResult.Value);

        if (recoverResult.IsFailure)
        {
            if (recoverResult.Error.Code == DiagnosticCodes.RecoveryStaleSnapshot)
            {
                _ = await _recoveryStore.DeleteSnapshotAsync(candidate.Metadata.RecoveryId);
                await CheckForRecoveryAsync();
            }

            SetFeedback(recoverResult.Error);
            return;
        }

        var workspace = recoverResult.Value;
        AttachWorkspace(workspace);
        var notice = UiStrings.RecoveredDocumentNoticeFormat
            .Replace("{0}", workspace.Session.DocumentRevision.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        SetInfoFeedback(notice);
        await CheckForRecoveryAsync();
    }

    [RelayCommand]
    private async Task DiscardPendingRecoveryAsync()
    {
        var candidate = PendingRecoveryCandidate;
        if (candidate is null || _recoveryStore is null)
        {
            ClearPendingRecovery();
            return;
        }

        _ = await _recoveryStore.DeleteSnapshotAsync(candidate.Metadata.RecoveryId);
        await CheckForRecoveryAsync();
    }

    private void ClearPendingRecovery()
    {
        PendingRecoveryCandidate = null;
        PendingRecoveryCount = 0;
        PendingRecoveryMessage = string.Empty;
        HasPendingRecovery = false;
    }

    private void AttachWorkspace(ProjectDocumentWorkspace workspace)
    {
        DetachActiveSession();

        var session = workspace.Session;
        session.SwitchMode(_shellController.CurrentState.ActiveMode);

        var controller = new EditorInputController(session, clipboard: _clipboard);
        session.StateChanged += OnSessionStateChanged;
        controller.InputDispatched += OnInputDispatched;
        if (_koronaPromptService is not null)
        {
            controller.KoronaPromptRequested += OnKoronaPromptRequested;
        }

        _workspace = workspace;
        ActiveSession = session;
        ActiveInputController = controller;
        PagedSurfacePainter?.SetPackageAssets(workspace.PackageAssets);
        _pagedLayoutCoordinator?.AttachSession(session, scheduleInitialLayout: false);
        _playbackCoordinator?.AttachSession(session);

        if (_recoveryStore is not null)
        {
            var coordinator = new AutosaveCoordinator(workspace, _recoveryStore, _logger, _autosaveOptions);
            coordinator.StateChanged += OnAutosaveStateChanged;
            ActiveAutosaveCoordinator = coordinator;
        }

        PopulatePalette(controller.NeumeKeys);
        IsonPaletteItems = controller.IsonKeys.PaletteItems;

        var initialSection = session.ActiveMusicSection
            ?? (session.CurrentSnapshot.Document.MusicSections.IsEmpty ? null : session.CurrentSnapshot.Document.MusicSections[0]);
        if (initialSection is not null)
        {
            PlaybackTempoBpm = (int)Math.Clamp(Math.Round(initialSection.TempoBpm), 30, 240);
            var matchedPitch = PlaybackInitialPitchChoices.FirstOrDefault(p =>
                string.Equals(p.Pitch.StepName, initialSection.InitialPitch.StepName, StringComparison.OrdinalIgnoreCase));
            SelectedPlaybackInitialPitch = matchedPitch ?? PlaybackInitialPitchChoices[1];
            var matchedScale = PlaybackScaleChoices.FirstOrDefault(s =>
                !s.UseMinimalProfile
                && string.Equals(s.ScaleProfile.ProfileId, initialSection.ScaleProfile.ProfileId, StringComparison.OrdinalIgnoreCase));
            SelectedPlaybackScale = matchedScale ?? PlaybackScaleChoices[0];
        }

        HasOpenDocument = true;
        UpdatePlaybackActionFlags();
        AutosaveStatusText = string.Empty;
        ClearFeedback();
        PagedSurfacePainter?.SetPackageAssets(_workspace.PackageAssets);
        RefreshSessionState();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task InsertImageAsync()
    {
        if (_workspace is null)
        {
            return;
        }

        if (_imageAssetLoader is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_IMAGE_LOADER", UiStrings.ImageLoaderUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_FILE_DIALOG", UiStrings.ProjectDialogUnavailableMessage));
            return;
        }

        var initialDirectory = string.IsNullOrWhiteSpace(CurrentFilePath)
            ? null
            : Path.GetDirectoryName(CurrentFilePath);

        var selectedPath = await _fileDialogService.PickOpenImageFileAsync(
            new ProjectFileDialogRequest(UiStrings.DialogInsertImageTitle, InitialDirectory: initialDirectory));

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return;
        }

        var attachResult = _workspace.ImportImageFromFile(selectedPath, _imageAssetLoader);
        if (attachResult.IsFailure)
        {
            SetFeedback(attachResult.Error);
            return;
        }

        ClearFeedback();
        PagedSurfacePainter?.SetPackageAssets(_workspace.PackageAssets);
        RefreshSessionState();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task InsertDecorationAsync()
    {
        if (_workspace is null)
        {
            return;
        }

        if (_imageAssetLoader is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_IMAGE_LOADER", UiStrings.ImageLoaderUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_FILE_DIALOG", UiStrings.ProjectDialogUnavailableMessage));
            return;
        }

        var initialDirectory = string.IsNullOrWhiteSpace(CurrentFilePath)
            ? null
            : Path.GetDirectoryName(CurrentFilePath);

        var selectedPath = await _fileDialogService.PickOpenImageFileAsync(
            new ProjectFileDialogRequest(UiStrings.DialogInsertImageTitle, InitialDirectory: initialDirectory));

        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return;
        }

        var attachResult = _workspace.ImportImageFromFile(selectedPath, _imageAssetLoader, insertAsDecorationBlock: true);
        if (attachResult.IsFailure)
        {
            SetFeedback(attachResult.Error);
            return;
        }

        ClearFeedback();
        PagedSurfacePainter?.SetPackageAssets(_workspace.PackageAssets);
        RefreshSessionState();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void CancelPdfExport()
    {
        _pdfExportCts?.Cancel();
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        if (_workspace is null || IsPdfExportInProgress)
        {
            return;
        }

        if (_resourcePreflightService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_RESOURCE_PREFLIGHT", UiStrings.ResourcePreflightUnavailableMessage));
            return;
        }

        // Run resource preflight synchronously before any await so missing/fallback/mismatched
        // fonts and assets block immediately without prompting or touching the filesystem.
        RefreshResourceReport();

        var workspace = _workspace;
        var snapshot = workspace.Session.CurrentSnapshot;
        var doc = snapshot.Document;
        var assets = workspace.PackageAssets;
        var manifest = workspace.LastManifest;

        var preflightResult = _resourcePreflightService.ValidateForIdenticalExport(doc, assets, manifest);
        if (preflightResult.IsFailure)
        {
            SetFeedback(preflightResult.Error);
            return;
        }

        if (_pdfExporter is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_PDF_EXPORTER", UiStrings.PdfExporterUnavailableMessage));
            return;
        }

        if (_fileDialogService is null)
        {
            SetFeedback(Diagnostic.Error("APP_NO_FILE_DIALOG", UiStrings.ProjectDialogUnavailableMessage));
            return;
        }

        var initialDirectory = string.IsNullOrWhiteSpace(workspace.CurrentFilePath)
            ? null
            : Path.GetDirectoryName(workspace.CurrentFilePath);
        var baseName = !string.IsNullOrWhiteSpace(workspace.CurrentFilePath)
            ? Path.GetFileNameWithoutExtension(workspace.CurrentFilePath)
            : Path.GetFileNameWithoutExtension(BuildSuggestedFileName(doc.Metadata.Title));
        var suggestedName = $"{(string.IsNullOrWhiteSpace(baseName) ? "document" : baseName)}.pdf";

        var selectedPath = await _fileDialogService.PickExportPdfFileAsync(
            new ProjectFileDialogRequest(
                UiStrings.DialogExportPdfTitle,
                SuggestedFileName: suggestedName,
                InitialDirectory: initialDirectory));

        if (string.IsNullOrWhiteSpace(selectedPath) || _disposed || !ReferenceEquals(_workspace, workspace))
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _pdfExportCts = cts;
        IsPdfExportInProgress = true;

        try
        {
            var canReuseActiveLayout = ActivePagedLayout is { } activeLayout &&
                activeLayout.Revision == snapshot.Revision &&
                !IsPagedLayoutInProgress &&
                ActiveSession?.ActiveVisualDrag is null;

            LayoutSnapshot finalLayout;
            if (canReuseActiveLayout)
            {
                finalLayout = ActivePagedLayout!;
            }
            else if (_pagedLayoutEngine is not null)
            {
                var layoutResult = await _pagedLayoutEngine.LayoutAsync(
                    snapshot,
                    doc.PageSettings,
                    changeSet: null,
                    cts.Token);

                if (layoutResult.IsFailure)
                {
                    SetFeedback(layoutResult.Error);
                    return;
                }

                finalLayout = layoutResult.Value;
            }
            else
            {
                SetFeedback(Diagnostic.Error(
                    DiagnosticCodes.ExportInvalidLayout,
                    "No layout engine is configured to prepare pages for PDF export."));
                return;
            }

            var exportOptions = new PdfExportOptions(
                outputPath: selectedPath,
                embedPermittedFonts: true,
                title: doc.Metadata.Title,
                author: doc.Metadata.Author,
                requireIdenticalFonts: true,
                allowAuthorizedOutlines: true,
                document: doc,
                assets: assets,
                manifest: manifest);

            var exportResult = await _pdfExporter.ExportAsync(finalLayout, exportOptions, cts.Token);
            if (exportResult.IsFailure)
            {
                SetFeedback(exportResult.Error);
                return;
            }

            var successMessage = UiStrings.ExportPdfSuccessFormat
                .Replace("{0}", Path.GetFileName(selectedPath), StringComparison.Ordinal)
                .Replace("{1}", finalLayout.Pages.Length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            SetInfoFeedback(successMessage);
        }
        catch (OperationCanceledException)
        {
            SetFeedback(Diagnostic.Warning(DiagnosticCodes.ExportCanceled, UiStrings.ExportPdfCanceledMessage));
        }
        finally
        {
            if (ReferenceEquals(_pdfExportCts, cts))
            {
                _pdfExportCts = null;
            }

            cts.Dispose();
            IsPdfExportInProgress = false;
        }
    }

    [RelayCommand]
    private void ValidateDocumentResources()
    {
        if (_workspace is null || _catalogProvider is null)
        {
            return;
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            SetFeedback(catalogResult.Error);
            return;
        }

        RefreshResourceReport();

        var docDiagnostics = DocumentValidator.Validate(_workspace.Session.CurrentSnapshot, catalogResult.Value);
        var resourceDiagnostics = ActiveResourceReport?.Diagnostics ?? ImmutableArray<Diagnostic>.Empty;
        var allDiagnostics = docDiagnostics.AddRange(resourceDiagnostics);

        if (allDiagnostics.IsEmpty)
        {
            SetInfoFeedback(UiStrings.ValidateBookPassedNotice);
            return;
        }

        var first = allDiagnostics[0];
        var summary = UiStrings.ValidateBookIssuesFormat
            .Replace("{0}", allDiagnostics.Length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{1}", $"{first.Code}: {first.Message}", StringComparison.Ordinal);
        SetInfoFeedback(summary);
    }

    private void OnAutosaveStateChanged(object? sender, AutosaveState state)
    {
        if (_disposed)
        {
            return;
        }

        if (_uiSyncContext is not null && SynchronizationContext.Current != _uiSyncContext)
        {
            _uiSyncContext.Post(
                static s =>
                {
                    var tuple = ((MainViewModel Vm, AutosaveState State))s!;
                    if (!tuple.Vm._disposed)
                    {
                        tuple.Vm.ApplyAutosaveState(tuple.State);
                    }
                },
                (this, state));
            return;
        }

        ApplyAutosaveState(state);
    }

    private void ApplyAutosaveState(AutosaveState state)
    {
        if (state.LastError is not null)
        {
            AutosaveStatusText = state.LastError.Code;
            return;
        }

        if (state.LastAutosavedRevision is { } rev)
        {
            AutosaveStatusText = $"{UiStrings.StatusAutosaveSavedPrefix} r{rev.Value.ToString(CultureInfo.InvariantCulture)}";
            return;
        }

        AutosaveStatusText = string.Empty;
    }

    private static string BuildSuggestedFileName(string? title)
    {
        var raw = string.IsNullOrWhiteSpace(title) ? "Untitled" : title.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            raw = raw.Replace(invalid, '_');
        }

        return raw.EndsWith(ProjectPackagePath.FileExtension, StringComparison.OrdinalIgnoreCase)
            ? raw
            : $"{raw}{ProjectPackagePath.FileExtension}";
    }

    [RelayCommand]
    private void ApplyNeumeSign(SignId signId)
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.ApplyNeumeSign(signId, ReplaceConflictingComponents);
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ApplyIsonSign(SignId signId)
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.ApplyIsonSign(signId, AdvanceAfterIsonChange);
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ClearActiveIson()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.ClearActiveIson();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void MoveToNextIsonCluster()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.MoveToNextIsonCluster();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void MoveToPreviousIsonCluster()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.MoveToPreviousIsonCluster();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void RemoveComponent(ComponentId componentId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.RemoveComponentFromActiveCluster(componentId);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void DeleteActiveCluster()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.DeleteBackward();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Undo()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.Undo();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Redo()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.Redo();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void CommitLyrics()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.CommitLyrics();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void AdvanceLyrics()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.CommitAndAdvanceLyrics();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ClearLyrics()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ClearActiveClusterLyrics();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ApplyFreeTextStyle(StyleId styleId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ApplyTextStylePreset(styleId);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ToggleBold()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ToggleBold();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ToggleItalic()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ToggleItalic();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ToggleUnderline()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ToggleUnderline();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SetTextColor(string colorHex)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.SetTextColor(colorHex);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void InsertParagraphBreak()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.InsertParagraphBreak();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void InsertSoftLineBreak()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.InsertSoftLineBreak();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cut()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.Cut();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Copy()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.Copy();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Paste()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.Paste();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SelectAll()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.SelectAll();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ResetPosition()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.ResetPosition();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ResetAllClusterPositions()
    {
        if (ActiveInputController is null)
        {
            return;
        }

        _ = ActiveInputController.ResetAllClusterPositions();
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SelectComponent(ComponentId componentId)
    {
        if (ActiveSession is null || ActiveSession.ActiveCluster is not { } cluster)
        {
            return;
        }

        var blockId = ActiveSession.Caret.BlockId;
        ActiveSession.SelectVisualTarget(
            new VisualAdjustmentTarget(blockId, cluster.Id, VisualAdjustmentTargetKind.Component, componentId));
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ApplyParagraphStyle(StyleId styleId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ApplyParagraphStyle(styleId);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SetParagraphAlignment(ParagraphAlignment alignment)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.SetParagraphAlignment(alignment);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ApplyMusicStyle(StyleId musicStyleId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.ApplyMusicStyleToActiveCluster(musicStyleId);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    public Result<DocumentEditResult, Diagnostic> UpdateParagraphStyleDefinition(
        StyleId styleId,
        ParagraphAlignment? alignment = null,
        double? lineHeightMultiplier = null,
        double? spaceBeforePt = null,
        double? spaceAfterPt = null,
        double? firstLineIndentPt = null,
        StyleId? defaultTextStyleId = null,
        StyleId? defaultMusicStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        if (ActiveSession is null)
        {
            return Result.Fail<DocumentEditResult>(DiagnosticCodes.EditTargetNotFound, "No document is open.");
        }

        var result = ActiveSession.UpdateParagraphStyleDefinition(
            styleId,
            alignment,
            lineHeightMultiplier,
            spaceBeforePt,
            spaceAfterPt,
            firstLineIndentPt,
            defaultTextStyleId,
            defaultMusicStyleId,
            basedOnStyleId,
            updateBasedOn);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        return result;
    }

    public Result<DocumentEditResult, Diagnostic> UpdateTextStyleDefinition(
        StyleId styleId,
        string? fontFamily = null,
        double? fontSizePt = null,
        string? colorHex = null,
        bool? isBold = null,
        bool? isItalic = null,
        bool? isUnderline = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        if (ActiveSession is null)
        {
            return Result.Fail<DocumentEditResult>(DiagnosticCodes.EditTargetNotFound, "No document is open.");
        }

        var result = ActiveSession.UpdateTextStyleDefinition(
            styleId,
            fontFamily,
            fontSizePt,
            colorHex,
            isBold,
            isItalic,
            isUnderline,
            basedOnStyleId,
            updateBasedOn);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        return result;
    }

    public Result<DocumentEditResult, Diagnostic> UpdateMusicStyleDefinition(
        StyleId styleId,
        FontProfileId? fontProfileId = null,
        double? fontSizePt = null,
        string? primaryColorHex = null,
        string? rubricColorHex = null,
        double? clusterGapEm = null,
        StyleId? lyricsTextStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        if (ActiveSession is null)
        {
            return Result.Fail<DocumentEditResult>(DiagnosticCodes.EditTargetNotFound, "No document is open.");
        }

        var result = ActiveSession.UpdateMusicStyleDefinition(
            styleId,
            fontProfileId,
            fontSizePt,
            primaryColorHex,
            rubricColorHex,
            clusterGapEm,
            lyricsTextStyleId,
            basedOnStyleId,
            updateBasedOn);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        return result;
    }

    [RelayCommand]
    private void InsertPageBreak()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var result = ActiveSession.InsertPageBreak();
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void InsertChapterBreak()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var title = string.IsNullOrWhiteSpace(NewChapterTitle) ? null : NewChapterTitle.Trim();
        var result = ActiveSession.InsertChapterBreak(title, SelectedChapterPagePolicy);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            NewChapterTitle = string.Empty;
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void StartNewChant()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(NewChantName) ? null : NewChantName.Trim();
        var result = ActiveSession.StartNewChant(name);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            NewChantName = string.Empty;
            ClearFeedback();
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void NavigateToOutlineEntry(BlockId blockId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        _ = ActiveSession.NavigateToBlock(blockId);
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ToggleNewProjectIncludeToc()
    {
        NewProjectIncludeToc = !NewProjectIncludeToc;
    }

    [RelayCommand]
    private void ToggleToc()
    {
        if (ActiveSession is null)
        {
            return;
        }

        _ = SetTableOfContentsEnabled(!IsTocEnabled);
    }

    [RelayCommand]
    private void ApplyTocSettings()
    {
        if (ActiveSession is null)
        {
            return;
        }

        _ = SetTableOfContentsEnabled(true, TocTitle, TocMaxHeadingLevel, TocIncludePageNumbers);
    }

    public Result<DocumentEditResult?, Diagnostic> SetTableOfContentsEnabled(
        bool enabled,
        string? title = null,
        int? maxHeadingLevel = null,
        bool? includePageNumbers = null)
    {
        if (ActiveSession is null)
        {
            return Result.Fail<DocumentEditResult?>(DiagnosticCodes.EditTargetNotFound, "No document is open.");
        }

        var result = ActiveSession.SetTableOfContentsEnabled(
            enabled,
            title ?? TocTitle,
            maxHeadingLevel ?? TocMaxHeadingLevel,
            includePageNumbers ?? TocIncludePageNumbers);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
            FocusEditorRequested?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    [RelayCommand]
    private void NavigateToTocEntry(BlockId targetBlockId)
    {
        if (ActiveSession is null)
        {
            return;
        }

        _ = ActiveSession.NavigateToBlock(targetBlockId);
        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ApplyPageSettings()
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = ActiveSession.CurrentSnapshot.Document.PageSettings;
        var next = current with
        {
            TopMarginPt = TopMarginPt,
            BottomMarginPt = BottomMarginPt,
            InnerMarginPt = InnerMarginPt,
            OuterMarginPt = OuterMarginPt,
            MirrorMargins = MirrorMargins,
            HeaderTemplate = string.IsNullOrWhiteSpace(PageHeaderTemplate) ? null : PageHeaderTemplate.Trim(),
            FooterTemplate = string.IsNullOrWhiteSpace(PageFooterTemplate) ? null : PageFooterTemplate.Trim(),
            ShowPageNumbers = ShowPageNumbers,
        };

        _ = UpdatePageSettings(next);
    }

    public Result<DocumentEditResult, Diagnostic> UpdatePageSettings(PageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (ActiveSession is null)
        {
            return Result.Fail<DocumentEditResult>(DiagnosticCodes.EditTargetNotFound, "No document is open.");
        }

        var result = ActiveSession.UpdatePageSettings(settings);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
        }
        else
        {
            ClearFeedback();
        }

        return result;
    }

    private void OnShellStateChanged(object? sender, EditorShellState state)
    {
        ApplyShellState(state);

        if (_syncingMode || ActiveSession is null)
        {
            return;
        }

        if (ActiveSession.Mode != state.ActiveMode)
        {
            _syncingMode = true;
            try
            {
                ActiveSession.SwitchMode(state.ActiveMode);
            }
            finally
            {
                _syncingMode = false;
            }
        }
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        if (ActiveSession is null)
        {
            return;
        }

        if (!_syncingMode && _shellController.CurrentState.ActiveMode != ActiveSession.Mode)
        {
            _syncingMode = true;
            try
            {
                _shellController.SwitchMode(ActiveSession.Mode);
            }
            finally
            {
                _syncingMode = false;
            }
        }

        RefreshSessionState();
    }

    [RelayCommand]
    private async Task EditKoronaDurationAsync(ComponentId componentId)
    {
        if (ActiveSession?.ActiveCluster is not { } cluster || _koronaPromptService is null)
        {
            return;
        }

        SignComponent? existing = null;
        foreach (var comp in cluster.Components)
        {
            if (comp.Id == componentId && comp.SignId == new SignId("time.korona"))
            {
                existing = comp;
                break;
            }
        }

        if (existing is null)
        {
            return;
        }

        var selectedBeats = await _koronaPromptService.PromptAddedBeatsAsync(
            new KoronaDurationPromptRequest(existing.AddedBeats ?? 1, MinimumAddedBeats: 1, IsEditingExisting: true));
        if (selectedBeats is { } beats && ActiveSession is not null)
        {
            var result = ActiveSession.UpdateComponentAddedBeatsOnActiveCluster(componentId, beats);
            if (result.IsFailure)
            {
                SetFeedback(result.Error);
            }
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    private async void OnKoronaPromptRequested(object? sender, KoronaPromptRequestEventArgs e)
    {
        if (_koronaPromptService is null || ActiveSession is null)
        {
            return;
        }

        try
        {
            var selectedBeats = await _koronaPromptService.PromptAddedBeatsAsync(
                new KoronaDurationPromptRequest(
                    e.InitialAddedBeats,
                    MinimumAddedBeats: 1,
                    IsEditingExisting: e.ExistingComponentId.HasValue));

            if (selectedBeats is { } beats && ActiveSession is not null)
            {
                var result = e.ExistingComponentId is { } existingId
                    ? ActiveSession.UpdateComponentAddedBeatsOnActiveCluster(existingId, beats)
                    : ActiveSession.ApplyComponentToActiveCluster(e.SignId, e.AnchorRole, replaceConflicting: true, addedBeats: beats);

                if (result.IsFailure)
                {
                    SetFeedback(result.Error);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        FocusEditorRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnInputDispatched(object? sender, EditorInputDispatchResult result)
    {
        if (result.Outcome == EditorInputDispatchOutcome.RejectedWithDiagnostic && result.Diagnostic is not null)
        {
            SetFeedback(result.Diagnostic);
        }
        else if (result.Outcome == EditorInputDispatchOutcome.Handled)
        {
            ClearFeedback();
        }
    }

    private void ApplyShellState(EditorShellState state)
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
        UpdateChromeVisibility();

        if (ActiveSession is null)
        {
            HasOpenDocument = state.HasOpenDocument;
            DocumentRevision = state.DocumentRevision;
            DocumentStatusText = state.HasOpenDocument && !string.IsNullOrWhiteSpace(state.DocumentTitle)
                ? state.DocumentTitle
                : UiStrings.DocumentStatusNone;
            RevisionStatusText = $"{UiStrings.StatusRevisionPrefix} {state.DocumentRevision.ToString(CultureInfo.InvariantCulture)}";
        }
    }

    private void RefreshSessionState()
    {
        if (ActiveSession is null)
        {
            return;
        }

        DocumentRevision = ActiveSession.DocumentRevision.Value;
        RevisionStatusText = $"{UiStrings.StatusRevisionPrefix} {DocumentRevision.ToString(CultureInfo.InvariantCulture)}";
        RefreshDocumentIdentityDisplay();
        CanUndo = ActiveSession.CanUndo;
        CanRedo = ActiveSession.CanRedo;
        HasSelection = !ActiveSession.Selection.IsCollapsed;
        CanCopy = HasOpenDocument && HasSelection;
        CanCut = HasOpenDocument && HasSelection;
        CanPaste = HasOpenDocument && _clipboard.CurrentPayload is { IsEmpty: false };
        IsDraggingVisualAdjustment = ActiveSession.IsDraggingVisualAdjustment;

        RefreshActiveCluster();
        UpdatePlaybackActionFlags();
        RefreshLyricsState();
        RefreshFreeTextState();
        RefreshBookStylesAndOutline();
        RefreshRibbonSelections();
        RefreshPageAndSectionStatus();
        RefreshLineLayout();
        RefreshResourceReport();
    }

    [RelayCommand]
    public void ReplaceMissingTextFonts()
    {
        if (ActiveSession is null || MissingTextFontFamilies.IsEmpty)
        {
            return;
        }

        var replacement = SelectedReplacementTextFont ?? TextFontFamilyChoices.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(replacement))
        {
            return;
        }

        var missingSet = new HashSet<string>(MissingTextFontFamilies, StringComparer.OrdinalIgnoreCase);
        var result = ActiveSession.ReplaceTextFontFamilies(missingSet, replacement);
        if (result.IsFailure)
        {
            SetFeedback(result.Error);
            return;
        }

        RefreshResourceReport();
        SetInfoFeedback(UiStrings.ReplaceMissingFontsAppliedFormat.Replace("{0}", replacement, StringComparison.Ordinal));
    }

    private void RefreshResourceReport()
    {
        if (_workspace is null)
        {
            ActiveResourceReport = null;
            HasResourceWarnings = false;
            HasMissingFonts = false;
        HasMissingTextFonts = false;
        MissingTextFontFamilies = ImmutableArray<string>.Empty;
            HasMissingTextFonts = false;
            MissingTextFontFamilies = ImmutableArray<string>.Empty;
            ResourceWarningSummary = string.Empty;
            EmbeddedImageCount = 0;
            EmbeddedImagesStatusText = string.Empty;
            return;
        }

        var doc = _workspace.Session.CurrentSnapshot.Document;
        var payloads = _workspace.PackageAssets;
        PagedSurfacePainter?.SetPackageAssets(payloads);
        var payloadIds = new HashSet<AssetId>(payloads.Select(static p => p.AssetId));
        var embeddedCount = doc.Assets.Count(a => a.Kind == AssetKind.Image && payloadIds.Contains(a.Id));
        EmbeddedImageCount = embeddedCount;
        EmbeddedImagesStatusText = UiStrings.SidePanelEmbeddedImagesFormat
            .Replace("{0}", embeddedCount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        if (_resourcePreflightService is null)
        {
            ActiveResourceReport = null;
            HasResourceWarnings = false;
            HasMissingFonts = false;
        HasMissingTextFonts = false;
        MissingTextFontFamilies = ImmutableArray<string>.Empty;
            HasMissingTextFonts = false;
            MissingTextFontFamilies = ImmutableArray<string>.Empty;
            ResourceWarningSummary = string.Empty;
            return;
        }

        var report = _resourcePreflightService.Inspect(doc, payloads, _workspace.LastManifest);
        ActiveResourceReport = report;
        HasMissingFonts = report.HasMissingFonts || report.HasFontHashOrVersionMismatch;
        MissingTextFontFamilies =
        [
            .. report.Fonts
                .Where(static f => !f.IsMusicFont && f.Status != ResourceAvailabilityStatus.Available)
                .Select(static f => f.Identifier)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
        HasMissingTextFonts = !MissingTextFontFamilies.IsEmpty;
        HasResourceWarnings = report.HasWarnings;

        if (!report.HasWarnings)
        {
            ResourceWarningSummary = string.Empty;
            return;
        }

        var parts = new List<string>(2);
        var badFonts = report.Fonts
            .Where(static f => f.Status != ResourceAvailabilityStatus.Available)
            .Select(static f => f.Identifier)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (badFonts.Length > 0)
        {
            parts.Add(UiStrings.ResourceWarningMissingFontsFormat
                .Replace("{0}", string.Join(", ", badFonts), StringComparison.Ordinal));
        }

        var badAssets = report.Assets
            .Where(static a => a.Status != ResourceAvailabilityStatus.Available)
            .Select(static a => a.AssetId.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (badAssets.Length > 0)
        {
            parts.Add(UiStrings.ResourceWarningMissingAssetsFormat
                .Replace("{0}", string.Join(", ", badAssets), StringComparison.Ordinal));
        }

        ResourceWarningSummary = string.Join(" | ", parts);
    }

    private void RefreshDocumentIdentityDisplay()
    {
        if (_workspace is null)
        {
            CurrentFilePath = null;
            IsDirty = false;
            DocumentStatusText = UiStrings.DocumentStatusNone;
            WindowTitle = UiStrings.AppTitle;
            return;
        }

        CurrentFilePath = _workspace.CurrentFilePath;
        IsDirty = _workspace.IsDirty;

        var docTitle = _workspace.Session.CurrentSnapshot.Document.Metadata.Title;
        var displayName = !string.IsNullOrWhiteSpace(CurrentFilePath)
            ? Path.GetFileName(CurrentFilePath)
            : string.IsNullOrWhiteSpace(docTitle)
                ? UiStrings.UntitledDocumentTitle
                : docTitle;

        DocumentStatusText = IsDirty ? $"{displayName}*" : displayName;
        WindowTitle = $"{DocumentStatusText} — {UiStrings.AppTitle}";
    }

    private void RefreshLyricsState()
    {
        if (ActiveSession is null)
        {
            HasLyricsTarget = false;
            LyricsDraftText = string.Empty;
            IsLyricsEndOfSectionVisible = false;
            LyricsStatusHint = string.Empty;
            return;
        }

        var state = ActiveSession.LyricsState;
        HasLyricsTarget = state.HasTargetCluster;
        LyricsDraftText = state.DraftText;
        IsLyricsEndOfSectionVisible = state.IsEndOfSectionIndicatorVisible;
        LyricsStatusHint = state.NeedsClusterSelection
            ? UiStrings.LyricsSelectNeumeHint
            : state.IsEndOfSectionIndicatorVisible
                ? UiStrings.LyricsEndOfSectionLabel
                : UiStrings.LyricsSpaceHint;
    }

    private void RefreshFreeTextState()
    {
        if (ActiveSession is null)
        {
            FreeTextStylePresets = FreeTextStyleModel.DefaultStylePresets;
            ActiveTextStyleName = string.Empty;
            ActiveTextColorHex = "#1A1A1A";
            IsActiveTextBold = false;
            IsActiveTextItalic = false;
            IsActiveTextUnderline = false;
            ActiveParagraphStatusText = string.Empty;
            return;
        }

        var doc = ActiveSession.CurrentSnapshot.Document;
        FreeTextStylePresets = FreeTextStyleModel.GetStylePresets(doc.Styles);

        var activeStyle = ActiveSession.ActiveTextStyle;
        ActiveTextStyleName = activeStyle.Name;
        ActiveTextColorHex = FreeTextStyleModel.NormalizeColorHex(activeStyle.ColorHex);
        IsActiveTextBold = activeStyle.IsBold;
        IsActiveTextItalic = activeStyle.IsItalic;
        IsActiveTextUnderline = activeStyle.IsUnderline;

        var (paraIndex, paraCount) = FreeTextEditPlanner.GetParagraphPosition(doc, ActiveSession.Caret.BlockId);
        ActiveParagraphStatusText = $"{UiStrings.FreeTextParagraphPrefix} {paraIndex.ToString(CultureInfo.InvariantCulture)} / {paraCount.ToString(CultureInfo.InvariantCulture)}";
    }

    private void RefreshBookStylesAndOutline()
    {
        if (ActiveSession is null)
        {
            BookParagraphStyles = ImmutableArray<BookParagraphStyleOption>.Empty;
            BookMusicStyles = ImmutableArray<BookMusicStyleOption>.Empty;
            ActiveParagraphStyleId = DocumentStyles.BuiltinParagraphStyleId;
            ActiveParagraphStyleName = string.Empty;
            ActiveParagraphHeadingLevel = null;
            ActiveParagraphAlignment = ParagraphAlignment.Left;
            IsAlignLeft = true;
            IsAlignCenter = false;
            IsAlignRight = false;
            IsAlignJustify = false;
            ChapterOutline = ImmutableArray<BookOutlineEntry>.Empty;
            HasChapterOutline = false;
            ChantSections = ImmutableArray<ChantSectionSummary>.Empty;
            ActiveChantName = string.Empty;
            ActiveChantCount = 0;
            return;
        }

        var doc = ActiveSession.CurrentSnapshot.Document;
        BookParagraphStyles = BookStyleModel.GetParagraphStyleOptions(doc.Styles);
        BookMusicStyles = BookStyleModel.GetMusicStyleOptions(doc.Styles);

        var activePara = ActiveSession.ActiveParagraph;
        var activeParaStyle = ActiveSession.ActiveParagraphStyle;
        ActiveParagraphStyleId = activePara?.ParagraphStyleId ?? doc.Styles.DefaultParagraphStyleId;
        ActiveParagraphStyleName = activeParaStyle?.Name ?? ActiveParagraphStyleId.Value;
        ActiveParagraphHeadingLevel = activePara?.HeadingLevel;

        var alignment = ActiveSession.ActiveParagraphAlignment;
        ActiveParagraphAlignment = alignment;
        IsAlignLeft = alignment == ParagraphAlignment.Left;
        IsAlignCenter = alignment == ParagraphAlignment.Center;
        IsAlignRight = alignment == ParagraphAlignment.Right;
        IsAlignJustify = alignment == ParagraphAlignment.Justify;

        var outline = ActiveSession.ChapterOutline;
        ChapterOutline = outline;
        HasChapterOutline = !outline.IsEmpty;

        var chants = ActiveSession.ChantSections;
        ChantSections = chants;
        ActiveChantCount = chants.Length;
        ActiveChantName = ActiveSession.ActiveMusicSection?.Name ?? string.Empty;

        var ps = doc.PageSettings;
        PageHeaderTemplate = ps.HeaderTemplate ?? string.Empty;
        PageFooterTemplate = ps.FooterTemplate ?? string.Empty;
        ShowPageNumbers = ps.ShowPageNumbers;
        MirrorMargins = ps.MirrorMargins;
        InnerMarginPt = ps.InnerMarginPt;
        OuterMarginPt = ps.OuterMarginPt;
        TopMarginPt = ps.TopMarginPt;
        BottomMarginPt = ps.BottomMarginPt;

        IsTocEnabled = ActiveSession.HasTableOfContents;
        if (ActiveSession.ActiveTocBlock is { } toc)
        {
            TocTitle = toc.Title;
            TocMaxHeadingLevel = toc.MaxHeadingLevel;
            TocIncludePageNumbers = toc.IncludePageNumbers;
        }
    }

    private void RefreshActiveCluster()
    {
        if (ActiveSession?.ActiveCluster is not { } cluster)
        {
            HasActiveCluster = false;
            ActiveClusterLabel = UiStrings.ActiveClusterNone;
            ActiveClusterComponents = ImmutableArray<ActiveClusterComponentItem>.Empty;
            ActiveIsonLocalState = IsonLocalMarkerState.None;
            IsLocalIsonNone = false;
            IsLocalIsonSet = false;
            IsLocalIsonStop = false;
            HasLocalIsonMarker = false;
            ActiveIsonLocalStateLabel = UiStrings.ActiveClusterNone;
            ActiveIsonEffectiveStateLabel = string.Empty;
            IsIsonEndOfSectionVisible = false;
            CanResetPosition = false;
            SelectedVisualTargetLabel = UiStrings.VisualTargetNone;
            ActiveVisualOffsetSummary = UiStrings.VisualOffsetDefault;
            return;
        }

        HasActiveCluster = true;
        var baseName = ActiveSession.Catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) && baseEntry is not null
            ? baseEntry.NameEn
            : cluster.BaseSignId.Value;
        ActiveClusterLabel = baseName;

        var items = ImmutableArray.CreateBuilder<ActiveClusterComponentItem>(cluster.Components.Length);
        foreach (var comp in cluster.Components)
        {
            var compName = ActiveSession.Catalog.TryGetSign(comp.SignId, out var compEntry) && compEntry is not null
                ? compEntry.NameEn
                : comp.SignId.Value;
            var displayName = comp.SignId == new SignId("time.korona")
                ? $"{compName} (+{comp.AddedBeats ?? 1})"
                : compName;
            items.Add(new ActiveClusterComponentItem(comp.Id, comp.SignId, displayName, comp.AnchorRole, comp.AddedBeats));
        }

        ActiveClusterComponents = items.ToImmutable();

        var isonStatus = ActiveSession.ActiveIsonStatus;
        ActiveIsonLocalState = isonStatus.LocalState;
        IsLocalIsonNone = isonStatus.LocalState == IsonLocalMarkerState.None;
        IsLocalIsonSet = isonStatus.LocalState == IsonLocalMarkerState.Set;
        IsLocalIsonStop = isonStatus.LocalState == IsonLocalMarkerState.Stop;
        HasLocalIsonMarker = isonStatus.LocalState != IsonLocalMarkerState.None;
        ActiveIsonLocalStateLabel = isonStatus.LocalState switch
        {
            IsonLocalMarkerState.Set => $"{UiStrings.IsonStateSetPrefix} {isonStatus.LocalPitch?.StepName ?? string.Empty}",
            IsonLocalMarkerState.Stop => UiStrings.IsonStateStop,
            _ => UiStrings.IsonStateNone,
        };
        ActiveIsonEffectiveStateLabel = isonStatus.IsEffectiveStopped
            ? UiStrings.IsonEffectiveStopped
            : isonStatus.EffectivePitch is { } effPitch
                ? $"{UiStrings.IsonEffectiveContinuesPrefix} {effPitch.StepName}"
                : UiStrings.IsonEffectiveNone;
        IsIsonEndOfSectionVisible = ActiveSession.Mode == EditorMode.Ison && ActiveSession.IsEndOfSectionIndicatorVisible;

        var activeOverrides = ActiveSession.ActiveVisualDrag is { } drag && drag.Target.ClusterId == cluster.Id
            ? drag.PreviewOverrides
            : cluster.VisualOverrides;
        var selectedTarget = ActiveSession.SelectedVisualTarget is { } vt && vt.ClusterId == cluster.Id
            ? vt
            : null;

        SelectedVisualTargetLabel = selectedTarget?.Kind switch
        {
            VisualAdjustmentTargetKind.ClusterBase => UiStrings.VisualTargetBase,
            VisualAdjustmentTargetKind.Component => UiStrings.VisualTargetComponent,
            VisualAdjustmentTargetKind.Ison => UiStrings.VisualTargetIson,
            VisualAdjustmentTargetKind.Lyrics => UiStrings.VisualTargetLyrics,
            _ => UiStrings.VisualTargetNone,
        };

        var activeOffset = selectedTarget is not null
            ? VisualAdjustmentHelper.GetTargetOffsetEm(activeOverrides, selectedTarget)
            : activeOverrides.BaseOffsetEm;

        CanResetPosition = selectedTarget is not null
            ? VisualAdjustmentHelper.HasTargetPositionOverride(cluster.VisualOverrides, selectedTarget)
            : VisualAdjustmentHelper.HasAnyPositionOverride(cluster.VisualOverrides);

        ActiveVisualOffsetSummary = VisualAdjustmentHelper.HasAnyPositionOverride(activeOverrides)
            ? string.Format(
                CultureInfo.InvariantCulture,
                "{0:+0.###;-0.###;0} em, {1:+0.###;-0.###;0} em",
                activeOffset.X,
                activeOffset.Y)
            : UiStrings.VisualOffsetDefault;

        VisualOffsetXLabel = activeOffset.X.ToString("0.##", CultureInfo.InvariantCulture);
        VisualOffsetYLabel = activeOffset.Y.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private void RefreshRibbonSelections()
    {
        if (ActiveSession is null)
        {
            VisualOffsetXLabel = "0";
            VisualOffsetYLabel = "0";
            return;
        }

        var doc = ActiveSession.CurrentSnapshot.Document;
        var activeCluster = ActiveSession.ActiveCluster;
        var activeMusicStyleId = activeCluster?.MusicStyleId ?? doc.Styles.DefaultMusicStyleId;
        var musicStyle = doc.Styles.ResolveMusicStyle(activeMusicStyleId) ?? doc.Styles.MusicStyles.FirstOrDefault();
        var paraStyle = ActiveSession.ActiveParagraphStyle;
        var textStyle = ActiveSession.ActiveTextStyle;
        var ps = doc.PageSettings;

        _refreshingStyleSelections = true;
        try
        {
            if (musicStyle is not null)
            {
                var matchingFont = AvailableMusicFonts.FirstOrDefault(f => f.ProfileId == musicStyle.FontProfileId);
                SelectedMusicFontOption = matchingFont ?? AvailableMusicFonts.FirstOrDefault();
                SelectedMusicFontSizePt = MusicFontSizeChoices.OrderBy(s => Math.Abs(s - musicStyle.FontSizePt)).First();

                var normalizedInk = musicStyle.PrimaryColorHex.Trim();
                var isRed = normalizedInk.Equals("#A62626", StringComparison.OrdinalIgnoreCase)
                    || normalizedInk.Equals("#B3261E", StringComparison.OrdinalIgnoreCase);
                IsNeumeInkRed = isRed;
                IsNeumeInkBlack = !isRed;
                IsRubricMusicStyleActive = activeMusicStyleId == DocumentStyles.BuiltinRubricMusicStyleId || isRed;

                SelectedNeumeTracking = NeumeTrackingChoices
                    .OrderBy(t => Math.Abs(t.ClusterGapEm - musicStyle.ClusterGapEm))
                    .First();
            }

            if (paraStyle is not null)
            {
                RowSpacingLabel = $"{paraStyle.LineHeightMultiplier.ToString("0.00", CultureInfo.InvariantCulture)}×";
                ParagraphGapLabel = $"{paraStyle.SpaceAfterPt.ToString("0", CultureInfo.InvariantCulture)} pt";
                SelectedLineHeightMultiplier = LineHeightChoices
                    .OrderBy(h => Math.Abs(h - paraStyle.LineHeightMultiplier))
                    .First();
            }

            var matchingTextFamily = TextFontFamilyChoices.FirstOrDefault(
                f => f.Equals(textStyle.FontFamily, StringComparison.OrdinalIgnoreCase));
            SelectedTextFontFamily = matchingTextFamily ?? TextFontFamilyChoices[0];
            SelectedTextFontSizePt = TextFontSizeChoices
                .OrderBy(s => Math.Abs(s - textStyle.FontSizePt))
                .First();

            var textColorNorm = FreeTextStyleModel.NormalizeColorHex(textStyle.ColorHex);
            var isTextRed = textColorNorm.Equals("#A62626", StringComparison.OrdinalIgnoreCase)
                || textColorNorm.Equals("#B3261E", StringComparison.OrdinalIgnoreCase);
            IsTextInkRed = isTextRed;
            IsTextInkBlack = !isTextRed;

            SelectedPageSizePreset = PageSizePresets
                .OrderBy(p => Math.Abs(p.WidthPt - ps.WidthPt) + Math.Abs(p.HeightPt - ps.HeightPt))
                .First();
            SelectedMarginPreset = MarginPresets
                .OrderBy(m => Math.Abs(m.MarginPt - ps.TopMarginPt))
                .First();
        }
        finally
        {
            _refreshingStyleSelections = false;
        }
    }

    private void RefreshPageAndSectionStatus()
    {
        var totalPages = Math.Max(1, ActivePagedLayout?.Pages.Length ?? 1);
        var currentPage = 1;
        if (ActivePagedLayout is { Pages.IsEmpty: false } layout &&
            ActiveSession is not null &&
            PagedCaretNavigator.ResolveCaretLocation(layout, ActiveSession.Caret) is { } loc)
        {
            currentPage = Math.Clamp(loc.PageIndex + 1, 1, totalPages);
        }

        PageStatusText = UiStrings.StatusPageFormat
            .Replace("{0}", currentPage.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{1}", totalPages.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        SectionStatusText = !string.IsNullOrWhiteSpace(ActiveChantName)
            ? ActiveChantName
            : UiStrings.StatusDefaultSection;
    }

    public void RequestPagedLayout(PageSettings? pageSettingsOverride = null)
    {
        if (ActiveSession is null || _pagedLayoutCoordinator is null)
        {
            return;
        }

        _ = _pagedLayoutCoordinator.ScheduleIfNeeded(ActiveSession, pageSettingsOverride, force: true);
    }

    [RelayCommand]
    private void CloseDocument()
    {
        DetachActiveSession();
        HasOpenDocument = false;
        DocumentRevision = 0;
        ActiveLineLayout = null;
        ApplyShellState(_shellController.CurrentState);
    }

    private void OnPagedLayoutPublished(object? sender, PagedLayoutPublication publication)
    {
        if (_disposed)
        {
            return;
        }

        ActivePagedLayout = publication.Layout;
        ActivePagedLayoutIdentity = publication.Identity;
        TocEntries = publication.Layout.TocEntries;
        HasTocEntries = !publication.Layout.TocEntries.IsEmpty;
        var tocNonConv = publication.Layout.Diagnostics.FirstOrDefault(
            static d => d.Code == DiagnosticCodes.LayoutTocNonConvergence);
        HasTocConvergenceWarning = !publication.Layout.TocConverged || tocNonConv is not null;
        TocWarningMessage = tocNonConv is not null
            ? $"{tocNonConv.Code}: {tocNonConv.Message}"
            : string.Empty;
        LastPagedLayoutError = null;
        IsPagedLayoutInProgress = false;
        RefreshPageAndSectionStatus();

        if (_feedbackOwnedByPagedLayout)
        {
            ClearFeedback();
        }
    }

    private void OnPagedLayoutFailed(object? sender, PagedLayoutFailure failure)
    {
        if (_disposed)
        {
            return;
        }

        LastPagedLayoutError = failure.Error;
        IsPagedLayoutInProgress = false;
        SetFeedback(failure.Error, ownedByPagedLayout: true);
    }

    private void OnPagedLayoutStateChanged(object? sender, EventArgs e)
    {
        if (_disposed || _pagedLayoutCoordinator is null)
        {
            return;
        }

        IsPagedLayoutInProgress = _pagedLayoutCoordinator.IsLayoutInProgress;
    }

    private void RefreshLineLayout()
    {
        if (ActiveSession is null)
        {
            ActiveLineLayout = null;
            return;
        }

        if (_lineLayoutEngine is null)
        {
            ActiveLineLayout = null;
        }
        else
        {
            var doc = ActiveSession.PreviewDocument;
            FlowParagraph? activePara = null;
            foreach (var block in doc.Blocks)
            {
                if (block.Id == ActiveSession.Caret.BlockId && block is FlowParagraph fp)
                {
                    activePara = fp;
                    break;
                }
            }

            activePara ??= doc.Blocks.OfType<FlowParagraph>().FirstOrDefault();
            if (activePara is null)
            {
                ActiveLineLayout = null;
            }
            else
            {
                var layoutResult = _lineLayoutEngine.LayoutParagraph(activePara, doc.Styles);
                if (layoutResult.IsSuccess)
                {
                    ActiveLineLayout = layoutResult.Value;
                }
                else
                {
                    SetFeedback(layoutResult.Error);
                }
            }
        }

        _ = _pagedLayoutCoordinator?.ScheduleIfNeeded(ActiveSession);
    }

    private void PopulatePalette(NeumeKeyMap keyMap)
    {
        BaseNeumeItems =
        [
            .. keyMap.PaletteItems.Where(static i => i.Group == NeumePaletteGroup.IntervalBase),
        ];
        CompoundNeumeItems =
        [
            .. keyMap.PaletteItems.Where(static i => i.Group == NeumePaletteGroup.IntervalCompound),
        ];
        ComponentNeumeItems =
        [
            .. keyMap.PaletteItems.Where(static i => i.Group is NeumePaletteGroup.TimeSign or NeumePaletteGroup.QualitySign or NeumePaletteGroup.Accidental),
        ];
        FthoraAndMarkItems =
        [
            .. keyMap.PaletteItems.Where(static i => i.Group is NeumePaletteGroup.Fthora or NeumePaletteGroup.MeasureAndBreath or NeumePaletteGroup.Martyria or NeumePaletteGroup.TempoSign),
        ];
    }

    private void SetFeedback(Diagnostic diagnostic, bool ownedByPagedLayout = false)
    {
        ClearPendingLegacyMigration();
        _feedbackOwnedByPagedLayout = ownedByPagedLayout;
        FeedbackMessage = $"{diagnostic.Code}: {diagnostic.Message}";
        HasFeedback = true;
    }

    private void SetInfoFeedback(string message)
    {
        ClearPendingLegacyMigration();
        _feedbackOwnedByPagedLayout = false;
        FeedbackMessage = message;
        HasFeedback = true;
    }

    private void ClearFeedback()
    {
        ClearPendingLegacyMigration();
        _feedbackOwnedByPagedLayout = false;
        FeedbackMessage = string.Empty;
        HasFeedback = false;
    }

    private void ClearPendingLegacyMigration()
    {
        _pendingLegacyMigrationPath = null;
        HasPendingLegacyMigration = false;
    }

    private void DetachActiveSession()
    {
        CancelAndDisposePdfExport();
        _playbackCoordinator?.DetachSession();

        ApplyPlaybackPositionSnapshot(PlaybackPositionSnapshot.Stopped);
        LastPlaybackDiagnostics = ImmutableArray<Diagnostic>.Empty;
        LastPlaybackError = null;
        _pagedLayoutCoordinator?.DetachSession();
        PagedSurfacePainter?.SetPackageAssets(ImmutableArray<ProjectAssetPayload>.Empty);
        ActivePagedLayout = null;
        ActivePagedLayoutIdentity = null;
        IsPagedLayoutInProgress = false;
        LastPagedLayoutError = null;
        if (_feedbackOwnedByPagedLayout)
        {
            ClearFeedback();
        }

        if (ActiveAutosaveCoordinator is not null)
        {
            ActiveAutosaveCoordinator.StateChanged -= OnAutosaveStateChanged;
            ActiveAutosaveCoordinator.Dispose();
            ActiveAutosaveCoordinator = null;
        }

        AutosaveStatusText = string.Empty;

        if (ActiveInputController is not null)
        {
            ActiveInputController.InputDispatched -= OnInputDispatched;
            ActiveInputController.KoronaPromptRequested -= OnKoronaPromptRequested;
            ActiveInputController = null;
        }

        if (ActiveSession is not null)
        {
            ActiveSession.StateChanged -= OnSessionStateChanged;
            if (_workspace is null)
            {
                ActiveSession.Dispose();
            }

            ActiveSession = null;
        }

        if (_workspace is not null)
        {
            _workspace.Dispose();
            _workspace = null;
        }

        CurrentFilePath = null;
        IsDirty = false;
        WindowTitle = UiStrings.AppTitle;
        ActiveResourceReport = null;
        HasResourceWarnings = false;
        HasMissingFonts = false;
        HasMissingTextFonts = false;
        MissingTextFontFamilies = ImmutableArray<string>.Empty;
        ResourceWarningSummary = string.Empty;
        EmbeddedImageCount = 0;
        EmbeddedImagesStatusText = string.Empty;
        BookParagraphStyles = ImmutableArray<BookParagraphStyleOption>.Empty;
        BookMusicStyles = ImmutableArray<BookMusicStyleOption>.Empty;
        ActiveParagraphStyleName = string.Empty;
        ActiveParagraphHeadingLevel = null;
        ChapterOutline = ImmutableArray<BookOutlineEntry>.Empty;
        HasChapterOutline = false;
        ChantSections = ImmutableArray<ChantSectionSummary>.Empty;
        ActiveChantName = string.Empty;
        ActiveChantCount = 0;
        IsTocEnabled = false;
        TocEntries = ImmutableArray<TocEntryLayout>.Empty;
        HasTocEntries = false;
        HasTocConvergenceWarning = false;
        TocWarningMessage = string.Empty;
        VisualOffsetXLabel = "0";
        VisualOffsetYLabel = "0";
        PageStatusText = UiStrings.StatusPageFormat
            .Replace("{0}", "1", StringComparison.Ordinal)
            .Replace("{1}", "1", StringComparison.Ordinal);
        SectionStatusText = UiStrings.StatusDefaultSection;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CancelAndDisposePdfExport();
        _shellController.StateChanged -= OnShellStateChanged;
        DetachActiveSession();

        if (_playbackCoordinator is not null)
        {
            _playbackCoordinator.PositionChanged -= OnPlaybackPositionChanged;
            _playbackCoordinator.PlaybackFaulted -= OnPlaybackFaulted;
            _playbackCoordinator.Dispose();
        }

        if (_pagedLayoutCoordinator is not null)
        {
            _pagedLayoutCoordinator.LayoutPublished -= OnPagedLayoutPublished;
            _pagedLayoutCoordinator.LayoutFailed -= OnPagedLayoutFailed;
            _pagedLayoutCoordinator.StateChanged -= OnPagedLayoutStateChanged;
            _pagedLayoutCoordinator.Dispose();
        }

        PdfPreview.PropertyChanged -= OnPdfPreviewPropertyChanged;
        ImagePreview.PropertyChanged -= OnImagePreviewPropertyChanged;
        PdfPreview.SubmissionCaptured -= OnTranscriptionSubmissionCaptured;
        ImagePreview.SubmissionCaptured -= OnTranscriptionSubmissionCaptured;
        PdfPreview.Dispose();
        ImagePreview.Dispose();

        _ = _logger;
    }

    private void CancelAndDisposePdfExport()
    {
        var cts = _pdfExportCts;
        if (cts is null)
        {
            return;
        }

        _pdfExportCts = null;
        cts.Cancel();
        IsPdfExportInProgress = false;
    }
}
