using System.Collections.Immutable;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public sealed record RecoveryWriteRequest
{
    public RecoveryWriteRequest(
        string recoveryId,
        SessionId sessionId,
        BookDocument document,
        DocumentRevision documentRevision,
        DocumentRevision baseSavedRevision,
        string? originalFilePath,
        DateTimeOffset? originalFileLastWriteUtc,
        DateTimeOffset? originalManifestSavedUtc,
        ImmutableArray<ProjectAssetPayload> assets = default)
    {
        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(recoveryId))
        {
            throw new ArgumentException($"Invalid recovery ID '{recoveryId}'.", nameof(recoveryId));
        }

        ArgumentNullException.ThrowIfNull(document);

        RecoveryId = recoveryId.Trim();
        SessionId = sessionId;
        Document = document;
        DocumentRevision = documentRevision;
        BaseSavedRevision = baseSavedRevision;
        OriginalFilePath = string.IsNullOrWhiteSpace(originalFilePath) ? null : originalFilePath.Trim();
        OriginalFileLastWriteUtc = originalFileLastWriteUtc?.ToUniversalTime();
        OriginalManifestSavedUtc = originalManifestSavedUtc?.ToUniversalTime();
        Assets = assets.IsDefault ? ImmutableArray<ProjectAssetPayload>.Empty : assets;
    }

    public string RecoveryId { get; init; }

    public SessionId SessionId { get; init; }

    public BookDocument Document { get; init; }

    public DocumentRevision DocumentRevision { get; init; }

    public DocumentRevision BaseSavedRevision { get; init; }

    public string? OriginalFilePath { get; init; }

    public DateTimeOffset? OriginalFileLastWriteUtc { get; init; }

    public DateTimeOffset? OriginalManifestSavedUtc { get; init; }

    public ImmutableArray<ProjectAssetPayload> Assets { get; init; }
}

public interface IRecoveryStore
{
    Task<Result<RecoverySnapshotMetadata, Diagnostic>> SaveSnapshotAsync(
        RecoveryWriteRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ImmutableArray<RecoverySnapshotCandidate>, Diagnostic>> ListSnapshotsAsync(
        CancellationToken cancellationToken = default);

    Task<Result<RecoverySnapshotPackage, Diagnostic>> LoadSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default);

    Task<Result<Unit, Diagnostic>> DeleteSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default);
}
