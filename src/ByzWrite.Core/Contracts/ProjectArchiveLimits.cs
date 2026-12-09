namespace ByzWrite.Core.Contracts;

/// <summary>
/// Extraction and resource bounds for <c>.psbook</c> archive validation (zip-bomb protection).
/// </summary>
public sealed record ProjectArchiveLimits
{
    public const int DefaultMaxEntryCount = 512;
    public const long DefaultMaxManifestBytes = 1 * 1024 * 1024;
    public const long DefaultMaxDocumentBytes = 32 * 1024 * 1024;
    public const long DefaultMaxSingleAssetBytes = 32 * 1024 * 1024;
    public const long DefaultMaxPreviewBytes = 4 * 1024 * 1024;
    public const long DefaultMaxTotalUncompressedBytes = 128 * 1024 * 1024;
    public const double DefaultMaxCompressionRatio = 100.0;
    public const long DefaultCompressionRatioMinBytes = 64 * 1024;

    public ProjectArchiveLimits(
        int maxEntryCount = DefaultMaxEntryCount,
        long maxManifestBytes = DefaultMaxManifestBytes,
        long maxDocumentBytes = DefaultMaxDocumentBytes,
        long maxSingleAssetBytes = DefaultMaxSingleAssetBytes,
        long maxPreviewBytes = DefaultMaxPreviewBytes,
        long maxTotalUncompressedBytes = DefaultMaxTotalUncompressedBytes,
        double maxCompressionRatio = DefaultMaxCompressionRatio,
        long compressionRatioMinBytes = DefaultCompressionRatioMinBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntryCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxManifestBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDocumentBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSingleAssetBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPreviewBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxTotalUncompressedBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCompressionRatio);
        ArgumentOutOfRangeException.ThrowIfNegative(compressionRatioMinBytes);

        MaxEntryCount = maxEntryCount;
        MaxManifestBytes = maxManifestBytes;
        MaxDocumentBytes = maxDocumentBytes;
        MaxSingleAssetBytes = maxSingleAssetBytes;
        MaxPreviewBytes = maxPreviewBytes;
        MaxTotalUncompressedBytes = maxTotalUncompressedBytes;
        MaxCompressionRatio = maxCompressionRatio;
        CompressionRatioMinBytes = compressionRatioMinBytes;
    }

    public int MaxEntryCount { get; init; }

    public long MaxManifestBytes { get; init; }

    public long MaxDocumentBytes { get; init; }

    public long MaxSingleAssetBytes { get; init; }

    public long MaxPreviewBytes { get; init; }

    public long MaxTotalUncompressedBytes { get; init; }

    public double MaxCompressionRatio { get; init; }

    public long CompressionRatioMinBytes { get; init; }

    public static ProjectArchiveLimits Default { get; } = new();
}
