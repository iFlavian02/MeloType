namespace ByzWrite.Core.Contracts;

/// <summary>
/// Independently versioned contract identifiers for document, catalog, font profile, and AI schemas.
/// </summary>
public static class ContractVersions
{
    public const string BookDocumentSchemaVersion = "1.0.0";
    public const string ProjectPackageFormatVersion = "1.0.0";
    public const string TranscriptionContractVersion = "1.0.0";
    public const string NotationCatalogSchemaVersion = "1.0.0";
    public const string NotationFontProfileSchemaVersion = "1.0.0";

    public static bool IsMajorSupported(string? version, int supportedMajor)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return false;
        }

        var parts = version.Trim().Split('.');
        return parts.Length == 3
            && int.TryParse(parts[0], out var major)
            && int.TryParse(parts[1], out _)
            && int.TryParse(parts[2], out _)
            && major == supportedMajor;
    }
}
