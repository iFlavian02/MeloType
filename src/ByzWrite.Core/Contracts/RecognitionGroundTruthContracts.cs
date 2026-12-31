using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public enum GroundTruthCoordinateSystem
{
    ImagePixelsTopLeft = 0,
}

public enum GroundTruthAuxiliaryKind
{
    Lyrics = 0,
    IsonIndicator = 1,
    InlineFreeText = 2,
    Rubric = 3,
}

public enum GroundTruthReviewStatus
{
    DraftUnreviewed = 0,
    ReviewedApproved = 1,
    NeedsReconciliation = 2,
}

public enum GroundTruthDisagreementCategory
{
    SymbolBase = 0,
    ComponentAttachment = 1,
    ReadingOrder = 2,
    LyricsText = 3,
    LyricsDiacritic = 4,
    Ison = 5,
    Martyria = 6,
    Fthora = 7,
    BoundingBox = 8,
    UnknownRegion = 9,
    InlineFreeText = 10,
}

public enum GroundTruthReviewDisposition
{
    Corrected = 0,
    KeptOriginal = 1,
    DeferredOpen = 2,
}

public sealed record GroundTruthAuxiliaryBound(
    GroundTruthAuxiliaryKind Kind,
    int LineIndex,
    int? OrderIndex,
    BoundingBox Bounds,
    string? Text = null,
    string? Language = null);

public sealed record GroundTruthReviewCorrection(
    string CorrectionId,
    GroundTruthDisagreementCategory Category,
    GroundTruthReviewDisposition Disposition,
    int? LineIndex,
    int? OrderIndex,
    string InitialSummary,
    string ResolvedSummary,
    string Rationale);

public sealed record GroundTruthReviewRecord
{
    public GroundTruthReviewRecord(
        GroundTruthReviewStatus status,
        string draftAuthor,
        string? reviewer = null,
        string? reviewedUtc = null,
        string? reviewMethod = null,
        int disagreementCount = 0,
        int correctionCount = 0,
        ImmutableArray<GroundTruthReviewCorrection> corrections = default,
        string? notes = null)
    {
        Status = status;
        DraftAuthor = draftAuthor;
        Reviewer = reviewer;
        ReviewedUtc = reviewedUtc;
        ReviewMethod = reviewMethod;
        DisagreementCount = disagreementCount;
        CorrectionCount = correctionCount;
        Corrections = ImmutableArrayEquality.Normalize(corrections);
        Notes = notes;
    }

    public GroundTruthReviewStatus Status { get; init; }

    public string DraftAuthor { get; init; }

    public string? Reviewer { get; init; }

    public string? ReviewedUtc { get; init; }

    public string? ReviewMethod { get; init; }

    public int DisagreementCount { get; init; }

    public int CorrectionCount { get; init; }

    public ImmutableArray<GroundTruthReviewCorrection> Corrections { get; init; }

    public string? Notes { get; init; }

    public bool Equals(GroundTruthReviewRecord? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Status == other.Status
            && string.Equals(DraftAuthor, other.DraftAuthor, StringComparison.Ordinal)
            && string.Equals(Reviewer, other.Reviewer, StringComparison.Ordinal)
            && string.Equals(ReviewedUtc, other.ReviewedUtc, StringComparison.Ordinal)
            && string.Equals(ReviewMethod, other.ReviewMethod, StringComparison.Ordinal)
            && DisagreementCount == other.DisagreementCount
            && CorrectionCount == other.CorrectionCount
            && ImmutableArrayEquality.SequenceEqual(Corrections, other.Corrections)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Status);
        hash.Add(DraftAuthor, StringComparer.Ordinal);
        hash.Add(Reviewer, StringComparer.Ordinal);
        hash.Add(ReviewedUtc, StringComparer.Ordinal);
        hash.Add(ReviewMethod, StringComparer.Ordinal);
        hash.Add(DisagreementCount);
        hash.Add(CorrectionCount);
        hash.Add(ImmutableArrayEquality.GetHashCode(Corrections));
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record RecognitionGroundTruthRecord
{
    public RecognitionGroundTruthRecord(
        string schemaVersion,
        string groundTruthId,
        string regionId,
        string sourceId,
        CorpusSplit split,
        CorpusModality modality,
        CorpusOriginKind originKind,
        OnlineTransferEligibility onlineEligibility,
        string imageSha256,
        int imageWidthPx,
        int imageHeightPx,
        GroundTruthCoordinateSystem coordinateSystem,
        string textNormalizationPolicyVersion,
        ImmutableArray<string> languages,
        TranscriptionProposal referenceProposal,
        ImmutableArray<GroundTruthAuxiliaryBound> auxiliaryBounds,
        GroundTruthReviewRecord review,
        string? notes = null)
    {
        SchemaVersion = schemaVersion;
        GroundTruthId = groundTruthId;
        RegionId = regionId;
        SourceId = sourceId;
        Split = split;
        Modality = modality;
        OriginKind = originKind;
        OnlineEligibility = onlineEligibility;
        ImageSha256 = imageSha256;
        ImageWidthPx = imageWidthPx;
        ImageHeightPx = imageHeightPx;
        CoordinateSystem = coordinateSystem;
        TextNormalizationPolicyVersion = textNormalizationPolicyVersion;
        Languages = ImmutableArrayEquality.Normalize(languages);
        ReferenceProposal = referenceProposal;
        AuxiliaryBounds = ImmutableArrayEquality.Normalize(auxiliaryBounds);
        Review = review;
        Notes = notes;
    }

    public string SchemaVersion { get; init; }

    public string GroundTruthId { get; init; }

    public string RegionId { get; init; }

    public string SourceId { get; init; }

    public CorpusSplit Split { get; init; }

    public CorpusModality Modality { get; init; }

    public CorpusOriginKind OriginKind { get; init; }

    public OnlineTransferEligibility OnlineEligibility { get; init; }

    public string ImageSha256 { get; init; }

    public int ImageWidthPx { get; init; }

    public int ImageHeightPx { get; init; }

    public GroundTruthCoordinateSystem CoordinateSystem { get; init; }

    public string TextNormalizationPolicyVersion { get; init; }

    public ImmutableArray<string> Languages { get; init; }

    public TranscriptionProposal ReferenceProposal { get; init; }

    public ImmutableArray<GroundTruthAuxiliaryBound> AuxiliaryBounds { get; init; }

    public GroundTruthReviewRecord Review { get; init; }

    public string? Notes { get; init; }

    public bool Equals(RecognitionGroundTruthRecord? other)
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
            && string.Equals(GroundTruthId, other.GroundTruthId, StringComparison.Ordinal)
            && string.Equals(RegionId, other.RegionId, StringComparison.Ordinal)
            && string.Equals(SourceId, other.SourceId, StringComparison.Ordinal)
            && Split == other.Split
            && Modality == other.Modality
            && OriginKind == other.OriginKind
            && OnlineEligibility == other.OnlineEligibility
            && string.Equals(ImageSha256, other.ImageSha256, StringComparison.Ordinal)
            && ImageWidthPx == other.ImageWidthPx
            && ImageHeightPx == other.ImageHeightPx
            && CoordinateSystem == other.CoordinateSystem
            && string.Equals(TextNormalizationPolicyVersion, other.TextNormalizationPolicyVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Languages, other.Languages)
            && Equals(ReferenceProposal, other.ReferenceProposal)
            && ImmutableArrayEquality.SequenceEqual(AuxiliaryBounds, other.AuxiliaryBounds)
            && Equals(Review, other.Review)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(GroundTruthId, StringComparer.Ordinal);
        hash.Add(RegionId, StringComparer.Ordinal);
        hash.Add(SourceId, StringComparer.Ordinal);
        hash.Add(Split);
        hash.Add(Modality);
        hash.Add(OriginKind);
        hash.Add(OnlineEligibility);
        hash.Add(ImageSha256, StringComparer.Ordinal);
        hash.Add(ImageWidthPx);
        hash.Add(ImageHeightPx);
        hash.Add(CoordinateSystem);
        hash.Add(TextNormalizationPolicyVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Languages));
        hash.Add(ReferenceProposal);
        hash.Add(ImmutableArrayEquality.GetHashCode(AuxiliaryBounds));
        hash.Add(Review);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record GroundTruthRegionSummary(
    string RegionId,
    string SourceId,
    CorpusSplit Split,
    CorpusModality Modality,
    string LanguagesSummary,
    GroundTruthReviewStatus ReviewStatus,
    int ClusterCount,
    int ComponentCount,
    int FthoraCount,
    int MartyriaCount,
    int IsonChangeCount,
    int LyricCount,
    int AuxiliaryBoundCount,
    int UnknownCount,
    int DisagreementCount,
    int CorrectionCount,
    bool Passed);

public sealed record GroundTruthStratumSummary(
    string Key,
    int RegionCount,
    int ReviewedRegionCount,
    int ClusterCount,
    int ComponentCount,
    int FthoraCount,
    int MartyriaCount,
    int IsonChangeCount,
    int LyricCount,
    int DisagreementCount,
    int CorrectionCount);

public sealed record GroundTruthDisagreementSummary(
    string Category,
    int DisagreementCount,
    int CorrectedCount,
    int KeptOriginalCount,
    int DeferredOpenCount);

public sealed record GroundTruthAuditSummary
{
    public GroundTruthAuditSummary(
        int totalAnnotatedRegions,
        int reviewedApprovedRegions,
        int passedRegions,
        int totalClusters,
        int totalComponents,
        int totalFthoras,
        int totalMartyrias,
        int totalIsonChanges,
        int totalLyrics,
        int totalAuxiliaryBounds,
        int totalUnknowns,
        int totalDisagreements,
        int totalCorrections,
        int totalKeptOriginal,
        int totalDeferredOpen,
        int errorCount,
        int warningCount,
        ImmutableArray<GroundTruthStratumSummary> bySplit,
        ImmutableArray<GroundTruthStratumSummary> bySource,
        ImmutableArray<GroundTruthStratumSummary> byModality,
        ImmutableArray<GroundTruthStratumSummary> byLanguage,
        ImmutableArray<GroundTruthDisagreementSummary> byDisagreementCategory,
        ImmutableArray<GroundTruthRegionSummary> regions,
        ImmutableArray<string> limitations)
    {
        TotalAnnotatedRegions = totalAnnotatedRegions;
        ReviewedApprovedRegions = reviewedApprovedRegions;
        PassedRegions = passedRegions;
        TotalClusters = totalClusters;
        TotalComponents = totalComponents;
        TotalFthoras = totalFthoras;
        TotalMartyrias = totalMartyrias;
        TotalIsonChanges = totalIsonChanges;
        TotalLyrics = totalLyrics;
        TotalAuxiliaryBounds = totalAuxiliaryBounds;
        TotalUnknowns = totalUnknowns;
        TotalDisagreements = totalDisagreements;
        TotalCorrections = totalCorrections;
        TotalKeptOriginal = totalKeptOriginal;
        TotalDeferredOpen = totalDeferredOpen;
        ErrorCount = errorCount;
        WarningCount = warningCount;
        BySplit = ImmutableArrayEquality.Normalize(bySplit);
        BySource = ImmutableArrayEquality.Normalize(bySource);
        ByModality = ImmutableArrayEquality.Normalize(byModality);
        ByLanguage = ImmutableArrayEquality.Normalize(byLanguage);
        ByDisagreementCategory = ImmutableArrayEquality.Normalize(byDisagreementCategory);
        Regions = ImmutableArrayEquality.Normalize(regions);
        Limitations = ImmutableArrayEquality.Normalize(limitations);
    }

    public int TotalAnnotatedRegions { get; init; }

    public int ReviewedApprovedRegions { get; init; }

    public int PassedRegions { get; init; }

    public int TotalClusters { get; init; }

    public int TotalComponents { get; init; }

    public int TotalFthoras { get; init; }

    public int TotalMartyrias { get; init; }

    public int TotalIsonChanges { get; init; }

    public int TotalLyrics { get; init; }

    public int TotalAuxiliaryBounds { get; init; }

    public int TotalUnknowns { get; init; }

    public int TotalDisagreements { get; init; }

    public int TotalCorrections { get; init; }

    public int TotalKeptOriginal { get; init; }

    public int TotalDeferredOpen { get; init; }

    public int ErrorCount { get; init; }

    public int WarningCount { get; init; }

    public ImmutableArray<GroundTruthStratumSummary> BySplit { get; init; }

    public ImmutableArray<GroundTruthStratumSummary> BySource { get; init; }

    public ImmutableArray<GroundTruthStratumSummary> ByModality { get; init; }

    public ImmutableArray<GroundTruthStratumSummary> ByLanguage { get; init; }

    public ImmutableArray<GroundTruthDisagreementSummary> ByDisagreementCategory { get; init; }

    public ImmutableArray<GroundTruthRegionSummary> Regions { get; init; }

    public ImmutableArray<string> Limitations { get; init; }

    public bool Equals(GroundTruthAuditSummary? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return TotalAnnotatedRegions == other.TotalAnnotatedRegions
            && ReviewedApprovedRegions == other.ReviewedApprovedRegions
            && PassedRegions == other.PassedRegions
            && TotalClusters == other.TotalClusters
            && TotalComponents == other.TotalComponents
            && TotalFthoras == other.TotalFthoras
            && TotalMartyrias == other.TotalMartyrias
            && TotalIsonChanges == other.TotalIsonChanges
            && TotalLyrics == other.TotalLyrics
            && TotalAuxiliaryBounds == other.TotalAuxiliaryBounds
            && TotalUnknowns == other.TotalUnknowns
            && TotalDisagreements == other.TotalDisagreements
            && TotalCorrections == other.TotalCorrections
            && TotalKeptOriginal == other.TotalKeptOriginal
            && TotalDeferredOpen == other.TotalDeferredOpen
            && ErrorCount == other.ErrorCount
            && WarningCount == other.WarningCount
            && ImmutableArrayEquality.SequenceEqual(BySplit, other.BySplit)
            && ImmutableArrayEquality.SequenceEqual(BySource, other.BySource)
            && ImmutableArrayEquality.SequenceEqual(ByModality, other.ByModality)
            && ImmutableArrayEquality.SequenceEqual(ByLanguage, other.ByLanguage)
            && ImmutableArrayEquality.SequenceEqual(ByDisagreementCategory, other.ByDisagreementCategory)
            && ImmutableArrayEquality.SequenceEqual(Regions, other.Regions)
            && ImmutableArrayEquality.SequenceEqual(Limitations, other.Limitations);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(TotalAnnotatedRegions);
        hash.Add(ReviewedApprovedRegions);
        hash.Add(PassedRegions);
        hash.Add(TotalClusters);
        hash.Add(TotalComponents);
        hash.Add(TotalFthoras);
        hash.Add(TotalMartyrias);
        hash.Add(TotalIsonChanges);
        hash.Add(TotalLyrics);
        hash.Add(TotalAuxiliaryBounds);
        hash.Add(TotalUnknowns);
        hash.Add(TotalDisagreements);
        hash.Add(TotalCorrections);
        hash.Add(TotalKeptOriginal);
        hash.Add(TotalDeferredOpen);
        hash.Add(ErrorCount);
        hash.Add(WarningCount);
        hash.Add(ImmutableArrayEquality.GetHashCode(BySplit));
        hash.Add(ImmutableArrayEquality.GetHashCode(BySource));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByModality));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByLanguage));
        hash.Add(ImmutableArrayEquality.GetHashCode(ByDisagreementCategory));
        hash.Add(ImmutableArrayEquality.GetHashCode(Regions));
        hash.Add(ImmutableArrayEquality.GetHashCode(Limitations));
        return hash.ToHashCode();
    }
}

public sealed record GroundTruthAuditReport
{
    public GroundTruthAuditReport(
        string corpusId,
        string corpusVersion,
        string schemaVersion,
        string normalizationPolicyVersion,
        bool passed,
        GroundTruthAuditSummary summary,
        ImmutableArray<Diagnostic> diagnostics)
    {
        CorpusId = corpusId;
        CorpusVersion = corpusVersion;
        SchemaVersion = schemaVersion;
        NormalizationPolicyVersion = normalizationPolicyVersion;
        Passed = passed;
        Summary = summary;
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public string CorpusId { get; init; }

    public string CorpusVersion { get; init; }

    public string SchemaVersion { get; init; }

    public string NormalizationPolicyVersion { get; init; }

    public bool Passed { get; init; }

    public GroundTruthAuditSummary Summary { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool Equals(GroundTruthAuditReport? other)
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
            && string.Equals(NormalizationPolicyVersion, other.NormalizationPolicyVersion, StringComparison.Ordinal)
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
        hash.Add(NormalizationPolicyVersion, StringComparer.Ordinal);
        hash.Add(Passed);
        hash.Add(Summary);
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
