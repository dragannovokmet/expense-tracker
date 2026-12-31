using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>The focus after an action on the page of an expense and in the list (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpenseFocusTests : UiTestBase
{
    private ExpensesApi Expenses => new(Context.APIRequest);

    private ExpenseDetailsPage Details => new(Page);

    private Guid food;

    [SetUp]
    public async Task SignInNewUser()
    {
        await CreateSignedInUserAsync();
        food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
    }

    [Test]
    public async Task The_focus_stays_on_Save_when_the_save_fails()
    {
        await Details.GotoAsync(await Expenses.AddAsync(5m, food));
        await FailedAnswer.OnAsync(Page, "PUT", "/api/expenses/");

        await Details.Form.SaveButton.PressAsync("Enter");

        await Expect(Details.Form.FormError).ToBeVisibleAsync();
        await Expect(Details.Form.SaveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_when_it_fails()
    {
        await Details.GotoAsync(await Expenses.AddAsync(5m, food));
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/expenses/");

        await DeleteAsync();

        await Expect(Details.ActionError).ToBeVisibleAsync();
        await Expect(Details.DeleteButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_message_when_the_expense_was_deleted_in_another_tab()
    {
        var id = await Expenses.AddAsync(5m, food);
        await Details.GotoAsync(id);
        await Expenses.DeleteAsync(id);

        await DeleteAsync();

        var message = Page.GetByRole(AriaRole.Heading, new() { Name = "This expense no longer exists.", Exact = true });
        await Expect(message).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_title_after_Reload()
    {
        var id = await Expenses.AddAsync(5m, food);
        await Details.GotoAsync(id);
        await Expenses.ChangeAmountAsync(id, 6m);
        await Details.Form.SaveButton.PressAsync("Enter");

        await Details.Form.ReloadButton.PressAsync("Enter");

        await Expect(Details.Form.Amount).ToHaveValueAsync("6.00");
        await Expect(Details.Title).ToBeFocusedAsync();
    }

    // Boundary values: the first and the last page, where a button of the list becomes disabled.
    [Test]
    public async Task The_focus_goes_to_the_other_button_on_the_last_and_on_the_first_page()
    {
        await Expenses.AddManyAsync(21, food);
        var list = new ExpensesPage(Page);
        await list.GotoAsync();

        await list.NextPage.PressAsync("Enter");
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(list.PreviousPage).ToBeFocusedAsync();

        await list.PreviousPage.PressAsync("Enter");
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 2");
        await Expect(list.NextPage).ToBeFocusedAsync();
    }

    // The only expense was deleted in another tab. A list without expenses has no filters, so the button goes away.
    [Test]
    public async Task The_focus_goes_to_the_title_when_the_filters_are_cleared_and_no_expense_is_left()
    {
        var id = await Expenses.AddAsync(5m, food);
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await list.OpenFiltersAsync();
        await list.Search.FillAsync("nothing");
        await list.ApplyFilters.PressAsync("Enter");
        await Expect(list.NoResultsMessage).ToBeVisibleAsync();
        await Expenses.DeleteAsync(id);

        await list.ClearFilters.PressAsync("Enter");

        await Expect(list.EmptyMessage).ToBeVisibleAsync();
        await Expect(list.Title).ToBeFocusedAsync();
    }

    private async Task DeleteAsync()
    {
        await Details.DeleteButton.PressAsync("Enter");
        await Expect(Details.Dialog.Dialog).ToBeFocusedAsync();
        await Details.Dialog.ConfirmButton.PressAsync("Enter");
    }
}
