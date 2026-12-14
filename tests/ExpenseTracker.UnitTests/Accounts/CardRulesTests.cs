using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

public sealed class CardRulesTests
{
    // Copied from US-ACC-03/AC2 and AC9.
    private const string NameRequiredMessage = "Card name is required.";
    private const string NameTooLongMessage = "Card name can have at most 50 characters.";
    private const string LastDigitsMessage = "Enter the last 4 digits of the card.";

    // TC-ACC-036, equivalence partitioning: valid values.
    [Theory]
    [InlineData("4821")]
    [InlineData("0000")]
    [InlineData("0042")]
    [InlineData(" 4821 ")]
    public void Four_digits_are_accepted(string digits)
    {
        Assert.Null(CardRules.ValidateLastDigits(digits));
    }

    // TC-ACC-036 and TC-ACC-037, boundary values (3 and 5) and invalid characters.
    [Theory]
    [InlineData("482")]
    [InlineData("48210")]
    [InlineData("48a1")]
    [InlineData("48 21")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("4111111111111111")]
    [InlineData("4111 1111 1111 1111")]
    public void Anything_but_four_digits_is_rejected(string? digits)
    {
        Assert.Equal(LastDigitsMessage, CardRules.ValidateLastDigits(digits));
    }

    // TC-ACC-041, boundary value analysis (1 and 50).
    [Theory]
    [InlineData("a")]
    [InlineData("12345678901234567890123456789012345678901234567890")]
    [InlineData("Shop & Fun Sparkasse")]
    public void Card_name_within_the_limits_is_accepted(string name)
    {
        Assert.Null(CardRules.ValidateName(name));
    }

    // TC-ACC-041.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_card_name_is_rejected(string? name)
    {
        Assert.Equal(NameRequiredMessage, CardRules.ValidateName(name));
    }

    // TC-ACC-041, boundary value analysis: surrounding spaces are not counted.
    [Fact]
    public void Spaces_around_a_name_of_50_characters_are_not_counted()
    {
        Assert.Null(CardRules.ValidateName("  " + new string('a', 50) + "  "));
    }

    [Fact]
    public void Name_of_51_characters_with_surrounding_spaces_is_rejected()
    {
        Assert.Equal(NameTooLongMessage, CardRules.ValidateName("  " + new string('a', 51) + "  "));
    }

    // TC-ACC-041, boundary value analysis: 51.
    [Fact]
    public void Card_name_of_51_characters_is_rejected()
    {
        Assert.Equal(NameTooLongMessage, CardRules.ValidateName(new string('a', 51)));
    }

    // TC-ACC-082: a card name is one line of text.
    [Theory]
    [InlineData("Visa\nDebit")]
    [InlineData("Visa\tDebit")]
    public void Card_name_with_a_line_break_or_tab_inside_is_rejected(string name)
    {
        Assert.Equal("Card name cannot contain line breaks or tabs.", CardRules.ValidateName(name));
    }

    // TC-ACC-082: a card name is visible text.
    [Fact]
    public void Card_name_with_an_invisible_character_is_rejected()
    {
        Assert.Equal("Card name cannot contain invisible characters.", CardRules.ValidateName("Visa\u200BDebit"));
    }
}
