using System.Collections.Immutable;
using System.Reflection;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Logging;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Atomic file-system <see cref="IProjectStore"/> backed by versioned <c>.psbook</c> ZIP archives.
/// </summary>
public sealed class PsbookProjectStore : IProjectStore
{
    private readonly INotationCatalogProvider _catalogProvider;
    private readonly IFontResolver _fontResolver;
    private readonly IOperationLogger _operationLogger;
    private readonly IAtomicFileCommitter _fileCommitter;
    private readonly Func<DateTimeOffset> _clock;

    public PsbookProjectStore(
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter = null)
        : this(catalogProvider, fontResolver, operationLogger, fileCommitter, static () => DateTimeOffset.UtcNow)
    {
    }

    internal PsbookProjectStore(
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        IAtomicFileCommitter? fileCommitter,
        Func<DateTimeOffset> clock)
    {
        ArgumentNullException.ThrowIfNull(catalogProvider);
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(operationLogger);
        ArgumentNullException.ThrowIfNull(clock);

        _catalogProvider = catalogProvider;
        _fontResolver = fontResolver;
        _operationLogger = operationLogger;
        _fileCommitter = fileCommitter ?? LocalAtomicFileCommitter.Instance;
        _clock = clock;
    }

    public async Task<Result<BookDocument, Diagnostic>> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var packageResult = await LoadPackageAsync(filePath, cancellationToken).ConfigureAwait(false);
        return packageResult.Map(static pkg => pkg.Document);
    }

    public async Task<Result<Unit, Diagnostic>> SaveAsync(
        string filePath,
        BookDocument document,
        CancellationToken cancellationToken = default)
    {
        var saveResult = await SavePackageAsync(
            filePath,
            document,
            ImmutableArray<ProjectAssetPayload>.Empty,
            ImmutableArray<byte>.Empty,
            cancellationToken).ConfigureAwait(false);

        return saveResult.Map(static _ => Unit.Value);
    }

    public Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(
        string filePath,
        CancellationToken cancellationToken = default)
        => LoadPackageAsync(filePath, ProjectLoadOptions.Default, cancellationToken);

    public Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(
        string filePath,
        ProjectLoadOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageIoError,
                "Project file path cannot be empty."));
        }

        const string opName = "ProjectStore.LoadPackage";
        var opId = _operationLogger.BeginOperation(opName);

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            _operationLogger.LogDiagnostic(opId, opName, catalogResult.Error);
            return Task.FromResult(Result.Fail<ProjectPackage>(catalogResult.Error));
        }

        if (!File.Exists(filePath))
        {
            var notFound = Diagnostic.Error(
                DiagnosticCodes.PackageIoError,
                $"Project file not found: '{filePath}'.",
                filePath);
            _operationLogger.LogDiagnostic(opId, opName, notFound);
            return Task.FromResult(Result.Fail<ProjectPackage>(notFound));
        }

        try
        {
            using var stream = _fileCommitter.OpenReadStream(filePath);
            var readResult = PsbookArchiveSerializer.Read(stream, catalogResult.Value, options);
            if (readResult.IsFailure)
            {
                _operationLogger.LogDiagnostic(opId, opName, readResult.Error);
                return Task.FromResult(readResult);
            }

            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(readResult);
        }
        catch (IOException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageIoError,
                $"Failed to read '{filePath}': {ex.Message}",
                filePath));
        }
        catch (UnauthorizedAccessException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageIoError,
                $"Access denied reading '{filePath}': {ex.Message}",
                filePath));
        }
        catch (NotSupportedException ex)
        {
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectPackage>(
                DiagnosticCodes.PackageIoError,
                $"Unsupported project path '{filePath}': {ex.Message}",
                filePath));
        }
    }

    public Task<Result<ProjectManifest, Diagnostic>> SavePackageAsync(
        string filePath,
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ImmutableArray<byte> previewPng = default,
        CancellationToken cancellationToken = default)
        => SavePackageAsync(filePath, document, assets, previewPng, previousManifest: null, cancellationToken);

    public Task<Result<ProjectManifest, Diagnostic>> SavePackageAsync(
        string filePath,
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets,
        ImmutableArray<byte> previewPng,
        ProjectManifest? previousManifest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                "Project file path cannot be empty."));
        }

        const string opName = "ProjectStore.SavePackage";
        var opId = _operationLogger.BeginOperation(opName);

        var catalogResult = _catalogProvider.LoadCatalog();
        if (catalogResult.IsFailure)
        {
            _operationLogger.LogDiagnostic(opId, opName, catalogResult.Error);
            return Task.FromResult(Result.Fail<ProjectManifest>(catalogResult.Error));
        }

        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            var invalidDir = Diagnostic.Error(
                DiagnosticCodes.PackageIoError,
                $"Cannot resolve target directory for '{filePath}'.",
                filePath);
            _operationLogger.LogDiagnostic(opId, opName, invalidDir);
            return Task.FromResult(Result.Fail<ProjectManifest>(invalidDir));
        }

        if (File.Exists(fullPath) && IsTargetFutureVersionArchive(fullPath, out var futureVersion))
        {
            var futureDiag = Diagnostic.Error(
                DiagnosticCodes.PackageFutureVersion,
                $"Refusing to overwrite '{filePath}' because it uses future schema version '{futureVersion}'.",
                filePath);
            _operationLogger.LogDiagnostic(opId, opName, futureDiag);
            return Task.FromResult(Result.Fail<ProjectManifest>(futureDiag));
        }

        var tempPath = Path.Combine(directory, $"{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            var allowFontEmbedding = CanEmbedReferencedFonts(document);
            var appVersion = ResolveApplicationVersion();

            Result<ProjectManifest, Diagnostic> writeResult;
            using (var stream = _fileCommitter.CreateTempWriteStream(tempPath))
            {
                writeResult = PsbookArchiveSerializer.Write(
                    stream,
                    document,
                    catalogResult.Value,
                    assets,
                    previewPng,
                    _fontResolver,
                    _clock(),
                    appVersion,
                    allowFontEmbedding,
                    previousManifest);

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
                _fileCommitter.DeleteIfExists(tempPath);
                _operationLogger.LogDiagnostic(opId, opName, writeResult.Error);
                return Task.FromResult(writeResult);
            }

            // Validate the finalized temporary archive before replacing the target file.
            Result<ProjectPackage, Diagnostic> verifyResult;
            using (var verifyStream = _fileCommitter.OpenReadStream(tempPath))
            {
                verifyResult = PsbookArchiveSerializer.Read(verifyStream, catalogResult.Value);
            }

            var expectedAssetCount = assets.IsDefault ? 0 : assets.Length;
            if (verifyResult.IsFailure)
            {
                _fileCommitter.DeleteIfExists(tempPath);
                _operationLogger.LogDiagnostic(opId, opName, verifyResult.Error);
                return Task.FromResult(Result.Fail<ProjectManifest>(verifyResult.Error));
            }

            if (verifyResult.Value.Manifest.DocumentId != document.DocumentId ||
                verifyResult.Value.Assets.Length != expectedAssetCount)
            {
                _fileCommitter.DeleteIfExists(tempPath);
                var mismatch = Diagnostic.Error(
                    DiagnosticCodes.PackageAssetIntegrityMismatch,
                    "Post-write archive validation failed: written package does not match expected document or assets.",
                    document.DocumentId.Value);
                _operationLogger.LogDiagnostic(opId, opName, mismatch);
                return Task.FromResult(Result.Fail<ProjectManifest>(mismatch));
            }

            cancellationToken.ThrowIfCancellationRequested();
            _fileCommitter.ReplaceFile(tempPath, fullPath);

            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(writeResult);
        }
        catch (OperationCanceledException)
        {
            _fileCommitter.DeleteIfExists(tempPath);
            throw;
        }
        catch (IOException ex)
        {
            _fileCommitter.DeleteIfExists(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Failed to write '{filePath}': {ex.Message}",
                filePath));
        }
        catch (UnauthorizedAccessException ex)
        {
            _fileCommitter.DeleteIfExists(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Access denied writing '{filePath}': {ex.Message}",
                filePath));
        }
        catch (NotSupportedException ex)
        {
            _fileCommitter.DeleteIfExists(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Unsupported project path '{filePath}': {ex.Message}",
                filePath));
        }
    }

    private bool IsTargetFutureVersionArchive(string fullPath, out string? detectedVersion)
    {
        detectedVersion = null;
        try
        {
            using var existingStream = _fileCommitter.OpenReadStream(fullPath);
            return PsbookArchiveSerializer.TryDetectFutureVersion(existingStream, ProjectArchiveLimits.Default, out detectedVersion);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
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
        var assembly = typeof(PsbookProjectStore).Assembly;
        var infoVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            return infoVersion;
        }

        return assembly.GetName().Version?.ToString() ?? "0.1.0";
    }
}
