using System.Text.RegularExpressions;

namespace ByzWrite.Application.Logging;

/// <summary>
/// Redacts secrets, API keys, and tokens from diagnostic and log strings.
/// </summary>
public static partial class LogSanitizer
{
    private const string RedactedPlaceholder = "[REDACTED]";

    [GeneratedRegex(@"sk-[A-Za-z0-9_-]{8,}", RegexOptions.Compiled)]
    private static partial Regex OpenAiKeyRegex();

    [GeneratedRegex(@"AIza[A-Za-z0-9_-]{12,}", RegexOptions.Compiled)]
    private static partial Regex GoogleApiKeyRegex();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex BearerTokenRegex();

    [GeneratedRegex(@"(api[_-]?key|token|secret|password)\s*[:=]\s*\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex KeyValueSecretRegex();

    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var result = OpenAiKeyRegex().Replace(value, RedactedPlaceholder);
        result = GoogleApiKeyRegex().Replace(result, RedactedPlaceholder);
        result = BearerTokenRegex().Replace(result, $"Bearer {RedactedPlaceholder}");
        result = KeyValueSecretRegex().Replace(result, match =>
        {
            var keyPart = match.Groups[1].Value;
            return $"{keyPart}={RedactedPlaceholder}";
        });

        return result;
    }
}
