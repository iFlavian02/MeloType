using System.Collections.Immutable;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Discovers bundled notation font profiles and verifies shaping engine readiness.
/// </summary>
public interface IFontAssetDiscoveryService
{
    Result<ImmutableArray<string>, Diagnostic> DiscoverNotationProfiles(string assetsRootPath);

    BackendRuntimeInfo GetBackendInfo();
}
