using System.Globalization;

using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class PlanBudgetCheckTests
{
    private static readonly Guid Food = Guid.NewGuid();
    private static readonly Guid Fuel = Guid.NewGuid();

    private static decimal? M(string? text) =>
        text is null ? null : decimal.Parse(text, CultureInfo.InvariantCulture);

    private static PlanLine Line(
        decimal amount, Guid category, string currency = "BAM", PlannedState state = PlannedState.Planned) =>
        new(category, amount, currency, state);

    // TC-PLN-029, boundary values: only more than the budget is a warning; no budget, no warning.
    [Theory]
    [InlineData("1700.00", "1699.99", null)]
    [InlineData("1700.00", "1700.00", null)]
    [InlineData("1700.00", "1700.01", "Planned KM 1,700.01, budget KM 1,700.00.")]
    [InlineData(null, "1850.00", null)]
    public void The_plan_is_compared_with_the_overall_budget(string? budget, string planned, string? warning)
    {
        var result = PlanBudgetCheck.Check([Line(M(planned)!.Value, Food)], M(budget), []);

        Assert.Equal(warning is null ? [] : new[] { warning }, result.Warnings.Select(w => w.Message));
    }

    // TC-PLN-029: paid items count with the planned amount (not the paid one), skipped items do not count.
    [Fact]
    public void Planned_and_paid_items_count_with_their_planned_amount()
    {
        PlanLine[] lines =
        [
            new(Food, 1000m, "BAM", PlannedState.Paid, 900m, "BAM"),
            Line(850m, Food),
            Line(500m, Food, state: PlannedState.Skipped),
        ];

        var result = PlanBudgetCheck.Check(lines, 1700m, []);

        Assert.Equal("Planned KM 1,850.00, budget KM 1,700.00.", Assert.Single(result.Warnings).Message);
    }

    // TC-PLN-030, decision table: the overall and the category budget are checked separately.
    [Theory]
    [InlineData("1700", "300", "Food: planned KM 400.00, budget KM 300.00.")]
    [InlineData("300", "500", "Planned KM 400.00, budget KM 300.00.")]
    [InlineData("300", "300", "Planned KM 400.00, budget KM 300.00.|Food: planned KM 400.00, budget KM 300.00.")]
    [InlineData("1700", "500", "")]
    public void Each_budget_is_checked_on_its_own(string overall, string food, string warnings)
    {
        var result = PlanBudgetCheck.Check(
            [Line(400m, Food)], M(overall), [new PlanCategory(Food, "Food", M(food))]);

        Assert.Equal(
            warnings.Split('|', StringSplitOptions.RemoveEmptyEntries), result.Warnings.Select(w => w.Message));
    }

    // US-PLN-03/AC11, note: the warnings follow the order of the category list.
    [Fact]
    public void Category_warnings_follow_the_order_of_the_category_list()
    {
        var other = Guid.NewGuid();

        var result = PlanBudgetCheck.Check(
            [Line(10m, other), Line(10m, Fuel), Line(10m, Food)],
            null,
            [new(other, "Other", 1m), new(Fuel, "Fuel", 1m), new(Food, "Food", 1m)]);

        Assert.Equal(["Food", "Fuel", "Other"], result.Warnings.Select(w => w.CategoryName));
    }

    // TC-PLN-031, equivalence partitioning: money in other currencies is named, not converted.
    [Fact]
    public void Other_currencies_are_not_compared_with_the_overall_budget()
    {
        PlanLine[] lines =
        [
            Line(900m, Food),
            Line(200m, Food, "EUR"),
            new(Food, 100m, "EUR", PlannedState.Paid, 195.58m, "BAM"),
            Line(20m, Food, "USD", PlannedState.Skipped),
        ];

        var result = PlanBudgetCheck.Check(lines, 1000m, []);

        Assert.Empty(result.Warnings);
        Assert.Equal("Not compared with the budget: EUR 300.00", result.NotComparedMessage);
    }

    [Theory]
    [InlineData(true, "Not compared with the budget: EUR 50.00")] // the item is in the budgeted category
    [InlineData(false, null)] // the budget is of another category
    public void Without_an_overall_budget_only_the_budgeted_categories_count(bool inFood, string? message)
    {
        var result = PlanBudgetCheck.Check(
            [Line(50m, inFood ? Food : Fuel, "EUR")], null, [new(Food, "Food", 300m), new(Fuel, "Fuel", null)]);

        Assert.Equal(message, result.NotComparedMessage);
    }

    [Theory]
    [InlineData(null, "EUR")] // no budget at all
    [InlineData("1000", "BAM")] // nothing in another currency
    public void There_is_no_line_without_a_budget_or_without_other_currencies(string? overall, string currency)
    {
        var result = PlanBudgetCheck.Check([Line(100m, Food, currency)], M(overall), []);

        Assert.Null(result.NotComparedMessage);
    }

    // Several currencies are listed in the order of their ISO codes.
    [Fact]
    public void Several_currencies_are_listed_by_their_codes()
    {
        var result = PlanBudgetCheck.Check([Line(20m, Food, "USD"), Line(10m, Food, "CAD")], 1000m, []);

        Assert.Equal("Not compared with the budget: CAD 10.00, USD 20.00", result.NotComparedMessage);
    }
}
