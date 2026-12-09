using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public sealed record PdfExportOptions(
    string OutputPath,
    bool EmbedPermittedFonts = true,
    string? Title = null,
    string? Author = null,
    bool RequireIdenticalFonts = true);

public interface IPdfExporter
{
    Task<Result<Unit, Diagnostic>> ExportAsync(
        LayoutSnapshot layout,
        PdfExportOptions options,
        CancellationToken cancellationToken = default);
}
