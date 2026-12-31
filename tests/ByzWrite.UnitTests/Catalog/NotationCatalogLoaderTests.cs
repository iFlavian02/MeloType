using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using Xunit;

namespace ByzWrite.UnitTests.Catalog;

public sealed class NotationCatalogLoaderTests
{
    public static NotationCatalog LoadProductionCatalog()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "notation", "catalog-v1.json");
        Assert.True(File.Exists(path), $"Missing catalog asset at '{path}'.");

        var json = File.ReadAllText(path);
        var result = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(e => e.Message)) : string.Empty);
        return result.Value;
    }

    [Fact]
    public void Production_catalog_v1_loads_all_113_signs_and_10_open_issues()
    {
        var catalog = LoadProductionCatalog();

        Assert.Equal("1.0.0", catalog.SchemaVersion);
        Assert.Equal("1.0.0", catalog.CatalogVersion);
        Assert.Equal(190, catalog.Signs.Length);
        Assert.Equal(49, catalog.Signs.Count(s => s.Tier == CatalogTier.MinimalVertical));
        Assert.Equal(141, catalog.Signs.Count(s => s.Tier == CatalogTier.ExtendedPlanned));
        Assert.Equal(10, catalog.OpenIssues.Length);
        Assert.True(catalog.ContainsSign(new SignId("neume.oligon")));
        Assert.True(catalog.ContainsSign(new SignId("time.klasma")));
    }

    [Fact]
    public void Loader_rejects_unsupported_schema_version()
    {
        var json = """
        {
          "schemaVersion": "2.0.0",
          "catalogVersion": "1.0.0",
          "catalogId": "test",
          "displayName": "Test",
          "description": "Test",
          "signs": [
            {
              "signId": "neume.ison",
              "tier": "MinimalVertical",
              "category": "IntervalBase",
              "semanticRole": "BaseNeume",
              "nameEn": "Ison",
              "nameRo": "Ison",
              "nameEl": "Ison",
              "visualExample": "0",
              "allowedAnchorRoles": ["above"],
              "compatibility": { "canBeClusterBase": true, "canBeComponent": false, "maxPerCluster": 1, "mutuallyExclusiveWith": [] },
              "status": { "editing": "Supported", "display": "Validated", "playback": "MinimalProfile", "ai": "TargetV1" },
              "openIssueIds": []
            }
          ],
          "openIssues": []
        }
        """;

        var result = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, d => d.Code == DiagnosticCodes.CatUnsupportedSchemaVersion);
    }

    [Fact]
    public void Loader_rejects_duplicate_sign_ids()
    {
        var json = """
        {
          "schemaVersion": "1.0.0",
          "catalogVersion": "1.0.0",
          "catalogId": "test",
          "displayName": "Test",
          "description": "Test",
          "signs": [
            {
              "signId": "neume.ison",
              "tier": "MinimalVertical",
              "category": "IntervalBase",
              "semanticRole": "BaseNeume",
              "nameEn": "Ison",
              "nameRo": "Ison",
              "nameEl": "Ison",
              "visualExample": "0",
              "allowedAnchorRoles": ["above"],
              "compatibility": { "canBeClusterBase": true, "canBeComponent": false, "maxPerCluster": 1, "mutuallyExclusiveWith": [] },
              "status": { "editing": "Supported", "display": "Validated", "playback": "MinimalProfile", "ai": "TargetV1" },
              "openIssueIds": []
            },
            {
              "signId": "neume.ison",
              "tier": "MinimalVertical",
              "category": "IntervalBase",
              "semanticRole": "BaseNeume",
              "nameEn": "Ison2",
              "nameRo": "Ison2",
              "nameEl": "Ison2",
              "visualExample": "0",
              "allowedAnchorRoles": ["above"],
              "compatibility": { "canBeClusterBase": true, "canBeComponent": false, "maxPerCluster": 1, "mutuallyExclusiveWith": [] },
              "status": { "editing": "Supported", "display": "Validated", "playback": "MinimalProfile", "ai": "TargetV1" },
              "openIssueIds": []
            }
          ],
          "openIssues": []
        }
        """;

        var result = NotationCatalogLoader.LoadFromJson(json);
        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, d => d.Code == DiagnosticCodes.CatDuplicateSignId);
    }
}
