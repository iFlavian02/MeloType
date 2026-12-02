using System.Text.Encodings.Web;
using System.Text.Json;
using ByzWrite.Spikes.CatalogProbe.Models;
using ByzWrite.Spikes.CatalogProbe.Services;

namespace ByzWrite.Spikes.CatalogProbe;

public static class Program
{
    public static int Main(string[] args)
    {
        string repoRoot = FontLoader.FindRepoRoot();
        string outputDir = ParseOutputDir(args) ?? Path.Combine(repoRoot, "spikes", "catalog-probe", "out");
        Directory.CreateDirectory(outputDir);

        string catalogPath = Path.Combine(repoRoot, "Assets", "notation", "catalog-v1.json");
        string profilePath = Path.Combine(repoRoot, "Assets", "notation", "profiles", "ez-psaltica-v1.json");

        (NotationCatalog catalog, JsonDocument catalogDoc) = CatalogLoader.Load(catalogPath);
        (NotationFontProfile profile, JsonDocument profileDoc) = FontProfileLoader.Load(profilePath);

        using (catalogDoc)
        using (profileDoc)
        using (var fonts = FontLoader.Load(profile, repoRoot))
        {
            ValidationSummary validation = CatalogValidator.ValidateAll(
                catalog,
                catalogDoc.RootElement,
                profile,
                profileDoc.RootElement,
                fonts);

            SpecimenRenderResult specimen = SpecimenRenderer.RenderMinimalSpecimen(
                catalog,
                profile,
                fonts,
                outputDir);

            bool passed = validation.AllChecksPassed
                && validation.MinimalProfileCoveragePercent >= 100.0
                && specimen.NotdefCount == 0
                && specimen.PdfIsVectorOnly;

            var report = new
            {
                schemaVersion = "1.0.0",
                catalogVersion = catalog.CatalogVersion,
                profileId = profile.ProfileId,
                profileVersion = profile.ProfileVersion,
                allChecksPassed = passed,
                totalSignCount = validation.TotalSignCount,
                minimalSignCount = validation.MinimalSignCount,
                extendedSignCount = validation.ExtendedSignCount,
                openIssueCount = validation.OpenIssueCount,
                profileSignCount = validation.ProfileSignCount,
                minimalProfileCoveragePercent = validation.MinimalProfileCoveragePercent,
                resolvedEzReferenceCount = validation.ResolvedEzReferenceCount,
                resolvedProfileGlyphCount = validation.ResolvedProfileGlyphCount,
                specimenPageCount = specimen.PageCount,
                specimenTotalGlyphCount = specimen.TotalGlyphCount,
                notdefCount = specimen.NotdefCount,
                pdfIsVectorOnly = specimen.PdfIsVectorOnly,
                errors = validation.Errors
            };

            string reportPath = Path.Combine(outputDir, "catalog-probe-report.json");
            string reportJson = JsonSerializer.Serialize(report, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            File.WriteAllText(reportPath, reportJson);

            Console.WriteLine($"CatalogProbe: allChecksPassed={passed} | minimal={validation.MinimalSignCount} | extended={validation.ExtendedSignCount} | coverage={validation.MinimalProfileCoveragePercent}% | issues={validation.OpenIssueCount} | notdef={specimen.NotdefCount} | vectorPdf={specimen.PdfIsVectorOnly}");

            if (!validation.Errors.IsEmpty)
            {
                Console.Error.WriteLine("Validation errors:");
                foreach (string err in validation.Errors)
                {
                    Console.Error.WriteLine($"  - {err}");
                }
            }

            return passed ? 0 : 1;
        }
    }

    private static string? ParseOutputDir(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--out")
            {
                return Path.GetFullPath(args[i + 1]);
            }
        }
        return null;
    }
}
