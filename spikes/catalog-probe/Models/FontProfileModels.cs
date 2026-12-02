using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ByzWrite.Spikes.CatalogProbe.Models;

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

public static class FontProfileLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static (NotationFontProfile Profile, JsonDocument RawDoc) Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Font profile not found: {path}");
        }

        string json = File.ReadAllText(path);
        JsonDocument doc = JsonDocument.Parse(json);
        NotationFontProfile profile = JsonSerializer.Deserialize<NotationFontProfile>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Failed to deserialize NotationFontProfile.");
        return (profile, doc);
    }
}
