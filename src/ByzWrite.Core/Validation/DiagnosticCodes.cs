namespace ByzWrite.Core.Validation;

/// <summary>
/// Stable diagnostic codes for document validation, catalog loading, contracts, transactions, and clipboard operations.
/// </summary>
public static class DiagnosticCodes
{
    // Document & structural invariants
    public const string DocUnsupportedSchemaVersion = "DOC_UNSUPPORTED_SCHEMA_VERSION";
    public const string DocInvalidPageSettings = "DOC_INVALID_PAGE_SETTINGS";
    public const string DocDuplicateId = "DOC_DUPLICATE_ID";
    public const string DocEmptyTextRun = "DOC_EMPTY_TEXT_RUN";
    public const string DocWhitespaceLyrics = "DOC_WHITESPACE_LYRICS";
    public const string DocInvalidHeadingLevel = "DOC_INVALID_HEADING_LEVEL";
    public const string DocInvalidTempo = "DOC_INVALID_TEMPO";
    public const string DocInvalidDimensions = "DOC_INVALID_DIMENSIONS";

    // Cross-reference integrity
    public const string RefMissingStyle = "REF_MISSING_STYLE";
    public const string StyleInheritanceCycle = "STYLE_INHERITANCE_CYCLE";
    public const string RefMissingMusicSection = "REF_MISSING_MUSIC_SECTION";
    public const string RefMissingAsset = "REF_MISSING_ASSET";

    // MusicSection ordering & contiguity
    public const string SecNonContiguousReentry = "SEC_NON_CONTIGUOUS_REENTRY";

    // Catalog & sign compatibility
    public const string CatInvalidJson = "CAT_INVALID_JSON";
    public const string CatUnsupportedSchemaVersion = "CAT_UNSUPPORTED_SCHEMA_VERSION";
    public const string CatMissingRequiredField = "CAT_MISSING_REQUIRED_FIELD";
    public const string CatInvalidEnum = "CAT_INVALID_ENUM";
    public const string CatDuplicateSignId = "CAT_DUPLICATE_SIGN_ID";
    public const string CatEmptySigns = "CAT_EMPTY_SIGNS";
    public const string CatUnknownSignId = "CAT_UNKNOWN_SIGN_ID";
    public const string CatInvalidClusterBase = "CAT_INVALID_CLUSTER_BASE";
    public const string CatInvalidComponentSign = "CAT_INVALID_COMPONENT_SIGN";
    public const string CatRoleMismatch = "CAT_ROLE_MISMATCH";
    public const string CatDisallowedAnchorRole = "CAT_DISALLOWED_ANCHOR_ROLE";
    public const string CatIncompatibleBaseCategory = "CAT_INCOMPATIBLE_BASE_CATEGORY";
    public const string CatMaxPerClusterExceeded = "CAT_MAX_PER_CLUSTER_EXCEEDED";
    public const string CatMutuallyExclusiveComponents = "CAT_MUTUALLY_EXCLUSIVE_COMPONENTS";
    public const string CatInvalidMartyriaSign = "CAT_INVALID_MARTYRIA_SIGN";
    public const string CatInvalidIsonChange = "CAT_INVALID_ISON_CHANGE";

    // JSON / C# contracts
    public const string ContractInvalidJson = "CONTRACT_INVALID_JSON";
    public const string ContractUnsupportedVersion = "CONTRACT_UNSUPPORTED_VERSION";
    public const string ContractMissingRequiredField = "CONTRACT_MISSING_REQUIRED_FIELD";
    public const string ContractInvalidFieldValue = "CONTRACT_INVALID_FIELD_VALUE";

    // Editing transactions & reducer
    public const string EditEmptyTransaction = "EDIT_EMPTY_TRANSACTION";
    public const string EditTargetNotFound = "EDIT_TARGET_NOT_FOUND";
    public const string EditInvalidTargetType = "EDIT_INVALID_TARGET_TYPE";
    public const string EditInvalidRange = "EDIT_INVALID_RANGE";
    public const string EditInvalidCaret = "EDIT_INVALID_CARET";
    public const string EditCannotMergeParagraphs = "EDIT_CANNOT_MERGE_PARAGRAPHS";
    public const string EditCannotDeleteLastBlock = "EDIT_CANNOT_DELETE_LAST_BLOCK";
    public const string EditCannotDeleteLastMusicSection = "EDIT_CANNOT_DELETE_LAST_MUSIC_SECTION";

    // Clipboard
    public const string ClipInvalidFormat = "CLIP_INVALID_FORMAT";
    public const string ClipUnsupportedVersion = "CLIP_UNSUPPORTED_VERSION";
    public const string ClipEmptySelection = "CLIP_EMPTY_SELECTION";
    public const string ClipEmptyPayload = "CLIP_EMPTY_PAYLOAD";

    // Fonts & text shaping
    public const string FontProfileInvalidJson = "FONT_PROFILE_INVALID_JSON";
    public const string FontProfileUnsupportedSchemaVersion = "FONT_PROFILE_UNSUPPORTED_SCHEMA_VERSION";
    public const string FontProfileMissingRequiredField = "FONT_PROFILE_MISSING_REQUIRED_FIELD";
    public const string FontProfileInvalidFieldValue = "FONT_PROFILE_INVALID_FIELD_VALUE";
    public const string FontProfileDuplicateSubFontId = "FONT_PROFILE_DUPLICATE_SUBFONT_ID";
    public const string FontProfileUnknownSubFontRef = "FONT_PROFILE_UNKNOWN_SUBFONT_REF";
    public const string FontProfileNotFound = "FONT_PROFILE_NOT_FOUND";
    public const string FontMusicFontIncompatible = "FONT_MUSIC_FONT_INCOMPATIBLE";
    public const string FontSubFontFileMissing = "FONT_SUBFONT_FILE_MISSING";
    public const string FontSubFontHashMismatch = "FONT_SUBFONT_HASH_MISMATCH";
    public const string FontSubFontLoadFailed = "FONT_SUBFONT_LOAD_FAILED";
    public const string FontTextFallbackUsed = "FONT_TEXT_FALLBACK_USED";
    public const string FontTextNotFound = "FONT_TEXT_NOT_FOUND";
    public const string FontSignNotMapped = "FONT_SIGN_NOT_MAPPED";
    public const string FontGlyphMissing = "FONT_GLYPH_MISSING";
    public const string FontShapingFailed = "FONT_SHAPING_FAILED";

    // Layout
    public const string LayoutManualOverlap = "LAYOUT_MANUAL_OVERLAP";
    public const string LayoutLineOverflow = "LAYOUT_LINE_OVERFLOW";
    public const string LayoutPageOverflow = "LAYOUT_PAGE_OVERFLOW";
    public const string LayoutKeepChainBroken = "LAYOUT_KEEP_CHAIN_BROKEN";
    public const string LayoutTocNonConvergence = "LAYOUT_TOC_NON_CONVERGENCE";
    public const string LayoutExecutionFailed = "LAYOUT_EXECUTION_FAILED";

    // Persistence & .psbook package
    public const string PackageInvalidArchive = "PKG_INVALID_ARCHIVE";
    public const string PackageMissingEntry = "PKG_MISSING_ENTRY";
    public const string PackageInvalidManifest = "PKG_INVALID_MANIFEST";
    public const string PackageUnsupportedVersion = "PKG_UNSUPPORTED_VERSION";
    public const string PackageFutureVersion = "PKG_FUTURE_VERSION";
    public const string PackageMigrationRequired = "PKG_MIGRATION_REQUIRED";
    public const string PackageMigrationFailed = "PKG_MIGRATION_FAILED";
    public const string PackageMigrationRequiresSaveAs = "PKG_MIGRATION_REQUIRES_SAVE_AS";
    public const string PackageResourceLimitExceeded = "PKG_RESOURCE_LIMIT_EXCEEDED";
    public const string PackageDocumentIdMismatch = "PKG_DOCUMENT_ID_MISMATCH";
    public const string PackageInvalidAssetPath = "PKG_INVALID_ASSET_PATH";
    public const string PackageAssetIntegrityMismatch = "PKG_ASSET_INTEGRITY_MISMATCH";
    public const string PackageDuplicateEntry = "PKG_DUPLICATE_ENTRY";
    public const string PackageFontEmbeddingDisallowed = "PKG_FONT_EMBEDDING_DISALLOWED";
    public const string PackageIoError = "PKG_IO_ERROR";

    // Autosave & recovery
    public const string RecoveryIoError = "REC_IO_ERROR";
    public const string RecoveryInvalidMetadata = "REC_INVALID_METADATA";
    public const string RecoveryUnsupportedVersion = "REC_UNSUPPORTED_VERSION";
    public const string RecoverySnapshotNotFound = "REC_SNAPSHOT_NOT_FOUND";
    public const string RecoveryCorruptSnapshot = "REC_CORRUPT_SNAPSHOT";
    public const string RecoveryStaleSnapshot = "REC_STALE_SNAPSHOT";

    // Resources, images, and export preflight
    public const string AssetUnsupportedImageFormat = "ASSET_UNSUPPORTED_IMAGE_FORMAT";
    public const string AssetImageLoadFailed = "ASSET_IMAGE_LOAD_FAILED";
    public const string FontVersionOrHashMismatch = "FONT_VERSION_OR_HASH_MISMATCH";
    public const string ExportBlockedMissingFont = "EXPORT_BLOCKED_MISSING_FONT";
    public const string ExportBlockedMissingAsset = "EXPORT_BLOCKED_MISSING_ASSET";
    public const string ExportBlockedForbiddenFont = "EXPORT_BLOCKED_FORBIDDEN_FONT";
    public const string ExportCanceled = "EXPORT_CANCELED";
    public const string ExportIoError = "EXPORT_IO_ERROR";
    public const string ExportInvalidLayout = "EXPORT_INVALID_LAYOUT";

    // Playback interpretation & synthesis
    public const string PlaybackUnsupportedSign = "PLAYBACK_UNSUPPORTED_SIGN";
    public const string PlaybackUnsupportedProfile = "PLAYBACK_UNSUPPORTED_PROFILE";
    public const string PlaybackSimplifiedScaleFallback = "PLAYBACK_SIMPLIFIED_SCALE_FALLBACK";
    public const string PlaybackMartyriaMismatch = "PLAYBACK_MARTYRIA_MISMATCH";
    public const string PlaybackInvalidPitch = "PLAYBACK_INVALID_PITCH";
    public const string PlaybackInvalidOptions = "PLAYBACK_INVALID_OPTIONS";
    public const string PlaybackInvalidDuration = "PLAYBACK_INVALID_DURATION";
    public const string PlaybackInvalidVolume = "PLAYBACK_INVALID_VOLUME";
    public const string PlaybackInvalidEnvelope = "PLAYBACK_INVALID_ENVELOPE";
    public const string PlaybackSourceNodeNotFound = "PLAYBACK_SOURCE_NODE_NOT_FOUND";

    // Audio output
    public const string AudioInvalidConfig = "AUDIO_INVALID_CONFIG";
    public const string AudioDeviceUnavailable = "AUDIO_DEVICE_UNAVAILABLE";
    public const string AudioDeviceLost = "AUDIO_DEVICE_LOST";
    public const string AudioOutputDisposed = "AUDIO_OUTPUT_DISPOSED";
    public const string AudioOutputFailed = "AUDIO_OUTPUT_FAILED";

    // PDF import & rasterization
    public const string PdfFileNotFound = "PDF_FILE_NOT_FOUND";
    public const string PdfAccessDenied = "PDF_ACCESS_DENIED";
    public const string PdfInvalidFormat = "PDF_INVALID_FORMAT";
    public const string PdfPasswordProtected = "PDF_PASSWORD_PROTECTED";
    public const string PdfUnsupportedSecurity = "PDF_UNSUPPORTED_SECURITY";
    public const string PdfPageOutOfRange = "PDF_PAGE_OUT_OF_RANGE";
    public const string PdfInvalidRenderOptions = "PDF_INVALID_RENDER_OPTIONS";
    public const string PdfRenderCanceled = "PDF_RENDER_CANCELED";
    public const string PdfRasterizationFailed = "PDF_RASTERIZATION_FAILED";

    // Source image intake & clipboard preview
    public const string ImageFileNotFound = "IMAGE_FILE_NOT_FOUND";
    public const string ImageAccessDenied = "IMAGE_ACCESS_DENIED";
    public const string ImageUnsupportedFormat = "IMAGE_UNSUPPORTED_FORMAT";
    public const string ImageDecodeFailed = "IMAGE_DECODE_FAILED";
    public const string ImageTooLarge = "IMAGE_TOO_LARGE";
    public const string ImageClipboardEmpty = "IMAGE_CLIPBOARD_EMPTY";
    public const string ImageClipboardUnavailable = "IMAGE_CLIPBOARD_UNAVAILABLE";

    // Source selection & coordinate mapping
    public const string SelectionEmpty = "SEL_EMPTY";
    public const string SelectionOutOfBounds = "SEL_OUT_OF_BOUNDS";
    public const string SelectionInvalidGeometry = "SEL_INVALID_GEOMETRY";

    // Source crop preparation & photo correction
    public const string CropInvalidParameters = "CROP_INVALID_PARAMETERS";
    public const string CropInvalidPerspective = "CROP_INVALID_PERSPECTIVE";
    public const string CropPreparationFailed = "CROP_PREPARATION_FAILED";

    // Transcription request & bookmark capture
    public const string TranscriptionSessionUnavailable = "TRANSCRIPTION_SESSION_UNAVAILABLE";
    public const string TranscriptionBookmarkUnresolved = "TRANSCRIPTION_BOOKMARK_UNRESOLVED";

    // Recognition corpus & protocol (S11.1)
    public const string CorpusInvalidManifest = "CORPUS_INVALID_MANIFEST";
    public const string CorpusDuplicateSourceId = "CORPUS_DUPLICATE_SOURCE_ID";
    public const string CorpusDuplicateRegionId = "CORPUS_DUPLICATE_REGION_ID";
    public const string CorpusUnknownSourceRef = "CORPUS_UNKNOWN_SOURCE_REF";
    public const string CorpusRegionSplitMismatch = "CORPUS_REGION_SPLIT_MISMATCH";
    public const string CorpusSourceSplitLeak = "CORPUS_SOURCE_SPLIT_LEAK";
    public const string CorpusPageSplitLeak = "CORPUS_PAGE_SPLIT_LEAK";
    public const string CorpusDuplicateAcrossSplits = "CORPUS_DUPLICATE_ACROSS_SPLITS";
    public const string CorpusNearDuplicateAcrossSplits = "CORPUS_NEAR_DUPLICATE_ACROSS_SPLITS";
    public const string CorpusUnlabeledDuplicate = "CORPUS_UNLABELED_DUPLICATE";
    public const string CorpusInvalidDuplicateRef = "CORPUS_INVALID_DUPLICATE_REF";
    public const string CorpusOriginMismatch = "CORPUS_ORIGIN_MISMATCH";
    public const string CorpusEligibilityEscalation = "CORPUS_ELIGIBILITY_ESCALATION";
    public const string CorpusEligibilityOriginMismatch = "CORPUS_ELIGIBILITY_ORIGIN_MISMATCH";
    public const string CorpusMissingTransferAuthorization = "CORPUS_MISSING_TRANSFER_AUTHORIZATION";
    public const string CorpusUnauthorizedOnlineExposure = "CORPUS_UNAUTHORIZED_ONLINE_EXPOSURE";
    public const string CorpusFrozenSplitContaminated = "CORPUS_FROZEN_SPLIT_CONTAMINATED";
    public const string CorpusBlindSplitContaminated = "CORPUS_BLIND_SPLIT_CONTAMINATED";
    public const string CorpusUnseenFontLeak = "CORPUS_UNSEEN_FONT_LEAK";
    public const string CorpusMissingAssetFile = "CORPUS_MISSING_ASSET_FILE";
    public const string CorpusAssetHashMismatch = "CORPUS_ASSET_HASH_MISMATCH";
    public const string CorpusBelowTargetSize = "CORPUS_BELOW_TARGET_SIZE";
    public const string CorpusMissingRealSources = "CORPUS_MISSING_REAL_SOURCES";
    public const string CorpusSyntheticInTestSplit = "CORPUS_SYNTHETIC_IN_TEST_SPLIT";
    public const string CorpusInsufficientFontDiversity = "CORPUS_INSUFFICIENT_FONT_DIVERSITY";
    public const string CorpusNoS14ReservedSources = "CORPUS_NO_S14_RESERVED_SOURCES";
    public const string CorpusMissingGroundTruthFile = "CORPUS_MISSING_GROUND_TRUTH_FILE";

    // Recognition ground truth & review (S11.2)
    public const string GroundTruthInvalidJson = "GT_INVALID_JSON";
    public const string GroundTruthUnsupportedVersion = "GT_UNSUPPORTED_VERSION";
    public const string GroundTruthMissingRequiredField = "GT_MISSING_REQUIRED_FIELD";
    public const string GroundTruthInvalidFieldValue = "GT_INVALID_FIELD_VALUE";
    public const string GroundTruthMissingBoundingBox = "GT_MISSING_BOUNDING_BOX";
    public const string GroundTruthBoundsOutOfImage = "GT_BOUNDS_OUT_OF_IMAGE";
    public const string GroundTruthUnnormalizedLyrics = "GT_UNNORMALIZED_LYRICS";
    public const string GroundTruthUnreviewedReference = "GT_UNREVIEWED_REFERENCE";
    public const string GroundTruthIncompleteReview = "GT_INCOMPLETE_REVIEW";
    public const string GroundTruthUnresolvedDisagreement = "GT_UNRESOLVED_DISAGREEMENT";
    public const string GroundTruthReviewCountMismatch = "GT_REVIEW_COUNT_MISMATCH";
    public const string GroundTruthManifestMismatch = "GT_MANIFEST_MISMATCH";
    public const string GroundTruthUnknownRegionRef = "GT_UNKNOWN_REGION_REF";

    // Online transcription & baseline execution (S11.3)
    public const string TranscriptionNotEligibleOnline = "TRANSCRIPTION_NOT_ELIGIBLE_ONLINE";
    public const string TranscriptionMissingAuthorization = "TRANSCRIPTION_MISSING_AUTHORIZATION";
    public const string TranscriptionMissingCredentials = "TRANSCRIPTION_MISSING_CREDENTIALS";
    public const string TranscriptionBudgetExceeded = "TRANSCRIPTION_BUDGET_EXCEEDED";
    public const string TranscriptionInvalidConfig = "TRANSCRIPTION_INVALID_CONFIG";
    public const string TranscriptionTimeout = "TRANSCRIPTION_TIMEOUT";
    public const string TranscriptionCancelled = "TRANSCRIPTION_CANCELLED";
    public const string TranscriptionHttpError = "TRANSCRIPTION_HTTP_ERROR";
    public const string TranscriptionRateLimited = "TRANSCRIPTION_RATE_LIMITED";
    public const string TranscriptionTransportError = "TRANSCRIPTION_TRANSPORT_ERROR";
    public const string TranscriptionBlockedBySafety = "TRANSCRIPTION_BLOCKED_BY_SAFETY";
    public const string TranscriptionResponseTruncated = "TRANSCRIPTION_RESPONSE_TRUNCATED";
    public const string TranscriptionInvalidStructuredOutput = "TRANSCRIPTION_INVALID_STRUCTURED_OUTPUT";
    public const string TranscriptionRequestMetadataMismatch = "TRANSCRIPTION_REQUEST_METADATA_MISMATCH";

    // Recognition baseline run manifest (S11.3)
    public const string BaselineRunInvalidJson = "BASELINE_RUN_INVALID_JSON";
    public const string BaselineRunUnsupportedVersion = "BASELINE_RUN_UNSUPPORTED_VERSION";
    public const string BaselineRunMissingRequiredField = "BASELINE_RUN_MISSING_REQUIRED_FIELD";
    public const string BaselineRunInvalidFieldValue = "BASELINE_RUN_INVALID_FIELD_VALUE";

    // Specialized local recognition pipeline & experiment report (S11.4)
    public const string SpecializedPipelineFailed = "SPECIALIZED_PIPELINE_FAILED";
    public const string SpecializedImageDecodeFailed = "SPECIALIZED_IMAGE_DECODE_FAILED";
    public const string SpecializedLowConfidenceUnknown = "SPECIALIZED_LOW_CONFIDENCE_UNKNOWN";
    public const string SpecializedExperimentInvalidJson = "SPEC_EXP_INVALID_JSON";
    public const string SpecializedExperimentUnsupportedVersion = "SPEC_EXP_UNSUPPORTED_VERSION";

    // Recognition provider comparison report (S11.5)
    public const string ComparisonReportInvalidJson = "COMP_REPORT_INVALID_JSON";
    public const string ComparisonReportUnsupportedVersion = "COMP_REPORT_UNSUPPORTED_VERSION";
    public const string ComparisonNonComparableSplit = "COMP_NON_COMPARABLE_SPLIT";
    public const string ComparisonCorrectionLogInvalid = "COMP_CORRECTION_LOG_INVALID";

    // Recognition utility study & human timing gate (S11.6)
    public const string UtilityStudyInvalidJson = "UTILITY_STUDY_INVALID_JSON";
    public const string UtilityStudyUnsupportedVersion = "UTILITY_STUDY_UNSUPPORTED_VERSION";
    public const string UtilityOrderNotAlternating = "UTILITY_ORDER_NOT_ALTERNATING";
    public const string UtilityOrderUnbalanced = "UTILITY_ORDER_UNBALANCED";
    public const string UtilityPairIncomplete = "UTILITY_PAIR_INCOMPLETE";
    public const string UtilityQualityDegraded = "UTILITY_QUALITY_DEGRADED";
    public const string UtilityInvalidMeasurement = "UTILITY_INVALID_MEASUREMENT";
    public const string UtilityWorkspaceImportFailed = "UTILITY_WORKSPACE_IMPORT_FAILED";
}
