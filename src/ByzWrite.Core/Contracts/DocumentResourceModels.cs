using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Core.Contracts;

public sealed record ReferencedTextFontSpec
{
    public ReferencedTextFontSpec(string fontFamily, bool isBold = false, bool isItalic = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFamily);

        FontFamily = fontFamily.Trim();
        IsBold = isBold;
        IsItalic = isItalic;
    }

    public string FontFamily { get; init; }

    public bool IsBold { get; init; }

    public bool IsItalic { get; init; }
}

public static class DocumentFontReferenceCollector
{
    public static ImmutableArray<FontProfileId> CollectReferencedFontProfileIds(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var ids = new HashSet<FontProfileId>();

        foreach (var musicStyle in document.Styles.MusicStyles)
        {
            ids.Add(musicStyle.FontProfileId);
        }

        foreach (var section in document.MusicSections)
        {
            if (section.DefaultFontProfileId is { } sectionFontId)
            {
                ids.Add(sectionFontId);
            }
        }

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case NeumeCluster cluster:
                        ids.Add(cluster.MusicFontProfileId);
                        break;
                    case MartyriaNode martyria:
                        ids.Add(martyria.MusicFontProfileId);
                        break;
                }
            }
        }

        return [.. ids.OrderBy(static id => id.Value, StringComparer.Ordinal)];
    }

    public static ImmutableArray<ReferencedTextFontSpec> CollectReferencedTextFonts(BookDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var styles = document.Styles;
        var defaultTextStyle = styles.FindTextStyle(styles.DefaultTextStyleId)
            ?? styles.TextStyles.FirstOrDefault();
        var defaultMusicStyle = styles.FindMusicStyle(styles.DefaultMusicStyleId)
            ?? styles.MusicStyles.FirstOrDefault();

        var seen = new HashSet<(string FamilyLower, bool IsBold, bool IsItalic)>();
        var result = new List<ReferencedTextFontSpec>();

        void AddStyle(TextStyle? style)
        {
            if (style is null || string.IsNullOrWhiteSpace(style.FontFamily))
            {
                return;
            }

            var family = style.FontFamily.Trim();
            var key = (family.ToLowerInvariant(), style.IsBold, style.IsItalic);
            if (seen.Add(key))
            {
                result.Add(new ReferencedTextFontSpec(family, style.IsBold, style.IsItalic));
            }
        }

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case TextRun textRun:
                    {
                        var style = styles.ResolveTextStyle(textRun.TextStyleId) ?? defaultTextStyle;
                        AddStyle(style);
                        break;
                    }
                    case NeumeCluster cluster when cluster.Lyrics is not null:
                    {
                        var musicStyle = cluster.MusicStyleId is { } msid
                            ? styles.FindMusicStyle(msid) ?? defaultMusicStyle
                            : defaultMusicStyle;
                        var lyricsStyle = cluster.Lyrics.TextStyleId is { } lsid
                            ? styles.ResolveTextStyle(lsid)
                            : null;
                        lyricsStyle ??= musicStyle?.LyricsTextStyleId is { } mlsid
                            ? styles.ResolveTextStyle(mlsid)
                            : null;
                        lyricsStyle ??= defaultMusicStyle?.LyricsTextStyleId is { } dmlsid
                            ? styles.ResolveTextStyle(dmlsid)
                            : null;
                        lyricsStyle ??= defaultTextStyle;

                        AddStyle(lyricsStyle);
                        break;
                    }
                }
            }
        }

        result.Sort(static (a, b) =>
        {
            var familyCmp = StringComparer.OrdinalIgnoreCase.Compare(a.FontFamily, b.FontFamily);
            if (familyCmp != 0)
            {
                return familyCmp;
            }

            var boldCmp = a.IsBold.CompareTo(b.IsBold);
            return boldCmp != 0 ? boldCmp : a.IsItalic.CompareTo(b.IsItalic);
        });

        return [.. result];
    }
}

public sealed record ImageAssetImportData
{
    public ImageAssetImportData(
        string fileName,
        string mediaType,
        int pixelWidth,
        int pixelHeight,
        double defaultWidthPt,
        double defaultHeightPt,
        ImmutableArray<byte> content,
        string? sha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        if (!double.IsFinite(defaultWidthPt) || defaultWidthPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultWidthPt));
        }

        if (!double.IsFinite(defaultHeightPt) || defaultHeightPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultHeightPt));
        }

        var normalizedContent = ImmutableArrayEquality.Normalize(content);
        if (normalizedContent.IsEmpty)
        {
            throw new ArgumentException("Image content cannot be empty.", nameof(content));
        }

        FileName = fileName.Trim();
        MediaType = mediaType.Trim().ToLowerInvariant();
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        DefaultWidthPt = defaultWidthPt;
        DefaultHeightPt = defaultHeightPt;
        Content = normalizedContent;
        Sha256 = string.IsNullOrWhiteSpace(sha256)
            ? ProjectAssetPayload.ComputeSha256Hex(normalizedContent.AsSpan())
            : sha256.Trim().ToLowerInvariant();
    }

    public string FileName { get; init; }

    public string MediaType { get; init; }

    public int PixelWidth { get; init; }

    public int PixelHeight { get; init; }

    public double DefaultWidthPt { get; init; }

    public double DefaultHeightPt { get; init; }

    public ImmutableArray<byte> Content { get; init; }

    public string Sha256 { get; init; }

    public static (double WidthPt, double HeightPt) ComputeFittedDimensionsPt(
        int pixelWidth,
        int pixelHeight,
        double maxWidthPt,
        double maxHeightPt,
        double sourceDpi = 96.0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        if (!double.IsFinite(maxWidthPt) || maxWidthPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWidthPt));
        }

        if (!double.IsFinite(maxHeightPt) || maxHeightPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHeightPt));
        }

        if (!double.IsFinite(sourceDpi) || sourceDpi <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceDpi));
        }

        var scaleToPt = 72.0 / sourceDpi;
        var rawWidthPt = pixelWidth * scaleToPt;
        var rawHeightPt = pixelHeight * scaleToPt;

        var fitScale = Math.Min(1.0, Math.Min(maxWidthPt / rawWidthPt, maxHeightPt / rawHeightPt));
        var widthPt = Math.Max(1.0, Math.Round(rawWidthPt * fitScale, 2));
        var heightPt = Math.Max(1.0, Math.Round(rawHeightPt * fitScale, 2));
        return (widthPt, heightPt);
    }

    public static (double WidthPt, double HeightPt) ScaleRetainingAspectRatio(
        double currentWidthPt,
        double currentHeightPt,
        double? targetWidthPt = null,
        double? targetHeightPt = null)
    {
        if (!double.IsFinite(currentWidthPt) || currentWidthPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentWidthPt));
        }

        if (!double.IsFinite(currentHeightPt) || currentHeightPt <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentHeightPt));
        }

        if (targetWidthPt.HasValue && (!double.IsFinite(targetWidthPt.Value) || targetWidthPt.Value <= 0.0))
        {
            throw new ArgumentOutOfRangeException(nameof(targetWidthPt));
        }

        if (targetHeightPt.HasValue && (!double.IsFinite(targetHeightPt.Value) || targetHeightPt.Value <= 0.0))
        {
            throw new ArgumentOutOfRangeException(nameof(targetHeightPt));
        }

        double scale;
        if (targetWidthPt.HasValue && targetHeightPt.HasValue)
        {
            scale = Math.Min(targetWidthPt.Value / currentWidthPt, targetHeightPt.Value / currentHeightPt);
        }
        else if (targetWidthPt.HasValue)
        {
            scale = targetWidthPt.Value / currentWidthPt;
        }
        else if (targetHeightPt.HasValue)
        {
            scale = targetHeightPt.Value / currentHeightPt;
        }
        else
        {
            scale = 1.0;
        }

        var widthPt = Math.Max(1.0, Math.Round(currentWidthPt * scale, 2));
        var heightPt = Math.Max(1.0, Math.Round(currentHeightPt * scale, 2));
        return (widthPt, heightPt);
    }

    public bool Equals(ImageAssetImportData? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(FileName, other.FileName, StringComparison.Ordinal)
            && string.Equals(MediaType, other.MediaType, StringComparison.Ordinal)
            && PixelWidth == other.PixelWidth
            && PixelHeight == other.PixelHeight
            && DefaultWidthPt.Equals(other.DefaultWidthPt)
            && DefaultHeightPt.Equals(other.DefaultHeightPt)
            && string.Equals(Sha256, other.Sha256, StringComparison.Ordinal)
            && Content.AsSpan().SequenceEqual(other.Content.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(FileName, StringComparer.Ordinal);
        hash.Add(MediaType, StringComparer.Ordinal);
        hash.Add(PixelWidth);
        hash.Add(PixelHeight);
        hash.Add(DefaultWidthPt);
        hash.Add(DefaultHeightPt);
        hash.Add(Sha256, StringComparer.Ordinal);
        hash.AddBytes(Content.AsSpan());
        return hash.ToHashCode();
    }
}

public enum ResourceAvailabilityStatus
{
    Available = 0,
    FallbackUsed = 1,
    Missing = 2,
    HashMismatch = 3,
}

public enum PdfFontExportPolicy
{
    Unknown = 0,
    EmbedFont = 1,
    VectorOutlines = 2,
    Forbidden = 3,
}

public sealed record FontAvailabilityItem(
    bool IsMusicFont,
    string Identifier,
    string? ExpectedVersion,
    string? ExpectedSha256,
    string? ResolvedFamilyOrProfile,
    string? ResolvedVersion,
    string? ResolvedSha256,
    ResourceAvailabilityStatus Status,
    Diagnostic? Diagnostic = null,
    bool IsBold = false,
    bool IsItalic = false,
    PdfFontExportPolicy PdfExportPolicy = PdfFontExportPolicy.Unknown);

public sealed record ImageAssetAvailabilityItem(
    AssetId AssetId,
    string RelativePath,
    string MediaType,
    long? ByteLength,
    ResourceAvailabilityStatus Status,
    Diagnostic? Diagnostic = null);

public sealed record DocumentResourceReport
{
    public DocumentResourceReport(
        ImmutableArray<FontAvailabilityItem> fonts = default,
        ImmutableArray<ImageAssetAvailabilityItem> assets = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        Fonts = ImmutableArrayEquality.Normalize(fonts);
        Assets = ImmutableArrayEquality.Normalize(assets);
        Diagnostics = ImmutableArrayEquality.Normalize(diagnostics);
    }

    public ImmutableArray<FontAvailabilityItem> Fonts { get; init; }

    public ImmutableArray<ImageAssetAvailabilityItem> Assets { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool HasMissingFonts
        => Fonts.Any(static f => f.Status is ResourceAvailabilityStatus.Missing or ResourceAvailabilityStatus.FallbackUsed);

    public bool HasFontHashOrVersionMismatch
        => Fonts.Any(static f => f.Status == ResourceAvailabilityStatus.HashMismatch);

    public bool HasMissingAssets
        => Assets.Any(static a => a.Status != ResourceAvailabilityStatus.Available);

    public bool HasForbiddenPdfFonts
        => Fonts.Any(static f => f.PdfExportPolicy == PdfFontExportPolicy.Forbidden);

    public bool HasWarnings
        => HasMissingFonts || HasFontHashOrVersionMismatch || HasMissingAssets || !Diagnostics.IsEmpty;

    public bool CanExportAsIdentical
        => !HasMissingFonts
           && !HasFontHashOrVersionMismatch
           && !HasMissingAssets
           && !Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error);

    public bool Equals(DocumentResourceReport? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ImmutableArrayEquality.SequenceEqual(Fonts, other.Fonts)
            && ImmutableArrayEquality.SequenceEqual(Assets, other.Assets)
            && ImmutableArrayEquality.SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ImmutableArrayEquality.GetHashCode(Fonts));
        hash.Add(ImmutableArrayEquality.GetHashCode(Assets));
        hash.Add(ImmutableArrayEquality.GetHashCode(Diagnostics));
        return hash.ToHashCode();
    }
}
