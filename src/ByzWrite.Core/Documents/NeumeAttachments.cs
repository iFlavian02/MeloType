namespace ByzWrite.Core.Documents;

public sealed record LyricsAttachment
{
    public LyricsAttachment(
        string text,
        StyleId? textStyleId = null,
        string? language = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        Text = text;
        TextStyleId = textStyleId;
        Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim();
    }

    public string Text { get; init; }

    public StyleId? TextStyleId { get; init; }

    public string? Language { get; init; }
}

public enum IsonChangeKind
{
    Set = 0,
    Stop = 1,
}

public sealed record IsonChange
{
    public IsonChange(
        IsonChangeKind kind,
        PitchDescriptor? pitch = null,
        SignId? signId = null)
    {
        Kind = kind;
        Pitch = pitch;
        SignId = signId;
    }

    public IsonChangeKind Kind { get; init; }

    public PitchDescriptor? Pitch { get; init; }

    public SignId? SignId { get; init; }

    public static IsonChange Set(PitchDescriptor pitch, SignId? signId = null)
    {
        ArgumentNullException.ThrowIfNull(pitch);
        return new(IsonChangeKind.Set, pitch, signId);
    }

    public static IsonChange Stop(SignId? signId = null)
        => new(IsonChangeKind.Stop, null, signId);
}
