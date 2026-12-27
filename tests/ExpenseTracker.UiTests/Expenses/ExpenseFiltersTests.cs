using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>The button that opens and closes the filters of the expense list, and the number on it (US-EXP-04/AC27, AC28).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpenseFiltersTests : ExpensesUiTestBase
{
    // State transition: closed → open → closed, with the mouse, Enter and Space; then what Apply and leaving the list do.
    [Test]
    [Property("TestCase", "TC-EXP-065")]
    public async Task The_filters_are_closed_until_the_button_opens_them_and_stay_open_after_Apply()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), merchant: "Bingo");
        var list = new ExpensesPage(Page);
        await list.GotoAsync();

        await ExpectClosedAsync(list);
        await Expect(list.Row("Bingo")).ToBeVisibleAsync();

        await list.FiltersButton.ClickAsync();
        await ExpectOpenAsync(list);
        await list.FiltersButton.ClickAsync();
        await ExpectClosedAsync(list);

        foreach (var key in new[] { "Enter", "Space" })
        {
            await list.FiltersButton.PressAsync(key);
            await ExpectOpenAsync(list);
            await Expect(list.FiltersButton).ToBeFocusedAsync();
            await list.FiltersButton.PressAsync(key);
            await ExpectClosedAsync(list);
        }

        await list.OpenFiltersAsync();
        await list.Search.FillAsync("bingo");
        await list.ApplyFilters.PressAsync("Enter");
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (1)");
        await ExpectOpenAsync(list);
        await Expect(list.ApplyFilters).ToBeFocusedAsync();

        await LeaveAndComeBackAsync(list);
        await ExpectClosedAsync(list);
    }

    // Control: a user without expenses has nothing to filter (AC23).
    [Test]
    [Property("TestCase", "TC-EXP-065")]
    public async Task A_user_without_expenses_has_no_Filters_button()
    {
        var list = new ExpensesPage(Page);
        await list.GotoAsync();

        await Expect(list.EmptyMessage).ToBeVisibleAsync();
        await Expect(list.FiltersButton).ToHaveCountAsync(0);
    }

    // Equivalence partitions: kinds of filters are counted, not values, and only when they are applied.
    [Test]
    [Property("TestCase", "TC-EXP-066")]
    public async Task The_button_says_how_many_kinds_of_filters_are_applied()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-11-05T12:00", merchant: "Bingo", paymentMethod: "Cash");
        await Expenses.AddAsync(20m, await CategoryIdAsync("Fuel"), date: "2026-11-06T12:00", merchant: "Pump");
        await Expenses.AddAsync(30m, food, date: "2026-10-05T12:00", merchant: "Bingo");
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters");

        await list.OpenFiltersAsync();
        await list.From.FillAsync("2026-11-01");
        await list.To.FillAsync("2026-11-30");
        await list.FilterOption("Food").CheckAsync();
        await list.FilterOption("Fuel").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (2)");

        // Typed, not applied. Closing and opening the filters is not Apply either.
        await list.Search.FillAsync("bingo");
        await list.FiltersButton.ClickAsync();
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (2)");
        await list.OpenFiltersAsync();
        await Expect(list.Search).ToHaveValueAsync("bingo");

        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (3)");

        await LeaveAndComeBackAsync(list);
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (3)");
        await Expect(list.Rows).ToHaveCountAsync(1);

        await list.OpenFiltersAsync();
        await list.ClearFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(3);
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters");

        await list.From.FillAsync("2026-11-01");
        await list.MinimumAmount.FillAsync("5");
        await list.Search.FillAsync("bingo");
        await list.FilterOption("Food").CheckAsync();
        await list.FilterOption("Cash").CheckAsync();
        await list.FilterOption("No account").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.FiltersButton).ToHaveTextAsync("Filters (6)");
    }

    private async Task ExpectClosedAsync(ExpensesPage list)
    {
        await Expect(list.FiltersButton).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(list.Filters).ToBeHiddenAsync();
    }

    private async Task ExpectOpenAsync(ExpensesPage list)
    {
        await Expect(list.FiltersButton).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(list.Filters).ToBeVisibleAsync();
        await Expect(list.Search).ToBeVisibleAsync();
    }

    // Through the menu: a reload would forget the filters of the list.
    private async Task LeaveAndComeBackAsync(ExpensesPage list)
    {
        var bar = new NavBar(Page);
        await bar.AccountsLink.ClickAsync();
        await Expect(list.Title).ToHaveCountAsync(0);
        await bar.ExpensesLink.ClickAsync();
        await Expect(list.Title).ToBeVisibleAsync();
    }
}
