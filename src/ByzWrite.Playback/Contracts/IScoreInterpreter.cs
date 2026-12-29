using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Playback.Contracts;

public sealed record ScoreInterpretationOptions(
    bool UseMinimalProfile = true,
    double ReferenceA4Hz = 440.0,
    PitchDescriptor? InitialPitchOverride = null,
    double? TempoBpmOverride = null,
    ScaleProfileRef? ScaleProfileOverride = null,
    QualityPlaybackPolicy QualityPolicy = QualityPlaybackPolicy.OrnamentalNoOp);

public interface IScoreInterpreter
{
    Result<PerformanceTimeline, Diagnostic> Compile(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        ScoreInterpretationOptions? options = null);
}
