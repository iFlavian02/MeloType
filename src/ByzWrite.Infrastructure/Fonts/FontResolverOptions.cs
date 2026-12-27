using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Infrastructure.Fonts;

public sealed record FontResolverOptions
{
    public static readonly ImmutableArray<string> DefaultFallbackTextFamilies =
    [
        "Noto Serif",
        "Times New Roman",
        "Palatino Linotype",
        "Palatino",
        "Georgia",
        "DejaVu Serif",
        "Liberation Serif",
        "Segoe UI",
        "Arial",
        "Helvetica",
    ];

    public string? ProfilesDirectory { get; init; }

    public string? FontsDirectory { get; init; }

    public FontProfileId? DefaultFallbackNotationProfileId { get; init; }

    public ImmutableArray<string> FallbackTextFontFamilies { get; init; } = DefaultFallbackTextFamilies;

    public ImmutableArray<string> AdditionalFontSearchDirectories { get; init; } = ImmutableArray<string>.Empty;

    public ImmutableArray<string> ExplicitTextFontFiles { get; init; } = ImmutableArray<string>.Empty;

    public static FontResolverOptions CreateDefault()
    {
        var baseDir = AppContext.BaseDirectory;
        var baseProfiles = Path.Combine(baseDir, "Assets", "notation", "profiles");
        var baseFonts = Path.Combine(baseDir, "Assets", "fonts");

        if (Directory.Exists(baseProfiles) && Directory.Exists(baseFonts))
        {
            return new FontResolverOptions
            {
                ProfilesDirectory = baseProfiles,
                FontsDirectory = baseFonts,
                DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
            };
        }

        var current = baseDir;
        for (var i = 0; i < 8 && current is not null; i++)
        {
            var candidateProfiles = Path.Combine(current, "Assets", "notation", "profiles");
            var candidateFonts = Path.Combine(current, "Assets", "fonts");
            if (Directory.Exists(candidateProfiles))
            {
                return new FontResolverOptions
                {
                    ProfilesDirectory = candidateProfiles,
                    FontsDirectory = Directory.Exists(candidateFonts) ? candidateFonts : null,
                    DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
                };
            }

            current = Directory.GetParent(current)?.FullName;
        }

        return new FontResolverOptions
        {
            ProfilesDirectory = baseProfiles,
            FontsDirectory = baseFonts,
            DefaultFallbackNotationProfileId = FontProfileId.DefaultEzPsaltica,
        };
    }
}
