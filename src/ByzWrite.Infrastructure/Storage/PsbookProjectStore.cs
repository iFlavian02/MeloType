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
    private readonly Func<DateTimeOffset> _clock;

    public PsbookProjectStore(
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger)
        : this(catalogProvider, fontResolver, operationLogger, static () => DateTimeOffset.UtcNow)
    {
    }

    internal PsbookProjectStore(
        INotationCatalogProvider catalogProvider,
        IFontResolver fontResolver,
        IOperationLogger operationLogger,
        Func<DateTimeOffset> clock)
    {
        ArgumentNullException.ThrowIfNull(catalogProvider);
        ArgumentNullException.ThrowIfNull(fontResolver);
        ArgumentNullException.ThrowIfNull(operationLogger);
        ArgumentNullException.ThrowIfNull(clock);

        _catalogProvider = catalogProvider;
        _fontResolver = fontResolver;
        _operationLogger = operationLogger;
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
    {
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
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var readResult = PsbookArchiveSerializer.Read(stream, catalogResult.Value);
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

        var tempPath = Path.Combine(directory, $"{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(directory);

            var allowFontEmbedding = CanEmbedReferencedFonts(document);
            var appVersion = ResolveApplicationVersion();

            Result<ProjectManifest, Diagnostic> writeResult;
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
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
                    allowFontEmbedding);
            }

            if (writeResult.IsFailure)
            {
                TryDeleteFile(tempPath);
                _operationLogger.LogDiagnostic(opId, opName, writeResult.Error);
                return Task.FromResult(writeResult);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, fullPath, overwrite: true);

            _operationLogger.CompleteOperation(opId, opName);
            return Task.FromResult(writeResult);
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(tempPath);
            throw;
        }
        catch (IOException ex)
        {
            TryDeleteFile(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Failed to write '{filePath}': {ex.Message}",
                filePath));
        }
        catch (UnauthorizedAccessException ex)
        {
            TryDeleteFile(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Access denied writing '{filePath}': {ex.Message}",
                filePath));
        }
        catch (NotSupportedException ex)
        {
            TryDeleteFile(tempPath);
            _operationLogger.LogError(opId, opName, DiagnosticCodes.PackageIoError, ex);
            return Task.FromResult(Result.Fail<ProjectManifest>(
                DiagnosticCodes.PackageIoError,
                $"Unsupported project path '{filePath}': {ex.Message}",
                filePath));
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

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
