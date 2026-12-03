using ByzWrite.Application.Services;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Infrastructure.Catalog;

/// <summary>
/// Loads and caches the bundled <c>Assets/notation/catalog-v1.json</c> catalog.
/// </summary>
public sealed class FileNotationCatalogProvider : INotationCatalogProvider
{
    private readonly Lock _sync = new();
    private readonly string? _catalogPath;
    private NotationCatalog? _cached;

    public FileNotationCatalogProvider(string? catalogPath = null)
    {
        _catalogPath = catalogPath;
    }

    public Result<NotationCatalog, Diagnostic> LoadCatalog()
    {
        lock (_sync)
        {
            if (_cached is not null)
            {
                return Result.Ok(_cached);
            }

            var resolvedPath = _catalogPath ?? ResolveDefaultCatalogPath();
            if (resolvedPath is null || !File.Exists(resolvedPath))
            {
                return Result.Fail<NotationCatalog>(
                    DiagnosticCodes.RefMissingAsset,
                    "Notation catalog file 'Assets/notation/catalog-v1.json' was not found.");
            }

            var json = File.ReadAllText(resolvedPath);
            var loaded = NotationCatalogLoader.LoadFromJson(json);
            if (loaded.IsSuccess)
            {
                _cached = loaded.Value;
                return Result.Ok(_cached);
            }

            return Result.Fail<NotationCatalog>(
                loaded.Error.Length > 0
                    ? loaded.Error[0]
                    : Diagnostic.Error(DiagnosticCodes.RefMissingAsset, "Failed to load notation catalog."));
        }
    }

    private static string? ResolveDefaultCatalogPath()
    {
        var current = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && current is not null; i++)
        {
            var candidate = Path.Combine(current, "Assets", "notation", "catalog-v1.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = Directory.GetParent(current)?.FullName;
        }

        return null;
    }
}
