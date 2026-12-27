using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Layout.Contracts;

public sealed record PdfExportOptions
{
    public PdfExportOptions(
        string outputPath,
        bool embedPermittedFonts = true,
        string? title = null,
        string? author = null,
        bool requireIdenticalFonts = true,
        bool allowAuthorizedOutlines = true,
        BookDocument? document = null,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ProjectManifest? manifest = null)
    {
        OutputPath = outputPath;
        EmbedPermittedFonts = embedPermittedFonts;
        Title = title;
        Author = author;
        RequireIdenticalFonts = requireIdenticalFonts;
        AllowAuthorizedOutlines = allowAuthorizedOutlines;
        Document = document;
        Assets = assets.IsDefault ? ImmutableArray<ProjectAssetPayload>.Empty : assets;
        Manifest = manifest;
    }

    public string OutputPath { get; init; }

    public bool EmbedPermittedFonts { get; init; }

    public string? Title { get; init; }

    public string? Author { get; init; }

    public bool RequireIdenticalFonts { get; init; }

    public bool AllowAuthorizedOutlines { get; init; }

    public BookDocument? Document { get; init; }

    public ImmutableArray<ProjectAssetPayload> Assets { get; init; }

    public ProjectManifest? Manifest { get; init; }
}

public sealed record PdfFontRenderPlanEntry(
    bool IsMusicSubFont,
    string FontKey,
    string DisplayIdentifier,
    PdfFontExportPolicy Policy);

public sealed record PdfExportPreflightResult
{
    public PdfExportPreflightResult(
        DocumentResourceReport? resourceReport,
        ImmutableArray<PdfFontRenderPlanEntry> fontPlans = default)
    {
        ResourceReport = resourceReport;
        FontPlans = fontPlans.IsDefault ? ImmutableArray<PdfFontRenderPlanEntry>.Empty : fontPlans;
    }

    public DocumentResourceReport? ResourceReport { get; init; }

    public ImmutableArray<PdfFontRenderPlanEntry> FontPlans { get; init; }

    public PdfFontExportPolicy GetPolicyForFont(ResolvedFontRef fontRef)
    {
        ArgumentNullException.ThrowIfNull(fontRef);

        if (!string.IsNullOrWhiteSpace(fontRef.SubFontId))
        {
            var musicKey = BuildMusicFontKey(fontRef.SubFontId, fontRef.FontFamily);
            foreach (var entry in FontPlans)
            {
                if (entry.IsMusicSubFont && string.Equals(entry.FontKey, musicKey, StringComparison.Ordinal))
                {
                    return entry.Policy;
                }
            }

            // Fallback match by SubFontId prefix if family name differed slightly.
            var trimmedSubId = fontRef.SubFontId.Trim();
            foreach (var entry in FontPlans)
            {
                if (entry.IsMusicSubFont &&
                    entry.FontKey.StartsWith(trimmedSubId + "|", StringComparison.Ordinal))
                {
                    return entry.Policy;
                }
            }

            return PdfFontExportPolicy.Forbidden;
        }

        var textKey = BuildTextFontKey(fontRef.FontFamily, fontRef.IsBold, fontRef.IsItalic);
        foreach (var entry in FontPlans)
        {
            if (!entry.IsMusicSubFont && string.Equals(entry.FontKey, textKey, StringComparison.Ordinal))
            {
                return entry.Policy;
            }
        }

        return PdfFontExportPolicy.Forbidden;
    }

    public static string BuildMusicFontKey(string subFontId, string familyName)
        => $"{subFontId.Trim()}|{familyName.Trim().ToLowerInvariant()}";

    public static string BuildTextFontKey(string fontFamily, bool isBold, bool isItalic)
        => $"{fontFamily.Trim().ToLowerInvariant()}|{(isBold ? '1' : '0')}|{(isItalic ? '1' : '0')}";
}

public interface IPdfExporter
{
    Task<Result<Unit, Diagnostic>> ExportAsync(
        LayoutSnapshot layout,
        PdfExportOptions options,
        CancellationToken cancellationToken = default);
}
