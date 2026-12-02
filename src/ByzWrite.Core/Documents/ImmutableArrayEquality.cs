using System.Collections.Immutable;

namespace ByzWrite.Core.Documents;

/// <summary>
/// Provides structural equality and hash code helpers for <see cref="ImmutableArray{T}"/> fields in immutable records.
/// </summary>
internal static class ImmutableArrayEquality
{
    public static ImmutableArray<T> Normalize<T>(ImmutableArray<T> array)
        => array.IsDefault ? ImmutableArray<T>.Empty : array;

    public static bool SequenceEqual<T>(ImmutableArray<T> left, ImmutableArray<T> right)
    {
        var normalizedLeft = Normalize(left);
        var normalizedRight = Normalize(right);

        if (normalizedLeft.Length != normalizedRight.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < normalizedLeft.Length; i++)
        {
            if (!comparer.Equals(normalizedLeft[i], normalizedRight[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static int GetHashCode<T>(ImmutableArray<T> array)
    {
        var normalized = Normalize(array);
        var hash = new HashCode();
        hash.Add(normalized.Length);

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < normalized.Length; i++)
        {
            var item = normalized[i];
            hash.Add(item is null ? 0 : comparer.GetHashCode(item));
        }

        return hash.ToHashCode();
    }
}
