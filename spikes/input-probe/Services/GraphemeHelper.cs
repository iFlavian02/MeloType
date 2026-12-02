using System.Globalization;
using System.Text;

namespace ByzWrite.Spikes.InputProbe.Services;

public static class GraphemeHelper
{
    public static IReadOnlyList<string> SplitGraphemes(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        int[] boundaries = StringInfo.ParseCombiningCharacters(text);
        var result = new List<string>(boundaries.Length);
        for (int i = 0; i < boundaries.Length; i++)
        {
            int start = boundaries[i];
            int length = i + 1 < boundaries.Length ? boundaries[i + 1] - start : text.Length - start;
            result.Add(text.Substring(start, length));
        }

        return result;
    }

    public static string RemoveLastGrapheme(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        int[] boundaries = StringInfo.ParseCombiningCharacters(text);
        if (boundaries.Length <= 1)
        {
            return string.Empty;
        }

        int lastStart = boundaries[^1];
        return text[..lastStart];
    }

    public static string FormatCodepoints(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (Rune rune in text.EnumerateRunes())
        {
            if (sb.Length > 0)
            {
                sb.Append(' ');
            }
            sb.Append($"U+{rune.Value:X4}");
        }

        return sb.ToString();
    }
}
