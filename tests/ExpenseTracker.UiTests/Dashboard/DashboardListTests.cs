using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>US-DSH-03: what is still to pay and the latest expenses.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardListTests : DashboardUiTestBase
{
    // TC-DSH-021, boundary values (six, five and no items to pay) and equivalence partitions (planned, paid, skipped).
    [Test]
    [Property("TestCase", "TC-DSH-021")]
    public async Task The_first_five_unpaid_items_are_listed_in_the_order_of_the_plan()
    {
        var bills = await CategoryIdAsync("Bills");
        // Added in another order than the one of the plan (by date, without a date last).
        var haircut = await Planned.SeedAsync("2026-12", "Haircut", 25m, bills);
        var phone = await Planned.SeedAsync("2026-12", "Phone", 30m, bills, date: "2026-12-23");
        var rent = await Planned.SeedAsync("2026-12", "Rent", 300m, bills, date: "2026-12-10");
        var water = await Planned.SeedAsync("2026-12", "Water", 20m, bills, date: "2026-12-22");
        var insurance = await Planned.SeedAsync("2026-12", "Insurance", 40m, bills, "EUR", "2026-12-20");
        var power = await Planned.SeedAsync("2026-12", "Power", 80m, bills, date: "2026-12-21");
        await Planned.PayAsync(await Planned.SeedAsync("2026-12", "Kasko", 122.54m, bills, date: "2026-12-01"), 122.54m, bills, day: "2026-12-02");
        await Planned.SkipAsync(await Planned.SeedAsync("2026-12", "Gym", 40m, bills, date: "2026-12-02"));
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.ToPayDescriptions).ToHaveTextAsync(["Rent", "Insurance", "Power", "Water", "Phone"]);
        await Expect(Dashboard.ToPayMore).ToHaveTextAsync("Showing 5 of 6");
        await Expect(Dashboard.ToPay("Insurance").Date).ToHaveTextAsync("2026-12-20");
        await Expect(Dashboard.ToPay("Insurance").Amount).ToHaveTextAsync("EUR 40.00");
        await Expect(Dashboard.ToPay("Insurance").Pay).ToHaveTextAsync("Pay");
        await Expect(Dashboard.NothingToPay).ToHaveCountAsync(0);

        await Planned.SkipAsync(rent);
        await Dashboard.GotoAsync();

        await Expect(Dashboard.ToPayDescriptions).ToHaveTextAsync(["Insurance", "Power", "Water", "Phone", "Haircut"]);
        await Expect(Dashboard.ToPayMore).ToHaveCountAsync(0);
        await Expect(Dashboard.ToPay("Haircut").Amount).ToHaveTextAsync("KM 25.00");
        await Expect(Dashboard.ToPay("Haircut").Date).ToHaveCountAsync(0);

        foreach (var id in new[] { insurance, power, water, phone, haircut })
        {
            await Planned.SkipAsync(id);
        }

        await Dashboard.GotoAsync();

        await Expect(Dashboard.NothingToPay).ToHaveTextAsync("Nothing left to pay.");
        await Expect(Dashboard.ToPayDescriptions).ToHaveCountAsync(0);
    }

    // TC-DSH-021: the link opens the plan of the month on the screen, not of the current one.
    [Test]
    [Property("TestCase", "TC-DSH-021")]
    public async Task All_planned_expenses_opens_the_plan_of_the_same_month()
    {
        await Planned.SeedAsync("2026-11", "Rent", 300m, await CategoryIdAsync("Bills"));
        await SetTodayAsync();
        await Dashboard.GotoAsync("2026-11");

        await Expect(Dashboard.AllPlanned).ToHaveTextAsync("All planned expenses");
        await Dashboard.AllPlanned.ClickAsync();

        await new PlannedPage(Page).ShowsAsync("November 2026");
    }

    // TC-DSH-022, state transitions (planned to paid) in a past, the current and a future month. The payment is of today,
    // so it counts in December, whatever the month of the item.
    [Test]
    [Property("TestCase", "TC-DSH-022")]
    public async Task Paying_from_the_dashboard_counts_in_the_month_of_the_payment()
    {
        var (plan, pay) = (new PlannedPage(Page), new PayPlannedPage(Page));
        var bills = await CategoryIdAsync("Bills");
        await SpendAsync(850m, bills);
        await Planned.SeedAsync("2026-11", "November bill", 300m, bills);
        await Planned.SeedAsync("2026-12", "December bill", 50m, bills);
        await Planned.SeedAsync("2027-01", "January bill", 122.54m, bills);
        await SetTodayAsync();

        // Control: Cancel pays nothing.
        await Dashboard.GotoAsync("2026-12");
        await Dashboard.ToPay("December bill").Pay.ClickAsync();
        await pay.ShownAsync();
        await pay.Form.CancelButton.ClickAsync();
        await plan.ShowsAsync("December 2026");
        await Dashboard.GotoAsync("2026-12");
        await Expect(Dashboard.ToPayDescriptions).ToHaveTextAsync(["December bill"]);
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 850.00");

        await PayAsync("2026-11", "November 2026", "November bill", "300.00");
        await PayAsync("2026-12", "December 2026", "December bill", "50.00");
        await PayAsync("2027-01", "January 2027", "January bill", "122.54");

        foreach (var (month, spent) in new[] { ("2026-11", "KM 0.00"), ("2026-12", "KM 1,322.54"), ("2027-01", "KM 0.00") })
        {
            await Dashboard.GotoAsync(month);
            await Expect(Dashboard.NothingToPay).ToBeVisibleAsync();
            await Expect(Dashboard.Spent).ToHaveTextAsync(spent);
        }

        async Task PayAsync(string month, string monthText, string description, string amount)
        {
            await Dashboard.GotoAsync(month);
            await Dashboard.ToPay(description).Pay.ClickAsync();
            await pay.ShownAsync();
            await Expect(pay.Form.Description).ToHaveValueAsync(description);
            await Expect(pay.Form.Amount).ToHaveValueAsync(amount);
            await Expect(pay.Form.DateAndTime).ToHaveValueAsync(new Regex("^2026-12-17T"));
            await pay.Form.SaveButton.ClickAsync();
            await plan.ShowsAsync(monthText);
            await Expect(plan.Row(description).State).ToHaveTextAsync("Paid");
        }
    }

    // TC-DSH-023, boundary values: seven expenses and six, the first moment of the month, two with the same date.
    [Test]
    [Property("TestCase", "TC-DSH-023")]
    public async Task The_six_newest_expenses_of_the_month_are_listed()
    {
        var food = await CategoryIdAsync("Food");
        // Not added in the order of their dates, so an order of entry would be noticed.
        var bingo = await Expenses.AddAsync(15m, food, "EUR", "2026-12-16T14:05", merchant: "Bingo", description: "Weekly");
        await AddAsync("Previous month", "2026-11-30T23:59");
        await AddAsync("First moment", "2026-12-01T00:00");
        await AddAsync("Same date, first", "2026-12-12T12:00");
        await AddAsync("Same date, later", "2026-12-12T12:00");
        var eighth = await AddAsync("Eighth", "2026-12-08T12:00");
        await AddAsync("Fifth", "2026-12-05T12:00");
        await AddAsync("Tenth", "2026-12-10T12:00");
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.LatestMerchants)
            .ToHaveTextAsync(["Bingo", "Same date, later", "Same date, first", "Tenth", "Eighth", "Fifth"]);
        var first = Dashboard.Latest("Bingo");
        await Expect(first.Date).ToHaveTextAsync("2026-12-16 14:05");
        await Expect(first.Description).ToHaveTextAsync("Weekly");
        await Expect(first.Category).ToHaveTextAsync("Food");
        await Expect(first.Amount).ToHaveTextAsync("EUR 15.00");
        await Expect(Dashboard.NoExpenses).ToHaveCountAsync(0);

        await first.Date.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses/{bingo}");
        await Page.GoBackAsync();
        await Dashboard.ShowsAsync("December 2026");
        await Dashboard.AllExpenses.ClickAsync();
        await Expect(new ExpensesPage(Page).Title).ToBeVisibleAsync();

        await Expenses.DeleteAsync(eighth);
        await Dashboard.GotoAsync();

        await Expect(Dashboard.LatestMerchants)
            .ToHaveTextAsync(["Bingo", "Same date, later", "Same date, first", "Tenth", "Fifth", "First moment"]);

        Task<Guid> AddAsync(string merchant, string date) => Expenses.AddAsync(10m, food, date: date, merchant: merchant);
    }

    // TC-DSH-023, boundary values: a month with a budget and no expenses, between the last minute of the month before and
    // the first of the month after.
    [Test]
    [Property("TestCase", "TC-DSH-023")]
    public async Task A_month_without_expenses_says_so()
    {
        await Budgets.SetAsync("2026-10", 1700m);
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-09-30T23:59");
        await Expenses.AddAsync(10m, food, date: "2026-11-01T00:00");
        await SetTodayAsync();

        await Dashboard.GotoAsync("2026-10");

        await Expect(Dashboard.NoExpenses).ToHaveTextAsync("No expenses in October 2026.");
        await Expect(Dashboard.LatestMerchants).ToHaveCountAsync(0);
    }
}
