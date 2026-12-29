using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Editing;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Contracts;

public sealed class TranscriptionImporter : ITranscriptionImporter
{
    public Result<TranscriptionImportResult, Diagnostic> PrepareImport(
        TranscriptionProposal proposal,
        InsertionBookmark bookmark,
        MusicSectionId targetSectionId,
        NotationCatalog catalog,
        FontProfileId? fontProfileId = null,
        StyleId? musicStyleId = null)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(bookmark);
        ArgumentNullException.ThrowIfNull(catalog);

        var validation = TranscriptionContractValidator.ValidateProposalAgainstCatalog(proposal, catalog);
        if (validation.Length > 0)
        {
            return Result.Fail<TranscriptionImportResult>(validation[0]);
        }

        var profile = fontProfileId ?? FontProfileId.DefaultEzPsaltica;
        var nodes = ImmutableArray.CreateBuilder<InlineNode>();

        foreach (var line in proposal.Lines.OrderBy(static l => l.LineIndex))
        {
            var orderedItems = new List<(int OrderIndex, InlineNode Node)>();

            foreach (var martyria in line.Martyrias)
            {
                orderedItems.Add((
                    martyria.OrderIndex,
                    new MartyriaNode(
                        InlineId.New(),
                        targetSectionId,
                        martyria.NoteSignId,
                        martyria.ModeSignId,
                        martyria.TargetPitch,
                        martyria.MusicalRole,
                        musicStyleId ?? DocumentStyles.BuiltinMusicStyleId,
                        profile)));
            }

            foreach (var cluster in line.Clusters)
            {
                var components = cluster.Components
                    .Select(static c => new SignComponent(
                        ComponentId.New(),
                        c.SignId,
                        c.SemanticRole,
                        c.AnchorRole))
                    .ToImmutableArray();

                var lyrics = string.IsNullOrWhiteSpace(cluster.Lyrics)
                    ? null
                    : new LyricsAttachment(cluster.Lyrics.Trim());

                orderedItems.Add((
                    cluster.OrderIndex,
                    new NeumeCluster(
                        InlineId.New(),
                        targetSectionId,
                        cluster.BaseSignId,
                        components,
                        lyrics,
                        cluster.IsonChange,
                        profile,
                        musicStyleId)));
            }

            foreach (var (_, node) in orderedItems.OrderBy(static item => item.OrderIndex))
            {
                nodes.Add(node);
            }
        }

        if (nodes.Count == 0 && proposal.Unknowns.Length == 0)
        {
            return Result.Fail<TranscriptionImportResult>(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionProposal contains neither recognized notation nor unknown regions.");
        }

        return Result.Ok(new TranscriptionImportResult(
            nodes.ToImmutable(),
            proposal.Unknowns,
            bookmark,
            !proposal.HasLeadingContext));
    }

    public Result<TranscriptionImportTransactionResult, Diagnostic> BuildImportTransaction(
        TranscriptionProposal proposal,
        InsertionBookmark bookmark,
        MusicSectionId targetSectionId,
        NotationCatalog catalog,
        FontProfileId? fontProfileId = null,
        StyleId? musicStyleId = null)
    {
        var prepared = PrepareImport(proposal, bookmark, targetSectionId, catalog, fontProfileId, musicStyleId);
        if (prepared.IsFailure)
        {
            return Result.Fail<TranscriptionImportTransactionResult>(prepared.Error);
        }

        var caret = bookmark.LeftInlineId is { } leftId && bookmark.TextGraphemeOffset is { } off
            ? CaretPosition.InText(bookmark.BlockId, leftId, off, bookmark.Affinity)
            : bookmark.LeftInlineId is not null && bookmark.RightInlineId is { } bothRightId && bookmark.Affinity == TextAffinity.Leading
                ? CaretPosition.BeforeInline(bookmark.BlockId, bothRightId)
                : bookmark.LeftInlineId is { } leftOnlyId
                    ? CaretPosition.AfterInline(bookmark.BlockId, leftOnlyId)
                    : bookmark.RightInlineId is { } rightId
                        ? CaretPosition.BeforeInline(bookmark.BlockId, rightId)
                        : CaretPosition.AtBlockStart(bookmark.BlockId);

        var transaction = new EditTransaction(
            "Import AI Transcription",
            [new InsertInlinesAtCaretOperation(caret, prepared.Value.ImportedNodes, remapMusicalSectionToContext: true)],
            DocumentSelection.Collapsed(caret));

        return Result.Ok(new TranscriptionImportTransactionResult(
            transaction,
            prepared.Value.Unknowns,
            prepared.Value.RequiresDestinationContext));
    }
}
