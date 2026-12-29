using System.Globalization;
using System.Resources;
using ByzWrite.Application.Editing;

namespace ByzWrite.Desktop.Resources;

/// <summary>
/// Strongly typed accessor for localized UI strings (English default).
/// </summary>
public static class UiStrings
{
    private static readonly ResourceManager ResourceManager =
        new("ByzWrite.Desktop.Resources.Strings", typeof(UiStrings).Assembly);

    public static string AppTitle => Get(nameof(AppTitle));

    public static string MenuFile => Get(nameof(MenuFile));
    public static string MenuFileNew => Get(nameof(MenuFileNew));
    public static string MenuFileOpen => Get(nameof(MenuFileOpen));
    public static string MenuFileSave => Get(nameof(MenuFileSave));
    public static string MenuFileSaveAs => Get(nameof(MenuFileSaveAs));
    public static string MenuFileExportPdf => Get(nameof(MenuFileExportPdf));
    public static string MenuFileExit => Get(nameof(MenuFileExit));

    public static string MenuEdit => Get(nameof(MenuEdit));
    public static string MenuEditUndo => Get(nameof(MenuEditUndo));
    public static string MenuEditRedo => Get(nameof(MenuEditRedo));
    public static string MenuEditCut => Get(nameof(MenuEditCut));
    public static string MenuEditCopy => Get(nameof(MenuEditCopy));
    public static string MenuEditPaste => Get(nameof(MenuEditPaste));

    public static string MenuView => Get(nameof(MenuView));
    public static string MenuViewToggleSidePanel => Get(nameof(MenuViewToggleSidePanel));
    public static string MenuViewModeNeume => Get(nameof(MenuViewModeNeume));
    public static string MenuViewModeIson => Get(nameof(MenuViewModeIson));
    public static string MenuViewModeFreeText => Get(nameof(MenuViewModeFreeText));
    public static string MenuViewModeLyrics => Get(nameof(MenuViewModeLyrics));

    public static string MenuPlayback => Get(nameof(MenuPlayback));
    public static string MenuPlaybackPlay => Get(nameof(MenuPlaybackPlay));
    public static string MenuPlaybackPlayFromNeume => Get(nameof(MenuPlaybackPlayFromNeume));
    public static string MenuPlaybackStop => Get(nameof(MenuPlaybackStop));

    public static string MenuTools => Get(nameof(MenuTools));
    public static string MenuToolsImportPdfImage => Get(nameof(MenuToolsImportPdfImage));
    public static string MenuToolsValidateBook => Get(nameof(MenuToolsValidateBook));

    public static string ToolbarModeLabel => Get(nameof(ToolbarModeLabel));
    public static string ModeNeumeLabel => Get(nameof(ModeNeumeLabel));
    public static string ModeIsonLabel => Get(nameof(ModeIsonLabel));
    public static string ModeFreeTextLabel => Get(nameof(ModeFreeTextLabel));
    public static string ModeLyricsLabel => Get(nameof(ModeLyricsLabel));
    public static string ModeNeumeDescription => Get(nameof(ModeNeumeDescription));
    public static string ModeIsonDescription => Get(nameof(ModeIsonDescription));
    public static string ModeFreeTextDescription => Get(nameof(ModeFreeTextDescription));
    public static string ModeLyricsDescription => Get(nameof(ModeLyricsDescription));
    public static string ToolbarToggleSidePanel => Get(nameof(ToolbarToggleSidePanel));

    public static string EmptyDocumentTitle => Get(nameof(EmptyDocumentTitle));
    public static string EmptyDocumentSubtitle => Get(nameof(EmptyDocumentSubtitle));
    public static string EmptyDocumentModeHintPrefix => Get(nameof(EmptyDocumentModeHintPrefix));
    public static string EmptyDocumentShortcutHint => Get(nameof(EmptyDocumentShortcutHint));

    public static string SidePanelTitle => Get(nameof(SidePanelTitle));
    public static string SidePanelCloseTooltip => Get(nameof(SidePanelCloseTooltip));
    public static string SidePanelModeSectionTitle => Get(nameof(SidePanelModeSectionTitle));
    public static string SidePanelDocumentSectionTitle => Get(nameof(SidePanelDocumentSectionTitle));

    public static string DocumentStatusNone => Get(nameof(DocumentStatusNone));
    public static string StatusModePrefix => Get(nameof(StatusModePrefix));
    public static string StatusRevisionPrefix => Get(nameof(StatusRevisionPrefix));

    public static string UntitledDocumentTitle => Get(nameof(UntitledDocumentTitle));
    public static string EmptyNewDocumentButton => Get(nameof(EmptyNewDocumentButton));
    public static string NeumePaletteSectionTitle => Get(nameof(NeumePaletteSectionTitle));
    public static string NeumePaletteReplaceToggle => Get(nameof(NeumePaletteReplaceToggle));
    public static string NeumeGroupBase => Get(nameof(NeumeGroupBase));
    public static string NeumeGroupCompound => Get(nameof(NeumeGroupCompound));
    public static string NeumeGroupComponents => Get(nameof(NeumeGroupComponents));
    public static string NeumeGroupFthorasAndMarks => Get(nameof(NeumeGroupFthorasAndMarks));
    public static string ActiveClusterSectionTitle => Get(nameof(ActiveClusterSectionTitle));
    public static string ActiveClusterNone => Get(nameof(ActiveClusterNone));
    public static string DeleteClusterButton => Get(nameof(DeleteClusterButton));

    public static string LyricsInspectorTitle => Get(nameof(LyricsInspectorTitle));
    public static string LyricsSyllableLabel => Get(nameof(LyricsSyllableLabel));
    public static string LyricsCommitButton => Get(nameof(LyricsCommitButton));
    public static string LyricsNextClusterButton => Get(nameof(LyricsNextClusterButton));
    public static string LyricsClearButton => Get(nameof(LyricsClearButton));
    public static string LyricsEndOfSectionLabel => Get(nameof(LyricsEndOfSectionLabel));
    public static string LyricsSelectNeumeHint => Get(nameof(LyricsSelectNeumeHint));
    public static string LyricsSpaceHint => Get(nameof(LyricsSpaceHint));

    public static string IsonPaletteSectionTitle => Get(nameof(IsonPaletteSectionTitle));
    public static string IsonPaletteHint => Get(nameof(IsonPaletteHint));
    public static string IsonAdvanceToggle => Get(nameof(IsonAdvanceToggle));
    public static string IsonLocalMarkerTitle => Get(nameof(IsonLocalMarkerTitle));
    public static string IsonStateNone => Get(nameof(IsonStateNone));
    public static string IsonStateSetPrefix => Get(nameof(IsonStateSetPrefix));
    public static string IsonStateStop => Get(nameof(IsonStateStop));
    public static string IsonEffectiveContinuesPrefix => Get(nameof(IsonEffectiveContinuesPrefix));
    public static string IsonEffectiveStopped => Get(nameof(IsonEffectiveStopped));
    public static string IsonEffectiveNone => Get(nameof(IsonEffectiveNone));
    public static string IsonClearButton => Get(nameof(IsonClearButton));
    public static string IsonPrevClusterButton => Get(nameof(IsonPrevClusterButton));
    public static string IsonNextClusterButton => Get(nameof(IsonNextClusterButton));
    public static string IsonEndOfSectionNotice => Get(nameof(IsonEndOfSectionNotice));
    public static string ActiveClusterIsonPrefix => Get(nameof(ActiveClusterIsonPrefix));

    public static string FreeTextStyleSectionTitle => Get(nameof(FreeTextStyleSectionTitle));
    public static string FreeTextActiveStyleLabel => Get(nameof(FreeTextActiveStyleLabel));
    public static string FreeTextColorSectionTitle => Get(nameof(FreeTextColorSectionTitle));
    public static string FreeTextBreaksSectionTitle => Get(nameof(FreeTextBreaksSectionTitle));
    public static string FreeTextParagraphBreakButton => Get(nameof(FreeTextParagraphBreakButton));
    public static string FreeTextSoftBreakButton => Get(nameof(FreeTextSoftBreakButton));
    public static string FreeTextBoldTooltip => Get(nameof(FreeTextBoldTooltip));
    public static string FreeTextItalicTooltip => Get(nameof(FreeTextItalicTooltip));
    public static string FreeTextUnderlineTooltip => Get(nameof(FreeTextUnderlineTooltip));
    public static string FreeTextParagraphPrefix => Get(nameof(FreeTextParagraphPrefix));

    public static string MenuEditSelectAll => Get(nameof(MenuEditSelectAll));
    public static string MenuEditResetPosition => Get(nameof(MenuEditResetPosition));
    public static string ResetPositionButton => Get(nameof(ResetPositionButton));
    public static string ResetAllPositionsButton => Get(nameof(ResetAllPositionsButton));
    public static string VisualOffsetsSectionTitle => Get(nameof(VisualOffsetsSectionTitle));
    public static string VisualTargetNone => Get(nameof(VisualTargetNone));
    public static string VisualTargetBase => Get(nameof(VisualTargetBase));
    public static string VisualTargetComponent => Get(nameof(VisualTargetComponent));
    public static string VisualTargetIson => Get(nameof(VisualTargetIson));
    public static string VisualTargetLyrics => Get(nameof(VisualTargetLyrics));
    public static string VisualOffsetDefault => Get(nameof(VisualOffsetDefault));
    public static string EmptyOpenDocumentButton => Get(nameof(EmptyOpenDocumentButton));
    public static string DialogOpenProjectTitle => Get(nameof(DialogOpenProjectTitle));
    public static string DialogSaveProjectTitle => Get(nameof(DialogSaveProjectTitle));
    public static string DialogSaveProjectAsTitle => Get(nameof(DialogSaveProjectAsTitle));
    public static string ProjectStoreUnavailableMessage => Get(nameof(ProjectStoreUnavailableMessage));
    public static string ProjectDialogUnavailableMessage => Get(nameof(ProjectDialogUnavailableMessage));
    public static string MigrateLegacyFileButton => Get(nameof(MigrateLegacyFileButton));
    public static string MigratedLegacyNoticeFormat => Get(nameof(MigratedLegacyNoticeFormat));
    public static string RecoveryBannerMessageFormat => Get(nameof(RecoveryBannerMessageFormat));
    public static string RecoveryBannerRestoreButton => Get(nameof(RecoveryBannerRestoreButton));
    public static string RecoveryBannerDiscardButton => Get(nameof(RecoveryBannerDiscardButton));
    public static string RecoveredDocumentNoticeFormat => Get(nameof(RecoveredDocumentNoticeFormat));
    public static string StatusAutosaveSavedPrefix => Get(nameof(StatusAutosaveSavedPrefix));
    public static string MenuToolsInsertImage => Get(nameof(MenuToolsInsertImage));
    public static string DialogInsertImageTitle => Get(nameof(DialogInsertImageTitle));
    public static string ImageLoaderUnavailableMessage => Get(nameof(ImageLoaderUnavailableMessage));
    public static string ResourcePreflightUnavailableMessage => Get(nameof(ResourcePreflightUnavailableMessage));
    public static string ResourceWarningMissingFontsFormat => Get(nameof(ResourceWarningMissingFontsFormat));
    public static string ResourceWarningMissingAssetsFormat => Get(nameof(ResourceWarningMissingAssetsFormat));
    public static string ExportPdfPreflightPassedNotice => Get(nameof(ExportPdfPreflightPassedNotice));
    public static string ValidateBookPassedNotice => Get(nameof(ValidateBookPassedNotice));
    public static string ValidateBookIssuesFormat => Get(nameof(ValidateBookIssuesFormat));
    public static string SidePanelEmbeddedImagesFormat => Get(nameof(SidePanelEmbeddedImagesFormat));
    public static string MenuToolsInsertPageBreak => Get(nameof(MenuToolsInsertPageBreak));
    public static string MenuToolsInsertChapterBreak => Get(nameof(MenuToolsInsertChapterBreak));
    public static string MenuToolsStartNewChant => Get(nameof(MenuToolsStartNewChant));
    public static string BookStylesSectionTitle => Get(nameof(BookStylesSectionTitle));
    public static string BookParagraphStyleLabel => Get(nameof(BookParagraphStyleLabel));
    public static string BookParagraphAlignmentLabel => Get(nameof(BookParagraphAlignmentLabel));
    public static string AlignLeftLabel => Get(nameof(AlignLeftLabel));
    public static string AlignCenterLabel => Get(nameof(AlignCenterLabel));
    public static string AlignRightLabel => Get(nameof(AlignRightLabel));
    public static string AlignJustifyLabel => Get(nameof(AlignJustifyLabel));
    public static string BookMusicStyleLabel => Get(nameof(BookMusicStyleLabel));
    public static string BookStructureSectionTitle => Get(nameof(BookStructureSectionTitle));
    public static string InsertPageBreakButton => Get(nameof(InsertPageBreakButton));
    public static string InsertChapterBreakButton => Get(nameof(InsertChapterBreakButton));
    public static string StartNewChantButton => Get(nameof(StartNewChantButton));
    public static string NewChapterTitleWatermark => Get(nameof(NewChapterTitleWatermark));
    public static string NewChantNameWatermark => Get(nameof(NewChantNameWatermark));
    public static string ActiveChantPrefix => Get(nameof(ActiveChantPrefix));
    public static string ChapterOutlineTitle => Get(nameof(ChapterOutlineTitle));
    public static string ChapterOutlineEmptyText => Get(nameof(ChapterOutlineEmptyText));
    public static string MenuToolsInsertDecoration => Get(nameof(MenuToolsInsertDecoration));
    public static string PageFurnitureSectionTitle => Get(nameof(PageFurnitureSectionTitle));
    public static string InsertDecorationButton => Get(nameof(InsertDecorationButton));
    public static string PageHeaderTemplateWatermark => Get(nameof(PageHeaderTemplateWatermark));
    public static string PageFooterTemplateWatermark => Get(nameof(PageFooterTemplateWatermark));
    public static string ShowPageNumbersLabel => Get(nameof(ShowPageNumbersLabel));
    public static string MirrorMarginsLabel => Get(nameof(MirrorMarginsLabel));
    public static string ApplyPageSettingsButton => Get(nameof(ApplyPageSettingsButton));
    public static string NewProjectIncludeTocLabel => Get(nameof(NewProjectIncludeTocLabel));
    public static string MenuFileNewIncludeToc => Get(nameof(MenuFileNewIncludeToc));
    public static string TocSectionTitle => Get(nameof(TocSectionTitle));
    public static string DocumentIncludeTocLabel => Get(nameof(DocumentIncludeTocLabel));
    public static string TocTitleWatermark => Get(nameof(TocTitleWatermark));
    public static string TocMaxHeadingLevelLabel => Get(nameof(TocMaxHeadingLevelLabel));
    public static string TocIncludePageNumbersLabel => Get(nameof(TocIncludePageNumbersLabel));
    public static string ApplyTocSettingsButton => Get(nameof(ApplyTocSettingsButton));
    public static string TocEntriesEmptyText => Get(nameof(TocEntriesEmptyText));
    public static string DialogExportPdfTitle => Get(nameof(DialogExportPdfTitle));
    public static string PdfExporterUnavailableMessage => Get(nameof(PdfExporterUnavailableMessage));
    public static string ExportPdfInProgressMessage => Get(nameof(ExportPdfInProgressMessage));
    public static string ExportPdfCancelButton => Get(nameof(ExportPdfCancelButton));
    public static string ExportPdfCanceledMessage => Get(nameof(ExportPdfCanceledMessage));
    public static string ExportPdfSuccessFormat => Get(nameof(ExportPdfSuccessFormat));

    public static string QuickAccessSaveTooltip => Get(nameof(QuickAccessSaveTooltip));
    public static string QuickAccessUndoTooltip => Get(nameof(QuickAccessUndoTooltip));
    public static string QuickAccessRedoTooltip => Get(nameof(QuickAccessRedoTooltip));
    public static string QuickAccessExportPdfTooltip => Get(nameof(QuickAccessExportPdfTooltip));
    public static string CommandSearchPlaceholder => Get(nameof(CommandSearchPlaceholder));
    public static string DocumentPropertiesTooltip => Get(nameof(DocumentPropertiesTooltip));
    public static string TitleBarPlayLabel => Get(nameof(TitleBarPlayLabel));
    public static string TitleBarStopTooltip => Get(nameof(TitleBarStopTooltip));
    public static string WindowMinimizeTooltip => Get(nameof(WindowMinimizeTooltip));
    public static string WindowMaximizeTooltip => Get(nameof(WindowMaximizeTooltip));
    public static string WindowCloseTooltip => Get(nameof(WindowCloseTooltip));

    public static string RibbonTabNeumeEditing => Get(nameof(RibbonTabNeumeEditing));
    public static string RibbonTabTextFormatting => Get(nameof(RibbonTabTextFormatting));
    public static string RibbonTabPageLayout => Get(nameof(RibbonTabPageLayout));
    public static string RibbonTabPlayback => Get(nameof(RibbonTabPlayback));
    public static string RibbonTabAiTranscribe => Get(nameof(RibbonTabAiTranscribe));

    public static string ModeShortNeume => Get(nameof(ModeShortNeume));
    public static string ModeShortIson => Get(nameof(ModeShortIson));
    public static string ModeShortFreeText => Get(nameof(ModeShortFreeText));
    public static string ModeShortLyrics => Get(nameof(ModeShortLyrics));

    public static string RibbonGroupNeumeFontSize => Get(nameof(RibbonGroupNeumeFontSize));
    public static string RibbonGroupRowNeumeSpacing => Get(nameof(RibbonGroupRowNeumeSpacing));
    public static string RibbonGroupPositionIson => Get(nameof(RibbonGroupPositionIson));
    public static string RibbonGroupMartyriaQualities => Get(nameof(RibbonGroupMartyriaQualities));
    public static string RibbonLabelFont => Get(nameof(RibbonLabelFont));
    public static string RibbonLabelSize => Get(nameof(RibbonLabelSize));
    public static string RibbonLabelInk => Get(nameof(RibbonLabelInk));
    public static string RibbonLabelStyle => Get(nameof(RibbonLabelStyle));
    public static string RibbonLabelRowSpacing => Get(nameof(RibbonLabelRowSpacing));
    public static string RibbonLabelParagraphGap => Get(nameof(RibbonLabelParagraphGap));
    public static string RibbonLabelNeumeTracking => Get(nameof(RibbonLabelNeumeTracking));
    public static string RibbonLabelVisualOffset => Get(nameof(RibbonLabelVisualOffset));
    public static string RibbonLabelRubricStyle => Get(nameof(RibbonLabelRubricStyle));
    public static string RibbonAutoRubricateButton => Get(nameof(RibbonAutoRubricateButton));

    public static string RibbonGroupFontColor => Get(nameof(RibbonGroupFontColor));
    public static string RibbonGroupParagraphAlignment => Get(nameof(RibbonGroupParagraphAlignment));
    public static string RibbonGroupLiturgicalLyrics => Get(nameof(RibbonGroupLiturgicalLyrics));
    public static string RibbonLabelColor => Get(nameof(RibbonLabelColor));
    public static string RibbonLabelLineHeight => Get(nameof(RibbonLabelLineHeight));
    public static string RibbonLabelQuickStyles => Get(nameof(RibbonLabelQuickStyles));

    public static string RibbonGroupPageSetup => Get(nameof(RibbonGroupPageSetup));
    public static string RibbonGroupStructureBreaks => Get(nameof(RibbonGroupStructureBreaks));
    public static string RibbonGroupBookTools => Get(nameof(RibbonGroupBookTools));
    public static string RibbonLabelPageSize => Get(nameof(RibbonLabelPageSize));
    public static string RibbonLabelMargins => Get(nameof(RibbonLabelMargins));

    public static string RibbonGroupChantSynthesis => Get(nameof(RibbonGroupChantSynthesis));
    public static string RibbonLabelTempo => Get(nameof(RibbonLabelTempo));
    public static string RibbonLabelScale => Get(nameof(RibbonLabelScale));

    public static string RibbonGroupAiTranscription => Get(nameof(RibbonGroupAiTranscription));
    public static string RibbonImportAudioButton => Get(nameof(RibbonImportAudioButton));
    public static string RibbonScanManuscriptButton => Get(nameof(RibbonScanManuscriptButton));

    public static string StatusPageFormat => Get(nameof(StatusPageFormat));
    public static string StatusDefaultSection => Get(nameof(StatusDefaultSection));
    public static string ViewSinglePageLabel => Get(nameof(ViewSinglePageLabel));
    public static string ViewReadModeLabel => Get(nameof(ViewReadModeLabel));
    public static string ZoomOutTooltip => Get(nameof(ZoomOutTooltip));
    public static string ZoomInTooltip => Get(nameof(ZoomInTooltip));
    public static string ZoomResetTooltip => Get(nameof(ZoomResetTooltip));
    public static string PlaybackStageNotice => Get(nameof(PlaybackStageNotice));
    public static string MenuPlaybackPause => Get(nameof(MenuPlaybackPause));
    public static string TitleBarPauseTooltip => Get(nameof(TitleBarPauseTooltip));
    public static string TitleBarResumeLabel => Get(nameof(TitleBarResumeLabel));
    public static string RibbonLabelInitialPitch => Get(nameof(RibbonLabelInitialPitch));
    public static string RibbonLabelMelodyVolume => Get(nameof(RibbonLabelMelodyVolume));
    public static string RibbonLabelIsonVolume => Get(nameof(RibbonLabelIsonVolume));
    public static string RibbonGroupVoiceMix => Get(nameof(RibbonGroupVoiceMix));
    public static string PlaybackUnavailableMessage => Get(nameof(PlaybackUnavailableMessage));
    public static string PlaybackEmptySectionMessage => Get(nameof(PlaybackEmptySectionMessage));
    public static string PlaybackDiagnosticsFormat => Get(nameof(PlaybackDiagnosticsFormat));
    public static string PlaybackNoSelectedNeumeMessage => Get(nameof(PlaybackNoSelectedNeumeMessage));
    public static string RibbonPlayFromNeumeLabel => Get(nameof(RibbonPlayFromNeumeLabel));
    public static string RibbonPlayFromNeumeTooltip => Get(nameof(RibbonPlayFromNeumeTooltip));
    public static string AiTranscribeStageNotice => Get(nameof(AiTranscribeStageNotice));
    public static string KoronaDialogTitle => Get(nameof(KoronaDialogTitle));
    public static string KoronaDialogPrompt => Get(nameof(KoronaDialogPrompt));
    public static string KoronaDialogConfirmButton => Get(nameof(KoronaDialogConfirmButton));
    public static string KoronaDialogCancelButton => Get(nameof(KoronaDialogCancelButton));
    public static string KoronaEditTooltip => Get(nameof(KoronaEditTooltip));
    public static string RibbonPlaybackCoverageLabel => Get(nameof(RibbonPlaybackCoverageLabel));
    public static string RibbonPlaybackCoverageTooltip => Get(nameof(RibbonPlaybackCoverageTooltip));
    public static string PlaybackCoverageFlyoutTitle => Get(nameof(PlaybackCoverageFlyoutTitle));
    public static string PlaybackCoveragePendingHeader => Get(nameof(PlaybackCoveragePendingHeader));
    public static string PlaybackCoverageSavableNote => Get(nameof(PlaybackCoverageSavableNote));
    public static string ReplaceMissingFontsButton => Get(nameof(ReplaceMissingFontsButton));
    public static string ReplaceMissingFontsTooltip => Get(nameof(ReplaceMissingFontsTooltip));
    public static string ReplaceMissingFontsAppliedFormat => Get(nameof(ReplaceMissingFontsAppliedFormat));
    public static string DialogOpenPdfTitle => Get(nameof(DialogOpenPdfTitle));
    public static string PdfRasterizerUnavailableMessage => Get(nameof(PdfRasterizerUnavailableMessage));
    public static string PdfPreviewTitle => Get(nameof(PdfPreviewTitle));
    public static string PdfPreviewOpenButton => Get(nameof(PdfPreviewOpenButton));
    public static string PdfPreviewCloseTooltip => Get(nameof(PdfPreviewCloseTooltip));
    public static string PdfPreviewGoButton => Get(nameof(PdfPreviewGoButton));
    public static string PdfPreviewRotateButton => Get(nameof(PdfPreviewRotateButton));
    public static string PdfPreviewCancelButton => Get(nameof(PdfPreviewCancelButton));
    public static string PdfPreviewLoadingText => Get(nameof(PdfPreviewLoadingText));
    public static string PdfPreviewEmptyHint => Get(nameof(PdfPreviewEmptyHint));
    public static string PdfPreviewPasswordPrompt => Get(nameof(PdfPreviewPasswordPrompt));
    public static string PdfPreviewUnlockButton => Get(nameof(PdfPreviewUnlockButton));
    public static string PdfPreviewInvalidPageFormat => Get(nameof(PdfPreviewInvalidPageFormat));
    public static string DialogOpenSourceImageTitle => Get(nameof(DialogOpenSourceImageTitle));
    public static string ImageSourceDecoderUnavailableMessage => Get(nameof(ImageSourceDecoderUnavailableMessage));
    public static string ImageClipboardServiceUnavailableMessage => Get(nameof(ImageClipboardServiceUnavailableMessage));
    public static string ImagePreviewTitle => Get(nameof(ImagePreviewTitle));
    public static string ImagePreviewOpenButton => Get(nameof(ImagePreviewOpenButton));
    public static string ImagePreviewPasteButton => Get(nameof(ImagePreviewPasteButton));
    public static string ImagePreviewCloseTooltip => Get(nameof(ImagePreviewCloseTooltip));
    public static string ImagePreviewRotateButton => Get(nameof(ImagePreviewRotateButton));
    public static string ImagePreviewResetRotationButton => Get(nameof(ImagePreviewResetRotationButton));
    public static string ImagePreviewEmptyHint => Get(nameof(ImagePreviewEmptyHint));
    public static string ImagePreviewOriginFile => Get(nameof(ImagePreviewOriginFile));
    public static string ImagePreviewOriginClipboard => Get(nameof(ImagePreviewOriginClipboard));
    public static string MenuToolsImportSourceImage => Get(nameof(MenuToolsImportSourceImage));
    public static string MenuToolsPasteSourceImage => Get(nameof(MenuToolsPasteSourceImage));
    public static string RibbonOpenSourceImageButton => Get(nameof(RibbonOpenSourceImageButton));
    public static string RibbonPasteSourceImageButton => Get(nameof(RibbonPasteSourceImageButton));
    public static string PreviewClearSelectionButton => Get(nameof(PreviewClearSelectionButton));
    public static string PreviewPrepareCropButton => Get(nameof(PreviewPrepareCropButton));
    public static string PreviewAutoDeskewButton => Get(nameof(PreviewAutoDeskewButton));
    public static string PreviewRevertCorrectionsButton => Get(nameof(PreviewRevertCorrectionsButton));
    public static string PreviewPreparedCropLabel => Get(nameof(PreviewPreparedCropLabel));
    public static string CropPreparerUnavailableMessage => Get(nameof(CropPreparerUnavailableMessage));
    public static string PreviewCaptureRequestButton => Get(nameof(PreviewCaptureRequestButton));
    public static string PreviewCapturedRequestLabel => Get(nameof(PreviewCapturedRequestLabel));
    public static string TranscriptionSessionUnavailableMessage => Get(nameof(TranscriptionSessionUnavailableMessage));

    public static string GetModeLabel(EditorMode mode) => mode switch
    {
        EditorMode.Neume => ModeNeumeLabel,
        EditorMode.Ison => ModeIsonLabel,
        EditorMode.FreeText => ModeFreeTextLabel,
        EditorMode.Lyrics => ModeLyricsLabel,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown editor mode."),
    };

    public static string GetModeDescription(EditorMode mode) => mode switch
    {
        EditorMode.Neume => ModeNeumeDescription,
        EditorMode.Ison => ModeIsonDescription,
        EditorMode.FreeText => ModeFreeTextDescription,
        EditorMode.Lyrics => ModeLyricsDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown editor mode."),
    };

    private static string Get(string name)
        => ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
            ?? ResourceManager.GetString(name, CultureInfo.InvariantCulture)
            ?? name;
}
