using System.Collections.Immutable;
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
using ByzWrite.Layout.Lines;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ByzWrite.Desktop.ViewModels;

public sealed record ActiveClusterComponentItem(
    ComponentId ComponentId,
    SignId SignId,
    string DisplayName,
    AnchorRole AnchorRole);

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
    private readonly IRecoveryStore? _recoveryStore;
    private readonly AutosaveOptions _autosaveOptions;
    private readonly IDocumentResourcePreflightService? _resourcePreflightService;
    private readonly IImageAssetLoader? _imageAssetLoader;
    private readonly ILayoutEngine? _pagedLayoutEngine;
    private readonly IPdfExporter? _pdfExporter;
    private readonly IFontResolver? _fontResolver;
    private readonly PagedLayoutCoordinator? _pagedLayoutCoordinator;
    private readonly SynchronizationContext? _uiSyncContext;
    private ProjectDocumentWorkspace? _workspace;
    private CancellationTokenSource? _pdfExportCts;
    private string? _pendingLegacyMigrationPath;
    private bool _feedbackOwnedByPagedLayout;
    private bool _syncingMode;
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
        IFontResolver? fontResolver = null)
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
        _recoveryStore = recoveryStore;
        _autosaveOptions = autosaveOptions ?? new AutosaveOptions();
        _resourcePreflightService = resourcePreflightService;
        _imageAssetLoader = imageAssetLoader;
        _pagedLayoutEngine = pagedLayoutEngine;
        _pdfExporter = pdfExporter;
        _fontResolver = fontResolver;
        _uiSyncContext = SynchronizationContext.Current;

        if (pagedLayoutEngine is not null)
        {
            _pagedLayoutCoordinator = new PagedLayoutCoordinator(
                pagedLayoutEngine,
                _logger,
                uiDispatcher ?? new SynchronizationContextUiDispatcher(_uiSyncContext));
            _pagedLayoutCoordinator.LayoutPublished += OnPagedLayoutPublished;
            _pagedLayoutCoordinator.LayoutFailed += OnPagedLayoutFailed;
            _pagedLayoutCoordinator.StateChanged += OnPagedLayoutStateChanged;
        }

        _shellController.StateChanged += OnShellStateChanged;
        ApplyShellState(_shellController.CurrentState);
        RegisteredBackends = _backendRegistry.GetAllBackends();
    }

    public ImmutableArray<BackendRuntimeInfo> RegisteredBackends { get; }

    public ILinePreviewPainter? LinePreviewPainter { get; }

    public IPagedSurfacePainter? PagedSurfacePainter { get; }

    public PagedLayoutCoordinator? ActivePagedLayoutCoordinator => _pagedLayoutCoordinator;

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
        }
    }

    [RelayCommand]
    private void ZoomIn() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor + 0.25, 2), 0.25, 4.0);

    [RelayCommand]
    private void ZoomOut() => ZoomFactor = Math.Clamp(Math.Round(ZoomFactor - 0.25, 2), 0.25, 4.0);

    [RelayCommand]
    private void ResetZoom() => ZoomFactor = 1.0;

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

        _workspace = workspace;
        ActiveSession = session;
        ActiveInputController = controller;
        PagedSurfacePainter?.SetPackageAssets(workspace.PackageAssets);
        _pagedLayoutCoordinator?.AttachSession(session, scheduleInitialLayout: false);

        if (_recoveryStore is not null)
        {
            var coordinator = new AutosaveCoordinator(workspace, _recoveryStore, _logger, _autosaveOptions);
            coordinator.StateChanged += OnAutosaveStateChanged;
            ActiveAutosaveCoordinator = coordinator;
        }

        PopulatePalette(controller.NeumeKeys);
        IsonPaletteItems = controller.IsonKeys.PaletteItems;

        HasOpenDocument = true;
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
        RefreshLyricsState();
        RefreshFreeTextState();
        RefreshBookStylesAndOutline();
        RefreshLineLayout();
        RefreshResourceReport();
    }

    private void RefreshResourceReport()
    {
        if (_workspace is null)
        {
            ActiveResourceReport = null;
            HasResourceWarnings = false;
            HasMissingFonts = false;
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
            ResourceWarningSummary = string.Empty;
            return;
        }

        var report = _resourcePreflightService.Inspect(doc, payloads, _workspace.LastManifest);
        ActiveResourceReport = report;
        HasMissingFonts = report.HasMissingFonts || report.HasFontHashOrVersionMismatch;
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
            items.Add(new ActiveClusterComponentItem(comp.Id, comp.SignId, compName, comp.AnchorRole));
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
            .. keyMap.PaletteItems.Where(static i => i.Group is NeumePaletteGroup.TimeSign or NeumePaletteGroup.QualitySign),
        ];
        FthoraAndMarkItems =
        [
            .. keyMap.PaletteItems.Where(static i => i.Group is NeumePaletteGroup.Fthora or NeumePaletteGroup.MeasureAndBreath or NeumePaletteGroup.Martyria),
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
    }

    public void Dispose()
    {
        _disposed = true;
        CancelAndDisposePdfExport();
        _shellController.StateChanged -= OnShellStateChanged;
        DetachActiveSession();

        if (_pagedLayoutCoordinator is not null)
        {
            _pagedLayoutCoordinator.LayoutPublished -= OnPagedLayoutPublished;
            _pagedLayoutCoordinator.LayoutFailed -= OnPagedLayoutFailed;
            _pagedLayoutCoordinator.StateChanged -= OnPagedLayoutStateChanged;
            _pagedLayoutCoordinator.Dispose();
        }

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
