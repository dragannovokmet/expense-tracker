using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>US-PLN-03/AC13: "current" is decided in the user's time zone, not in the one of the device.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedTimeZoneTests : PlannedUiTestBase
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.TimezoneId = "UTC";
        return options;
    }

    // TC-PLN-033, boundary values: 30 November 23:30 UTC is already 1 December in Sarajevo.
    [Test]
    [Property("TestCase", "TC-PLN-033")]
    public async Task The_page_opens_the_current_month_and_moves_by_one()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-11", "November item", 10m, bills);
        await Planned.AddAsync("2090-12", "December item", 10m, bills);
        await Planned.AddAsync("2091-01", "January item", 10m, bills);
        await SetNowAsync(new DateTime(2090, 11, 30, 23, 30, 0));

        await Plan.GotoAsync();
        await ShowsOnlyAsync("December 2090", "December item");

        await Plan.Next.ClickAsync();
        await ShowsOnlyAsync("January 2091", "January item");

        await Plan.Previous.ClickAsync();
        await ShowsOnlyAsync("December 2090", "December item");

        await Plan.Previous.ClickAsync();
        await ShowsOnlyAsync("November 2090", "November item");

        async Task ShowsOnlyAsync(string month, string item)
        {
            await Plan.ShowsAsync(month);
            await Expect(Plan.Descriptions).ToHaveTextAsync([item]);
        }
    }
}
