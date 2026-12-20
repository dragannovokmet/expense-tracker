using ExpenseTracker.UiTests.Expenses;
using ExpenseTracker.UiTests.Pages;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>
/// Base class for the report tests. Every test has its own signed-in user and sets its data up through the API (the API
/// takes expenses with old dates), then sets the clock of the browser (Playwright <c>Page.Clock</c>) to the "today" it
/// needs and checks the page. The set day must not be later than the real day, because the server refuses
/// expenses in its future: all tests use days in 2026 before the real date of the first run.
/// </summary>
public abstract class ReportsUiTestBase : ExpensesUiTestBase
{
    // Copied from US-REP-01/AC13 and AC10.
    protected const string LoadFailedMessage = "Could not load the report. Try again.";
    protected const string EmptyMessageText = "No expenses in this period.";

    protected ReportsPage Reports { get; private set; } = null!;

    private static readonly TimeZoneInfo Sarajevo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");

    [SetUp]
    public void CreateReportsPage()
    {
        Reports = new ReportsPage(Page);
    }

    /// <summary>
    /// Sets "now" of the browser to a local time of the user (Europe/Sarajevo), before the page is opened. The clock
    /// keeps running from there. It does not change the time zone of the browser.
    /// </summary>
    protected async Task SetLocalNowAsync(int year, int month, int day, int hour = 12, int minute = 0)
    {
        var local = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        await SetNowAsync(TimeZoneInfo.ConvertTimeToUtc(local, Sarajevo));
    }

    protected Task SetNowAsync(DateTime utc) =>
        Page.Clock.InstallAsync(new() { TimeDate = DateTime.SpecifyKind(utc, DateTimeKind.Utc) });

    /// <summary>Counts the requests of the page to the report endpoint from now on.</summary>
    protected sealed class RequestCounter
    {
        public int Count;
    }

    protected RequestCounter CountReportRequests()
    {
        var counter = new RequestCounter();
        Page.Request += (_, request) =>
        {
            if (request.Url.Contains("/api/reports?", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref counter.Count);
            }
        };

        return counter;
    }

    /// <summary>The user's own category (a predefined one such as Food, or one created by the test).</summary>
    protected async Task<Guid> CategoryAsync(string name) => await CategoryIdAsync(name);
}
