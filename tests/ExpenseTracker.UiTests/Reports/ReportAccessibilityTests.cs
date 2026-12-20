using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>Automatic accessibility check of the report page (TC-REP-029, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportAccessibilityTests : ReportsUiTestBase
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    // EG: one test goes through every state of the page, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-REP-029")]
    public async Task The_report_page_has_no_WCAG_2_1_AA_violations()
    {
        var (food, travel) = (await CategoryAsync("Food"), await CategoryAsync("Travel"));
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddAsync(35.58m, food, accountId: uc, date: "2026-11-10T12:00");
        await Expenses.AddAsync(1234.5m, travel, date: "2026-11-11T12:00");
        await Expenses.AddAsync(15m, food, "EUR", "2026-11-12T12:00");
        await Categories.ArchiveAsync(travel);
        await SetLocalNowAsync(2026, 11, 18);
        var failing = false;
        await Page.RouteAsync("**/api/reports**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Reports.GotoAsync();
        await Expect(Reports.Sections).ToHaveCountAsync(2);
        await AssertNoViolationsAsync("report with two currencies and an archived category");

        await Reports.ChooseDateAsync("2026-10-15");
        await Expect(Reports.EmptyMessage).ToBeVisibleAsync();
        await AssertNoViolationsAsync("report of a period without expenses");

        failing = true;
        await Reports.ChooseDateAsync("2026-09-15");
        await Expect(Reports.LoadError).ToContainTextAsync(LoadFailedMessage);
        await AssertNoViolationsAsync("report that could not be loaded");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
