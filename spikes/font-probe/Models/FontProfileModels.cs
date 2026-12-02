using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ByzWrite.Spikes.FontProbe.Models;

public enum CompositionStrategy
{
    GeometricAnchors,
    OpenTypeGpos,
    Hybrid
}

public enum SubFontRole
{
    PrimaryNotation,
    Fthora,
    Special,
    Martyria,
    Ison,
    LyricsText
}

public enum CmapMode
{
    Unicode,
    LegacyAscii,
    SymbolPua
}

public enum PlacementMode
{
    Advance,
    BackstrikeFromBaseEnd,
    BackstrikeFromBaseOrigin,
    AnchorToBase,
    OpenTypeMark
}

public enum AdvancePolicy
{
    UseFontAdvance,
    ZeroAdvance,
    ExplicitEm
}

public enum WidthClass
{
    Narrow,
    Medium,
    Wide
}

public enum AnchorRole
{
    [JsonPropertyName("above")]
    Above,
    [JsonPropertyName("below")]
    Below,
    [JsonPropertyName("right")]
    Right,
    [JsonPropertyName("left")]
    Left,
    [JsonPropertyName("center")]
    Center,
    [JsonPropertyName("topRight")]
    TopRight,
    [JsonPropertyName("bottomRight")]
    BottomRight,
    [JsonPropertyName("ison")]
    Ison,
    [JsonPropertyName("lyrics")]
    Lyrics
}

public enum ColorRole
{
    PrimaryInk,
    RubricRed,
    Accent
}

public enum CoordinateUnit
{
    [JsonPropertyName("em")]
    Em,
    [JsonPropertyName("pt")]
    Pt
}

public sealed record NotationFontProfile(
    string SchemaVersion,
    string ProfileId,
    string ProfileVersion,
    string DisplayName,
    CompositionStrategy CompositionStrategy,
    LicensingMetadata Licensing,
    ImmutableArray<SubFontDescriptor> SubFonts,
    ProfileMetrics Metrics,
    ImmutableDictionary<string, SignMapping> Signs);

public sealed record LicensingMetadata(
    string LicenseName,
    string? LicenseUrl,
    bool AllowRedistribution,
    bool AllowDocumentEmbedding,
    bool AllowPdfEmbedding,
    string? AttributionNotice,
    string? Notes);

public sealed record SubFontDescriptor(
    string SubFontId,
    string FileName,
    string FamilyName,
    SubFontRole Role,
    int UnitsPerEm,
    int? AscenderUnits,
    int? DescenderUnits,
    CmapMode CmapMode,
    float ScaleFactor = 1.0f,
    float BaselineShiftEm = 0.0f,
    string? Sha256 = null);

public sealed record ProfileMetrics(
    float DefaultFontSizePt,
    float DefaultClusterGapEm,
    float LyricsBaselineOffsetEm,
    float IsonBaselineOffsetEm,
    float MartyriaBaselineOffsetEm = 0.0f);

public sealed record GlyphRef(
    string SubFontId,
    int? CharCode,
    string? CharHex,
    int? GlyphId,
    ImmutableArray<int>? Sequence);

public sealed record CoordinatePoint(
    float X,
    float Y,
    CoordinateUnit Unit = CoordinateUnit.Em);

public sealed record ContextualCondition(
    ImmutableArray<string>? BaseSignIds,
    ImmutableArray<string>? PresentComponentSignIds,
    ImmutableArray<string>? PreviousSignIds,
    AnchorRole? AnchorRole,
    WidthClass? BaseWidthClass);

public sealed record ContextualVariantRule(
    string? Description,
    int Priority,
    ContextualCondition When,
    GlyphRef Glyph,
    PlacementMode? PlacementMode,
    AdvancePolicy? AdvancePolicy,
    CoordinatePoint? Offset);

public sealed record SignMapping(
    GlyphRef DefaultGlyph,
    PlacementMode PlacementMode,
    AdvancePolicy AdvancePolicy = AdvancePolicy.UseFontAdvance,
    float? ExplicitAdvanceEm = null,
    WidthClass? WidthClass = null,
    CoordinatePoint? Offset = null,
    CoordinatePoint? AttachPoint = null,
    ImmutableDictionary<AnchorRole, CoordinatePoint>? Anchors = null,
    ImmutableArray<ContextualVariantRule>? ContextualVariants = null,
    ColorRole DefaultColorRole = ColorRole.PrimaryInk);

public static class ProfileLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    public static NotationFontProfile LoadAndValidate(string profilePath)
    {
        if (!File.Exists(profilePath))
        {
            throw new FileNotFoundException($"Font profile not found: {profilePath}");
        }

        string json = File.ReadAllText(profilePath);
        using JsonDocument doc = JsonDocument.Parse(json);

        NotationFontProfile profile = JsonSerializer.Deserialize<NotationFontProfile>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Failed to deserialize NotationFontProfile.");

        ImmutableArray<string> errors = ProfileValidator.Validate(profile, doc.RootElement);
        if (!errors.IsEmpty)
        {
            throw new InvalidOperationException(
                "NotationFontProfile validation failed:\n - " + string.Join("\n - ", errors));
        }

        return profile;
    }
}

public static partial class ProfileValidator
{
    private static readonly Regex SemVerRegex = SemVerPattern();
    private static readonly Regex ProfileIdRegex = ProfileIdPattern();
    private static readonly Regex SubFontIdRegex = SubFontIdPattern();
    private static readonly Regex SignIdRegex = SignIdPattern();
    private static readonly Regex Sha256Regex = Sha256Pattern();
    private static readonly Regex CharHexRegex = CharHexPattern();

    private static readonly HashSet<string> AllowedRootProperties = new(StringComparer.Ordinal)
    {
        "schemaVersion", "profileId", "profileVersion", "displayName",
        "compositionStrategy", "licensing", "subFonts", "metrics", "signs"
    };

    private static readonly HashSet<string> RequiredRootProperties = new(StringComparer.Ordinal)
    {
        "schemaVersion", "profileId", "profileVersion", "displayName",
        "compositionStrategy", "licensing", "subFonts", "metrics", "signs"
    };

    public static ImmutableArray<string> Validate(NotationFontProfile profile, JsonElement root)
    {
        var errors = ImmutableArray.CreateBuilder<string>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Root JSON value must be an object.");
            return errors.ToImmutable();
        }

        foreach (string req in RequiredRootProperties)
        {
            if (!root.TryGetProperty(req, out _))
            {
                errors.Add($"Missing required root property '{req}'.");
            }
        }

        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (!AllowedRootProperties.Contains(prop.Name))
            {
                errors.Add($"Unexpected root property '{prop.Name}'.");
            }
        }

        if (!SemVerRegex.IsMatch(profile.SchemaVersion))
        {
            errors.Add($"Invalid schemaVersion '{profile.SchemaVersion}'.");
        }

        if (!ProfileIdRegex.IsMatch(profile.ProfileId))
        {
            errors.Add($"Invalid profileId '{profile.ProfileId}'.");
        }

        if (!SemVerRegex.IsMatch(profile.ProfileVersion))
        {
            errors.Add($"Invalid profileVersion '{profile.ProfileVersion}'.");
        }

        if (string.IsNullOrWhiteSpace(profile.DisplayName))
        {
            errors.Add("displayName must not be empty.");
        }

        if (profile.SubFonts.IsDefaultOrEmpty)
        {
            errors.Add("subFonts must contain at least one sub-font.");
        }

        var subFontIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (SubFontDescriptor sf in profile.SubFonts)
        {
            if (!SubFontIdRegex.IsMatch(sf.SubFontId))
            {
                errors.Add($"Invalid subFontId '{sf.SubFontId}'.");
            }
            if (!subFontIds.Add(sf.SubFontId))
            {
                errors.Add($"Duplicate subFontId '{sf.SubFontId}'.");
            }
            if (sf.UnitsPerEm < 16)
            {
                errors.Add($"SubFont '{sf.SubFontId}' unitsPerEm must be >= 16.");
            }
            if (sf.ScaleFactor <= 0)
            {
                errors.Add($"SubFont '{sf.SubFontId}' scaleFactor must be > 0.");
            }
            if (sf.Sha256 is not null && !Sha256Regex.IsMatch(sf.Sha256))
            {
                errors.Add($"SubFont '{sf.SubFontId}' has invalid sha256 '{sf.Sha256}'.");
            }
        }

        if (profile.Metrics.DefaultFontSizePt <= 0)
        {
            errors.Add("metrics.defaultFontSizePt must be > 0.");
        }

        if (profile.Metrics.DefaultClusterGapEm < 0)
        {
            errors.Add("metrics.defaultClusterGapEm must be >= 0.");
        }

        if (profile.Signs.Count == 0)
        {
            errors.Add("signs must contain at least one sign mapping.");
        }

        foreach ((string signId, SignMapping mapping) in profile.Signs)
        {
            if (!SignIdRegex.IsMatch(signId))
            {
                errors.Add($"Invalid signId '{signId}'.");
            }

            ValidateGlyphRef($"signs.{signId}.defaultGlyph", mapping.DefaultGlyph, subFontIds, errors);

            if (mapping.ContextualVariants is { IsDefaultOrEmpty: false } variants)
            {
                for (int i = 0; i < variants.Length; i++)
                {
                    ContextualVariantRule rule = variants[i];
                    ValidateGlyphRef($"signs.{signId}.contextualVariants[{i}].glyph", rule.Glyph, subFontIds, errors);
                }
            }
        }

        return errors.ToImmutable();
    }

    private static void ValidateGlyphRef(
        string path,
        GlyphRef glyph,
        HashSet<string> validSubFontIds,
        ImmutableArray<string>.Builder errors)
    {
        if (!validSubFontIds.Contains(glyph.SubFontId))
        {
            errors.Add($"{path}.subFontId '{glyph.SubFontId}' does not exist in subFonts.");
        }

        bool hasTarget = glyph.CharCode.HasValue
            || glyph.GlyphId.HasValue
            || (glyph.Sequence is { IsDefaultOrEmpty: false });

        if (!hasTarget)
        {
            errors.Add($"{path} must specify at least one of charCode, glyphId, or sequence.");
        }

        if (glyph.CharHex is not null && !CharHexRegex.IsMatch(glyph.CharHex))
        {
            errors.Add($"{path}.charHex '{glyph.CharHex}' does not match ^U\\+[0-9A-F]{{4,6}}$.");
        }
    }

    [GeneratedRegex("^[0-9]+\\.[0-9]+\\.[0-9]+$")]
    private static partial Regex SemVerPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{1,63}$")]
    private static partial Regex ProfileIdPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{1,31}$")]
    private static partial Regex SubFontIdPattern();

    [GeneratedRegex("^[a-z0-9]+(\\.[a-z0-9_-]+)+$")]
    private static partial Regex SignIdPattern();

    [GeneratedRegex("^[a-fA-F0-9]{64}$")]
    private static partial Regex Sha256Pattern();

    [GeneratedRegex("^U\\+[0-9A-F]{4,6}$")]
    private static partial Regex CharHexPattern();
}
