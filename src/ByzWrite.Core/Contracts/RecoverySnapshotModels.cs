using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

public enum RecoveryFreshnessStatus
{
    Recoverable = 0,
    NewerThanOriginal = 1,
    SupersededByNewerManualSave = 2,
}

public sealed record RecoverySnapshotMetadata
{
    public RecoverySnapshotMetadata(
        string schemaVersion,
        string recoveryId,
        string sessionId,
        DocumentId documentId,
        string documentTitle,
        DocumentRevision documentRevision,
        DocumentRevision baseSavedRevision,
        string? originalFilePath,
        DateTimeOffset? originalFileLastWriteUtc,
        DateTimeOffset? originalManifestSavedUtc,
        DateTimeOffset autosavedUtc,
        string packageFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        if (!TryValidateSafeSegment(recoveryId))
        {
            throw new ArgumentException($"Invalid recovery ID '{recoveryId}'.", nameof(recoveryId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        if (!TryValidateSafeSegment(packageFileName) ||
            !packageFileName.Trim().EndsWith(ProjectPackagePath.FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Invalid recovery package file name '{packageFileName}'.", nameof(packageFileName));
        }

        SchemaVersion = schemaVersion.Trim();
        RecoveryId = recoveryId.Trim();
        SessionId = sessionId.Trim();
        DocumentId = documentId;
        DocumentTitle = string.IsNullOrWhiteSpace(documentTitle) ? string.Empty : documentTitle.Trim();
        DocumentRevision = documentRevision;
        BaseSavedRevision = baseSavedRevision;
        OriginalFilePath = string.IsNullOrWhiteSpace(originalFilePath) ? null : originalFilePath.Trim();
        OriginalFileLastWriteUtc = originalFileLastWriteUtc?.ToUniversalTime();
        OriginalManifestSavedUtc = originalManifestSavedUtc?.ToUniversalTime();
        AutosavedUtc = autosavedUtc.ToUniversalTime();
        PackageFileName = packageFileName.Trim();
    }

    public string SchemaVersion { get; init; }

    public string RecoveryId { get; init; }

    public string SessionId { get; init; }

    public DocumentId DocumentId { get; init; }

    public string DocumentTitle { get; init; }

    public DocumentRevision DocumentRevision { get; init; }

    public DocumentRevision BaseSavedRevision { get; init; }

    public string? OriginalFilePath { get; init; }

    public DateTimeOffset? OriginalFileLastWriteUtc { get; init; }

    public DateTimeOffset? OriginalManifestSavedUtc { get; init; }

    public DateTimeOffset AutosavedUtc { get; init; }

    public string PackageFileName { get; init; }

    public static bool TryValidateSafeSegment(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (string.Equals(trimmed, ".", StringComparison.Ordinal) ||
            string.Equals(trimmed, "..", StringComparison.Ordinal) ||
            trimmed.Contains("..", StringComparison.Ordinal) ||
            trimmed.Contains('/', StringComparison.Ordinal) ||
            trimmed.Contains('\\', StringComparison.Ordinal) ||
            trimmed.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var ch in trimmed)
        {
            if (char.IsControl(ch) || ch is '<' or '>' or '"' or '|' or '?' or '*')
            {
                return false;
            }
        }

        return true;
    }
}

public sealed record RecoverySnapshotCandidate
{
    public RecoverySnapshotCandidate(
        RecoverySnapshotMetadata metadata,
        RecoveryFreshnessStatus freshness,
        bool originalFileExists,
        DateTimeOffset? currentOriginalFileLastWriteUtc = null,
        DateTimeOffset? currentOriginalManifestSavedUtc = null)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        Metadata = metadata;
        Freshness = freshness;
        OriginalFileExists = originalFileExists;
        CurrentOriginalFileLastWriteUtc = currentOriginalFileLastWriteUtc?.ToUniversalTime();
        CurrentOriginalManifestSavedUtc = currentOriginalManifestSavedUtc?.ToUniversalTime();
    }

    public RecoverySnapshotMetadata Metadata { get; init; }

    public RecoveryFreshnessStatus Freshness { get; init; }

    public bool OriginalFileExists { get; init; }

    public DateTimeOffset? CurrentOriginalFileLastWriteUtc { get; init; }

    public DateTimeOffset? CurrentOriginalManifestSavedUtc { get; init; }

    public bool IsActionable =>
        Freshness is RecoveryFreshnessStatus.Recoverable or RecoveryFreshnessStatus.NewerThanOriginal;
}

public sealed record RecoverySnapshotPackage
{
    public RecoverySnapshotPackage(
        RecoverySnapshotMetadata metadata,
        ProjectPackage package,
        RecoveryFreshnessStatus freshness)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(package);

        Metadata = metadata;
        Package = package;
        Freshness = freshness;
    }

    public RecoverySnapshotMetadata Metadata { get; init; }

    public ProjectPackage Package { get; init; }

    public RecoveryFreshnessStatus Freshness { get; init; }
}

public static class RecoveryFreshnessEvaluator
{
    public static RecoveryFreshnessStatus Evaluate(
        RecoverySnapshotMetadata metadata,
        bool originalFileExists,
        DateTimeOffset? currentOriginalFileLastWriteUtc,
        DateTimeOffset? currentOriginalManifestSavedUtc)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        if (string.IsNullOrWhiteSpace(metadata.OriginalFilePath) || !originalFileExists)
        {
            return RecoveryFreshnessStatus.Recoverable;
        }

        var diskManifestUtc = currentOriginalManifestSavedUtc?.ToUniversalTime();
        var diskMtimeUtc = currentOriginalFileLastWriteUtc?.ToUniversalTime();
        var autosavedUtc = metadata.AutosavedUtc.ToUniversalTime();

        if (diskManifestUtc is { } manifestUtc && manifestUtc > autosavedUtc)
        {
            return RecoveryFreshnessStatus.SupersededByNewerManualSave;
        }

        var baselineMtimeUnchanged = metadata.OriginalFileLastWriteUtc is { } baseMtime
            && diskMtimeUtc is { } curMtime
            && curMtime <= baseMtime.ToUniversalTime();

        var baselineManifestUnchanged = metadata.OriginalManifestSavedUtc is null
            || diskManifestUtc is null
            || diskManifestUtc.Value <= metadata.OriginalManifestSavedUtc.Value.ToUniversalTime();

        if (baselineMtimeUnchanged && baselineManifestUnchanged)
        {
            return RecoveryFreshnessStatus.NewerThanOriginal;
        }

        if (diskMtimeUtc is { } mtime && mtime > autosavedUtc)
        {
            return RecoveryFreshnessStatus.SupersededByNewerManualSave;
        }

        if (metadata.OriginalManifestSavedUtc is { } baseMan &&
            diskManifestUtc is { } curMan &&
            curMan > baseMan.ToUniversalTime() &&
            curMan >= autosavedUtc)
        {
            return RecoveryFreshnessStatus.SupersededByNewerManualSave;
        }

        if (metadata.OriginalFileLastWriteUtc is { } baseTime &&
            diskMtimeUtc is { } curTime &&
            curTime > baseTime.ToUniversalTime() &&
            curTime >= autosavedUtc)
        {
            return RecoveryFreshnessStatus.SupersededByNewerManualSave;
        }

        return RecoveryFreshnessStatus.NewerThanOriginal;
    }
}
