using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>The focus on the pages of a group after an action (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GroupFocusTests : UiTestBase
{
    private Guid group;

    [SetUp]
    public async Task AddGroup()
    {
        await CreateSignedInUserAsync();
        group = await new GroupsApi(Context.APIRequest).AddAsync("Trip");
    }

    [Test]
    public async Task The_focus_stays_on_Save_when_the_save_fails()
    {
        var form = new GroupFormPage(Page);
        await form.GotoEditAsync(group);
        await FailedAnswer.OnAsync(Page, "PUT", "/api/groups/");

        await form.SaveButton.PressAsync("Enter");

        await Expect(Page.GetByTestId("form-error")).ToBeVisibleAsync();
        await Expect(form.SaveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_when_it_fails()
    {
        var page = new GroupPage(Page);
        var dialog = new ConfirmDialog(Page);
        await page.GotoAsync(group);
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/groups/");

        await page.DeleteButton.PressAsync("Enter");
        await Expect(dialog.Dialog).ToBeFocusedAsync();
        await dialog.ConfirmButton.PressAsync("Enter");

        await Expect(page.ActionError).ToBeVisibleAsync();
        await Expect(page.DeleteButton).ToBeFocusedAsync();
    }

    // Boundary values: the first and the last page, where a button becomes disabled. Then an Add that fails.
    [Test]
    public async Task Choosing_expenses_keeps_the_focus_on_the_pages_and_on_Add()
    {
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        await new ExpensesApi(Context.APIRequest).AddManyAsync(21, food);
        var choose = new AddExpensesPage(Page);
        await choose.GotoAsync(group);

        await choose.NextButton.PressAsync("Enter");
        await Expect(choose.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(choose.PreviousButton).ToBeFocusedAsync();

        await choose.PreviousButton.PressAsync("Enter");
        await Expect(choose.PageInfo).ToHaveTextAsync("Page 1 of 2");
        await Expect(choose.NextButton).ToBeFocusedAsync();

        await FailedAnswer.OnAsync(Page, "POST", "/api/groups/");
        await choose.Rows.First.GetByRole(AriaRole.Checkbox).CheckAsync();
        await choose.AddButton.PressAsync("Enter");
        await Expect(choose.ActionError).ToBeVisibleAsync();
        await Expect(choose.AddButton).ToBeFocusedAsync();
    }

    // The only expense was deleted in another tab. With nothing to add there is no search, so its button goes away.
    [Test]
    public async Task The_focus_goes_to_the_title_when_a_search_finds_that_nothing_can_be_added()
    {
        var expenses = new ExpensesApi(Context.APIRequest);
        var id = await expenses.AddAsync(5m, (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id);
        var choose = new AddExpensesPage(Page);
        await choose.GotoAsync(group);
        await Expect(choose.Rows).ToHaveCountAsync(1);
        await expenses.DeleteAsync(id);

        await choose.SearchButton.PressAsync("Enter");

        await Expect(choose.NothingToAdd).ToBeVisibleAsync();
        await Expect(choose.Title).ToBeFocusedAsync();
    }
}
