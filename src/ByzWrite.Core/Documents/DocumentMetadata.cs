namespace ByzWrite.Core.Documents;

public sealed record DocumentMetadata
{
    public DocumentMetadata(
        string title = "",
        string? subtitle = null,
        string? composer = null,
        string? author = null,
        string primaryLanguage = "ro",
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(primaryLanguage);

        Title = title;
        Subtitle = subtitle;
        Composer = composer;
        Author = author;
        PrimaryLanguage = primaryLanguage.Trim();
        Notes = notes;
    }

    public string Title { get; init; }

    public string? Subtitle { get; init; }

    public string? Composer { get; init; }

    public string? Author { get; init; }

    public string PrimaryLanguage { get; init; }

    public string? Notes { get; init; }

    public static DocumentMetadata Empty { get; } = new();
}

/// <summary>
/// Page geometry in typographic points (1 pt = 1/72 inch).
/// </summary>
public sealed record PageSettings
{
    public const double DefaultA4WidthPt = 595.28;
    public const double DefaultA4HeightPt = 841.89;

    public PageSettings(
        double widthPt = DefaultA4WidthPt,
        double heightPt = DefaultA4HeightPt,
        double topMarginPt = 56.69,
        double bottomMarginPt = 56.69,
        double innerMarginPt = 56.69,
        double outerMarginPt = 56.69,
        bool mirrorMargins = false,
        string? headerTemplate = null,
        string? footerTemplate = null,
        bool showPageNumbers = true)
    {
        WidthPt = widthPt;
        HeightPt = heightPt;
        TopMarginPt = topMarginPt;
        BottomMarginPt = bottomMarginPt;
        InnerMarginPt = innerMarginPt;
        OuterMarginPt = outerMarginPt;
        MirrorMargins = mirrorMargins;
        HeaderTemplate = headerTemplate;
        FooterTemplate = footerTemplate;
        ShowPageNumbers = showPageNumbers;
    }

    public double WidthPt { get; init; }

    public double HeightPt { get; init; }

    public double TopMarginPt { get; init; }

    public double BottomMarginPt { get; init; }

    public double InnerMarginPt { get; init; }

    public double OuterMarginPt { get; init; }

    public bool MirrorMargins { get; init; }

    public string? HeaderTemplate { get; init; }

    public string? FooterTemplate { get; init; }

    public bool ShowPageNumbers { get; init; }

    public static PageSettings DefaultA4 { get; } = new();
}

public enum AssetKind
{
    Image = 0,
    Font = 1,
    SourceScan = 2,
}

public sealed record AssetReference
{
    public AssetReference(
        AssetId id,
        AssetKind kind,
        string relativePath,
        string mediaType,
        string? sha256 = null,
        long? byteLength = null,
        string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);

        Id = id;
        Kind = kind;
        RelativePath = relativePath.Trim();
        MediaType = mediaType.Trim();
        Sha256 = string.IsNullOrWhiteSpace(sha256) ? null : sha256.Trim();
        ByteLength = byteLength;
        DisplayName = displayName;
    }

    public AssetId Id { get; init; }

    public AssetKind Kind { get; init; }

    public string RelativePath { get; init; }

    public string MediaType { get; init; }

    public string? Sha256 { get; init; }

    public long? ByteLength { get; init; }

    public string? DisplayName { get; init; }
}
