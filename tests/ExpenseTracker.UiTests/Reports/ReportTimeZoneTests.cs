using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>US-REP-01/AC16: "today" is decided in the time zone of the user, not the one of the device.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportTimeZoneTests : ReportsUiTestBase
{
    // The device is set to UTC for every test of this class.
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.TimezoneId = "UTC";

        return options;
    }

    // TC-REP-001 (b), boundary values: 23:30 UTC on 30 November is 00:30 on 1 December in Sarajevo.
    [Test]
    [Property("TestCase", "TC-REP-001")]
    public async Task Today_is_decided_in_the_time_zone_of_the_user_and_not_of_the_device()
    {
        await Expenses.AddAsync(5m, await CategoryAsync("Food"), date: "2026-12-01T00:10");
        await SetNowAsync(new DateTime(2026, 11, 30, 23, 30, 0, DateTimeKind.Utc));

        await Reports.GotoAsync();

        await Expect(Reports.PeriodText).ToHaveTextAsync("December 2026");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 5.00");
        await Expect(Reports.DateField).ToHaveValueAsync("2026-12-01");
        Assert.That(await Page.EvaluateAsync<string>("() => Intl.DateTimeFormat().resolvedOptions().timeZone"), Is.EqualTo("UTC"),
            "Setup: the device must be in UTC for this test to mean anything.");
    }
}
