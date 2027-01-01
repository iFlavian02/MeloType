using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Projects an authored or imported <see cref="BookDocument"/> into a canonical
/// <see cref="TranscriptionProposal"/> for deterministic S11.6 quality verification
/// against reviewed ground truth.
/// </summary>
public static class BookDocumentProposalProjector
{
    public static TranscriptionProposal Project(
        BookDocument document,
        string requestId,
        string providerId = "byzwrite-editor",
        string modelId = "book-document-v1")
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);

        var lines = ImmutableArray.CreateBuilder<TranscriptionLineProposal>();
        var lineIndex = 0;

        foreach (var block in document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
            var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
            var orderIndex = 0;

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case NeumeCluster cluster:
                    {
                        var components = cluster.Components
                            .Select(static c => new TranscriptionComponentProposal(
                                c.SignId,
                                c.SemanticRole,
                                c.AnchorRole))
                            .ToImmutableArray();

                        var lyrics = cluster.Lyrics is null
                            ? null
                            : RecognitionTextNormalizer.NormalizePrimary(cluster.Lyrics.Text);

                        clusters.Add(new TranscriptionClusterProposal(
                            orderIndex++,
                            cluster.BaseSignId,
                            components,
                            lyrics,
                            cluster.IsonChange));
                        break;
                    }

                    case MartyriaNode martyria:
                    {
                        martyrias.Add(new TranscriptionMartyriaProposal(
                            orderIndex++,
                            martyria.NoteSignId,
                            martyria.ModeSignId,
                            martyria.TargetPitch,
                            martyria.MusicalRole));
                        break;
                    }
                }
            }

            if (clusters.Count == 0 && martyrias.Count == 0)
            {
                continue;
            }

            lines.Add(new TranscriptionLineProposal(
                lineIndex++,
                clusters.ToImmutable(),
                martyrias.ToImmutable()));
        }

        var builtLines = lines.ToImmutable();
        var hasLeadingContext = builtLines.Length > 0
            && builtLines[0].Martyrias.Any(static m => m.OrderIndex == 0 && m.MusicalRole == MartyriaRole.SectionOpening);

        return new TranscriptionProposal(
            requestId,
            ContractVersions.TranscriptionContractVersion,
            ContractVersions.NotationCatalogSchemaVersion,
            providerId,
            modelId,
            hasLeadingContext,
            builtLines);
    }

    /// <summary>
    /// Flattens a multi-line proposal into a single reading-order line (<c>lineIndex = 0</c>)
    /// with contiguous renumbered <c>orderIndex</c> values across interleaved clusters and martyrias.
    /// This matches how <c>TranscriptionImporter</c> inserts lines into a single flowing paragraph.
    /// </summary>
    public static TranscriptionProposal FlattenToSingleLine(TranscriptionProposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        var clusters = ImmutableArray.CreateBuilder<TranscriptionClusterProposal>();
        var martyrias = ImmutableArray.CreateBuilder<TranscriptionMartyriaProposal>();
        var nextOrder = 0;

        foreach (var line in proposal.Lines.OrderBy(static l => l.LineIndex))
        {
            var items = new List<(int OrderIndex, TranscriptionClusterProposal? Cluster, TranscriptionMartyriaProposal? Martyria)>(
                line.Clusters.Length + line.Martyrias.Length);

            foreach (var cluster in line.Clusters)
            {
                items.Add((cluster.OrderIndex, cluster, null));
            }

            foreach (var martyria in line.Martyrias)
            {
                items.Add((martyria.OrderIndex, null, martyria));
            }

            foreach (var item in items.OrderBy(static i => i.OrderIndex))
            {
                if (item.Cluster is { } c)
                {
                    clusters.Add(c with { OrderIndex = nextOrder++ });
                }
                else if (item.Martyria is { } m)
                {
                    martyrias.Add(m with { OrderIndex = nextOrder++ });
                }
            }
        }

        var lines = clusters.Count == 0 && martyrias.Count == 0
            ? ImmutableArray<TranscriptionLineProposal>.Empty
            : ImmutableArray.Create(new TranscriptionLineProposal(0, clusters.ToImmutable(), martyrias.ToImmutable()));

        return proposal with { Lines = lines };
    }
}
