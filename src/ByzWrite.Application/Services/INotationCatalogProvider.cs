using ByzWrite.Core.Catalog;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Loads the active <see cref="NotationCatalog"/> for editing and validation.
/// </summary>
public interface INotationCatalogProvider
{
    Result<NotationCatalog, Diagnostic> LoadCatalog();
}
