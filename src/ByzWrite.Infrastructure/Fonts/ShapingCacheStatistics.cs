namespace ByzWrite.Infrastructure.Fonts;

public sealed record ShapingCacheStatistics(
    int Count,
    int Capacity,
    long Hits,
    long Misses,
    long Evictions);
