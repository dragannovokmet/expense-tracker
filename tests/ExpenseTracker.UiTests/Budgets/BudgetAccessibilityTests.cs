using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>Automatic accessibility check of the budget page (TC-BUD-027, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetAccessibilityTests : BudgetUiTestBase
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    // EG: one test goes through every state of the page, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-BUD-027")]
    public async Task The_budget_page_has_no_WCAG_2_1_AA_violations()
    {
        var (food, fuel) = (await CategoryIdAsync("Food"), await CategoryIdAsync("Fuel"));
        var (health, travel) = (await CategoryIdAsync("Health"), await CategoryIdAsync("Travel"));
        // Spent 100.00 in each: within the limit, close to it, used up and over.
        foreach (var (category, budget) in new[] { (food, 1000m), (fuel, 125m), (health, 100m), (travel, 50m) })
        {
            await Budgets.SetAsync("2026-10", budget, category);
            await SpendAsync(100m, category, "2026-10-05");
        }

        await Budgets.SetAsync("2026-10", 2000m);
        await SpendAsync(15m, food, "2026-10-05", "EUR");
        await Categories.ArchiveAsync(travel);
        await SetLocalNowAsync(2026, 10, 17);
        var failing = false;
        await Page.RouteAsync("**/api/budgets?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Budget.GotoAsync();
        await Expect(Budget.CategoryRows).ToHaveCountAsync(4);
        await Expect(Budget.NotIncluded).ToBeVisibleAsync();
        await AssertNoViolationsAsync("budgets in all four states");

        await Budget.Save.ClickAsync();
        await Expect(Budget.AmountError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("form with a validation message");

        await Budget.GoPreviousAsync("September 2026");
        await Expect(Budget.NoBudgetMessage).ToBeVisibleAsync();
        await AssertNoViolationsAsync("month without a budget");

        await Budget.SubmitAsync("Overall", "500");
        // The check must not run before the dialog has taken the focus.
        await Expect(Budget.Question.Dialog).ToBeFocusedAsync();
        await AssertNoViolationsAsync("question about past months");
        await Budget.Question.CancelButton.ClickAsync();

        failing = true;
        await Budget.Previous.ClickAsync();
        await Expect(Budget.LoadError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("budget that could not be loaded");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
