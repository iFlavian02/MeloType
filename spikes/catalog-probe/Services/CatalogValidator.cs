using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using ByzWrite.Spikes.CatalogProbe.Models;

namespace ByzWrite.Spikes.CatalogProbe.Services;

public sealed record ValidationSummary(
    bool AllChecksPassed,
    int TotalSignCount,
    int MinimalSignCount,
    int ExtendedSignCount,
    int OpenIssueCount,
    int ProfileSignCount,
    double MinimalProfileCoveragePercent,
    int ResolvedEzReferenceCount,
    int ResolvedProfileGlyphCount,
    ImmutableArray<string> Errors);

public static partial class CatalogValidator
{
    private static readonly Regex SemVerRegex = SemVerPattern();
    private static readonly Regex IdSlugRegex = IdSlugPattern();
    private static readonly Regex SignIdRegex = SignIdPattern();
    private static readonly Regex IssueIdRegex = IssueIdPattern();
    private static readonly Regex SubFontIdRegex = SubFontIdPattern();
    private static readonly Regex Sha256Regex = Sha256Pattern();
    private static readonly Regex CharHexRegex = CharHexPattern();

    private static readonly HashSet<string> AllowedCatalogRootProps = new(StringComparer.Ordinal)
    {
        "schemaVersion", "catalogVersion", "catalogId", "displayName", "description", "signs", "openIssues"
    };

    private static readonly HashSet<string> AllowedProfileRootProps = new(StringComparer.Ordinal)
    {
        "schemaVersion", "profileId", "profileVersion", "displayName",
        "compositionStrategy", "licensing", "subFonts", "metrics", "signs"
    };

    public static ValidationSummary ValidateAll(
        NotationCatalog catalog,
        JsonElement catalogRoot,
        NotationFontProfile profile,
        JsonElement profileRoot,
        FontLoader fonts)
    {
        var errors = ImmutableArray.CreateBuilder<string>();

        ValidateCatalogSchema(catalog, catalogRoot, errors);
        ValidateProfileSchema(profile, profileRoot, fonts, errors);

        int resolvedEzRefs = 0;
        int resolvedProfileGlyphs = 0;

        // Cross-check every sign's ezReference against actual EZ TTFs via HarfBuzz
        foreach (CatalogSignEntry sign in catalog.Signs)
        {
            if (sign.EzReference is null)
            {
                continue;
            }

            if (!fonts.TryResolveGlyphId(sign.EzReference.SubFontId, sign.EzReference.CharCode, out uint gid) || gid == 0)
            {
                errors.Add($"Sign '{sign.SignId}' ezReference ({sign.EzReference.SubFontId}, charCode={sign.EzReference.CharCode}) resolved to .notdef.");
            }
            else
            {
                resolvedEzRefs++;
            }

            if (sign.EzReference.ContextualChars is { IsDefaultOrEmpty: false } ctxChars)
            {
                foreach (string c in ctxChars)
                {
                    if (c.Length == 0 || !fonts.TryResolveGlyphId(sign.EzReference.SubFontId, c[0], out uint cGid) || cGid == 0)
                    {
                        errors.Add($"Sign '{sign.SignId}' contextualChar '{c}' in '{sign.EzReference.SubFontId}' resolved to .notdef.");
                    }
                    else
                    {
                        resolvedEzRefs++;
                    }
                }
            }
        }

        // Cross-check 100% MinimalVertical coverage in ez-psaltica-v1.json
        var minimalSigns = catalog.Signs.Where(s => s.Tier == CatalogTier.MinimalVertical).ToList();
        var extendedSigns = catalog.Signs.Where(s => s.Tier == CatalogTier.ExtendedPlanned).ToList();
        int coveredMinimal = 0;

        foreach (CatalogSignEntry sign in minimalSigns)
        {
            if (!profile.Signs.ContainsKey(sign.SignId))
            {
                errors.Add($"MinimalVertical sign '{sign.SignId}' is missing from ez-psaltica-v1.json.");
            }
            else
            {
                coveredMinimal++;
            }
        }

        // Verify all profile glyphs resolve via HarfBuzz
        foreach ((string signId, SignMapping mapping) in profile.Signs)
        {
            if (!fonts.TryResolveGlyphId(mapping.DefaultGlyph.SubFontId, mapping.DefaultGlyph.CharCode ?? -1, out uint defGid) || defGid == 0)
            {
                errors.Add($"Profile sign '{signId}' defaultGlyph failed HarfBuzz resolution.");
            }
            else
            {
                resolvedProfileGlyphs++;
            }

            if (mapping.ContextualVariants is { IsDefaultOrEmpty: false } variants)
            {
                foreach (ContextualVariantRule rule in variants)
                {
                    if (!fonts.TryResolveGlyphId(rule.Glyph.SubFontId, rule.Glyph.CharCode ?? -1, out uint varGid) || varGid == 0)
                    {
                        errors.Add($"Profile sign '{signId}' contextualVariant '{rule.Description}' failed HarfBuzz resolution.");
                    }
                    else
                    {
                        resolvedProfileGlyphs++;
                    }
                }
            }
        }

        double coveragePct = minimalSigns.Count == 0
            ? 0
            : Math.Round(100.0 * coveredMinimal / minimalSigns.Count, 2);

        return new ValidationSummary(
            AllChecksPassed: errors.Count == 0,
            TotalSignCount: catalog.Signs.Length,
            MinimalSignCount: minimalSigns.Count,
            ExtendedSignCount: extendedSigns.Count,
            OpenIssueCount: catalog.OpenIssues.Length,
            ProfileSignCount: profile.Signs.Count,
            MinimalProfileCoveragePercent: coveragePct,
            ResolvedEzReferenceCount: resolvedEzRefs,
            ResolvedProfileGlyphCount: resolvedProfileGlyphs,
            Errors: errors.ToImmutable());
    }

    private static void ValidateCatalogSchema(
        NotationCatalog catalog,
        JsonElement root,
        ImmutableArray<string>.Builder errors)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Catalog root must be a JSON object.");
            return;
        }

        foreach (string req in AllowedCatalogRootProps)
        {
            if (!root.TryGetProperty(req, out _))
            {
                errors.Add($"Catalog missing required root property '{req}'.");
            }
        }

        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (!AllowedCatalogRootProps.Contains(prop.Name))
            {
                errors.Add($"Catalog unexpected root property '{prop.Name}'.");
            }
        }

        if (!SemVerRegex.IsMatch(catalog.SchemaVersion))
        {
            errors.Add($"Invalid catalog schemaVersion '{catalog.SchemaVersion}'.");
        }
        if (!SemVerRegex.IsMatch(catalog.CatalogVersion))
        {
            errors.Add($"Invalid catalogVersion '{catalog.CatalogVersion}'.");
        }
        if (!IdSlugRegex.IsMatch(catalog.CatalogId))
        {
            errors.Add($"Invalid catalogId '{catalog.CatalogId}'.");
        }
        if (string.IsNullOrWhiteSpace(catalog.DisplayName) || string.IsNullOrWhiteSpace(catalog.Description))
        {
            errors.Add("Catalog displayName and description must be non-empty.");
        }

        var issueIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (CatalogIssue issue in catalog.OpenIssues)
        {
            if (!IssueIdRegex.IsMatch(issue.IssueId))
            {
                errors.Add($"Invalid issueId '{issue.IssueId}'.");
            }
            if (!issueIds.Add(issue.IssueId))
            {
                errors.Add($"Duplicate issueId '{issue.IssueId}'.");
            }
            if (string.IsNullOrWhiteSpace(issue.Title) || string.IsNullOrWhiteSpace(issue.Description) || string.IsNullOrWhiteSpace(issue.ResolutionCriteria))
            {
                errors.Add($"Issue '{issue.IssueId}' has empty title, description, or resolutionCriteria.");
            }
            if (issue.AffectedSignIds.IsDefaultOrEmpty)
            {
                errors.Add($"Issue '{issue.IssueId}' must list at least one affectedSignId or '*'.");
            }
        }

        var signIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (CatalogSignEntry sign in catalog.Signs)
        {
            if (!SignIdRegex.IsMatch(sign.SignId))
            {
                errors.Add($"Invalid signId '{sign.SignId}'.");
            }
            if (!signIds.Add(sign.SignId))
            {
                errors.Add($"Duplicate signId '{sign.SignId}'.");
            }
            if (string.IsNullOrWhiteSpace(sign.NameEn) || string.IsNullOrWhiteSpace(sign.NameRo) || string.IsNullOrWhiteSpace(sign.NameEl))
            {
                errors.Add($"Sign '{sign.SignId}' must have non-empty nameEn, nameRo, and nameEl.");
            }
            if (string.IsNullOrWhiteSpace(sign.VisualExample))
            {
                errors.Add($"Sign '{sign.SignId}' must have non-empty visualExample.");
            }
            foreach (string issueId in sign.OpenIssueIds)
            {
                if (!issueIds.Contains(issueId))
                {
                    errors.Add($"Sign '{sign.SignId}' references unknown openIssueId '{issueId}'.");
                }
            }
            if (sign.DefaultShortcut is { Provisional: true } && !sign.OpenIssueIds.Contains("ISS-CAT-003"))
            {
                errors.Add($"Sign '{sign.SignId}' has provisional shortcut without referencing ISS-CAT-003.");
            }
            if (sign.Status.Display == DisplaySupportStatus.MappedUnverified && sign.OpenIssueIds.IsDefaultOrEmpty)
            {
                errors.Add($"Sign '{sign.SignId}' is MappedUnverified without an explicit openIssueId.");
            }
        }

        foreach (CatalogSignEntry sign in catalog.Signs)
        {
            foreach (string excl in sign.Compatibility.MutuallyExclusiveWith)
            {
                if (!signIds.Contains(excl))
                {
                    errors.Add($"Sign '{sign.SignId}' mutuallyExclusiveWith references unknown signId '{excl}'.");
                }
            }
        }

        foreach (CatalogIssue issue in catalog.OpenIssues)
        {
            foreach (string target in issue.AffectedSignIds)
            {
                if (target != "*" && !signIds.Contains(target))
                {
                    errors.Add($"Issue '{issue.IssueId}' affectedSignIds references unknown signId '{target}'.");
                }
            }
        }
    }

    private static void ValidateProfileSchema(
        NotationFontProfile profile,
        JsonElement root,
        FontLoader fonts,
        ImmutableArray<string>.Builder errors)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Font profile root must be a JSON object.");
            return;
        }

        foreach (string req in AllowedProfileRootProps)
        {
            if (!root.TryGetProperty(req, out _))
            {
                errors.Add($"Font profile missing required root property '{req}'.");
            }
        }

        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (!AllowedProfileRootProps.Contains(prop.Name))
            {
                errors.Add($"Font profile unexpected root property '{prop.Name}'.");
            }
        }

        if (!SemVerRegex.IsMatch(profile.SchemaVersion) || !SemVerRegex.IsMatch(profile.ProfileVersion))
        {
            errors.Add("Font profile has invalid SemVer.");
        }
        if (!IdSlugRegex.IsMatch(profile.ProfileId))
        {
            errors.Add($"Invalid profileId '{profile.ProfileId}'.");
        }
        if (profile.Licensing.AllowRedistribution || profile.Licensing.AllowDocumentEmbedding || profile.Licensing.AllowPdfEmbedding)
        {
            errors.Add("EZ font profile must keep allowRedistribution/Embedding = false until ISS-CAT-006 is resolved.");
        }

        var subFontIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (SubFontDescriptor sf in profile.SubFonts)
        {
            if (!SubFontIdRegex.IsMatch(sf.SubFontId) || !subFontIds.Add(sf.SubFontId))
            {
                errors.Add($"Invalid or duplicate subFontId '{sf.SubFontId}'.");
            }
            if (sf.Sha256 is null || !Sha256Regex.IsMatch(sf.Sha256))
            {
                errors.Add($"SubFont '{sf.SubFontId}' missing valid sha256.");
            }
            else
            {
                LoadedFont loaded = fonts.GetFont(sf.SubFontId);
                if (!string.Equals(loaded.ActualSha256, sf.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"SubFont '{sf.SubFontId}' SHA-256 mismatch: expected {sf.Sha256}, actual {loaded.ActualSha256}.");
                }
            }
        }

        foreach ((string signId, SignMapping mapping) in profile.Signs)
        {
            if (!SignIdRegex.IsMatch(signId))
            {
                errors.Add($"Profile invalid signId '{signId}'.");
            }
            if (!subFontIds.Contains(mapping.DefaultGlyph.SubFontId))
            {
                errors.Add($"Profile '{signId}' references unknown subFontId '{mapping.DefaultGlyph.SubFontId}'.");
            }
            if (mapping.DefaultGlyph.CharHex is not null && !CharHexRegex.IsMatch(mapping.DefaultGlyph.CharHex))
            {
                errors.Add($"Profile '{signId}' invalid charHex '{mapping.DefaultGlyph.CharHex}'.");
            }
            if (mapping.PlacementMode == PlacementMode.BackstrikeFromBaseEnd && mapping.AdvancePolicy != AdvancePolicy.ZeroAdvance)
            {
                errors.Add($"Profile '{signId}' uses BackstrikeFromBaseEnd without AdvancePolicy.ZeroAdvance.");
            }
        }
    }

    [GeneratedRegex("^[0-9]+\\.[0-9]+\\.[0-9]+$")]
    private static partial Regex SemVerPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{1,63}$")]
    private static partial Regex IdSlugPattern();

    [GeneratedRegex("^[a-z0-9]+(\\.[a-z0-9_-]+)+$")]
    private static partial Regex SignIdPattern();

    [GeneratedRegex("^ISS-CAT-[0-9]{3}$")]
    private static partial Regex IssueIdPattern();

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{1,31}$")]
    private static partial Regex SubFontIdPattern();

    [GeneratedRegex("^[a-fA-F0-9]{64}$")]
    private static partial Regex Sha256Pattern();

    [GeneratedRegex("^U\\+[0-9A-F]{4,6}$")]
    private static partial Regex CharHexPattern();
}
