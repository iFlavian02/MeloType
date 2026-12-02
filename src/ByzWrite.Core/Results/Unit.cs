namespace ByzWrite.Core.Results;

/// <summary>
/// Represents an empty value for operations that succeed without a payload.
/// </summary>
public readonly record struct Unit
{
    public static Unit Value => default;
}
