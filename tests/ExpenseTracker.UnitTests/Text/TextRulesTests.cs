using ExpenseTracker.Core.Text;

namespace ExpenseTracker.UnitTests.Text;

/// <summary>The rules shared by all names (US-CAT-02/AC4 to AC6, AC11, AC12; TC-ACC-082).</summary>
public sealed class TextRulesTests
{
    private static readonly NameMessages Messages = new("required", "line break", "invisible", "too long");

    private static string? Validate(string? text, int maxLength = 30) =>
        TextRules.ValidateRequired(text, maxLength, Messages);

    // Boundary value analysis: the limit and one over it, without the surrounding spaces.
    [Theory]
    [InlineData("a", null)]
    [InlineData("abcde", null)]
    [InlineData("  abcde  ", null)]
    [InlineData("abcdef", "too long")]
    [InlineData("  abcdef  ", "too long")]
    public void Length_is_counted_without_surrounding_spaces(string text, string? expected)
    {
        Assert.Equal(expected, Validate(text, maxLength: 5));
    }

    // Boundary value analysis: an emoji counts as 2.
    [Fact]
    public void Emoji_counts_as_two_characters()
    {
        var fifteen = string.Concat(Enumerable.Repeat("\U0001F600", 15));

        Assert.Null(Validate(fifteen));
        Assert.Equal("too long", Validate(fifteen + "\U0001F600"));
    }

    [Theory]
    [InlineData("a\tb")]
    [InlineData("a\nb")]
    [InlineData("a\r\nb")]
    [InlineData("a\vb")]
    [InlineData("a\fb")]
    [InlineData("a\u0085b")]
    [InlineData("a\u2028b")]
    [InlineData("a\u2029b")]
    public void Line_break_or_tab_inside_is_rejected(string text)
    {
        Assert.Equal("line break", Validate(text));
    }

    [Theory]
    [InlineData("\tab\r\n")]
    [InlineData("\u2028ab\u2029")]
    [InlineData("\u00A0ab\u0085")]
    public void Spaces_tabs_and_line_breaks_around_are_accepted(string text)
    {
        Assert.Null(Validate(text));
    }

    // Control, zero width and soft hyphen characters, anywhere in the text.
    [Theory]
    [InlineData("a\u0000b")]
    [InlineData("\u0000ab")]
    [InlineData("ab\u0007")]
    [InlineData("Fu\u200Bel")]
    [InlineData("\u200BFuel")]
    [InlineData("Fuel\uFEFF")]
    [InlineData("Fu\u00ADel")]
    [InlineData("Fu\u202Eel")]
    [InlineData("Fu\u200Del")]
    [InlineData("Fuel\u200D")]
    [InlineData("a\U000E0067b")]
    public void Control_or_invisible_character_is_rejected(string text)
    {
        Assert.Equal("invisible", Validate(text));
    }

    [Theory]
    [InlineData("\u200B")]
    [InlineData(" \u200B\uFEFF ")]
    [InlineData("\u200D")]
    [InlineData("\u034F")]
    public void Text_of_only_invisible_characters_is_empty(string text)
    {
        Assert.Equal("required", Validate(text));
    }

    // Emoji built with a joiner or with tag characters are ordinary text.
    [Theory]
    [InlineData("\U0001F468\u200D\U0001F469\u200D\U0001F467")] // family
    [InlineData("\U0001F469\U0001F3FD\u200D\U0001F4BB")] // woman with a skin tone and a laptop
    [InlineData("\u2764\uFE0F\u200D\U0001F525")] // heart on fire
    [InlineData("\U0001F3F4\U000E0067\U000E0062\U000E0073\U000E0063\U000E0074\U000E007F")] // flag of Scotland
    [InlineData("\U0001F1E7\U0001F1E6")] // flag of Bosnia and Herzegovina, two regional indicators
    [InlineData("C\u030Caj")] // a letter followed by its mark
    public void Emoji_and_letters_with_marks_are_accepted(string text)
    {
        Assert.Null(Validate(text));
    }
}
