using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public enum ParagraphAlignment
{
    Left = 0,
    Center = 1,
    Right = 2,
    Justify = 3,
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
        StyleId? defaultMusicStyleId = null)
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
        string? language = null)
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
        StyleId? lyricsTextStyleId = null)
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
    }

    public StyleId Id { get; init; }

    public string Name { get; init; }

    public FontProfileId FontProfileId { get; init; }

    public double FontSizePt { get; init; }

    public string PrimaryColorHex { get; init; }

    public string RubricColorHex { get; init; }

    public double ClusterGapEm { get; init; }

    public StyleId? LyricsTextStyleId { get; init; }
}

public sealed record DocumentStyles
{
    public static StyleId BuiltinParagraphStyleId { get; } = new("para.body");

    public static StyleId BuiltinTextStyleId { get; } = new("text.body");

    public static StyleId BuiltinLyricsTextStyleId { get; } = new("text.lyrics");

    public static StyleId BuiltinMusicStyleId { get; } = new("music.default");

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
