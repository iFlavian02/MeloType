using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Contracts;

public interface ITranscriptionProvider
{
    Task<Result<TranscriptionProposal, Diagnostic>> RecognizeAsync(
        TranscriptionRequest request,
        CancellationToken cancellationToken = default);
}

public interface IInstrumentedTranscriptionProvider : ITranscriptionProvider
{
    Task<TranscriptionExecutionResult> RecognizeWithTelemetryAsync(
        TranscriptionRequest request,
        OnlineTransferEligibility transferEligibility,
        CancellationToken cancellationToken = default);
}
