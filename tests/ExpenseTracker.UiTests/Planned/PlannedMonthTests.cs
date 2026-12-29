using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>US-PLN-03 on the page: which month is shown, and a failed or slow answer.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedMonthTests : PlannedUiTestBase
{
    // TC-PLN-032, error guessing: an error is not "Nothing planned"; Try again shows the plan.
    [Test]
    [Property("TestCase", "TC-PLN-032")]
    public async Task A_plan_that_cannot_be_loaded_says_so_and_Try_again_shows_it()
    {
        await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        var failing = true;
        await Page.RouteAsync("**/api/planned-expenses?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Plan.OpenAsync("/planned?month=2090-12");

        await Expect(Plan.LoadError)
            .ToContainTextAsync("Could not load the plan. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Plan.RetryButton).ToHaveTextAsync("Try again");
        await Expect(Plan.EmptyMessage).ToHaveCountAsync(0);

        failing = false;
        await Plan.RetryButton.ClickAsync();

        await Expect(Plan.Descriptions).ToHaveTextAsync(["Kasko insurance"]);
        await Expect(Plan.LoadError).ToHaveCountAsync(0);

        // Control: a month without items.
        await Plan.GotoAsync("2090-11");
        await Expect(Plan.EmptyMessage).ToHaveTextAsync("Nothing planned for this month.");
        await Expect(Plan.LoadError).ToHaveCountAsync(0);
    }

    // TC-PLN-032, error guessing: the names come from two more calls; without them the plan is not shown either.
    [TestCase("categories")]
    [TestCase("accounts")]
    [Property("TestCase", "TC-PLN-032")]
    public async Task A_plan_without_its_names_is_not_shown(string list)
    {
        await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Page.RouteAsync($"**/api/{list}?**", route =>
            route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" }));

        await Plan.OpenAsync("/planned?month=2090-12");

        await Expect(Plan.LoadError)
            .ToContainTextAsync("Could not load the plan. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Plan.Descriptions).ToHaveCountAsync(0);
    }

    // TC-PLN-034, boundary values: Previous and Next stop at the first and the last month. Control: a month between.
    [TestCase(2000, 1, "January 2000", false, true)]
    [TestCase(2100, 12, "December 2100", true, false)]
    [TestCase(2090, 12, "December 2090", true, true)]
    [Property("TestCase", "TC-PLN-034")]
    public async Task Previous_and_Next_stop_at_the_first_and_the_last_month(
        int year, int month, string monthText, bool previous, bool next)
    {
        await SetLocalNowAsync(year, month, 15);

        await Plan.GotoAsync();

        await Expect(Plan.Month).ToHaveTextAsync(monthText);
        await Expect(Plan.Previous).ToBeEnabledAsync(new() { Enabled = previous });
        await Expect(Plan.Next).ToBeEnabledAsync(new() { Enabled = next });
    }

    // TC-PLN-035, error guessing: two clicks on Next before the answer arrives move one month only, and the items on
    // the screen stay under their own month.
    [Test]
    [Property("TestCase", "TC-PLN-035")]
    public async Task A_slow_month_answer_moves_one_month_only()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-10", "October item", 10m, bills);
        await Planned.AddAsync("2090-11", "November item", 10m, bills);
        await Planned.AddAsync("2090-12", "December item", 10m, bills);
        await SetLocalNowAsync(2090, 10, 17);
        await Plan.GotoAsync();
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = 0;
        await Page.RouteAsync("**/api/planned-expenses?**", async route =>
        {
            if (Interlocked.Increment(ref requests) == 1)
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Plan.Next.ClickAsync();
        // With a limit: a page that sends no request must fail the test, not hang it.
        var november = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Plan.Next.ClickAsync(); // the answer has not arrived: this click must not move again

        await Expect(Plan.Month).ToHaveTextAsync("October 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["October item"]);

        await november.ContinueAsync();

        await Plan.ShowsAsync("November 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["November item"]);
        Assert.That(Volatile.Read(ref requests), Is.EqualTo(1), "The second click must not send a request.");

        // Control: without a delay Next moves on.
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["December item"]);
    }

    // TC-PLN-063, boundary values: the month is in the address, so it survives a reload and Back.
    [Test]
    [Property("TestCase", "TC-PLN-063")]
    public async Task The_month_of_the_plan_is_in_the_address()
    {
        await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await SetLocalNowAsync(2090, 6, 15);

        await Plan.GotoAsync("2090-12");
        await ShowsKaskoAsync();

        await Page.ReloadAsync();
        await ShowsKaskoAsync();

        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/planned?month=2091-01");

        await Page.GoBackAsync();
        await ShowsKaskoAsync();

        // The link of the menu changes only the address of the open page.
        await Page.GetByTestId("nav-planned").ClickAsync();
        await Plan.ShowsAsync("June 2090");

        async Task ShowsKaskoAsync()
        {
            await Plan.ShowsAsync("December 2090");
            await Expect(Plan.Descriptions).ToHaveTextAsync(["Kasko insurance"]);
        }
    }

    // TC-PLN-063, boundary values and equivalence partitions: the first and the last month, and values that are not
    // a month, which open the current one without an error.
    [TestCase("2000-01", "January 2000")]
    [TestCase("2100-12", "December 2100")]
    [TestCase("1999-12", "June 2090")]
    [TestCase("2101-01", "June 2090")]
    [TestCase("2026-13", "June 2090")]
    [TestCase("abc", "June 2090")]
    [TestCase("", "June 2090")]
    [Property("TestCase", "TC-PLN-063")]
    public async Task An_address_with_a_month_that_is_not_valid_opens_the_current_one(string value, string monthText)
    {
        await SetLocalNowAsync(2090, 6, 15);

        await Plan.OpenAsync($"/planned?month={value}");

        await Plan.ShowsAsync(monthText);
        await Expect(Plan.LoadError).ToHaveCountAsync(0);
    }

    // Boundary values, the first and the last month: the button that was used is now disabled, so the focus goes to the
    // other one (R12, the same rule as US-DSH-01/AC21). In between it stays on the button.
    [Test]
    public async Task The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one()
    {
        await OpenAsync("2000-03", "March 2000");
        await Plan.Previous.PressAsync("Enter");
        await Plan.ShowsAsync("February 2000");
        await Expect(Plan.Previous).ToBeFocusedAsync();
        await Plan.Previous.PressAsync("Enter");
        await Plan.ShowsAsync("January 2000");
        await Expect(Plan.Next).ToBeFocusedAsync();

        await OpenAsync("2100-11", "November 2100");
        await Plan.Next.PressAsync("Enter");
        await Plan.ShowsAsync("December 2100");
        await Expect(Plan.Previous).ToBeFocusedAsync();

        async Task OpenAsync(string month, string name)
        {
            await Plan.GotoAsync(month);
            await Plan.ShowsAsync(name);
        }
    }

    // Error guessing: the user leaves the button while the last month loads. The button is disabled then, but the focus
    // must stay where the user went.
    [Test]
    public async Task The_focus_is_not_taken_from_a_link_while_the_last_month_loads()
    {
        await Plan.GotoAsync("2100-11");
        await Plan.ShowsAsync("November 2100");
        var december = await HeldAnswer.OfApiAsync(Page, "GET", "month=2100-12");
        var link = Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Reports" });

        await Plan.Next.PressAsync("Enter");
        await december.Asked;
        await link.FocusAsync();
        december.Release();

        await Plan.ShowsAsync("December 2100");
        // The page gets the answer a moment after the browser has it. Two frames later it has drawn what it does with it.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        await Expect(link).ToBeFocusedAsync();
    }
}
