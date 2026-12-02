using ByzWrite.Application.Services;
using PDFtoImage;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Pdf;

/// <summary>
/// Reports readiness of SkiaSharp (vector PDF) and PDFtoImage (PDF rasterization).
/// </summary>
public sealed class SkiaPdfRuntimeService : IPdfRuntimeService
{
    public BackendRuntimeInfo GetBackendInfo()
    {
        var skiaVersion = typeof(SKDocument).Assembly.GetName().Version?.ToString() ?? "unknown";
        var rasterVersion = typeof(Conversion).Assembly.GetName().Version?.ToString() ?? "unknown";
        return new BackendRuntimeInfo(
            Subsystem: "Pdf",
            BackendName: "SkiaSharp + PDFtoImage",
            Version: $"{skiaVersion} / {rasterVersion}",
            IsAvailable: true,
            StatusSummary: "Vector PDF and PDF rasterizer assemblies loaded");
    }
}
