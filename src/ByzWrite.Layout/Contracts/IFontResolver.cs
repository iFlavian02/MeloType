using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public enum HashVerificationStatus
{
    Verified = 0,
    Mismatch = 1,
    NotDeclared = 2,
    FileMissing = 3,
}

public enum NotationFallbackMode
{
    None = 0,
    ProfileFallback = 1,
    DiagnosticPlaceholder = 2,
}

public sealed record FontIdentity(
    string FamilyName,
    string? VersionString,
    string Sha256Hex,
    string? FilePath,
    int UnitsPerEm,
    int AscenderUnits,
    int DescenderUnits,
    bool HasGpos,
    bool HasGsub,
    ushort? Os2FsType = null)
{
    public bool IsPdfEmbeddingRestrictedByOs2
        => Os2FsType is { } fs && (((fs & 0x000F) == 0x0002) || ((fs & 0x0200) != 0));
}

public sealed record ResolvedSubFont
{
    public ResolvedSubFont(
        SubFontDescriptor descriptor,
        bool isLoaded,
        HashVerificationStatus hashStatus,
        FontIdentity? actualIdentity = null,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        Descriptor = descriptor;
        IsLoaded = isLoaded;
        HashStatus = hashStatus;
        ActualIdentity = actualIdentity;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public SubFontDescriptor Descriptor { get; init; }

    public bool IsLoaded { get; init; }

    public HashVerificationStatus HashStatus { get; init; }

    public FontIdentity? ActualIdentity { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}

public sealed record NotationFontPickerEntry
{
    public NotationFontPickerEntry(
        FontProfileId profileId,
        string displayName,
        string profileVersion,
        CompositionStrategy compositionStrategy,
        bool isComplete,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileVersion);

        ProfileId = profileId;
        DisplayName = displayName;
        ProfileVersion = profileVersion;
        CompositionStrategy = compositionStrategy;
        IsComplete = isComplete;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public FontProfileId ProfileId { get; init; }

    public string DisplayName { get; init; }

    public string ProfileVersion { get; init; }

    public CompositionStrategy CompositionStrategy { get; init; }

    public bool IsComplete { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}

public sealed record ResolvedNotationProfile
{
    public ResolvedNotationProfile(
        FontProfileId requestedProfileId,
        NotationFontProfile? profile,
        bool isFallback,
        NotationFallbackMode fallbackMode,
        CompositionStrategy? effectiveCompositionStrategy,
        ImmutableArray<ResolvedSubFont> subFonts = default,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        RequestedProfileId = requestedProfileId;
        Profile = profile;
        IsFallback = isFallback;
        FallbackMode = fallbackMode;
        EffectiveCompositionStrategy = effectiveCompositionStrategy;
        SubFonts = subFonts.IsDefault ? ImmutableArray<ResolvedSubFont>.Empty : subFonts;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public FontProfileId RequestedProfileId { get; init; }

    public NotationFontProfile? Profile { get; init; }

    public bool IsFallback { get; init; }

    public NotationFallbackMode FallbackMode { get; init; }

    public CompositionStrategy? EffectiveCompositionStrategy { get; init; }

    public ImmutableArray<ResolvedSubFont> SubFonts { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }

    public bool TryGetSubFont(string subFontId, out ResolvedSubFont? resolvedSubFont)
    {
        if (string.IsNullOrWhiteSpace(subFontId))
        {
            resolvedSubFont = null;
            return false;
        }

        foreach (var subFont in SubFonts)
        {
            if (string.Equals(subFont.Descriptor.SubFontId, subFontId, StringComparison.Ordinal))
            {
                resolvedSubFont = subFont;
                return true;
            }
        }

        resolvedSubFont = null;
        return false;
    }
}

public sealed record ResolvedTextFont
{
    public ResolvedTextFont(
        string requestedFontFamily,
        ResolvedFontRef effectiveFont,
        FontIdentity identity,
        bool isFallback,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedFontFamily);
        ArgumentNullException.ThrowIfNull(effectiveFont);
        ArgumentNullException.ThrowIfNull(identity);

        RequestedFontFamily = requestedFontFamily;
        EffectiveFont = effectiveFont;
        Identity = identity;
        IsFallback = isFallback;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public string RequestedFontFamily { get; init; }

    public ResolvedFontRef EffectiveFont { get; init; }

    public FontIdentity Identity { get; init; }

    public bool IsFallback { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}

public interface IFontResolver
{
    ImmutableArray<Diagnostic> LoadDiagnostics { get; }

    ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles();

    ImmutableArray<string> GetAvailableTextFontFamilies() => ImmutableArray<string>.Empty;

    Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName);

    ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId);

    Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
        string fontFamily,
        double fontSizePt,
        bool isBold = false,
        bool isItalic = false,
        string? language = null);
}
