using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>Automatic accessibility check of the budget page (TC-BUD-027, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetAccessibilityTests : BudgetUiTestBase
{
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
        await Page.AssertNoAccessibilityViolationsAsync("budgets in all four states");

        await Budget.Save.ClickAsync();
        await Expect(Budget.AmountError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("form with a validation message");

        await Budget.GoPreviousAsync("September 2026");
        await Expect(Budget.NoBudgetMessage).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("month without a budget");

        await Budget.SubmitAsync("Overall", "500");
        // The check must not run before the dialog has taken the focus.
        await Expect(Budget.Question.Dialog).ToBeFocusedAsync();
        await Page.AssertNoAccessibilityViolationsAsync("question about past months");
        await Budget.Question.CancelButton.ClickAsync();

        failing = true;
        await Budget.Previous.ClickAsync();
        await Expect(Budget.LoadError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("budget that could not be loaded");
    }

    // Error guessing: the longest name of a category, the largest amounts and the longest status. On a phone the status
    // and Remove used to be off the side of the screen, in a table that had to be scrolled.
    [Test]
    public async Task The_budget_page_fits_the_width_of_a_phone()
    {
        await Page.SetViewportSizeAsync(390, 844);
        var longest = await Categories.AddAsync(new string('W', 30));
        var fuel = await CategoryIdAsync("Fuel");
        await Budgets.SetAsync("2026-10", 999_999.99m);
        await Budgets.SetAsync("2026-10", 0.01m, longest);
        await Budgets.SetAsync("2026-10", 999_999.99m, fuel);
        await SpendAsync(899_999.99m, longest, "2026-10-05");
        await SpendAsync(10m, await CategoryIdAsync("Food"), "2026-10-05");
        await SetLocalNowAsync(2026, 10, 17);

        await Budget.GotoAsync();

        await Expect(Budget.CategoryRows).ToHaveCountAsync(3);
        await Page.AssertNothingWiderThanTheScreenAsync();
        await Budget.OverallTable.AssertColumnNamesAreInOneLineAsync();
        await Budget.CategoriesTable.AssertColumnNamesAreInOneLineAsync();
        foreach (var row in new[] { Budget.Overall, Budget.Category(new string('W', 30)) })
        {
            foreach (var element in new[] { row.Amount, row.Spent, row.Remaining, row.Used, row.Warning, row.Remove })
            {
                await element.AssertCanBeSeenWholeAsync();
            }
        }

        await Page.AssertNoAccessibilityViolationsAsync("budget on a phone");
    }
}
