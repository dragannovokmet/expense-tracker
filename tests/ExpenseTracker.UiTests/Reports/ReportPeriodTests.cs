using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>US-REP-01 on the page: which period is shown, how it moves, and what happens when answers are slow.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportPeriodTests : ReportsUiTestBase
{
    // TC-REP-001 (a), boundary values: the page opens with the current month; October is not counted.
    [Test]
    [Property("TestCase", "TC-REP-001")]
    public async Task The_page_opens_with_the_current_month()
    {
        var food = await CategoryAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-11-01T09:00");
        await Expenses.AddAsync(20m, food, date: "2026-11-18T11:00");
        await Expenses.AddAsync(40m, food, date: "2026-10-31T12:00");
        await SetLocalNowAsync(2026, 11, 18);

        await Reports.GotoAsync();

        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        await Expect(Reports.Kind.Locator("option:checked")).ToHaveTextAsync("Month");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 30.00");
        await Expect(Reports.Count("BAM")).ToHaveTextAsync("2 expenses");
    }

    // TC-REP-007 (UI part): from March, Previous shows February and Next shows March again.
    [Test]
    [Property("TestCase", "TC-REP-007")]
    public async Task Previous_and_Next_move_by_one_month_and_February_is_not_skipped()
    {
        var food = await CategoryAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-02-28T12:00");
        await Expenses.AddAsync(20m, food, date: "2026-03-31T10:00");
        await SetLocalNowAsync(2026, 3, 31);
        await Reports.GotoAsync();
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 20.00");

        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("February 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");

        await Reports.Next.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("March 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 20.00");
    }

    // TC-REP-008, boundary values: Sunday 22 November 23:30 is the last minute of the day, the week and (almost) the month.
    [TestCase("Day", "22 November 2026")]
    [TestCase("Week", "16 November 2026 – 22 November 2026")]
    [TestCase("Month", "November 2026")]
    [Property("TestCase", "TC-REP-008")]
    public async Task Next_is_disabled_in_the_period_of_today_and_enabled_after_Previous(string kind, string periodText)
    {
        await SetLocalNowAsync(2026, 11, 22, 23, 30);
        await Reports.GotoAsync();

        await Reports.ChooseKindAsync(kind);
        await Expect(Reports.PeriodText).ToHaveTextAsync(periodText);
        await Expect(Reports.Next).ToBeDisabledAsync();

        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).Not.ToHaveTextAsync(periodText);
        await Expect(Reports.Next).ToBeEnabledAsync();
    }

    // TC-REP-011 (UI part): a period without expenses says so and has no chart; the message goes away with the next period.
    [Test]
    [Property("TestCase", "TC-REP-011")]
    public async Task A_period_without_expenses_shows_the_message_and_no_chart()
    {
        await Expenses.AddAsync(10m, await CategoryAsync("Food"), date: "2026-11-10T12:00");
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");
        await Expect(Reports.EmptyMessage).ToHaveCountAsync(0);

        await Reports.ChooseDateAsync("2026-10-15");

        await Expect(Reports.PeriodText).ToHaveTextAsync("October 2026");
        await Expect(Reports.EmptyMessage).ToHaveTextAsync("No expenses in this period.");
        await Expect(Reports.Sections).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("category-chart")).ToHaveCountAsync(0);

        await Reports.ChooseDateAsync("2026-11-10");

        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");
        await Expect(Reports.EmptyMessage).ToHaveCountAsync(0);
    }

    // TC-REP-014, error guessing: an error is not "No expenses in this period."; Try again shows the report.
    [Test]
    [Property("TestCase", "TC-REP-014")]
    public async Task A_report_that_cannot_be_loaded_says_so_and_Try_again_shows_it()
    {
        await Expenses.AddAsync(10m, await CategoryAsync("Food"), date: "2026-11-10T12:00");
        await SetLocalNowAsync(2026, 11, 18);
        var failing = true;
        await Page.RouteAsync("**/api/reports**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Reports.OpenAsync();

        await Expect(Reports.LoadError).ToContainTextAsync(LoadFailedMessage, new() { Timeout = Timeouts.AppLoad });
        await Expect(Reports.EmptyMessage).ToHaveCountAsync(0);
        await Expect(Reports.Sections).ToHaveCountAsync(0);

        failing = false;
        await Reports.RetryButton.ClickAsync();

        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");
        await Expect(Reports.LoadError).ToHaveCountAsync(0);
        await Expect(Reports.EmptyMessage).ToHaveCountAsync(0);
    }

    // Error guessing: an answer that cannot be read is a failed load too. The page stayed dimmed for good, and the
    // buttons did nothing.
    [Test]
    [Property("TestCase", "TC-REP-014")]
    public async Task A_report_that_cannot_be_read_says_so_and_Previous_still_moves_by_one_month()
    {
        await Expenses.AddAsync(10m, await CategoryAsync("Food"), date: "2026-09-10T12:00");
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        var october = await UnreadableAnswer.OnAsync(Page, "date=2026-10-");

        await Reports.Previous.ClickAsync();

        await Expect(Reports.LoadError).ToContainTextAsync(LoadFailedMessage);
        await Expect(Reports.PeriodText).ToHaveTextAsync("October 2026");
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("September 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");

        october.Active = false;
        await Reports.Next.ClickAsync();
        await Expect(Reports.EmptyMessage).ToHaveTextAsync(EmptyMessageText);
        await Expect(Reports.LoadError).ToHaveCountAsync(0);
    }

    // TC-REP-016 (UI part), decision table: the kind of period changes to today's, or to the one of the first day.
    // Today is Wednesday 18 November 2026.
    [TestCase("Month", null, "November 2026", "Week", "16 November 2026 – 22 November 2026")]
    [TestCase("Month", null, "November 2026", "Day", "18 November 2026")]
    [TestCase("Month", "2026-10-10", "October 2026", "Week", "28 September 2026 – 4 October 2026")]
    [TestCase("Month", "2026-10-10", "October 2026", "Day", "1 October 2026")]
    [TestCase("Week", "2026-10-28", "26 October 2026 – 1 November 2026", "Month", "October 2026")]
    [Property("TestCase", "TC-REP-016")]
    public async Task Switching_the_kind_gives_the_period_of_today_or_of_the_first_day(
        string startKind, string? startDate, string startText, string newKind, string expectedText)
    {
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync(startKind);
        if (startDate is not null)
        {
            await Reports.ChooseDateAsync(startDate);
        }

        await Expect(Reports.PeriodText).ToHaveTextAsync(startText);

        await Reports.ChooseKindAsync(newKind);

        await Expect(Reports.PeriodText).ToHaveTextAsync(expectedText);
    }

    // TC-REP-031, error guessing: clearing the date keeps the period and sends nothing. The check counts the requests:
    // after clearing there is none, and the next valid date makes exactly one.
    [Test]
    [Property("TestCase", "TC-REP-031")]
    public async Task An_empty_date_field_keeps_the_period_and_sends_no_request()
    {
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync("Week");
        await Expect(Reports.PeriodText).ToHaveTextAsync("16 November 2026 – 22 November 2026");
        var requests = CountReportRequests();

        await Reports.ChooseDateAsync(string.Empty);

        await Expect(Reports.DateField).ToHaveValueAsync(string.Empty);
        await Expect(Reports.PeriodText).ToHaveTextAsync("16 November 2026 – 22 November 2026");
        Assert.That(requests.Count, Is.Zero, "Clearing the date must not send a request.");

        await Reports.ChooseDateAsync("2026-11-25");

        await Expect(Reports.PeriodText).ToHaveTextAsync("23 November 2026 – 29 November 2026");
        Assert.That(requests.Count, Is.EqualTo(1), "Only the valid date sends a request.");
    }

    // TC-REP-032 (a), error guessing: two clicks on Next before the answer arrives move one period only.
    [Test]
    [Property("TestCase", "TC-REP-032")]
    public async Task A_second_click_on_Next_before_the_answer_moves_one_period_only()
    {
        var food = await CategoryAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-09-10T12:00");
        await Expenses.AddAsync(20m, food, date: "2026-10-10T12:00");
        await Expenses.AddAsync(40m, food, date: "2026-11-10T12:00");
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Reports.ChooseDateAsync("2026-09-10");
        await Expect(Reports.PeriodText).ToHaveTextAsync("September 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");

        // Hold back the answer to the next report request: the handler keeps the request until the test releases it.
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = 0;
        await Page.RouteAsync("**/api/reports**", async route =>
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

        await Reports.Next.ClickAsync();
        var route = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Reports.Next.ClickAsync(); // the answer has not arrived: this click must not move again
        await route.ContinueAsync();

        await Expect(Reports.PeriodText).ToHaveTextAsync("October 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 20.00");
        Assert.That(Volatile.Read(ref requests), Is.EqualTo(1), "The second click must not send a request.");
    }

    // TC-REP-032 (b), error guessing: a slow answer for an earlier choice arrives after the answer for the later one.
    // Positive control: the same page shows the right period when the answers arrive in order (TC-REP-007).
    [Test]
    [Property("TestCase", "TC-REP-032")]
    public async Task A_slow_answer_for_an_earlier_date_does_not_replace_the_period_shown()
    {
        var food = await CategoryAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-09-10T12:00");
        await Expenses.AddAsync(20m, food, date: "2026-10-10T12:00");
        await Expenses.AddAsync(40m, food, date: "2026-11-10T12:00");
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 40.00");

        // Only the request for October is held back.
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/api/reports**", async route =>
        {
            if (route.Request.Url.Contains("date=2026-10-", StringComparison.Ordinal))
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Reports.ChooseDateAsync("2026-10-15");
        var october = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Reports.ChooseDateAsync("2026-09-15");
        await Expect(Reports.PeriodText).ToHaveTextAsync("September 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");

        // The late answer for October arrives now. The browser handles it before the next check (a task of the event loop).
        await Page.RunAndWaitForResponseAsync(() => october.ContinueAsync(), r => r.Url.Contains("date=2026-10-", StringComparison.Ordinal));
        await Page.EvaluateAsync("() => new Promise(resolve => setTimeout(resolve, 0))");

        await Expect(Reports.PeriodText).ToHaveTextAsync("September 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10.00");
    }

    // TC-REP-033, boundary values around today: a date after today shows an empty period and Next is off.
    // Today is Wednesday 18 November 2026; the only expense is of that day.
    [Test]
    [Property("TestCase", "TC-REP-033")]
    public async Task A_date_after_today_shows_an_empty_period_and_Next_is_disabled()
    {
        await Expenses.AddAsync(5m, await CategoryAsync("Food"), date: "2026-11-18T11:00");
        await SetLocalNowAsync(2026, 11, 18);
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync("Day");

        // Control: yesterday has an enabled Next.
        await Reports.ChooseDateAsync("2026-11-17");
        await Expect(Reports.PeriodText).ToHaveTextAsync("17 November 2026");
        await Expect(Reports.Next).ToBeEnabledAsync();

        await Reports.ChooseDateAsync("2026-11-18");
        await Expect(Reports.PeriodText).ToHaveTextAsync("18 November 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 5.00");
        await Expect(Reports.Next).ToBeDisabledAsync();

        // Tomorrow: an empty period, the field keeps what was typed, Previous goes back to today.
        await Reports.ChooseDateAsync("2026-11-19");
        await Expect(Reports.PeriodText).ToHaveTextAsync("19 November 2026");
        await Expect(Reports.EmptyMessage).ToHaveTextAsync("No expenses in this period.");
        await Expect(Reports.Next).ToBeDisabledAsync();
        await Expect(Reports.DateField).ToHaveValueAsync("2026-11-19");
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("18 November 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 5.00");
        await Expect(Reports.DateField).ToHaveValueAsync("2026-11-18");

        // The week that contains today.
        await Reports.ChooseKindAsync("Week");
        await Reports.ChooseDateAsync("2026-11-19");
        await Expect(Reports.PeriodText).ToHaveTextAsync("16 November 2026 – 22 November 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 5.00");
        await Expect(Reports.Next).ToBeDisabledAsync();

        // The first future month, and back.
        await Reports.ChooseKindAsync("Month");
        await Reports.ChooseDateAsync("2026-12-01");
        await Expect(Reports.PeriodText).ToHaveTextAsync("December 2026");
        await Expect(Reports.EmptyMessage).ToBeVisibleAsync();
        await Expect(Reports.Next).ToBeDisabledAsync();
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 5.00");
    }

    // Boundary values, the period of today and the first day there is: the button that was used is now disabled, so the
    // focus goes to the other one (R12, the same rule as US-DSH-01/AC21). In between it stays on the button.
    [TestCase("Day", "20 November 2026", "21 November 2026", "22 November 2026")]
    [TestCase("Week", "2 November 2026 – 8 November 2026", "9 November 2026 – 15 November 2026", "16 November 2026 – 22 November 2026")]
    [TestCase("Month", "September 2026", "October 2026", "November 2026")]
    public async Task The_focus_stays_on_Next_or_moves_to_Previous_in_the_period_of_today(
        string kind, string start, string between, string last)
    {
        await SetLocalNowAsync(2026, 11, 22);
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync(kind);
        await Expect(Reports.PeriodText).ToHaveTextAsync(last);
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync(between);
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync(start);

        await Reports.Next.PressAsync("Enter");
        await Expect(Reports.PeriodText).ToHaveTextAsync(between);
        await Expect(Reports.Next).ToBeFocusedAsync();

        await Reports.Next.PressAsync("Enter");
        await Expect(Reports.PeriodText).ToHaveTextAsync(last);
        await Expect(Reports.Previous).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_moves_to_Next_on_the_first_day_there_is()
    {
        await SetLocalNowAsync(2026, 11, 22);
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync("Day");
        await Expect(Reports.PeriodText).ToHaveTextAsync("22 November 2026");
        await Reports.ChooseDateAsync("0001-01-02");
        await Expect(Reports.PeriodText).ToHaveTextAsync("2 January 0001");

        await Reports.Previous.PressAsync("Enter");

        await Expect(Reports.PeriodText).ToHaveTextAsync("1 January 0001");
        await Expect(Reports.Next).ToBeFocusedAsync();
    }

    // Error guessing: Previous is used, and before its answer arrives the user goes to the date and types today. Next is
    // disabled then, but the user is in the date field, so the focus must stay there.
    [Test]
    public async Task The_focus_is_not_taken_from_the_date_typed_while_the_report_loads()
    {
        await SetLocalNowAsync(2026, 11, 22);
        await Reports.GotoAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        var october = await HeldAnswer.OfApiAsync(Page, "GET", "date=2026-10-");

        // A click that does not focus the button, as in Safari. After an ordinary click the button would have the focus and
        // lose it to the date field, and that alone would keep the focus there (the next test).
        await Reports.Previous.DispatchEventAsync("click");
        await october.Asked;
        await Reports.DateField.FocusAsync();
        var answer = Page.WaitForResponseAsync(r => r.Url.Contains("date=2026-11-", StringComparison.Ordinal));
        await Reports.ChooseDateAsync("2026-11-22");
        await answer;
        // The page gets the answer a moment after the browser has it. Two frames later it has drawn what it does with it.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        await Expect(Reports.DateField).ToBeFocusedAsync();
        october.Release();
    }

    // Error guessing: the same, but the user only goes to the date and types nothing. Next leads to the period of today.
    [Test]
    public async Task The_focus_is_not_taken_from_the_date_field_while_the_report_loads()
    {
        await SetLocalNowAsync(2026, 11, 22);
        await Reports.GotoAsync();
        await Reports.Previous.ClickAsync();
        await Expect(Reports.PeriodText).ToHaveTextAsync("October 2026");
        var november = await HeldAnswer.OfApiAsync(Page, "GET", "date=2026-11-");

        await Reports.Next.PressAsync("Enter");
        await november.Asked;
        await Reports.DateField.FocusAsync();
        november.Release();

        await Expect(Reports.PeriodText).ToHaveTextAsync("November 2026");
        // The page gets the answer a moment after the browser has it. Two frames later it has drawn what it does with it.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        await Expect(Reports.DateField).ToBeFocusedAsync();
    }
}
