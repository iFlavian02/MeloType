using Avalonia;
using ByzWrite.Spikes.InputProbe.Services;

namespace ByzWrite.Spikes.InputProbe;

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

        if (headless)
        {
            string outDir = outDirArg is not null
                ? Path.GetFullPath(outDirArg)
                : Path.Combine(AppContext.BaseDirectory, "out");

            InputProbeReport report = HeadlessProbeRunner.RunAll(outDir);
            foreach (ScenarioResult s in report.Scenarios)
            {
                Console.WriteLine($"[S00.5] {(s.Passed ? "PASS" : "FAIL")} {s.Id}: {s.Details}");
            }
            Console.WriteLine($"[S00.5] Summary: {report.PassedCount}/{report.TotalCount} scenarios passed.");
            Console.WriteLine($"[S00.5] Report: {Path.Combine(outDir, "input-probe-report.json")}");

            return report.AllPassed ? 0 : 1;
        }

        var controller = new InputProbeController();
        AppBuilder.Configure(() => new App(controller))
            .UsePlatformDetect()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(args);

        return 0;
    }
}
