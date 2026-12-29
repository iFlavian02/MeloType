using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Fonts;

public sealed class FontResolverTests
{
    [Fact]
    public void Real_ez_psaltica_profile_loads_all_six_subfonts_with_verified_hashes()
    {
        using var resolver = new DefaultFontResolver();

        Assert.Empty(resolver.LoadDiagnostics);

        var resolved = resolver.ResolveNotationProfile(FontProfileId.DefaultEzPsaltica);

        Assert.False(resolved.IsFallback);
        Assert.Equal(NotationFallbackMode.None, resolved.FallbackMode);
        Assert.Equal(CompositionStrategy.GeometricAnchors, resolved.EffectiveCompositionStrategy);
        Assert.NotNull(resolved.Profile);
        Assert.Equal(6, resolved.SubFonts.Length);

        foreach (var subFont in resolved.SubFonts)
        {
            Assert.True(subFont.IsLoaded, $"Sub-font '{subFont.Descriptor.SubFontId}' failed to load.");
            Assert.Equal(HashVerificationStatus.Verified, subFont.HashStatus);
            Assert.NotNull(subFont.ActualIdentity);
            Assert.Equal(subFont.Descriptor.Sha256, subFont.ActualIdentity.Sha256Hex, ignoreCase: true);
            Assert.Equal(2048, subFont.ActualIdentity.UnitsPerEm);
            Assert.False(subFont.ActualIdentity.HasGpos);
            Assert.False(subFont.ActualIdentity.HasGsub);
            Assert.Equal(64, subFont.ActualIdentity.Sha256Hex.Length);
        }
    }

    [Fact]
    public void Picker_lists_only_valid_notation_profiles_and_rejects_arbitrary_fonts()
    {
        using var resolver = new DefaultFontResolver();

        var available = resolver.GetAvailableMusicFontProfiles();
        Assert.Single(available);
        Assert.Equal(FontProfileId.DefaultEzPsaltica, available[0].ProfileId);
        Assert.True(available[0].IsComplete);

        Assert.True(resolver.ValidateMusicFontCandidate("ez-psaltica").IsSuccess);

        foreach (var incompatible in new[] { "Arial", "Times New Roman", "Noto Serif", "EZ Omega", "NonExistentFont" })
        {
            var check = resolver.ValidateMusicFontCandidate(incompatible);
            Assert.True(check.IsFailure, $"Expected '{incompatible}' to be rejected.");
            Assert.Equal(DiagnosticCodes.FontMusicFontIncompatible, check.Error.Code);
        }
    }

    [Fact]
    public void Missing_notation_profile_produces_diagnostic_and_explicit_profile_fallback()
    {
        using var resolver = new DefaultFontResolver();

        var missingId = new FontProfileId("missing-psaltica");
        var resolved = resolver.ResolveNotationProfile(missingId);

        Assert.True(resolved.IsFallback);
        Assert.Equal(NotationFallbackMode.ProfileFallback, resolved.FallbackMode);
        Assert.Equal(missingId, resolved.RequestedProfileId);
        Assert.NotNull(resolved.Profile);
        Assert.Equal(FontProfileId.DefaultEzPsaltica, resolved.Profile.ProfileId);
        Assert.Contains(resolved.Diagnostics, static d => d.Code == DiagnosticCodes.FontProfileNotFound);
    }

    [Fact]
    public void Empty_profiles_directory_produces_diagnostic_placeholder_fallback()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-empty-profiles-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var resolver = new DefaultFontResolver(new FontResolverOptions
            {
                ProfilesDirectory = tempRoot,
                FontsDirectory = tempRoot,
            });

            var resolved = resolver.ResolveNotationProfile(FontProfileId.DefaultEzPsaltica);

            Assert.True(resolved.IsFallback);
            Assert.Equal(NotationFallbackMode.DiagnosticPlaceholder, resolved.FallbackMode);
            Assert.Null(resolved.Profile);
            Assert.Empty(resolved.SubFonts);
            Assert.Contains(resolved.Diagnostics, static d => d.Code == DiagnosticCodes.FontProfileNotFound);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Missing_or_tampered_subfont_produces_explicit_diagnostics()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-font-diag-{Guid.NewGuid():N}");
        var profilesDir = Path.Combine(tempRoot, "profiles");
        var fontsDir = Path.Combine(tempRoot, "fonts");
        Directory.CreateDirectory(profilesDir);
        Directory.CreateDirectory(fontsDir);

        try
        {
            var sourceProfilePath = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "profiles", "ez-psaltica-v1.json");
            File.Copy(sourceProfilePath, Path.Combine(profilesDir, "ez-psaltica-v1.json"));

            // Copy one real font and tamper with its last byte to trigger hash mismatch; leave the other 5 missing.
            var sourceFontPath = Path.Combine(AppContext.BaseDirectory, "Assets", "fonts", "EZ Psaltica.TTF");
            var tamperedBytes = File.ReadAllBytes(sourceFontPath);
            tamperedBytes[^1] ^= 0xFF;
            File.WriteAllBytes(Path.Combine(fontsDir, "EZ Psaltica.TTF"), tamperedBytes);

            using var resolver = new DefaultFontResolver(new FontResolverOptions
            {
                ProfilesDirectory = profilesDir,
                FontsDirectory = fontsDir,
            });

            var resolved = resolver.ResolveNotationProfile(FontProfileId.DefaultEzPsaltica);

            Assert.False(resolved.IsFallback);
            Assert.Equal(NotationFallbackMode.DiagnosticPlaceholder, resolved.FallbackMode);
            Assert.Contains(resolved.Diagnostics, static d => d.Code == DiagnosticCodes.FontSubFontHashMismatch);
            Assert.Contains(resolved.Diagnostics, static d => d.Code == DiagnosticCodes.FontSubFontFileMissing);

            Assert.True(resolved.TryGetSubFont("ez_psaltica", out var tamperedSub));
            Assert.NotNull(tamperedSub);
            Assert.True(tamperedSub.IsLoaded);
            Assert.Equal(HashVerificationStatus.Mismatch, tamperedSub.HashStatus);

            Assert.True(resolved.TryGetSubFont("ez_fthora", out var missingSub));
            Assert.NotNull(missingSub);
            Assert.False(missingSub.IsLoaded);
            Assert.Equal(HashVerificationStatus.FileMissing, missingSub.HashStatus);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Missing_text_font_falls_back_with_diagnostic_and_unicode_coverage()
    {
        using var resolver = new DefaultFontResolver();

        var result = resolver.ResolveTextFont("NonExistentFontFamily_XYZ_123", 12.0, language: "ro");

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : string.Empty);
        var resolved = result.Value;
        Assert.True(resolved.IsFallback);
        Assert.Equal("NonExistentFontFamily_XYZ_123", resolved.RequestedFontFamily);
        Assert.NotEqual("NonExistentFontFamily_XYZ_123", resolved.EffectiveFont.FontFamily);
        Assert.False(string.IsNullOrWhiteSpace(resolved.Identity.Sha256Hex));
        Assert.Contains(resolved.Diagnostics, static d => d.Code == DiagnosticCodes.FontTextFallbackUsed);

        var handleResult = resolver.ResolveLoadedFont(resolved.EffectiveFont);
        Assert.True(handleResult.IsSuccess);
        Assert.Equal(resolved.Identity.Sha256Hex, handleResult.Value.Identity.Sha256Hex);
        Assert.True(handleResult.Value.CoversUnicodeSample("ăâîșțĂÂÎȘȚΚύριεἐλέησονψυχῶνἡμῶν"));
    }

    [Fact]
    public void Bundled_Noto_Serif_resolves_all_four_styles_without_fallback_and_appears_in_available_families()
    {
        using var resolver = new DefaultFontResolver(FontResolverOptions.CreateDefault());

        foreach (var (isBold, isItalic) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            var resolved = resolver.ResolveTextFont("Noto Serif", 11.0, isBold, isItalic);
            Assert.True(resolved.IsSuccess, resolved.IsFailure ? resolved.Error.Message : string.Empty);
            Assert.False(resolved.Value.IsFallback, $"Expected bundled Noto Serif (bold={isBold}, italic={isItalic}) to resolve without fallback.");
            Assert.False(resolved.Value.Identity.IsPdfEmbeddingRestrictedByOs2);
        }

        var available = resolver.GetAvailableTextFontFamilies();
        Assert.Contains("Noto Serif", available, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Composition_root_resolves_IFontResolver_and_ILoadedFontProvider()
    {
        using var provider = CompositionRoot.BuildServiceProvider();

        var resolver = provider.GetRequiredService<IFontResolver>();
        var loadedProvider = provider.GetRequiredService<ILoadedFontProvider>();

        Assert.Same(resolver, loadedProvider);
        Assert.NotEmpty(resolver.GetAvailableMusicFontProfiles());
    }
}
