using System.Collections.Frozen;
using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Fonts;

public enum CompositionStrategy
{
    GeometricAnchors = 0,
    OpenTypeGpos = 1,
    Hybrid = 2,
}

public enum SubFontRole
{
    PrimaryNotation = 0,
    Fthora = 1,
    Special = 2,
    Martyria = 3,
    Ison = 4,
    LyricsText = 5,
}

public enum CmapMode
{
    Unicode = 0,
    LegacyAscii = 1,
    SymbolPua = 2,
}

public enum PlacementMode
{
    Advance = 0,
    BackstrikeFromBaseEnd = 1,
    BackstrikeFromBaseOrigin = 2,
    AnchorToBase = 3,
    OpenTypeMark = 4,
}

public enum AdvancePolicy
{
    UseFontAdvance = 0,
    ZeroAdvance = 1,
    ExplicitEm = 2,
}

public enum WidthClass
{
    Narrow = 0,
    Medium = 1,
    Wide = 2,
}

public enum NotationColorRole
{
    PrimaryInk = 0,
    RubricRed = 1,
    Accent = 2,
}

public enum CoordinateUnit
{
    Em = 0,
    Pt = 1,
}

public sealed record LicensingMetadata
{
    public LicensingMetadata(
        string licenseName,
        bool allowRedistribution,
        bool allowDocumentEmbedding,
        bool allowPdfEmbedding,
        string? licenseUrl = null,
        string? attributionNotice = null,
        string? notes = null,
        bool allowPdfOutlines = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(licenseName);

        LicenseName = licenseName.Trim();
        AllowRedistribution = allowRedistribution;
        AllowDocumentEmbedding = allowDocumentEmbedding;
        AllowPdfEmbedding = allowPdfEmbedding;
        AllowPdfOutlines = allowPdfOutlines;
        LicenseUrl = string.IsNullOrWhiteSpace(licenseUrl) ? null : licenseUrl.Trim();
        AttributionNotice = string.IsNullOrWhiteSpace(attributionNotice) ? null : attributionNotice;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes;
    }

    public string LicenseName { get; init; }

    public bool AllowRedistribution { get; init; }

    public bool AllowDocumentEmbedding { get; init; }

    public bool AllowPdfEmbedding { get; init; }

    public bool AllowPdfOutlines { get; init; }

    public string? LicenseUrl { get; init; }

    public string? AttributionNotice { get; init; }

    public string? Notes { get; init; }
}

public sealed record SubFontDescriptor
{
    public SubFontDescriptor(
        string subFontId,
        string fileName,
        string familyName,
        SubFontRole role,
        int unitsPerEm,
        CmapMode cmapMode,
        int? ascenderUnits = null,
        int? descenderUnits = null,
        double scaleFactor = 1.0,
        double baselineShiftEm = 0.0,
        string? sha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subFontId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(familyName);
        ArgumentOutOfRangeException.ThrowIfLessThan(unitsPerEm, 16);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scaleFactor);

        SubFontId = subFontId.Trim();
        FileName = fileName.Trim();
        FamilyName = familyName.Trim();
        Role = role;
        UnitsPerEm = unitsPerEm;
        CmapMode = cmapMode;
        AscenderUnits = ascenderUnits;
        DescenderUnits = descenderUnits;
        ScaleFactor = scaleFactor;
        BaselineShiftEm = baselineShiftEm;
        Sha256 = string.IsNullOrWhiteSpace(sha256) ? null : sha256.Trim().ToLowerInvariant();
    }

    public string SubFontId { get; init; }

    public string FileName { get; init; }

    public string FamilyName { get; init; }

    public SubFontRole Role { get; init; }

    public int UnitsPerEm { get; init; }

    public CmapMode CmapMode { get; init; }

    public int? AscenderUnits { get; init; }

    public int? DescenderUnits { get; init; }

    public double ScaleFactor { get; init; }

    public double BaselineShiftEm { get; init; }

    public string? Sha256 { get; init; }
}

public sealed record ProfileMetrics
{
    public ProfileMetrics(
        double defaultFontSizePt,
        double defaultClusterGapEm,
        double lyricsBaselineOffsetEm,
        double isonBaselineOffsetEm,
        double martyriaBaselineOffsetEm = 0.0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(defaultFontSizePt);
        ArgumentOutOfRangeException.ThrowIfNegative(defaultClusterGapEm);

        DefaultFontSizePt = defaultFontSizePt;
        DefaultClusterGapEm = defaultClusterGapEm;
        LyricsBaselineOffsetEm = lyricsBaselineOffsetEm;
        IsonBaselineOffsetEm = isonBaselineOffsetEm;
        MartyriaBaselineOffsetEm = martyriaBaselineOffsetEm;
    }

    public double DefaultFontSizePt { get; init; }

    public double DefaultClusterGapEm { get; init; }

    public double LyricsBaselineOffsetEm { get; init; }

    public double IsonBaselineOffsetEm { get; init; }

    public double MartyriaBaselineOffsetEm { get; init; }
}

public sealed record GlyphRef
{
    public GlyphRef(
        string subFontId,
        int? charCode = null,
        string? charHex = null,
        int? glyphId = null,
        ImmutableArray<int> sequence = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subFontId);

        SubFontId = subFontId.Trim();
        CharCode = charCode;
        CharHex = string.IsNullOrWhiteSpace(charHex) ? null : charHex.Trim();
        GlyphId = glyphId;
        Sequence = ImmutableArrayEquality.Normalize(sequence);
    }

    public string SubFontId { get; init; }

    public int? CharCode { get; init; }

    public string? CharHex { get; init; }

    public int? GlyphId { get; init; }

    public ImmutableArray<int> Sequence { get; init; }

    public bool Equals(GlyphRef? other)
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
            && CharCode == other.CharCode
            && string.Equals(CharHex, other.CharHex, StringComparison.Ordinal)
            && GlyphId == other.GlyphId
            && ImmutableArrayEquality.SequenceEqual(Sequence, other.Sequence);
    }

    public override int GetHashCode()
        => HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(SubFontId),
            CharCode,
            CharHex is null ? 0 : StringComparer.Ordinal.GetHashCode(CharHex),
            GlyphId,
            ImmutableArrayEquality.GetHashCode(Sequence));
}

public readonly record struct CoordinatePoint(
    double X,
    double Y,
    CoordinateUnit Unit = CoordinateUnit.Em);

public sealed record ContextualCondition
{
    public ContextualCondition(
        ImmutableArray<SignId> baseSignIds = default,
        ImmutableArray<SignId> presentComponentSignIds = default,
        ImmutableArray<SignId> previousSignIds = default,
        AnchorRole? anchorRole = null,
        WidthClass? baseWidthClass = null)
    {
        BaseSignIds = ImmutableArrayEquality.Normalize(baseSignIds);
        PresentComponentSignIds = ImmutableArrayEquality.Normalize(presentComponentSignIds);
        PreviousSignIds = ImmutableArrayEquality.Normalize(previousSignIds);
        AnchorRole = anchorRole;
        BaseWidthClass = baseWidthClass;
    }

    public ImmutableArray<SignId> BaseSignIds { get; init; }

    public ImmutableArray<SignId> PresentComponentSignIds { get; init; }

    public ImmutableArray<SignId> PreviousSignIds { get; init; }

    public AnchorRole? AnchorRole { get; init; }

    public WidthClass? BaseWidthClass { get; init; }

    public bool Equals(ContextualCondition? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ImmutableArrayEquality.SequenceEqual(BaseSignIds, other.BaseSignIds)
            && ImmutableArrayEquality.SequenceEqual(PresentComponentSignIds, other.PresentComponentSignIds)
            && ImmutableArrayEquality.SequenceEqual(PreviousSignIds, other.PreviousSignIds)
            && AnchorRole == other.AnchorRole
            && BaseWidthClass == other.BaseWidthClass;
    }

    public override int GetHashCode()
        => HashCode.Combine(
            ImmutableArrayEquality.GetHashCode(BaseSignIds),
            ImmutableArrayEquality.GetHashCode(PresentComponentSignIds),
            ImmutableArrayEquality.GetHashCode(PreviousSignIds),
            AnchorRole,
            BaseWidthClass);
}

public sealed record ContextualVariantRule
{
    public ContextualVariantRule(
        ContextualCondition when,
        GlyphRef glyph,
        int priority = 0,
        string? description = null,
        PlacementMode? placementMode = null,
        AdvancePolicy? advancePolicy = null,
        CoordinatePoint? offset = null)
    {
        ArgumentNullException.ThrowIfNull(when);
        ArgumentNullException.ThrowIfNull(glyph);

        When = when;
        Glyph = glyph;
        Priority = priority;
        Description = string.IsNullOrWhiteSpace(description) ? null : description;
        PlacementMode = placementMode;
        AdvancePolicy = advancePolicy;
        Offset = offset;
    }

    public string? Description { get; init; }

    public int Priority { get; init; }

    public ContextualCondition When { get; init; }

    public GlyphRef Glyph { get; init; }

    public PlacementMode? PlacementMode { get; init; }

    public AdvancePolicy? AdvancePolicy { get; init; }

    public CoordinatePoint? Offset { get; init; }
}

public sealed record SignMapping
{
    public SignMapping(
        SignId signId,
        GlyphRef defaultGlyph,
        PlacementMode placementMode,
        AdvancePolicy advancePolicy = AdvancePolicy.UseFontAdvance,
        double? explicitAdvanceEm = null,
        WidthClass? widthClass = null,
        CoordinatePoint? offset = null,
        CoordinatePoint? attachPoint = null,
        ImmutableDictionary<AnchorRole, CoordinatePoint>? anchors = null,
        ImmutableArray<ContextualVariantRule> contextualVariants = default,
        NotationColorRole defaultColorRole = NotationColorRole.PrimaryInk)
    {
        ArgumentNullException.ThrowIfNull(defaultGlyph);

        SignId = signId;
        DefaultGlyph = defaultGlyph;
        PlacementMode = placementMode;
        AdvancePolicy = advancePolicy;
        ExplicitAdvanceEm = explicitAdvanceEm;
        WidthClass = widthClass;
        Offset = offset;
        AttachPoint = attachPoint;
        Anchors = anchors ?? ImmutableDictionary<AnchorRole, CoordinatePoint>.Empty;
        ContextualVariants = ImmutableArrayEquality.Normalize(contextualVariants);
        DefaultColorRole = defaultColorRole;
    }

    public SignId SignId { get; init; }

    public GlyphRef DefaultGlyph { get; init; }

    public PlacementMode PlacementMode { get; init; }

    public AdvancePolicy AdvancePolicy { get; init; }

    public double? ExplicitAdvanceEm { get; init; }

    public WidthClass? WidthClass { get; init; }

    public CoordinatePoint? Offset { get; init; }

    public CoordinatePoint? AttachPoint { get; init; }

    public ImmutableDictionary<AnchorRole, CoordinatePoint> Anchors { get; init; }

    public ImmutableArray<ContextualVariantRule> ContextualVariants { get; init; }

    public NotationColorRole DefaultColorRole { get; init; }

    public bool Equals(SignMapping? other)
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
            && Equals(DefaultGlyph, other.DefaultGlyph)
            && PlacementMode == other.PlacementMode
            && AdvancePolicy == other.AdvancePolicy
            && Nullable.Equals(ExplicitAdvanceEm, other.ExplicitAdvanceEm)
            && WidthClass == other.WidthClass
            && Nullable.Equals(Offset, other.Offset)
            && Nullable.Equals(AttachPoint, other.AttachPoint)
            && AnchorsEqual(Anchors, other.Anchors)
            && ImmutableArrayEquality.SequenceEqual(ContextualVariants, other.ContextualVariants)
            && DefaultColorRole == other.DefaultColorRole;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SignId);
        hash.Add(DefaultGlyph);
        hash.Add(PlacementMode);
        hash.Add(AdvancePolicy);
        hash.Add(ExplicitAdvanceEm);
        hash.Add(WidthClass);
        hash.Add(Offset);
        hash.Add(AttachPoint);
        hash.Add(Anchors.Count);
        hash.Add(ImmutableArrayEquality.GetHashCode(ContextualVariants));
        hash.Add(DefaultColorRole);
        return hash.ToHashCode();
    }

    private static bool AnchorsEqual(
        ImmutableDictionary<AnchorRole, CoordinatePoint> left,
        ImmutableDictionary<AnchorRole, CoordinatePoint> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (var (key, value) in left)
        {
            if (!right.TryGetValue(key, out var otherValue) || value != otherValue)
            {
                return false;
            }
        }

        return true;
    }
}

public sealed record NotationFontProfile
{
    private readonly FrozenDictionary<SignId, SignMapping> _signsById;
    private readonly FrozenDictionary<string, SubFontDescriptor> _subFontsById;

    public NotationFontProfile(
        string schemaVersion,
        FontProfileId profileId,
        string profileVersion,
        string displayName,
        CompositionStrategy compositionStrategy,
        LicensingMetadata licensing,
        ImmutableArray<SubFontDescriptor> subFonts,
        ProfileMetrics metrics,
        ImmutableArray<SignMapping> signs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(licensing);
        ArgumentNullException.ThrowIfNull(metrics);

        SchemaVersion = schemaVersion.Trim();
        ProfileId = profileId;
        ProfileVersion = profileVersion.Trim();
        DisplayName = displayName.Trim();
        CompositionStrategy = compositionStrategy;
        Licensing = licensing;
        SubFonts = ImmutableArrayEquality.Normalize(subFonts);
        Metrics = metrics;
        Signs = ImmutableArrayEquality.Normalize(signs);

        _subFontsById = SubFonts.ToFrozenDictionary(static s => s.SubFontId, StringComparer.Ordinal);
        _signsById = Signs.ToFrozenDictionary(static s => s.SignId);
    }

    public string SchemaVersion { get; init; }

    public FontProfileId ProfileId { get; init; }

    public string ProfileVersion { get; init; }

    public string DisplayName { get; init; }

    public CompositionStrategy CompositionStrategy { get; init; }

    public LicensingMetadata Licensing { get; init; }

    public ImmutableArray<SubFontDescriptor> SubFonts { get; init; }

    public ProfileMetrics Metrics { get; init; }

    public ImmutableArray<SignMapping> Signs { get; init; }

    public bool ContainsSign(SignId signId) => _signsById.ContainsKey(signId);

    public bool TryGetSign(SignId signId, out SignMapping? mapping)
        => _signsById.TryGetValue(signId, out mapping);

    public SignMapping? GetSign(SignId signId)
        => _signsById.TryGetValue(signId, out var mapping) ? mapping : null;

    public bool TryGetSubFont(string subFontId, out SubFontDescriptor? descriptor)
    {
        if (string.IsNullOrWhiteSpace(subFontId))
        {
            descriptor = null;
            return false;
        }

        return _subFontsById.TryGetValue(subFontId, out descriptor);
    }

    public bool Equals(NotationFontProfile? other)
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
            && ProfileId == other.ProfileId
            && string.Equals(ProfileVersion, other.ProfileVersion, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && CompositionStrategy == other.CompositionStrategy
            && Equals(Licensing, other.Licensing)
            && ImmutableArrayEquality.SequenceEqual(SubFonts, other.SubFonts)
            && Equals(Metrics, other.Metrics)
            && ImmutableArrayEquality.SequenceEqual(Signs, other.Signs);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(ProfileId);
        hash.Add(ProfileVersion, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(CompositionStrategy);
        hash.Add(Licensing);
        hash.Add(ImmutableArrayEquality.GetHashCode(SubFonts));
        hash.Add(Metrics);
        hash.Add(ImmutableArrayEquality.GetHashCode(Signs));
        return hash.ToHashCode();
    }
}
