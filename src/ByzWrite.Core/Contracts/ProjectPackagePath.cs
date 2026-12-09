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

    public static string BuildAssetEntryPath(Documents.AssetId assetId, string mediaType)
    {
        var normalizedMediaType = string.IsNullOrWhiteSpace(mediaType)
            ? string.Empty
            : mediaType.Trim().ToLowerInvariant();

        var ext = normalizedMediaType switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/webp" => ".webp",
            "image/bmp" or "image/x-ms-bmp" => ".bmp",
            "image/gif" => ".gif",
            _ => ".bin",
        };

        var rawId = assetId.Value.Trim();
        var safeChars = new char[rawId.Length];
        for (var i = 0; i < rawId.Length; i++)
        {
            var c = rawId[i];
            safeChars[i] = char.IsLetterOrDigit(c) || c is '_' or '-' or '.' ? c : '_';
        }

        var safeId = new string(safeChars).Trim('.');
        if (string.IsNullOrWhiteSpace(safeId))
        {
            safeId = "asset";
        }

        var candidate = $"{AssetsDirectoryPrefix}{safeId}{ext}";
        return TryNormalizeAssetPath(candidate, out var normalized, out _)
            ? normalized
            : $"{AssetsDirectoryPrefix}asset{ext}";
    }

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

        if (trimmed.Contains(':', StringComparison.Ordinal))
        {
            normalizedPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Archive entry path '{rawPath}' contains disallowed ':' character.",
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

        if (trimmed.StartsWith('/'))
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
                string.Equals(segment, "..", StringComparison.Ordinal) ||
                segment.IndexOfAny(['<', '>', '"', '|', '?', '*']) >= 0)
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

    public static bool TryResolveSafeTargetPath(
        string rootDirectory,
        string? entryPath,
        out string fullTargetPath,
        out Diagnostic? error)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            fullTargetPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                "Target root directory cannot be empty.");
            return false;
        }

        if (!TryNormalizeEntryPath(entryPath, out var normalized, out error))
        {
            fullTargetPath = string.Empty;
            return false;
        }

        var fullRoot = Path.GetFullPath(rootDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var rootWithSep = fullRoot + Path.DirectorySeparatorChar;
        var candidate = Path.GetFullPath(Path.Combine(
            fullRoot,
            normalized.Replace('/', Path.DirectorySeparatorChar)));

        var comparison = (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!candidate.StartsWith(rootWithSep, comparison))
        {
            fullTargetPath = string.Empty;
            error = Diagnostic.Error(
                DiagnosticCodes.PackageInvalidAssetPath,
                $"Archive entry path '{entryPath}' escapes target root directory '{fullRoot}'.",
                entryPath);
            return false;
        }

        fullTargetPath = candidate;
        error = null;
        return true;
    }
}
