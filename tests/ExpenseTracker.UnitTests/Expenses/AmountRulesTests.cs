using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class AmountRulesTests
{
    // Copied from US-EXP-01/AC4, AC7, AC8, AC18 and AC21.
    private const string Required = "Amount is required.";
    private const string NotValid = "Amount is not a valid number.";
    private const string TooManyDecimals = "Amount can have at most 2 decimals.";
    private const string NotPositive = "Amount must be greater than 0.";
    private const string TooLarge = "Amount can be at most 999,999.99.";

    // TC-EXP-004, boundary value analysis, text from the form.
    [Theory]
    [InlineData("0.01", "0.01")]
    [InlineData("999999.99", "999999.99")]
    [InlineData("35.58", "35.58")]
    public void Amount_inside_the_limits_is_accepted_and_kept_exactly(string text, string expected)
    {
        var result = AmountRules.Parse(text);

        Assert.Null(result.Error);
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result.Amount);
    }

    // TC-EXP-004.
    [Theory]
    [InlineData("-5", NotPositive)]
    [InlineData("-0.01", NotPositive)]
    [InlineData("0", NotPositive)]
    [InlineData("0.00", NotPositive)]
    [InlineData("1000000.00", TooLarge)]
    [InlineData("1000000", TooLarge)]
    [InlineData("999999.991", TooManyDecimals)]
    public void Amount_outside_the_limits_is_rejected_with_its_message(string text, string message)
    {
        var result = AmountRules.Parse(text);

        Assert.Equal(message, result.Error);
        Assert.Null(result.Amount);
    }

    // TC-EXP-004, the number received through the API.
    [Theory]
    [InlineData("0.01")]
    [InlineData("999999.99")]
    public void Api_amount_at_the_limits_is_accepted(string value)
    {
        Assert.Null(AmountRules.Validate(Number(value)));
    }

    [Theory]
    [InlineData("0", NotPositive)]
    [InlineData("-0.01", NotPositive)]
    [InlineData("1000000.00", TooLarge)]
    public void Api_amount_outside_the_limits_is_rejected(string value, string message)
    {
        Assert.Equal(message, AmountRules.Validate(Number(value)));
    }

    private static decimal Number(string text) =>
        decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    // TC-EXP-005: never rounded, whichever way it would round; a trailing zero is not a decimal.
    [Theory]
    [InlineData("10.555")]
    [InlineData("10.554")]
    [InlineData("10.556")]
    [InlineData("0.001")]
    public void A_third_decimal_is_rejected_not_rounded(string text)
    {
        Assert.Equal(TooManyDecimals, AmountRules.Parse(text).Error);
        Assert.Equal(
            TooManyDecimals,
            AmountRules.Validate(decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)));
    }

    // TC-EXP-005 control: the number 35.580 received through the API has the value 35.58.
    // The text 35.580 typed in the form is different: it has three digits after the separator (AC18, TC-EXP-018).
    [Fact]
    public void A_trailing_zero_of_an_api_number_is_not_a_third_decimal()
    {
        Assert.Null(AmountRules.Validate(35.580m));
    }

    // TC-EXP-015, equivalence partitioning: separators and spaces.
    [Theory]
    [InlineData("35,58", "35.58")]
    [InlineData("35.58", "35.58")]
    [InlineData(" 35,58 ", "35.58")]
    [InlineData("35,5", "35.50")]
    [InlineData("35", "35.00")]
    [InlineData("1000", "1000.00")]
    public void Decimal_comma_and_point_are_both_accepted(string text, string expected)
    {
        var result = AmountRules.Parse(text);

        Assert.Null(result.Error);
        // The value is what counts (35.5 equals 35.50); the database column keeps two decimals.
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result.Amount);
    }

    // TC-EXP-018: a thousands separator is never misread.
    [Theory]
    [InlineData("1.234", TooManyDecimals)]
    [InlineData("1,234", TooManyDecimals)]
    [InlineData("1,000", TooManyDecimals)]
    [InlineData("1.000", TooManyDecimals)]
    [InlineData("35.580", TooManyDecimals)]
    [InlineData("1.234,56", NotValid)]
    [InlineData("1,234.56", NotValid)]
    [InlineData("1 234,56", NotValid)]
    [InlineData("1 000", NotValid)]
    public void A_thousands_separator_is_rejected_and_never_misread(string text, string message)
    {
        var result = AmountRules.Parse(text);

        Assert.Equal(message, result.Error);
        Assert.Null(result.Amount);
    }

    // TC-EXP-019: text that is not an amount.
    [Theory]
    [InlineData("", Required)]
    [InlineData("   ", Required)]
    [InlineData(null, Required)]
    [InlineData("abc", NotValid)]
    [InlineData("35..5", NotValid)]
    [InlineData("35,5,1", NotValid)]
    [InlineData("1e3", NotValid)]
    [InlineData("+5", NotValid)]
    [InlineData("35 KM", NotValid)]
    [InlineData("٣٥", NotValid)]
    [InlineData(".5", NotValid)]
    [InlineData("35.", NotValid)]
    public void Text_that_is_not_an_amount_is_rejected(string? text, string message)
    {
        Assert.Equal(message, AmountRules.Parse(text).Error);
    }

    [Fact]
    public void A_number_too_big_for_any_amount_is_too_large()
    {
        Assert.Equal(TooLarge, AmountRules.Parse(new string('9', 40)).Error);
    }
}
