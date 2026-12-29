using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public abstract record InlineNode
{
    private protected InlineNode(InlineId id)
    {
        Id = id;
    }

    public InlineId Id { get; init; }
}

public sealed record TextRun : InlineNode
{
    public TextRun(InlineId id, string text, StyleId textStyleId)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        TextStyleId = textStyleId;
    }

    public string Text { get; init; }

    public StyleId TextStyleId { get; init; }
}

public sealed record SignComponent
{
    public SignComponent(
        ComponentId id,
        SignId signId,
        SemanticRole semanticRole,
        AnchorRole anchorRole,
        int? addedBeats = null)
    {
        Id = id;
        SignId = signId;
        SemanticRole = semanticRole;
        AnchorRole = anchorRole;
        AddedBeats = addedBeats;
    }

    public ComponentId Id { get; init; }

    public SignId SignId { get; init; }

    public SemanticRole SemanticRole { get; init; }

    public AnchorRole AnchorRole { get; init; }

    public int? AddedBeats { get; init; }
}

public sealed record NeumeCluster : InlineNode
{
    public NeumeCluster(
        InlineId id,
        MusicSectionId musicSectionId,
        SignId baseSignId,
        ImmutableArray<SignComponent> components = default,
        LyricsAttachment? lyrics = null,
        IsonChange? isonChange = null,
        FontProfileId? musicFontProfileId = null,
        StyleId? musicStyleId = null,
        VisualOverrides? visualOverrides = null)
        : base(id)
    {
        MusicSectionId = musicSectionId;
        BaseSignId = baseSignId;
        Components = ImmutableArrayEquality.Normalize(components);
        Lyrics = lyrics;
        IsonChange = isonChange;
        MusicFontProfileId = musicFontProfileId ?? FontProfileId.DefaultEzPsaltica;
        MusicStyleId = musicStyleId;
        VisualOverrides = visualOverrides ?? VisualOverrides.None;
    }

    public MusicSectionId MusicSectionId { get; init; }

    public SignId BaseSignId { get; init; }

    public ImmutableArray<SignComponent> Components { get; init; }

    public LyricsAttachment? Lyrics { get; init; }

    public IsonChange? IsonChange { get; init; }

    public FontProfileId MusicFontProfileId { get; init; }

    public StyleId? MusicStyleId { get; init; }

    public VisualOverrides VisualOverrides { get; init; }

    public bool Equals(NeumeCluster? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return base.Equals(other)
            && MusicSectionId == other.MusicSectionId
            && BaseSignId == other.BaseSignId
            && ImmutableArrayEquality.SequenceEqual(Components, other.Components)
            && Equals(Lyrics, other.Lyrics)
            && Equals(IsonChange, other.IsonChange)
            && MusicFontProfileId == other.MusicFontProfileId
            && MusicStyleId == other.MusicStyleId
            && Equals(VisualOverrides, other.VisualOverrides);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        hash.Add(MusicSectionId);
        hash.Add(BaseSignId);
        hash.Add(ImmutableArrayEquality.GetHashCode(Components));
        hash.Add(Lyrics);
        hash.Add(IsonChange);
        hash.Add(MusicFontProfileId);
        hash.Add(MusicStyleId);
        hash.Add(VisualOverrides);
        return hash.ToHashCode();
    }
}

public enum MartyriaRole
{
    SectionOpening = 0,
    Verification = 1,
    ScaleReset = 2,
    Cadence = 3,
}

public sealed record MartyriaNode : InlineNode
{
    public MartyriaNode(
        InlineId id,
        MusicSectionId musicSectionId,
        SignId noteSignId,
        SignId? modeSignId,
        PitchDescriptor targetPitch,
        MartyriaRole musicalRole,
        StyleId musicStyleId,
        FontProfileId? musicFontProfileId = null,
        VisualOverrides? visualOverrides = null)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(targetPitch);

        MusicSectionId = musicSectionId;
        NoteSignId = noteSignId;
        ModeSignId = modeSignId;
        TargetPitch = targetPitch;
        MusicalRole = musicalRole;
        MusicStyleId = musicStyleId;
        MusicFontProfileId = musicFontProfileId ?? FontProfileId.DefaultEzPsaltica;
        VisualOverrides = visualOverrides ?? VisualOverrides.None;
    }

    public MusicSectionId MusicSectionId { get; init; }

    public SignId NoteSignId { get; init; }

    public SignId? ModeSignId { get; init; }

    public PitchDescriptor TargetPitch { get; init; }

    public MartyriaRole MusicalRole { get; init; }

    public StyleId MusicStyleId { get; init; }

    public FontProfileId MusicFontProfileId { get; init; }

    public VisualOverrides VisualOverrides { get; init; }
}

public enum MusicContextChangeKind
{
    SectionStart = 0,
    ScaleChange = 1,
    TempoChange = 2,
    PitchReset = 3,
    ExplicitContext = 4,
}

public sealed record MusicContextNode : InlineNode
{
    public MusicContextNode(
        InlineId id,
        MusicSectionId musicSectionId,
        MusicContextChangeKind changeKind,
        PitchDescriptor? pitch = null,
        ScaleProfileRef? scaleProfile = null,
        double? tempoBpm = null,
        IsonChange? isonChange = null,
        SignId? visibleSignId = null)
        : base(id)
    {
        MusicSectionId = musicSectionId;
        ChangeKind = changeKind;
        Pitch = pitch;
        ScaleProfile = scaleProfile;
        TempoBpm = tempoBpm;
        IsonChange = isonChange;
        VisibleSignId = visibleSignId;
    }

    public MusicSectionId MusicSectionId { get; init; }

    public MusicContextChangeKind ChangeKind { get; init; }

    public PitchDescriptor? Pitch { get; init; }

    public ScaleProfileRef? ScaleProfile { get; init; }

    public double? TempoBpm { get; init; }

    public IsonChange? IsonChange { get; init; }

    public SignId? VisibleSignId { get; init; }
}

public enum InlineVerticalAlignment
{
    Baseline = 0,
    Middle = 1,
    Top = 2,
    Bottom = 3,
}

public sealed record InlineImage : InlineNode
{
    public InlineImage(
        InlineId id,
        AssetId assetId,
        double widthPt,
        double heightPt,
        InlineVerticalAlignment alignment = InlineVerticalAlignment.Baseline,
        string? altText = null)
        : base(id)
    {
        AssetId = assetId;
        WidthPt = widthPt;
        HeightPt = heightPt;
        Alignment = alignment;
        AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim();
    }

    public AssetId AssetId { get; init; }

    public double WidthPt { get; init; }

    public double HeightPt { get; init; }

    public InlineVerticalAlignment Alignment { get; init; }

    public string? AltText { get; init; }
}

public sealed record SoftLineBreak : InlineNode
{
    public SoftLineBreak(InlineId id)
        : base(id)
    {
    }
}
