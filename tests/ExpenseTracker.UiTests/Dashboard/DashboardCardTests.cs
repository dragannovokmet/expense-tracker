using ExpenseTracker.UiTests.Pages;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>US-DSH-01: the four cards of a month.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardCardTests : DashboardUiTestBase
{
    // TC-DSH-003.
    [Test]
    [Category("Smoke")]
    [Property("TestCase", "TC-DSH-003")]
    public async Task The_four_cards_show_how_the_current_month_is_going()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-11", 1700m);
        await SpendAsync(800m, food, "2026-12-01");
        await SpendAsync(50m, food, "2026-12-16");
        await SpendAsync(99m, food, "2026-11-30");
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Month).ToHaveTextAsync("December 2026");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.Used).ToHaveTextAsync("50.0% of the budget used, 54.8% of the month passed");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.Average).ToHaveTextAsync("KM 50.00");
        await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 56.66 a day left (15 days)");
        await Expect(Dashboard.StillToPay).ToHaveCountAsync(0);
    }

    // TC-DSH-004, equivalence partitions: the states of a planned item, and another currency.
    [Test]
    [Property("TestCase", "TC-DSH-004")]
    public async Task Only_unpaid_items_in_KM_lower_the_amount_per_day_and_never_what_remains()
    {
        var bills = await CategoryIdAsync("Bills");
        await Budgets.SetAsync("2026-12", 1700m);
        await SpendAsync(750m, bills);
        await Planned.SeedAsync("2026-12", "Rent", 300m, bills);
        await Planned.PayAsync(await Planned.SeedAsync("2026-12", "Power", 100m, bills), 100m, bills, day: "2026-12-10");
        await Planned.SkipAsync(await Planned.SeedAsync("2026-12", "Gym", 70m, bills));
        await Planned.SeedAsync("2026-12", "Insurance", 40m, bills, "EUR");
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 36.66 a day left (15 days)");
        await Expect(Dashboard.StillToPay).ToHaveTextAsync("After KM 300.00 still to pay");

        await Planned.SeedAsync("2026-12", "Heating", 600m, bills);
        await Dashboard.GotoAsync();

        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 0.00 a day left (15 days)");
        await Expect(Dashboard.StillToPay).ToHaveTextAsync("After KM 900.00 still to pay");
    }

    // TC-DSH-005, equivalence partitions: a past and a future month. The unpaid items must not bring the daily amount back.
    [Test]
    [Property("TestCase", "TC-DSH-005")]
    public async Task A_past_and_a_future_month_have_no_amount_per_day()
    {
        var bills = await CategoryIdAsync("Bills");
        await Budgets.SetAsync("2026-11", 1700m);
        await SpendAsync(900m, bills, "2026-11-10");
        await Planned.SeedAsync("2026-11", "Rent", 300m, bills);
        await Planned.SeedAsync("2027-01", "Rent", 300m, bills);
        await SetTodayAsync();

        await Dashboard.GotoAsync("2026-11");

        await Expect(Dashboard.Month).ToHaveTextAsync("November 2026");
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 900.00");
        await Expect(Dashboard.Used).ToHaveTextAsync("52.9% of the budget used");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 800.00");
        await Expect(Dashboard.Average).ToHaveTextAsync("KM 30.00");
        await Expect(Dashboard.NotStarted).ToHaveCountAsync(0);
        await HasNoAmountPerDayAsync();

        await Dashboard.GotoAsync("2027-01");

        await Expect(Dashboard.Month).ToHaveTextAsync("January 2027");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 0.00");
        await Expect(Dashboard.Used).ToHaveTextAsync("0.0% of the budget used");
        await Expect(Dashboard.NotStarted).ToHaveTextAsync("This month has not started yet.");
        await Expect(Dashboard.Average).ToHaveCountAsync(0);
        await HasNoAmountPerDayAsync();

        async Task HasNoAmountPerDayAsync()
        {
            await Expect(Dashboard.PerDay).ToHaveCountAsync(0);
            await Expect(Dashboard.StillToPay).ToHaveCountAsync(0);
        }
    }

    // TC-DSH-006, equivalence partitions: no overall budget, only one of a category. Control: the budget is set.
    [Test]
    [Property("TestCase", "TC-DSH-006")]
    public async Task A_month_without_an_overall_budget_says_so_and_leads_to_the_budget()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-12", 600m, food);
        await SpendAsync(850m, food);
        await Planned.SeedAsync("2026-12", "Rent", 300m, food);
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Budget).ToHaveTextAsync("No budget");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("No budget");
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.Average).ToHaveTextAsync("KM 50.00");
        await Expect(Dashboard.Used).ToHaveCountAsync(0);
        await Expect(Dashboard.PerDay).ToHaveCountAsync(0);
        await Expect(Dashboard.StillToPay).ToHaveCountAsync(0);

        await Expect(Dashboard.SetBudget).ToHaveTextAsync("Set budget");
        await Dashboard.SetBudget.ClickAsync();
        await BudgetPage.ShowsAsync("December 2026");
        await BudgetPage.SubmitAsync("Overall", "1700");
        await BudgetPage.WaitForSavedAsync();
        await Dashboard.GotoAsync();

        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 36.66 a day left (15 days)");
        await Expect(Dashboard.StillToPay).ToHaveTextAsync("After KM 300.00 still to pay");
    }

    // TC-DSH-006: a budget that starts next month is not the budget of this one.
    [Test]
    [Property("TestCase", "TC-DSH-006")]
    public async Task A_budget_that_starts_next_month_is_not_the_budget_of_this_one()
    {
        await Budgets.SetAsync("2027-01", 1700m);
        await SpendAsync(5m, await CategoryIdAsync("Food"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();
        await Expect(Dashboard.Budget).ToHaveTextAsync("No budget");

        await Dashboard.Next.ClickAsync();
        await Dashboard.ShowsAsync("January 2027");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
    }

    // TC-DSH-007, equivalence partitions. The control comes first: the same month without the other currencies.
    [Test]
    [Property("TestCase", "TC-DSH-007")]
    public async Task Other_currencies_change_no_amount_and_are_listed()
    {
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-12", 1700m);
        await SpendAsync(850m, food);
        await SetTodayAsync();

        await Dashboard.GotoAsync();
        await HasTheFiguresInKmAsync();
        await Expect(Dashboard.NotIncluded).ToHaveCountAsync(0);

        await SpendAsync(7m, food, currency: "USD");
        await SpendAsync(15m, food, currency: "EUR");
        await Dashboard.GotoAsync();

        await Expect(Dashboard.NotIncluded).ToHaveTextAsync("Not included: EUR 15.00, USD 7.00");
        await HasTheFiguresInKmAsync();

        async Task HasTheFiguresInKmAsync()
        {
            await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");
            await Expect(Dashboard.Used).ToHaveTextAsync("50.0% of the budget used, 54.8% of the month passed");
            await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 850.00");
            await Expect(Dashboard.Average).ToHaveTextAsync("KM 50.00");
            await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 56.66 a day left (15 days)");
        }
    }

    // TC-DSH-012: both pages are compared with written values, so the same mistake on both is found too.
    [Test]
    [Property("TestCase", "TC-DSH-012")]
    public async Task The_figures_follow_every_change_and_are_the_same_as_on_the_budget_page()
    {
        const string close = "Close to the limit: 80% or more is used.";
        var food = await CategoryIdAsync("Food");
        await Budgets.SetAsync("2026-12", 1700m);
        await Budgets.SetAsync("2026-12", 600m, food);
        var groceries = await SpendAsync(480m, food);
        var fuel = await SpendAsync(370m, await CategoryIdAsync("Fuel"));
        await SetTodayAsync();

        await BothPagesShowAsync(
            ("KM 1,700.00", "KM 850.00", "KM 850.00", "50.0%"), ("KM 600.00", "KM 480.00", "KM 120.00", "80.0%"));

        await Expenses.ChangeAmountAsync(groceries, 580m);
        await Expenses.DeleteAsync(fuel);
        await Budgets.SetAsync("2026-12", 1800m);

        await BothPagesShowAsync(
            ("KM 1,800.00", "KM 580.00", "KM 1,220.00", "32.2%"), ("KM 600.00", "KM 580.00", "KM 20.00", "96.6%"));

        async Task BothPagesShowAsync(
            (string Budget, string Spent, string Remaining, string Used) month,
            (string Budget, string Spent, string Remaining, string Used) category)
        {
            await Dashboard.GotoAsync();
            await Expect(Dashboard.Budget).ToHaveTextAsync(month.Budget);
            await Expect(Dashboard.Spent).ToHaveTextAsync(month.Spent);
            await Expect(Dashboard.Remaining).ToHaveTextAsync(month.Remaining);
            await Expect(Dashboard.Used).ToHaveTextAsync($"{month.Used} of the budget used, 54.8% of the month passed");
            var card = Dashboard.Category("Food");
            await Expect(card.Spent).ToHaveTextAsync($"{category.Spent} of {category.Budget}");
            await Expect(card.Left).ToHaveTextAsync($"{category.Remaining} left");
            await Expect(card.Used).ToHaveTextAsync($"{category.Used} used");
            await Expect(card.Warning).ToHaveTextAsync(close);

            await BudgetPage.GotoAsync();
            foreach (var (row, expected) in new[] { (BudgetPage.Overall, month), (BudgetPage.Category("Food"), category) })
            {
                await Expect(row.Amount).ToHaveTextAsync(expected.Budget);
                await Expect(row.Spent).ToHaveTextAsync(expected.Spent);
                await Expect(row.Remaining).ToHaveTextAsync(expected.Remaining);
                await Expect(row.Used).ToHaveTextAsync(expected.Used);
            }

            await Expect(BudgetPage.Category("Food").Warning).ToHaveTextAsync(close);
        }
    }

    // TC-DSH-013: the first user has data in the same month; the second one signs in and sees only their own.
    [Test]
    [Property("TestCase", "TC-DSH-013")]
    public async Task Only_the_data_of_the_signed_in_user_is_shown()
    {
        await SeedAsync("Boat", budget: 5000m, spent: 400m, planned: 70m);
        await CreateSignedInUserAsync();
        await SeedAsync("Kindergarten", budget: 1700m, spent: 850m, planned: 300m);
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");
        await Expect(Dashboard.StillToPay).ToHaveTextAsync("After KM 300.00 still to pay");
        await Expect(Dashboard.CategoryNames).ToHaveTextAsync(["Kindergarten"]);
        await Expect(Dashboard.SplitNames).ToHaveTextAsync(["Kindergarten"]);
        await Expect(Dashboard.ToPayDescriptions).ToHaveTextAsync(["Kindergarten bill"]);
        await Expect(Dashboard.LatestMerchants).ToHaveTextAsync(["Kindergarten shop"]);

        async Task SeedAsync(string category, decimal budget, decimal spent, decimal planned)
        {
            var id = await Categories.AddAsync(category);
            await Budgets.SetAsync("2026-12", budget);
            await Budgets.SetAsync("2026-12", budget, id);
            await Expenses.AddAsync(spent, id, date: "2026-12-05T12:00", merchant: $"{category} shop");
            await Planned.SeedAsync("2026-12", $"{category} bill", planned, id);
        }
    }

    // TC-DSH-014: the month of the dashboard goes with the user to the budget.
    [Test]
    [Property("TestCase", "TC-DSH-014")]
    public async Task The_links_open_a_new_expense_and_the_budget_of_the_same_month()
    {
        var form = new ExpenseFormPage(Page);
        await Budgets.SetAsync("2026-11", 1700m);
        await SetTodayAsync();
        await Dashboard.GotoAsync("2026-11");

        await Dashboard.AddExpense.ClickAsync();
        await Expect(form.Heading).ToBeVisibleAsync();
        await Expect(form.Amount).ToHaveValueAsync("");
        await Page.GoBackAsync();
        await Dashboard.ShowsAsync("November 2026");

        await Dashboard.EditBudget.ClickAsync();
        await BudgetPage.ShowsAsync("November 2026");
        await Expect(BudgetPage.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
    }

    // TC-DSH-014: "Set budget" of an empty past month must not lead to the current one.
    [Test]
    [Property("TestCase", "TC-DSH-014")]
    public async Task Set_budget_of_an_empty_month_opens_the_budget_of_that_month()
    {
        await SetTodayAsync();
        await Dashboard.GotoAsync("2026-11");
        await Expect(Dashboard.EmptyMessage).ToHaveTextAsync("Nothing here yet for November 2026.");

        await Dashboard.SetBudget.ClickAsync();

        await BudgetPage.ShowsAsync("November 2026");
        await Expect(BudgetPage.NoBudgetMessage).ToBeVisibleAsync();
    }

    // TC-DSH-015, boundary values around 80% and 100% of 1000.00.
    [TestCase("799.99", null, "KM 200.01")]
    [TestCase("800.00", "Close to the limit: 80% or more is used.", "KM 200.00")]
    [TestCase("1000.00", "The budget is used up.", "KM 0.00")]
    [TestCase("1000.01", "Over the budget.", "Over by KM 0.01")]
    [Property("TestCase", "TC-DSH-015")]
    public async Task The_remaining_card_warns_at_80_and_100_percent(string spent, string? warning, string remaining)
    {
        await Budgets.SetAsync("2026-12", 1000m);
        await SpendAsync(decimal.Parse(spent, System.Globalization.CultureInfo.InvariantCulture), await CategoryIdAsync("Food"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Remaining).ToHaveTextAsync(remaining);
        if (warning is null)
        {
            await Expect(Dashboard.Warning).ToHaveCountAsync(0);
        }
        else
        {
            await Expect(Dashboard.Warning).ToHaveTextAsync(warning);
        }
    }

    // TC-DSH-015: over the budget, by the smallest amount (the percentage is cut) and by more.
    [TestCase(1000, "1000.01", "Over by KM 0.01", "100.0%")]
    [TestCase(1700, "1850.00", "Over by KM 150.00", "108.8%")]
    [Property("TestCase", "TC-DSH-015")]
    public async Task Over_the_budget_nothing_is_left_per_day(int budget, string spent, string remaining, string used)
    {
        await Budgets.SetAsync("2026-12", budget);
        await SpendAsync(decimal.Parse(spent, System.Globalization.CultureInfo.InvariantCulture), await CategoryIdAsync("Food"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Remaining).ToHaveTextAsync(remaining);
        await Expect(Dashboard.Used).ToHaveTextAsync($"{used} of the budget used, 54.8% of the month passed");
        await Expect(Dashboard.PerDay).ToHaveTextAsync("KM 0.00 a day left (15 days)");
    }
}
