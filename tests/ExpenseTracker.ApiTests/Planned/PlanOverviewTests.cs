using System.Globalization;
using System.Text.Json;

namespace ExpenseTracker.ApiTests.Planned;

/// <summary>US-PLN-03: the sums, the budget comparison and the order.</summary>
public sealed class PlanOverviewTests : PlannedApiTestBase
{
    [Test] // TC-PLN-026
    public async Task Planned_paid_and_still_to_pay()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var kasko = await AddItemAsync(Me, PlanBody(December, bills));
        var rent = await AddItemAsync(Me, PlanBody(December, bills, 300m));
        var gym = await AddItemAsync(Me, PlanBody(December, bills, 50m));
        await PayAsync(Me, kasko, 124.10m);
        Assert.That((await SkipAsync(Me, gym.Id)).Status, Is.EqualTo(204));
        async Task<Total> TotalAsync() => (await PlanAsync(Me, December)).Totals.Single();

        Assert.That(await TotalAsync(), Is.EqualTo(new Total("BAM", 422.54m, 124.10m, 300m)));
        Assert.That((await UndoSkipAsync(Me, gym.Id)).Status, Is.EqualTo(204));
        Assert.That(await TotalAsync(), Is.EqualTo(new Total("BAM", 472.54m, 124.10m, 350m)));
        await PayAsync(Me, rent);
        Assert.That(await TotalAsync(), Is.EqualTo(new Total("BAM", 472.54m, 424.10m, 50m)));
    }

    [Test] // TC-PLN-027
    public async Task Sums_are_per_currency()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var first = await AddItemAsync(Me, PlanBody(December, bills, 100m));
        await AddItemAsync(Me, PlanBody(December, bills, 50m, "EUR"));
        var third = await AddItemAsync(Me, PlanBody(December, bills, 300m, "EUR"));
        await PayAsync(Me, first, 90m);
        var paid = await PayRawAsync(Me, third.Id, Body(bills, 590m, "BAM", TodayNoon));
        Assert.That(paid.Status, Is.EqualTo(201));

        var plan = await PlanAsync(Me, December);

        Assert.That(plan.Totals, Is.EqualTo(new[] { new Total("BAM", 100m, 680m, 0m), new Total("EUR", 350m, 0m, 50m) }));
        var item = plan.Items.Single(i => i.Id == third.Id);
        Assert.That(
            (item.Currency, item.PaidCurrency, item.PaidAmount, item.Difference),
            Is.EqualTo(("EUR", "BAM", 590m, (decimal?)null)));
    }

    [Test] // TC-PLN-028
    public async Task Planned_money_is_not_counted_as_spent()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        await SetOkAsync(Me, CurrentMonth, 1000m);
        await SetOkAsync(Me, CurrentMonth, 500m, bills);
        await AddItemAsync(Me, PlanBody(CurrentMonth, bills, 300m));
        var gym = await AddItemAsync(Me, PlanBody(CurrentMonth, bills, 50m));
        Assert.That((await SkipAsync(Me, gym.Id)).Status, Is.EqualTo(204));
        var kasko = await AddItemAsync(Me, PlanBody(CurrentMonth, bills));
        var past = await SeedAsync(Me, Past, PlanBody(Past, bills, 20m));
        Assert.That((await BudgetAsync(Me, CurrentMonth)).Overall.Spent, Is.Zero);
        Assert.That(await ReportedAsync(Me, CurrentMonth), Is.Empty);

        await PayAsync(Me, kasko, 124.10m);
        await PayAsync(Me, past);

        var budget = await BudgetAsync(Me, CurrentMonth);
        Assert.That((budget.Overall.Spent, budget["Bills"].Spent), Is.EqualTo((144.10m, 144.10m)));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(2));
        Assert.That((await BudgetAsync(Me, Past)).Overall.Spent, Is.Zero);
        Assert.That(await ReportedAsync(Me, CurrentMonth), Is.EqualTo(new[] { ("BAM", 144.10m, 2, "Bills", 144.10m) }));
        Assert.That(await ReportedAsync(Me, Past), Is.Empty);
    }

    /// <summary>The monthly report: one line for each currency and category.</summary>
    private static async Task<List<(string, decimal, int, string, decimal)>> ReportedAsync(TestUser user, string month)
    {
        var response = await user.Api.GetAsync($"/api/reports?period=month&date={month}-01");
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        using var json = JsonDocument.Parse(await response.TextAsync());

        return (from currency in json.RootElement.GetProperty("currencies").EnumerateArray()
                from category in currency.GetProperty("categories").EnumerateArray()
                select (
                    currency.GetProperty("currency").GetString()!, currency.GetProperty("total").GetDecimal(),
                    currency.GetProperty("count").GetInt32(), category.GetProperty("name").GetString()!,
                    category.GetProperty("amount").GetDecimal())).ToList();
    }

    // TC-PLN-029, boundary values: only more than the budget warns.
    [TestCase("1699.99", null)]
    [TestCase("1700.00", null)]
    [TestCase("1700.01", "Planned KM 1,700.01, budget KM 1,700.00.")]
    public async Task A_warning_when_the_plan_is_over_the_budget(string planned, string? warning)
    {
        await SetOkAsync(Me, December, 1700m);
        var amount = decimal.Parse(planned, CultureInfo.InvariantCulture);
        await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills"), amount));

        var warnings = (await PlanAsync(Me, December)).Warnings.Select(w => w.Message);

        Assert.That(warnings, Is.EqualTo(warning is null ? [] : new[] { warning }));
    }

    [Test] // TC-PLN-029, the second set and the months without a budget
    public async Task Paid_items_count_with_the_planned_amount_and_no_budget_means_no_warning()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        await SetOkAsync(Me, December, 1700m);
        await PayAsync(Me, await AddItemAsync(Me, PlanBody(December, bills, 1000m)), 900m);
        await AddItemAsync(Me, PlanBody(December, bills, 850m));
        var skipped = await AddItemAsync(Me, PlanBody(December, bills, 500m));
        Assert.That((await SkipAsync(Me, skipped.Id)).Status, Is.EqualTo(204));
        await RemoveOkAsync(Me, January);
        await AddItemAsync(Me, PlanBody(January, bills, 1850m));
        await AddItemAsync(Me, PlanBody("2090-11", bills, 1850m));

        Assert.That(
            (await PlanAsync(Me, December)).Warnings.Single().Message,
            Is.EqualTo("Planned KM 1,850.00, budget KM 1,700.00."));
        Assert.That((await PlanAsync(Me, January)).Warnings, Is.Empty);
        Assert.That((await PlanAsync(Me, "2090-11")).Warnings, Is.Empty);
    }

    // TC-PLN-030, decision table: each budget on its own.
    [TestCase(1700, 300, "Food: planned KM 400.00, budget KM 300.00.", false)]
    [TestCase(300, 500, "Planned KM 400.00, budget KM 300.00.", false)]
    [TestCase(300, 300, "Planned KM 400.00, budget KM 300.00.|Food: planned KM 400.00, budget KM 300.00.", false)]
    [TestCase(1700, 500, "", false)]
    [TestCase(1700, 300, "Food: planned KM 400.00, budget KM 300.00.", true)]
    public async Task Each_budget_is_compared_on_its_own(int overall, int food, string warnings, bool archived)
    {
        var category = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, December, overall);
        await SetOkAsync(Me, December, food, category);
        await AddItemAsync(Me, PlanBody(December, category, 400m));
        if (archived)
        {
            await ArchiveCategoryAsync(Me, category);
        }

        var shown = (await PlanAsync(Me, December)).Warnings.Select(w => w.Message);

        Assert.That(shown, Is.EqualTo(warnings.Split('|', StringSplitOptions.RemoveEmptyEntries)));
    }

    [Test] // TC-PLN-031
    public async Task Other_currencies_are_not_compared_with_the_budget()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var fuel = await CategoryIdAsync(Me, "Fuel");
        await AddItemAsync(Me, PlanBody(December, food, 900m));
        await AddItemAsync(Me, PlanBody(December, food, 200m, "EUR"));
        await AddItemAsync(Me, PlanBody(December, food, 100m, "EUR"));
        var usd = await AddItemAsync(Me, PlanBody(December, food, 20m, "USD"));
        Assert.That((await SkipAsync(Me, usd.Id)).Status, Is.EqualTo(204));
        Assert.That((await PlanAsync(Me, December)).NotCompared, Is.Empty);

        await SetOkAsync(Me, December, 1000m);
        var plan = await PlanAsync(Me, December);
        Assert.That(plan.Warnings, Is.Empty);
        Assert.That(plan.NotCompared, Is.EqualTo(new[] { new Sum("EUR", 300m) }));

        var other = await NewUserAsync();
        var theirFood = await CategoryIdAsync(other, "Food");
        await SetOkAsync(other, December, 500m, theirFood);
        await AddItemAsync(other, PlanBody(December, await CategoryIdAsync(other, "Fuel"), 50m, "EUR"));
        Assert.That((await PlanAsync(other, December)).NotCompared, Is.Empty);
        await AddItemAsync(other, PlanBody(December, theirFood, 50m, "EUR"));
        Assert.That((await PlanAsync(other, December)).NotCompared, Is.EqualTo(new[] { new Sum("EUR", 50m) }));
        Assert.That(fuel, Is.Not.EqualTo(food));
    }

    [Test] // TC-PLN-036
    public async Task Order_of_the_items()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var ids = new Dictionary<string, string>();
        foreach (var (name, date) in new (string, string?)[]
                 {
                     ("A", null), ("B", "2090-12-25"), ("C", "2090-12-05"), ("D", "2090-12-25"), ("E", null),
                 })
        {
            ids[name] = (await AddItemAsync(Me, PlanBody(December, bills, description: name, expectedDate: date))).Id;
        }

        async Task<string> OrderAsync() => string.Concat((await PlanAsync(Me, December)).Items.Select(i => i.Description));

        Assert.That(await OrderAsync(), Is.EqualTo("CBDAE"));
        await PayAsync(Me, await ItemAsync(Me, December, ids["C"]));
        Assert.That((await SkipAsync(Me, ids["B"])).Status, Is.EqualTo(204));
        Assert.That(await OrderAsync(), Is.EqualTo("CBDAE"));
    }

    [Test] // US-PLN-03/AC13 (API part): the server says what kind of month it is.
    public async Task The_kind_of_the_month()
    {
        Assert.That((await PlanAsync(Me, Past)).Kind, Is.EqualTo("past"));
        Assert.That((await PlanAsync(Me, CurrentMonth)).Kind, Is.EqualTo("current"));
        Assert.That((await PlanAsync(Me, December)).Kind, Is.EqualTo("future"));
    }
}
