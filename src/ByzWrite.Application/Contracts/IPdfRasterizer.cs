using System.Collections.Immutable;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public sealed record RasterizedPageResult(
    ImmutableArray<byte> PngBytes,
    int PixelWidth,
    int PixelHeight,
    int Dpi,
    int RotationDegrees);

public interface IPdfRasterizer
{
    Task<Result<RasterizedPageResult, Diagnostic>> RasterizePageAsync(
        string pdfFilePath,
        int pageIndex,
        int dpi = 150,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default);
}
