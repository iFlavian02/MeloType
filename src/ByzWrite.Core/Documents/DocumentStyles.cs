using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public enum ParagraphAlignment
{
    Left = 0,
    Center = 1,
    Right = 2,
    Justify = 3,
}

[Flags]
public enum ParagraphStyleProperty
{
    None = 0,
    Alignment = 1 << 0,
    LineHeightMultiplier = 1 << 1,
    SpaceBeforePt = 1 << 2,
    SpaceAfterPt = 1 << 3,
    FirstLineIndentPt = 1 << 4,
    DefaultTextStyleId = 1 << 5,
    DefaultMusicStyleId = 1 << 6,
    All = Alignment | LineHeightMultiplier | SpaceBeforePt | SpaceAfterPt | FirstLineIndentPt | DefaultTextStyleId | DefaultMusicStyleId,
}

[Flags]
public enum TextStyleProperty
{
    None = 0,
    FontFamily = 1 << 0,
    FontSizePt = 1 << 1,
    ColorHex = 1 << 2,
    IsBold = 1 << 3,
    IsItalic = 1 << 4,
    IsUnderline = 1 << 5,
    Language = 1 << 6,
    All = FontFamily | FontSizePt | ColorHex | IsBold | IsItalic | IsUnderline | Language,
}

[Flags]
public enum MusicStyleProperty
{
    None = 0,
    FontProfileId = 1 << 0,
    FontSizePt = 1 << 1,
    PrimaryColorHex = 1 << 2,
    RubricColorHex = 1 << 3,
    ClusterGapEm = 1 << 4,
    LyricsTextStyleId = 1 << 5,
    All = FontProfileId | FontSizePt | PrimaryColorHex | RubricColorHex | ClusterGapEm | LyricsTextStyleId,
}

public sealed record ParagraphStyle
{
    public ParagraphStyle(
        StyleId id,
        string name,
        ParagraphAlignment alignment = ParagraphAlignment.Left,
        double lineHeightMultiplier = 1.35,
        double spaceBeforePt = 0.0,
        double spaceAfterPt = 6.0,
        double firstLineIndentPt = 0.0,
        StyleId? defaultTextStyleId = null,
        StyleId? defaultMusicStyleId = null,
        StyleId? basedOnStyleId = null,
        ParagraphStyleProperty? overriddenProperties = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = id;
        Name = name.Trim();
        Alignment = alignment;
        LineHeightMultiplier = lineHeightMultiplier;
        SpaceBeforePt = spaceBeforePt;
        SpaceAfterPt = spaceAfterPt;
        FirstLineIndentPt = firstLineIndentPt;
        DefaultTextStyleId = defaultTextStyleId;
        DefaultMusicStyleId = defaultMusicStyleId;
        BasedOnStyleId = basedOnStyleId;
        OverriddenProperties = overriddenProperties ?? (basedOnStyleId is null ? ParagraphStyleProperty.All : ParagraphStyleProperty.None);
    }

    public StyleId Id { get; init; }

    public string Name { get; init; }

    public ParagraphAlignment Alignment { get; init; }

    public double LineHeightMultiplier { get; init; }

    public double SpaceBeforePt { get; init; }

    public double SpaceAfterPt { get; init; }

    public double FirstLineIndentPt { get; init; }

    public StyleId? DefaultTextStyleId { get; init; }

    public StyleId? DefaultMusicStyleId { get; init; }

    public StyleId? BasedOnStyleId { get; init; }

    public ParagraphStyleProperty OverriddenProperties { get; init; }
}

public sealed record TextStyle
{
    public TextStyle(
        StyleId id,
        string name,
        string fontFamily = "Noto Serif",
        double fontSizePt = 11.0,
        string colorHex = "#1A1A1A",
        bool isBold = false,
        bool isItalic = false,
        bool isUnderline = false,
        string? language = null,
        StyleId? basedOnStyleId = null,
        TextStyleProperty? overriddenProperties = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFamily);
        ArgumentException.ThrowIfNullOrWhiteSpace(colorHex);

        Id = id;
        Name = name.Trim();
        FontFamily = fontFamily.Trim();
        FontSizePt = fontSizePt;
        ColorHex = colorHex.Trim();
        IsBold = isBold;
        IsItalic = isItalic;
        IsUnderline = isUnderline;
        Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim();
        BasedOnStyleId = basedOnStyleId;
        OverriddenProperties = overriddenProperties ?? (basedOnStyleId is null ? TextStyleProperty.All : TextStyleProperty.None);
    }

    public StyleId Id { get; init; }

    public string Name { get; init; }

    public string FontFamily { get; init; }

    public double FontSizePt { get; init; }

    public string ColorHex { get; init; }

    public bool IsBold { get; init; }

    public bool IsItalic { get; init; }

    public bool IsUnderline { get; init; }

    public string? Language { get; init; }

    public StyleId? BasedOnStyleId { get; init; }

    public TextStyleProperty OverriddenProperties { get; init; }
}

public sealed record MusicStyle
{
    public MusicStyle(
        StyleId id,
        string name,
        FontProfileId fontProfileId,
        double fontSizePt = 24.0,
        string primaryColorHex = "#111111",
        string rubricColorHex = "#B3261E",
        double clusterGapEm = 0.25,
        StyleId? lyricsTextStyleId = null,
        StyleId? basedOnStyleId = null,
        MusicStyleProperty? overriddenProperties = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(primaryColorHex);
        ArgumentException.ThrowIfNullOrWhiteSpace(rubricColorHex);

        Id = id;
        Name = name.Trim();
        FontProfileId = fontProfileId;
        FontSizePt = fontSizePt;
        PrimaryColorHex = primaryColorHex.Trim();
        RubricColorHex = rubricColorHex.Trim();
        ClusterGapEm = clusterGapEm;
        LyricsTextStyleId = lyricsTextStyleId;
        BasedOnStyleId = basedOnStyleId;
        OverriddenProperties = overriddenProperties ?? (basedOnStyleId is null ? MusicStyleProperty.All : MusicStyleProperty.None);
    }

    public StyleId Id { get; init; }

    public string Name { get; init; }

    public FontProfileId FontProfileId { get; init; }

    public double FontSizePt { get; init; }

    public string PrimaryColorHex { get; init; }

    public string RubricColorHex { get; init; }

    public double ClusterGapEm { get; init; }

    public StyleId? LyricsTextStyleId { get; init; }

    public StyleId? BasedOnStyleId { get; init; }

    public MusicStyleProperty OverriddenProperties { get; init; }
}

public sealed record DocumentStyles
{
    public static StyleId BuiltinParagraphStyleId { get; } = new("para.body");

    public static StyleId BuiltinHeadingParagraphStyleId { get; } = new("para.heading");

    public static StyleId BuiltinHeading1ParagraphStyleId { get; } = new("para.heading1");

    public static StyleId BuiltinHeading2ParagraphStyleId { get; } = new("para.heading2");

    public static StyleId BuiltinRubricParagraphStyleId { get; } = new("para.rubric");

    public static StyleId BuiltinMusicParagraphStyleId { get; } = new("para.music");

    public static StyleId BuiltinTextStyleId { get; } = new("text.body");

    public static StyleId BuiltinHeadingTextStyleId { get; } = new("text.heading");

    public static StyleId BuiltinHeading1TextStyleId { get; } = new("text.heading1");

    public static StyleId BuiltinHeading2TextStyleId { get; } = new("text.heading2");

    public static StyleId BuiltinRubricTextStyleId { get; } = new("text.rubric");

    public static StyleId BuiltinLyricsTextStyleId { get; } = new("text.lyrics");

    public static StyleId BuiltinMusicStyleId { get; } = new("music.default");

    public static StyleId BuiltinRubricMusicStyleId { get; } = new("music.rubric");

    public DocumentStyles(
        ImmutableArray<ParagraphStyle> paragraphStyles,
        ImmutableArray<TextStyle> textStyles,
        ImmutableArray<MusicStyle> musicStyles,
        StyleId defaultParagraphStyleId,
        StyleId defaultTextStyleId,
        StyleId defaultMusicStyleId)
    {
        ParagraphStyles = ImmutableArrayEquality.Normalize(paragraphStyles);
        TextStyles = ImmutableArrayEquality.Normalize(textStyles);
        MusicStyles = ImmutableArrayEquality.Normalize(musicStyles);
        DefaultParagraphStyleId = defaultParagraphStyleId;
        DefaultTextStyleId = defaultTextStyleId;
        DefaultMusicStyleId = defaultMusicStyleId;
    }

    public ImmutableArray<ParagraphStyle> ParagraphStyles { get; init; }

    public ImmutableArray<TextStyle> TextStyles { get; init; }

    public ImmutableArray<MusicStyle> MusicStyles { get; init; }

    public StyleId DefaultParagraphStyleId { get; init; }

    public StyleId DefaultTextStyleId { get; init; }

    public StyleId DefaultMusicStyleId { get; init; }

    public ParagraphStyle? FindParagraphStyle(StyleId id)
        => ParagraphStyles.FirstOrDefault(s => s.Id == id);

    public TextStyle? FindTextStyle(StyleId id)
        => TextStyles.FirstOrDefault(s => s.Id == id);

    public MusicStyle? FindMusicStyle(StyleId id)
        => MusicStyles.FirstOrDefault(s => s.Id == id);

    public ParagraphStyle? ResolveParagraphStyle(StyleId id)
    {
        var style = FindParagraphStyle(id);
        if (style is null)
        {
            return null;
        }

        if (style.BasedOnStyleId is null)
        {
            return style;
        }

        var visited = new HashSet<StyleId> { style.Id };
        return ResolveParagraphStyleCore(style, visited);
    }

    public TextStyle? ResolveTextStyle(StyleId id)
    {
        var style = FindTextStyle(id);
        if (style is null)
        {
            return null;
        }

        if (style.BasedOnStyleId is null)
        {
            return style;
        }

        var visited = new HashSet<StyleId> { style.Id };
        return ResolveTextStyleCore(style, visited);
    }

    public MusicStyle? ResolveMusicStyle(StyleId id)
    {
        var style = FindMusicStyle(id);
        if (style is null)
        {
            return null;
        }

        if (style.BasedOnStyleId is null)
        {
            return style;
        }

        var visited = new HashSet<StyleId> { style.Id };
        return ResolveMusicStyleCore(style, visited);
    }

    public bool InheritsFromParagraphStyle(StyleId styleId, StyleId ancestorId)
    {
        var visited = new HashSet<StyleId>();
        var current = FindParagraphStyle(styleId);
        while (current is not null && visited.Add(current.Id))
        {
            if (current.Id == ancestorId)
            {
                return true;
            }

            current = current.BasedOnStyleId is { } parentId ? FindParagraphStyle(parentId) : null;
        }

        return false;
    }

    public bool InheritsFromTextStyle(StyleId styleId, StyleId ancestorId)
    {
        var visited = new HashSet<StyleId>();
        var current = FindTextStyle(styleId);
        while (current is not null && visited.Add(current.Id))
        {
            if (current.Id == ancestorId)
            {
                return true;
            }

            current = current.BasedOnStyleId is { } parentId ? FindTextStyle(parentId) : null;
        }

        return false;
    }

    public static DocumentStyles CreateDefault(FontProfileId? defaultFontProfileId = null)
    {
        var fontProfile = defaultFontProfileId ?? FontProfileId.DefaultEzPsaltica;
        return new DocumentStyles(
            [
                new ParagraphStyle(
                    BuiltinParagraphStyleId,
                    "Body",
                    ParagraphAlignment.Left,
                    defaultTextStyleId: BuiltinTextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId),
            ],
            [
                new TextStyle(BuiltinTextStyleId, "Body Text", "Noto Serif", 11.0),
                new TextStyle(BuiltinLyricsTextStyleId, "Lyrics", "Noto Serif", 10.0),
            ],
            [
                new MusicStyle(
                    BuiltinMusicStyleId,
                    "Default Chant",
                    fontProfile,
                    24.0,
                    lyricsTextStyleId: BuiltinLyricsTextStyleId),
            ],
            BuiltinParagraphStyleId,
            BuiltinTextStyleId,
            BuiltinMusicStyleId);
    }

    public static DocumentStyles CreateBookDefault(FontProfileId? defaultFontProfileId = null)
    {
        var fontProfile = defaultFontProfileId ?? FontProfileId.DefaultEzPsaltica;
        return new DocumentStyles(
            [
                new ParagraphStyle(
                    BuiltinParagraphStyleId,
                    "Body",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.35,
                    spaceBeforePt: 0.0,
                    spaceAfterPt: 6.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinTextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId),
                new ParagraphStyle(
                    BuiltinHeadingParagraphStyleId,
                    "Heading",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.25,
                    spaceBeforePt: 12.0,
                    spaceAfterPt: 6.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinHeadingTextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId,
                    basedOnStyleId: BuiltinParagraphStyleId,
                    overriddenProperties: ParagraphStyleProperty.LineHeightMultiplier | ParagraphStyleProperty.SpaceBeforePt | ParagraphStyleProperty.SpaceAfterPt | ParagraphStyleProperty.DefaultTextStyleId),
                new ParagraphStyle(
                    BuiltinHeading1ParagraphStyleId,
                    "Heading 1",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.25,
                    spaceBeforePt: 16.0,
                    spaceAfterPt: 6.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinHeading1TextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId,
                    basedOnStyleId: BuiltinHeadingParagraphStyleId,
                    overriddenProperties: ParagraphStyleProperty.SpaceBeforePt | ParagraphStyleProperty.SpaceAfterPt | ParagraphStyleProperty.DefaultTextStyleId),
                new ParagraphStyle(
                    BuiltinHeading2ParagraphStyleId,
                    "Heading 2",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.25,
                    spaceBeforePt: 12.0,
                    spaceAfterPt: 4.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinHeading2TextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId,
                    basedOnStyleId: BuiltinHeadingParagraphStyleId,
                    overriddenProperties: ParagraphStyleProperty.SpaceBeforePt | ParagraphStyleProperty.SpaceAfterPt | ParagraphStyleProperty.DefaultTextStyleId),
                new ParagraphStyle(
                    BuiltinRubricParagraphStyleId,
                    "Rubric",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.30,
                    spaceBeforePt: 4.0,
                    spaceAfterPt: 4.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinRubricTextStyleId,
                    defaultMusicStyleId: BuiltinRubricMusicStyleId,
                    basedOnStyleId: BuiltinParagraphStyleId,
                    overriddenProperties: ParagraphStyleProperty.LineHeightMultiplier | ParagraphStyleProperty.SpaceBeforePt | ParagraphStyleProperty.SpaceAfterPt | ParagraphStyleProperty.DefaultTextStyleId | ParagraphStyleProperty.DefaultMusicStyleId),
                new ParagraphStyle(
                    BuiltinMusicParagraphStyleId,
                    "Music",
                    ParagraphAlignment.Left,
                    lineHeightMultiplier: 1.40,
                    spaceBeforePt: 4.0,
                    spaceAfterPt: 8.0,
                    firstLineIndentPt: 0.0,
                    defaultTextStyleId: BuiltinTextStyleId,
                    defaultMusicStyleId: BuiltinMusicStyleId,
                    basedOnStyleId: BuiltinParagraphStyleId,
                    overriddenProperties: ParagraphStyleProperty.LineHeightMultiplier | ParagraphStyleProperty.SpaceBeforePt | ParagraphStyleProperty.SpaceAfterPt | ParagraphStyleProperty.DefaultMusicStyleId),
            ],
            [
                new TextStyle(BuiltinTextStyleId, "Body Text", "Noto Serif", 11.0, "#1A1A1A", false, false, false),
                new TextStyle(
                    BuiltinHeadingTextStyleId,
                    "Heading",
                    "Noto Serif",
                    15.0,
                    "#1A1A1A",
                    isBold: true,
                    isItalic: false,
                    isUnderline: false,
                    basedOnStyleId: BuiltinTextStyleId,
                    overriddenProperties: TextStyleProperty.FontSizePt | TextStyleProperty.IsBold),
                new TextStyle(
                    BuiltinHeading1TextStyleId,
                    "Heading 1",
                    "Noto Serif",
                    18.0,
                    "#1A1A1A",
                    isBold: true,
                    isItalic: false,
                    isUnderline: false,
                    basedOnStyleId: BuiltinHeadingTextStyleId,
                    overriddenProperties: TextStyleProperty.FontSizePt),
                new TextStyle(
                    BuiltinHeading2TextStyleId,
                    "Heading 2",
                    "Noto Serif",
                    14.0,
                    "#1A1A1A",
                    isBold: true,
                    isItalic: false,
                    isUnderline: false,
                    basedOnStyleId: BuiltinHeadingTextStyleId,
                    overriddenProperties: TextStyleProperty.FontSizePt),
                new TextStyle(
                    BuiltinRubricTextStyleId,
                    "Rubric",
                    "Noto Serif",
                    11.0,
                    "#B3261E",
                    isBold: false,
                    isItalic: true,
                    isUnderline: false,
                    basedOnStyleId: BuiltinTextStyleId,
                    overriddenProperties: TextStyleProperty.ColorHex | TextStyleProperty.IsItalic),
                new TextStyle(
                    BuiltinLyricsTextStyleId,
                    "Lyrics",
                    "Noto Serif",
                    10.0,
                    "#1A1A1A",
                    isBold: false,
                    isItalic: false,
                    isUnderline: false,
                    basedOnStyleId: BuiltinTextStyleId,
                    overriddenProperties: TextStyleProperty.FontSizePt),
            ],
            [
                new MusicStyle(
                    BuiltinMusicStyleId,
                    "Default Chant",
                    fontProfile,
                    24.0,
                    "#111111",
                    "#B3261E",
                    0.25,
                    lyricsTextStyleId: BuiltinLyricsTextStyleId),
                new MusicStyle(
                    BuiltinRubricMusicStyleId,
                    "Rubric Chant",
                    fontProfile,
                    24.0,
                    "#B3261E",
                    "#B3261E",
                    0.25,
                    lyricsTextStyleId: BuiltinLyricsTextStyleId,
                    basedOnStyleId: BuiltinMusicStyleId,
                    overriddenProperties: MusicStyleProperty.PrimaryColorHex),
            ],
            BuiltinParagraphStyleId,
            BuiltinTextStyleId,
            BuiltinMusicStyleId);
    }

    public DocumentStyles WithBookDefaults(FontProfileId? defaultFontProfileId = null)
    {
        var template = CreateBookDefault(defaultFontProfileId);

        var textBuilder = TextStyles.ToBuilder();
        var textIds = new HashSet<StyleId>(TextStyles.Select(static s => s.Id));
        foreach (var candidate in template.TextStyles)
        {
            if (textIds.Contains(candidate.Id))
            {
                continue;
            }

            var adjusted = candidate.BasedOnStyleId is { } parentId && !textIds.Contains(parentId)
                ? candidate with { BasedOnStyleId = DefaultTextStyleId }
                : candidate;
            textBuilder.Add(adjusted);
            textIds.Add(adjusted.Id);
        }

        var musicBuilder = MusicStyles.ToBuilder();
        var musicIds = new HashSet<StyleId>(MusicStyles.Select(static s => s.Id));
        foreach (var candidate in template.MusicStyles)
        {
            if (musicIds.Contains(candidate.Id))
            {
                continue;
            }

            var adjusted = candidate;
            if (adjusted.BasedOnStyleId is { } parentId && !musicIds.Contains(parentId))
            {
                adjusted = adjusted with { BasedOnStyleId = DefaultMusicStyleId };
            }

            if (adjusted.LyricsTextStyleId is { } lyricsId && !textIds.Contains(lyricsId))
            {
                adjusted = adjusted with { LyricsTextStyleId = DefaultTextStyleId };
            }

            musicBuilder.Add(adjusted);
            musicIds.Add(adjusted.Id);
        }

        var paraBuilder = ParagraphStyles.ToBuilder();
        var paraIds = new HashSet<StyleId>(ParagraphStyles.Select(static s => s.Id));
        foreach (var candidate in template.ParagraphStyles)
        {
            if (paraIds.Contains(candidate.Id))
            {
                continue;
            }

            var adjusted = candidate;
            if (adjusted.BasedOnStyleId is { } parentId && !paraIds.Contains(parentId))
            {
                adjusted = adjusted with { BasedOnStyleId = DefaultParagraphStyleId };
            }

            if (adjusted.DefaultTextStyleId is { } defTextId && !textIds.Contains(defTextId))
            {
                adjusted = adjusted with { DefaultTextStyleId = DefaultTextStyleId };
            }

            if (adjusted.DefaultMusicStyleId is { } defMusicId && !musicIds.Contains(defMusicId))
            {
                adjusted = adjusted with { DefaultMusicStyleId = DefaultMusicStyleId };
            }

            paraBuilder.Add(adjusted);
            paraIds.Add(adjusted.Id);
        }

        if (paraBuilder.Count == ParagraphStyles.Length &&
            textBuilder.Count == TextStyles.Length &&
            musicBuilder.Count == MusicStyles.Length)
        {
            return this;
        }

        return this with
        {
            ParagraphStyles = paraBuilder.ToImmutable(),
            TextStyles = textBuilder.ToImmutable(),
            MusicStyles = musicBuilder.ToImmutable(),
        };
    }

    private ParagraphStyle ResolveParagraphStyleCore(ParagraphStyle style, HashSet<StyleId> visited)
    {
        if (style.BasedOnStyleId is not { } parentId || !visited.Add(parentId))
        {
            return style;
        }

        var rawParent = FindParagraphStyle(parentId);
        if (rawParent is null)
        {
            return style;
        }

        var parent = ResolveParagraphStyleCore(rawParent, visited);
        var overrides = style.OverriddenProperties;

        return style with
        {
            Alignment = overrides.HasFlag(ParagraphStyleProperty.Alignment) ? style.Alignment : parent.Alignment,
            LineHeightMultiplier = overrides.HasFlag(ParagraphStyleProperty.LineHeightMultiplier) ? style.LineHeightMultiplier : parent.LineHeightMultiplier,
            SpaceBeforePt = overrides.HasFlag(ParagraphStyleProperty.SpaceBeforePt) ? style.SpaceBeforePt : parent.SpaceBeforePt,
            SpaceAfterPt = overrides.HasFlag(ParagraphStyleProperty.SpaceAfterPt) ? style.SpaceAfterPt : parent.SpaceAfterPt,
            FirstLineIndentPt = overrides.HasFlag(ParagraphStyleProperty.FirstLineIndentPt) ? style.FirstLineIndentPt : parent.FirstLineIndentPt,
            DefaultTextStyleId = overrides.HasFlag(ParagraphStyleProperty.DefaultTextStyleId) ? style.DefaultTextStyleId : parent.DefaultTextStyleId,
            DefaultMusicStyleId = overrides.HasFlag(ParagraphStyleProperty.DefaultMusicStyleId) ? style.DefaultMusicStyleId : parent.DefaultMusicStyleId,
        };
    }

    private TextStyle ResolveTextStyleCore(TextStyle style, HashSet<StyleId> visited)
    {
        if (style.BasedOnStyleId is not { } parentId || !visited.Add(parentId))
        {
            return style;
        }

        var rawParent = FindTextStyle(parentId);
        if (rawParent is null)
        {
            return style;
        }

        var parent = ResolveTextStyleCore(rawParent, visited);
        var overrides = style.OverriddenProperties;

        return style with
        {
            FontFamily = overrides.HasFlag(TextStyleProperty.FontFamily) ? style.FontFamily : parent.FontFamily,
            FontSizePt = overrides.HasFlag(TextStyleProperty.FontSizePt) ? style.FontSizePt : parent.FontSizePt,
            ColorHex = overrides.HasFlag(TextStyleProperty.ColorHex) ? style.ColorHex : parent.ColorHex,
            IsBold = overrides.HasFlag(TextStyleProperty.IsBold) ? style.IsBold : parent.IsBold,
            IsItalic = overrides.HasFlag(TextStyleProperty.IsItalic) ? style.IsItalic : parent.IsItalic,
            IsUnderline = overrides.HasFlag(TextStyleProperty.IsUnderline) ? style.IsUnderline : parent.IsUnderline,
            Language = overrides.HasFlag(TextStyleProperty.Language) ? style.Language : parent.Language,
        };
    }

    private MusicStyle ResolveMusicStyleCore(MusicStyle style, HashSet<StyleId> visited)
    {
        if (style.BasedOnStyleId is not { } parentId || !visited.Add(parentId))
        {
            return style;
        }

        var rawParent = FindMusicStyle(parentId);
        if (rawParent is null)
        {
            return style;
        }

        var parent = ResolveMusicStyleCore(rawParent, visited);
        var overrides = style.OverriddenProperties;

        return style with
        {
            FontProfileId = overrides.HasFlag(MusicStyleProperty.FontProfileId) ? style.FontProfileId : parent.FontProfileId,
            FontSizePt = overrides.HasFlag(MusicStyleProperty.FontSizePt) ? style.FontSizePt : parent.FontSizePt,
            PrimaryColorHex = overrides.HasFlag(MusicStyleProperty.PrimaryColorHex) ? style.PrimaryColorHex : parent.PrimaryColorHex,
            RubricColorHex = overrides.HasFlag(MusicStyleProperty.RubricColorHex) ? style.RubricColorHex : parent.RubricColorHex,
            ClusterGapEm = overrides.HasFlag(MusicStyleProperty.ClusterGapEm) ? style.ClusterGapEm : parent.ClusterGapEm,
            LyricsTextStyleId = overrides.HasFlag(MusicStyleProperty.LyricsTextStyleId) ? style.LyricsTextStyleId : parent.LyricsTextStyleId,
        };
    }

    public bool Equals(DocumentStyles? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return DefaultParagraphStyleId == other.DefaultParagraphStyleId
            && DefaultTextStyleId == other.DefaultTextStyleId
            && DefaultMusicStyleId == other.DefaultMusicStyleId
            && ImmutableArrayEquality.SequenceEqual(ParagraphStyles, other.ParagraphStyles)
            && ImmutableArrayEquality.SequenceEqual(TextStyles, other.TextStyles)
            && ImmutableArrayEquality.SequenceEqual(MusicStyles, other.MusicStyles);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(DefaultParagraphStyleId);
        hash.Add(DefaultTextStyleId);
        hash.Add(DefaultMusicStyleId);
        hash.Add(ImmutableArrayEquality.GetHashCode(ParagraphStyles));
        hash.Add(ImmutableArrayEquality.GetHashCode(TextStyles));
        hash.Add(ImmutableArrayEquality.GetHashCode(MusicStyles));
        return hash.ToHashCode();
    }
}
