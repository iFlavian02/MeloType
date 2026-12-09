using System.Collections.Immutable;
using System.Security.Cryptography;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

public sealed record ManifestFontSubFontInfo
{
    public ManifestFontSubFontInfo(
        string subFontId,
        string fileName,
        string familyName,
        string? sha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subFontId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(familyName);

        SubFontId = subFontId.Trim();
        FileName = fileName.Trim();
        FamilyName = familyName.Trim();
        Sha256 = string.IsNullOrWhiteSpace(sha256) ? null : sha256.Trim();
    }

    public string SubFontId { get; init; }

    public string FileName { get; init; }

    public string FamilyName { get; init; }

    public string? Sha256 { get; init; }
}

public sealed record ManifestFontProfileRef
{
    public ManifestFontProfileRef(
        FontProfileId profileId,
        string profileVersion,
        string? displayName = null,
        bool embedded = false,
        ImmutableArray<ManifestFontSubFontInfo> subFonts = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileVersion);

        ProfileId = profileId;
        ProfileVersion = profileVersion.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        Embedded = embedded;
        SubFonts = ImmutableArrayEquality.Normalize(subFonts);
    }

    public FontProfileId ProfileId { get; init; }

    public string ProfileVersion { get; init; }

    public string? DisplayName { get; init; }

    public bool Embedded { get; init; }

    public ImmutableArray<ManifestFontSubFontInfo> SubFonts { get; init; }

    public bool Equals(ManifestFontProfileRef? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ProfileId == other.ProfileId
            && string.Equals(ProfileVersion, other.ProfileVersion, StringComparison.Ordinal)
            && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
            && Embedded == other.Embedded
            && ImmutableArrayEquality.SequenceEqual(SubFonts, other.SubFonts);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ProfileId);
        hash.Add(ProfileVersion, StringComparer.Ordinal);
        hash.Add(DisplayName, StringComparer.Ordinal);
        hash.Add(Embedded);
        hash.Add(ImmutableArrayEquality.GetHashCode(SubFonts));
        return hash.ToHashCode();
    }
}

public sealed record ManifestTextFontRef
{
    public ManifestTextFontRef(
        string fontFamily,
        bool isBold = false,
        bool isItalic = false,
        string? fontVersion = null,
        string? sha256 = null,
        bool embedded = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFamily);

        FontFamily = fontFamily.Trim();
        IsBold = isBold;
        IsItalic = isItalic;
        FontVersion = string.IsNullOrWhiteSpace(fontVersion) ? null : fontVersion.Trim();
        Sha256 = string.IsNullOrWhiteSpace(sha256) ? null : sha256.Trim().ToLowerInvariant();
        Embedded = embedded;
    }

    public string FontFamily { get; init; }

    public bool IsBold { get; init; }

    public bool IsItalic { get; init; }

    public string? FontVersion { get; init; }

    public string? Sha256 { get; init; }

    public bool Embedded { get; init; }
}

public sealed record ManifestAssetEntry
{
    public ManifestAssetEntry(
        AssetId assetId,
        AssetKind kind,
        string relativePath,
        string mediaType,
        string sha256,
        long byteLength,
        string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256);
        ArgumentOutOfRangeException.ThrowIfNegative(byteLength);

        AssetId = assetId;
        Kind = kind;
        RelativePath = relativePath.Trim();
        MediaType = mediaType.Trim();
        Sha256 = sha256.Trim().ToLowerInvariant();
        ByteLength = byteLength;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
    }

    public AssetId AssetId { get; init; }

    public AssetKind Kind { get; init; }

    public string RelativePath { get; init; }

    public string MediaType { get; init; }

    public string Sha256 { get; init; }

    public long ByteLength { get; init; }

    public string? DisplayName { get; init; }
}

public sealed record ProjectManifest
{
    public ProjectManifest(
        string schemaVersion,
        string documentSchemaVersion,
        DocumentId documentId,
        string documentEntryPath,
        string notationCatalogId,
        string notationCatalogVersion,
        ImmutableArray<ManifestFontProfileRef> fontProfiles = default,
        ImmutableArray<ManifestAssetEntry> assets = default,
        string? previewEntryPath = null,
        string? applicationVersion = null,
        DateTimeOffset? savedUtc = null,
        ImmutableArray<ManifestTextFontRef> textFonts = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentSchemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentEntryPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogId);
        ArgumentException.ThrowIfNullOrWhiteSpace(notationCatalogVersion);

        SchemaVersion = schemaVersion.Trim();
        DocumentSchemaVersion = documentSchemaVersion.Trim();
        DocumentId = documentId;
        DocumentEntryPath = documentEntryPath.Trim();
        NotationCatalogId = notationCatalogId.Trim();
        NotationCatalogVersion = notationCatalogVersion.Trim();
        FontProfiles = ImmutableArrayEquality.Normalize(fontProfiles);
        Assets = ImmutableArrayEquality.Normalize(assets);
        PreviewEntryPath = string.IsNullOrWhiteSpace(previewEntryPath) ? null : previewEntryPath.Trim();
        ApplicationVersion = string.IsNullOrWhiteSpace(applicationVersion) ? null : applicationVersion.Trim();
        SavedUtc = savedUtc?.ToUniversalTime();
        TextFonts = ImmutableArrayEquality.Normalize(textFonts);
    }

    public string SchemaVersion { get; init; }

    public string DocumentSchemaVersion { get; init; }

    public DocumentId DocumentId { get; init; }

    public string DocumentEntryPath { get; init; }

    public string NotationCatalogId { get; init; }

    public string NotationCatalogVersion { get; init; }

    public ImmutableArray<ManifestFontProfileRef> FontProfiles { get; init; }

    public ImmutableArray<ManifestAssetEntry> Assets { get; init; }

    public string? PreviewEntryPath { get; init; }

    public string? ApplicationVersion { get; init; }

    public DateTimeOffset? SavedUtc { get; init; }

    public ImmutableArray<ManifestTextFontRef> TextFonts { get; init; }

    public bool Equals(ProjectManifest? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
            && string.Equals(DocumentSchemaVersion, other.DocumentSchemaVersion, StringComparison.Ordinal)
            && DocumentId == other.DocumentId
            && string.Equals(DocumentEntryPath, other.DocumentEntryPath, StringComparison.Ordinal)
            && string.Equals(NotationCatalogId, other.NotationCatalogId, StringComparison.Ordinal)
            && string.Equals(NotationCatalogVersion, other.NotationCatalogVersion, StringComparison.Ordinal)
            && ImmutableArrayEquality.SequenceEqual(FontProfiles, other.FontProfiles)
            && ImmutableArrayEquality.SequenceEqual(Assets, other.Assets)
            && string.Equals(PreviewEntryPath, other.PreviewEntryPath, StringComparison.Ordinal)
            && string.Equals(ApplicationVersion, other.ApplicationVersion, StringComparison.Ordinal)
            && Nullable.Equals(SavedUtc, other.SavedUtc)
            && ImmutableArrayEquality.SequenceEqual(TextFonts, other.TextFonts);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SchemaVersion, StringComparer.Ordinal);
        hash.Add(DocumentSchemaVersion, StringComparer.Ordinal);
        hash.Add(DocumentId);
        hash.Add(DocumentEntryPath, StringComparer.Ordinal);
        hash.Add(NotationCatalogId, StringComparer.Ordinal);
        hash.Add(NotationCatalogVersion, StringComparer.Ordinal);
        hash.Add(ImmutableArrayEquality.GetHashCode(FontProfiles));
        hash.Add(ImmutableArrayEquality.GetHashCode(Assets));
        hash.Add(PreviewEntryPath, StringComparer.Ordinal);
        hash.Add(ApplicationVersion, StringComparer.Ordinal);
        hash.Add(SavedUtc);
        hash.Add(ImmutableArrayEquality.GetHashCode(TextFonts));
        return hash.ToHashCode();
    }
}

public sealed record ProjectAssetPayload
{
    public ProjectAssetPayload(
        AssetId assetId,
        string relativePath,
        string mediaType,
        ImmutableArray<byte> content,
        string? sha256 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);

        var normalizedContent = ImmutableArrayEquality.Normalize(content);
        AssetId = assetId;
        RelativePath = relativePath.Trim();
        MediaType = mediaType.Trim();
        Content = normalizedContent;
        Sha256 = string.IsNullOrWhiteSpace(sha256)
            ? ComputeSha256Hex(normalizedContent.AsSpan())
            : sha256.Trim().ToLowerInvariant();
    }

    public AssetId AssetId { get; init; }

    public string RelativePath { get; init; }

    public string MediaType { get; init; }

    public ImmutableArray<byte> Content { get; init; }

    public string Sha256 { get; init; }

    public long ByteLength => Content.Length;

    public static ProjectAssetPayload Create(
        AssetId assetId,
        string relativePath,
        string mediaType,
        ReadOnlySpan<byte> content)
    {
        var bytes = ImmutableArray.Create(content);
        return new ProjectAssetPayload(
            assetId,
            relativePath,
            mediaType,
            bytes,
            ComputeSha256Hex(content));
    }

    public static string ComputeSha256Hex(ReadOnlySpan<byte> bytes)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);
        return Convert.ToHexStringLower(hash);
    }

    public bool Equals(ProjectAssetPayload? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return AssetId == other.AssetId
            && string.Equals(RelativePath, other.RelativePath, StringComparison.Ordinal)
            && string.Equals(MediaType, other.MediaType, StringComparison.Ordinal)
            && string.Equals(Sha256, other.Sha256, StringComparison.Ordinal)
            && Content.AsSpan().SequenceEqual(other.Content.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(AssetId);
        hash.Add(RelativePath, StringComparer.Ordinal);
        hash.Add(MediaType, StringComparer.Ordinal);
        hash.Add(Sha256, StringComparer.Ordinal);
        hash.AddBytes(Content.AsSpan());
        return hash.ToHashCode();
    }
}

public sealed record ProjectPackage
{
    public ProjectPackage(
        ProjectManifest manifest,
        BookDocument document,
        ImmutableArray<ProjectAssetPayload> assets = default,
        ImmutableArray<byte> previewPng = default,
        ProjectMigrationReport? migration = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(document);

        Manifest = manifest;
        Document = document;
        Assets = ImmutableArrayEquality.Normalize(assets);
        PreviewPng = ImmutableArrayEquality.Normalize(previewPng);
        Migration = migration;
    }

    public ProjectManifest Manifest { get; init; }

    public BookDocument Document { get; init; }

    public ImmutableArray<ProjectAssetPayload> Assets { get; init; }

    public ImmutableArray<byte> PreviewPng { get; init; }

    public ProjectMigrationReport? Migration { get; init; }

    public bool WasMigrated => Migration is not null;

    public bool TryGetAsset(AssetId assetId, out ProjectAssetPayload? payload)
    {
        foreach (var asset in Assets)
        {
            if (asset.AssetId == assetId)
            {
                payload = asset;
                return true;
            }
        }

        payload = null;
        return false;
    }

    public bool TryGetAssetByPath(string relativePath, out ProjectAssetPayload? payload)
    {
        if (!string.IsNullOrWhiteSpace(relativePath))
        {
            foreach (var asset in Assets)
            {
                if (string.Equals(asset.RelativePath, relativePath, StringComparison.Ordinal))
                {
                    payload = asset;
                    return true;
                }
            }
        }

        payload = null;
        return false;
    }

    public bool Equals(ProjectPackage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Equals(Manifest, other.Manifest)
            && Equals(Document, other.Document)
            && ImmutableArrayEquality.SequenceEqual(Assets, other.Assets)
            && PreviewPng.AsSpan().SequenceEqual(other.PreviewPng.AsSpan())
            && Equals(Migration, other.Migration);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Manifest);
        hash.Add(Document);
        hash.Add(ImmutableArrayEquality.GetHashCode(Assets));
        hash.AddBytes(PreviewPng.AsSpan());
        hash.Add(Migration);
        return hash.ToHashCode();
    }
}
