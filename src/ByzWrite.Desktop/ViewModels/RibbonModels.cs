using ByzWrite.Core.Documents;

namespace ByzWrite.Desktop.ViewModels;

public enum RibbonTab
{
    NeumeEditing = 0,
    TextFormatting = 1,
    PageLayout = 2,
    Playback = 3,
    AiTranscribe = 4,
}

public sealed record MusicFontOption(FontProfileId ProfileId, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record NeumeTrackingOption(string Label, double ClusterGapEm)
{
    public override string ToString() => Label;
}

public sealed record PageSizePreset(string Label, double WidthPt, double HeightPt)
{
    public override string ToString() => Label;
}

public sealed record MarginPreset(string Label, double MarginPt)
{
    public override string ToString() => Label;
}

public sealed record PlaybackPitchOption(string Label, PitchDescriptor Pitch)
{
    public override string ToString() => Label;
}

public sealed record PlaybackScaleOption(
    string Label,
    ScaleProfileRef ScaleProfile,
    bool UseMinimalProfile)
{
    public override string ToString() => Label;
}

public sealed record CommandSearchItem(
    string Id,
    string Title,
    string Category,
    string? Shortcut = null,
    SignId? NeumeSignId = null,
    SignId? IsonSignId = null);
