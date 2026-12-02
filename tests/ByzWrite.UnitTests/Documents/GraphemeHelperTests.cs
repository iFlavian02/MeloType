using ByzWrite.Core.Documents;
using Xunit;

namespace ByzWrite.UnitTests.Documents;

public sealed class GraphemeHelperTests
{
    [Fact]
    public void Polytonic_greek_with_combining_marks_counts_and_removes_whole_grapheme_clusters()
    {
        // "α" + combining smooth breathing (U+0313) + combining acute (U+0301) + "ω"
        const string text = "α\u0313\u0301ω";

        Assert.Equal(4, text.Length);
        Assert.Equal(2, GraphemeHelper.GetGraphemeLength(text));

        var afterRemoveFirst = GraphemeHelper.RemoveGraphemes(text, 0, 1);
        Assert.Equal("ω", afterRemoveFirst);

        var inserted = GraphemeHelper.InsertAtGrapheme(text, 1, "β");
        Assert.Equal("α\u0313\u0301βω", inserted);
    }

    [Fact]
    public void Romanian_combining_diacritics_split_cleanly_on_grapheme_boundaries()
    {
        const string text = "s\u0327i";
        Assert.Equal(2, GraphemeHelper.GetGraphemeLength(text));

        var (left, right) = GraphemeHelper.SplitAtGrapheme(text, 1);
        Assert.Equal("s\u0327", left);
        Assert.Equal("i", right);
    }
}
