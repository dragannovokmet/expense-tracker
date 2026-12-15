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
