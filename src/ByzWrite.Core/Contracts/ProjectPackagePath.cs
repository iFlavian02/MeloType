using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Path constants and zip-slip-safe path validation for <c>.psbook</c> archive entries.
/// </summary>
public static class ProjectPackagePath
{
    public const string FileExtension = ".psbook";
    public const string ManifestEntryName = "manifest.json";
    public const string DocumentEntryName = "document.json";
    public const string AssetsDirectoryPrefix = "assets/";
    public const string PreviewDirectoryPrefix = "preview/";
    public const string DefaultPreviewEntryName = "preview/thumbnail.png";

    public static bool TryNormalizeEntryPath(
        string? rawPath,
        out string normalizedPath,
        out Diagnostic? error)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            normalizedPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                "Archive entry path cannot be empty.");
            return false;
        }

        var trimmed = rawPath.Trim();

        if (trimmed.Contains('\\', StringComparison.Ordinal))
        {
            normalizedPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Archive entry path '{rawPath}' must use '/' separators.",
                rawPath);
            return false;
        }

        foreach (var ch in trimmed)
        {
            if (char.IsControl(ch))
            {
                normalizedPath = string.Empty;
                error = Diagnostic.Error(
                    DiagnosticCodes.PackageInvalidAssetPath,
                    $"Archive entry path '{rawPath}' contains control characters.",
                    rawPath);
                return false;
            }
        }

        if (trimmed.StartsWith('/') || (trimmed.Length >= 2 && char.IsLetter(trimmed[0]) && trimmed[1] == ':'))
        {
            normalizedPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Archive entry path '{rawPath}' cannot be rooted.",
                rawPath);
            return false;
        }

        var segments = trimmed.Split('/');
        foreach (var segment in segments)
        {
            if (segment.Length == 0 ||
                string.Equals(segment, ".", StringComparison.Ordinal) ||
                string.Equals(segment, "..", StringComparison.Ordinal))
            {
                normalizedPath = string.Empty;
                error = Diagnostic.Error(
                    DiagnosticCodes.PackageInvalidAssetPath,
                    $"Archive entry path '{rawPath}' contains an invalid or traversal segment.",
                    rawPath);
                return false;
            }
        }

        normalizedPath = trimmed;
        error = null;
        return true;
    }

    public static bool TryNormalizeAssetPath(
        string? rawPath,
        out string normalizedPath,
        out Diagnostic? error)
    {
        if (!TryNormalizeEntryPath(rawPath, out normalizedPath, out error))
        {
            return false;
        }

        if (!normalizedPath.StartsWith(AssetsDirectoryPrefix, StringComparison.Ordinal) ||
            normalizedPath.Length <= AssetsDirectoryPrefix.Length)
        {
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Asset path '{rawPath}' must reside under '{AssetsDirectoryPrefix}'.",
                rawPath);
            normalizedPath = string.Empty;
            return false;
        }

        return true;
    }

    public static bool TryNormalizePreviewPath(
        string? rawPath,
        out string normalizedPath,
        out Diagnostic? error)
    {
        if (!TryNormalizeEntryPath(rawPath, out normalizedPath, out error))
        {
            return false;
        }

        if (!normalizedPath.StartsWith(PreviewDirectoryPrefix, StringComparison.Ordinal) ||
            normalizedPath.Length <= PreviewDirectoryPrefix.Length)
        {
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Preview path '{rawPath}' must reside under '{PreviewDirectoryPrefix}'.",
                rawPath);
            normalizedPath = string.Empty;
            return false;
        }

        return true;
    }
}
