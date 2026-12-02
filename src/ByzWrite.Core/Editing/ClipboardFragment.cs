using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Editing;

public sealed record ClipboardFragment
{
    public const string CurrentFormatVersion = "1.0.0";
    public const string SemanticMimeType = "application/vnd.byzwrite.fragment+json";

    public ClipboardFragment(
        string formatVersion,
        ImmutableArray<DocumentBlock> blocks,
        ImmutableArray<ParagraphStyle> referencedParagraphStyles = default,
        ImmutableArray<TextStyle> referencedTextStyles = default,
        ImmutableArray<MusicStyle> referencedMusicStyles = default,
        ImmutableArray<AssetReference> referencedAssets = default,
        ImmutableArray<MusicSection> sourceMusicSections = default,
        string plainTextFallback = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formatVersion);
        ArgumentNullException.ThrowIfNull(plainTextFallback);

        FormatVersion = formatVersion;
        Blocks = ImmutableArrayEquality.Normalize(blocks);
        ReferencedParagraphStyles = ImmutableArrayEquality.Normalize(referencedParagraphStyles);
        ReferencedTextStyles = ImmutableArrayEquality.Normalize(referencedTextStyles);
        ReferencedMusicStyles = ImmutableArrayEquality.Normalize(referencedMusicStyles);
        ReferencedAssets = ImmutableArrayEquality.Normalize(referencedAssets);
        SourceMusicSections = ImmutableArrayEquality.Normalize(sourceMusicSections);
        PlainTextFallback = plainTextFallback;
    }

    public string FormatVersion { get; init; }

    public ImmutableArray<DocumentBlock> Blocks { get; init; }

    public ImmutableArray<ParagraphStyle> ReferencedParagraphStyles { get; init; }

    public ImmutableArray<TextStyle> ReferencedTextStyles { get; init; }

    public ImmutableArray<MusicStyle> ReferencedMusicStyles { get; init; }

    public ImmutableArray<AssetReference> ReferencedAssets { get; init; }

    public ImmutableArray<MusicSection> SourceMusicSections { get; init; }

    public string PlainTextFallback { get; init; }

    public bool Equals(ClipboardFragment? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(FormatVersion, other.FormatVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(Blocks, other.Blocks)
            && ImmutableArrayEquality.SequenceEqual(ReferencedParagraphStyles, other.ReferencedParagraphStyles)
            && ImmutableArrayEquality.SequenceEqual(ReferencedTextStyles, other.ReferencedTextStyles)
            && ImmutableArrayEquality.SequenceEqual(ReferencedMusicStyles, other.ReferencedMusicStyles)
            && ImmutableArrayEquality.SequenceEqual(ReferencedAssets, other.ReferencedAssets)
            && ImmutableArrayEquality.SequenceEqual(SourceMusicSections, other.SourceMusicSections)
            && string.Equals(PlainTextFallback, other.PlainTextFallback, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(FormatVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(Blocks));
        hash.Add(ImmutableArrayEquality.GetHashCode(ReferencedParagraphStyles));
        hash.Add(ImmutableArrayEquality.GetHashCode(ReferencedTextStyles));
        hash.Add(ImmutableArrayEquality.GetHashCode(ReferencedMusicStyles));
        hash.Add(ImmutableArrayEquality.GetHashCode(ReferencedAssets));
        hash.Add(ImmutableArrayEquality.GetHashCode(SourceMusicSections));
        hash.Add(PlainTextFallback, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

public sealed record ClipboardPayload(
    ClipboardFragment? SemanticFragment,
    string PlainText)
{
    public bool IsEmpty => SemanticFragment is null && string.IsNullOrEmpty(PlainText);

    public static ClipboardPayload FromPlainText(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        return new(null, plainText);
    }

    public static ClipboardPayload FromSemantic(ClipboardFragment fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);
        return new(fragment, fragment.PlainTextFallback);
    }
}
