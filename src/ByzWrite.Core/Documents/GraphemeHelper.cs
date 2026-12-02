using System.Globalization;

namespace ByzWrite.Core.Documents;

/// <summary>
/// Provides deterministic grapheme-cluster indexing and slicing for Unicode text (including polytonic Greek and combining marks).
/// </summary>
public static class GraphemeHelper
{
    public static int GetGraphemeLength(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return 0;
        }

        return new StringInfo(text).LengthInTextElements;
    }

    public static int GraphemeToUtf16Index(string text, int graphemeIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(graphemeIndex);

        if (graphemeIndex == 0)
        {
            return 0;
        }

        var enumerator = StringInfo.GetTextElementEnumerator(text);
        var currentGrapheme = 0;
        while (enumerator.MoveNext())
        {
            if (currentGrapheme == graphemeIndex)
            {
                return enumerator.ElementIndex;
            }

            currentGrapheme++;
        }

        if (currentGrapheme == graphemeIndex)
        {
            return text.Length;
        }

        throw new ArgumentOutOfRangeException(
            nameof(graphemeIndex),
            graphemeIndex,
            $"Grapheme index {graphemeIndex} exceeds text grapheme length {currentGrapheme}.");
    }

    public static int Utf16ToGraphemeIndex(string text, int utf16Index)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (utf16Index < 0 || utf16Index > text.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(utf16Index));
        }

        if (utf16Index == 0)
        {
            return 0;
        }

        var enumerator = StringInfo.GetTextElementEnumerator(text);
        var graphemeIndex = 0;
        while (enumerator.MoveNext())
        {
            if (enumerator.ElementIndex >= utf16Index)
            {
                return graphemeIndex;
            }

            graphemeIndex++;
        }

        return graphemeIndex;
    }

    public static string SubstringByGraphemes(string text, int startGrapheme, int graphemeCount)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(startGrapheme);
        ArgumentOutOfRangeException.ThrowIfNegative(graphemeCount);

        var startUtf16 = GraphemeToUtf16Index(text, startGrapheme);
        var endUtf16 = GraphemeToUtf16Index(text, startGrapheme + graphemeCount);
        return text[startUtf16..endUtf16];
    }

    public static string InsertAtGrapheme(string text, int graphemeIndex, string insertText)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(insertText);

        var utf16Index = GraphemeToUtf16Index(text, graphemeIndex);
        return text.Insert(utf16Index, insertText);
    }

    public static string RemoveGraphemes(string text, int startGrapheme, int graphemeCount)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(startGrapheme);
        ArgumentOutOfRangeException.ThrowIfNegative(graphemeCount);

        if (graphemeCount == 0)
        {
            return text;
        }

        var startUtf16 = GraphemeToUtf16Index(text, startGrapheme);
        var endUtf16 = GraphemeToUtf16Index(text, startGrapheme + graphemeCount);
        return text.Remove(startUtf16, endUtf16 - startUtf16);
    }

    public static (string Left, string Right) SplitAtGrapheme(string text, int graphemeIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        var utf16Index = GraphemeToUtf16Index(text, graphemeIndex);
        return (text[..utf16Index], text[utf16Index..]);
    }
}
