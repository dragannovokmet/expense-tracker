using System.Globalization;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>US-BUD-03 on the page: the state of a budget is written as text, for each budget on its own.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetWarningTests : BudgetUiTestBase
{
    // TC-BUD-024, equivalence partitions: one value of each state. The text is found by role, as a screen reader does.
    [TestCase("799.99", null)]
    [TestCase("800.00", "Close to the limit: 80% or more is used.")]
    [TestCase("1000.00", "The budget is used up.")]
    [TestCase("1000.01", "Over the budget.")]
    [Property("TestCase", "TC-BUD-024")]
    public async Task Each_state_has_its_text(string spent, string? warning)
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await SpendAsync(decimal.Parse(spent, CultureInfo.InvariantCulture), await CategoryIdAsync("Food"), "2026-10-05");
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.Overall.Spent).ToBeVisibleAsync();
        if (warning is null)
        {
            await Expect(Budget.Overall.Warning).ToHaveCountAsync(0);
        }
        else
        {
            await Expect(Budget.Overall.Row.GetByRole(AriaRole.Cell, new() { Name = warning, Exact = true }))
                .ToBeVisibleAsync();
        }
    }

    // TC-BUD-025 (UI part), decision table: the budget that is over has the warning, the other one has none.
    [TestCase(1000, 100, false, true)]
    [TestCase(100, 1000, true, false)]
    [Property("TestCase", "TC-BUD-025")]
    public async Task Every_budget_has_its_own_warning(int overall, int foodBudget, bool overallWarns, bool foodWarns)
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-10", overall);
        await Budgets.SetAsync("2026-10", foodBudget, food);
        await SpendAsync(150m, food, "2026-10-05");
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.Category("Food").Spent).ToHaveTextAsync("KM 150.00");
        await Expect(Budget.Overall.Warning).ToHaveCountAsync(overallWarns ? 1 : 0);
        await Expect(Budget.Category("Food").Warning).ToHaveCountAsync(foodWarns ? 1 : 0);
    }
}
