using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Interpretation;

namespace ByzWrite.Infrastructure.Audio;

/// <summary>
/// Lazily loads the notation catalog via <see cref="INotationCatalogProvider"/> and delegates
/// score compilation to <see cref="ExtendedScoreInterpreter"/>.
/// </summary>
public sealed class CatalogBackedScoreInterpreter : IScoreInterpreter
{
    private readonly INotationCatalogProvider _catalogProvider;
    private readonly Lock _sync = new();
    private ExtendedScoreInterpreter? _interpreter;

    public CatalogBackedScoreInterpreter(INotationCatalogProvider catalogProvider)
    {
        ArgumentNullException.ThrowIfNull(catalogProvider);
        _catalogProvider = catalogProvider;
    }

    public Result<PerformanceTimeline, Diagnostic> Compile(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        ScoreInterpretationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        ExtendedScoreInterpreter? interpreter;
        lock (_sync)
        {
            interpreter = _interpreter;
            if (interpreter is null)
            {
                var catalogResult = _catalogProvider.LoadCatalog();
                if (catalogResult.IsFailure)
                {
                    return Result.Fail<PerformanceTimeline>(catalogResult.Error);
                }

                interpreter = new ExtendedScoreInterpreter(catalogResult.Value);
                _interpreter = interpreter;
            }
        }

        return interpreter.Compile(snapshot, sectionId, options);
    }
}
