using System.Globalization;
using System.Text;

namespace ByzWrite.Core.Contracts;

public enum LyricNormalizationMode
{
    PrimaryAccentsPreserving = 0,
    DiagnosticDiacriticFolded = 1,
}

/// <summary>
/// Canonical accents-preserving Romanian and polytonic Greek lyric normalization policy for recognition
/// ground truth and evaluation. Primary comparisons never strip diacritics, accents, breathings, or case.
/// </summary>
public static class RecognitionTextNormalizer
{
    public const string PolicyVersion = "1.0.0";

    public static string Normalize(
        string? text,
        LyricNormalizationMode mode = LyricNormalizationMode.PrimaryAccentsPreserving)
        => mode switch
        {
            LyricNormalizationMode.PrimaryAccentsPreserving => NormalizePrimary(text),
            LyricNormalizationMode.DiagnosticDiacriticFolded => NormalizeDiagnosticFolded(text),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown lyric normalization mode."),
        };

    /// <summary>
    /// Normalizes text while strictly preserving Romanian diacritics (ă â î ș ț Ă Â Î Ș Ț),
    /// Greek monotonic and polytonic accents/breathings/perispomeni/varia/iota subscripts,
    /// letter case, and syllable hyphens.
    /// </summary>
    public static string NormalizePrimary(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        // Strip invisible format characters before NFC composition so combining marks stay attached.
        var stripped = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '\u00AD' or '\u200B' or '\u200C' or '\u200D' or '\uFEFF')
            {
                continue;
            }

            stripped.Append(ch);
        }

        var composed = stripped.ToString().Normalize(NormalizationForm.FormC);

        // Canonicalize legacy Romanian cedillas to comma-below, hyphen variants to ASCII '-',
        // and collapse NBSP/whitespace runs to single ASCII spaces.
        var result = new StringBuilder(composed.Length);
        var pendingSpace = false;

        foreach (var ch in composed)
        {
            if (ch == '\u00A0' || char.IsWhiteSpace(ch))
            {
                if (result.Length > 0)
                {
                    pendingSpace = true;
                }

                continue;
            }

            if (pendingSpace)
            {
                result.Append(' ');
                pendingSpace = false;
            }

            var mapped = ch switch
            {
                '\u015F' => '\u0219', // ş -> ș
                '\u015E' => '\u0218', // Ş -> Ș
                '\u0163' => '\u021B', // ţ -> ț
                '\u0162' => '\u021A', // Ţ -> Ț
                '\u2010' => '-',      // hyphen
                '\u2011' => '-',      // non-breaking hyphen
                _ => ch,
            };

            result.Append(mapped);
        }

        return result.ToString();
    }

    /// <summary>
    /// Diagnostic-only folding for secondary error breakdown (never used as primary accuracy metric).
    /// </summary>
    public static string NormalizeDiagnosticFolded(string? text)
    {
        var primary = NormalizePrimary(text);
        if (primary.Length == 0)
        {
            return string.Empty;
        }

        var decomposed = primary.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sb.Append(ch);
        }

        var recomposed = sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .ToLower(CultureInfo.InvariantCulture)
            .Replace('ς', 'σ');

        return recomposed;
    }

    public static bool IsPrimaryNormalized(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Equals(text, NormalizePrimary(text), StringComparison.Ordinal);
    }

    public static bool ArePrimaryEquivalent(string? left, string? right)
        => string.Equals(NormalizePrimary(left), NormalizePrimary(right), StringComparison.Ordinal);

    public static bool DiffersOnlyByDiacriticsOrCase(string? left, string? right)
        => !ArePrimaryEquivalent(left, right)
           && string.Equals(NormalizeDiagnosticFolded(left), NormalizeDiagnosticFolded(right), StringComparison.Ordinal);
}
