using System.Collections.Immutable;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;

namespace ByzWrite.Playback.Contracts;

public enum PerformanceVoice
{
    Melody = 0,
    Ison = 1,
}

public readonly record struct RationalBeat
{
    public RationalBeat(long numerator, long denominator = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);
        Numerator = numerator;
        Denominator = denominator;
    }

    public long Numerator { get; }

    public long Denominator { get; }

    public double ToDouble() => (double)Numerator / Denominator;
}

public sealed record PerformanceEvent(
    InlineId SourceNodeId,
    int EventIndex,
    PerformanceVoice Voice,
    RationalBeat StartBeat,
    RationalBeat DurationBeats,
    double FrequencyHz,
    double Intensity,
    MusicSectionId MusicSectionId,
    double TempoBpm);

public sealed record PerformanceTimeline
{
    public PerformanceTimeline(
        DocumentRevision revision,
        MusicSectionId musicSectionId,
        ImmutableArray<PerformanceEvent> events,
        ImmutableArray<Diagnostic> diagnostics = default)
    {
        Revision = revision;
        MusicSectionId = musicSectionId;
        Events = events.IsDefault ? ImmutableArray<PerformanceEvent>.Empty : events;
        Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
    }

    public DocumentRevision Revision { get; init; }

    public MusicSectionId MusicSectionId { get; init; }

    public ImmutableArray<PerformanceEvent> Events { get; init; }

    public ImmutableArray<Diagnostic> Diagnostics { get; init; }
}
