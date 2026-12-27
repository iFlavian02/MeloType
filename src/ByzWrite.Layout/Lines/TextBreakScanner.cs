using System.Collections.Immutable;
using System.Globalization;

namespace ByzWrite.Layout.Lines;

internal readonly record struct TextBreakSegment(
    int Utf16Start,
    int Utf16Length,
    int GraphemeStart,
    int GraphemeLength,
    int TrimmedUtf16Length,
    int TrimmedGraphemeLength,
    bool IsWhitespaceOnly);

/// <summary>
/// Splits a <see cref="string"/> into deterministic atomic segments at permitted line-break
/// boundaries without ever splitting inside a grapheme cluster, word, or non-breaking sequence.
/// </summary>
internal static class TextBreakScanner
{
    public static ImmutableArray<TextBreakSegment> Segment(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return ImmutableArray<TextBreakSegment>.Empty;
        }

        var graphemes = CollectGraphemes(text);
        if (graphemes.Count == 0)
        {
            return ImmutableArray<TextBreakSegment>.Empty;
        }

        var segments = ImmutableArray.CreateBuilder<TextBreakSegment>();
        var i = 0;

        while (i < graphemes.Count)
        {
            if (IsBreakableWhitespace(graphemes[i].Text))
            {
                var wsStart = i;
                while (i < graphemes.Count && IsBreakableWhitespace(graphemes[i].Text))
                {
                    i++;
                }

                var startUtf16 = graphemes[wsStart].Utf16Start;
                var last = graphemes[i - 1];
                var endUtf16 = last.Utf16Start + last.Utf16Length;

                segments.Add(new TextBreakSegment(
                    Utf16Start: startUtf16,
                    Utf16Length: endUtf16 - startUtf16,
                    GraphemeStart: wsStart,
                    GraphemeLength: i - wsStart,
                    TrimmedUtf16Length: 0,
                    TrimmedGraphemeLength: 0,
                    IsWhitespaceOnly: true));
                continue;
            }

            var segStart = i;
            while (i < graphemes.Count && !IsBreakableWhitespace(graphemes[i].Text))
            {
                if (IsBreakableAfterPunctuation(graphemes[i].Text) &&
                    CanBreakAfter(graphemes, segStart, i))
                {
                    i++;
                    break;
                }

                i++;
            }

            var trimmedEnd = i;
            while (i < graphemes.Count && IsBreakableWhitespace(graphemes[i].Text))
            {
                i++;
            }

            var segStartUtf16 = graphemes[segStart].Utf16Start;
            var trimmedLast = graphemes[trimmedEnd - 1];
            var trimmedEndUtf16 = trimmedLast.Utf16Start + trimmedLast.Utf16Length;
            var fullLast = graphemes[i - 1];
            var fullEndUtf16 = fullLast.Utf16Start + fullLast.Utf16Length;

            segments.Add(new TextBreakSegment(
                Utf16Start: segStartUtf16,
                Utf16Length: fullEndUtf16 - segStartUtf16,
                GraphemeStart: segStart,
                GraphemeLength: i - segStart,
                TrimmedUtf16Length: trimmedEndUtf16 - segStartUtf16,
                TrimmedGraphemeLength: trimmedEnd - segStart,
                IsWhitespaceOnly: false));
        }

        return segments.ToImmutable();
    }

    private static List<GraphemeInfo> CollectGraphemes(string text)
    {
        var list = new List<GraphemeInfo>();
        var enumerator = StringInfo.GetTextElementEnumerator(text);

        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            list.Add(new GraphemeInfo(enumerator.ElementIndex, element.Length, element));
        }

        return list;
    }

    private static bool CanBreakAfter(List<GraphemeInfo> graphemes, int segStart, int index)
    {
        if (index + 1 >= graphemes.Count)
        {
            return false;
        }

        var nextText = graphemes[index + 1].Text;
        if (IsBreakableWhitespace(nextText) ||
            IsNonBreakingSpace(nextText) ||
            IsClosingPunctuation(nextText))
        {
            return false;
        }

        var currentText = graphemes[index].Text;
        if (currentText.Length == 1 && currentText[0] is '-' or '/')
        {
            return index > segStart;
        }

        return true;
    }

    private static bool IsNonBreakingSpace(string grapheme)
        => grapheme.Length == 1 && grapheme[0] is '\u00A0' or '\u202F' or '\u2007' or '\u2060' or '\uFEFF';

    internal static bool IsBreakableWhitespace(string grapheme)
        => grapheme.Length == 1 && char.IsWhiteSpace(grapheme[0]) && !IsNonBreakingSpace(grapheme);

    private static bool IsBreakableAfterPunctuation(string grapheme)
        => grapheme.Length == 1 && grapheme[0] is '-' or '\u00AD' or '\u2013' or '\u2014' or '/' or '\u200B';

    private static bool IsClosingPunctuation(string grapheme)
        => grapheme.Length == 1 && grapheme[0] is ')' or ']' or '}' or '.' or ',' or ';' or ':' or '!' or '?' or '»' or '”' or '’' or '"' or '\'';

    private readonly record struct GraphemeInfo(int Utf16Start, int Utf16Length, string Text);
}
