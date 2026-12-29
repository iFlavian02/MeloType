using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;

namespace ByzWrite.Playback.Contracts;

/// <summary>
/// Effective playback coverage classification for a catalog sign under a given interpretation profile.
/// </summary>
public enum PlaybackCoverageClassification
{
    Supported = 0,
    OrnamentalNoOp = 1,
    NotApplicable = 2,
    PendingAuthorEvidence = 3,
    Unsupported = 4,
}

/// <summary>
/// Strictly immutable per-sign editing versus playback coverage entry.
/// </summary>
public sealed record SignCoverageEntry(
    SignId SignId,
    string NameEn,
    CatalogTier Tier,
    SignCategory Category,
    EditingSupportStatus EditingStatus,
    PlaybackSupportStatus CatalogPlaybackStatus,
    PlaybackCoverageClassification ExtendedPlayback,
    PlaybackCoverageClassification MinimalPlayback,
    bool IsEditableInUi,
    bool IsSavableInPackage,
    string Notes);

/// <summary>
/// Strictly immutable per-category summary of editing versus playback coverage.
/// </summary>
public sealed record CategoryCoverageSummary(
    SignCategory Category,
    int TotalSigns,
    int EditableCount,
    int MinimalSupportedCount,
    int ExtendedSupportedCount,
    int OrnamentalNoOpCount,
    int NotApplicableCount,
    int PendingAuthorEvidenceCount,
    int UnsupportedCount);

/// <summary>
/// Strictly immutable editing versus playback coverage report for a <see cref="NotationCatalog"/>.
/// </summary>
public sealed record PlaybackCoverageReport
{
    public PlaybackCoverageReport(
        string catalogId,
        string catalogVersion,
        int totalSigns,
        int editableCount,
        int minimalSupportedCount,
        int extendedSupportedCount,
        int ornamentalNoOpCount,
        int notApplicableCount,
        int pendingAuthorEvidenceCount,
        int unsupportedCount,
        int editableUninterpretedInMinimalCount,
        int editableUninterpretedInExtendedCount,
        ImmutableArray<CategoryCoverageSummary> categories,
        ImmutableArray<SignCoverageEntry> signs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogId);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogVersion);

        CatalogId = catalogId;
        CatalogVersion = catalogVersion;
        TotalSigns = totalSigns;
        EditableCount = editableCount;
        MinimalSupportedCount = minimalSupportedCount;
        ExtendedSupportedCount = extendedSupportedCount;
        OrnamentalNoOpCount = ornamentalNoOpCount;
        NotApplicableCount = notApplicableCount;
        PendingAuthorEvidenceCount = pendingAuthorEvidenceCount;
        UnsupportedCount = unsupportedCount;
        EditableUninterpretedInMinimalCount = editableUninterpretedInMinimalCount;
        EditableUninterpretedInExtendedCount = editableUninterpretedInExtendedCount;
        Categories = categories.IsDefault ? ImmutableArray<CategoryCoverageSummary>.Empty : categories;
        Signs = signs.IsDefault ? ImmutableArray<SignCoverageEntry>.Empty : signs;
    }

    public string CatalogId { get; init; }

    public string CatalogVersion { get; init; }

    public int TotalSigns { get; init; }

    public int EditableCount { get; init; }

    public int MinimalSupportedCount { get; init; }

    public int ExtendedSupportedCount { get; init; }

    public int OrnamentalNoOpCount { get; init; }

    public int NotApplicableCount { get; init; }

    public int PendingAuthorEvidenceCount { get; init; }

    public int UnsupportedCount { get; init; }

    public int EditableUninterpretedInMinimalCount { get; init; }

    public int EditableUninterpretedInExtendedCount { get; init; }

    public ImmutableArray<CategoryCoverageSummary> Categories { get; init; }

    public ImmutableArray<SignCoverageEntry> Signs { get; init; }

    public bool Equals(PlaybackCoverageReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(CatalogId, other.CatalogId, StringComparison.Ordinal)
            && string.Equals(CatalogVersion, other.CatalogVersion, StringComparison.Ordinal)
            && TotalSigns == other.TotalSigns
            && EditableCount == other.EditableCount
            && MinimalSupportedCount == other.MinimalSupportedCount
            && ExtendedSupportedCount == other.ExtendedSupportedCount
            && OrnamentalNoOpCount == other.OrnamentalNoOpCount
            && NotApplicableCount == other.NotApplicableCount
            && PendingAuthorEvidenceCount == other.PendingAuthorEvidenceCount
            && UnsupportedCount == other.UnsupportedCount
            && EditableUninterpretedInMinimalCount == other.EditableUninterpretedInMinimalCount
            && EditableUninterpretedInExtendedCount == other.EditableUninterpretedInExtendedCount
            && Categories.AsSpan().SequenceEqual(other.Categories.AsSpan())
            && Signs.AsSpan().SequenceEqual(other.Signs.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CatalogId, StringComparer.Ordinal);
        hash.Add(CatalogVersion, StringComparer.Ordinal);
        hash.Add(TotalSigns);
        hash.Add(EditableCount);
        hash.Add(MinimalSupportedCount);
        hash.Add(ExtendedSupportedCount);
        hash.Add(OrnamentalNoOpCount);
        hash.Add(NotApplicableCount);
        hash.Add(PendingAuthorEvidenceCount);
        hash.Add(UnsupportedCount);
        hash.Add(EditableUninterpretedInMinimalCount);
        hash.Add(EditableUninterpretedInExtendedCount);
        hash.Add(Categories.Length);
        hash.Add(Signs.Length);
        return hash.ToHashCode();
    }
}
