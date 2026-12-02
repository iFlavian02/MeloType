using System.Text.Json;

namespace ByzWrite.Spikes.PlatformProbe;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static int Main(string[] args)
    {
        string? outDirArg = null;
        bool skipAudioDevice = false;

        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                outDirArg = args[++i];
            }
            else if (string.Equals(args[i], "--no-audio-device", StringComparison.OrdinalIgnoreCase))
            {
                skipAudioDevice = true;
            }
        }

        string repoRoot = FindRepoRoot();
        string outDir = outDirArg is not null
            ? Path.GetFullPath(outDirArg)
            : Path.Combine(repoRoot, "spikes", "platform-probe", "out");

        PdfRasterReport pdfReport = (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
            ? PdfRasterProbe.Run(repoRoot, outDir)
            : throw new PlatformNotSupportedException("PlatformProbe only targets Windows, macOS, and Linux.");
        DualToneAudioReport audioReport = DualToneAudioProbe.Run(outDir, skipAudioDevice);

        var fullReport = new
        {
            stage = "S00.4",
            os = Environment.OSVersion.ToString(),
            architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            pdfRasterizer = pdfReport,
            dualToneAudio = audioReport
        };

        string reportPath = Path.Combine(outDir, "platform-probe-report.json");
        File.WriteAllText(reportPath, JsonSerializer.Serialize(fullReport, JsonOptions) + Environment.NewLine);

        Console.WriteLine($"[S00.4] PDFtoImage: probe.pdf={pdfReport.ProbePdfPageCount}p ({pdfReport.RasterizedWidthPx}x{pdfReport.RasterizedHeightPx}px, ink={pdfReport.InkPixelRatio:P2}), EZ-CharacterTables={pdfReport.EzTablePageCount}p (rot90={pdfReport.EzTableRot90WidthPx}x{pdfReport.EzTableRot90HeightPx}px)");
        Console.WriteLine($"[S00.4] SoundFlow: dualToneVerified={audioReport.SimultaneousDualToneVerified}, isonMag={audioReport.GoertzelIsonMag}, melodyMag={audioReport.GoertzelMelodyMag}, ctrl440={audioReport.GoertzelControl440HzMag}");
        Console.WriteLine($"[S00.4] AudioDevice: count={audioReport.PlaybackDeviceCount}, default='{audioReport.DefaultDeviceName}', played={audioReport.AudioPlaybackSucceeded}");
        Console.WriteLine($"[S00.4] Report: {reportPath}");

        return 0;
    }

    private static string FindRepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir, "ByzWrite.csproj")))
            {
                return dir;
            }
            dir = Directory.GetParent(dir)?.FullName;
        }

        string cwd = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(cwd, "ByzWrite.csproj")))
        {
            return cwd;
        }

        throw new DirectoryNotFoundException("Could not locate ByzWrite repository root.");
    }
}
