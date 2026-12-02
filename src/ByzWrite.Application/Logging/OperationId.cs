namespace ByzWrite.Application.Logging;

/// <summary>
/// Correlation identifier attached to structured application operations.
/// </summary>
public readonly record struct OperationId(string Value)
{
    public static OperationId New()
        => new(Guid.NewGuid().ToString("N")[..12]);

    public override string ToString() => Value;
}
