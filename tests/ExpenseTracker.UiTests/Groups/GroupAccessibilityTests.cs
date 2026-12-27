using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>Automatic accessibility check and phone width of the group pages (TC-GRP-026, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GroupAccessibilityTests : GroupsUiTestBase
{
    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-GRP-026")]
    public async Task The_group_pages_have_no_WCAG_2_1_AA_violations()
    {
        await List.GotoAsync();
        await Expect(List.EmptyMessage).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("list without groups");

        var basket = await Groups.AddAsync("Basket", "Weekly shopping", "2026-11-01", "2026-11-30");
        await Groups.PutInAsync(basket, await BingoAsync(), await SpendAsync(20m, 13, "EUR", merchant: "Airport"));
        for (var i = 1; i <= 21; i++)
        {
            await SpendAsync(i, i, merchant: $"Shop {i:00}");
        }

        await List.GotoAsync();
        await Expect(List.Rows).ToHaveCountAsync(1);
        await Page.AssertNoAccessibilityViolationsAsync("list with a group");

        await Group.GotoAsync(basket);
        await Expect(Group.Expenses).ToHaveCountAsync(2);
        await Page.AssertNoAccessibilityViolationsAsync("group with expenses in two currencies");

        await Group.DeleteButton.ClickAsync();
        var dialog = new ConfirmDialog(Page);
        // The check must not run before the dialog has taken the focus.
        await Expect(dialog.Dialog).ToBeFocusedAsync();
        await Page.AssertNoAccessibilityViolationsAsync("delete question");
        await dialog.CancelButton.ClickAsync();

        await Form.GotoNewAsync();
        await Form.SaveButton.ClickAsync();
        await Expect(Form.NameError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("form with a validation message");

        // One chosen on each of the two pages.
        await Choose.GotoAsync(basket);
        await Choose.Choice("Shop 21").CheckAsync();
        await Choose.NextButton.ClickAsync();
        await Expect(Choose.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Choose.Choice("Shop 01").CheckAsync();
        await Expect(Choose.ChosenCount).ToHaveTextAsync("2 chosen");
        await Page.AssertNoAccessibilityViolationsAsync("choosing expenses with 2 chosen from two pages");

        await Page.GotoAsync(GroupPage.AddressOf(Guid.NewGuid()));
        await Expect(Group.NotFound).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Page.AssertNoAccessibilityViolationsAsync("group not found");

        var gone = await Groups.AddAsync("Gone");
        await Group.GotoAsync(gone);
        await Groups.DeleteAsync(gone);
        await Group.DeleteButton.ClickAsync();
        await dialog.ConfirmButton.ClickAsync();
        await Expect(List.Notice).ToHaveTextAsync("This group no longer exists.");
        await Page.AssertNoAccessibilityViolationsAsync("list after a group that no longer exists");

        await Page.RouteAsync("**/api/expenses?*", route => route.FulfillAsync(new() { Status = 500 }));
        await Choose.GotoAsync(basket);
        await Expect(Choose.LoadError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("expenses that could not be loaded");

        await Page.RouteAsync($"**/api/groups/{basket}", route => route.FulfillAsync(new() { Status = 500 }));
        await Page.GotoAsync(GroupPage.AddressOf(basket));
        await Expect(Group.Error).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Page.AssertNoAccessibilityViolationsAsync("group that could not be loaded");

        await Page.RouteAsync("**/api/groups", route => route.FulfillAsync(new() { Status = 500 }));
        await List.GotoAsync();
        await Expect(List.Error).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("groups that could not be loaded");
    }

    // The test plan asks for a usable page on a phone: nothing of the group pages, or of the expense list with its
    // Export button, is off the side of the screen.
    [Test]
    public async Task The_group_pages_and_the_expense_list_fit_the_width_of_a_phone()
    {
        await Page.SetViewportSizeAsync(390, 844);
        var trip = await Groups.AddAsync(
            "Summer trip to the Adriatic coast 2026", "Fuel, food and tolls", "2026-11-01", "2026-11-30");
        await Groups.PutInAsync(
            trip,
            await SpendAsync(12500.50m, 11, merchant: "Autoservis Hadzic Sarajevo"),
            await SpendAsync(999999.99m, 12, "EUR", merchant: "Airport"));
        await SpendAsync(10250.75m, 13, merchant: "Electronics store Sarajevo");

        await List.GotoAsync();
        await Expect(List.Rows).ToHaveCountAsync(1);
        await ExpectNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync("list on a phone");

        await Group.GotoAsync(trip);
        await Expect(Group.Expenses).ToHaveCountAsync(2);
        await ExpectNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync("group on a phone");

        await Choose.GotoAsync(trip);
        await Expect(Choose.Rows).ToHaveCountAsync(1);
        await ExpectNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync("choosing on a phone");

        await Form.GotoEditAsync(trip);
        await ExpectNothingWiderThanTheScreenAsync();

        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();
        await Expect(expenses.ExportButton).ToBeEnabledAsync();
        await ExpectThePageDoesNotScrollSidewaysAsync();
        await Expect(expenses.ExportButton).ToBeInViewportAsync(new() { Ratio = 1 });
        await Expect(expenses.AddExpenseLink).ToBeInViewportAsync(new() { Ratio = 1 });

        // The filters are closed when the list is opened, so they are measured separately.
        await expenses.OpenFiltersAsync();
        await ExpectThePageDoesNotScrollSidewaysAsync();
        await Page.AssertNoAccessibilityViolationsAsync("expense filters on a phone");
    }

    // For the expense list: its table is allowed to scroll inside its own box.
    private async Task ExpectThePageDoesNotScrollSidewaysAsync()
    {
        var overflow = await Page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(overflow, Is.False, "the expense list page does not scroll sideways");
    }

    // Measures the page and every scrolling box of a table: a table that only scrolls inside its box counts too.
    private async Task ExpectNothingWiderThanTheScreenAsync()
    {
        var overflow = await Page.EvaluateAsync<string[]>(
            "() => [document.documentElement, ...document.querySelectorAll('.table-responsive')]" +
            ".filter(e => e.scrollWidth > e.clientWidth)" +
            ".map(e => `${e.tagName} ${e.querySelector('[data-testid]')?.dataset.testid}: ${e.scrollWidth} > ${e.clientWidth}`)");
        Assert.That(overflow, Is.Empty);
    }
}
