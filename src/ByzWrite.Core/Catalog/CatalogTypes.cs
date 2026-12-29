using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Catalog;

public enum CatalogTier
{
    MinimalVertical = 0,
    ExtendedPlanned = 1,
}

public enum SignCategory
{
    IntervalBase = 0,
    IntervalCompound = 1,
    TimeSign = 2,
    QualitySign = 3,
    Fthora = 4,
    Accidental = 5,
    Martyria = 6,
    IsonIndicator = 7,
    MeasureAndBreath = 8,
    TempoSign = 9,
}

public enum EditingSupportStatus
{
    Supported = 0,
    Planned = 1,
    PendingSpec = 2,
    Unsupported = 3,
}

public enum DisplaySupportStatus
{
    Validated = 0,
    MappedUnverified = 1,
    Planned = 2,
    Unsupported = 3,
}

public enum PlaybackSupportStatus
{
    MinimalProfile = 0,
    PlannedS09 = 1,
    NotApplicable = 2,
    PendingSpec = 3,
    ExtendedProfile = 4,
    OrnamentalNoOp = 5,
}

public enum AiSupportStatus
{
    TargetV1 = 0,
    PlannedExtended = 1,
    OutOfScopeV1 = 2,
}

public sealed record SupportStatus(
    EditingSupportStatus Editing,
    DisplaySupportStatus Display,
    PlaybackSupportStatus Playback,
    AiSupportStatus Ai);

public sealed record CompatibilityRules
{
    public CompatibilityRules(
        bool canBeClusterBase,
        bool canBeComponent,
        int maxPerCluster,
        ImmutableArray<SignId> mutuallyExclusiveWith = default,
        ImmutableArray<SignCategory> requiredBaseCategories = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxPerCluster);

        CanBeClusterBase = canBeClusterBase;
        CanBeComponent = canBeComponent;
        MaxPerCluster = maxPerCluster;
        MutuallyExclusiveWith = ImmutableArrayEquality.Normalize(mutuallyExclusiveWith);
        RequiredBaseCategories = ImmutableArrayEquality.Normalize(requiredBaseCategories);
    }

    public bool CanBeClusterBase { get; init; }

    public bool CanBeComponent { get; init; }

    public int MaxPerCluster { get; init; }

    public ImmutableArray<SignId> MutuallyExclusiveWith { get; init; }

    public ImmutableArray<SignCategory> RequiredBaseCategories { get; init; }

    public bool Equals(CompatibilityRules? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return CanBeClusterBase == other.CanBeClusterBase
            && CanBeComponent == other.CanBeComponent
            && MaxPerCluster == other.MaxPerCluster
            && ImmutableArrayEquality.SequenceEqual(MutuallyExclusiveWith, other.MutuallyExclusiveWith)
            && ImmutableArrayEquality.SequenceEqual(RequiredBaseCategories, other.RequiredBaseCategories);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CanBeClusterBase);
        hash.Add(CanBeComponent);
        hash.Add(MaxPerCluster);
        hash.Add(ImmutableArrayEquality.GetHashCode(MutuallyExclusiveWith));
        hash.Add(ImmutableArrayEquality.GetHashCode(RequiredBaseCategories));
        return hash.ToHashCode();
    }
}

public sealed record MinimalPlaybackHint
{
    public MinimalPlaybackHint(
        int? stepDelta = null,
        ImmutableArray<int> stepSequence = default,
        double? beatsDelta = null,
        int? durationDivisor = null,
        string? isonPitch = null,
        string? notes = null)
    {
        StepDelta = stepDelta;
        StepSequence = ImmutableArrayEquality.Normalize(stepSequence);
        BeatsDelta = beatsDelta;
        DurationDivisor = durationDivisor;
        IsonPitch = isonPitch;
        Notes = notes;
    }

    public int? StepDelta { get; init; }

    public ImmutableArray<int> StepSequence { get; init; }

    public double? BeatsDelta { get; init; }

    public int? DurationDivisor { get; init; }

    public string? IsonPitch { get; init; }

    public string? Notes { get; init; }

    public bool Equals(MinimalPlaybackHint? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return StepDelta == other.StepDelta
            && ImmutableArrayEquality.SequenceEqual(StepSequence, other.StepSequence)
            && Nullable.Equals(BeatsDelta, other.BeatsDelta)
            && DurationDivisor == other.DurationDivisor
            && string.Equals(IsonPitch, other.IsonPitch, StringComparison.Ordinal)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(StepDelta);
        hash.Add(ImmutableArrayEquality.GetHashCode(StepSequence));
        hash.Add(BeatsDelta);
        hash.Add(DurationDivisor);
        hash.Add(IsonPitch, StringComparer.Ordinal);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record ShortcutHint
{
    public ShortcutHint(
        string mode,
        string physicalKey,
        ImmutableArray<string> modifiers = default,
        bool provisional = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(physicalKey);

        Mode = mode;
        PhysicalKey = physicalKey;
        Modifiers = ImmutableArrayEquality.Normalize(modifiers);
        Provisional = provisional;
    }

    public string Mode { get; init; }

    public string PhysicalKey { get; init; }

    public ImmutableArray<string> Modifiers { get; init; }

    public bool Provisional { get; init; }

    public bool Equals(ShortcutHint? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(Mode, other.Mode, StringComparison.Ordinal)
            && string.Equals(PhysicalKey, other.PhysicalKey, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Modifiers, other.Modifiers)
            && Provisional == other.Provisional;
    }

    public override int GetHashCode()
        => HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(Mode),
            StringComparer.Ordinal.GetHashCode(PhysicalKey),
            ImmutableArrayEquality.GetHashCode(Modifiers),
            Provisional);
}

public sealed record EzReference
{
    public EzReference(
        string subFontId,
        string character,
        int charCode,
        ImmutableArray<string> contextualChars = default,
        bool verifiedInProbe = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subFontId);
        ArgumentException.ThrowIfNullOrWhiteSpace(character);

        SubFontId = subFontId;
        Character = character;
        CharCode = charCode;
        ContextualChars = ImmutableArrayEquality.Normalize(contextualChars);
        VerifiedInProbe = verifiedInProbe;
    }

    public string SubFontId { get; init; }

    public string Character { get; init; }

    public int CharCode { get; init; }

    public ImmutableArray<string> ContextualChars { get; init; }

    public bool VerifiedInProbe { get; init; }

    public bool Equals(EzReference? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SubFontId, other.SubFontId, StringComparison.Ordinal)
            && string.Equals(Character, other.Character, StringComparison.Ordinal)
            && CharCode == other.CharCode
            && ImmutableArrayEquality.SequenceEqual(ContextualChars, other.ContextualChars)
            && VerifiedInProbe == other.VerifiedInProbe;
    }

    public override int GetHashCode()
        => HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(SubFontId),
            StringComparer.Ordinal.GetHashCode(Character),
            CharCode,
            ImmutableArrayEquality.GetHashCode(ContextualChars),
            VerifiedInProbe);
}

public enum IssueSeverity
{
    BlockerForM0 = 0,
    RequiredBeforeS03 = 1,
    RequiredBeforeS09 = 2,
    RequiredBeforeS11 = 3,
    RequiredBeforeM5 = 4,
    Info = 5,
}

public enum IssueOwner
{
    Author = 0,
    Engineering = 1,
    Joint = 2,
}

public enum IssueStatus
{
    Open = 0,
    Deferred = 1,
    Resolved = 2,
}

public sealed record CatalogIssue
{
    public CatalogIssue(
        string issueId,
        string title,
        IssueSeverity severity,
        IssueOwner owner,
        ImmutableArray<string> affectedSignIds,
        string description,
        string resolutionCriteria,
        IssueStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(issueId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(resolutionCriteria);

        IssueId = issueId;
        Title = title;
        Severity = severity;
        Owner = owner;
        AffectedSignIds = ImmutableArrayEquality.Normalize(affectedSignIds);
        Description = description;
        ResolutionCriteria = resolutionCriteria;
        Status = status;
    }

    public string IssueId { get; init; }

    public string Title { get; init; }

    public IssueSeverity Severity { get; init; }

    public IssueOwner Owner { get; init; }

    public ImmutableArray<string> AffectedSignIds { get; init; }

    public string Description { get; init; }

    public string ResolutionCriteria { get; init; }

    public IssueStatus Status { get; init; }

    public bool Equals(CatalogIssue? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(IssueId, other.IssueId, StringComparison.Ordinal)
            && string.Equals(Title, other.Title, StringComparison.Ordinal)
            && Severity == other.Severity
            && Owner == other.Owner
            && ImmutableArrayEquality.SequenceEqual(AffectedSignIds, other.AffectedSignIds)
            && string.Equals(Description, other.Description, StringComparison.Ordinal)
            && string.Equals(ResolutionCriteria, other.ResolutionCriteria, StringComparison.Ordinal)
            && Status == other.Status;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(IssueId, StringComparer.Ordinal);
        hash.Add(Title, StringComparer.Ordinal);
        hash.Add(Severity);
        hash.Add(Owner);
        hash.Add(ImmutableArrayEquality.GetHashCode(AffectedSignIds));
        hash.Add(Description, StringComparer.Ordinal);
        hash.Add(ResolutionCriteria, StringComparer.Ordinal);
        hash.Add(Status);
        return hash.ToHashCode();
    }
}

public sealed record CatalogSignEntry
{
    public CatalogSignEntry(
        SignId signId,
        CatalogTier tier,
        SignCategory category,
        SemanticRole semanticRole,
        string nameEn,
        string nameRo,
        string nameEl,
        string visualExample,
        ImmutableArray<AnchorRole> allowedAnchorRoles,
        CompatibilityRules compatibility,
        SupportStatus status,
        ImmutableArray<string> openIssueIds = default,
        MinimalPlaybackHint? minimalPlaybackHint = null,
        ShortcutHint? defaultShortcut = null,
        EzReference? ezReference = null,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nameEn);
        ArgumentException.ThrowIfNullOrWhiteSpace(nameRo);
        ArgumentException.ThrowIfNullOrWhiteSpace(nameEl);
        ArgumentException.ThrowIfNullOrWhiteSpace(visualExample);
        ArgumentNullException.ThrowIfNull(compatibility);
        ArgumentNullException.ThrowIfNull(status);

        SignId = signId;
        Tier = tier;
        Category = category;
        SemanticRole = semanticRole;
        NameEn = nameEn;
        NameRo = nameRo;
        NameEl = nameEl;
        VisualExample = visualExample;
        AllowedAnchorRoles = ImmutableArrayEquality.Normalize(allowedAnchorRoles);
        Compatibility = compatibility;
        Status = status;
        OpenIssueIds = ImmutableArrayEquality.Normalize(openIssueIds);
        MinimalPlaybackHint = minimalPlaybackHint;
        DefaultShortcut = defaultShortcut;
        EzReference = ezReference;
        Notes = notes;
    }

    public SignId SignId { get; init; }

    public CatalogTier Tier { get; init; }

    public SignCategory Category { get; init; }

    public SemanticRole SemanticRole { get; init; }

    public string NameEn { get; init; }

    public string NameRo { get; init; }

    public string NameEl { get; init; }

    public string VisualExample { get; init; }

    public ImmutableArray<AnchorRole> AllowedAnchorRoles { get; init; }

    public CompatibilityRules Compatibility { get; init; }

    public SupportStatus Status { get; init; }

    public ImmutableArray<string> OpenIssueIds { get; init; }

    public MinimalPlaybackHint? MinimalPlaybackHint { get; init; }

    public ShortcutHint? DefaultShortcut { get; init; }

    public EzReference? EzReference { get; init; }

    public string? Notes { get; init; }

    public bool Equals(CatalogSignEntry? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return SignId == other.SignId
            && Tier == other.Tier
            && Category == other.Category
            && SemanticRole == other.SemanticRole
            && string.Equals(NameEn, other.NameEn, StringComparison.Ordinal)
            && string.Equals(NameRo, other.NameRo, StringComparison.Ordinal)
            && string.Equals(NameEl, other.NameEl, StringComparison.Ordinal)
            && string.Equals(VisualExample, other.VisualExample, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(AllowedAnchorRoles, other.AllowedAnchorRoles)
            && Equals(Compatibility, other.Compatibility)
            && Equals(Status, other.Status)
            && ImmutableArrayEquality.SequenceEqual(OpenIssueIds, other.OpenIssueIds)
            && Equals(MinimalPlaybackHint, other.MinimalPlaybackHint)
            && Equals(DefaultShortcut, other.DefaultShortcut)
            && Equals(EzReference, other.EzReference)
            && string.Equals(Notes, other.Notes, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SignId);
        hash.Add(Tier);
        hash.Add(Category);
        hash.Add(SemanticRole);
        hash.Add(NameEn, StringComparer.Ordinal);
        hash.Add(NameRo, StringComparer.Ordinal);
        hash.Add(NameEl, StringComparer.Ordinal);
        hash.Add(VisualExample, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(AllowedAnchorRoles));
        hash.Add(Compatibility);
        hash.Add(Status);
        hash.Add(ImmutableArrayEquality.GetHashCode(OpenIssueIds));
        hash.Add(MinimalPlaybackHint);
        hash.Add(DefaultShortcut);
        hash.Add(EzReference);
        hash.Add(Notes, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record NotationCatalog
{
    private readonly FrozenDictionary<SignId, CatalogSignEntry> _signsById;

    public NotationCatalog(
        string schemaVersion,
        string catalogVersion,
        string catalogId,
        string displayName,
        string description,
        ImmutableArray<CatalogSignEntry> signs,
        ImmutableArray<CatalogIssue> openIssues = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        SchemaVersion = schemaVersion;
        CatalogVersion = catalogVersion;
        CatalogId = catalogId;
        DisplayName = displayName;
        Description = description;
        Signs = ImmutableArrayEquality.Normalize(signs);
        OpenIssues = ImmutableArrayEquality.Normalize(openIssues);
        _signsById = Signs.ToFrozenDictionary(static s => s.SignId);
    }

    public string SchemaVersion { get; init; }

    public string CatalogVersion { get; init; }

    public string CatalogId { get; init; }

    public string DisplayName { get; init; }

    public string Description { get; init; }

    public ImmutableArray<CatalogSignEntry> Signs { get; init; }

    public ImmutableArray<CatalogIssue> OpenIssues { get; init; }

    public bool ContainsSign(SignId signId) => _signsById.ContainsKey(signId);

    public bool TryGetSign(SignId signId, out CatalogSignEntry? entry)
        => _signsById.TryGetValue(signId, out entry);

    public CatalogSignEntry? GetSign(SignId signId)
        => _signsById.TryGetValue(signId, out var entry) ? entry : null;

    public bool Equals(NotationCatalog? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
            && string.Equals(CatalogVersion, other.CatalogVersion, StringComparison.Ordinal)
            && string.Equals(CatalogId, other.CatalogId, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && string.Equals(Description, other.Description, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Signs, other.Signs)
            && ImmutableArrayEquality.SequenceEqual(OpenIssues, other.OpenIssues);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(CatalogVersion, StringComparer.Ordinal);
        hash.Add(CatalogId, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(Description, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Signs));
        hash.Add(ImmutableArrayEquality.GetHashCode(OpenIssues));
        return hash.ToHashCode();
    }
}
