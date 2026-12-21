using System.Globalization;

using ExpenseTracker.Core.Budgets;

namespace ExpenseTracker.UnitTests.Budgets;

public sealed class BudgetRulesTests
{
    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    // TC-BUD-014, boundary values around the whole budget.
    [Theory]
    [InlineData("0", "1700.00", "0.0%")]
    [InlineData("425.00", "1275.00", "25.0%")]
    [InlineData("1234.50", "465.50", "72.6%")]
    [InlineData("1699.99", "0.01", "99.9%")]
    [InlineData("1700.00", "0.00", "100.0%")]
    [InlineData("1700.01", "-0.01", "100.0%")]
    [InlineData("1850.00", "-150.00", "108.8%")]
    public void Spending_gives_the_remaining_amount_and_the_used_part(string spent, string remaining, string used)
    {
        Assert.Equal(M(remaining), BudgetRules.Remaining(1700m, M(spent)));
        Assert.Equal(used, BudgetRules.FormatUsed(1700m, M(spent)));
    }

    // TC-BUD-020, boundary values: the percentage is cut to one decimal, not rounded.
    [Theory]
    [InlineData("799.99", "79.9%")]
    [InlineData("800.00", "80.0%")]
    [InlineData("999.99", "99.9%")]
    [InlineData("0.99", "0.0%")]
    public void The_used_part_is_cut_and_never_rounded_up(string spent, string used) =>
        Assert.Equal(used, BudgetRules.FormatUsed(1000m, M(spent)));

    // TC-BUD-034, boundary values: large percentages are written in full.
    [Theory]
    [InlineData("1.00", "9.99", "999.0%")]
    [InlineData("1.00", "10.00", "1,000.0%")]
    [InlineData("999999.99", "999999.99", "100.0%")]
    [InlineData("0.01", "999999.99", "9,999,999,900.0%")]
    public void A_large_used_part_has_a_comma_between_thousands(string budget, string spent, string used) =>
        Assert.Equal(used, BudgetRules.FormatUsed(M(budget), M(spent)));

    // TC-BUD-022, boundary values around 80% and 100%; TC-BUD-023, amounts where a rounded threshold would differ.
    [Theory]
    [InlineData("1000.00", "0", null)]
    [InlineData("1000.00", "799.99", null)]
    [InlineData("1000.00", "800.00", "Close to the limit: 80% or more is used.")]
    [InlineData("1000.00", "999.99", "Close to the limit: 80% or more is used.")]
    [InlineData("1000.00", "1000.00", "The budget is used up.")]
    [InlineData("1000.00", "1000.01", "Over the budget.")]
    [InlineData("999999.99", "799999.99", null)] // 80% is 799999.992
    [InlineData("999999.99", "800000.00", "Close to the limit: 80% or more is used.")]
    [InlineData("0.03", "0.02", null)] // 80% is 0.024
    [InlineData("0.03", "0.03", "The budget is used up.")]
    [InlineData("0.01", "0.01", "The budget is used up.")]
    [InlineData("0.01", "0.02", "Over the budget.")]
    public void The_warning_is_decided_with_the_exact_amounts(string budget, string spent, string? warning) =>
        Assert.Equal(warning, BudgetRules.Warning(BudgetRules.State(M(budget), M(spent))));
}
