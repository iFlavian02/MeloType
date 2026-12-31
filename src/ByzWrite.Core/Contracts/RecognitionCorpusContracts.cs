using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum CorpusSplit
{
    Dev = 0,
    Validation = 1,
    Test = 2,
    FrozenFinalS14 = 3,
    Quarantined = 4,
}

public enum CorpusOriginKind
{
    RealAuthorScore = 0,
    RealPublishedScore = 1,
    SyntheticGenerated = 2,
}

public enum CorpusSourceIntakeStatus
{
    Materialized = 0,
    ReservedPendingAuthorAsset = 1,
    ReservedPendingGeneration = 2,
}

public enum CorpusModality
{
    PdfDigital = 0,
    PdfScanned = 1,
    Photo = 2,
    ClipboardSnippet = 3,
    SyntheticRender = 4,
}

public enum CorpusDuplicateStatus
{
    Unique = 0,
    ExactDuplicate = 1,
    NearDuplicate = 2,
}

public enum CorpusNotationCategory
{
    SimpleNeumes = 0,
    CompoundNeumes = 1,
    LyricsRo = 2,
    LyricsElPolytonic = 3,
    Ison = 4,
    Martyria = 5,
    Fthora = 6,
    MixedTextAndMusic = 7,
    RedRubric = 8,
    ReferenceChart = 9,
}

public sealed record CorpusProtocolPolicy(
    int TargetMinRegions,
    int TargetMaxRegions,
    int MinSourcesForUnseenFontHoldout,
    int MinReservedSourcesForS14,
    bool RequireSourceIsolation,
    bool RequirePageIsolation,
    bool DisallowSyntheticInFrozenFinal,
    bool RequireTransferAuthorizationForPublishedOnline,
    string AdrReference)
{
    public static CorpusProtocolPolicy Default { get; } = new(
        TargetMinRegions: 100,
        TargetMaxRegions: 200,
        MinSourcesForUnseenFontHoldout: 2,
        MinReservedSourcesForS14: 2,
        RequireSourceIsolation: true,
        RequirePageIsolation: true,
        DisallowSyntheticInFrozenFinal: true,
        RequireTransferAuthorizationForPublishedOnline: true,
        AdrReference: "ADR-004");
}

public sealed record CorpusSourceProvenance(
    string ProvenanceSummary,
    string Owner,
    string? LicenseOrPermission = null,
    string? TransferAuthorizationRef = null,
    string? CapturedBy = null,
    string? FixtureReferenceId = null);

public sealed record CorpusSourceRecord(
    string SourceId,
    string DisplayName,
    CorpusSplit Split,
    CorpusOriginKind OriginKind,
    CorpusSourceIntakeStatus IntakeStatus,
    OnlineTransferEligibility DefaultOnlineEligibility,
    string MusicFontFamily,
    string TextFontFamily,
    bool UnseenFontHoldout,
    bool IsReservedForS14FrozenFinal,
    CorpusSourceProvenance Provenance,
    string? SourceDocumentSha256 = null,
    string? SyntheticGeneratorId = null,
    string? Notes = null)
{
    public bool IsSynthetic => OriginKind == CorpusOriginKind.SyntheticGenerated;
}

public sealed record CorpusRegionRecord
{
    public CorpusRegionRecord(
        string regionId,
        string sourceId,
        int pageIndex,
        CorpusSplit split,
        CorpusModality modality,
        CorpusOriginKind originKind,
        OnlineTransferEligibility onlineEligibility,
        string assetRelativePath,
        string contentSha256,
        int cropPixelWidth,
        int cropPixelHeight,
        ImmutableArray<string> languages,
        ImmutableArray<CorpusNotationCategory> categories,
        CorpusDuplicateStatus duplicateStatus = CorpusDuplicateStatus.Unique,
        string? duplicateOfRegionId = null,
        string? duplicateGroupId = null,
        string? perceptualHash = null,
        bool usedInTuningOrProbe = false,
        bool exposedToOnlineProvider = false,
        string? groundTruthRelativePath = null,
        string? onlineEligibilityJustification = null,
        string? notes = null)
    {
        RegionId = regionId;
        SourceId = sourceId;
        PageIndex = pageIndex;
        Split = split;
        Modality = modality;
        OriginKind = originKind;
        OnlineEligibility = onlineEligibility;
        AssetRelativePath = assetRelativePath;
        ContentSha256 = contentSha256;
        CropPixelWidth = cropPixelWidth;
        CropPixelHeight = cropPixelHeight;
        Languages = ImmutableArrayEquality.Normalize(languages);
        Categories = ImmutableArrayEquality.Normalize(categories);
        DuplicateStatus = duplicateStatus;
        DuplicateOfRegionId = duplicateOfRegionId;
        DuplicateGroupId = duplicateGroupId;
        PerceptualHash = perceptualHash;
        UsedInTuningOrProbe = usedInTuningOrProbe;
        ExposedToOnlineProvider = exposedToOnlineProvider;
        GroundTruthRelativePath = groundTruthRelativePath;
        OnlineEligibilityJustification = onlineEligibilityJustification;
        Notes = notes;
    }

    public string RegionId { get; init; }

    public string SourceId { get; init; }

    public int PageIndex { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public CorpusOriginKind OriginKind { get; init; }

    public OnlineTransferEligibility OnlineEligibility { get; init; }

    public string AssetRelativePath { get; init; }

    public string ContentSha256 { get; init; }

    public int CropPixelWidth { get; init; }

    public int CropPixelHeight { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public ImmutableArray<CorpusNotationCategory> Categories { get; init; }

    public CorpusDuplicateStatus DuplicateStatus { get; init; }

    public string? DuplicateOfRegionId { get; init; }

    public string? DuplicateGroupId { get; init; }

    public string? PerceptualHash { get; init; }

    public bool UsedInTuningOrProbe { get; init; }

    public bool ExposedToOnlineProvider { get; init; }

    public string? GroundTruthRelativePath { get; init; }

    public string? OnlineEligibilityJustification { get; init; }

    public string? Notes { get; init; }

    public bool IsSynthetic => OriginKind == CorpusOriginKind.SyntheticGenerated;

    public bool Equals(CorpusRegionRecord? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(RegionId, other.RegionId, StringComparison.Ordinal)
            && string.Equals(SourceId, other.SourceId, StringComparison.Ordinal)
            && PageIndex == other.PageIndex
            && Split == other.Split
            && Modality == other.Modality
            && OriginKind == other.OriginKind
            && OnlineEligibility == other.OnlineEligibility
            && string.Equals(AssetRelativePath, other.AssetRelativePath, StringComparison.Ordinal)
            && string.Equals(ContentSha256, other.ContentSha256, StringComparison.Ordinal)
            && CropPixelWidth == other.CropPixelWidth
            && CropPixelHeight == other.CropPixelHeight
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && ImmutableArrayEquality.SequenceEqual(Categories, other.Categories)
            && DuplicateStatus == other.DuplicateStatus
            && string.Equals(DuplicateOfRegionId, other.DuplicateOfRegionId, StringComparison.Ordinal)
            && string.Equals(DuplicateGroupId, other.DuplicateGroupId, StringComparison.Ordinal)
            && string.Equals(PerceptualHash, other.PerceptualHash, StringComparison.Ordinal)
            && UsedInTuningOrProbe == other.UsedInTuningOrProbe
            && ExposedToOnlineProvider == other.ExposedToOnlineProvider
            && string.Equals(GroundTruthRelativePath, other.GroundTruthRelativePath, StringComparison.Ordinal)
            && string.Equals(OnlineEligibilityJustification, other.OnlineEligibilityJustification, StringComparison.Ordinal)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(RegionId, StringComparer.Ordinal);
        hash.Add(SourceId, StringComparer.Ordinal);
        hash.Add(PageIndex);
        hash.Add(Split);
        hash.Add(Modality);
        hash.Add(OriginKind);
        hash.Add(OnlineEligibility);
        hash.Add(AssetRelativePath, StringComparer.Ordinal);
        hash.Add(ContentSha256, StringComparer.Ordinal);
        hash.Add(CropPixelWidth);
        hash.Add(CropPixelHeight);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(ImmutableArrayEquality.GetHashCode(Categories));
        hash.Add(DuplicateStatus);
        hash.Add(DuplicateOfRegionId, StringComparer.Ordinal);
        hash.Add(DuplicateGroupId, StringComparer.Ordinal);
        hash.Add(PerceptualHash, StringComparer.Ordinal);
        hash.Add(UsedInTuningOrProbe);
        hash.Add(ExposedToOnlineProvider);
        hash.Add(GroundTruthRelativePath, StringComparer.Ordinal);
        hash.Add(OnlineEligibilityJustification, StringComparer.Ordinal);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record RecognitionCorpusManifest
{
    public RecognitionCorpusManifest(
        string schemaVersion,
        string corpusId,
        string corpusVersion,
        string notationCatalogVersion,
        CorpusProtocolPolicy protocol,
        ImmutableArray<CorpusSourceRecord> sources,
        ImmutableArray<CorpusRegionRecord> regions,
        string? notes = null)
    {
        SchemaVersion = schemaVersion;
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        NotationCatalogVersion = notationCatalogVersion;
        Protocol = protocol;
        Sources = ImmutableArrayEquality.Normalize(sources);
        Regions = ImmutableArrayEquality.Normalize(regions);
        Notes = notes;
    }

    public string SchemaVersion { get; init; }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string NotationCatalogVersion { get; init; }

    public CorpusProtocolPolicy Protocol { get; init; }

    public ImmutableArray<CorpusSourceRecord> Sources { get; init; }

    public ImmutableArray<CorpusRegionRecord> Regions { get; init; }

    public string? Notes { get; init; }

    public bool Equals(RecognitionCorpusManifest? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
            && string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && Equals(Protocol, other.Protocol)
            && ImmutableArrayEquality.SequenceEqual(Sources, other.Sources)
            && ImmutableArrayEquality.SequenceEqual(Regions, other.Regions)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(Protocol);
        hash.Add(ImmutableArrayEquality.GetHashCode(Sources));
        hash.Add(ImmutableArrayEquality.GetHashCode(Regions));
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record CorpusCountBreakdown(
    string Key,
    int SourceCount,
    int RegionCount,
    int RealRegionCount,
    int SyntheticRegionCount,
    int OnlineEligibleRegionCount,
    int LocalOnlyRegionCount);

public sealed record CorpusFontSplitSummary
{
    public CorpusFontSplitSummary(
        string musicFontFamily,
        ImmutableArray<CorpusSplit> splits,
        int sourceCount,
        int regionCount,
        bool appearsInDev,
        bool markedUnseenHoldout)
    {
        MusicFontFamily = musicFontFamily;
        Splits = ImmutableArrayEquality.Normalize(splits);
        SourceCount = sourceCount;
        RegionCount = regionCount;
        AppearsInDev = appearsInDev;
        MarkedUnseenHoldout = markedUnseenHoldout;
    }

    public string MusicFontFamily { get; init; }

    public ImmutableArray<CorpusSplit> Splits { get; init; }

    public int SourceCount { get; init; }

    public int RegionCount { get; init; }

    public bool AppearsInDev { get; init; }

    public bool MarkedUnseenHoldout { get; init; }

    public bool Equals(CorpusFontSplitSummary? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(MusicFontFamily, other.MusicFontFamily, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Splits, other.Splits)
            && SourceCount == other.SourceCount
            && RegionCount == other.RegionCount
            && AppearsInDev == other.AppearsInDev
            && MarkedUnseenHoldout == other.MarkedUnseenHoldout;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(MusicFontFamily, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Splits));
        hash.Add(SourceCount);
        hash.Add(RegionCount);
        hash.Add(AppearsInDev);
        hash.Add(MarkedUnseenHoldout);
        return hash.ToHashCode();
    }
}

public sealed record CorpusAuditSummary
{
    public CorpusAuditSummary(
        int totalSources,
        int materializedSources,
        int reservedSources,
        int totalRegions,
        int nonQuarantinedRegions,
        int realNonQuarantinedRegions,
        int syntheticNonQuarantinedRegions,
        int onlineEligibleRegions,
        int localOnlyRegions,
        int exactDuplicateRegions,
        int nearDuplicateRegions,
        int reservedS14Sources,
        int unseenFontHoldoutSources,
        int distinctMaterializedMusicFonts,
        int targetMinRegions,
        int targetMaxRegions,
        int errorCount,
        int warningCount,
        ImmutableArray<CorpusCountBreakdown> bySplit,
        ImmutableArray<CorpusCountBreakdown> byModality,
        ImmutableArray<CorpusCountBreakdown> byLanguage,
        ImmutableArray<CorpusCountBreakdown> byCategory,
        ImmutableArray<CorpusFontSplitSummary> byMusicFont,
        ImmutableArray<string> limitations)
    {
        TotalSources = totalSources;
        MaterializedSources = materializedSources;
        ReservedSources = reservedSources;
        TotalRegions = totalRegions;
        NonQuarantinedRegions = nonQuarantinedRegions;
        RealNonQuarantinedRegions = realNonQuarantinedRegions;
        SyntheticNonQuarantinedRegions = syntheticNonQuarantinedRegions;
        OnlineEligibleRegions = onlineEligibleRegions;
        LocalOnlyRegions = localOnlyRegions;
        ExactDuplicateRegions = exactDuplicateRegions;
        NearDuplicateRegions = nearDuplicateRegions;
        ReservedS14Sources = reservedS14Sources;
        UnseenFontHoldoutSources = unseenFontHoldoutSources;
        DistinctMaterializedMusicFonts = distinctMaterializedMusicFonts;
        TargetMinRegions = targetMinRegions;
        TargetMaxRegions = targetMaxRegions;
        ErrorCount = errorCount;
        WarningCount = warningCount;
        BySplit = ImmutableArrayEquality.Normalize(bySplit);
        ByModality = ImmutableArrayEquality.Normalize(byModality);
        ByLanguage = ImmutableArrayEquality.Normalize(byLanguage);
        ByCategory = ImmutableArrayEquality.Normalize(byCategory);
        ByMusicFont = ImmutableArrayEquality.Normalize(byMusicFont);
        Limitations = ImmutableArrayEquality.Normalize(limitations);
    }

    public int TotalSources { get; init; }

    public int MaterializedSources { get; init; }

    public int ReservedSources { get; init; }

    public int TotalRegions { get; init; }

    public int NonQuarantinedRegions { get; init; }

    public int RealNonQuarantinedRegions { get; init; }

    public int SyntheticNonQuarantinedRegions { get; init; }

    public int OnlineEligibleRegions { get; init; }

    public int LocalOnlyRegions { get; init; }

    public int ExactDuplicateRegions { get; init; }

    public int NearDuplicateRegions { get; init; }

    public int ReservedS14Sources { get; init; }

    public int UnseenFontHoldoutSources { get; init; }

    public int DistinctMaterializedMusicFonts { get; init; }

    public int TargetMinRegions { get; init; }

    public int TargetMaxRegions { get; init; }

    public int ErrorCount { get; init; }

    public int WarningCount { get; init; }

    public ImmutableArray<CorpusCountBreakdown> BySplit { get; init; }

    public ImmutableArray<CorpusCountBreakdown> ByModality { get; init; }

    public ImmutableArray<CorpusCountBreakdown> ByLanguage { get; init; }

    public ImmutableArray<CorpusCountBreakdown> ByCategory { get; init; }

    public ImmutableArray<CorpusFontSplitSummary> ByMusicFont { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public bool Equals(CorpusAuditSummary? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return TotalSources == other.TotalSources
            && MaterializedSources == other.MaterializedSources
            && ReservedSources == other.ReservedSources
            && TotalRegions == other.TotalRegions
            && NonQuarantinedRegions == other.NonQuarantinedRegions
            && RealNonQuarantinedRegions == other.RealNonQuarantinedRegions
            && SyntheticNonQuarantinedRegions == other.SyntheticNonQuarantinedRegions
            && OnlineEligibleRegions == other.OnlineEligibleRegions
            && LocalOnlyRegions == other.LocalOnlyRegions
            && ExactDuplicateRegions == other.ExactDuplicateRegions
            && NearDuplicateRegions == other.NearDuplicateRegions
            && ReservedS14Sources == other.ReservedS14Sources
            && UnseenFontHoldoutSources == other.UnseenFontHoldoutSources
            && DistinctMaterializedMusicFonts == other.DistinctMaterializedMusicFonts
            && TargetMinRegions == other.TargetMinRegions
            && TargetMaxRegions == other.TargetMaxRegions
            && ErrorCount == other.ErrorCount
            && WarningCount == other.WarningCount
            && ImmutableArrayEquality.SequenceEqual(BySplit, other.BySplit)
            && ImmutableArrayEquality.SequenceEqual(ByModality, other.ByModality)
            && ImmutableArrayEquality.SequenceEqual(ByLanguage, other.ByLanguage)
            && ImmutableArrayEquality.SequenceEqual(ByCategory, other.ByCategory)
            && ImmutableArrayEquality.SequenceEqual(ByMusicFont, other.ByMusicFont)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(TotalSources);
        hash.Add(MaterializedSources);
        hash.Add(ReservedSources);
        hash.Add(TotalRegions);
        hash.Add(NonQuarantinedRegions);
        hash.Add(RealNonQuarantinedRegions);
        hash.Add(SyntheticNonQuarantinedRegions);
        hash.Add(OnlineEligibleRegions);
        hash.Add(LocalOnlyRegions);
        hash.Add(ExactDuplicateRegions);
        hash.Add(NearDuplicateRegions);
        hash.Add(ReservedS14Sources);
        hash.Add(UnseenFontHoldoutSources);
        hash.Add(DistinctMaterializedMusicFonts);
        hash.Add(TargetMinRegions);
        hash.Add(TargetMaxRegions);
        hash.Add(ErrorCount);
        hash.Add(WarningCount);
        hash.Add(ImmutableArrayEquality.GetHashCode(BySplit));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByModality));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByLanguage));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByCategory));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByMusicFont));
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        return hash.ToHashCode();
    }
}

public sealed record CorpusAuditReport
{
    public CorpusAuditReport(
        string corpusId,
        string corpusVersion,
        string schemaVersion,
        bool passed,
        CorpusAuditSummary summary,
        ImmutableArray<Diagnostic> diagnostics)
    {
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        SchemaVersion = schemaVersion;
        Passed = passed;
        Summary = summary;
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string SchemaVersion { get; init; }

    public bool Passed { get; init; }

    public CorpusAuditSummary Summary { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(CorpusAuditReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(CorpusId, other.CorpusId, StringComparison.Ordinal)
            && string.Equals(CorpusVersion, other.CorpusVersion, StringComparison.Ordinal)
            && string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
            && Passed == other.Passed
            && Equals(Summary, other.Summary)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CorpusId, StringComparer.Ordinal);
        hash.Add(CorpusVersion, StringComparer.Ordinal);
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(Passed);
        hash.Add(Summary);
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
