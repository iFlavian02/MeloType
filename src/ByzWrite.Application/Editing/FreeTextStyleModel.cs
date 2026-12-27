using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public sealed record FreeTextStylePreset(
    StyleId StyleId,
    string Name,
    string FontFamily,
    double FontSizePt,
    string ColorHex,
    bool IsBold,
    bool IsItalic,
    bool IsUnderline)
{
    public TextStyle ToTextStyle()
        => new(StyleId, Name, FontFamily, FontSizePt, ColorHex, IsBold, IsItalic, IsUnderline);
}

public sealed record FreeTextColorPreset(
    string Name,
    string ColorHex);

/// <summary>
/// Pure helper model for Free Text Mode style presets, formatting toggles, and deterministic
/// <see cref="TextStyle"/> resolution within <see cref="DocumentStyles"/>.
/// </summary>
public static class FreeTextStyleModel
{
    private const string VariantIdPrefix = "text.ft.";

    public static StyleId BodyStyleId => DocumentStyles.BuiltinTextStyleId;

    public static StyleId HeadingStyleId { get; } = new("text.heading");

    public static StyleId RubricStyleId { get; } = new("text.rubric");

    public static StyleId EmphasisStyleId { get; } = new("text.emphasis");

    public static StyleId StrongStyleId { get; } = new("text.strong");

    public static ImmutableArray<FreeTextStylePreset> DefaultStylePresets { get; } =
    [
        new(BodyStyleId, "Body Text", "Noto Serif", 11.0, "#1A1A1A", false, false, false),
        new(HeadingStyleId, "Heading", "Noto Serif", 15.0, "#1A1A1A", true, false, false),
        new(RubricStyleId, "Rubric", "Noto Serif", 11.0, "#B3261E", false, true, false),
        new(EmphasisStyleId, "Emphasis", "Noto Serif", 11.0, "#1A1A1A", false, true, false),
        new(StrongStyleId, "Strong", "Noto Serif", 11.0, "#1A1A1A", true, false, false),
    ];

    public static ImmutableArray<FreeTextColorPreset> DefaultColorPresets { get; } =
    [
        new("Ink", "#1A1A1A"),
        new("Rubric", "#B3261E"),
        new("Blue", "#1D4ED8"),
        new("Forest", "#166534"),
    ];

    public static ImmutableArray<FreeTextStylePreset> GetStylePresets(DocumentStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var builder = ImmutableArray.CreateBuilder<FreeTextStylePreset>();
        var seenIds = new HashSet<StyleId>();

        foreach (var preset in DefaultStylePresets)
        {
            seenIds.Add(preset.StyleId);
            var existing = styles.ResolveTextStyle(preset.StyleId);
            builder.Add(existing is not null ? FromTextStyle(existing) : preset);
        }

        foreach (var style in styles.TextStyles)
        {
            if (style.Id == DocumentStyles.BuiltinLyricsTextStyleId ||
                seenIds.Contains(style.Id) ||
                style.Id.Value.StartsWith(VariantIdPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            seenIds.Add(style.Id);
            var resolved = styles.ResolveTextStyle(style.Id) ?? style;
            builder.Add(FromTextStyle(resolved));
        }

        return builder.ToImmutable();
    }

    public static bool TryResolvePresetStyle(DocumentStyles styles, StyleId styleId, out TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(styles);

        if (styles.ResolveTextStyle(styleId) is { } existing)
        {
            style = existing;
            return true;
        }

        foreach (var preset in DefaultStylePresets)
        {
            if (preset.StyleId == styleId)
            {
                var baseDefault = styles.ResolveTextStyle(styles.DefaultTextStyleId);
                var fontFamily = baseDefault?.FontFamily ?? preset.FontFamily;
                style = preset.ToTextStyle() with { FontFamily = fontFamily };
                return true;
            }
        }

        style = null!;
        return false;
    }

    public static TextStyle ResolveDefaultTextStyle(DocumentStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);

        return styles.ResolveTextStyle(styles.DefaultTextStyleId)
            ?? (styles.TextStyles.Length > 0
                ? styles.ResolveTextStyle(styles.TextStyles[0].Id) ?? styles.TextStyles[0]
                : DefaultStylePresets[0].ToTextStyle());
    }

    public static TextStyle ResolveOrBuildVariantStyle(
        DocumentStyles styles,
        TextStyle baseStyle,
        bool? isBold = null,
        bool? isItalic = null,
        bool? isUnderline = null,
        string? colorHex = null,
        double? fontSizePt = null)
    {
        ArgumentNullException.ThrowIfNull(styles);
        ArgumentNullException.ThrowIfNull(baseStyle);

        var targetBold = isBold ?? baseStyle.IsBold;
        var targetItalic = isItalic ?? baseStyle.IsItalic;
        var targetUnderline = isUnderline ?? baseStyle.IsUnderline;
        var targetColor = NormalizeColorHex(colorHex ?? baseStyle.ColorHex);
        var targetSize = fontSizePt ?? baseStyle.FontSizePt;

        foreach (var existing in styles.TextStyles)
        {
            if (existing.Id == DocumentStyles.BuiltinLyricsTextStyleId)
            {
                continue;
            }

            if (MatchesFormatting(existing, baseStyle.FontFamily, targetSize, targetColor, targetBold, targetItalic, targetUnderline, baseStyle.Language))
            {
                return existing;
            }
        }

        foreach (var preset in DefaultStylePresets)
        {
            var candidate = preset.ToTextStyle() with { FontFamily = baseStyle.FontFamily, Language = baseStyle.Language };
            if (MatchesFormatting(candidate, baseStyle.FontFamily, targetSize, targetColor, targetBold, targetItalic, targetUnderline, baseStyle.Language))
            {
                return styles.FindTextStyle(candidate.Id) ?? candidate;
            }
        }

        var variantId = BuildVariantStyleId(baseStyle.FontFamily, targetSize, targetColor, targetBold, targetItalic, targetUnderline, baseStyle.Language);
        if (styles.FindTextStyle(variantId) is { } existingVariant)
        {
            return existingVariant;
        }

        var displayName = BuildVariantDisplayName(targetSize, targetColor, targetBold, targetItalic, targetUnderline);
        return new TextStyle(
            variantId,
            displayName,
            baseStyle.FontFamily,
            targetSize,
            targetColor,
            targetBold,
            targetItalic,
            targetUnderline,
            baseStyle.Language);
    }

    public static DocumentStyles EnsureStyleInDocument(DocumentStyles styles, TextStyle style, out bool added)
    {
        ArgumentNullException.ThrowIfNull(styles);
        ArgumentNullException.ThrowIfNull(style);

        if (styles.FindTextStyle(style.Id) is not null)
        {
            added = false;
            return styles;
        }

        added = true;
        return styles with { TextStyles = styles.TextStyles.Add(style) };
    }

    public static string NormalizeColorHex(string colorHex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(colorHex);
        var trimmed = colorHex.Trim();
        return trimmed.StartsWith('#') ? trimmed.ToUpperInvariant() : $"#{trimmed.ToUpperInvariant()}";
    }

    private static FreeTextStylePreset FromTextStyle(TextStyle style)
        => new(
            style.Id,
            style.Name,
            style.FontFamily,
            style.FontSizePt,
            NormalizeColorHex(style.ColorHex),
            style.IsBold,
            style.IsItalic,
            style.IsUnderline);

    private static bool MatchesFormatting(
        TextStyle style,
        string fontFamily,
        double fontSizePt,
        string normalizedColorHex,
        bool isBold,
        bool isItalic,
        bool isUnderline,
        string? language)
        => string.Equals(style.FontFamily, fontFamily, StringComparison.OrdinalIgnoreCase)
            && Math.Abs(style.FontSizePt - fontSizePt) < 1e-6
            && string.Equals(NormalizeColorHex(style.ColorHex), normalizedColorHex, StringComparison.OrdinalIgnoreCase)
            && style.IsBold == isBold
            && style.IsItalic == isItalic
            && style.IsUnderline == isUnderline
            && string.Equals(style.Language, language, StringComparison.OrdinalIgnoreCase);

    private static StyleId BuildVariantStyleId(
        string fontFamily,
        double fontSizePt,
        string normalizedColorHex,
        bool isBold,
        bool isItalic,
        bool isUnderline,
        string? language)
    {
        var sb = new StringBuilder(VariantIdPrefix);
        sb.Append(SanitizeToken(fontFamily));
        sb.Append('_');
        sb.Append(Math.Round(fontSizePt, 1).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', 'p'));
        sb.Append('_');
        sb.Append(normalizedColorHex.TrimStart('#').ToLowerInvariant());

        if (isBold || isItalic || isUnderline)
        {
            sb.Append('_');
            if (isBold)
            {
                sb.Append('b');
            }

            if (isItalic)
            {
                sb.Append('i');
            }

            if (isUnderline)
            {
                sb.Append('u');
            }
        }

        if (!string.IsNullOrWhiteSpace(language))
        {
            sb.Append('_');
            sb.Append(SanitizeToken(language));
        }

        return new StyleId(sb.ToString());
    }

    private static string BuildVariantDisplayName(
        double fontSizePt,
        string normalizedColorHex,
        bool isBold,
        bool isItalic,
        bool isUnderline)
    {
        var parts = new List<string>();
        if (Math.Abs(fontSizePt - 11.0) >= 0.1)
        {
            parts.Add($"{fontSizePt.ToString("0.#", CultureInfo.InvariantCulture)}pt");
        }

        if (isBold)
        {
            parts.Add("Bold");
        }

        if (isItalic)
        {
            parts.Add("Italic");
        }

        if (isUnderline)
        {
            parts.Add("Underline");
        }

        var colorPreset = DefaultColorPresets.FirstOrDefault(
            c => string.Equals(c.ColorHex, normalizedColorHex, StringComparison.OrdinalIgnoreCase));
        if (colorPreset is not null && !string.Equals(colorPreset.ColorHex, "#1A1A1A", StringComparison.OrdinalIgnoreCase))
        {
            parts.Add(colorPreset.Name);
        }
        else if (colorPreset is null)
        {
            parts.Add(normalizedColorHex);
        }

        return parts.Count == 0 ? "Text" : $"Text ({string.Join(", ", parts)})";
    }

    private static string SanitizeToken(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value.ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
            else if (ch is ' ' or '-' or '_')
            {
                sb.Append('_');
            }
        }

        return sb.Length > 0 ? sb.ToString() : "default";
    }
}
