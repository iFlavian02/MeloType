namespace ByzWrite.Core.Documents;

internal static class IdFactory
{
    public static string Create(string prefix)
        => $"{prefix}_{Guid.NewGuid():N}";

    public static string ValidateRequired(string value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        return value.Trim();
    }
}

public readonly record struct DocumentId
{
    public DocumentId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static DocumentId New() => new(IdFactory.Create("doc"));

    public override string ToString() => Value;
}

public readonly record struct BlockId
{
    public BlockId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static BlockId New() => new(IdFactory.Create("blk"));

    public override string ToString() => Value;
}

public readonly record struct InlineId
{
    public InlineId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static InlineId New() => new(IdFactory.Create("inl"));

    public override string ToString() => Value;
}

public readonly record struct ComponentId
{
    public ComponentId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static ComponentId New() => new(IdFactory.Create("cmp"));

    public override string ToString() => Value;
}

public readonly record struct MusicSectionId
{
    public MusicSectionId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static MusicSectionId New() => new(IdFactory.Create("sec"));

    public override string ToString() => Value;
}

public readonly record struct StyleId
{
    public StyleId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static StyleId New() => new(IdFactory.Create("sty"));

    public override string ToString() => Value;
}

public readonly record struct AssetId
{
    public AssetId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static AssetId New() => new(IdFactory.Create("ast"));

    public override string ToString() => Value;
}

public readonly record struct SignId
{
    public SignId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public override string ToString() => Value;
}

public readonly record struct FontProfileId
{
    public FontProfileId(string value)
    {
        Value = IdFactory.ValidateRequired(value, nameof(value));
    }

    public string Value { get; }

    public static FontProfileId DefaultEzPsaltica { get; } = new("ez-psaltica");

    public override string ToString() => Value;
}

public readonly record struct DocumentRevision : IComparable<DocumentRevision>
{
    public DocumentRevision(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public long Value { get; }

    public static DocumentRevision Initial { get; } = new(0);

    public DocumentRevision Next() => new(Value + 1);

    public int CompareTo(DocumentRevision other) => Value.CompareTo(other.Value);

    public static bool operator <(DocumentRevision left, DocumentRevision right) => left.Value < right.Value;

    public static bool operator >(DocumentRevision left, DocumentRevision right) => left.Value > right.Value;

    public static bool operator <=(DocumentRevision left, DocumentRevision right) => left.Value <= right.Value;

    public static bool operator >=(DocumentRevision left, DocumentRevision right) => left.Value >= right.Value;

    public override string ToString() => $"rev:{Value}";
}
