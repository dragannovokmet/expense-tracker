using ExpenseTracker.Core.Text;

namespace ExpenseTracker.UnitTests.Text;

public sealed class TextNormalizerTests
{
    // TC-EXP-048, equivalence partitioning: a search term finds a text when its normalized
    // form is part of the normalized text.
    [Theory]
    [InlineData("Čišćenje", "cisc")]
    [InlineData("Čišćenje", "čišć")]
    [InlineData("Čišćenje", "CISC")]
    [InlineData("Đurđevak", "durdevak")]
    [InlineData("Đurđevak", "djurdjevak")]
    [InlineData("Djurdjevak", "đurđ")]
    public void Search_term_matches_without_case_and_diacritics(string text, string term)
    {
        Assert.Contains(TextNormalizer.Normalize(term), TextNormalizer.Normalize(text), StringComparison.Ordinal);
    }

    // TC-EXP-048, negative control.
    [Theory]
    [InlineData("cisc")]
    [InlineData("čišć")]
    [InlineData("durdevak")]
    [InlineData("đurđ")]
    public void Search_term_does_not_match_an_unrelated_text(string term)
    {
        Assert.DoesNotContain(TextNormalizer.Normalize(term), TextNormalizer.Normalize("Konzum"), StringComparison.Ordinal);
    }

    // TC-CAT-006, US-CAT-02/AC2.
    [Theory]
    [InlineData("Đurđevak", "Djurdjevak")]
    [InlineData("Đurđevak", "Durdevak")]
    [InlineData("Žuća š", "zuca s")]
    [InlineData("Café", "cafe")]
    [InlineData("Čaj", "Čaj")]
    public void Texts_that_differ_only_in_diacritics_are_equal(string first, string second)
    {
        Assert.Equal(TextNormalizer.Normalize(first), TextNormalizer.Normalize(second));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Blank_text_becomes_empty(string text)
    {
        Assert.Equal(string.Empty, TextNormalizer.Normalize(text));
    }

    // TC-EXP-048 notes: a real "dj" in a word matches "d" too. A known and accepted side effect.
    [Theory]
    [InlineData("Djelo", "delo")]
    [InlineData("DJELO", "đelo")]
    public void Dj_in_a_word_matches_d(string text, string term)
    {
        Assert.Equal(TextNormalizer.Normalize(term), TextNormalizer.Normalize(text));
    }

    // Only surrounding spaces are removed; spaces inside a text are part of it.
    [Fact]
    public void Spaces_inside_a_text_are_kept()
    {
        Assert.Equal("a  b", TextNormalizer.Normalize("  a  b  "));
    }
}
