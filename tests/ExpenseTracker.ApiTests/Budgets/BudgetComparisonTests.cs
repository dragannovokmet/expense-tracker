using System.Globalization;

namespace ExpenseTracker.ApiTests.Budgets;

/// <summary>US-BUD-02 and US-BUD-03: what counts towards a budget, and the numbers and states that follow.</summary>
public sealed class BudgetComparisonTests : BudgetApiTestBase
{
    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    // TC-BUD-014 (AC1, AC2, AC14) and TC-BUD-022 (US-BUD-03/AC1 to AC5), boundary values.
    [TestCase("1700", null, "1700", "0.0", "withinLimit")]
    [TestCase("1700", "425.00", "1275.00", "25.0", "withinLimit")]
    [TestCase("1700", "1850.00", "-150.00", "108.8", "over")]
    [TestCase("1000", "799.99", "200.01", "79.9", "withinLimit")]
    [TestCase("1000", "800.00", "200.00", "80.0", "closeToLimit")]
    [TestCase("1000", "999.99", "0.01", "99.9", "closeToLimit")]
    [TestCase("1000", "1000.00", "0.00", "100.0", "usedUp")]
    [TestCase("1000", "1000.01", "-0.01", "100.0", "over")]
    public async Task Spending_gives_the_remaining_amount_the_used_part_and_the_state(
        string budget, string? spent, string remaining, string used, string state)
    {
        await SetOkAsync(Me, "2026-10", M(budget));
        if (spent is not null)
        {
            await SpendAsync(Me, await CategoryIdAsync(Me, "Food"), M(spent));
        }

        var overall = (await BudgetAsync(Me, "2026-10")).Overall;

        Assert.That(overall, Is.EqualTo(new Summary(M(budget), M(spent ?? "0"), M(remaining), M(used), state)));
    }

    // TC-BUD-015 (AC3, AC4, AC12, AC13) and TC-BUD-036 (AC20), equivalence partitions.
    [Test]
    public async Task A_category_budget_counts_its_category_and_the_overall_budget_counts_all()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var fuel = await CategoryIdAsync(Me, "Fuel");
        var health = await CategoryIdAsync(Me, "Health");
        var bills = await CategoryIdAsync(Me, "Bills");
        var travel = await CategoryIdAsync(Me, "Travel");
        await SetOkAsync(Me, "2026-10", 1000m);
        await SetOkAsync(Me, "2026-10", 300m, food);
        await SetOkAsync(Me, "2026-10", 200m, health);
        await SpendAsync(Me, food, 100m);
        await SpendAsync(Me, fuel, 50m);
        await SpendAsync(Me, travel, 25m);
        await SpendAsync(Me, bills, 5m, currency: "EUR");
        await ArchiveCategoryAsync(Me, travel);

        var budget = await BudgetAsync(Me, "2026-10");

        // By name; "Clothing", "Entertainment", "Housing" and "Other" have neither a budget nor an expense.
        Assert.That(budget.Names, Is.EqualTo(new[] { "Bills", "Food", "Fuel", "Health", "Travel" }));
        Assert.That(budget.Overall.Spent, Is.EqualTo(175m));
        Assert.That((budget["Food"].Spent, budget["Food"].Remaining), Is.EqualTo((100m, (decimal?)200m)));
        Assert.That(
            (budget["Health"].Spent, budget["Health"].Remaining, budget["Health"].UsedPercent),
            Is.EqualTo((0m, (decimal?)200m, (decimal?)0.0m)));
        Assert.That((budget["Fuel"].Spent, budget["Fuel"].Amount, budget["Fuel"].State),
            Is.EqualTo((50m, (decimal?)null, (string?)null)));
        Assert.That(budget["Bills"].Spent, Is.EqualTo(0m));
        Assert.That((budget["Travel"].Spent, budget["Travel"].IsArchived), Is.EqualTo((25m, true)));
    }

    // TC-BUD-016 (AC5), equivalence partitions per currency.
    [Test]
    public async Task Other_currencies_are_not_included_and_are_listed()
    {
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 1000m);
        await SpendAsync(Me, food, 100m);
        await SpendAsync(Me, food, 15m, currency: "EUR");
        await SpendAsync(Me, food, 5m, currency: "EUR");
        await SpendAsync(Me, food, 20m, currency: "USD");
        await SpendAsync(Me, food, 40m, "2026-11-15");

        var october = await BudgetAsync(Me, "2026-10");

        Assert.That((october.Overall.Spent, october.Overall.UsedPercent), Is.EqualTo((100m, (decimal?)10.0m)));
        Assert.That(october.NotIncluded, Is.EqualTo(new[] { new Sum("EUR", 20m), new Sum("USD", 20m) }));
        Assert.That((await BudgetAsync(Me, "2026-11")).NotIncluded, Is.Empty);
    }

    // TC-BUD-017 (AC6).
    [Test]
    public async Task A_month_without_an_overall_budget_shows_what_was_spent_and_the_category_budgets()
    {
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 1700m);
        await SetOkAsync(Me, "2026-09", 50m, food);
        await SpendAsync(Me, food, 40m, "2026-09-15");

        var september = await BudgetAsync(Me, "2026-09");

        Assert.That(september.Overall, Is.EqualTo(new Summary(null, 40m, null, null, null)));
        Assert.That((september["Food"].UsedPercent, september["Food"].State),
            Is.EqualTo(((decimal?)80.0m, "closeToLimit")));
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.Amount, Is.EqualTo(1700m));
    }

    // TC-BUD-018 (AC7), state transitions: the numbers follow every change of an expense.
    [Test]
    public async Task The_comparison_follows_every_change_of_an_expense()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var fuel = await CategoryIdAsync(Me, "Fuel");
        await SetOkAsync(Me, "2026-10", 1000m);
        await SetOkAsync(Me, "2026-10", 300m, food);
        var id = await SpendAsync(Me, food, 100m);
        await AssertSpentAsync(100m, 100m);

        await ChangeAsync(id, food, 150m, "BAM", "2026-10-15");
        await AssertSpentAsync(150m, 150m);
        await ChangeAsync(id, fuel, 150m, "BAM", "2026-10-15");
        await AssertSpentAsync(150m, 0m);
        await ChangeAsync(id, fuel, 150m, "EUR", "2026-10-15");
        await AssertSpentAsync(0m, 0m);
        await ChangeAsync(id, food, 150m, "BAM", "2026-10-15");
        await AssertSpentAsync(150m, 150m);
        await ChangeAsync(id, food, 150m, "BAM", "2026-09-15");
        await AssertSpentAsync(0m, 0m);
        await ChangeAsync(id, food, 150m, "BAM", "2026-10-15");
        await AssertSpentAsync(150m, 150m);
        Assert.That((await DeleteExpenseAsync(Me, id)).Status, Is.EqualTo(204));
        await AssertSpentAsync(0m, 0m);
    }

    // TC-BUD-019 (AC8), boundary values: a month is by local date, with the budget valid in it.
    [Test]
    public async Task A_month_counts_its_local_days_and_has_its_own_budget()
    {
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-09", 1000m);
        await SetOkAsync(Me, "2026-11", 2000m);
        foreach (var (amount, date) in new[]
        {
            (1m, "2026-09-30T23:59"), (2m, "2026-10-01T00:00"),
            (4m, "2026-10-31T23:59"), (8m, "2026-11-01T00:30"), // 31 October in UTC
        })
        {
            await AddExpenseOkAsync(Me, Body(food, amount, "BAM", date, "Cash"));
        }

        foreach (var (month, amount, spent) in new[]
        {
            ("2026-09", 1000m, 1m), ("2026-10", 1000m, 6m), ("2026-11", 2000m, 8m),
        })
        {
            var overall = (await BudgetAsync(Me, month)).Overall;

            Assert.That((overall.Amount, overall.Spent), Is.EqualTo(((decimal?)amount, spent)), month);
        }
    }

    // TC-BUD-025 (US-BUD-03/AC7), decision table: each budget has its own state.
    [TestCase(1000, 100, "withinLimit", "over")]
    [TestCase(100, 1000, "over", "withinLimit")]
    public async Task Every_budget_has_its_own_state(int overall, int foodBudget, string overallState, string foodState)
    {
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", overall);
        await SetOkAsync(Me, "2026-10", foodBudget, food);
        await SpendAsync(Me, food, 150m);

        var budget = await BudgetAsync(Me, "2026-10");

        Assert.That((budget.Overall.State, budget["Food"].State), Is.EqualTo((overallState, foodState)));
    }

    // TC-BUD-026 (US-BUD-03/AC8), state transitions.
    [Test]
    public async Task A_warning_disappears_when_its_reason_is_gone()
    {
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 1000m);
        await SpendAsync(Me, food, 700m);
        var second = await SpendAsync(Me, food, 100m);
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.State, Is.EqualTo("closeToLimit"));

        Assert.That((await DeleteExpenseAsync(Me, second)).Status, Is.EqualTo(204));
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.State, Is.EqualTo("withinLimit"));

        await SpendAsync(Me, food, 100m);
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.State, Is.EqualTo("closeToLimit"));

        await SetOkAsync(Me, "2026-10", 1001m);
        var raised = (await BudgetAsync(Me, "2026-10")).Overall;
        Assert.That((raised.State, raised.UsedPercent), Is.EqualTo(("withinLimit", (decimal?)79.9m)));
    }

    // TC-BUD-028 (AC11), two users with expenses in the same month and category.
    [Test]
    public async Task Spending_of_another_user_is_not_counted()
    {
        var other = await NewUserAsync();
        var mine = await CategoryIdAsync(Me, "Food");
        var theirs = await CategoryIdAsync(other, "Food");
        foreach (var (user, category, amount) in new[] { (Me, mine, 100m), (other, theirs, 250m) })
        {
            await SetOkAsync(user, "2026-10", 1000m);
            await SetOkAsync(user, "2026-10", 300m, category);
            await SpendAsync(user, category, amount);
        }

        foreach (var (user, amount) in new[] { (Me, 100m), (other, 250m) })
        {
            var budget = await BudgetAsync(user, "2026-10");

            Assert.That((budget.Overall.Spent, budget["Food"].Spent), Is.EqualTo((amount, amount)));
        }
    }

    // TC-BUD-033 (AC17), state transitions: an archived category with a budget is compared like any other.
    [Test]
    public async Task An_archived_category_with_a_budget_is_listed_and_marked()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var travel = await CategoryIdAsync(Me, "Travel");
        await SetOkAsync(Me, "2026-10", 1000m);
        await SetOkAsync(Me, "2026-10", 100m, travel);
        await SetOkAsync(Me, "2026-10", 300m, food);
        await SpendAsync(Me, travel, 150m);
        await SpendAsync(Me, food, 50m);

        await ArchiveCategoryAsync(Me, travel);
        var archived = await BudgetAsync(Me, "2026-10");

        Assert.That(archived.Names, Is.EqualTo(new[] { "Food", "Travel" }));
        Assert.That(archived.Overall.Spent, Is.EqualTo(200m));
        Assert.That((archived["Travel"].Spent, archived["Travel"].State, archived["Travel"].IsArchived),
            Is.EqualTo((150m, "over", true)));
        Assert.That(archived["Food"].IsArchived, Is.False);

        Assert.That((await Me.Api.PostAsync($"/api/categories/{travel}/restore")).Status, Is.EqualTo(204));
        var restored = (await BudgetAsync(Me, "2026-10"))["Travel"];
        Assert.That((restored.Spent, restored.State, restored.IsArchived), Is.EqualTo((150m, "over", false)));
    }

    private async Task ChangeAsync(string id, string categoryId, decimal amount, string currency, string day)
    {
        var body = ChangeBody(categoryId, await CurrentVersionAsync(Me, id), amount, day + "T12:00", "Cash");
        body["currency"] = currency;

        var response = await ChangeExpenseAsync(Me, id, body);
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
    }

    private async Task AssertSpentAsync(decimal overall, decimal food)
    {
        var budget = await BudgetAsync(Me, "2026-10");

        Assert.That((budget.Overall.Spent, budget["Food"].Spent), Is.EqualTo((overall, food)));
    }
}
