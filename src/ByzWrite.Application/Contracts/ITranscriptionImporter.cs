using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public sealed record TranscriptionImportResult(
    ImmutableArray<InlineNode> ImportedNodes,
    ImmutableArray<TranscriptionUnknown> Unknowns,
    InsertionBookmark TargetBookmark,
    bool RequiresDestinationContext);

public interface ITranscriptionImporter
{
    Result<TranscriptionImportResult, Diagnostic> PrepareImport(
        TranscriptionProposal proposal,
        InsertionBookmark bookmark,
        MusicSectionId targetSectionId,
        NotationCatalog catalog,
        FontProfileId? fontProfileId = null,
        StyleId? musicStyleId = null);
}
