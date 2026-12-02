namespace ByzWrite.Application.Services;

/// <summary>
/// Immutable descriptor summarizing a registered runtime backend subsystem.
/// </summary>
public sealed record BackendRuntimeInfo(
    string Subsystem,
    string BackendName,
    string Version,
    bool IsAvailable,
    string StatusSummary);
