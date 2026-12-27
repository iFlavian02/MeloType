using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public enum BookStyleCategory
{
    Body = 0,
    Heading = 1,
    Rubric = 2,
    Music = 3,
    Custom = 4,
}

public sealed record BookParagraphStyleOption(
    StyleId StyleId,
    string Name,
    BookStyleCategory Category,
    ParagraphAlignment EffectiveAlignment,
    int? DefaultHeadingLevel,
    bool DefaultKeepWithNext,
    StyleId? BasedOnStyleId);

public sealed record BookMusicStyleOption(
    StyleId StyleId,
    string Name,
    FontProfileId FontProfileId,
    double FontSizePt,
    string PrimaryColorHex,
    StyleId? BasedOnStyleId);

/// <summary>
/// Pure helper model for reusable book paragraph/text/music styles, inheritance-aware updates,
/// and default heading/keep metadata.
/// </summary>
public static class BookStyleModel
{
    private static readonly StyleId[] PreferredParagraphOrder =
    [
        DocumentStyles.BuiltinParagraphStyleId,
        DocumentStyles.BuiltinHeadingParagraphStyleId,
        DocumentStyles.BuiltinHeading1ParagraphStyleId,
        DocumentStyles.BuiltinHeading2ParagraphStyleId,
        DocumentStyles.BuiltinRubricParagraphStyleId,
        DocumentStyles.BuiltinMusicParagraphStyleId,
    ];

    public static ImmutableArray<BookParagraphStyleOption> GetParagraphStyleOptions(DocumentStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var effectiveStyles = styles.WithBookDefaults();
        var builder = ImmutableArray.CreateBuilder<BookParagraphStyleOption>();
        var seen = new HashSet<StyleId>();

        foreach (var id in PreferredParagraphOrder)
        {
            if (effectiveStyles.ResolveParagraphStyle(id) is { } resolved)
            {
                seen.Add(id);
                builder.Add(ToParagraphOption(resolved));
            }
        }

        foreach (var raw in effectiveStyles.ParagraphStyles)
        {
            if (!seen.Add(raw.Id))
            {
                continue;
            }

            var resolved = effectiveStyles.ResolveParagraphStyle(raw.Id) ?? raw;
            builder.Add(ToParagraphOption(resolved));
        }

        return builder.ToImmutable();
    }

    public static ImmutableArray<BookMusicStyleOption> GetMusicStyleOptions(DocumentStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var effectiveStyles = styles.WithBookDefaults();
        var builder = ImmutableArray.CreateBuilder<BookMusicStyleOption>(effectiveStyles.MusicStyles.Length);
        foreach (var raw in effectiveStyles.MusicStyles)
        {
            var resolved = effectiveStyles.ResolveMusicStyle(raw.Id) ?? raw;
            builder.Add(new BookMusicStyleOption(
                resolved.Id,
                resolved.Name,
                resolved.FontProfileId,
                resolved.FontSizePt,
                resolved.PrimaryColorHex,
                resolved.BasedOnStyleId));
        }

        return builder.ToImmutable();
    }

    public static (int? HeadingLevel, bool KeepWithNext) GetDefaultHeadingAndKeep(StyleId paragraphStyleId)
    {
        if (paragraphStyleId == DocumentStyles.BuiltinHeadingParagraphStyleId ||
            paragraphStyleId == DocumentStyles.BuiltinHeading1ParagraphStyleId)
        {
            return (1, true);
        }

        if (paragraphStyleId == DocumentStyles.BuiltinHeading2ParagraphStyleId)
        {
            return (2, true);
        }

        return (null, false);
    }

    public static DocumentStyles EnsureBookStyles(DocumentStyles styles, out bool changed)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var updated = styles.WithBookDefaults();
        changed = !ReferenceEquals(updated, styles) && !Equals(updated, styles);
        return updated;
    }

    public static DocumentStyles? UpdateParagraphStyle(
        DocumentStyles styles,
        StyleId styleId,
        ParagraphAlignment? alignment = null,
        double? lineHeightMultiplier = null,
        double? spaceBeforePt = null,
        double? spaceAfterPt = null,
        double? firstLineIndentPt = null,
        StyleId? defaultTextStyleId = null,
        StyleId? defaultMusicStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var idx = -1;
        for (var i = 0; i < styles.ParagraphStyles.Length; i++)
        {
            if (styles.ParagraphStyles[i].Id == styleId)
            {
                idx = i;
                break;
            }
        }

        if (idx < 0)
        {
            return null;
        }

        var existing = styles.ParagraphStyles[idx];
        var nextBasedOn = updateBasedOn ? basedOnStyleId : existing.BasedOnStyleId;
        var overrides = existing.OverriddenProperties;

        if (alignment.HasValue)
        {
            overrides |= ParagraphStyleProperty.Alignment;
        }

        if (lineHeightMultiplier.HasValue)
        {
            overrides |= ParagraphStyleProperty.LineHeightMultiplier;
        }

        if (spaceBeforePt.HasValue)
        {
            overrides |= ParagraphStyleProperty.SpaceBeforePt;
        }

        if (spaceAfterPt.HasValue)
        {
            overrides |= ParagraphStyleProperty.SpaceAfterPt;
        }

        if (firstLineIndentPt.HasValue)
        {
            overrides |= ParagraphStyleProperty.FirstLineIndentPt;
        }

        if (defaultTextStyleId.HasValue)
        {
            overrides |= ParagraphStyleProperty.DefaultTextStyleId;
        }

        if (defaultMusicStyleId.HasValue)
        {
            overrides |= ParagraphStyleProperty.DefaultMusicStyleId;
        }

        var updated = existing with
        {
            Alignment = alignment ?? existing.Alignment,
            LineHeightMultiplier = lineHeightMultiplier ?? existing.LineHeightMultiplier,
            SpaceBeforePt = spaceBeforePt ?? existing.SpaceBeforePt,
            SpaceAfterPt = spaceAfterPt ?? existing.SpaceAfterPt,
            FirstLineIndentPt = firstLineIndentPt ?? existing.FirstLineIndentPt,
            DefaultTextStyleId = defaultTextStyleId ?? existing.DefaultTextStyleId,
            DefaultMusicStyleId = defaultMusicStyleId ?? existing.DefaultMusicStyleId,
            BasedOnStyleId = nextBasedOn,
            OverriddenProperties = nextBasedOn is null ? ParagraphStyleProperty.All : overrides,
        };

        return styles with { ParagraphStyles = styles.ParagraphStyles.SetItem(idx, updated) };
    }

    public static DocumentStyles? UpdateTextStyle(
        DocumentStyles styles,
        StyleId styleId,
        string? fontFamily = null,
        double? fontSizePt = null,
        string? colorHex = null,
        bool? isBold = null,
        bool? isItalic = null,
        bool? isUnderline = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var idx = -1;
        for (var i = 0; i < styles.TextStyles.Length; i++)
        {
            if (styles.TextStyles[i].Id == styleId)
            {
                idx = i;
                break;
            }
        }

        if (idx < 0)
        {
            return null;
        }

        var existing = styles.TextStyles[idx];
        var nextBasedOn = updateBasedOn ? basedOnStyleId : existing.BasedOnStyleId;
        var overrides = existing.OverriddenProperties;

        if (fontFamily is not null)
        {
            overrides |= TextStyleProperty.FontFamily;
        }

        if (fontSizePt.HasValue)
        {
            overrides |= TextStyleProperty.FontSizePt;
        }

        if (colorHex is not null)
        {
            overrides |= TextStyleProperty.ColorHex;
        }

        if (isBold.HasValue)
        {
            overrides |= TextStyleProperty.IsBold;
        }

        if (isItalic.HasValue)
        {
            overrides |= TextStyleProperty.IsItalic;
        }

        if (isUnderline.HasValue)
        {
            overrides |= TextStyleProperty.IsUnderline;
        }

        var updated = existing with
        {
            FontFamily = string.IsNullOrWhiteSpace(fontFamily) ? existing.FontFamily : fontFamily.Trim(),
            FontSizePt = fontSizePt ?? existing.FontSizePt,
            ColorHex = string.IsNullOrWhiteSpace(colorHex) ? existing.ColorHex : FreeTextStyleModel.NormalizeColorHex(colorHex),
            IsBold = isBold ?? existing.IsBold,
            IsItalic = isItalic ?? existing.IsItalic,
            IsUnderline = isUnderline ?? existing.IsUnderline,
            BasedOnStyleId = nextBasedOn,
            OverriddenProperties = nextBasedOn is null ? TextStyleProperty.All : overrides,
        };

        return styles with { TextStyles = styles.TextStyles.SetItem(idx, updated) };
    }

    public static DocumentStyles? UpdateMusicStyle(
        DocumentStyles styles,
        StyleId styleId,
        FontProfileId? fontProfileId = null,
        double? fontSizePt = null,
        string? primaryColorHex = null,
        string? rubricColorHex = null,
        double? clusterGapEm = null,
        StyleId? lyricsTextStyleId = null,
        StyleId? basedOnStyleId = null,
        bool updateBasedOn = false)
    {
        ArgumentNullException.ThrowIfNull(styles);

        var idx = -1;
        for (var i = 0; i < styles.MusicStyles.Length; i++)
        {
            if (styles.MusicStyles[i].Id == styleId)
            {
                idx = i;
                break;
            }
        }

        if (idx < 0)
        {
            return null;
        }

        var existing = styles.MusicStyles[idx];
        var nextBasedOn = updateBasedOn ? basedOnStyleId : existing.BasedOnStyleId;
        var overrides = existing.OverriddenProperties;

        if (fontProfileId.HasValue)
        {
            overrides |= MusicStyleProperty.FontProfileId;
        }

        if (fontSizePt.HasValue)
        {
            overrides |= MusicStyleProperty.FontSizePt;
        }

        if (primaryColorHex is not null)
        {
            overrides |= MusicStyleProperty.PrimaryColorHex;
        }

        if (rubricColorHex is not null)
        {
            overrides |= MusicStyleProperty.RubricColorHex;
        }

        if (clusterGapEm.HasValue)
        {
            overrides |= MusicStyleProperty.ClusterGapEm;
        }

        if (lyricsTextStyleId.HasValue)
        {
            overrides |= MusicStyleProperty.LyricsTextStyleId;
        }

        var updated = existing with
        {
            FontProfileId = fontProfileId ?? existing.FontProfileId,
            FontSizePt = fontSizePt ?? existing.FontSizePt,
            PrimaryColorHex = string.IsNullOrWhiteSpace(primaryColorHex) ? existing.PrimaryColorHex : FreeTextStyleModel.NormalizeColorHex(primaryColorHex),
            RubricColorHex = string.IsNullOrWhiteSpace(rubricColorHex) ? existing.RubricColorHex : FreeTextStyleModel.NormalizeColorHex(rubricColorHex),
            ClusterGapEm = clusterGapEm ?? existing.ClusterGapEm,
            LyricsTextStyleId = lyricsTextStyleId ?? existing.LyricsTextStyleId,
            BasedOnStyleId = nextBasedOn,
            OverriddenProperties = nextBasedOn is null ? MusicStyleProperty.All : overrides,
        };

        return styles with { MusicStyles = styles.MusicStyles.SetItem(idx, updated) };
    }

    private static BookParagraphStyleOption ToParagraphOption(ParagraphStyle resolved)
    {
        var category = resolved.Id == DocumentStyles.BuiltinParagraphStyleId
            ? BookStyleCategory.Body
            : resolved.Id == DocumentStyles.BuiltinHeadingParagraphStyleId ||
              resolved.Id == DocumentStyles.BuiltinHeading1ParagraphStyleId ||
              resolved.Id == DocumentStyles.BuiltinHeading2ParagraphStyleId
                ? BookStyleCategory.Heading
                : resolved.Id == DocumentStyles.BuiltinRubricParagraphStyleId
                    ? BookStyleCategory.Rubric
                    : resolved.Id == DocumentStyles.BuiltinMusicParagraphStyleId
                        ? BookStyleCategory.Music
                        : BookStyleCategory.Custom;

        var (headingLevel, keepWithNext) = GetDefaultHeadingAndKeep(resolved.Id);
        return new BookParagraphStyleOption(
            resolved.Id,
            resolved.Name,
            category,
            resolved.Alignment,
            headingLevel,
            keepWithNext,
            resolved.BasedOnStyleId);
    }
}
