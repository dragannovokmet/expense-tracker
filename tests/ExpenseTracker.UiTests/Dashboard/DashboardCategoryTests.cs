using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>US-DSH-02: the budgets of categories with their bars, and the accessibility of the page.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardCategoryTests : DashboardUiTestBase
{
    // TC-DSH-017, boundary values: just below 80%, 80%, 100%, over, and nothing spent.
    [Test]
    [Property("TestCase", "TC-DSH-017")]
    public async Task Every_budget_of_a_category_has_a_bar_and_its_state_in_words()
    {
        foreach (var (name, budget, spent) in new[]
        {
            ("Food", 600m, 480m), ("Fuel", 100m, 79.99m), ("Bills", 100m, 100m), ("Entertainment", 200m, 245m), ("Travel", 100m, 0m),
        })
        {
            var id = await CategoryIdAsync(name);
            await Budgets.SetAsync("2026-12", budget, id);
            if (spent > 0)
            {
                await SpendAsync(spent, id);
            }
        }

        await SetTodayAsync();
        await Dashboard.GotoAsync();

        await ShowsAsync("Food", "KM 480.00 of KM 600.00", "80.0% used", "KM 120.00 left", "Close to the limit: 80% or more is used.", 80);
        await ShowsAsync("Fuel", "KM 79.99 of KM 100.00", "79.9% used", "KM 20.01 left", null, 79.9);
        await ShowsAsync("Bills", "KM 100.00 of KM 100.00", "100.0% used", "KM 0.00 left", "The budget is used up.", 100);
        await ShowsAsync("Entertainment", "KM 245.00 of KM 200.00", "122.5% used", "Over by KM 45.00", "Over the budget.", 100);
        await ShowsAsync("Travel", "KM 0.00 of KM 100.00", "0.0% used", "KM 100.00 left", null, 0);

        async Task ShowsAsync(string name, string spent, string used, string left, string? warning, double filled)
        {
            var row = Dashboard.Category(name);
            await Expect(row.Spent).ToHaveTextAsync(spent);
            await Expect(row.Used).ToHaveTextAsync(used);
            await Expect(row.Left).ToHaveTextAsync(left);
            if (warning is null)
            {
                await Expect(row.Warning).ToHaveCountAsync(0);
            }
            else
            {
                await Expect(row.Warning).ToHaveTextAsync(warning);
            }

            Assert.That(await row.FilledPercentAsync(), Is.EqualTo(filled).Within(0.05), $"The filled part of the bar of {name}.");
        }
    }

    // TC-DSH-018, equivalence partitions: active, archived and without a budget.
    [Test]
    [Property("TestCase", "TC-DSH-018")]
    public async Task Only_categories_with_a_budget_are_listed_also_an_archived_one()
    {
        var (food, travel, fuel) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Travel"), await CategoryIdAsync("Fuel"));
        await Budgets.SetAsync("2026-12", 100m, travel);
        await Budgets.SetAsync("2026-12", 100m, food);
        await SpendAsync(20m, travel);
        await SpendAsync(20m, food);
        await SpendAsync(50m, fuel);
        await Categories.ArchiveAsync(travel);
        await Categories.ArchiveAsync(fuel);
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.CategoryNames).ToHaveTextAsync(["Food", "Travel"]);
        await Expect(Dashboard.Category("Travel").ArchivedMark).ToHaveTextAsync("Archived");
        await Expect(Dashboard.Category("Food").ArchivedMark).ToHaveCountAsync(0);
        await Expect(Dashboard.NoCategoryBudgets).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-DSH-018")]
    public async Task Without_a_budget_of_a_category_the_page_says_so()
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.NoCategoryBudgets).ToHaveTextAsync("No category budgets for this month.");
        await Expect(Dashboard.CategoryNames).ToHaveCountAsync(0);
    }

    // TC-DSH-026, equivalence partitioning: an expense in EUR does not fill a bar in KM.
    [Test]
    [Property("TestCase", "TC-DSH-026")]
    public async Task An_expense_in_another_currency_does_not_fill_the_bar()
    {
        var travel = await CategoryIdAsync("Travel");
        await Budgets.SetAsync("2026-12", 100m, travel);
        await SpendAsync(1000m, travel, currency: "EUR");
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Category("Travel").Spent).ToHaveTextAsync("KM 0.00 of KM 100.00");
        await Expect(Dashboard.Category("Travel").Used).ToHaveTextAsync("0.0% used");
        Assert.That(await Dashboard.Category("Travel").FilledPercentAsync(), Is.Zero, "The bar must be empty.");
    }

    // TC-DSH-028, boundary values: the last minute of November and the first of December, in local time.
    [Test]
    [Property("TestCase", "TC-DSH-028")]
    public async Task The_bars_count_only_the_expenses_of_their_month()
    {
        var (food, fuel) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Fuel"));
        await Budgets.SetAsync("2026-11", 100m, food);
        await Budgets.SetAsync("2026-11", 100m, fuel);
        await Expenses.AddAsync(20m, fuel, date: "2026-11-30T23:59");
        await Expenses.AddAsync(10m, food, date: "2026-12-01T00:00");
        await SetTodayAsync();

        await Dashboard.GotoAsync();
        await Expect(Dashboard.Category("Food").Spent).ToHaveTextAsync("KM 10.00 of KM 100.00");
        await Expect(Dashboard.Category("Fuel").Spent).ToHaveTextAsync("KM 0.00 of KM 100.00");

        await Dashboard.Previous.ClickAsync();
        await Dashboard.ShowsAsync("November 2026");
        await Expect(Dashboard.Category("Food").Spent).ToHaveTextAsync("KM 0.00 of KM 100.00");
        await Expect(Dashboard.Category("Fuel").Spent).ToHaveTextAsync("KM 20.00 of KM 100.00");
    }

    // TC-DSH-024, error guessing: one test goes through every state, because axe only checks what is on the screen.
    [Test]
    [Property("TestCase", "TC-DSH-024")]
    public async Task The_dashboard_has_no_WCAG_2_1_AA_violations()
    {
        // Spent 100.00 in each: within the limit, close to it, used up and over.
        foreach (var (name, budget) in new[] { ("Food", 1000m), ("Fuel", 125m), ("Health", 100m), ("Travel", 50m) })
        {
            var id = await CategoryIdAsync(name);
            await Budgets.SetAsync("2026-12", budget, id);
            await SpendAsync(100m, id);
        }

        var travel = await CategoryIdAsync("Travel");
        await Budgets.SetAsync("2026-12", 450m);
        await SpendAsync(15m, travel, currency: "EUR");
        await Planned.SeedAsync("2026-12", "Rent", 30m, travel);
        await Categories.ArchiveAsync(travel);
        await SpendAsync(5m, await CategoryIdAsync("Bills"), "2026-10-05");
        await SetTodayAsync();
        var failing = false;
        await Page.RouteAsync("**/api/budgets?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Dashboard.GotoAsync();
        await Expect(Dashboard.CategoryNames).ToHaveCountAsync(4);
        await Expect(Dashboard.Warning).ToBeVisibleAsync();
        await Expect(Dashboard.StillToPay).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("dashboard with budgets in all four states");

        await Dashboard.GotoAsync("2026-11");
        await Expect(Dashboard.EmptyMessage).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("empty month");

        await Dashboard.GotoAsync("2026-10");
        await Expect(Dashboard.Budget).ToHaveTextAsync("No budget");
        await Page.AssertNoAccessibilityViolationsAsync("month without a budget");

        failing = true;
        await Dashboard.OpenAsync();
        await Expect(Dashboard.LoadError).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Page.AssertNoAccessibilityViolationsAsync("dashboard that could not be loaded");
    }
}
