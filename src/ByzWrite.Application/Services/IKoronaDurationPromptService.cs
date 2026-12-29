namespace ByzWrite.Application.Services;

/// <summary>
/// Parameters for prompting the user to choose or edit the beat prolongation of a <c>time.korona</c> sign.
/// </summary>
public sealed record KoronaDurationPromptRequest(
    int InitialAddedBeats,
    int MinimumAddedBeats = 1,
    bool IsEditingExisting = false);

/// <summary>
/// Platform-agnostic prompt port for choosing or editing <c>time.korona</c> added beats.
/// </summary>
public interface IKoronaDurationPromptService
{
    Task<int?> PromptAddedBeatsAsync(
        KoronaDurationPromptRequest request,
        CancellationToken cancellationToken = default);
}
