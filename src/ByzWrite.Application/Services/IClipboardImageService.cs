using System.Collections.Immutable;
using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Immutable image payload read from the operating system clipboard.
/// </summary>
public sealed record ClipboardImageData
{
    public ClipboardImageData(
        ImmutableArray<byte> bytes,
        string suggestedFileName,
        string? sourceFilePath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedFileName);

        var normalizedBytes = bytes.IsDefault ? ImmutableArray<byte>.Empty : bytes;
        if (normalizedBytes.IsEmpty)
        {
            throw new ArgumentException("Clipboard image bytes cannot be empty.", nameof(bytes));
        }

        Bytes = normalizedBytes;
        SuggestedFileName = suggestedFileName.Trim();
        SourceFilePath = string.IsNullOrWhiteSpace(sourceFilePath) ? null : sourceFilePath.Trim();
    }

    public ImmutableArray<byte> Bytes { get; init; }

    public string SuggestedFileName { get; init; }

    public string? SourceFilePath { get; init; }

    public bool Equals(ClipboardImageData? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(SuggestedFileName, other.SuggestedFileName, StringComparison.Ordinal)
            && string.Equals(SourceFilePath, other.SourceFilePath, StringComparison.Ordinal)
            && Bytes.AsSpan().SequenceEqual(other.Bytes.AsSpan());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SuggestedFileName, StringComparer.Ordinal);
        hash.Add(SourceFilePath, StringComparer.Ordinal);
        hash.AddBytes(Bytes.AsSpan());
        return hash.ToHashCode();
    }
}

/// <summary>
/// Reads image snippets or copied PNG/JPEG files from the system clipboard.
/// </summary>
public interface IClipboardImageService
{
    Task<Result<ClipboardImageData, Diagnostic>> TryReadImageAsync(
        CancellationToken cancellationToken = default);
}
