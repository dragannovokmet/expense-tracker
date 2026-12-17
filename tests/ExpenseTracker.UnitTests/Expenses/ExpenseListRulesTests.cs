using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class ExpenseListRulesTests
{
    // Copied from US-EXP-04/AC19.
    private const string PageSize = "Page size must be 20, 50 or 100.";
    private const string Page = "Page must be 1 or greater.";
    private const string Period = "The start of the period cannot be after its end.";
    private const string AmountRange = "The minimum amount cannot be greater than the maximum amount.";
    private const string SearchTooLong = "Search can have at most 100 characters.";

    // TC-EXP-062: the amount text of the filter follows the rules of the form (US-EXP-01/AC15, AC18), equivalence partitioning.
    // 1,000 is rejected and never read as 1 or as 1000. The filter may be 0 and empty means no limit.
    [Theory]
    [InlineData("10", "10")]
    [InlineData("10,5", "10.5")]
    [InlineData("10.55", "10.55")]
    [InlineData(" 10,55 ", "10.55")]
    [InlineData("0", "0")]
    [InlineData("9999999", "9999999")]
    public void A_filter_amount_accepts_a_decimal_comma_or_point(string text, string expected)
    {
        var result = ExpenseListRules.ParseAmountFilter(text);

        Assert.Null(result.Error);
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void An_empty_filter_amount_means_no_limit(string? text)
    {
        var result = ExpenseListRules.ParseAmountFilter(text);

        Assert.Null(result.Error);
        Assert.Null(result.Amount);
    }

    [Theory]
    [InlineData("1,000", "Amount can have at most 2 decimals.")]
    [InlineData("1.000", "Amount can have at most 2 decimals.")]
    [InlineData("10.555", "Amount can have at most 2 decimals.")]
    [InlineData("1.234,56", "Amount is not a valid number.")]
    [InlineData("1 000", "Amount is not a valid number.")]
    [InlineData("abc", "Amount is not a valid number.")]
    [InlineData("-5", "Amount is not a valid number.")]
    [InlineData("1e3", "Amount is not a valid number.")]
    [InlineData(".5", "Amount is not a valid number.")]
    [InlineData("٣٥", "Amount is not a valid number.")]
    public void A_filter_amount_that_could_be_misread_is_rejected(string text, string message)
    {
        var result = ExpenseListRules.ParseAmountFilter(text);

        Assert.Equal(message, result.Error);
        Assert.Null(result.Amount);
    }

    // TC-EXP-042, equivalence partitioning and boundaries around the allowed sizes.
    [Theory]
    [InlineData(20, null)]
    [InlineData(50, null)]
    [InlineData(100, null)]
    [InlineData(10, PageSize)]
    [InlineData(0, PageSize)]
    [InlineData(19, PageSize)]
    [InlineData(21, PageSize)]
    [InlineData(101, PageSize)]
    [InlineData(-1, PageSize)]
    public void Page_size_is_20_50_or_100(int size, string? error)
    {
        Assert.Equal(error, ExpenseListRules.ValidatePageSize(size));
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, null)]
    [InlineData(1000, null)]
    [InlineData(0, Page)]
    [InlineData(-1, Page)]
    public void Page_is_1_or_greater(int page, string? error)
    {
        Assert.Equal(error, ExpenseListRules.ValidatePage(page));
    }

    // TC-EXP-043: both ends are included, so one day is a valid period.
    [Fact]
    public void Period_with_the_same_start_and_end_is_valid_and_a_reversed_one_is_not()
    {
        var first = new DateOnly(2026, 11, 1);
        var last = new DateOnly(2026, 11, 30);

        Assert.Null(ExpenseListRules.ValidatePeriod(first, last));
        Assert.Null(ExpenseListRules.ValidatePeriod(first, first));
        Assert.Equal(Period, ExpenseListRules.ValidatePeriod(last, first));
    }

    [Fact]
    public void A_period_with_only_one_end_is_valid()
    {
        Assert.Null(ExpenseListRules.ValidatePeriod(new DateOnly(2026, 11, 1), null));
        Assert.Null(ExpenseListRules.ValidatePeriod(null, new DateOnly(2026, 11, 1)));
        Assert.Null(ExpenseListRules.ValidatePeriod(null, null));
    }

    // TC-EXP-046, boundary values.
    [Theory]
    [InlineData("10", "50", null)]
    [InlineData("10", "10", null)]
    [InlineData("50", "10", AmountRange)]
    [InlineData("10.01", "10", AmountRange)]
    [InlineData("10", null, null)]
    [InlineData(null, "10", null)]
    public void Amount_range_minimum_cannot_be_greater_than_maximum(string? min, string? max, string? error)
    {
        Assert.Equal(error, ExpenseListRules.ValidateAmountRange(Amount(min), Amount(max)));
    }

    private static decimal? Amount(string? text) =>
        text is null ? null : decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    // TC-EXP-047, boundary values: 100 and 101 characters.
    [Fact]
    public void Search_accepts_100_characters_and_rejects_101()
    {
        Assert.Null(ExpenseListRules.ValidateSearch(new string('a', 100)));
        Assert.Equal(SearchTooLong, ExpenseListRules.ValidateSearch(new string('a', 101)));
        Assert.Null(ExpenseListRules.ValidateSearch(null));
    }
}
