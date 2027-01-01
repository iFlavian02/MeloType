using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Stage 3: Resolves base neume clusters, compound-neume fusion, attached components
/// (time/quality/fthora/accidental), martyrias, and ison indicator bindings.
/// </summary>
internal static class ClusterAttachmentResolver
{
    public sealed record LineResolutionResult(
        ImmutableArray<ResolvedClusterCandidate> Clusters,
        ImmutableArray<ResolvedMartyriaCandidate> Martyrias,
        ImmutableArray<TranscriptionUnknown> Unknowns);

    public static LineResolutionResult ResolveLine(
        PixelMask mask,
        SegmentedChantLine line,
        ByzantineSymbolClassifier classifier,
        NotationCatalog catalog,
        bool enableColorSeparation,
        bool enableAttachmentStage,
        bool enableStructureConstraints,
        double unknownConfidenceThreshold)
    {
        var baseCandidates = new List<ClassifiedSymbol>();
        var attachedCandidates = new List<ClassifiedSymbol>();
        var martyriaCandidates = new List<ClassifiedSymbol>();
        var isonCandidates = new List<ClassifiedSymbol>();
        var unknowns = ImmutableArray.CreateBuilder<TranscriptionUnknown>();

        // 1. Classify black music components.
        foreach (var comp in line.BlackMusicComponents)
        {
            var isLikelyBase = comp.Bounds.Width >= 22
                || (comp.Bounds.Height >= 15 && Math.Abs(comp.CentroidY - line.MusicBaselineY) <= 14);

            var domains = isLikelyBase
                ? new[] { TemplateDomain.BaseNeume, TemplateDomain.AttachedComponent }
                : new[] { TemplateDomain.AttachedComponent, TemplateDomain.BaseNeume };

            var cls = classifier.Classify(
                mask,
                comp,
                domains,
                enableColorSeparation,
                unknownConfidenceThreshold,
                line.EstimatedMusicScalePx);

            if (cls.IsUnknown || cls.Template is null)
            {
                unknowns.Add(new TranscriptionUnknown(
                    cls.UnknownReason ?? "unclassified-black-mark",
                    comp.Bounds.ToBoundingBox()));
                continue;
            }

            if (cls.Template.Domain == TemplateDomain.BaseNeume)
            {
                // Avoid turning a small mark sitting well above the baseline into a base neume.
                if (enableStructureConstraints && comp.Bounds.MaxY < line.MusicBaselineY - 12 && comp.Bounds.Width < 30)
                {
                    var asComp = classifier.Classify(
                        mask,
                        comp,
                        [TemplateDomain.AttachedComponent],
                        enableColorSeparation,
                        unknownConfidenceThreshold,
                        line.EstimatedMusicScalePx);
                    if (!asComp.IsUnknown && asComp.Template is not null)
                    {
                        attachedCandidates.Add(asComp);
                        continue;
                    }
                }

                baseCandidates.Add(cls);
            }
            else if (cls.Template.Domain == TemplateDomain.AttachedComponent)
            {
                attachedCandidates.Add(cls);
            }
            else if (cls.Template.Domain == TemplateDomain.Martyria)
            {
                martyriaCandidates.Add(cls);
            }
        }

        // 2. Classify red music components (fthoras, accidentals, korona, or martyrias).
        foreach (var rc in line.RedMusicComponents)
        {
            var overlapsBase = baseCandidates.Any(bc =>
                rc.Bounds.CenterX >= bc.Source.Bounds.MinX - 10
                && rc.Bounds.CenterX <= bc.Source.Bounds.MaxX + 10
                && rc.Bounds.MaxY <= bc.Source.Bounds.MaxY + 22);

            var domains = overlapsBase
                ? new[] { TemplateDomain.AttachedComponent, TemplateDomain.Martyria }
                : new[] { TemplateDomain.Martyria, TemplateDomain.AttachedComponent };

            var cls = classifier.Classify(
                mask,
                rc,
                domains,
                enableColorSeparation,
                unknownConfidenceThreshold,
                line.EstimatedMusicScalePx);

            if (cls.IsUnknown || cls.Template is null)
            {
                unknowns.Add(new TranscriptionUnknown(
                    cls.UnknownReason ?? "unclassified-red-mark",
                    rc.Bounds.ToBoundingBox()));
                continue;
            }

            if (cls.Template.Domain == TemplateDomain.Martyria && !overlapsBase)
            {
                martyriaCandidates.Add(cls);
            }
            else if (cls.Template.Domain == TemplateDomain.AttachedComponent)
            {
                attachedCandidates.Add(cls);
            }
            else if (cls.Template.Domain == TemplateDomain.Martyria)
            {
                martyriaCandidates.Add(cls);
            }
            else
            {
                unknowns.Add(new TranscriptionUnknown("unexpected-red-domain", rc.Bounds.ToBoundingBox()));
            }
        }

        // 3. Classify ison indicators (only when attachment stage is enabled).
        if (enableAttachmentStage)
        {
            foreach (var ic in line.RedIsonComponents)
            {
                var cls = classifier.Classify(
                    mask,
                    ic,
                    [TemplateDomain.IsonIndicator],
                    enableColorSeparation,
                    unknownConfidenceThreshold,
                    line.EstimatedMusicScalePx);

                if (cls.IsUnknown || cls.Template is null)
                {
                    unknowns.Add(new TranscriptionUnknown(
                        cls.UnknownReason ?? "unclassified-ison-indicator",
                        ic.Bounds.ToBoundingBox()));
                    continue;
                }

                isonCandidates.Add(cls);
            }
        }

        // Build mutable working cluster buckets ordered left-to-right.
        var workingClusters = baseCandidates
            .OrderBy(static b => b.Source.Bounds.MinX)
            .Select(b => new WorkingCluster(b))
            .ToList();

        // 4. Compound fusion & attachment binding.
        if (enableAttachmentStage && workingClusters.Count > 0)
        {
            var remainingAttached = new List<ClassifiedSymbol>();

            // First try fusing vertically-aligned adjacent marks into known IntervalCompound base neumes
            // (e.g., oligon + kentemata above, oligon + kentima below, elafron + apostrophos).
            foreach (var att in attachedCandidates)
            {
                var owner = FindNearestCluster(workingClusters, att.Source.Bounds, maxDistanceFactor: 1.35);
                if (owner is null)
                {
                    remainingAttached.Add(att);
                    continue;
                }

                var combinedRect = PixelRect.Union(owner.Base.Source.Bounds, att.Source.Bounds);
                var combinedIndices = new int[owner.Base.Source.PixelIndices.Length + att.Source.PixelIndices.Length];
                owner.Base.Source.PixelIndices.CopyTo(combinedIndices, 0);
                att.Source.PixelIndices.CopyTo(combinedIndices, owner.Base.Source.PixelIndices.Length);

                var compound = classifier.TryMatchCompoundRect(
                    mask,
                    combinedRect,
                    combinedIndices,
                    enableColorSeparation,
                    minConfidence: Math.Max(unknownConfidenceThreshold, owner.Base.Confidence + 0.04));

                if (compound is not null && compound.Template is not null && !att.Source.IsRed)
                {
                    owner.Base = compound;
                    owner.Bounds = combinedRect;
                    continue;
                }

                remainingAttached.Add(att);
            }

            // Attach remaining components to their nearest base cluster.
            foreach (var att in remainingAttached)
            {
                var owner = FindNearestCluster(workingClusters, att.Source.Bounds, maxDistanceFactor: 1.5);
                if (owner is null || att.Template is null)
                {
                    unknowns.Add(new TranscriptionUnknown("orphan-attached-component", att.Source.Bounds.ToBoundingBox()));
                    continue;
                }

                var geometricAnchor = ComputeGeometricAnchor(owner.Bounds, att.Source.Bounds);
                var anchor = geometricAnchor;

                if (enableStructureConstraints && catalog.TryGetSign(att.Template.SignId, out var signEntry) && signEntry is not null)
                {
                    if (!signEntry.Compatibility.CanBeComponent)
                    {
                        unknowns.Add(new TranscriptionUnknown("incompatible-component-role", att.Source.Bounds.ToBoundingBox()));
                        continue;
                    }

                    if (owner.Components.Count(c => c.SignId == att.Template.SignId) >= signEntry.Compatibility.MaxPerCluster)
                    {
                        unknowns.Add(new TranscriptionUnknown("max-per-cluster-exceeded", att.Source.Bounds.ToBoundingBox()));
                        continue;
                    }

                    if (catalog.TryGetSign(owner.Base.Template!.SignId, out var baseEntry)
                        && baseEntry is not null
                        && !signEntry.Compatibility.RequiredBaseCategories.IsDefaultOrEmpty
                        && !signEntry.Compatibility.RequiredBaseCategories.Contains(baseEntry.Category))
                    {
                        unknowns.Add(new TranscriptionUnknown("incompatible-base-category", att.Source.Bounds.ToBoundingBox()));
                        continue;
                    }

                    if (owner.Components.Any(c => signEntry.Compatibility.MutuallyExclusiveWith.Contains(c.SignId)))
                    {
                        unknowns.Add(new TranscriptionUnknown("mutually-exclusive-component", att.Source.Bounds.ToBoundingBox()));
                        continue;
                    }

                    if (!signEntry.AllowedAnchorRoles.IsDefaultOrEmpty && !signEntry.AllowedAnchorRoles.Contains(anchor))
                    {
                        anchor = signEntry.AllowedAnchorRoles[0];
                    }
                }

                owner.Components.Add(new TranscriptionComponentProposal(
                    att.Template.SignId,
                    SemanticRole.AttachedComponent,
                    anchor,
                    att.Source.Bounds.ToBoundingBox()));
                owner.Bounds = PixelRect.Union(owner.Bounds, att.Source.Bounds);
            }

            // Attach ison indicators from IsonZone to nearest cluster beneath them.
            foreach (var ic in isonCandidates)
            {
                if (ic.Template is null)
                {
                    continue;
                }

                var owner = FindNearestCluster(workingClusters, ic.Source.Bounds, maxDistanceFactor: 1.6);
                if (owner is null)
                {
                    unknowns.Add(new TranscriptionUnknown("orphan-ison-indicator", ic.Source.Bounds.ToBoundingBox()));
                    continue;
                }

                if (ic.Template.SignId.Value.Equals("ison.stop", StringComparison.Ordinal))
                {
                    owner.IsonChange = IsonChange.Stop(ic.Template.SignId);
                }
                else if (ic.Template.PitchHint is { } pitch)
                {
                    owner.IsonChange = IsonChange.Set(pitch, ic.Template.SignId);
                }
            }
        }

        // Convert to immutable output candidates.
        var clustersOut = workingClusters
            .Where(static c => c.Base.Template is not null)
            .Select(static c => new ResolvedClusterCandidate(
                OrderIndex: 0,
                BaseSignId: c.Base.Template!.SignId,
                Bounds: c.Bounds.ToBoundingBox(),
                Confidence: c.Base.Confidence,
                Components: [.. c.Components],
                IsonChange: c.IsonChange,
                Lyrics: null))
            .ToImmutableArray();

        var martyriasOut = martyriaCandidates
            .Where(static m => m.Template is not null)
            .OrderBy(static m => m.Source.Bounds.MinX)
            .Select(static m => new ResolvedMartyriaCandidate(
                OrderIndex: 0,
                NoteSignId: m.Template!.SignId,
                ModeSignId: m.Template.SecondarySignId,
                TargetPitch: m.Template.PitchHint ?? PitchDescriptor.Pa,
                MusicalRole: MartyriaRole.Verification,
                Bounds: m.Source.Bounds.ToBoundingBox(),
                Confidence: m.Confidence))
            .ToImmutableArray();

        return new LineResolutionResult(clustersOut, martyriasOut, unknowns.ToImmutable());
    }

    private sealed class WorkingCluster(ClassifiedSymbol baseSymbol)
    {
        public ClassifiedSymbol Base { get; set; } = baseSymbol;

        public PixelRect Bounds { get; set; } = baseSymbol.Source.Bounds;

        public List<TranscriptionComponentProposal> Components { get; } = [];

        public IsonChange? IsonChange { get; set; }
    }

    private static WorkingCluster? FindNearestCluster(
        List<WorkingCluster> clusters,
        PixelRect rect,
        double maxDistanceFactor)
    {
        WorkingCluster? best = null;
        var bestDist = double.PositiveInfinity;

        foreach (var c in clusters)
        {
            var dx = Math.Max(0, Math.Max(rect.MinX - c.Bounds.MaxX, c.Bounds.MinX - rect.MaxX));
            var centerDist = Math.Abs(rect.CenterX - c.Bounds.CenterX);
            var maxAllowed = Math.Max(28.0, c.Bounds.Width * maxDistanceFactor);
            if (dx <= maxAllowed * 0.65 && centerDist < bestDist && centerDist <= maxAllowed)
            {
                bestDist = centerDist;
                best = c;
            }
        }

        return best;
    }

    private static AnchorRole ComputeGeometricAnchor(PixelRect baseBounds, PixelRect compBounds)
    {
        var dx = compBounds.CenterX - baseBounds.CenterX;
        var dy = compBounds.CenterY - baseBounds.CenterY;

        if (Math.Abs(dy) >= Math.Abs(dx) * 0.6)
        {
            return dy <= 0 ? AnchorRole.Above : AnchorRole.Below;
        }

        return dx < 0 ? AnchorRole.Left : AnchorRole.Right;
    }
}
