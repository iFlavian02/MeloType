using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

/// <summary>
/// Inspects fonts (music notation profiles and text fonts) and embedded image assets
/// against the local <see cref="IFontResolver"/> and package manifest before rendering or identical PDF export.
/// </summary>
public interface IDocumentResourcePreflightService
{
    DocumentResourceReport Inspect(
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ProjectManifest? manifest = null);

    Result<DocumentResourceReport, Diagnostic> ValidateForIdenticalExport(
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ProjectManifest? manifest = null);

    Result<PdfExportPreflightResult, Diagnostic> ValidateForPdfExport(
        LayoutSnapshot layout,
        PdfExportOptions options);
}
