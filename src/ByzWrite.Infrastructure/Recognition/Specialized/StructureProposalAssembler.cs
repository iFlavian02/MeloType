using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Infrastructure.Recognition.Specialized;

/// <summary>
/// Stage 5: Orders clusters and martyrias left-to-right with unique shared indices,
/// assigns musical martyria roles, and optionally enforces catalog validation with safe unknown demotion.
/// </summary>
internal static class StructureProposalAssembler
{
    public static (TranscriptionProposal Proposal, bool IsCatalogValid, ImmutableArray<Diagnostic> CatalogDiagnostics) Assemble(
        TranscriptionRequest request,
        string providerId,
        string modelId,
        NotationCatalog catalog,
        ImmutableArray<(int LineIndex, ImmutableArray<ResolvedClusterCandidate> Clusters, ImmutableArray<ResolvedMartyriaCandidate> Martyrias, ImmutableArray<TranscriptionUnknown> Unknowns)> resolvedLines,
        ImmutableArray<Diagnostic> pipelineDiagnostics,
        bool enableStructureConstraints)
    {
        var lineProposals = ImmutableArray.CreateBuilder<TranscriptionLineProposal>(resolvedLines.Length);
        var allUnknowns = ImmutableArray.CreateBuilder<TranscriptionUnknown>();
        var confidenceSamples = new List<double>();
        var hasLeadingContext = false;

        foreach (var (lineIndex, clusters, martyrias, unknowns) in resolvedLines)
        {
            allUnknowns.AddRange(unknowns);

            // Merge clusters and martyrias into shared left-to-right reading order.
            var orderedItems = new List<(double X, bool IsMartyria, int SourceIndex)>(clusters.Length + martyrias.Length);
            for (var i = 0; i < clusters.Length; i++)
            {
                orderedItems.Add((clusters[i].Bounds.X, false, i));
            }

            for (var i = 0; i < martyrias.Length; i++)
            {
                orderedItems.Add((martyrias[i].Bounds.X, true, i));
            }

            orderedItems.Sort(static (a, b) => a.X.CompareTo(b.X));

            var clustersOut = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>(clusters.Length);
            var martyriasOut = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>(martyrias.Length);

            var hasSeenFthoraOnLine = false;
            for (var orderIdx = 0; orderIdx < orderedItems.Count; orderIdx++)
            {
                var item = orderedItems[orderIdx];
                if (item.IsMartyria)
                {
                    var m = martyrias[item.SourceIndex];
                    var role = MartyriaRole.Verification;
                    if (enableStructureConstraints)
                    {
                        if (lineIndex == 0 && orderIdx == 0)
                        {
                            role = MartyriaRole.SectionOpening;
                            hasLeadingContext = true;
                        }
                        else if (orderIdx == orderedItems.Count - 1 && hasSeenFthoraOnLine)
                        {
                            role = MartyriaRole.ScaleReset;
                        }
                    }

                    martyriasOut.Add(new TranscriptionMartyriaProposal(
                        orderIdx,
                        m.NoteSignId,
                        m.ModeSignId,
                        m.TargetPitch,
                        role,
                        m.Bounds));
                    confidenceSamples.Add(m.Confidence);
                }
                else
                {
                    var c = clusters[item.SourceIndex];
                    if (c.Components.Any(static comp => comp.SignId.Value.StartsWith("fthora.", StringComparison.Ordinal)))
                    {
                        hasSeenFthoraOnLine = true;
                    }

                    clustersOut.Add(new TranscriptionClusterProposal(
                        orderIdx,
                        c.BaseSignId,
                        c.Components,
                        c.Lyrics,
                        c.IsonChange,
                        c.Bounds,
                        Math.Round(c.Confidence, 4)));
                    confidenceSamples.Add(c.Confidence);
                }
            }

            lineProposals.Add(new TranscriptionLineProposal(
                lineIndex,
                clustersOut.ToImmutable(),
                martyriasOut.ToImmutable()));
        }

        double? overallConf = confidenceSamples.Count > 0 ? Math.Round(confidenceSamples.Average(), 4) : null;

        var proposal = new TranscriptionProposal(
            request.RequestId,
            request.ContractVersion,
            catalog.CatalogVersion,
            providerId,
            modelId,
            hasLeadingContext,
            lineProposals.ToImmutable(),
            allUnknowns.ToImmutable(),
            pipelineDiagnostics,
            overallConf);

        var catalogDiags = TranscriptionContractValidator.ValidateProposalAgainstCatalog(proposal, catalog);
        var isCatalogValid = !catalogDiags.Any(static d => d.Severity == DiagnosticSeverity.Error);

        // When structure constraints are enabled, demote any invalid cluster/component/martyria into Unknown so contract invariants stay clean.
        if (enableStructureConstraints && !isCatalogValid)
        {
            var repaired = RepairCatalogViolationsToUnknowns(proposal, catalog);
            var recheck = TranscriptionContractValidator.ValidateProposalAgainstCatalog(repaired, catalog);
            return (repaired, !recheck.Any(static d => d.Severity == DiagnosticSeverity.Error), recheck);
        }

        return (proposal, isCatalogValid, catalogDiags);
    }

    private static TranscriptionProposal RepairCatalogViolationsToUnknowns(
        TranscriptionProposal proposal,
        NotationCatalog catalog)
    {
        var unknowns = ImmutableArray.CreateBuilder<TranscriptionUnknown>();
        unknowns.AddRange(proposal.Unknowns);

        var lines = ImmutableArray.CreateBuilder<TranscriptionLineProposal>(proposal.Lines.Length);
        foreach (var line in proposal.Lines)
        {
            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>(line.Clusters.Length);
            foreach (var c in line.Clusters)
            {
                if (!catalog.TryGetSign(c.BaseSignId, out var baseEntry) || baseEntry is null || !baseEntry.Compatibility.CanBeClusterBase)
                {
                    if (c.Bounds is not null)
                    {
                        unknowns.Add(new TranscriptionUnknown("demoted-invalid-base-sign", c.Bounds));
                    }

                    continue;
                }

                var validComps = ImmutableArray.CreateBuilder<TranscriptionComponentProposal>(c.Components.Length);
                foreach (var comp in c.Components)
                {
                    if (catalog.TryGetSign(comp.SignId, out var ce)
                        && ce is not null
                        && ce.Compatibility.CanBeComponent
                        && (ce.AllowedAnchorRoles.IsDefaultOrEmpty || ce.AllowedAnchorRoles.Contains(comp.AnchorRole)))
                    {
                        validComps.Add(comp);
                    }
                    else if (comp.Bounds is not null)
                    {
                        unknowns.Add(new TranscriptionUnknown("demoted-invalid-component", comp.Bounds));
                    }
                }

                var validIson = c.IsonChange;
                if (validIson is not null && validIson.SignId is { } isonSid && !catalog.TryGetSign(isonSid, out _))
                {
                    validIson = null;
                }

                clusters.Add(c with { Components = validComps.ToImmutable(), IsonChange = validIson });
            }

            var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>(line.Martyrias.Length);
            foreach (var m in line.Martyrias)
            {
                var noteOk = catalog.TryGetSign(m.NoteSignId, out var noteEntry)
                    && noteEntry is not null
                    && noteEntry.SemanticRole == SemanticRole.MartyriaBase;
                var modeOk = m.ModeSignId is null
                    || (catalog.TryGetSign(m.ModeSignId.Value, out var modeEntry)
                        && modeEntry is not null
                        && modeEntry.SemanticRole == SemanticRole.MartyriaComponent);

                if (noteOk && modeOk)
                {
                    martyrias.Add(m);
                }
                else if (m.Bounds is not null)
                {
                    unknowns.Add(new TranscriptionUnknown("demoted-invalid-martyria", m.Bounds));
                }
            }

            lines.Add(new TranscriptionLineProposal(line.LineIndex, clusters.ToImmutable(), martyrias.ToImmutable()));
        }

        return proposal with { Lines = lines.ToImmutable(), Unknowns = unknowns.ToImmutable() };
    }
}
