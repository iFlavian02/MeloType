using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

public sealed record ProjectMigrationStepRecord
{
    public ProjectMigrationStepRecord(
        string target,
        string fromVersion,
        string toVersion,
        string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(fromVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(toVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Target = target.Trim();
        FromVersion = fromVersion.Trim();
        ToVersion = toVersion.Trim();
        Description = description.Trim();
    }

    public string Target { get; init; }

    public string FromVersion { get; init; }

    public string ToVersion { get; init; }

    public string Description { get; init; }
}

public sealed record ProjectMigrationReport
{
    public ProjectMigrationReport(
        string sourcePackageSchemaVersion,
        string targetPackageSchemaVersion,
        string sourceDocumentSchemaVersion,
        string targetDocumentSchemaVersion,
        ImmutableArray<ProjectMigrationStepRecord> appliedSteps = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePackageSchemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPackageSchemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDocumentSchemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDocumentSchemaVersion);

        SourcePackageSchemaVersion = sourcePackageSchemaVersion.Trim();
        TargetPackageSchemaVersion = targetPackageSchemaVersion.Trim();
        SourceDocumentSchemaVersion = sourceDocumentSchemaVersion.Trim();
        TargetDocumentSchemaVersion = targetDocumentSchemaVersion.Trim();
        AppliedSteps = ImmutableArrayEquality.Normalize(appliedSteps);
    }

    public string SourcePackageSchemaVersion { get; init; }

    public string TargetPackageSchemaVersion { get; init; }

    public string SourceDocumentSchemaVersion { get; init; }

    public string TargetDocumentSchemaVersion { get; init; }

    public ImmutableArray<ProjectMigrationStepRecord> AppliedSteps { get; init; }

    public bool Equals(ProjectMigrationReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SourcePackageSchemaVersion, other.SourcePackageSchemaVersion, StringComparison.Ordinal)
            && string.Equals(TargetPackageSchemaVersion, other.TargetPackageSchemaVersion, StringComparison.Ordinal)
            && string.Equals(SourceDocumentSchemaVersion, other.SourceDocumentSchemaVersion, StringComparison.Ordinal)
            && string.Equals(TargetDocumentSchemaVersion, other.TargetDocumentSchemaVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(AppliedSteps, other.AppliedSteps);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SourcePackageSchemaVersion, StringComparer.Ordinal);
        hash.Add(TargetPackageSchemaVersion, StringComparer.Ordinal);
        hash.Add(SourceDocumentSchemaVersion, StringComparer.Ordinal);
        hash.Add(TargetDocumentSchemaVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(AppliedSteps));
        return hash.ToHashCode();
    }
}

public sealed record MigratedJsonPayload
{
    public MigratedJsonPayload(
        string json,
        string sourceVersion,
        string targetVersion,
        ImmutableArray<ProjectMigrationStepRecord> steps = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetVersion);

        Json = json;
        SourceVersion = sourceVersion.Trim();
        TargetVersion = targetVersion.Trim();
        Steps = ImmutableArrayEquality.Normalize(steps);
    }

    public string Json { get; init; }

    public string SourceVersion { get; init; }

    public string TargetVersion { get; init; }

    public ImmutableArray<ProjectMigrationStepRecord> Steps { get; init; }

    public bool Equals(MigratedJsonPayload? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(Json, other.Json, StringComparison.Ordinal)
            && string.Equals(SourceVersion, other.SourceVersion, StringComparison.Ordinal)
            && string.Equals(TargetVersion, other.TargetVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Steps, other.Steps);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Json, StringComparer.Ordinal);
        hash.Add(SourceVersion, StringComparer.Ordinal);
        hash.Add(TargetVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Steps));
        return hash.ToHashCode();
    }
}
