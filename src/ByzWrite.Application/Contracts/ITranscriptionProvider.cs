using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public interface ITranscriptionProvider
{
    Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
        TranscriptionRequest request,
        CancellationToken cancellationToken = default);
}
