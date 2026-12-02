using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ByzWrite.Spikes.CatalogProbe.Models;

public enum CatalogTier
{
    MinimalVertical,
    ExtendedPlanned
}

public enum SignCategory
{
    IntervalBase,
    IntervalCompound,
    TimeSign,
    QualitySign,
    Fthora,
    Accidental,
    Martyria,
    IsonIndicator,
    MeasureAndBreath,
    TempoSign
}

public enum SemanticRole
{
    BaseNeume,
    AttachedComponent,
    MartyriaBase,
    MartyriaComponent,
    IsonIndicator,
    StandaloneMark
}

public enum EditingSupportStatus
{
    Supported,
    Planned,
    PendingSpec,
    Unsupported
}

public enum DisplaySupportStatus
{
    Validated,
    MappedUnverified,
    Planned,
    Unsupported
}

public enum PlaybackSupportStatus
{
    MinimalProfile,
    PlannedS09,
    NotApplicable,
    PendingSpec
}

public enum AiSupportStatus
{
    TargetV1,
    PlannedExtended,
    OutOfScopeV1
}

public enum IssueSeverity
{
    BlockerForM0,
    RequiredBeforeS03,
    RequiredBeforeS09,
    RequiredBeforeS11,
    RequiredBeforeM5,
    Info
}

public enum IssueOwner
{
    Author,
    Engineering,
    Joint
}

public enum IssueStatus
{
    Open,
    Deferred,
    Resolved
}

public sealed record NotationCatalog(
    string SchemaVersion,
    string CatalogVersion,
    string CatalogId,
    string DisplayName,
    string Description,
    ImmutableArray<CatalogSignEntry> Signs,
    ImmutableArray<CatalogIssue> OpenIssues);

public sealed record CatalogSignEntry(
    string SignId,
    CatalogTier Tier,
    SignCategory Category,
    SemanticRole SemanticRole,
    string NameEn,
    string NameRo,
    string NameEl,
    string VisualExample,
    ImmutableArray<string> AllowedAnchorRoles,
    CompatibilityRules Compatibility,
    SupportStatus Status,
    ImmutableArray<string> OpenIssueIds,
    MinimalPlaybackHint? MinimalPlaybackHint = null,
    ShortcutHint? DefaultShortcut = null,
    EzReference? EzReference = null,
    string? Notes = null);

public sealed record CompatibilityRules(
    bool CanBeClusterBase,
    bool CanBeComponent,
    int MaxPerCluster,
    ImmutableArray<string> MutuallyExclusiveWith,
    ImmutableArray<SignCategory>? RequiredBaseCategories = null);

public sealed record SupportStatus(
    EditingSupportStatus Editing,
    DisplaySupportStatus Display,
    PlaybackSupportStatus Playback,
    AiSupportStatus Ai);

public sealed record MinimalPlaybackHint(
    int? StepDelta = null,
    ImmutableArray<int>? StepSequence = null,
    double? BeatsDelta = null,
    int? DurationDivisor = null,
    string? IsonPitch = null,
    string? Notes = null);

public sealed record ShortcutHint(
    string Mode,
    string PhysicalKey,
    ImmutableArray<string> Modifiers,
    bool Provisional);

public sealed record EzReference(
    string SubFontId,
    string Char,
    int CharCode,
    ImmutableArray<string>? ContextualChars = null,
    bool VerifiedInProbe = false);

public sealed record CatalogIssue(
    string IssueId,
    string Title,
    IssueSeverity Severity,
    IssueOwner Owner,
    ImmutableArray<string> AffectedSignIds,
    string Description,
    string ResolutionCriteria,
    IssueStatus Status);

public static class CatalogLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static (NotationCatalog Catalog, JsonDocument RawDoc) Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Catalog not found: {path}");
        }

        string json = File.ReadAllText(path);
        JsonDocument doc = JsonDocument.Parse(json);
        NotationCatalog catalog = JsonSerializer.Deserialize<NotationCatalog>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Failed to deserialize NotationCatalog.");
        return (catalog, doc);
    }
}
