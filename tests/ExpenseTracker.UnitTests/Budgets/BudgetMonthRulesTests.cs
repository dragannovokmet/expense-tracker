using System.Globalization;

using ExpenseTracker.Core.Budgets;

namespace ExpenseTracker.UnitTests.Budgets;

public sealed class BudgetMonthRulesTests
{
    private static DateOnly? Month(string? text) =>
        text is null ? null : DateOnly.ParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture);

    // TC-BUD-031, boundary values: the first and the last month; TC-BUD-013, values that are not a month.
    [Theory]
    [InlineData("2000-01", null)]
    [InlineData("2100-12", null)]
    [InlineData("2026-01", null)]
    [InlineData("2026-12", null)]
    [InlineData("1999-12", "Month is not valid.")]
    [InlineData("2101-01", "Month is not valid.")]
    [InlineData("0001-01", "Month is not valid.")]
    [InlineData("9999-12", "Month is not valid.")]
    [InlineData("2026-00", "Month is not valid.")]
    [InlineData("2026-13", "Month is not valid.")]
    [InlineData("2026-1", "Month is not valid.")]
    [InlineData("2026-10-05", "Month is not valid.")]
    [InlineData("abc", "Month is not valid.")]
    [InlineData("", "Month is required.")]
    [InlineData(null, "Month is required.")]
    public void Only_a_month_from_2000_01_to_2100_12_is_accepted(string? text, string? error)
    {
        var result = BudgetMonthRules.Parse(text);

        Assert.Equal(error, result.Error);
        Assert.Equal(error is null ? Month(text) : null, result.Month);
    }

    // TC-BUD-032 (the rule behind the buttons): there is no month before the first one or after the last one.
    [Theory]
    [InlineData("2000-01", null, "2000-02")]
    [InlineData("2026-12", "2026-11", "2027-01")]
    [InlineData("2100-12", "2100-11", null)]
    public void Previous_and_Next_stop_at_the_first_and_the_last_month(string month, string? previous, string? next)
    {
        Assert.Equal(Month(previous), BudgetMonthRules.Previous(Month(month)!.Value));
        Assert.Equal(Month(next), BudgetMonthRules.Next(Month(month)!.Value));
    }
}
