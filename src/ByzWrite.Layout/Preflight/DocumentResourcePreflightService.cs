using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.Layout.Preflight;

/// <summary>
/// Deterministic resource and font preflight checker for <see cref="BookDocument"/>.
/// Reports missing/fallback/mismatched fonts and missing/corrupt image assets,
/// and blocks identical export when any required font or asset is unavailable.
/// </summary>
public sealed class DocumentResourcePreflightService : IDocumentResourcePreflightService
{
    private readonly IFontResolver _fontResolver;

    public DocumentResourcePreflightService(IFontResolver fontResolver)
    {
        ArgumentNullException.ThrowIfNull(fontResolver);
        _fontResolver = fontResolver;
    }

    public DocumentResourceReport Inspect(
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ProjectManifest? manifest = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var fonts = ImmutableArray.CreateBuilder<FontAvailabilityItem>();
        var assetItems = ImmutableArray.CreateBuilder<ImageAssetAvailabilityItem>();
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        InspectMusicProfiles(document, manifest, fonts, diagnostics);
        InspectTextFonts(document, manifest, fonts, diagnostics);
        InspectImageAssets(document, assets, assetItems, diagnostics);

        return new DocumentResourceReport(
            fonts.ToImmutable(),
            assetItems.ToImmutable(),
            diagnostics.ToImmutable());
    }

    public Result<DocumentResourceReport, Diagnostic> ValidateForIdenticalExport(
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ProjectManifest? manifest = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var report = Inspect(document, assets, manifest);

        if (report.HasMissingFonts || report.HasFontHashOrVersionMismatch)
        {
            var problematicFonts = report.Fonts
                .Where(static f => f.Status != ResourceAvailabilityStatus.Available)
                .Select(static f => f.IsMusicFont
                    ? $"music profile '{f.Identifier}' ({f.Status})"
                    : $"text font '{f.Identifier}' ({f.Status})")
                .ToArray();

            return Result.Fail<DocumentResourceReport>(
                DiagnosticCodes.ExportBlockedMissingFont,
                $"Identical export blocked because required fonts are unavailable or mismatched: {string.Join(", ", problematicFonts)}.",
                report.Fonts.First(static f => f.Status != ResourceAvailabilityStatus.Available).Identifier);
        }

        if (report.HasMissingAssets)
        {
            var problematicAssets = report.Assets
                .Where(static a => a.Status != ResourceAvailabilityStatus.Available)
                .Select(static a => $"'{a.AssetId.Value}' ({a.Status})")
                .ToArray();

            return Result.Fail<DocumentResourceReport>(
                DiagnosticCodes.ExportBlockedMissingAsset,
                $"Identical export blocked because required image assets are missing or corrupt: {string.Join(", ", problematicAssets)}.",
                report.Assets.First(static a => a.Status != ResourceAvailabilityStatus.Available).AssetId.Value);
        }

        if (!report.CanExportAsIdentical)
        {
            var firstError = report.Diagnostics.First(static d => d.Severity == DiagnosticSeverity.Error);
            return Result.Fail<DocumentResourceReport>(firstError);
        }

        return Result.Ok(report);
    }

    public Result<PdfExportPreflightResult, Diagnostic> ValidateForPdfExport(
        LayoutSnapshot layout,
        PdfExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(options);

        if (layout.Pages.IsEmpty)
        {
            return Result.Fail<PdfExportPreflightResult>(
                DiagnosticCodes.ExportInvalidLayout,
                "PDF export failed because the layout contains no pages.");
        }

        for (var i = 0; i < layout.Pages.Length; i++)
        {
            var page = layout.Pages[i];
            if (!double.IsFinite(page.SizePt.Width) || page.SizePt.Width <= 0.0 ||
                !double.IsFinite(page.SizePt.Height) || page.SizePt.Height <= 0.0)
            {
                return Result.Fail<PdfExportPreflightResult>(
                    DiagnosticCodes.DocInvalidPageSettings,
                    $"Page {page.PageIndex} dimensions ({page.SizePt.Width}x{page.SizePt.Height}pt) must be finite positive numbers.");
            }
        }

        DocumentResourceReport? resourceReport = null;
        if (options.Document is not null)
        {
            resourceReport = Inspect(options.Document, options.Assets, options.Manifest);

            if (options.RequireIdenticalFonts &&
                (resourceReport.HasMissingFonts || resourceReport.HasFontHashOrVersionMismatch))
            {
                var problematicFonts = resourceReport.Fonts
                    .Where(static f => f.Status != ResourceAvailabilityStatus.Available)
                    .Select(static f => f.IsMusicFont
                        ? $"music profile '{f.Identifier}' ({f.Status})"
                        : $"text font '{f.Identifier}' ({f.Status})")
                    .ToArray();

                return Result.Fail<PdfExportPreflightResult>(
                    DiagnosticCodes.ExportBlockedMissingFont,
                    $"PDF export blocked because required fonts are unavailable or mismatched: {string.Join(", ", problematicFonts)}.",
                    resourceReport.Fonts.First(static f => f.Status != ResourceAvailabilityStatus.Available).Identifier);
            }

            if (resourceReport.HasMissingAssets)
            {
                var problematicAssets = resourceReport.Assets
                    .Where(static a => a.Status != ResourceAvailabilityStatus.Available)
                    .Select(static a => $"'{a.AssetId.Value}' ({a.Status})")
                    .ToArray();

                return Result.Fail<PdfExportPreflightResult>(
                    DiagnosticCodes.ExportBlockedMissingAsset,
                    $"PDF export blocked because required image assets are missing or corrupt: {string.Join(", ", problematicAssets)}.",
                    resourceReport.Assets.First(static a => a.Status != ResourceAvailabilityStatus.Available).AssetId.Value);
            }
        }

        var availableProfiles = new Dictionary<FontProfileId, ResolvedNotationProfile>();
        foreach (var entry in _fontResolver.GetAvailableMusicFontProfiles())
        {
            availableProfiles[entry.ProfileId] = _fontResolver.ResolveNotationProfile(entry.ProfileId);
        }

        if (options.Document is not null)
        {
            foreach (var profileId in DocumentFontReferenceCollector.CollectReferencedFontProfileIds(options.Document))
            {
                if (!availableProfiles.ContainsKey(profileId))
                {
                    availableProfiles[profileId] = _fontResolver.ResolveNotationProfile(profileId);
                }
            }
        }

        var fontPlans = ImmutableArray.CreateBuilder<PdfFontRenderPlanEntry>();
        var evaluatedMusicKeys = new HashSet<string>(StringComparer.Ordinal);
        var evaluatedTextKeys = new HashSet<string>(StringComparer.Ordinal);
        var missingFonts = new List<string>();
        var forbiddenFonts = new List<(string Identifier, string Reason)>();

        void EvaluateMusicSubFont(ResolvedFontRef fontRef)
        {
            var subId = fontRef.SubFontId!.Trim();
            var key = PdfExportPreflightResult.BuildMusicFontKey(subId, fontRef.FontFamily);
            if (!evaluatedMusicKeys.Add(key))
            {
                return;
            }

            ResolvedNotationProfile? ownerProfile = null;
            ResolvedSubFont? resolvedSub = null;
            foreach (var candidate in availableProfiles.Values)
            {
                if (candidate.Profile is null || candidate.IsFallback)
                {
                    continue;
                }

                if (candidate.TryGetSubFont(subId, out var sf) && sf is not null)
                {
                    if (string.Equals(sf.Descriptor.FamilyName, fontRef.FontFamily, StringComparison.OrdinalIgnoreCase))
                    {
                        ownerProfile = candidate;
                        resolvedSub = sf;
                        break;
                    }

                    ownerProfile ??= candidate;
                    resolvedSub ??= sf;
                }
            }

            if (ownerProfile?.Profile is null || resolvedSub is null || !resolvedSub.IsLoaded)
            {
                missingFonts.Add($"music sub-font '{subId}' ({fontRef.FontFamily})");
                return;
            }

            if (options.RequireIdenticalFonts && resolvedSub.HashStatus == HashVerificationStatus.Mismatch)
            {
                missingFonts.Add($"music sub-font '{subId}' in profile '{ownerProfile.Profile.ProfileId.Value}' (HashMismatch)");
                return;
            }

            var profile = ownerProfile.Profile;
            var os2Restricted = resolvedSub.ActualIdentity?.IsPdfEmbeddingRestrictedByOs2 ?? false;
            var canEmbed = options.EmbedPermittedFonts && profile.Licensing.AllowPdfEmbedding && !os2Restricted;
            var canOutline = options.AllowAuthorizedOutlines && profile.Licensing.AllowPdfOutlines;

            if (canEmbed)
            {
                fontPlans.Add(new PdfFontRenderPlanEntry(
                    IsMusicSubFont: true,
                    FontKey: key,
                    DisplayIdentifier: $"{profile.ProfileId.Value}/{subId}",
                    Policy: PdfFontExportPolicy.EmbedFont));
                return;
            }

            if (canOutline)
            {
                fontPlans.Add(new PdfFontRenderPlanEntry(
                    IsMusicSubFont: true,
                    FontKey: key,
                    DisplayIdentifier: $"{profile.ProfileId.Value}/{subId}",
                    Policy: PdfFontExportPolicy.VectorOutlines));
                return;
            }

            var reason = os2Restricted
                ? $"OS/2 fsType=0x{resolvedSub.ActualIdentity!.Os2FsType!.Value:X4} restricts embedding and outlines are not authorized"
                : !profile.Licensing.AllowPdfEmbedding
                    ? "PDF embedding disallowed and outlines are not authorized"
                    : "PDF embedding disabled by export options and outlines are not authorized";
            forbiddenFonts.Add(($"{profile.ProfileId.Value}/{subId}", reason));
            fontPlans.Add(new PdfFontRenderPlanEntry(
                IsMusicSubFont: true,
                FontKey: key,
                DisplayIdentifier: $"{profile.ProfileId.Value}/{subId}",
                Policy: PdfFontExportPolicy.Forbidden));
        }

        void EvaluateTextFont(ResolvedFontRef fontRef)
        {
            var key = PdfExportPreflightResult.BuildTextFontKey(fontRef.FontFamily, fontRef.IsBold, fontRef.IsItalic);
            if (!evaluatedTextKeys.Add(key))
            {
                return;
            }

            var resolvedResult = _fontResolver.ResolveTextFont(
                fontRef.FontFamily,
                fontRef.FontSizePt > 0.0 ? fontRef.FontSizePt : 12.0,
                fontRef.IsBold,
                fontRef.IsItalic);

            if (resolvedResult.IsFailure)
            {
                missingFonts.Add($"text font '{fontRef.FontFamily}' (Missing)");
                return;
            }

            var resolved = resolvedResult.Value;
            if (options.RequireIdenticalFonts && resolved.IsFallback)
            {
                missingFonts.Add($"text font '{fontRef.FontFamily}' (FallbackUsed: '{resolved.EffectiveFont.FontFamily}')");
                return;
            }

            var os2Restricted = resolved.Identity.IsPdfEmbeddingRestrictedByOs2;
            if (!options.EmbedPermittedFonts)
            {
                forbiddenFonts.Add((fontRef.FontFamily, "PDF embedding disabled by export options and outlines are not authorized for text fonts"));
                fontPlans.Add(new PdfFontRenderPlanEntry(
                    IsMusicSubFont: false,
                    FontKey: key,
                    DisplayIdentifier: fontRef.FontFamily,
                    Policy: PdfFontExportPolicy.Forbidden));
                return;
            }

            if (os2Restricted)
            {
                forbiddenFonts.Add((fontRef.FontFamily, $"OS/2 fsType=0x{resolved.Identity.Os2FsType!.Value:X4} restricts embedding and outlines are not authorized"));
                fontPlans.Add(new PdfFontRenderPlanEntry(
                    IsMusicSubFont: false,
                    FontKey: key,
                    DisplayIdentifier: fontRef.FontFamily,
                    Policy: PdfFontExportPolicy.Forbidden));
                return;
            }

            fontPlans.Add(new PdfFontRenderPlanEntry(
                IsMusicSubFont: false,
                FontKey: key,
                DisplayIdentifier: fontRef.FontFamily,
                Policy: PdfFontExportPolicy.EmbedFont));
        }

        void InspectLine(LineLayout line)
        {
            for (var r = 0; r < line.GlyphRuns.Length; r++)
            {
                var run = line.GlyphRuns[r];
                if (run.Glyphs.IsEmpty)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(run.Font.SubFontId))
                {
                    EvaluateMusicSubFont(run.Font);
                }
                else
                {
                    EvaluateTextFont(run.Font);
                }
            }
        }

        // Also validate referenced music profiles in Document even if no rendered glyphs are present yet (e.g. empty cluster).
        if (options.Document is not null)
        {
            var blockProfileIds = new HashSet<FontProfileId>();
            foreach (var block in options.Document.Blocks)
            {
                if (block is not FlowParagraph paragraph)
                {
                    continue;
                }

                foreach (var inline in paragraph.Inlines)
                {
                    switch (inline)
                    {
                        case NeumeCluster cluster:
                            blockProfileIds.Add(cluster.MusicFontProfileId);
                            break;
                        case MartyriaNode martyria:
                            blockProfileIds.Add(martyria.MusicFontProfileId);
                            break;
                    }
                }
            }

            foreach (var profileId in blockProfileIds.OrderBy(static id => id.Value, StringComparer.Ordinal))
            {
                if (!availableProfiles.TryGetValue(profileId, out var resolved) || resolved.Profile is null || resolved.IsFallback)
                {
                    missingFonts.Add($"music profile '{profileId.Value}' (Missing)");
                    continue;
                }

                var profile = resolved.Profile;
                var canEmbedProfile = options.EmbedPermittedFonts && profile.Licensing.AllowPdfEmbedding;
                var canOutlineProfile = options.AllowAuthorizedOutlines && profile.Licensing.AllowPdfOutlines;
                if (!canEmbedProfile && !canOutlineProfile)
                {
                    var key = $"profile|{profileId.Value}";
                    if (!forbiddenFonts.Any(f => string.Equals(f.Identifier, profileId.Value, StringComparison.Ordinal) ||
                                                 f.Identifier.StartsWith(profileId.Value + "/", StringComparison.Ordinal)))
                    {
                        var reason = !profile.Licensing.AllowPdfEmbedding
                            ? "PDF embedding disallowed and outlines are not authorized"
                            : "PDF embedding disabled by export options and outlines are not authorized";
                        forbiddenFonts.Add((profileId.Value, reason));
                        fontPlans.Add(new PdfFontRenderPlanEntry(
                            IsMusicSubFont: true,
                            FontKey: key,
                            DisplayIdentifier: profileId.Value,
                            Policy: PdfFontExportPolicy.Forbidden));
                    }
                }
            }
        }

        var payloadsById = new Dictionary<AssetId, ProjectAssetPayload>();
        if (!options.Assets.IsDefaultOrEmpty)
        {
            foreach (var payload in options.Assets)
            {
                payloadsById[payload.AssetId] = payload;
            }
        }

        var invalidAssets = new List<string>();
        var checkedAssets = new HashSet<AssetId>();

        for (var p = 0; p < layout.Pages.Length; p++)
        {
            var page = layout.Pages[p];

            for (var i = 0; i < page.Lines.Length; i++)
            {
                InspectLine(page.Lines[i]);
            }

            for (var i = 0; i < page.Furniture.Length; i++)
            {
                InspectLine(page.Furniture[i].Line);
            }

            for (var i = 0; i < page.Images.Length; i++)
            {
                var assetId = page.Images[i].AssetId;
                if (!checkedAssets.Add(assetId))
                {
                    continue;
                }

                if (!payloadsById.TryGetValue(assetId, out var payload) || payload.Content.IsDefaultOrEmpty)
                {
                    invalidAssets.Add($"'{assetId.Value}' (Missing)");
                    continue;
                }

                var actualSha = ProjectAssetPayload.ComputeSha256Hex(payload.Content.AsSpan());
                if (!string.Equals(actualSha, payload.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    invalidAssets.Add($"'{assetId.Value}' (HashMismatch)");
                }
            }
        }

        if (missingFonts.Count > 0)
        {
            return Result.Fail<PdfExportPreflightResult>(
                DiagnosticCodes.ExportBlockedMissingFont,
                $"PDF export blocked because required fonts are unavailable or mismatched: {string.Join(", ", missingFonts)}.",
                missingFonts[0]);
        }

        if (forbiddenFonts.Count > 0)
        {
            var details = forbiddenFonts.Select(static f => $"{f.Identifier} ({f.Reason})");
            return Result.Fail<PdfExportPreflightResult>(
                DiagnosticCodes.ExportBlockedForbiddenFont,
                $"PDF export blocked under ADR-003 because font embedding/outlines are not permitted for: {string.Join(", ", details)}.",
                forbiddenFonts[0].Identifier);
        }

        if (invalidAssets.Count > 0)
        {
            return Result.Fail<PdfExportPreflightResult>(
                DiagnosticCodes.ExportBlockedMissingAsset,
                $"PDF export blocked because required image assets are missing or corrupt: {string.Join(", ", invalidAssets)}.",
                invalidAssets[0]);
        }

        return Result.Ok(new PdfExportPreflightResult(resourceReport, fontPlans.ToImmutable()));
    }

    private void InspectMusicProfiles(
        BookDocument document,
        ProjectManifest? manifest,
        ImmutableArray<FontAvailabilityItem>.Builder fonts,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var profileIds = DocumentFontReferenceCollector.CollectReferencedFontProfileIds(document);
        foreach (var profileId in profileIds)
        {
            var manifestRef = manifest?.FontProfiles.FirstOrDefault(p => p.ProfileId == profileId);
            var resolved = _fontResolver.ResolveNotationProfile(profileId);

            if (resolved.Profile is null || resolved.IsFallback)
            {
                var fallbackName = resolved.Profile?.ProfileId.Value;
                var msg = fallbackName is not null
                    ? $"Music notation profile '{profileId.Value}' is not available; falling back to '{fallbackName}'."
                    : $"Music notation profile '{profileId.Value}' is not available.";

                var diag = Diagnostic.Warning(DiagnosticCodes.FontProfileNotFound, msg, profileId.Value);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: true,
                    Identifier: profileId.Value,
                    ExpectedVersion: manifestRef?.ProfileVersion,
                    ExpectedSha256: manifestRef?.SubFonts.FirstOrDefault()?.Sha256,
                    ResolvedFamilyOrProfile: fallbackName,
                    ResolvedVersion: resolved.Profile?.ProfileVersion,
                    ResolvedSha256: null,
                    Status: resolved.FallbackMode == NotationFallbackMode.ProfileFallback
                        ? ResourceAvailabilityStatus.FallbackUsed
                        : ResourceAvailabilityStatus.Missing,
                    Diagnostic: diag));
                continue;
            }

            var missingSubFont = resolved.SubFonts.FirstOrDefault(static sf => !sf.IsLoaded);
            if (missingSubFont is not null)
            {
                var diag = Diagnostic.Warning(
                    DiagnosticCodes.FontSubFontFileMissing,
                    $"Sub-font '{missingSubFont.Descriptor.FileName}' for music profile '{profileId.Value}' is missing.",
                    profileId.Value);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: true,
                    Identifier: profileId.Value,
                    ExpectedVersion: manifestRef?.ProfileVersion,
                    ExpectedSha256: manifestRef?.SubFonts.FirstOrDefault()?.Sha256,
                    ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                    ResolvedVersion: resolved.Profile.ProfileVersion,
                    ResolvedSha256: null,
                    Status: ResourceAvailabilityStatus.Missing,
                    Diagnostic: diag));
                continue;
            }

            var tamperedSubFont = resolved.SubFonts.FirstOrDefault(static sf => sf.HashStatus == HashVerificationStatus.Mismatch);
            if (tamperedSubFont is not null)
            {
                var diag = Diagnostic.Warning(
                    DiagnosticCodes.FontSubFontHashMismatch,
                    $"Sub-font '{tamperedSubFont.Descriptor.FileName}' in music profile '{profileId.Value}' failed SHA-256 verification.",
                    profileId.Value);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: true,
                    Identifier: profileId.Value,
                    ExpectedVersion: manifestRef?.ProfileVersion,
                    ExpectedSha256: tamperedSubFont.Descriptor.Sha256,
                    ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                    ResolvedVersion: resolved.Profile.ProfileVersion,
                    ResolvedSha256: tamperedSubFont.ActualIdentity?.Sha256Hex,
                    Status: ResourceAvailabilityStatus.HashMismatch,
                    Diagnostic: diag));
                continue;
            }

            if (manifestRef is not null)
            {
                if (!string.Equals(manifestRef.ProfileVersion, "unknown", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(manifestRef.ProfileVersion, resolved.Profile.ProfileVersion, StringComparison.Ordinal))
                {
                    var diag = Diagnostic.Warning(
                        DiagnosticCodes.FontVersionOrHashMismatch,
                        $"Music profile '{profileId.Value}' version '{resolved.Profile.ProfileVersion}' differs from manifest version '{manifestRef.ProfileVersion}'.",
                        profileId.Value);
                    diagnostics.Add(diag);
                    fonts.Add(new FontAvailabilityItem(
                        IsMusicFont: true,
                        Identifier: profileId.Value,
                        ExpectedVersion: manifestRef.ProfileVersion,
                        ExpectedSha256: null,
                        ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                        ResolvedVersion: resolved.Profile.ProfileVersion,
                        ResolvedSha256: null,
                        Status: ResourceAvailabilityStatus.HashMismatch,
                        Diagnostic: diag));
                    continue;
                }

                ManifestFontSubFontInfo? mismatchedExpectedSub = null;
                ResolvedSubFont? mismatchedActualSub = null;
                foreach (var expectedSub in manifestRef.SubFonts)
                {
                    if (string.IsNullOrWhiteSpace(expectedSub.Sha256))
                    {
                        continue;
                    }

                    if (resolved.TryGetSubFont(expectedSub.SubFontId, out var actualSub) &&
                        actualSub?.ActualIdentity is not null &&
                        !string.Equals(expectedSub.Sha256, actualSub.ActualIdentity.Sha256Hex, StringComparison.OrdinalIgnoreCase))
                    {
                        mismatchedExpectedSub = expectedSub;
                        mismatchedActualSub = actualSub;
                        break;
                    }
                }

                if (mismatchedExpectedSub is not null && mismatchedActualSub is not null)
                {
                    var diag = Diagnostic.Warning(
                        DiagnosticCodes.FontVersionOrHashMismatch,
                        $"Sub-font '{mismatchedExpectedSub.SubFontId}' in music profile '{profileId.Value}' has a different SHA-256 than recorded in manifest.",
                        profileId.Value);
                    diagnostics.Add(diag);
                    fonts.Add(new FontAvailabilityItem(
                        IsMusicFont: true,
                        Identifier: profileId.Value,
                        ExpectedVersion: manifestRef.ProfileVersion,
                        ExpectedSha256: mismatchedExpectedSub.Sha256,
                        ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                        ResolvedVersion: resolved.Profile.ProfileVersion,
                        ResolvedSha256: mismatchedActualSub.ActualIdentity?.Sha256Hex,
                        Status: ResourceAvailabilityStatus.HashMismatch,
                        Diagnostic: diag));
                    continue;
                }
            }

            var pdfPolicy = ComputeMusicProfilePdfPolicy(resolved.Profile);
            fonts.Add(new FontAvailabilityItem(
                IsMusicFont: true,
                Identifier: profileId.Value,
                ExpectedVersion: manifestRef?.ProfileVersion,
                ExpectedSha256: manifestRef?.SubFonts.FirstOrDefault()?.Sha256,
                ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                ResolvedVersion: resolved.Profile.ProfileVersion,
                ResolvedSha256: resolved.SubFonts.FirstOrDefault()?.ActualIdentity?.Sha256Hex,
                Status: ResourceAvailabilityStatus.Available,
                PdfExportPolicy: pdfPolicy));
        }
    }

    private static PdfFontExportPolicy ComputeMusicProfilePdfPolicy(NotationFontProfile profile)
    {
        if (profile.Licensing.AllowPdfEmbedding)
        {
            return PdfFontExportPolicy.EmbedFont;
        }

        if (profile.Licensing.AllowPdfOutlines)
        {
            return PdfFontExportPolicy.VectorOutlines;
        }

        return PdfFontExportPolicy.Forbidden;
    }

    private void InspectTextFonts(
        BookDocument document,
        ProjectManifest? manifest,
        ImmutableArray<FontAvailabilityItem>.Builder fonts,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var specs = DocumentFontReferenceCollector.CollectReferencedTextFonts(document);
        foreach (var spec in specs)
        {
            var manifestRef = manifest?.TextFonts.FirstOrDefault(tf =>
                string.Equals(tf.FontFamily, spec.FontFamily, StringComparison.OrdinalIgnoreCase) &&
                tf.IsBold == spec.IsBold &&
                tf.IsItalic == spec.IsItalic);

            var resolvedResult = _fontResolver.ResolveTextFont(spec.FontFamily, 12.0, spec.IsBold, spec.IsItalic);
            if (resolvedResult.IsFailure)
            {
                var diag = Diagnostic.Warning(
                    DiagnosticCodes.FontTextNotFound,
                    $"Text font '{spec.FontFamily}' is not available on this system.",
                    spec.FontFamily);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: false,
                    Identifier: spec.FontFamily,
                    ExpectedVersion: manifestRef?.FontVersion,
                    ExpectedSha256: manifestRef?.Sha256,
                    ResolvedFamilyOrProfile: null,
                    ResolvedVersion: null,
                    ResolvedSha256: null,
                    Status: ResourceAvailabilityStatus.Missing,
                    Diagnostic: diag,
                    IsBold: spec.IsBold,
                    IsItalic: spec.IsItalic));
                continue;
            }

            var resolved = resolvedResult.Value;
            if (resolved.IsFallback)
            {
                var diag = Diagnostic.Warning(
                    DiagnosticCodes.FontTextFallbackUsed,
                    $"Text font '{spec.FontFamily}' is unavailable; falling back to '{resolved.EffectiveFont.FontFamily}'.",
                    spec.FontFamily);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: false,
                    Identifier: spec.FontFamily,
                    ExpectedVersion: manifestRef?.FontVersion,
                    ExpectedSha256: manifestRef?.Sha256,
                    ResolvedFamilyOrProfile: resolved.EffectiveFont.FontFamily,
                    ResolvedVersion: resolved.Identity.VersionString,
                    ResolvedSha256: resolved.Identity.Sha256Hex,
                    Status: ResourceAvailabilityStatus.FallbackUsed,
                    Diagnostic: diag,
                    IsBold: spec.IsBold,
                    IsItalic: spec.IsItalic));
                continue;
            }

            if (manifestRef is not null &&
                !string.IsNullOrWhiteSpace(manifestRef.Sha256) &&
                !string.Equals(manifestRef.Sha256, resolved.Identity.Sha256Hex, StringComparison.OrdinalIgnoreCase))
            {
                var diag = Diagnostic.Warning(
                    DiagnosticCodes.FontVersionOrHashMismatch,
                    $"Text font '{spec.FontFamily}' SHA-256 differs from the version recorded in manifest.",
                    spec.FontFamily);
                diagnostics.Add(diag);
                fonts.Add(new FontAvailabilityItem(
                    IsMusicFont: false,
                    Identifier: spec.FontFamily,
                    ExpectedVersion: manifestRef.FontVersion,
                    ExpectedSha256: manifestRef.Sha256,
                    ResolvedFamilyOrProfile: resolved.EffectiveFont.FontFamily,
                    ResolvedVersion: resolved.Identity.VersionString,
                    ResolvedSha256: resolved.Identity.Sha256Hex,
                    Status: ResourceAvailabilityStatus.HashMismatch,
                    Diagnostic: diag,
                    IsBold: spec.IsBold,
                    IsItalic: spec.IsItalic));
                continue;
            }

            var textPdfPolicy = resolved.Identity.IsPdfEmbeddingRestrictedByOs2
                ? PdfFontExportPolicy.Forbidden
                : PdfFontExportPolicy.EmbedFont;
            fonts.Add(new FontAvailabilityItem(
                IsMusicFont: false,
                Identifier: spec.FontFamily,
                ExpectedVersion: manifestRef?.FontVersion,
                ExpectedSha256: manifestRef?.Sha256,
                ResolvedFamilyOrProfile: resolved.EffectiveFont.FontFamily,
                ResolvedVersion: resolved.Identity.VersionString,
                ResolvedSha256: resolved.Identity.Sha256Hex,
                Status: ResourceAvailabilityStatus.Available,
                IsBold: spec.IsBold,
                IsItalic: spec.IsItalic,
                PdfExportPolicy: textPdfPolicy));
        }
    }

    private static void InspectImageAssets(
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets,
        ImmutableArray<ImageAssetAvailabilityItem>.Builder assetItems,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var payloadsById = new Dictionary<AssetId, ProjectAssetPayload>();
        if (!assets.IsDefaultOrEmpty)
        {
            foreach (var payload in assets)
            {
                payloadsById[payload.AssetId] = payload;
            }
        }

        var docAssetsById = document.Assets.ToDictionary(static a => a.Id);
        var checkedIds = new HashSet<AssetId>();

        void CheckAsset(AssetId assetId, AssetReference? assetRef)
        {
            if (!checkedIds.Add(assetId))
            {
                return;
            }

            if (assetRef is not null && assetRef.Kind == AssetKind.Font)
            {
                return;
            }

            var relPath = assetRef?.RelativePath ?? string.Empty;
            var mediaType = assetRef?.MediaType ?? "application/octet-stream";

            if (!payloadsById.TryGetValue(assetId, out var payload))
            {
                var diag = Diagnostic.Error(
                    DiagnosticCodes.RefMissingAsset,
                    $"Image asset '{assetId.Value}' is missing from the project package.",
                    assetId.Value);
                diagnostics.Add(diag);
                assetItems.Add(new ImageAssetAvailabilityItem(
                    assetId,
                    relPath,
                    mediaType,
                    assetRef?.ByteLength,
                    ResourceAvailabilityStatus.Missing,
                    diag));
                return;
            }

            var actualSha = ProjectAssetPayload.ComputeSha256Hex(payload.Content.AsSpan());
            var lengthMismatch = assetRef?.ByteLength is { } expectedLen && expectedLen != payload.Content.Length;
            var payloadShaMismatch = !string.Equals(actualSha, payload.Sha256, StringComparison.OrdinalIgnoreCase);
            var refShaMismatch = assetRef?.Sha256 is not null &&
                !string.Equals(actualSha, assetRef.Sha256, StringComparison.OrdinalIgnoreCase);

            if (lengthMismatch || payloadShaMismatch || refShaMismatch)
            {
                var diag = Diagnostic.Error(
                    DiagnosticCodes.PackageAssetIntegrityMismatch,
                    $"Image asset '{assetId.Value}' failed integrity verification.",
                    assetId.Value);
                diagnostics.Add(diag);
                assetItems.Add(new ImageAssetAvailabilityItem(
                    assetId,
                    payload.RelativePath,
                    payload.MediaType,
                    payload.ByteLength,
                    ResourceAvailabilityStatus.HashMismatch,
                    diag));
                return;
            }

            assetItems.Add(new ImageAssetAvailabilityItem(
                assetId,
                payload.RelativePath,
                payload.MediaType,
                payload.ByteLength,
                ResourceAvailabilityStatus.Available));
        }

        foreach (var asset in document.Assets)
        {
            if (asset.Kind == AssetKind.Image)
            {
                CheckAsset(asset.Id, asset);
            }
        }

        foreach (var block in document.Blocks)
        {
            switch (block)
            {
                case DecorationBlock dec:
                    docAssetsById.TryGetValue(dec.AssetId, out var decRef);
                    CheckAsset(dec.AssetId, decRef);
                    break;

                case FlowParagraph para:
                    foreach (var inline in para.Inlines)
                    {
                        if (inline is InlineImage img)
                        {
                            docAssetsById.TryGetValue(img.AssetId, out var imgRef);
                            CheckAsset(img.AssetId, imgRef);
                        }
                    }

                    break;
            }
        }
    }
}
