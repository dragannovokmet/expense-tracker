using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>US-BUD-02 on the page: what is compared, what is listed and how the numbers are written.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetComparisonTests : BudgetUiTestBase
{
    // TC-BUD-014 (UI part), boundary values: nothing spent, part of the budget, a sum above 1,000, over the budget.
    [Test]
    [Property("TestCase", "TC-BUD-014")]
    public async Task Remaining_amount_and_percentage_follow_the_spending()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-10", 1700m);
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();
        await AssertOverallAsync("KM 0.00", "KM 1,700.00", "0.0%");

        await SpendAsync(425m, food, "2026-10-05");
        await Budget.GotoAsync();
        await AssertOverallAsync("KM 425.00", "KM 1,275.00", "25.0%");

        await SpendAsync(809.50m, food, "2026-10-06");
        await Budget.GotoAsync();
        await AssertOverallAsync("KM 1,234.50", "KM 465.50", "72.6%");

        await SpendAsync(615.50m, food, "2026-10-07");
        await Budget.GotoAsync();
        await AssertOverallAsync("KM 1,850.00", "Over by KM 150.00", "108.8%");
    }

    // TC-BUD-015 (UI part), equivalence partitions: a category counts only its own expenses, the overall budget all.
    [Test]
    [Property("TestCase", "TC-BUD-015")]
    public async Task A_category_budget_counts_only_its_category()
    {
        var (food, health) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Health"));
        var old = await Categories.AddAsync("Old");
        await SpendAsync(100m, food, "2026-10-05");
        await SpendAsync(50m, await CategoryIdAsync("Fuel"), "2026-10-05");
        await SpendAsync(25m, old, "2026-10-05");
        await Categories.ArchiveAsync(old);
        await Budgets.SetAsync("2026-10", 1000m);
        await Budgets.SetAsync("2026-10", 300m, food);
        await Budgets.SetAsync("2026-10", 200m, health);
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.Category("Food").Spent).ToHaveTextAsync("KM 100.00");
        await Expect(Budget.Category("Food").Remaining).ToHaveTextAsync("KM 200.00");
        await Expect(Budget.Category("Health").Spent).ToHaveTextAsync("KM 0.00");
        await Expect(Budget.Category("Health").Remaining).ToHaveTextAsync("KM 200.00");
        await Expect(Budget.Category("Health").Used).ToHaveTextAsync("0.0%");
        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 175.00");
        await Expect(Budget.Category("Fuel").Amount).ToHaveTextAsync("No budget");
        await Expect(Budget.Category("Fuel").Spent).ToHaveTextAsync("KM 50.00");
        await Expect(Budget.Category("Old").Amount).ToHaveTextAsync("No budget");
        await Expect(Budget.Category("Old").Spent).ToHaveTextAsync("KM 25.00");
    }

    // TC-BUD-016 (UI part), equivalence partitions: other currencies are listed and not counted. Control: KM only.
    [Test]
    [Property("TestCase", "TC-BUD-016")]
    public async Task Other_currencies_are_listed_and_not_counted()
    {
        var food = await CategoryIdAsync("Food");
        await SpendAsync(100m, food, "2026-10-05");
        await SpendAsync(15m, food, "2026-10-05", "EUR");
        await SpendAsync(5m, food, "2026-10-06", "EUR");
        await SpendAsync(20m, food, "2026-10-06", "USD");
        await SpendAsync(10m, food, "2026-09-05");
        await Budgets.SetAsync("2026-09", 1000m);
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 100.00");
        await Expect(Budget.Overall.Used).ToHaveTextAsync("10.0%");
        await Expect(Budget.NotIncluded).ToHaveTextAsync("Not included: EUR 20.00, USD 20.00");

        await Budget.GoPreviousAsync("September 2026");
        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 10.00");
        await Expect(Budget.NotIncluded).ToHaveCountAsync(0);
    }

    // TC-BUD-017 (UI part), equivalence partitions: a month without an overall budget still shows the spending and
    // compares the category budgets.
    [Test]
    [Property("TestCase", "TC-BUD-017")]
    public async Task A_month_without_a_budget_shows_the_spending_without_a_percentage()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-10", 1000m);
        await Budgets.SetAsync("2026-09", 50m, food);
        await SpendAsync(40m, food, "2026-09-10");
        await SetLocalNowAsync(2026, 9, 17);

        await Budget.GotoAsync();

        await Expect(Budget.NoBudgetMessage).ToHaveTextAsync("No budget for this month.");
        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 40.00");
        await Expect(Budget.Overall.Used).ToHaveCountAsync(0);
        await Expect(Budget.Category("Food").Amount).ToHaveTextAsync("KM 50.00");
        await Expect(Budget.Category("Food").Used).ToHaveTextAsync("80.0%");
        await Expect(Budget.Category("Food").Warning).ToHaveTextAsync("Close to the limit: 80% or more is used.");

        await Budget.GoNextAsync("October 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,000.00");
        await Expect(Budget.NoBudgetMessage).ToHaveCountAsync(0);
    }

    // TC-BUD-019 (UI part), boundary values: an expense belongs to its local month, and each month has its own budget.
    [Test]
    [Property("TestCase", "TC-BUD-019")]
    public async Task Each_month_has_its_expenses_and_its_budget()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-09", 1000m);
        await Budgets.SetAsync("2026-11", 2000m);
        foreach (var (amount, date) in new[]
                 {
                     (1m, "2026-09-30T23:59"), (2m, "2026-10-01T00:00"), (4m, "2026-10-31T23:59"), (8m, "2026-11-01T00:30"),
                 })
        {
            await Expenses.AddAsync(amount, food, date: date, paymentMethod: "Cash");
        }

        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();

        await Budget.GoPreviousAsync("September 2026");
        await AssertSpentOfBudgetAsync("KM 1.00", "KM 1,000.00");
        await Budget.GoNextAsync("October 2026");
        await AssertSpentOfBudgetAsync("KM 6.00", "KM 1,000.00");
        await Budget.GoNextAsync("November 2026");
        await AssertSpentOfBudgetAsync("KM 8.00", "KM 2,000.00");
        await Budget.GoNextAsync("December 2026");
        await AssertSpentOfBudgetAsync("KM 0.00", "KM 2,000.00");
    }

    // TC-BUD-020 (UI part), boundary values: 79.999% is shown as 79.9% and has no warning.
    [Test]
    [Property("TestCase", "TC-BUD-020")]
    public async Task The_percentage_is_cut_and_not_rounded_up()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await SpendAsync(799.99m, await CategoryIdAsync("Food"), "2026-10-05");
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.Overall.Used).ToHaveTextAsync("79.9%");
        await Expect(Budget.Overall.Warning).ToHaveCountAsync(0);
    }

    // TC-BUD-033 (UI part), state transition: archived, the category keeps its place and is marked; restored, no mark.
    [Test]
    [Property("TestCase", "TC-BUD-033")]
    public async Task An_archived_category_with_a_budget_is_shown_and_marked()
    {
        var (food, travel) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Travel"));
        await Budgets.SetAsync("2026-10", 1000m);
        await Budgets.SetAsync("2026-10", 100m, travel);
        await Budgets.SetAsync("2026-10", 300m, food);
        await SpendAsync(150m, travel, "2026-10-05");
        await SpendAsync(50m, food, "2026-10-05");
        await Categories.ArchiveAsync(travel);
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.CategoryNames).ToHaveTextAsync(["Food", "Travel"]);
        await Expect(Budget.Category("Travel").ArchivedMark).ToHaveTextAsync("Archived");
        await Expect(Budget.Category("Travel").Spent).ToHaveTextAsync("KM 150.00");
        await Expect(Budget.Category("Travel").Warning).ToHaveTextAsync("Over the budget.");
        await Expect(Budget.Category("Food").ArchivedMark).ToHaveCountAsync(0);
        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 200.00");

        await Categories.RestoreAsync(travel);
        await Budget.GotoAsync();

        await Expect(Budget.Category("Travel").Spent).ToHaveTextAsync("KM 150.00");
        await Expect(Budget.Category("Travel").ArchivedMark).ToHaveCountAsync(0);
        await Expect(Budget.Overall.Spent).ToHaveTextAsync("KM 200.00");
    }

    // TC-BUD-034 (UI part), boundary values: a very large percentage is written in full.
    [Test]
    [Property("TestCase", "TC-BUD-034")]
    public async Task A_large_percentage_is_written_in_full()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-09", 999999.99m);
        await Budgets.SetAsync("2026-10", 0.01m);
        await SpendAsync(999999.99m, food, "2026-09-05");
        await SpendAsync(999999.99m, food, "2026-10-05");
        await SetLocalNowAsync(2026, 9, 17);

        await Budget.GotoAsync();
        await Expect(Budget.Overall.Used).ToHaveTextAsync("100.0%");
        await Expect(Budget.Overall.Warning).ToHaveTextAsync("The budget is used up.");

        await Budget.GoNextAsync("October 2026");
        await Expect(Budget.Overall.Used).ToHaveTextAsync("9,999,999,900.0%");
        await Expect(Budget.Overall.Remaining).ToHaveTextAsync("Over by KM 999,999.98");
    }

    // TC-BUD-036 (UI part), equivalence partitions: listed with a budget or with any expense; the form offers the rest.
    [Test]
    [Property("TestCase", "TC-BUD-036")]
    public async Task Only_categories_with_a_budget_or_expenses_are_listed()
    {
        await Budgets.SetAsync("2026-10", 300m, await CategoryIdAsync("Food"));
        await SpendAsync(50m, await CategoryIdAsync("Fuel"), "2026-10-05");
        await SpendAsync(5m, await CategoryIdAsync("Bills"), "2026-10-05", "EUR");
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.CategoryNames).ToHaveTextAsync(["Bills", "Food", "Fuel"]);
        await Expect(Budget.TargetOptions.Filter(new() { HasTextString = "Health" })).ToHaveCountAsync(1);
    }

    private async Task AssertOverallAsync(string spent, string remaining, string used)
    {
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
        await Expect(Budget.Overall.Spent).ToHaveTextAsync(spent);
        await Expect(Budget.Overall.Remaining).ToHaveTextAsync(remaining);
        await Expect(Budget.Overall.Used).ToHaveTextAsync(used);
    }

    private async Task AssertSpentOfBudgetAsync(string spent, string amount)
    {
        await Expect(Budget.Overall.Spent).ToHaveTextAsync(spent);
        await Expect(Budget.Overall.Amount).ToHaveTextAsync(amount);
    }
}
