using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Application.Editing;

public enum VisualAdjustmentTargetKind
{
    ClusterBase = 0,
    Component = 1,
    Ison = 2,
    Lyrics = 3,
}

public sealed record VisualAdjustmentTarget(
    BlockId BlockId,
    InlineId ClusterId,
    VisualAdjustmentTargetKind Kind,
    ComponentId? ComponentId = null);

public sealed record VisualDragPreviewState(
    VisualAdjustmentTarget Target,
    VisualOverrides InitialOverrides,
    VisualOverrides PreviewOverrides,
    OffsetEm InitialTargetOffsetEm,
    OffsetEm CurrentTargetOffsetEm,
    double FontSizePt,
    int UpdateCount);

public static class VisualAdjustmentHelper
{
    public static double RoundEm(double value)
        => Math.Round(value, 4, MidpointRounding.AwayFromZero);

    public static OffsetEm GetTargetOffsetEm(VisualOverrides overrides, VisualAdjustmentTarget target)
    {
        ArgumentNullException.ThrowIfNull(overrides);
        ArgumentNullException.ThrowIfNull(target);

        return target.Kind switch
        {
            VisualAdjustmentTargetKind.ClusterBase => overrides.BaseOffsetEm,
            VisualAdjustmentTargetKind.Ison => overrides.IsonOffsetEm,
            VisualAdjustmentTargetKind.Lyrics => overrides.LyricsOffsetEm,
            VisualAdjustmentTargetKind.Component when target.ComponentId is { } compId =>
                GetComponentOffsetEm(overrides, compId),
            _ => OffsetEm.Zero,
        };
    }

    public static VisualOverrides ApplyTargetOffsetEm(
        VisualOverrides overrides,
        VisualAdjustmentTarget target,
        OffsetEm offsetEm)
    {
        ArgumentNullException.ThrowIfNull(overrides);
        ArgumentNullException.ThrowIfNull(target);

        return target.Kind switch
        {
            VisualAdjustmentTargetKind.ClusterBase => overrides with { BaseOffsetEm = offsetEm },
            VisualAdjustmentTargetKind.Ison => overrides with { IsonOffsetEm = offsetEm },
            VisualAdjustmentTargetKind.Lyrics => overrides with { LyricsOffsetEm = offsetEm },
            VisualAdjustmentTargetKind.Component when target.ComponentId is { } compId =>
                ApplyComponentOffsetEm(overrides, compId, offsetEm),
            _ => overrides,
        };
    }

    public static VisualOverrides ResetTargetPosition(VisualOverrides overrides, VisualAdjustmentTarget target)
        => ApplyTargetOffsetEm(overrides, target, OffsetEm.Zero);

    public static VisualOverrides ResetAllPositions(VisualOverrides overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        var keptComponents = ImmutableArray.CreateBuilder<ComponentVisualOverride>();
        foreach (var comp in overrides.ComponentOverrides)
        {
            if (comp.ColorHexOverride is not null)
            {
                keptComponents.Add(comp with { OffsetEm = OffsetEm.Zero });
            }
        }

        return overrides with
        {
            BaseOffsetEm = OffsetEm.Zero,
            LyricsOffsetEm = OffsetEm.Zero,
            IsonOffsetEm = OffsetEm.Zero,
            ExtraSpaceBeforeEm = 0.0,
            ExtraSpaceAfterEm = 0.0,
            ComponentOverrides = keptComponents.ToImmutable(),
        };
    }

    public static bool HasAnyPositionOverride(VisualOverrides overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        if (overrides.BaseOffsetEm != OffsetEm.Zero ||
            overrides.LyricsOffsetEm != OffsetEm.Zero ||
            overrides.IsonOffsetEm != OffsetEm.Zero ||
            !overrides.ExtraSpaceBeforeEm.Equals(0.0) ||
            !overrides.ExtraSpaceAfterEm.Equals(0.0))
        {
            return true;
        }

        foreach (var comp in overrides.ComponentOverrides)
        {
            if (comp.OffsetEm != OffsetEm.Zero)
            {
                return true;
            }
        }

        return false;
    }

    public static bool HasTargetPositionOverride(VisualOverrides overrides, VisualAdjustmentTarget target)
        => GetTargetOffsetEm(overrides, target) != OffsetEm.Zero;

    public static BookDocument WithClusterVisualOverrides(
        BookDocument document,
        BlockId blockId,
        InlineId clusterId,
        VisualOverrides previewOverrides)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(previewOverrides);

        for (var b = 0; b < document.Blocks.Length; b++)
        {
            if (document.Blocks[b].Id != blockId || document.Blocks[b] is not FlowParagraph paragraph)
            {
                continue;
            }

            for (var i = 0; i < paragraph.Inlines.Length; i++)
            {
                if (paragraph.Inlines[i].Id != clusterId || paragraph.Inlines[i] is not NeumeCluster cluster)
                {
                    continue;
                }

                if (Equals(cluster.VisualOverrides, previewOverrides))
                {
                    return document;
                }

                var updatedCluster = cluster with { VisualOverrides = previewOverrides };
                var updatedParagraph = paragraph with { Inlines = paragraph.Inlines.SetItem(i, updatedCluster) };
                return document with { Blocks = document.Blocks.SetItem(b, updatedParagraph) };
            }

            break;
        }

        return document;
    }

    private static OffsetEm GetComponentOffsetEm(VisualOverrides overrides, ComponentId componentId)
    {
        foreach (var comp in overrides.ComponentOverrides)
        {
            if (comp.ComponentId == componentId)
            {
                return comp.OffsetEm;
            }
        }

        return OffsetEm.Zero;
    }

    private static VisualOverrides ApplyComponentOffsetEm(
        VisualOverrides overrides,
        ComponentId componentId,
        OffsetEm offsetEm)
    {
        var builder = ImmutableArray.CreateBuilder<ComponentVisualOverride>(overrides.ComponentOverrides.Length + 1);
        var found = false;

        foreach (var existing in overrides.ComponentOverrides)
        {
            if (existing.ComponentId != componentId)
            {
                builder.Add(existing);
                continue;
            }

            found = true;
            if (offsetEm != OffsetEm.Zero || existing.ColorHexOverride is not null)
            {
                builder.Add(existing with { OffsetEm = offsetEm });
            }
        }

        if (!found && offsetEm != OffsetEm.Zero)
        {
            builder.Add(new ComponentVisualOverride(componentId, offsetEm));
        }

        return overrides with { ComponentOverrides = builder.ToImmutable() };
    }
}
