using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class SearchPatternTests
{
    // TC-EXP-049: the characters that mean something in SQL LIKE are escaped with a backslash,
    // so they are searched as text. The expected patterns are written by hand.
    [Theory]
    [InlineData("bingo", "%bingo%")]
    [InlineData("50%", "%50\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    [InlineData("[a]", "%\\[a]%")]
    [InlineData("O'Brien", "%o'brien%")]
    [InlineData("a\\b", "%a\\\\b%")]
    public void Special_characters_are_escaped(string term, string pattern)
    {
        Assert.Equal(pattern, SearchPattern.ToLikePattern(term));
    }

    // TC-EXP-048: the term is normalized like the stored text.
    [Theory]
    [InlineData("CISC", "%cisc%")]
    [InlineData("čišć", "%cisc%")]
    [InlineData("Djurdjevak", "%durdevak%")]
    [InlineData("đurđ", "%durd%")]
    public void The_term_is_normalized(string term, string pattern)
    {
        Assert.Equal(pattern, SearchPattern.ToLikePattern(term));
    }

    [Fact]
    public void Search_text_joins_the_normalized_merchant_description_and_note()
    {
        Assert.Equal("konzum\nciscenje\nbingo", SearchPattern.BuildSearchText("Konzum", "Čišćenje", "BINGO"));
    }

    // A term cannot match across two fields: "ab" + "cd" is not "bc".
    [Fact]
    public void Fields_are_separated_so_a_term_never_matches_across_two_of_them()
    {
        Assert.DoesNotContain("bc", SearchPattern.BuildSearchText("ab", "cd", null));
    }

    // A line break typed into a field must not look like the separator: merchant "xa" and description
    // "bz" must not be found by the term "a" + line break + "b".
    [Fact]
    public void A_line_break_in_a_field_or_a_term_never_matches_across_two_fields()
    {
        var text = SearchPattern.BuildSearchText("xa", "bz", null);

        Assert.Equal("xa\nbz\n", text);
        Assert.Equal("%a b%", SearchPattern.ToLikePattern("a\nb"));
        Assert.DoesNotContain("a b", text);
        Assert.Equal("a b\n\n", SearchPattern.BuildSearchText("a\r\nb", null, null));
    }

    [Fact]
    public void Missing_fields_are_empty()
    {
        Assert.Equal("\n\n", SearchPattern.BuildSearchText(null, null, null));
    }
}
