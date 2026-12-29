using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>US-DSH-01: which month is shown, an empty month, and a failed or slow answer.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardMonthTests : DashboardUiTestBase
{
    // TC-DSH-001, equivalence partitioning: signed in.
    [Test]
    [Property("TestCase", "TC-DSH-001")]
    public async Task The_start_page_and_the_app_name_open_the_dashboard_of_the_current_month()
    {
        var appName = new NavBar(Page).AppName;
        await SetTodayAsync();

        await Dashboard.GotoAsync();
        await Expect(Dashboard.Month).ToHaveTextAsync("December 2026");

        await new NavBar(Page).ExpensesLink.ClickAsync();
        await Expect(new ExpensesPage(Page).Title).ToBeVisibleAsync();
        await appName.ClickAsync();
        await Dashboard.ShowsAsync("December 2026");

        await Dashboard.GotoAsync("2026-11");
        await Expect(Dashboard.Month).ToHaveTextAsync("November 2026");
        await appName.ClickAsync();
        await Dashboard.ShowsAsync("December 2026");
    }

    // TC-DSH-009, boundary values: the month is in the address, so it survives a reload and Back.
    [Test]
    [Property("TestCase", "TC-DSH-009")]
    public async Task The_month_is_in_the_address()
    {
        await SetTodayAsync();
        await Dashboard.GotoAsync();

        await Dashboard.Next.ClickAsync();
        await Dashboard.ShowsAsync("January 2027");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/?month=2027-01");

        await Page.ReloadAsync();
        await Dashboard.ShowsAsync("January 2027");

        await Page.GoBackAsync();
        await Dashboard.ShowsAsync("December 2026");

        await Dashboard.Previous.ClickAsync();
        await Dashboard.ShowsAsync("November 2026");
    }

    // TC-DSH-009, boundary values and equivalence partitions: the first and the last month, and values that are not a month.
    [TestCase("2000-01", "January 2000", false, true)]
    [TestCase("2100-12", "December 2100", true, false)]
    [TestCase("1999-12", "December 2026", true, true)]
    [TestCase("2101-01", "December 2026", true, true)]
    [TestCase("2026-13", "December 2026", true, true)]
    [TestCase("abc", "December 2026", true, true)]
    [Property("TestCase", "TC-DSH-009")]
    public async Task An_address_with_a_month_that_is_not_valid_opens_the_current_one(
        string value, string monthText, bool previous, bool next)
    {
        await SetTodayAsync();

        await Dashboard.GotoAsync(value);

        await Expect(Dashboard.Month).ToHaveTextAsync(monthText);
        await Expect(Dashboard.LoadError).ToHaveCountAsync(0);
        await Expect(Dashboard.Previous).ToBeEnabledAsync(new() { Enabled = previous });
        await Expect(Dashboard.Next).ToBeEnabledAsync(new() { Enabled = next });
    }

    // TC-DSH-010, error guessing: a double click moves one month only, and the figures stay under their own month.
    [Test]
    [Property("TestCase", "TC-DSH-010")]
    public async Task A_slow_month_never_mixes_figures()
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await Budgets.SetAsync("2027-01", 2000m);
        await SetTodayAsync();
        await Dashboard.GotoAsync();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var other = 0;
        await Page.RouteAsync(url => url.Contains("/api/") && url.Contains("month="), async route =>
        {
            if (route.Request.Url.Contains("month=2027-01"))
            {
                asked.TrySetResult();
                await release.Task;
            }
            else
            {
                Interlocked.Increment(ref other);
            }

            await route.ContinueAsync();
        });

        await Dashboard.Next.DblClickAsync();
        // With a limit: a page that sends no request must fail the test, not hang it.
        await asked.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));

        await Expect(Dashboard.Results).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(Dashboard.Month).ToHaveTextAsync("December 2026");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");

        release.SetResult();

        await Dashboard.ShowsAsync("January 2027");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 2,000.00");
        Assert.That(Volatile.Read(ref other), Is.Zero, "The second click must not ask for another month.");
    }

    // TC-DSH-010, error guessing: the answer of a month that was left in the meantime comes too late and is dropped.
    [Test]
    [Property("TestCase", "TC-DSH-010")]
    public async Task A_late_answer_does_not_replace_the_month_the_user_went_back_to()
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await Budgets.SetAsync("2027-01", 2000m);
        await SetTodayAsync();
        await Dashboard.GotoAsync();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync(url => url.Contains("/api/") && url.Contains("month=2027-01"), async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        var lateBudget = Page.WaitForResponseAsync(r => r.Url.Contains("/api/budgets?month=2027-01"));
        var latePlan = Page.WaitForResponseAsync(r => r.Url.Contains("/api/planned-expenses?month=2027-01"));

        await Dashboard.Next.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/?month=2027-01");
        await Expect(Dashboard.Results).ToHaveAttributeAsync("aria-busy", "true");
        await Page.GoBackAsync();
        await Dashboard.ShowsAsync("December 2026");

        release.SetResult();
        await (await lateBudget).FinishedAsync();
        await (await latePlan).FinishedAsync();
        // The page gets the answers a moment after the browser has them. Two frames later it has drawn what it does with them.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/");
        await Expect(Dashboard.Month).ToHaveTextAsync("December 2026");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
    }

    // TC-DSH-011, error guessing: one part that cannot be loaded is enough, and nothing is shown.
    [TestCase("budgets")]
    [TestCase("planned-expenses")]
    [TestCase("expenses")]
    [TestCase("categories")]
    [Property("TestCase", "TC-DSH-011")]
    public async Task A_dashboard_that_cannot_be_loaded_shows_no_figures_and_Try_again_shows_it(string part)
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await SetTodayAsync();
        var failing = true;
        await Page.RouteAsync($"**/api/{part}?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Dashboard.OpenAsync();

        await Expect(Dashboard.LoadError)
            .ToContainTextAsync("Could not load the dashboard. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Dashboard.RetryButton).ToHaveTextAsync("Try again");
        await Expect(Dashboard.Results).ToHaveCountAsync(0);

        failing = false;
        await Dashboard.RetryButton.ClickAsync();

        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 1,700.00");
        await Expect(Dashboard.LoadError).ToHaveCountAsync(0);
    }

    // TC-DSH-011, error guessing: the next month fails while this one is on the screen. The message belongs to the new
    // month, and no figure of the old one stays.
    [Test]
    [Property("TestCase", "TC-DSH-011")]
    public async Task When_the_next_month_cannot_be_loaded_its_name_and_no_figures_are_shown()
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await Budgets.SetAsync("2027-01", 2000m);
        await SetTodayAsync();
        await Dashboard.GotoAsync();
        var failing = true;
        await Page.RouteAsync("**/api/budgets?month=2027-01", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Dashboard.Next.ClickAsync();

        await Expect(Dashboard.LoadError).ToContainTextAsync("Could not load the dashboard. Try again.");
        await Expect(Dashboard.Month).ToHaveTextAsync("January 2027");
        await Expect(Dashboard.Results).ToHaveCountAsync(0);

        failing = false;
        await Dashboard.RetryButton.ClickAsync();

        await Dashboard.ShowsAsync("January 2027");
        await Expect(Dashboard.Budget).ToHaveTextAsync("KM 2,000.00");
    }

    // TC-DSH-016, equivalence partitioning: nothing at all in the month.
    [Test]
    [Property("TestCase", "TC-DSH-016")]
    public async Task An_empty_month_says_so_and_offers_the_first_steps()
    {
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.EmptyMessage).ToHaveTextAsync("Nothing here yet for December 2026.");
        await Expect(Dashboard.Cards).ToHaveCountAsync(0);
        await Expect(Dashboard.SetBudget).ToHaveTextAsync("Set budget");
        await Expect(Dashboard.AddExpense).ToHaveTextAsync("Add expense");

        await Dashboard.AddExpense.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses/new");
        await Page.GoBackAsync();
        await Dashboard.ShowsAsync("December 2026");
        await Dashboard.SetBudget.ClickAsync();
        await BudgetPage.ShowsAsync("December 2026");
    }

    // TC-DSH-016, the controls: any one of these is enough, and the month is not empty.
    [TestCase("overall budget")]
    [TestCase("budget of a category")]
    [TestCase("expense in EUR")]
    [TestCase("planned item")]
    [TestCase("skipped item")]
    [Property("TestCase", "TC-DSH-016")]
    public async Task A_month_with_anything_in_it_is_not_empty(string what)
    {
        var food = await CategoryIdAsync("Food");
        await (what switch
        {
            "overall budget" => Budgets.SetAsync("2026-12", 1700m),
            "budget of a category" => Budgets.SetAsync("2026-12", 100m, food),
            "expense in EUR" => SpendAsync(5m, food, currency: "EUR"),
            "planned item" => Planned.SeedAsync("2026-12", "Rent", 300m, food),
            _ => SeedSkippedAsync(),
        });
        await SetTodayAsync();

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Cards).ToBeVisibleAsync();
        await Expect(Dashboard.EmptyMessage).ToHaveCountAsync(0);
        await Expect(Dashboard.Spent).ToHaveTextAsync("KM 0.00");
        await Expect(Dashboard.Average).ToHaveTextAsync("KM 0.00");
        if (what == "overall budget")
        {
            await Expect(Dashboard.Used).ToHaveTextAsync("0.0% of the budget used, 54.8% of the month passed");
            await Expect(Dashboard.Remaining).ToHaveTextAsync("KM 1,700.00");
        }

        async Task SeedSkippedAsync() => await Planned.SkipAsync(await Planned.SeedAsync("2026-12", "Gym", 70m, food));
    }

    // TC-DSH-025, US-DSH-01/AC21: the keyboard never loses its place. In the first and the last month the used button
    // is disabled, so the focus goes to the other one.
    [Test]
    [Property("TestCase", "TC-DSH-025")]
    public async Task The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one()
    {
        await SetTodayAsync();
        await Dashboard.GotoAsync();
        await Dashboard.Next.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Dashboard.ShowsAsync("January 2027");
        await Expect(Dashboard.Next).ToBeFocusedAsync();

        await Dashboard.GotoAsync("2000-02");
        await Dashboard.Previous.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Dashboard.ShowsAsync("January 2000");
        await Expect(Dashboard.Next).ToBeFocusedAsync();

        await Dashboard.GotoAsync("2100-11");
        await Dashboard.Next.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Dashboard.ShowsAsync("December 2100");
        await Expect(Dashboard.Previous).ToBeFocusedAsync();
    }

    // Error guessing: the user leaves the button while the last month loads. The button is disabled then, but the focus
    // must stay where the user went.
    [Test]
    public async Task The_focus_is_not_taken_from_a_link_while_the_last_month_loads()
    {
        await SetTodayAsync();
        await Dashboard.GotoAsync("2100-11");
        await Dashboard.ShowsAsync("November 2100");
        var december = await HeldAnswer.OfApiAsync(Page, "GET", "month=2100-12");
        var link = Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Reports" });

        await Dashboard.Next.PressAsync("Enter");
        await december.Asked;
        await link.FocusAsync();
        december.Release();

        await Dashboard.ShowsAsync("December 2100");
        // The page gets the answer a moment after the browser has it. Two frames later it has drawn what it does with it.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        await Expect(link).ToBeFocusedAsync();
    }
}

/// <summary>US-DSH-01/AC25: the start page for somebody who is not signed in.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardSignedOutTests : UiTestBase
{
    // TC-DSH-001, equivalence partitioning: signed out.
    [Test]
    [Property("TestCase", "TC-DSH-001")]
    public async Task Signed_out_the_start_page_leads_to_sign_in_and_then_to_the_month_of_the_address()
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);

        await Page.GotoAsync(DashboardPage.Path);
        await login.WaitUntilOpenAsync();

        // From /login without a return address: the address changes only when the link really leads to the start page.
        await login.GotoAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/login");
        await new NavBar(Page).AppName.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/login?returnUrl=%2F");
        await Expect(login.Heading).ToBeVisibleAsync();

        await Page.GotoAsync("/?month=2026-11");
        await login.WaitUntilOpenAsync();
        await login.SignInAsync(email, Password);

        await new DashboardPage(Page).ShowsAsync("November 2026");
    }
}

/// <summary>US-DSH-01/AC12: "today" is decided in the user's time zone, not in the one of the device.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DashboardTimeZoneTests : DashboardUiTestBase
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.TimezoneId = "America/New_York";
        return options;
    }

    // TC-DSH-008, boundary values: 23:59 on 30 November and 00:30 on 1 December in Sarajevo. In New York and in UTC
    // both are 30 November.
    [TestCase(22, 59, "November 2026", "100.0%", "(1 day)")]
    [TestCase(23, 30, "December 2026", "3.2%", "(31 days)")]
    [Property("TestCase", "TC-DSH-008")]
    public async Task Today_is_decided_in_the_time_zone_of_the_user(int hour, int minute, string month, string passed, string left)
    {
        await Budgets.SetAsync("2026-11", 1700m);
        await SpendAsync(1m, await CategoryIdAsync("Food"), "2026-11-01");
        await SetNowAsync(new DateTime(2026, 11, 30, hour, minute, 0));

        await Dashboard.GotoAsync();

        await Expect(Dashboard.Month).ToHaveTextAsync(month);
        await Expect(Dashboard.Used).ToContainTextAsync($", {passed} of the month passed");
        await Expect(Dashboard.PerDay).ToContainTextAsync($"a day left {left}");
    }
}
