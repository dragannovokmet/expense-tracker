using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>US-PLN-03 on the page: amounts, sums, the comparison with the budget and the order of the items.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedOverviewTests : PlannedUiTestBase
{
    private const string Month = "2090-12";

    // TC-PLN-025, boundary values: paid minus planned with a sign; without a payment there is neither.
    [Test]
    [Property("TestCase", "TC-PLN-025")]
    public async Task A_paid_item_shows_what_was_paid_and_the_difference()
    {
        var bills = await CategoryIdAsync("Bills");
        foreach (var (name, paid) in new[] { ("More", 124.10m), ("Less", 120.98m), ("Exact", 122.54m) })
        {
            await Planned.PayAsync(await Planned.AddAsync(Month, name, 122.54m, bills), paid, bills);
        }

        await Planned.AddAsync(Month, "Open", 122.54m, bills);

        await Plan.GotoAsync(Month);

        foreach (var (name, paid, difference) in new[]
        {
            ("More", "KM 124.10", "+1.56"), ("Less", "KM 120.98", "-1.56"), ("Exact", "KM 122.54", "0.00"),
        })
        {
            var row = Plan.Row(name);
            await Expect(row.Amount).ToHaveTextAsync("KM 122.54");
            await Expect(row.Paid).ToHaveTextAsync(paid);
            await Expect(row.Difference).ToHaveTextAsync(difference);
        }

        await Expect(Plan.Row("Open").Paid).ToHaveTextAsync(string.Empty);
        await Expect(Plan.Row("Open").Difference).ToHaveTextAsync(string.Empty);
    }

    // TC-PLN-026, equivalence partitions: planned, paid and still to pay; skipped items are not counted.
    [Test]
    [Property("TestCase", "TC-PLN-026")]
    public async Task The_sums_follow_the_states_of_the_items()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.PayAsync(await Planned.AddAsync(Month, "Kasko", 122.54m, bills), 124.10m, bills);
        var rent = await Planned.AddAsync(Month, "Rent", 300m, bills);
        var gym = await Planned.AddAsync(Month, "Gym", 50m, bills);
        await Planned.SkipAsync(gym);

        await Plan.GotoAsync(Month);
        await SumsAreAsync("KM 422.54", "KM 124.10", "KM 300.00");

        await Planned.UndoSkipAsync(gym);
        await Page.ReloadAsync();
        await SumsAreAsync("KM 472.54", "KM 124.10", "KM 350.00");

        await Planned.PayAsync(rent, 300m, bills);
        await Page.ReloadAsync();
        await SumsAreAsync("KM 472.54", "KM 424.10", "KM 50.00");

        async Task SumsAreAsync(string planned, string paid, string left)
        {
            await Plan.ShownAsync();
            var total = Plan.Total("KM");
            await Expect(total.Planned).ToHaveTextAsync(planned);
            await Expect(total.Paid).ToHaveTextAsync(paid);
            await Expect(total.StillToPay).ToHaveTextAsync(left);
        }
    }

    // TC-PLN-027, equivalence partitions: paid in the same currency and in another one.
    [Test]
    [Property("TestCase", "TC-PLN-027")]
    public async Task Sums_are_per_currency()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.PayAsync(await Planned.AddAsync(Month, "Marks", 100m, bills), 90m, bills);
        await Planned.AddAsync(Month, "Euros", 50m, bills, "EUR");
        await Planned.PayAsync(await Planned.AddAsync(Month, "Changed", 300m, bills, "EUR"), 590m, bills);

        await Plan.GotoAsync(Month);

        await Expect(Plan.Total("KM").Planned).ToHaveTextAsync("KM 100.00");
        await Expect(Plan.Total("KM").Paid).ToHaveTextAsync("KM 680.00");
        await Expect(Plan.Total("KM").StillToPay).ToHaveTextAsync("KM 0.00");
        await Expect(Plan.Total("EUR").Planned).ToHaveTextAsync("EUR 350.00");
        await Expect(Plan.Total("EUR").Paid).ToHaveTextAsync("EUR 0.00");
        await Expect(Plan.Total("EUR").StillToPay).ToHaveTextAsync("EUR 50.00");
        await Expect(Plan.Row("Changed").Amount).ToHaveTextAsync("EUR 300.00");
        await Expect(Plan.Row("Changed").Paid).ToHaveTextAsync("KM 590.00");
        await Expect(Plan.Row("Changed").Difference).ToHaveTextAsync(string.Empty);
    }

    // TC-PLN-029, boundary values: over the budget, exactly the budget, no budget yet and a removed budget.
    [Test]
    [Property("TestCase", "TC-PLN-029")]
    public async Task A_plan_over_the_budget_is_warned_about()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-01", "Before any budget", 1850m, bills);
        await Budgets.SetAsync("2090-02", 1700m);
        await Planned.AddAsync("2090-02", "Exactly", 1700m, bills);
        await Planned.PayAsync(await Planned.AddAsync("2090-03", "Paid", 1000m, bills), 900m, bills);
        await Planned.AddAsync("2090-03", "Open", 850m, bills);
        await Planned.SkipAsync(await Planned.AddAsync("2090-03", "Skipped", 500m, bills));
        await Budgets.RemoveAsync("2090-04");
        await Planned.AddAsync("2090-04", "After the budget", 1850m, bills);

        await Plan.GotoAsync("2090-03");
        await Expect(Plan.Warnings).ToHaveTextAsync(["Planned KM 1,850.00, budget KM 1,700.00."]);

        foreach (var month in new[] { "2090-01", "2090-02", "2090-04" })
        {
            await Plan.GotoAsync(month);
            await Expect(Plan.Descriptions).ToHaveCountAsync(1);
            await Expect(Plan.Warnings).ToHaveCountAsync(0);
        }
    }

    // TC-PLN-030, decision table: the overall budget and the category budget, each over or not.
    [Test]
    [Property("TestCase", "TC-PLN-030")]
    public async Task Each_budget_is_compared_on_its_own()
    {
        const string food = "Food: planned KM 400.00, budget KM 300.00.";
        const string overall = "Planned KM 400.00, budget KM 300.00.";
        var foodId = await CategoryIdAsync("Food");
        var rows = new (string Month, decimal Overall, decimal Food, string[] Warnings)[]
        {
            ("2090-01", 1700m, 300m, [food]),
            ("2090-02", 300m, 500m, [overall]),
            ("2090-03", 300m, 300m, [overall, food]),
            ("2090-04", 1700m, 500m, []),
        };
        foreach (var row in rows)
        {
            await Budgets.SetAsync(row.Month, row.Overall);
            await Budgets.SetAsync(row.Month, row.Food, foodId);
            await Planned.AddAsync(row.Month, "Groceries", 400m, foodId);
        }

        foreach (var row in rows)
        {
            await Plan.GotoAsync(row.Month);
            await Expect(Plan.Descriptions).ToHaveCountAsync(1);
            await Expect(Plan.Warnings).ToHaveTextAsync(row.Warnings);
        }

        await Categories.ArchiveAsync(foodId);
        await Plan.GotoAsync("2090-01");
        await Expect(Plan.Warnings).ToHaveTextAsync([food]);
    }

    // TC-PLN-031, equivalence partitions: other currencies next to a budget; controls without one that applies.
    [Test]
    [Property("TestCase", "TC-PLN-031")]
    public async Task Other_currencies_are_not_compared_with_the_budget()
    {
        var (food, fuel) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Fuel"));
        await AddMixedAsync("2090-01");
        await Budgets.SetAsync("2090-02", 500m, food);
        await Planned.AddAsync("2090-02", "In the category", 50m, food, "EUR");
        await Planned.AddAsync("2090-03", "In another category", 50m, fuel, "EUR");
        await Budgets.SetAsync("2090-04", 1000m);
        await AddMixedAsync("2090-04");
        await Planned.AddAsync("2090-05", "Marks only", 100m, fuel);

        await ShowsAsync("2090-04", 4, "Not compared with the budget: EUR 300.00");
        await Expect(Plan.Warnings).ToHaveCountAsync(0);
        await ShowsAsync("2090-02", 1, "Not compared with the budget: EUR 50.00");
        await ShowsAsync("2090-01", 4, null);
        await ShowsAsync("2090-03", 1, null);
        await ShowsAsync("2090-05", 1, null);

        async Task AddMixedAsync(string month)
        {
            await Planned.AddAsync(month, "Marks", 900m, fuel);
            await Planned.AddAsync(month, "Flight", 200m, fuel, "EUR");
            await Planned.AddAsync(month, "Hotel", 100m, fuel, "EUR");
            await Planned.SkipAsync(await Planned.AddAsync(month, "Dollars", 20m, fuel, "USD"));
        }

        async Task ShowsAsync(string month, int items, string? line)
        {
            await Plan.GotoAsync(month);
            await Expect(Plan.Descriptions).ToHaveCountAsync(items);
            if (line is null)
            {
                await Expect(Plan.NotCompared).ToHaveCountAsync(0);
            }
            else
            {
                await Expect(Plan.NotCompared).ToHaveTextAsync(line);
            }
        }
    }

    // TC-PLN-036: by expected date, items without one last, then as added; a state does not move an item.
    [Test]
    [Property("TestCase", "TC-PLN-036")]
    public async Task Items_are_ordered_by_date_and_then_as_added()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Month, "A", 10m, bills);
        var b = await Planned.AddAsync(Month, "B", 10m, bills, date: "2090-12-25");
        var c = await Planned.AddAsync(Month, "C", 10m, bills, date: "2090-12-05");
        await Planned.AddAsync(Month, "D", 10m, bills, date: "2090-12-25");
        await Planned.AddAsync(Month, "E", 10m, bills);

        await Plan.GotoAsync(Month);
        await Expect(Plan.Descriptions).ToHaveTextAsync(["C", "B", "D", "A", "E"]);

        await Planned.PayAsync(c, 10m, bills);
        await Planned.SkipAsync(b);
        await Page.ReloadAsync();

        await Plan.ShownAsync();
        await Expect(Plan.Row("C").State).ToHaveTextAsync("Paid");
        await Expect(Plan.Row("B").State).ToHaveTextAsync("Skipped");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["C", "B", "D", "A", "E"]);
    }
}
