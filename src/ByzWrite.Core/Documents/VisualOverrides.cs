using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

public readonly record struct OffsetEm(double X, double Y)
{
    public static OffsetEm Zero { get; } = new(0.0, 0.0);
}

public sealed record ComponentVisualOverride
{
    public ComponentVisualOverride(
        ComponentId componentId,
        OffsetEm offsetEm,
        string? colorHexOverride = null)
    {
        ComponentId = componentId;
        OffsetEm = offsetEm;
        ColorHexOverride = string.IsNullOrWhiteSpace(colorHexOverride) ? null : colorHexOverride.Trim();
    }

    public ComponentId ComponentId { get; init; }

    public OffsetEm OffsetEm { get; init; }

    public string? ColorHexOverride { get; init; }
}

/// <summary>
/// Manual visual adjustments stored in em units relative to sign/ison anchors so they scale with font size.
/// </summary>
public sealed record VisualOverrides
{
    public VisualOverrides(
        OffsetEm baseOffsetEm = default,
        OffsetEm lyricsOffsetEm = default,
        OffsetEm isonOffsetEm = default,
        double extraSpaceBeforeEm = 0.0,
        double extraSpaceAfterEm = 0.0,
        ImmutableArray<ComponentVisualOverride> componentOverrides = default)
    {
        BaseOffsetEm = baseOffsetEm;
        LyricsOffsetEm = lyricsOffsetEm;
        IsonOffsetEm = isonOffsetEm;
        ExtraSpaceBeforeEm = extraSpaceBeforeEm;
        ExtraSpaceAfterEm = extraSpaceAfterEm;
        ComponentOverrides = ImmutableArrayEquality.Normalize(componentOverrides);
    }

    public OffsetEm BaseOffsetEm { get; init; }

    public OffsetEm LyricsOffsetEm { get; init; }

    public OffsetEm IsonOffsetEm { get; init; }

    public double ExtraSpaceBeforeEm { get; init; }

    public double ExtraSpaceAfterEm { get; init; }

    public ImmutableArray<ComponentVisualOverride> ComponentOverrides { get; init; }

    public static VisualOverrides None { get; } = new();

    public bool Equals(VisualOverrides? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return BaseOffsetEm == other.BaseOffsetEm
            && LyricsOffsetEm == other.LyricsOffsetEm
            && IsonOffsetEm == other.IsonOffsetEm
            && ExtraSpaceBeforeEm.Equals(other.ExtraSpaceBeforeEm)
            && ExtraSpaceAfterEm.Equals(other.ExtraSpaceAfterEm)
            && ImmutableArrayEquality.SequenceEqual(ComponentOverrides, other.ComponentOverrides);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(BaseOffsetEm);
        hash.Add(LyricsOffsetEm);
        hash.Add(IsonOffsetEm);
        hash.Add(ExtraSpaceBeforeEm);
        hash.Add(ExtraSpaceAfterEm);
        hash.Add(ImmutableArrayEquality.GetHashCode(ComponentOverrides));
        return hash.ToHashCode();
    }
}
