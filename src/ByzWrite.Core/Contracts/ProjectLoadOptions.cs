namespace ByzWrite.Core.Contracts;

/// <summary>
/// Options controlling archive extraction limits and explicit legacy package migration on load.
/// </summary>
public sealed record ProjectLoadOptions
{
    public ProjectLoadOptions(
        bool allowMigration = false,
        ProjectArchiveLimits? limits = null)
    {
        AllowMigration = allowMigration;
        Limits = limits ?? ProjectArchiveLimits.Default;
    }

    public bool AllowMigration { get; init; }

    public ProjectArchiveLimits Limits { get; init; }

    public static ProjectLoadOptions Default { get; } = new(allowMigration: false, ProjectArchiveLimits.Default);

    public static ProjectLoadOptions WithExplicitMigration { get; } = new(allowMigration: true, ProjectArchiveLimits.Default);
}
