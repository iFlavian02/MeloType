using System.Runtime.Versioning;
using PDFtoImage;
using SkiaSharp;

namespace ByzWrite.Spikes.PlatformProbe;

public sealed record PdfRasterReport(
    int ProbePdfPageCount,
    float ProbePdfWidthPt,
    float ProbePdfHeightPt,
    int RasterizedWidthPx,
    int RasterizedHeightPx,
    int ReferenceWidthPx,
    int ReferenceHeightPx,
    double InkPixelRatio,
    int EzTablePageCount,
    int EzTableRot90WidthPx,
    int EzTableRot90HeightPx);

[SupportedOSPlatform("windows")]
[SupportedOSPlatform("macos")]
[SupportedOSPlatform("linux")]
public static class PdfRasterProbe
{
    public static PdfRasterReport Run(string repoRoot, string outDir)
    {
        Directory.CreateDirectory(outDir);

        string probePdfPath = Path.Combine(repoRoot, "spikes", "font-probe", "out", "probe.pdf");
        string referencePngPath = Path.Combine(repoRoot, "spikes", "font-probe", "out", "probe.png");
        string ezTablePdfPath = Path.Combine(repoRoot, "Assets", "fonts", "EZ-CharacterTables.pdf");

        if (!File.Exists(probePdfPath))
        {
            throw new FileNotFoundException($"Missing S00.2 probe PDF at '{probePdfPath}'.");
        }
        if (!File.Exists(referencePngPath))
        {
            throw new FileNotFoundException($"Missing S00.2 reference PNG at '{referencePngPath}'.");
        }
        if (!File.Exists(ezTablePdfPath))
        {
            throw new FileNotFoundException($"Missing EZ-CharacterTables.pdf at '{ezTablePdfPath}'.");
        }

        // 1. Rasterize S00.2 probe.pdf at 144 DPI and compare dimensions against probe.png
        byte[] probePdfBytes = File.ReadAllBytes(probePdfPath);
        int probePageCount;
        System.Drawing.SizeF probePageSizePt;
        using (var ms = new MemoryStream(probePdfBytes, writable: false))
        {
            probePageCount = Conversion.GetPageCount(ms);
        }
        using (var ms = new MemoryStream(probePdfBytes, writable: false))
        {
            probePageSizePt = Conversion.GetPageSize(ms, page: 0);
        }

        if (probePageCount != 1)
        {
            throw new InvalidOperationException($"Expected 1 page in probe.pdf, got {probePageCount}.");
        }

        string rasterizedProbePath = Path.Combine(outDir, "rasterized-probe-page0.png");
        int rastW;
        int rastH;
        double inkRatio;
        using (var ms = new MemoryStream(probePdfBytes, writable: false))
        using (SKBitmap bmp = Conversion.ToImage(ms, page: 0, options: new RenderOptions(Dpi: 144)))
        {
            rastW = bmp.Width;
            rastH = bmp.Height;
            inkRatio = ComputeNonWhiteRatio(bmp);
            SavePng(bmp, rasterizedProbePath);
        }

        using SKBitmap refBmp = SKBitmap.Decode(referencePngPath)
            ?? throw new InvalidOperationException($"Failed to decode reference PNG '{referencePngPath}'.");

        if (Math.Abs(rastW - refBmp.Width) > 2 || Math.Abs(rastH - refBmp.Height) > 2)
        {
            throw new InvalidOperationException(
                $"Rasterized PDF dimensions ({rastW}x{rastH}) do not match reference PNG ({refBmp.Width}x{refBmp.Height}).");
        }

        if (inkRatio < 0.005)
        {
            throw new InvalidOperationException($"Rasterized PDF has suspiciously low ink ratio: {inkRatio:P3}.");
        }

        // 2. Rasterize multi-page Assets/fonts/EZ-CharacterTables.pdf with 90-degree rotation
        byte[] ezBytes = File.ReadAllBytes(ezTablePdfPath);
        int ezPageCount;
        using (var ms = new MemoryStream(ezBytes, writable: false))
        {
            ezPageCount = Conversion.GetPageCount(ms);
        }

        if (ezPageCount < 2)
        {
            throw new InvalidOperationException($"Expected multi-page EZ-CharacterTables.pdf, got {ezPageCount} pages.");
        }

        string ezRot90Path = Path.Combine(outDir, "rasterized-ez-table-rot90.png");
        int rotW;
        int rotH;
        using (var ms = new MemoryStream(ezBytes, writable: false))
        using (SKBitmap rotBmp = Conversion.ToImage(ms, page: 0, options: new RenderOptions(Dpi: 150, Rotation: PdfRotation.Rotate90)))
        {
            rotW = rotBmp.Width;
            rotH = rotBmp.Height;
            if (rotW <= rotH)
            {
                throw new InvalidOperationException($"Expected landscape rotated bitmap (width > height), got {rotW}x{rotH}.");
            }
            SavePng(rotBmp, ezRot90Path);
        }

        return new PdfRasterReport(
            probePageCount,
            probePageSizePt.Width,
            probePageSizePt.Height,
            rastW,
            rastH,
            refBmp.Width,
            refBmp.Height,
            Math.Round(inkRatio, 5),
            ezPageCount,
            rotW,
            rotH);
    }

    private static double ComputeNonWhiteRatio(SKBitmap bmp)
    {
        int nonWhite = 0;
        int total = bmp.Width * bmp.Height;
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                SKColor c = bmp.GetPixel(x, y);
                if (c.Red < 245 || c.Green < 245 || c.Blue < 245)
                {
                    nonWhite++;
                }
            }
        }
        return total > 0 ? (double)nonWhite / total : 0.0;
    }

    private static void SavePng(SKBitmap bmp, string path)
    {
        using SKImage img = SKImage.FromBitmap(bmp);
        using SKData data = img.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream fs = File.Create(path);
        data.SaveTo(fs);
    }
}
