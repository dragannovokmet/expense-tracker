using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>Automatic accessibility check, phone width and keyboard of the dashboard (risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardAccessibilityTests : DashboardUiTestBase
{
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
        await Expect(Dashboard.SplitRows).ToHaveCountAsync(4);
        await Expect(Dashboard.ToPayDescriptions).ToHaveCountAsync(1);
        await Expect(Dashboard.LatestMerchants).ToHaveCountAsync(5);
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

    // TC-DSH-025, error guessing: the longest name of a category, long texts and large amounts on a phone.
    [Test]
    [Property("TestCase", "TC-DSH-025")]
    public async Task The_dashboard_fits_the_width_of_a_phone()
    {
        await Page.SetViewportSizeAsync(390, 844);
        var longest = await Categories.AddAsync(new string('W', 30));
        await Budgets.SetAsync("2026-12", 999_999.99m);
        await Budgets.SetAsync("2026-12", 999_999.99m, longest);
        await Expenses.AddAsync(999_999.99m, longest, date: "2026-12-05T12:00",
            merchant: "Supermarket on the corner of the main street", description: "Everything for the kitchen and for the bathroom");
        await SpendAsync(999_999.99m, longest);
        await Planned.SeedAsync("2026-12", "Kasko insurance for the car", 999_999.99m, longest, date: "2026-12-20");
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 1,999,999.98");
        await Page.AssertNothingWiderThanTheScreenAsync();
        await Dashboard.LatestList.AssertColumnNamesAreInOneLineAsync();
        foreach (var element in new[]
        {
            Dashboard.Budget, Dashboard.Spent, Dashboard.Remaining, Dashboard.Average, Dashboard.AddExpense, Dashboard.EditBudget,
            Dashboard.ToPay("Kasko insurance for the car").Pay, Dashboard.AllPlanned, Dashboard.AllExpenses,
        })
        {
            await element.AssertCanBeSeenWholeAsync();
        }

        // The cards are two by two: Budget and Spent, and under them Remaining and Daily average.
        var tops = new List<float>();
        foreach (var figure in new[] { Dashboard.Budget, Dashboard.Spent, Dashboard.Remaining, Dashboard.Average })
        {
            tops.Add((await figure.BoundingBoxAsync())!.Y);
        }

        Assert.That(tops[1], Is.EqualTo(tops[0]).Within(1));
        Assert.That(tops[2], Is.GreaterThan(tops[1] + 10));
        Assert.That(tops[3], Is.EqualTo(tops[2]).Within(1));

        await Page.AssertNoAccessibilityViolationsAsync("dashboard on a phone");
    }

    // TC-DSH-025, error guessing: only the keyboard, from Next to the form that pays an item of the next month.
    [Test]
    [Property("TestCase", "TC-DSH-025")]
    public async Task An_item_of_the_next_month_can_be_paid_with_the_keyboard_only()
    {
        await Planned.SeedAsync("2027-01", "Rent", 300m, await CategoryIdAsync("Bills"));
        await SetTodayAsync();
        await Dashboard.GotoAsync();
        await Dashboard.Next.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Dashboard.ShowsAsync("January 2027");
        await Expect(Dashboard.Next).ToBeFocusedAsync();

        // From here Tab passes "Set budget" and "Add expense" and comes to Pay.
        foreach (var stop in new[] { Dashboard.SetBudget, Dashboard.AddExpense, Dashboard.ToPay("Rent").Pay })
        {
            await Page.Keyboard.PressAsync("Tab");
            await Expect(stop).ToBeFocusedAsync();
        }

        await Page.Keyboard.PressAsync("Enter");
        await new PayPlannedPage(Page).ShownAsync();
    }
}
