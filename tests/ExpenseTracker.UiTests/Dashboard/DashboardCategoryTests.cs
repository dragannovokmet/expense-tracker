using System.Globalization;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>US-DSH-02: the budgets of categories with their bars, and the split of the spending.</summary>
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

    // TC-DSH-018, equivalence partitions: active, archived and without a budget. The expenses of an archived category keep
    // its name.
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
        await Expect(Dashboard.SplitNames).ToHaveTextAsync(["Fuel", "Food", "Travel"]);
        await Expect(Dashboard.SplitArchivedMark("Fuel")).ToHaveTextAsync("Archived");
        await Expect(Dashboard.SplitArchivedMark("Travel")).ToHaveTextAsync("Archived");
        await Expect(Dashboard.SplitArchivedMark("Food")).ToHaveCountAsync(0);
        await Expect(Dashboard.LatestCategories).ToHaveTextAsync(["Fuel", "Food", "Travel"]);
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
    public async Task An_expense_in_another_currency_is_not_in_the_bar_and_not_in_the_split()
    {
        var travel = await CategoryIdAsync("Travel");
        await Budgets.SetAsync("2026-12", 100m, travel);
        await SpendAsync(1000m, travel, currency: "EUR");
        await SpendAsync(10m, await CategoryIdAsync("Food"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Category("Travel").Spent).ToHaveTextAsync("KM 0.00 of KM 100.00");
        await Expect(Dashboard.Category("Travel").Used).ToHaveTextAsync("0.0% used");
        Assert.That(await Dashboard.Category("Travel").FilledPercentAsync(), Is.Zero, "The bar must be empty.");
        await Expect(Dashboard.SplitNames).ToHaveTextAsync(["Food"]);
        await Expect(Dashboard.SplitAmounts).ToHaveTextAsync(["KM 10.00"]);
        await Expect(Dashboard.SplitShares).ToHaveTextAsync(["100.0%"]);
    }

    // TC-DSH-028, boundary values: the last minute of November and the first of December, in local time.
    [Test]
    [Property("TestCase", "TC-DSH-028")]
    public async Task The_bars_and_the_split_count_only_the_expenses_of_their_month()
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
        await SplitIsAsync("Food", "KM 10.00");

        await Dashboard.Previous.ClickAsync();
        await Dashboard.ShowsAsync("November 2026");
        await Expect(Dashboard.Category("Food").Spent).ToHaveTextAsync("KM 0.00 of KM 100.00");
        await Expect(Dashboard.Category("Fuel").Spent).ToHaveTextAsync("KM 20.00 of KM 100.00");
        await SplitIsAsync("Fuel", "KM 20.00");

        async Task SplitIsAsync(string name, string amount)
        {
            await Expect(Dashboard.SplitNames).ToHaveTextAsync([name]);
            await Expect(Dashboard.SplitAmounts).ToHaveTextAsync([amount]);
            await Expect(Dashboard.SplitShares).ToHaveTextAsync(["100.0%"]);
        }
    }

    // TC-DSH-020, boundary values: seven categories, so five and "All others". Bills and Fuel, next to each other in the
    // bar, have the same color.
    [Test]
    [Property("TestCase", "TC-DSH-020")]
    public async Task The_spending_is_one_bar_with_the_five_largest_categories_and_the_rest()
    {
        await Categories.RenameAsync(await CategoryIdAsync("Fuel"), "Fuel", "#1565C0");
        foreach (var (name, spent) in new[]
        {
            ("Travel", 5m), ("Health", 15m), ("Other", 30m), ("Fuel", 100m), ("Bills", 150m), ("Housing", 300m), ("Food", 400m),
        })
        {
            await SpendAsync(spent, await CategoryIdAsync(name));
        }

        await SetTodayAsync();
        await Dashboard.GotoAsync();

        await Expect(Dashboard.SplitNames).ToHaveTextAsync(["Food", "Housing", "Bills", "Fuel", "Other", "All others (2)"]);
        await Expect(Dashboard.SplitAmounts)
            .ToHaveTextAsync(["KM 400.00", "KM 300.00", "KM 150.00", "KM 100.00", "KM 30.00", "KM 20.00"]);
        await Expect(Dashboard.SplitShares).ToHaveTextAsync(["40.0%", "30.0%", "15.0%", "10.0%", "3.0%", "2.0%"]);

        // The parts are drawn in the order of the text: the colors of the categories, as wide as their shares.
        var colors = await Dashboard.SplitBarParts.EvaluateAllAsync<string[]>("parts => parts.map(p => getComputedStyle(p).backgroundColor)");
        Assert.That(colors.Take(5), Is.EqualTo(new[]
        {
            "rgb(46, 125, 50)", "rgb(109, 76, 65)", "rgb(21, 101, 192)", "rgb(21, 101, 192)", "rgb(84, 110, 122)",
        }));
        var parts = await PartsAsync();
        Assert.That(parts, Has.Length.EqualTo(6));
        var bar = parts.Sum(p => p.Width);
        Assert.That(parts.Select(p => 100 * p.Width / bar), Is.EqualTo(new[] { 40.0, 30, 15, 10, 3, 2 }).Within(0.5));
        for (var i = 1; i < parts.Length; i++)
        {
            Assert.That(parts[i].X - (parts[i - 1].X + parts[i - 1].Width), Is.EqualTo(2).Within(0.1), "The gap between two parts.");
        }
    }

    // TC-DSH-020, boundary values: a share below 0.05% can still be seen.
    [Test]
    [Property("TestCase", "TC-DSH-020")]
    public async Task A_very_small_part_of_the_spending_can_be_seen()
    {
        await SpendAsync(1000m, await CategoryIdAsync("Food"));
        await SpendAsync(0.01m, await CategoryIdAsync("Fuel"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.SplitNames).ToHaveTextAsync(["Food", "Fuel"]);
        await Expect(Dashboard.SplitShares).ToHaveTextAsync(["100.0%", "<0.1%"]);
        Assert.That((await PartsAsync())[1].Width, Is.GreaterThanOrEqualTo(4));
    }

    // TC-DSH-020, boundary values: the smallest amount, and the last one below KM 1.00. The bar is full, however small
    // the spending is.
    [TestCase("0.01")]
    [TestCase("0.50")]
    [TestCase("0.99")]
    [Property("TestCase", "TC-DSH-020")]
    public async Task A_spending_below_one_mark_fills_the_whole_bar(string amount)
    {
        await SpendAsync(decimal.Parse(amount, CultureInfo.InvariantCulture), await CategoryIdAsync("Food"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.SplitAmounts).ToHaveTextAsync([$"KM {amount}"]);
        await Expect(Dashboard.SplitShares).ToHaveTextAsync(["100.0%"]);
        var bar = await Dashboard.SplitBar.EvaluateAsync<double>("bar => bar.getBoundingClientRect().width");
        Assert.That(bar, Is.GreaterThan(100), "Check: the bar must be on the screen.");
        Assert.That((await PartsAsync()).Single().Width, Is.EqualTo(bar).Within(0.5));
    }

    // TC-DSH-026, equivalence partitions: a month without spending in KM, with and without an expense in EUR.
    [TestCase(true)]
    [TestCase(false)]
    [Property("TestCase", "TC-DSH-026")]
    public async Task Without_spending_in_KM_there_is_no_split(bool spentInEuro)
    {
        if (spentInEuro)
        {
            await SpendAsync(15m, await CategoryIdAsync("Food"), currency: "EUR");
        }
        else
        {
            await Budgets.SetAsync("2026-12", 1700m);
        }

        await SetTodayAsync();
        await Dashboard.GotoAsync();

        await Expect(Dashboard.NoSpending).ToHaveTextAsync("No spending in KM this month.");
        await Expect(Dashboard.SplitRows).ToHaveCountAsync(0);
        await Expect(Dashboard.SplitBarParts).ToHaveCountAsync(0);
    }

    private Task<BarPart[]> PartsAsync() => Dashboard.SplitBarParts.EvaluateAllAsync<BarPart[]>(
        "parts => parts.map(p => p.getBoundingClientRect()).map(r => ({ x: r.x, width: r.width }))");

    private sealed class BarPart
    {
        public double X { get; set; }

        public double Width { get; set; }
    }
}
