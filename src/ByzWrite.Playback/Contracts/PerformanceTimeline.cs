using System.Collections.Immutable;
using System.Globalization;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Playback.Contracts;

public enum PerformanceVoice
{
    Melody = 0,
    Ison = 1,
}

public readonly record struct RationalBeat : IComparable<RationalBeat>
{
    public RationalBeat(long numerator, long denominator = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);

        if (numerator == 0)
        {
            Numerator = 0;
            Denominator = 1;
            return;
        }

        var absNum = AbsToUInt64(numerator);
        var gcd = GreatestCommonDivisor(absNum, (ulong)denominator);

        Numerator = numerator / (long)gcd;
        Denominator = denominator / (long)gcd;
    }

    public static RationalBeat Zero { get; } = new(0, 1);

    public static RationalBeat One { get; } = new(1, 1);

    public long Numerator { get; }

    public long Denominator { get; }

    public double ToDouble() => (double)Numerator / Denominator;

    public int CompareTo(RationalBeat other)
    {
        var left = (Int128)Numerator * other.Denominator;
        var right = (Int128)other.Numerator * Denominator;
        return left.CompareTo(right);
    }

    public static RationalBeat Add(RationalBeat left, RationalBeat right)
    {
        var gcd = (long)GreatestCommonDivisor((ulong)left.Denominator, (ulong)right.Denominator);
        var leftScale = right.Denominator / gcd;
        var rightScale = left.Denominator / gcd;

        var numerator = checked((left.Numerator * leftScale) + (right.Numerator * rightScale));
        var denominator = checked(left.Denominator * leftScale);
        return new RationalBeat(numerator, denominator);
    }

    public static RationalBeat Subtract(RationalBeat left, RationalBeat right)
    {
        var gcd = (long)GreatestCommonDivisor((ulong)left.Denominator, (ulong)right.Denominator);
        var leftScale = right.Denominator / gcd;
        var rightScale = left.Denominator / gcd;

        var numerator = checked((left.Numerator * leftScale) - (right.Numerator * rightScale));
        var denominator = checked(left.Denominator * leftScale);
        return new RationalBeat(numerator, denominator);
    }

    public static RationalBeat Multiply(RationalBeat left, RationalBeat right)
    {
        if (left.Numerator == 0 || right.Numerator == 0)
        {
            return Zero;
        }

        var gcd1 = (long)GreatestCommonDivisor(AbsToUInt64(left.Numerator), (ulong)right.Denominator);
        var gcd2 = (long)GreatestCommonDivisor(AbsToUInt64(right.Numerator), (ulong)left.Denominator);

        var numerator = checked((left.Numerator / gcd1) * (right.Numerator / gcd2));
        var denominator = checked((left.Denominator / gcd2) * (right.Denominator / gcd1));
        return new RationalBeat(numerator, denominator);
    }

    public static RationalBeat Divide(RationalBeat left, long divisor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(divisor);

        if (left.Numerator == 0)
        {
            return Zero;
        }

        var gcd = (long)GreatestCommonDivisor(AbsToUInt64(left.Numerator), (ulong)divisor);
        var numerator = left.Numerator / gcd;
        var denominator = checked(left.Denominator * (divisor / gcd));
        return new RationalBeat(numerator, denominator);
    }

    public static RationalBeat Divide(RationalBeat left, RationalBeat right)
    {
        if (right.Numerator == 0)
        {
            throw new DivideByZeroException("Cannot divide a RationalBeat by zero.");
        }

        if (left.Numerator == 0)
        {
            return Zero;
        }

        var sign = right.Numerator < 0 ? -1L : 1L;
        var rightAbsNum = AbsToUInt64(right.Numerator);

        var gcd1 = (long)GreatestCommonDivisor(AbsToUInt64(left.Numerator), rightAbsNum);
        var gcd2 = (long)GreatestCommonDivisor((ulong)right.Denominator, (ulong)left.Denominator);

        var numerator = checked((left.Numerator / gcd1) * (right.Denominator / gcd2) * sign);
        var rightReduced = (long)(rightAbsNum / (ulong)gcd1);
        var denominator = checked((left.Denominator / gcd2) * rightReduced);
        return new RationalBeat(numerator, denominator);
    }

    public static RationalBeat operator +(RationalBeat left, RationalBeat right) => Add(left, right);

    public static RationalBeat operator -(RationalBeat left, RationalBeat right) => Subtract(left, right);

    public static RationalBeat operator *(RationalBeat left, RationalBeat right) => Multiply(left, right);

    public static RationalBeat operator /(RationalBeat left, long divisor) => Divide(left, divisor);

    public static RationalBeat operator /(RationalBeat left, RationalBeat right) => Divide(left, right);

    public static bool operator <(RationalBeat left, RationalBeat right) => left.CompareTo(right) < 0;

    public static bool operator <=(RationalBeat left, RationalBeat right) => left.CompareTo(right) <= 0;

    public static bool operator >(RationalBeat left, RationalBeat right) => left.CompareTo(right) > 0;

    public static bool operator >=(RationalBeat left, RationalBeat right) => left.CompareTo(right) >= 0;

    public override string ToString()
        => Denominator == 1
            ? Numerator.ToString(CultureInfo.InvariantCulture)
            : $"{Numerator.ToString(CultureInfo.InvariantCulture)}/{Denominator.ToString(CultureInfo.InvariantCulture)}";

    private static ulong AbsToUInt64(long value)
        => value < 0
            ? unchecked((ulong)(-(value + 1))) + 1UL
            : (ulong)value;

    private static ulong GreatestCommonDivisor(ulong a, ulong b)
    {
        while (b != 0)
        {
            var remainder = a % b;
            a = b;
            b = remainder;
        }

        return a == 0 ? 1UL : a;
    }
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
    double TempoBpm)
{
    public RationalBeat EndBeat => StartBeat + DurationBeats;
}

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

    public RationalBeat TotalDurationBeats
    {
        get
        {
            if (Events.IsEmpty)
            {
                return RationalBeat.Zero;
            }

            var maxEnd = RationalBeat.Zero;
            for (var i = 0; i < Events.Length; i++)
            {
                var end = Events[i].EndBeat;
                if (end > maxEnd)
                {
                    maxEnd = end;
                }
            }

            return maxEnd;
        }
    }

    /// <summary>
    /// Slices this compiled section timeline to begin at the earliest event belonging to
    /// <paramref name="sourceNodeId"/>, trimming prior events and recovering any sustained
    /// ison already active at that beat.
    /// </summary>
    public Result<PerformanceTimeline, Diagnostic> PlayFrom(InlineId sourceNodeId)
    {
        if (Events.IsEmpty)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackSourceNodeNotFound,
                $"No playable events were found for source node '{sourceNodeId.Value}'.",
                sourceNodeId.Value);
        }

        var found = false;
        var startBeat = RationalBeat.Zero;
        var fallbackTempo = 0.0;

        for (var i = 0; i < Events.Length; i++)
        {
            var ev = Events[i];
            if (ev.SourceNodeId != sourceNodeId)
            {
                continue;
            }

            if (!found || ev.StartBeat < startBeat)
            {
                startBeat = ev.StartBeat;
                fallbackTempo = ev.TempoBpm;
                found = true;
            }
        }

        if (!found)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackSourceNodeNotFound,
                $"No playable events were found for source node '{sourceNodeId.Value}'.",
                sourceNodeId.Value);
        }

        // Order events deterministically before locating effective tempo and active sustained ison.
        var ordered = new List<IndexedTimelineEvent>(Events.Length);
        for (var i = 0; i < Events.Length; i++)
        {
            ordered.Add(new IndexedTimelineEvent(Events[i], i));
        }

        ordered.Sort(static (left, right) =>
        {
            var beatCmp = left.Event.StartBeat.CompareTo(right.Event.StartBeat);
            if (beatCmp != 0)
            {
                return beatCmp;
            }

            var indexCmp = left.Event.EventIndex.CompareTo(right.Event.EventIndex);
            if (indexCmp != 0)
            {
                return indexCmp;
            }

            return left.OriginalIndex.CompareTo(right.OriginalIndex);
        });

        var effectiveTempoAtStart = fallbackTempo;
        var hasTempoAtOrBeforeStart = false;
        var hasIsonAtStartBeat = false;
        IndexedTimelineEvent? carriedIson = null;

        for (var i = 0; i < ordered.Count; i++)
        {
            var entry = ordered[i];
            var ev = entry.Event;

            if (ev.StartBeat <= startBeat)
            {
                effectiveTempoAtStart = ev.TempoBpm;
                hasTempoAtOrBeforeStart = true;
            }

            if (ev.Voice == PerformanceVoice.Ison)
            {
                if (ev.StartBeat == startBeat)
                {
                    hasIsonAtStartBeat = true;
                }
                else if (ev.StartBeat < startBeat && ev.EndBeat > startBeat)
                {
                    carriedIson = entry;
                }
            }
        }

        if (!hasTempoAtOrBeforeStart)
        {
            effectiveTempoAtStart = fallbackTempo;
        }

        var kept = new List<IndexedTimelineEvent>(ordered.Count);

        if (!hasIsonAtStartBeat && carriedIson is { } activeIson)
        {
            var trimmedIson = activeIson.Event with
            {
                StartBeat = RationalBeat.Zero,
                DurationBeats = activeIson.Event.EndBeat - startBeat,
                TempoBpm = effectiveTempoAtStart,
            };
            kept.Add(new IndexedTimelineEvent(trimmedIson, activeIson.OriginalIndex));
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            var entry = ordered[i];
            if (entry.Event.StartBeat < startBeat)
            {
                continue;
            }

            var shifted = entry.Event with
            {
                StartBeat = entry.Event.StartBeat - startBeat,
            };
            kept.Add(new IndexedTimelineEvent(shifted, entry.OriginalIndex));
        }

        kept.Sort(static (left, right) =>
        {
            var beatCmp = left.Event.StartBeat.CompareTo(right.Event.StartBeat);
            if (beatCmp != 0)
            {
                return beatCmp;
            }

            var voiceCmp = left.Event.Voice.CompareTo(right.Event.Voice);
            if (voiceCmp != 0)
            {
                return voiceCmp;
            }

            var indexCmp = left.Event.EventIndex.CompareTo(right.Event.EventIndex);
            if (indexCmp != 0)
            {
                return indexCmp;
            }

            return left.OriginalIndex.CompareTo(right.OriginalIndex);
        });

        var reindexed = ImmutableArray.CreateBuilder<PerformanceEvent>(kept.Count);
        for (var i = 0; i < kept.Count; i++)
        {
            reindexed.Add(kept[i].Event with { EventIndex = i });
        }

        return Result.Ok(new PerformanceTimeline(
            Revision,
            MusicSectionId,
            reindexed.MoveToImmutable(),
            Diagnostics));
    }

    public bool Equals(PerformanceTimeline? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Revision == other.Revision
            && MusicSectionId == other.MusicSectionId
            && SequenceEqual(Events, other.Events)
            && SequenceEqual(Diagnostics, other.Diagnostics);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Revision);
        hash.Add(MusicSectionId);
        AddArrayHash(ref hash, Events);
        AddArrayHash(ref hash, Diagnostics);
        return hash.ToHashCode();
    }

    private static bool SequenceEqual<T>(ImmutableArray<T> left, ImmutableArray<T> right)
    {
        var normLeft = left.IsDefault ? ImmutableArray<T>.Empty : left;
        var normRight = right.IsDefault ? ImmutableArray<T>.Empty : right;

        if (normLeft.Length != normRight.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < normLeft.Length; i++)
        {
            if (!comparer.Equals(normLeft[i], normRight[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static void AddArrayHash<T>(ref HashCode hash, ImmutableArray<T> array)
    {
        var norm = array.IsDefault ? ImmutableArray<T>.Empty : array;
        hash.Add(norm.Length);

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < norm.Length; i++)
        {
            var item = norm[i];
            hash.Add(item is null ? 0 : comparer.GetHashCode(item));
        }
    }

    private readonly record struct IndexedTimelineEvent(PerformanceEvent Event, int OriginalIndex);
}
