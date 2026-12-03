namespace ByzWrite.Infrastructure.Fonts;

public sealed record TextShaperOptions
{
    private readonly int _maxCacheEntries = 4096;

    public int MaxCacheEntries
    {
        get => _maxCacheEntries;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxCacheEntries = value;
        }
    }
}
