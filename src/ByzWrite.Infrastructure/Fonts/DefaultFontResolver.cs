using System.Collections.Concurrent;
using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Resolves notation font profiles (with SHA-256 verification and explicit fallback)
/// and Unicode text fonts (with Romanian and polytonic Greek fallback).
/// </summary>
public sealed class DefaultFontResolver : IFontResolver, ILoadedFontProvider, IDisposable
{
    private const string RequiredUnicodeCoverageSample = "ăâîșțĂÂÎȘȚΚύριεἐλέησονψυχῶνἡμῶν";

    private readonly FontResolverOptions _options;
    private readonly Dictionary<FontProfileId, LoadedProfileEntry> _profiles = [];
    private readonly Dictionary<(FontProfileId ProfileId, string SubFontId), LoadedFontHandle> _subFontHandles = [];
    private readonly Dictionary<TextFontCacheKey, LoadedFontHandle> _explicitTextFonts = [];
    private readonly ConcurrentDictionary<TextFontCacheKey, CachedTextFontEntry> _textFontCache = new();
    private readonly List<LoadedFontHandle> _ownedHandles = [];
    private readonly System.Threading.Lock _textCacheLock = new();
    private bool _disposed;

    public DefaultFontResolver(FontResolverOptions? options = null)
    {
        _options = options ?? FontResolverOptions.CreateDefault();
        InitializeExplicitTextFonts();
        LoadDiagnostics = InitializeProfiles();
    }

    public ImmutableArray<Diagnostic> LoadDiagnostics { get; }

    private static readonly string[] WellKnownSystemTextFamilies =
    [
        "Times New Roman",
        "Georgia",
        "Palatino Linotype",
        "Palatino",
        "Cambria",
        "Garamond",
        "DejaVu Serif",
        "Liberation Serif",
        "Segoe UI",
        "Arial",
        "Helvetica",
    ];

    public ImmutableArray<NotationFontPickerEntry> GetAvailableMusicFontProfiles()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return
        [
            .. _profiles.Values
                .OrderBy(static p => p.Profile.DisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(static p => p.ToPickerEntry()),
        ];
    }

    public ImmutableArray<string> GetAvailableTextFontFamilies()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var families = ImmutableArray.CreateBuilder<string>();

        // 1. Bundled/explicit text fonts first (e.g. bundled Noto Serif).
        foreach (var handle in _explicitTextFonts.Values)
        {
            var name = handle.Identity.FamilyName.Trim();
            if (!string.IsNullOrWhiteSpace(name) && seen.Add(name))
            {
                families.Add(name);
            }
        }

        // 2. Installed system Unicode text fonts that resolve cleanly without fallback.
        var normalStyle = BuildFontStyle(isBold: false, isItalic: false);
        foreach (var candidate in WellKnownSystemTextFamilies)
        {
            if (seen.Contains(candidate))
            {
                continue;
            }

            using var handle = TryLoadExactFamily(candidate, normalStyle);
            if (handle is not null && seen.Add(handle.Identity.FamilyName.Trim()))
            {
                families.Add(handle.Identity.FamilyName.Trim());
            }
        }

        return families.ToImmutable();
    }

    public Result<NotationFontPickerEntry, Diagnostic> ValidateMusicFontCandidate(string candidateIdOrFamilyName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(candidateIdOrFamilyName))
        {
            return Result.Fail<NotationFontPickerEntry>(
                DiagnosticCodes.FontMusicFontIncompatible,
                "Music font candidate name cannot be empty.");
        }

        var trimmed = candidateIdOrFamilyName.Trim();

        foreach (var entry in _profiles.Values)
        {
            if (string.Equals(entry.Profile.ProfileId.Value, trimmed, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.Profile.DisplayName, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Ok(entry.ToPickerEntry());
            }
        }

        return Result.Fail<NotationFontPickerEntry>(
            DiagnosticCodes.FontMusicFontIncompatible,
            $"Font '{trimmed}' does not have a valid NotationFontProfile and cannot be used as a music notation font.",
            trimmed);
    }

    public ResolvedNotationProfile ResolveNotationProfile(FontProfileId profileId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_profiles.TryGetValue(profileId, out var exact))
        {
            var hasMissing = exact.SubFonts.Any(static sf => !sf.IsLoaded);
            return new ResolvedNotationProfile(
                requestedProfileId: profileId,
                profile: exact.Profile,
                isFallback: false,
                fallbackMode: hasMissing ? NotationFallbackMode.DiagnosticPlaceholder : NotationFallbackMode.None,
                effectiveCompositionStrategy: exact.Profile.CompositionStrategy,
                subFonts: exact.SubFonts,
                diagnostics: exact.Diagnostics);
        }

        var missingDiag = Diagnostic.Warning(
            DiagnosticCodes.FontProfileNotFound,
            $"Notation font profile '{profileId.Value}' was not found.",
            profileId.Value);

        var fallbackEntry = SelectFallbackNotationProfile();
        if (fallbackEntry is not null)
        {
            return new ResolvedNotationProfile(
                requestedProfileId: profileId,
                profile: fallbackEntry.Profile,
                isFallback: true,
                fallbackMode: NotationFallbackMode.ProfileFallback,
                effectiveCompositionStrategy: fallbackEntry.Profile.CompositionStrategy,
                subFonts: fallbackEntry.SubFonts,
                diagnostics: [missingDiag, .. fallbackEntry.Diagnostics]);
        }

        return new ResolvedNotationProfile(
            requestedProfileId: profileId,
            profile: null,
            isFallback: true,
            fallbackMode: NotationFallbackMode.DiagnosticPlaceholder,
            effectiveCompositionStrategy: null,
            subFonts: ImmutableArray<ResolvedSubFont>.Empty,
            diagnostics: [missingDiag]);
    }

    public Result<ResolvedTextFont, Diagnostic> ResolveTextFont(
        string fontFamily,
        double fontSizePt,
        bool isBold = false,
        bool isItalic = false,
        string? language = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            return Result.Fail<ResolvedTextFont>(
                DiagnosticCodes.FontTextNotFound,
                "Text font family cannot be empty.");
        }

        if (!double.IsFinite(fontSizePt) || fontSizePt <= 0.0)
        {
            return Result.Fail<ResolvedTextFont>(
                DiagnosticCodes.FontProfileInvalidFieldValue,
                $"Text font size '{fontSizePt}' must be a finite positive number.");
        }

        var normalizedFamily = fontFamily.Trim();
        var cacheKey = new TextFontCacheKey(normalizedFamily, isBold, isItalic);

        if (!_textFontCache.TryGetValue(cacheKey, out var cached))
        {
            var resolved = ResolveAndCacheTextFont(normalizedFamily, isBold, isItalic);
            if (resolved.IsFailure)
            {
                return Result.Fail<ResolvedTextFont>(resolved.Error);
            }

            cached = resolved.Value;
        }

        var effectiveVersion = cached.Handle.Identity.VersionString
            ?? cached.Handle.Identity.Sha256Hex[..12];

        var effectiveFont = new ResolvedFontRef(
            FontFamily: cached.Handle.Identity.FamilyName,
            FontSizePt: fontSizePt,
            IsBold: isBold,
            IsItalic: isItalic,
            SubFontId: null,
            FontVersion: effectiveVersion);

        return Result.Ok(new ResolvedTextFont(
            requestedFontFamily: normalizedFamily,
            effectiveFont: effectiveFont,
            identity: cached.Handle.Identity,
            isFallback: cached.IsFallback,
            diagnostics: cached.Diagnostics));
    }

    public Result<LoadedFontHandle, Diagnostic> ResolveLoadedFont(ResolvedFontRef fontRef)
    {
        ArgumentNullException.ThrowIfNull(fontRef);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!string.IsNullOrWhiteSpace(fontRef.SubFontId))
        {
            var trimmedSubId = fontRef.SubFontId.Trim();
            LoadedFontHandle? subIdFallback = null;
            foreach (var ((_, subId), handle) in _subFontHandles)
            {
                if (!string.Equals(subId, trimmedSubId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(handle.Identity.FamilyName, fontRef.FontFamily, StringComparison.OrdinalIgnoreCase))
                {
                    return Result.Ok(handle);
                }

                subIdFallback ??= handle;
            }

            if (subIdFallback is not null)
            {
                return Result.Ok(subIdFallback);
            }

            return Result.Fail<LoadedFontHandle>(
                DiagnosticCodes.FontSubFontFileMissing,
                $"Sub-font '{fontRef.SubFontId}' is not loaded.",
                fontRef.SubFontId);
        }

        var cacheKey = new TextFontCacheKey(fontRef.FontFamily.Trim(), fontRef.IsBold, fontRef.IsItalic);
        if (_textFontCache.TryGetValue(cacheKey, out var cached))
        {
            return Result.Ok(cached.Handle);
        }

        var resolved = ResolveAndCacheTextFont(fontRef.FontFamily.Trim(), fontRef.IsBold, fontRef.IsItalic);
        if (resolved.IsFailure)
        {
            return Result.Fail<LoadedFontHandle>(resolved.Error);
        }

        return Result.Ok(resolved.Value.Handle);
    }

    public Result<LoadedFontHandle, Diagnostic> ResolveLoadedSubFont(FontProfileId profileId, string subFontId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(subFontId))
        {
            return Result.Fail<LoadedFontHandle>(
                DiagnosticCodes.FontSubFontFileMissing,
                "Sub-font ID cannot be empty.");
        }

        if (_subFontHandles.TryGetValue((profileId, subFontId.Trim()), out var handle))
        {
            return Result.Ok(handle);
        }

        return Result.Fail<LoadedFontHandle>(
            DiagnosticCodes.FontSubFontFileMissing,
            $"Sub-font '{subFontId}' in profile '{profileId.Value}' is not loaded.",
            subFontId);
    }

    private void InitializeExplicitTextFonts()
    {
        var paths = new List<string>();

        if (!string.IsNullOrWhiteSpace(_options.FontsDirectory))
        {
            var bundledTextDir = Path.Combine(_options.FontsDirectory, "text");
            if (Directory.Exists(bundledTextDir))
            {
                foreach (var file in Directory.EnumerateFiles(bundledTextDir, "*.*", SearchOption.TopDirectoryOnly)
                    .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var ext = Path.GetExtension(file);
                    if (string.Equals(ext, ".ttf", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(ext, ".otf", StringComparison.OrdinalIgnoreCase))
                    {
                        paths.Add(file);
                    }
                }
            }
        }

        if (!_options.ExplicitTextFontFiles.IsDefaultOrEmpty)
        {
            paths.AddRange(_options.ExplicitTextFontFiles);
        }

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            var handle = TryLoadFromFile(path);
            if (handle is null)
            {
                continue;
            }

            var style = handle.SkTypeface.FontStyle;
            var fileStem = Path.GetFileNameWithoutExtension(path);
            var isBold = style.Weight >= (int)SKFontStyleWeight.SemiBold
                || fileStem.Contains("Bold", StringComparison.OrdinalIgnoreCase);
            var isItalic = style.Slant != SKFontStyleSlant.Upright
                || fileStem.Contains("Italic", StringComparison.OrdinalIgnoreCase)
                || fileStem.Contains("Oblique", StringComparison.OrdinalIgnoreCase);
            var key = new TextFontCacheKey(handle.Identity.FamilyName.Trim(), isBold, isItalic);

            _ownedHandles.Add(handle);
            _explicitTextFonts[key] = handle;
        }
    }

    private ImmutableArray<Diagnostic> InitializeProfiles()
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (string.IsNullOrWhiteSpace(_options.ProfilesDirectory) || !Directory.Exists(_options.ProfilesDirectory))
        {
            return diagnostics.ToImmutable();
        }

        var profileFiles = Directory.GetFiles(_options.ProfilesDirectory, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var filePath in profileFiles)
        {
            string json;
            try
            {
                json = File.ReadAllText(filePath);
            }
            catch (IOException ex)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.FontProfileInvalidJson,
                    $"Failed to read profile '{filePath}': {ex.Message}",
                    filePath));
                continue;
            }

            var parseResult = NotationFontProfileLoader.LoadFromJson(json);
            if (parseResult.IsFailure)
            {
                diagnostics.AddRange(parseResult.Error);
                continue;
            }

            var profile = parseResult.Value;
            var resolvedSubFonts = ImmutableArray.CreateBuilder<ResolvedSubFont>(profile.SubFonts.Length);
            var profileDiagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

            foreach (var subFont in profile.SubFonts)
            {
                var resolvedSub = LoadSubFont(profile.ProfileId, subFont);
                resolvedSubFonts.Add(resolvedSub);
                profileDiagnostics.AddRange(resolvedSub.Diagnostics);
            }

            var entry = new LoadedProfileEntry(
                profile,
                resolvedSubFonts.ToImmutable(),
                profileDiagnostics.ToImmutable());

            _profiles[profile.ProfileId] = entry;
            diagnostics.AddRange(profileDiagnostics);
        }

        return diagnostics.ToImmutable();
    }

    private ResolvedSubFont LoadSubFont(FontProfileId profileId, SubFontDescriptor descriptor)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var resolvedPath = FindSubFontFilePath(descriptor.FileName);

        if (resolvedPath is null)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.FontSubFontFileMissing,
                $"Sub-font file '{descriptor.FileName}' for '{descriptor.SubFontId}' was not found.",
                descriptor.SubFontId));

            return new ResolvedSubFont(
                descriptor,
                isLoaded: false,
                hashStatus: HashVerificationStatus.FileMissing,
                actualIdentity: null,
                diagnostics: diagnostics.ToImmutable());
        }

        byte[] fontBytes;
        try
        {
            fontBytes = File.ReadAllBytes(resolvedPath);
        }
        catch (IOException ex)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontSubFontLoadFailed,
                $"Failed to read sub-font file '{resolvedPath}': {ex.Message}",
                descriptor.SubFontId));

            return new ResolvedSubFont(
                descriptor,
                isLoaded: false,
                hashStatus: HashVerificationStatus.FileMissing,
                actualIdentity: null,
                diagnostics: diagnostics.ToImmutable());
        }

        using var skData = SKData.CreateCopy(fontBytes);
        var typeface = SKTypeface.FromData(skData);
        if (typeface is null)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.FontSubFontLoadFailed,
                $"SkiaSharp failed to load sub-font '{resolvedPath}'.",
                descriptor.SubFontId));

            return new ResolvedSubFont(
                descriptor,
                isLoaded: false,
                hashStatus: HashVerificationStatus.FileMissing,
                actualIdentity: null,
                diagnostics: diagnostics.ToImmutable());
        }

        var identity = FontBinaryInspector.Inspect(fontBytes, typeface, resolvedPath);
        var hashStatus = HashVerificationStatus.NotDeclared;

        if (!string.IsNullOrWhiteSpace(descriptor.Sha256))
        {
            if (string.Equals(identity.Sha256Hex, descriptor.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                hashStatus = HashVerificationStatus.Verified;
            }
            else
            {
                hashStatus = HashVerificationStatus.Mismatch;
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.FontSubFontHashMismatch,
                    $"SHA-256 mismatch for sub-font '{descriptor.SubFontId}' ({descriptor.FileName}): expected {descriptor.Sha256}, actual {identity.Sha256Hex}.",
                    descriptor.SubFontId));
            }
        }

        var handle = new LoadedFontHandle(
            identity,
            fontBytes,
            ttcIndex: 0,
            typeface,
            descriptor.CmapMode,
            descriptor.ScaleFactor);

        _ownedHandles.Add(handle);
        _subFontHandles[(profileId, descriptor.SubFontId)] = handle;

        return new ResolvedSubFont(
            descriptor,
            isLoaded: true,
            hashStatus: hashStatus,
            actualIdentity: identity,
            diagnostics: diagnostics.ToImmutable());
    }

    private string? FindSubFontFilePath(string fileName)
    {
        if (!string.IsNullOrWhiteSpace(_options.FontsDirectory))
        {
            var candidate = Path.Combine(_options.FontsDirectory, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        foreach (var dir in _options.AdditionalFontSearchDirectories)
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                continue;
            }

            var candidate = Path.Combine(dir, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private LoadedProfileEntry? SelectFallbackNotationProfile()
    {
        if (_options.DefaultFallbackNotationProfileId is { } defaultId &&
            _profiles.TryGetValue(defaultId, out var preferred))
        {
            return preferred;
        }

        return _profiles.Values
            .OrderByDescending(static p => p.SubFonts.All(static sf => sf.IsLoaded))
            .ThenBy(static p => p.Profile.ProfileId.Value, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private Result<CachedTextFontEntry, Diagnostic> ResolveAndCacheTextFont(
        string requestedFamily,
        bool isBold,
        bool isItalic)
    {
        lock (_textCacheLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var key = new TextFontCacheKey(requestedFamily, isBold, isItalic);
            if (_textFontCache.TryGetValue(key, out var existing))
            {
                return Result.Ok(existing);
            }

            if (_explicitTextFonts.TryGetValue(key, out var explicitHandle))
            {
                var entry = new CachedTextFontEntry(explicitHandle, IsFallback: false, ImmutableArray<Diagnostic>.Empty);
                _textFontCache[key] = entry;
                return Result.Ok(entry);
            }

            var skStyle = BuildFontStyle(isBold, isItalic);
            var exactHandle = TryLoadExactFamily(requestedFamily, skStyle);
            if (exactHandle is not null)
            {
                _ownedHandles.Add(exactHandle);
                var entry = new CachedTextFontEntry(exactHandle, IsFallback: false, ImmutableArray<Diagnostic>.Empty);
                _textFontCache[key] = entry;
                return Result.Ok(entry);
            }

            var fallbackHandle = TryLoadFallbackUnicodeFont(skStyle);
            if (fallbackHandle is null)
            {
                return Result.Fail<CachedTextFontEntry>(
                    DiagnosticCodes.FontTextNotFound,
                    $"Text font family '{requestedFamily}' was not found and no fallback Unicode font with Romanian/Greek coverage is available.",
                    requestedFamily);
            }

            _ownedHandles.Add(fallbackHandle);
            var fallbackDiag = Diagnostic.Warning(
                DiagnosticCodes.FontTextFallbackUsed,
                $"Text font family '{requestedFamily}' was not found; falling back to '{fallbackHandle.Identity.FamilyName}'.",
                requestedFamily);

            var fallbackEntry = new CachedTextFontEntry(fallbackHandle, IsFallback: true, [fallbackDiag]);
            _textFontCache[key] = fallbackEntry;
            return Result.Ok(fallbackEntry);
        }
    }

    private static LoadedFontHandle? TryLoadExactFamily(string familyName, SKFontStyle style)
    {
        using var matched = SKFontManager.Default.MatchFamily(familyName, style);
        if (matched is null || !string.Equals(matched.FamilyName, familyName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return CreateHandleFromTypeface(matched);
    }

    private LoadedFontHandle? TryLoadFallbackUnicodeFont(SKFontStyle style)
    {
        foreach (var candidateFamily in _options.FallbackTextFontFamilies)
        {
            if (string.IsNullOrWhiteSpace(candidateFamily))
            {
                continue;
            }

            var handle = TryLoadExactFamily(candidateFamily.Trim(), style);
            if (handle is null)
            {
                continue;
            }

            if (handle.CoversUnicodeSample(RequiredUnicodeCoverageSample))
            {
                return handle;
            }

            handle.Dispose();
        }

        foreach (var candidatePath in GetSystemFallbackFontPaths())
        {
            if (!File.Exists(candidatePath))
            {
                continue;
            }

            var handle = TryLoadFromFile(candidatePath);
            if (handle is null)
            {
                continue;
            }

            if (handle.CoversUnicodeSample(RequiredUnicodeCoverageSample))
            {
                return handle;
            }

            handle.Dispose();
        }

        return null;
    }

    private static LoadedFontHandle? CreateHandleFromTypeface(SKTypeface matched)
    {
        using var stream = matched.OpenStream(out var ttcIndex);
        if (stream is null || !stream.HasLength || stream.Length <= 0)
        {
            return null;
        }

        var fontBytes = new byte[stream.Length];
        var totalRead = 0;
        while (totalRead < fontBytes.Length)
        {
            var read = stream.Read(fontBytes, fontBytes.Length - totalRead);
            if (read <= 0)
            {
                break;
            }

            totalRead += read;
        }

        if (totalRead != fontBytes.Length)
        {
            return null;
        }

        using var skData = SKData.CreateCopy(fontBytes);
        var ownedTypeface = SKTypeface.FromData(skData, ttcIndex);
        if (ownedTypeface is null)
        {
            return null;
        }

        var identity = FontBinaryInspector.Inspect(fontBytes, ownedTypeface, filePath: null);
        return new LoadedFontHandle(
            identity,
            fontBytes,
            Math.Max(0, ttcIndex),
            ownedTypeface,
            CmapMode.Unicode,
            scaleFactor: 1.0);
    }

    private static LoadedFontHandle? TryLoadFromFile(string path)
    {
        byte[] fontBytes;
        try
        {
            fontBytes = File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            return null;
        }

        using var skData = SKData.CreateCopy(fontBytes);
        var typeface = SKTypeface.FromData(skData);
        if (typeface is null)
        {
            return null;
        }

        var identity = FontBinaryInspector.Inspect(fontBytes, typeface, path);
        return new LoadedFontHandle(
            identity,
            fontBytes,
            ttcIndex: 0,
            typeface,
            CmapMode.Unicode,
            scaleFactor: 1.0);
    }

    private static SKFontStyle BuildFontStyle(bool isBold, bool isItalic)
    {
        var weight = isBold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal;
        var slant = isItalic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright;
        return new SKFontStyle(weight, SKFontStyleWidth.Normal, slant);
    }

    private static IEnumerable<string> GetSystemFallbackFontPaths()
    {
        if (OperatingSystem.IsWindows())
        {
            var fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            yield return Path.Combine(fontsDir, "times.ttf");
            yield return Path.Combine(fontsDir, "pala.ttf");
            yield return Path.Combine(fontsDir, "segoeui.ttf");
            yield return Path.Combine(fontsDir, "arial.ttf");
        }
        else if (OperatingSystem.IsMacOS())
        {
            yield return "/System/Library/Fonts/Supplemental/Times New Roman.ttf";
            yield return "/System/Library/Fonts/Supplemental/Palatino.ttc";
            yield return "/System/Library/Fonts/Supplemental/Arial.ttf";
            yield return "/Library/Fonts/Arial.ttf";
        }
        else
        {
            yield return "/usr/share/fonts/truetype/noto/NotoSerif-Regular.ttf";
            yield return "/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf";
            yield return "/usr/share/fonts/truetype/liberation/LiberationSerif-Regular.ttf";
        }
    }

    public void Dispose()
    {
        LoadedFontHandle[] handlesToDispose;
        lock (_textCacheLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            handlesToDispose = [.. _ownedHandles];
            _ownedHandles.Clear();
            _subFontHandles.Clear();
            _explicitTextFonts.Clear();
            _textFontCache.Clear();
            _profiles.Clear();
        }

        foreach (var handle in handlesToDispose)
        {
            handle.Dispose();
        }
    }

    private sealed record LoadedProfileEntry(
        NotationFontProfile Profile,
        ImmutableArray<ResolvedSubFont> SubFonts,
        ImmutableArray<Diagnostic> Diagnostics)
    {
        public NotationFontPickerEntry ToPickerEntry()
            => new(
                Profile.ProfileId,
                Profile.DisplayName,
                Profile.ProfileVersion,
                Profile.CompositionStrategy,
                isComplete: SubFonts.All(static sf => sf.IsLoaded && sf.HashStatus != HashVerificationStatus.Mismatch),
                diagnostics: Diagnostics);
    }

    private readonly record struct TextFontCacheKey(string FamilyName, bool IsBold, bool IsItalic);

    private sealed record CachedTextFontEntry(
        LoadedFontHandle Handle,
        bool IsFallback,
        ImmutableArray<Diagnostic> Diagnostics);
}
