using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class ExpenseTextRulesTests
{
    // Copied from US-EXP-01/AC12 and AC22, AC23.
    private const string MerchantTooLong = "Merchant can have at most 100 characters.";
    private const string DescriptionTooLong = "Description can have at most 100 characters.";
    private const string NoteTooLong = "Note can have at most 1000 characters.";

    // TC-EXP-012, boundary values: 100 and 101 with a local letter as the last accepted character.
    [Fact]
    public void Merchant_and_description_accept_100_characters_and_reject_101()
    {
        var at100 = new string('a', 99) + "č";
        var at101 = at100 + "a";

        Assert.Null(ExpenseTextRules.ValidateMerchant(at100));
        Assert.Equal(MerchantTooLong, ExpenseTextRules.ValidateMerchant(at101));
        Assert.Null(ExpenseTextRules.ValidateDescription(at100));
        Assert.Equal(DescriptionTooLong, ExpenseTextRules.ValidateDescription(at101));
    }

    [Fact]
    public void Note_accepts_1000_characters_and_rejects_1001()
    {
        Assert.Null(ExpenseTextRules.ValidateNote(new string('n', 1000)));
        Assert.Equal(NoteTooLong, ExpenseTextRules.ValidateNote(new string('n', 1001)));
    }

    // Spaces around the text are not counted: they are removed before saving.
    [Fact]
    public void Spaces_around_the_text_do_not_count()
    {
        Assert.Null(ExpenseTextRules.ValidateMerchant("  " + new string('a', 100) + "  "));
    }

    // TC-EXP-012: a text of spaces only is stored as empty.
    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData(null)]
    public void A_blank_text_is_empty(string? text)
    {
        Assert.Equal(string.Empty, ExpenseTextRules.Clean(text));
        Assert.Null(ExpenseTextRules.ValidateMerchant(text));
    }

    // TC-EXP-012: unlike names of categories and accounts, merchant and description may contain any characters.
    [Fact]
    public void Merchant_and_description_may_contain_line_breaks_and_tabs()
    {
        Assert.Null(ExpenseTextRules.ValidateMerchant("Kon\nzum\t1"));
        Assert.Null(ExpenseTextRules.ValidateDescription("a\r\nb"));
    }

    // TC-EXP-003: line breaks inside a note are kept.
    [Fact]
    public void Line_breaks_inside_a_note_are_kept()
    {
        Assert.Equal("a\nb", ExpenseTextRules.Clean("  a\nb \n"));
    }

    // TC-EXP-020.
    [Fact]
    public void Required_message_names_the_field()
    {
        Assert.Equal("Payment method is required.", ExpenseTextRules.RequiredMessage("Payment method"));
    }
}
