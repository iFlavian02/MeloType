using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Atomic file-system <see cref="IRecoveryStore"/> storing per-session <c>.recovery.psbook</c> and <c>.recovery.json</c> snapshots.
/// </summary>
public sealed class LocalRecoveryStore : IRecoveryStore
{
    private const string MetadataFileSuffix = ".recovery.json";
    private const string PackageFileSuffix = ".recovery.psbook";

    private readonly IFileSystemService _fileSystemService;
    private readonly INotationCatalogProvider _catalogProvider;
    private readonly IFontResolver _fontResolver;
    private readonly IOperationLogger _operationLogger;
    private readonly IAtomicFileCommitter _fileCommitter;
    private readonly RecoveryStoreOptions _options;
    private readonly Func<DateTimeOffset> _clock;

    [ActivatorUtilitiesConstructor]
    public LocalRecoveryStore(
        IFileSystemService fileSystemService,
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter = null,
        RecoveryStoreOptions? options = null)
        : this(
            fileSystemService,
            catalogProvider,
            fontResolver,
            operationLogger,
            fileCommitter,
            options,
            static () => DateTimeOffset.UtcNow)
    {
    }

    private LocalRecoveryStore(
        IFileSystemService fileSystemService,
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter,
        RecoveryStoreOptions? options,
        Func<DateTimeOffset> clock)
    {
        ArgumentNullException.ThrowIfNull(fileSystemService);
        ArgumentNullException.ThrowIfNull(catalogProvider);
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(operationLogger);
        ArgumentNullException.ThrowIfNull(clock);

        _fileSystemService = fileSystemService;
        _catalogProvider = catalogProvider;
        _fontResolver = fontResolver;
        _operationLogger = operationLogger;
        _fileCommitter = fileCommitter ?? LocalAtomicFileCommitter.Instance;
        _options = options ?? new RecoveryStoreOptions();
        _clock = clock;
    }

    public static LocalRecoveryStore CreateWithClock(
        IFileSystemService fileSystemService,
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter,
        RecoveryStoreOptions? options,
        Func<DateTimeOffset> clock)
        => new(fileSystemService, catalogProvider, fontResolver, operationLogger, fileCommitter, options, clock);

    public Task<Result<RecoverySnapshotMetadata, Diagnostic>> SaveSnapshotAsync(
        RecoveryWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(request.RecoveryId))
        {
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Invalid recovery ID '{request.RecoveryId}'."));
        }

        const string opName = "RecoveryStore.SaveSnapshot";
        var opId = _operationLogger.BeginOperation(opName);

        var dirResult = ResolveRecoveryDirectory();
        if (dirResult.IsFailure)
        {
            _operationLogger.LogDiagnostic(opId, opName, dirResult.Error);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(dirResult.Error));
        }

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            _operationLogger.LogDiagnostic(opId, opName, catalogResult.Error);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(catalogResult.Error));
        }

        var recoveryDir = dirResult.Value;
        var packageFileName = $"{request.RecoveryId}.r{request.DocumentRevision.Value.ToString(CultureInfo.InvariantCulture)}{PackageFileSuffix}";
        var metadataFileName = $"{request.RecoveryId}{MetadataFileSuffix}";

        if (!ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, packageFileName, out var packagePath, out var pathError) ||
            !ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, metadataFileName, out var metadataPath, out pathError))
        {
            _operationLogger.LogDiagnostic(opId, opName, pathError!);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(pathError!));
        }

        var tempPkgPath = Path.Combine(recoveryDir, $"{packageFileName}.{Guid.NewGuid():N}.tmp");
        var tempMetaPath = Path.Combine(recoveryDir, $"{metadataFileName}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(recoveryDir);

            var allowFontEmbedding = CanEmbedReferencedFonts(request.Document);
            var appVersion = ResolveApplicationVersion();
            var nowUtc = _clock().ToUniversalTime();

            Result<ProjectManifest, Diagnostic> writeResult;
            using (var stream = _fileCommitter.CreateTempWriteStream(tempPkgPath))
            {
                writeResult = PsbookArchiveSerializer.Write(
                    stream,
                    request.Document,
                    catalogResult.Value,
                    request.Assets,
                    ImmutableArray<byte>.Empty,
                    _fontResolver,
                    nowUtc,
                    appVersion,
                    allowFontEmbedding);

                if (writeResult.IsSuccess)
                {
                    if (stream is FileStream fs)
                    {
                        fs.Flush(flushToDisk: true);
                    }
                    else
                    {
                        stream.Flush();
                    }
                }
            }

            if (writeResult.IsFailure)
            {
                _fileCommitter.DeleteIfExists(tempPkgPath);
                _operationLogger.LogDiagnostic(opId, opName, writeResult.Error);
                return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(writeResult.Error));
            }

            Result<ProjectPackage, Diagnostic> verifyResult;
            using (var verifyStream = _fileCommitter.OpenReadStream(tempPkgPath))
            {
                verifyResult = PsbookArchiveSerializer.Read(verifyStream, catalogResult.Value);
            }

            var expectedAssetCount = request.Assets.IsDefault ? 0 : request.Assets.Length;
            if (verifyResult.IsFailure)
            {
                _fileCommitter.DeleteIfExists(tempPkgPath);
                _operationLogger.LogDiagnostic(opId, opName, verifyResult.Error);
                return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(verifyResult.Error));
            }

            if (verifyResult.Value.Manifest.DocumentId != request.Document.DocumentId ||
                verifyResult.Value.Assets.Length != expectedAssetCount)
            {
                _fileCommitter.DeleteIfExists(tempPkgPath);
                var mismatch = Diagnostic.Error(
                    DiagnosticCodes.RecoveryCorruptSnapshot,
                    "Post-write recovery archive validation failed.",
                    request.RecoveryId);
                _operationLogger.LogDiagnostic(opId, opName, mismatch);
                return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(mismatch));
            }

            var metadata = new RecoverySnapshotMetadata(
                ContractVersions.RecoveryMetadataSchemaVersion,
                request.RecoveryId,
                request.SessionId.Value,
                request.Document.DocumentId,
                request.Document.Metadata.Title,
                request.DocumentRevision,
                request.BaseSavedRevision,
                request.OriginalFilePath,
                request.OriginalFileLastWriteUtc,
                request.OriginalManifestSavedUtc,
                nowUtc,
                packageFileName);

            var metadataJson = RecoveryMetadataJsonCodec.Serialize(metadata);
            var metadataBytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(metadataJson);
            using (var metaStream = _fileCommitter.CreateTempWriteStream(tempMetaPath))
            {
                metaStream.Write(metadataBytes, 0, metadataBytes.Length);
                if (metaStream is FileStream fs)
                {
                    fs.Flush(flushToDisk: true);
                }
                else
                {
                    metaStream.Flush();
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            _fileCommitter.ReplaceFile(tempPkgPath, packagePath);
            _fileCommitter.ReplaceFile(tempMetaPath, metadataPath);

            CleanupOlderPackageRevisions(recoveryDir, request.RecoveryId, packageFileName);

            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(Result.Ok(metadata));
        }
        catch (OperationCanceledException)
        {
            _fileCommitter.DeleteIfExists(tempPkgPath);
            _fileCommitter.DeleteIfExists(tempMetaPath);
            throw;
        }
        catch (IOException ex)
        {
            _fileCommitter.DeleteIfExists(tempPkgPath);
            _fileCommitter.DeleteIfExists(tempMetaPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryIoError,
                $"Failed to save recovery snapshot '{request.RecoveryId}': {ex.Message}",
                request.RecoveryId));
        }
        catch (UnauthorizedAccessException ex)
        {
            _fileCommitter.DeleteIfExists(tempPkgPath);
            _fileCommitter.DeleteIfExists(tempMetaPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryIoError,
                $"Access denied saving recovery snapshot '{request.RecoveryId}': {ex.Message}",
                request.RecoveryId));
        }
        catch (NotSupportedException ex)
        {
            _fileCommitter.DeleteIfExists(tempPkgPath);
            _fileCommitter.DeleteIfExists(tempMetaPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<RecoverySnapshotMetadata>(
                DiagnosticCodes.RecoveryIoError,
                $"Unsupported path saving recovery snapshot '{request.RecoveryId}': {ex.Message}",
                request.RecoveryId));
        }
    }

    public Task<Result<ImmutableArray<RecoverySnapshotCandidate>, Diagnostic>> ListSnapshotsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dirResult = ResolveRecoveryDirectory();
        if (dirResult.IsFailure)
        {
            return Task.FromResult(Result.Fail<ImmutableArray<RecoverySnapshotCandidate>>(dirResult.Error));
        }

        var recoveryDir = dirResult.Value;
        if (!Directory.Exists(recoveryDir))
        {
            return Task.FromResult(Result.Ok(ImmutableArray<RecoverySnapshotCandidate>.Empty));
        }

        const string opName = "RecoveryStore.ListSnapshots";
        var opId = _operationLogger.BeginOperation(opName);

        try
        {
            var candidates = new List<RecoverySnapshotCandidate>();
            foreach (var metaFile in Directory.EnumerateFiles(recoveryDir, $"*{MetadataFileSuffix}", SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();

                string json;
                try
                {
                    json = File.ReadAllText(metaFile, Encoding.UTF8);
                }
                catch (IOException ex)
                {
                    _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
                    continue;
                }
                catch (UnauthorizedAccessException ex)
                {
                    _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
                    continue;
                }

                var parsed = RecoveryMetadataJsonCodec.Deserialize(json);
                if (parsed.IsFailure)
                {
                    _operationLogger.LogDiagnostic(opId, opName, parsed.Error);
                    continue;
                }

                var meta = parsed.Value;
                if (!ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, meta.PackageFileName, out var pkgPath, out var pathError))
                {
                    _operationLogger.LogDiagnostic(opId, opName, pathError!);
                    continue;
                }

                if (!File.Exists(pkgPath))
                {
                    continue;
                }

                var candidate = BuildCandidate(meta);
                candidates.Add(candidate);
            }

            candidates.Sort(static (a, b) =>
            {
                var timeCmp = b.Metadata.AutosavedUtc.CompareTo(a.Metadata.AutosavedUtc);
                if (timeCmp != 0)
                {
                    return timeCmp;
                }

                var revCmp = b.Metadata.DocumentRevision.CompareTo(a.Metadata.DocumentRevision);
                if (revCmp != 0)
                {
                    return revCmp;
                }

                return string.Compare(a.Metadata.RecoveryId, b.Metadata.RecoveryId, StringComparison.Ordinal);
            });

            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(Result.Ok(candidates.ToImmutableArray()));
        }
        catch (IOException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<ImmutableArray<RecoverySnapshotCandidate>>(
                DiagnosticCodes.RecoveryIoError,
                $"Failed to list recovery snapshots: {ex.Message}"));
        }
        catch (UnauthorizedAccessException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<ImmutableArray<RecoverySnapshotCandidate>>(
                DiagnosticCodes.RecoveryIoError,
                $"Access denied listing recovery snapshots: {ex.Message}"));
        }
    }

    public Task<Result<RecoverySnapshotPackage, Diagnostic>> LoadSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(recoveryId))
        {
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Invalid recovery ID '{recoveryId}'."));
        }

        const string opName = "RecoveryStore.LoadSnapshot";
        var opId = _operationLogger.BeginOperation(opName);

        var dirResult = ResolveRecoveryDirectory();
        if (dirResult.IsFailure)
        {
            _operationLogger.LogDiagnostic(opId, opName, dirResult.Error);
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(dirResult.Error));
        }

        var recoveryDir = dirResult.Value;
        var metadataFileName = $"{recoveryId.Trim()}{MetadataFileSuffix}";
        if (!ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, metadataFileName, out var metadataPath, out var pathError))
        {
            _operationLogger.LogDiagnostic(opId, opName, pathError!);
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(pathError!));
        }

        if (!File.Exists(metadataPath))
        {
            var notFound = Diagnostic.Error(
                DiagnosticCodes.RecoverySnapshotNotFound,
                $"Recovery snapshot '{recoveryId}' was not found.",
                recoveryId);
            _operationLogger.LogDiagnostic(opId, opName, notFound);
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(notFound));
        }

        try
        {
            var json = File.ReadAllText(metadataPath, Encoding.UTF8);
            var metaResult = RecoveryMetadataJsonCodec.Deserialize(json);
            if (metaResult.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, metaResult.Error);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(metaResult.Error));
            }

            var metadata = metaResult.Value;
            if (!ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, metadata.PackageFileName, out var packagePath, out var pkgPathErr))
            {
                _operationLogger.LogDiagnostic(opId, opName, pkgPathErr!);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(pkgPathErr!));
            }

            if (!File.Exists(packagePath))
            {
                var missingPkg = Diagnostic.Error(
                    DiagnosticCodes.RecoveryCorruptSnapshot,
                    $"Recovery package file '{metadata.PackageFileName}' is missing for snapshot '{recoveryId}'.",
                    recoveryId);
                _operationLogger.LogDiagnostic(opId, opName, missingPkg);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(missingPkg));
            }

            var catalogResult = _catalogProvider.LoadCatalog();
            if (catalogResult.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, catalogResult.Error);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(catalogResult.Error));
            }

            Result<ProjectPackage, Diagnostic> packageResult;
            using (var stream = _fileCommitter.OpenReadStream(packagePath))
            {
                packageResult = PsbookArchiveSerializer.Read(stream, catalogResult.Value);
            }

            if (packageResult.IsFailure)
            {
                var corrupt = Diagnostic.Error(
                    DiagnosticCodes.RecoveryCorruptSnapshot,
                    $"Recovery snapshot '{recoveryId}' package is corrupt: {packageResult.Error.Message}",
                    recoveryId);
                _operationLogger.LogDiagnostic(opId, opName, corrupt);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(corrupt));
            }

            if (packageResult.Value.Document.DocumentId != metadata.DocumentId)
            {
                var idMismatch = Diagnostic.Error(
                    DiagnosticCodes.RecoveryCorruptSnapshot,
                    $"Recovery snapshot '{recoveryId}' document ID does not match metadata.",
                    recoveryId);
                _operationLogger.LogDiagnostic(opId, opName, idMismatch);
                return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(idMismatch));
            }

            var candidate = BuildCandidate(metadata);
            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(Result.Ok(new RecoverySnapshotPackage(
                metadata,
                packageResult.Value,
                candidate.Freshness)));
        }
        catch (IOException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(
                DiagnosticCodes.RecoveryIoError,
                $"Failed to load recovery snapshot '{recoveryId}': {ex.Message}",
                recoveryId));
        }
        catch (UnauthorizedAccessException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.RecoveryIoError, ex);
            return Task.FromResult(Result.Fail<RecoverySnapshotPackage>(
                DiagnosticCodes.RecoveryIoError,
                $"Access denied loading recovery snapshot '{recoveryId}': {ex.Message}",
                recoveryId));
        }
    }

    public Task<Result<Unit, Diagnostic>> DeleteSnapshotAsync(
        string recoveryId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!RecoverySnapshotMetadata.TryValidateSafeSegment(recoveryId))
        {
            return Task.FromResult(Result.Fail<Unit>(
                DiagnosticCodes.RecoveryInvalidMetadata,
                $"Invalid recovery ID '{recoveryId}'."));
        }

        var dirResult = ResolveRecoveryDirectory();
        if (dirResult.IsFailure)
        {
            return Task.FromResult(Result.Fail<Unit>(dirResult.Error));
        }

        var recoveryDir = dirResult.Value;
        if (!Directory.Exists(recoveryDir))
        {
            return Task.FromResult(Result.Ok(Unit.Value));
        }

        var trimmedId = recoveryId.Trim();
        var metadataFileName = $"{trimmedId}{MetadataFileSuffix}";
        if (!ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, metadataFileName, out var metadataPath, out var pathError))
        {
            return Task.FromResult(Result.Fail<Unit>(pathError!));
        }

        string? referencedPackageName = null;
        if (File.Exists(metadataPath))
        {
            try
            {
                var json = File.ReadAllText(metadataPath, Encoding.UTF8);
                var parsed = RecoveryMetadataJsonCodec.Deserialize(json);
                if (parsed.IsSuccess)
                {
                    referencedPackageName = parsed.Value.PackageFileName;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        // Delete metadata first so an interrupted delete never leaves an orphan metadata pointing at a missing package.
        _fileCommitter.DeleteIfExists(metadataPath);

        if (!string.IsNullOrWhiteSpace(referencedPackageName) &&
            ProjectPackagePath.TryResolveSafeTargetPath(recoveryDir, referencedPackageName, out var referencedPkgPath, out _))
        {
            _fileCommitter.DeleteIfExists(referencedPkgPath);
        }

        try
        {
            foreach (var pkgFile in Directory.EnumerateFiles(recoveryDir, $"{trimmedId}.r*{PackageFileSuffix}", SearchOption.TopDirectoryOnly))
            {
                _fileCommitter.DeleteIfExists(pkgFile);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return Task.FromResult(Result.Ok(Unit.Value));
    }

    private Result<string, Diagnostic> ResolveRecoveryDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_options.RecoveryDirectoryOverride))
        {
            var rawOverride = _options.RecoveryDirectoryOverride.Trim();
            if (rawOverride.Contains("://", StringComparison.Ordinal))
            {
                return Result.Fail<string>(
                    DiagnosticCodes.RecoveryIoError,
                    $"Recovery directory override '{rawOverride}' is not a valid local file-system path.");
            }

            return Result.Ok(Path.GetFullPath(rawOverride));
        }

        var appDataResult = _fileSystemService.GetAppDataDirectory();
        if (appDataResult.IsFailure)
        {
            return Result.Fail<string>(
                DiagnosticCodes.RecoveryIoError,
                appDataResult.Error.Message);
        }

        var baseDir = appDataResult.Value;
        if (string.IsNullOrWhiteSpace(baseDir) || baseDir.Contains("://", StringComparison.Ordinal))
        {
            return Result.Fail<string>(
                DiagnosticCodes.RecoveryIoError,
                $"Application data directory '{baseDir}' is not a valid local file-system path.");
        }

        return Result.Ok(Path.GetFullPath(Path.Combine(baseDir, "recovery")));
    }

    private RecoverySnapshotCandidate BuildCandidate(RecoverySnapshotMetadata metadata)
    {
        var originalExists = false;
        DateTimeOffset? currentMtimeUtc = null;
        DateTimeOffset? currentManifestSavedUtc = null;

        if (!string.IsNullOrWhiteSpace(metadata.OriginalFilePath))
        {
            try
            {
                originalExists = File.Exists(metadata.OriginalFilePath);
                if (originalExists)
                {
                    currentMtimeUtc = File.GetLastWriteTimeUtc(metadata.OriginalFilePath);
                    using var stream = _fileCommitter.OpenReadStream(metadata.OriginalFilePath);
                    _ = PsbookArchiveSerializer.TryPeekManifestSavedUtc(
                        stream,
                        ProjectArchiveLimits.Default,
                        out currentManifestSavedUtc);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (NotSupportedException)
            {
            }
        }

        var freshness = RecoveryFreshnessEvaluator.Evaluate(
            metadata,
            originalExists,
            currentMtimeUtc,
            currentManifestSavedUtc);

        return new RecoverySnapshotCandidate(
            metadata,
            freshness,
            originalExists,
            currentMtimeUtc,
            currentManifestSavedUtc);
    }

    private void CleanupOlderPackageRevisions(string recoveryDir, string recoveryId, string keepPackageFileName)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(recoveryDir, $"{recoveryId}.r*{PackageFileSuffix}", SearchOption.TopDirectoryOnly))
            {
                if (!string.Equals(Path.GetFileName(file), keepPackageFileName, StringComparison.OrdinalIgnoreCase))
                {
                    _fileCommitter.DeleteIfExists(file);
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private bool CanEmbedReferencedFonts(BookDocument document)
    {
        var referencedIds = PsbookArchiveSerializer.CollectReferencedFontProfileIds(document);
        if (referencedIds.IsEmpty)
        {
            return false;
        }

        foreach (var profileId in referencedIds)
        {
            var resolved = _fontResolver.ResolveNotationProfile(profileId);
            if (resolved.Profile is null ||
                !resolved.Profile.Licensing.AllowRedistribution ||
                !resolved.Profile.Licensing.AllowDocumentEmbedding)
            {
                return false;
            }
        }

        return true;
    }

    private static string ResolveApplicationVersion()
    {
        var assembly = typeof(LocalRecoveryStore).Assembly;
        var infoVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            return infoVersion;
        }

        return assembly.GetName().Version?.ToString() ?? "0.1.0";
    }
}
