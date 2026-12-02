using System.Collections.Immutable;
using ByzWrite.Application.Services;
using ByzWrite.Core.Results;
using HarfBuzzSharp;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Discovers bundled notation font profiles and reports HarfBuzzSharp readiness.
/// </summary>
public sealed class HarfBuzzFontAssetDiscoveryService : IFontAssetDiscoveryService
{
    public Result<ImmutableArray<string>, Diagnostic> DiscoverNotationProfiles(string assetsRootPath)
    {
        if (string.IsNullOrWhiteSpace(assetsRootPath))
        {
            return Result.Fail<ImmutableArray<string>>("FONTS_PATH_INVALID", "Assets root path must not be empty.");
        }

        var profilesDir = Path.Combine(assetsRootPath, "notation", "profiles");
        if (!Directory.Exists(profilesDir))
        {
            return Result.Fail<ImmutableArray<string>>("FONTS_PROFILES_MISSING", "Notation profiles directory does not exist.");
        }

        var files = Directory.GetFiles(profilesDir, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase)
            .ToImmutableArray();

        return Result.Ok(files);
    }

    public BackendRuntimeInfo GetBackendInfo()
    {
        var version = typeof(Blob).Assembly.GetName().Version?.ToString() ?? "unknown";
        return new BackendRuntimeInfo(
            Subsystem: "Fonts",
            BackendName: "HarfBuzzSharp",
            Version: version,
            IsAvailable: true,
            StatusSummary: "HarfBuzzSharp shaping assembly loaded");
    }
}
