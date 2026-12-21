using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>US-BUD-02 on the page: a failed or slow answer, and the first and the last month.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetLoadingTests : BudgetUiTestBase
{
    // TC-BUD-021, error guessing: an error is not "No budget for this month."; Try again shows the budget.
    [Test]
    [Property("TestCase", "TC-BUD-021")]
    public async Task A_budget_that_cannot_be_loaded_says_so_and_Try_again_shows_it()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await SetLocalNowAsync(2026, 10, 17);
        var failing = true;
        await Page.RouteAsync("**/api/budgets?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Budget.OpenAsync();

        await Expect(Budget.LoadError)
            .ToContainTextAsync("Could not load the budget. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Budget.RetryButton).ToHaveTextAsync("Try again");
        await Expect(Budget.NoBudgetMessage).ToHaveCountAsync(0);

        failing = false;
        await Budget.RetryButton.ClickAsync();

        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,000.00");
        await Expect(Budget.LoadError).ToHaveCountAsync(0);
    }

    // TC-BUD-032, boundary values: Previous and Next stop at the first and the last month. Control: a month between.
    [TestCase(2000, 1, "January 2000", false, true)]
    [TestCase(2100, 12, "December 2100", true, false)]
    [TestCase(2026, 10, "October 2026", true, true)]
    [Property("TestCase", "TC-BUD-032")]
    public async Task Previous_and_Next_stop_at_the_first_and_the_last_month(
        int year, int month, string monthText, bool previous, bool next)
    {
        await SetLocalNowAsync(year, month, 15);

        await Budget.GotoAsync();

        await Expect(Budget.Month).ToHaveTextAsync(monthText);
        await Expect(Budget.Previous).ToBeEnabledAsync(new() { Enabled = previous });
        await Expect(Budget.Next).ToBeEnabledAsync(new() { Enabled = next });
    }

    // TC-BUD-035, error guessing: two clicks on Next before the answer arrives move one month only, and the figures
    // on the screen stay under their own month.
    [Test]
    [Property("TestCase", "TC-BUD-035")]
    public async Task A_slow_month_answer_moves_one_month_only()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await Budgets.SetAsync("2026-11", 2000m);
        await Budgets.SetAsync("2026-12", 3000m);
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = 0;
        await Page.RouteAsync("**/api/budgets?**", async route =>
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

        await Budget.Next.ClickAsync();
        var november = await held.Task;
        await Budget.Next.ClickAsync(); // the answer has not arrived: this click must not move again

        await Expect(Budget.Month).ToHaveTextAsync("October 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,000.00");

        await november.ContinueAsync();

        await Budget.ShowsAsync("November 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 2,000.00");
        Assert.That(Volatile.Read(ref requests), Is.EqualTo(1), "The second click must not send a request.");

        // Control: without a delay Next moves on.
        await Budget.GoNextAsync("December 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 3,000.00");
    }
}
