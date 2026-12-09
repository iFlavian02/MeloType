using System.Collections.Immutable;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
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

            fonts.Add(new FontAvailabilityItem(
                IsMusicFont: true,
                Identifier: profileId.Value,
                ExpectedVersion: manifestRef?.ProfileVersion,
                ExpectedSha256: manifestRef?.SubFonts.FirstOrDefault()?.Sha256,
                ResolvedFamilyOrProfile: resolved.Profile.ProfileId.Value,
                ResolvedVersion: resolved.Profile.ProfileVersion,
                ResolvedSha256: resolved.SubFonts.FirstOrDefault()?.ActualIdentity?.Sha256Hex,
                Status: ResourceAvailabilityStatus.Available));
        }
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
                IsItalic: spec.IsItalic));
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
