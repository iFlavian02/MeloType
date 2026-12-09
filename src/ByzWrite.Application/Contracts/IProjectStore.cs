using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public interface IProjectStore
{
    Task<Result<BookDocument, Diagnostic>> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    Task<Result<Unit, Diagnostic>> SaveAsync(
        string filePath,
        BookDocument document,
        CancellationToken cancellationToken = default);

    Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(
        string filePath,
        ProjectLoadOptions options,
        CancellationToken cancellationToken = default);

    Task<Result<ProjectManifest, Diagnostic>> SavePackageAsync(
        string filePath,
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ImmutableArray<byte> previewPng = default,
        CancellationToken cancellationToken = default);

    Task<Result<ProjectManifest, Diagnostic>> SavePackageAsync(
        string filePath,
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets,
        ImmutableArray<byte> previewPng,
        ProjectManifest? previousManifest,
        CancellationToken cancellationToken = default)
        => SavePackageAsync(filePath, document, assets, previewPng, cancellationToken);
}
