using Avalonia;
using ByzWrite.Spikes.FontProbe.Export;
using ByzWrite.Spikes.FontProbe.Models;
using ByzWrite.Spikes.FontProbe.Rendering;
using ByzWrite.Spikes.FontProbe.Services;

namespace ByzWrite.Spikes.FontProbe;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool headless = false;
        string? outDirArg = null;

        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--headless", StringComparison.OrdinalIgnoreCase))
            {
                headless = true;
            }
            else if (string.Equals(args[i], "--out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                outDirArg = args[++i];
            }
        }

        string repoRoot = FontRegistry.FindRepoRoot();
        string profilePath = Path.Combine(repoRoot, "spikes", "font-probe", "ez-probe-profile.json");
        string outDir = outDirArg is not null
            ? Path.GetFullPath(outDirArg)
            : Path.Combine(repoRoot, "spikes", "font-probe", "out");

        NotationFontProfile profile = ProfileLoader.LoadAndValidate(profilePath);
        using FontRegistry fonts = FontRegistry.Load(profile, repoRoot);
        ProbeDisplayList displayList = ProbeSceneBuilder.Build(profile, fonts);

        if (headless)
        {
            string pdfPath = Path.Combine(outDir, "probe.pdf");
            string pngPath = Path.Combine(outDir, "probe.png");
            string jsonPath = Path.Combine(outDir, "probe-geometry.json");

            DisplayListRenderer.ExportPdf(pdfPath, displayList);
            DisplayListRenderer.ExportPng(pngPath, displayList);
            GeometryReportWriter.Write(jsonPath, displayList);

            ProbeSummary s = displayList.Summary;
            Console.WriteLine($"[S00.2] Profile: {s.ProfileId} ({s.CompositionStrategy})");
            Console.WriteLine($"[S00.2] Text font: {s.TextFontFamily} ({s.TextFontFile})");
            Console.WriteLine($"[S00.2] Combinations: {s.CombinationCount} | Total glyphs: {s.TotalGlyphCount}");
            Console.WriteLine($"[S00.2] notdefCount={s.NotdefCount}, zeroAdvanceBackstrikeDriftPt={s.ZeroAdvanceBackstrikeDriftPt}, mixedLineCollisionCount={s.MixedLineCollisionCount}");
            Console.WriteLine($"[S00.2] Outputs: {pdfPath}, {pngPath}, {jsonPath}");

            if (s.NotdefCount > 0 || s.ZeroAdvanceBackstrikeDriftPt > 0f || s.MixedLineCollisionCount > 0)
            {
                Console.Error.WriteLine("[S00.2] Verification assertion failed.");
                return 1;
            }

            return 0;
        }

        AppBuilder.Configure(() => new App(displayList))
            .UsePlatformDetect()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(args);

        return 0;
    }
}
