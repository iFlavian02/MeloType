using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Validation;
using Xunit;

namespace ByzWrite.UnitTests.Fonts;

public sealed class NotationFontProfileLoaderTests
{
    public static NotationFontProfile LoadProductionEzProfile()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "profiles", "ez-psaltica-v1.json");
        Assert.True(File.Exists(path), $"Missing notation profile asset at '{path}'.");

        var json = File.ReadAllText(path);
        var result = NotationFontProfileLoader.LoadFromJson(json);
        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(e => e.Message)) : string.Empty);
        return result.Value;
    }

    [Fact]
    public void Production_ez_psaltica_profile_loads_all_subfonts_and_signs()
    {
        var profile = LoadProductionEzProfile();

        Assert.Equal("1.0.0", profile.SchemaVersion);
        Assert.Equal(FontProfileId.DefaultEzPsaltica, profile.ProfileId);
        Assert.Equal("1.0.0", profile.ProfileVersion);
        Assert.Equal(CompositionStrategy.GeometricAnchors, profile.CompositionStrategy);
        Assert.Equal(6, profile.SubFonts.Length);
        Assert.All(profile.SubFonts, static sf => Assert.False(string.IsNullOrWhiteSpace(sf.Sha256)));
        Assert.True(profile.Signs.Length >= 49);

        Assert.True(profile.TryGetSign(new SignId("time.klasma"), out var klasma));
        Assert.NotNull(klasma);
        Assert.Equal(PlacementMode.BackstrikeFromBaseEnd, klasma.PlacementMode);
        Assert.Equal(AdvancePolicy.ZeroAdvance, klasma.AdvancePolicy);
        Assert.Equal(4, klasma.ContextualVariants.Length);
    }

    [Fact]
    public void Loader_rejects_unsupported_schema_version()
    {
        var json = CreateValidProfileJson(schemaVersion: "2.0.0");
        var result = NotationFontProfileLoader.LoadFromJson(json);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, static d => d.Code == DiagnosticCodes.FontProfileUnsupportedSchemaVersion);
    }

    [Fact]
    public void Loader_rejects_unexpected_root_property()
    {
        var json = """
        {
          "schemaVersion": "1.0.0",
          "profileId": "test-profile",
          "profileVersion": "1.0.0",
          "displayName": "Test",
          "compositionStrategy": "GeometricAnchors",
          "unexpectedField": true,
          "licensing": {
            "licenseName": "Test",
            "allowRedistribution": false,
            "allowDocumentEmbedding": false,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main_font",
              "fileName": "Test.ttf",
              "familyName": "Test",
              "role": "PrimaryNotation",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 22.0,
            "defaultClusterGapEm": 0.25,
            "lyricsBaselineOffsetEm": -0.35,
            "isonBaselineOffsetEm": 0.0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "main_font", "charCode": 48 },
              "placementMode": "Advance"
            }
          }
        }
        """;

        var result = NotationFontProfileLoader.LoadFromJson(json);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, static d => d.Code == DiagnosticCodes.FontProfileInvalidFieldValue);
    }

    [Fact]
    public void Loader_rejects_duplicate_subfont_id()
    {
        var json = """
        {
          "schemaVersion": "1.0.0",
          "profileId": "test-profile",
          "profileVersion": "1.0.0",
          "displayName": "Test",
          "compositionStrategy": "GeometricAnchors",
          "licensing": {
            "licenseName": "Test",
            "allowRedistribution": false,
            "allowDocumentEmbedding": false,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main_font",
              "fileName": "Test1.ttf",
              "familyName": "Test1",
              "role": "PrimaryNotation",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode"
            },
            {
              "subFontId": "main_font",
              "fileName": "Test2.ttf",
              "familyName": "Test2",
              "role": "Special",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 22.0,
            "defaultClusterGapEm": 0.25,
            "lyricsBaselineOffsetEm": -0.35,
            "isonBaselineOffsetEm": 0.0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "main_font", "charCode": 48 },
              "placementMode": "Advance"
            }
          }
        }
        """;

        var result = NotationFontProfileLoader.LoadFromJson(json);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, static d => d.Code == DiagnosticCodes.FontProfileDuplicateSubFontId);
    }

    [Fact]
    public void Loader_rejects_unknown_subfont_reference_in_default_glyph_and_contextual_variant()
    {
        var json = """
        {
          "schemaVersion": "1.0.0",
          "profileId": "test-profile",
          "profileVersion": "1.0.0",
          "displayName": "Test",
          "compositionStrategy": "GeometricAnchors",
          "licensing": {
            "licenseName": "Test",
            "allowRedistribution": false,
            "allowDocumentEmbedding": false,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main_font",
              "fileName": "Test.ttf",
              "familyName": "Test",
              "role": "PrimaryNotation",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 22.0,
            "defaultClusterGapEm": 0.25,
            "lyricsBaselineOffsetEm": -0.35,
            "isonBaselineOffsetEm": 0.0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "missing_subfont", "charCode": 48 },
              "placementMode": "Advance",
              "contextualVariants": [
                {
                  "when": { "baseWidthClass": "Narrow" },
                  "glyph": { "subFontId": "missing_variant_subfont", "charCode": 49 }
                }
              ]
            }
          }
        }
        """;

        var result = NotationFontProfileLoader.LoadFromJson(json);

        Assert.True(result.IsFailure);
        Assert.Equal(2, result.Error.Count(static d => d.Code == DiagnosticCodes.FontProfileUnknownSubFontRef));
    }

    [Fact]
    public void Loader_rejects_glyph_ref_without_target_or_invalid_sha256()
    {
        var json = """
        {
          "schemaVersion": "1.0.0",
          "profileId": "test-profile",
          "profileVersion": "1.0.0",
          "displayName": "Test",
          "compositionStrategy": "GeometricAnchors",
          "licensing": {
            "licenseName": "Test",
            "allowRedistribution": false,
            "allowDocumentEmbedding": false,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main_font",
              "fileName": "Test.ttf",
              "familyName": "Test",
              "role": "PrimaryNotation",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode",
              "sha256": "not-a-valid-sha"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 22.0,
            "defaultClusterGapEm": 0.25,
            "lyricsBaselineOffsetEm": -0.35,
            "isonBaselineOffsetEm": 0.0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "main_font" },
              "placementMode": "Advance"
            }
          }
        }
        """;

        var result = NotationFontProfileLoader.LoadFromJson(json);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, static d => d.Code == DiagnosticCodes.FontProfileInvalidFieldValue);
        Assert.Contains(result.Error, static d => d.Code == DiagnosticCodes.FontProfileMissingRequiredField);
    }

    private static string CreateValidProfileJson(string schemaVersion = "1.0.0")
        => $$"""
        {
          "schemaVersion": "{{schemaVersion}}",
          "profileId": "test-profile",
          "profileVersion": "1.0.0",
          "displayName": "Test",
          "compositionStrategy": "GeometricAnchors",
          "licensing": {
            "licenseName": "Test",
            "allowRedistribution": false,
            "allowDocumentEmbedding": false,
            "allowPdfEmbedding": false
          },
          "subFonts": [
            {
              "subFontId": "main_font",
              "fileName": "Test.ttf",
              "familyName": "Test",
              "role": "PrimaryNotation",
              "unitsPerEm": 2048,
              "cmapMode": "Unicode"
            }
          ],
          "metrics": {
            "defaultFontSizePt": 22.0,
            "defaultClusterGapEm": 0.25,
            "lyricsBaselineOffsetEm": -0.35,
            "isonBaselineOffsetEm": 0.0
          },
          "signs": {
            "neume.ison": {
              "defaultGlyph": { "subFontId": "main_font", "charCode": 48 },
              "placementMode": "Advance"
            }
          }
        }
        """;
}
