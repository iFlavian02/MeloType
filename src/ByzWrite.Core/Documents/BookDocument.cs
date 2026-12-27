using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public sealed record BookDocument
{
    public const string CurrentSchemaVersion = "1.0.0";

    public BookDocument(
        string schemaVersion,
        DocumentId documentId,
        DocumentMetadata metadata,
        PageSettings pageSettings,
        DocumentStyles styles,
        ImmutableArray<MusicSection> musicSections,
        ImmutableArray<DocumentBlock> blocks,
        ImmutableArray<AssetReference> assets = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(pageSettings);
        ArgumentNullException.ThrowIfNull(styles);

        SchemaVersion = schemaVersion.Trim();
        DocumentId = documentId;
        Metadata = metadata;
        PageSettings = pageSettings;
        Styles = styles;
        MusicSections = ImmutableArrayEquality.Normalize(musicSections);
        Blocks = ImmutableArrayEquality.Normalize(blocks);
        Assets = ImmutableArrayEquality.Normalize(assets);
    }

    public string SchemaVersion { get; init; }

    public DocumentId DocumentId { get; init; }

    public DocumentMetadata Metadata { get; init; }

    public PageSettings PageSettings { get; init; }

    public DocumentStyles Styles { get; init; }

    public ImmutableArray<MusicSection> MusicSections { get; init; }

    public ImmutableArray<DocumentBlock> Blocks { get; init; }

    public ImmutableArray<AssetReference> Assets { get; init; }

    public static BookDocument CreateEmpty(
        string title = "Untitled",
        DocumentId? documentId = null,
        FontProfileId? defaultFontProfileId = null)
    {
        var section = MusicSection.CreateDefault(defaultFontProfileId: defaultFontProfileId);
        var paragraph = new FlowParagraph(
            BlockId.New(),
            DocumentStyles.BuiltinParagraphStyleId);

        return new BookDocument(
            CurrentSchemaVersion,
            documentId ?? DocumentId.New(),
            new DocumentMetadata(title: title),
            PageSettings.DefaultA4,
            DocumentStyles.CreateDefault(defaultFontProfileId),
            [section],
            [paragraph],
            ImmutableArray<AssetReference>.Empty);
    }

    public static BookDocument CreateBook(
        string title = "Untitled",
        DocumentId? documentId = null,
        FontProfileId? defaultFontProfileId = null,
        bool includeTableOfContents = false,
        string tocTitle = "Table of Contents",
        int tocMaxHeadingLevel = 3,
        bool tocIncludePageNumbers = true)
    {
        var section = MusicSection.CreateDefault(defaultFontProfileId: defaultFontProfileId);
        var paragraph = new FlowParagraph(
            BlockId.New(),
            DocumentStyles.BuiltinParagraphStyleId);

        ImmutableArray<DocumentBlock> blocks = includeTableOfContents
            ?
            [
                new TocBlock(
                    BlockId.New(),
                    tocTitle,
                    Math.Clamp(tocMaxHeadingLevel, 1, 6),
                    tocIncludePageNumbers),
                paragraph,
            ]
            : [paragraph];

        return new BookDocument(
            CurrentSchemaVersion,
            documentId ?? DocumentId.New(),
            new DocumentMetadata(title: title),
            PageSettings.DefaultA4,
            DocumentStyles.CreateBookDefault(defaultFontProfileId),
            [section],
            blocks,
            ImmutableArray<AssetReference>.Empty);
    }

    public bool Equals(BookDocument? other)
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
            && DocumentId == other.DocumentId
            && Equals(Metadata, other.Metadata)
            && Equals(PageSettings, other.PageSettings)
            && Equals(Styles, other.Styles)
            && ImmutableArrayEquality.SequenceEqual(MusicSections, other.MusicSections)
            && ImmutableArrayEquality.SequenceEqual(Blocks, other.Blocks)
            && ImmutableArrayEquality.SequenceEqual(Assets, other.Assets);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(DocumentId);
        hash.Add(Metadata);
        hash.Add(PageSettings);
        hash.Add(Styles);
        hash.Add(ImmutableArrayEquality.GetHashCode(MusicSections));
        hash.Add(ImmutableArrayEquality.GetHashCode(Blocks));
        hash.Add(ImmutableArrayEquality.GetHashCode(Assets));
        return hash.ToHashCode();
    }
}

public sealed record DocumentSnapshot
{
    public DocumentSnapshot(BookDocument document, DocumentRevision revision)
    {
        ArgumentNullException.ThrowIfNull(document);
        Document = document;
        Revision = revision;
    }

    public BookDocument Document { get; init; }

    public DocumentRevision Revision { get; init; }

    public static DocumentSnapshot CreateInitial(BookDocument document)
        => new(document, DocumentRevision.Initial);
}
