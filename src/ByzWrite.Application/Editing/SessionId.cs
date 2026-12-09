namespace ByzWrite.Application.Editing;

/// <summary>
/// Ephemeral identifier for an editing session, distinct from persistent <see cref="ByzWrite.Core.Documents.DocumentId"/>.
/// </summary>
public readonly record struct SessionId
{
    public SessionId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public static SessionId New() => new($"ses_{Guid.NewGuid():N}");

    public override string ToString() => Value;
}
