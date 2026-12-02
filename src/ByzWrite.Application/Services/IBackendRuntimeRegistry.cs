using System.Collections.Immutable;

namespace ByzWrite.Application.Services;

/// <summary>
/// Aggregates runtime descriptors for all registered infrastructure backends.
/// </summary>
public interface IBackendRuntimeRegistry
{
    ImmutableArray<BackendRuntimeInfo> GetAllBackends();
}
