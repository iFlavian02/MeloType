using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Loads and validates image assets from disk or memory for embedding in <c>.psbook</c> packages.
/// </summary>
public interface IImageAssetLoader
{
    Result<ImageAssetImportData, Diagnostic> LoadFromFile(string filePath, long? maxBytes = null);

    Result<ImageAssetImportData, Diagnostic> LoadFromBytes(
        ReadOnlySpan<byte> bytes,
        string fileName,
        long? maxBytes = null);
}
