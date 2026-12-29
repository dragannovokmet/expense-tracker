using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>
/// The focus on the pages of one expense, account and category (keyboard and screen reader, R12). Their title appears
/// only when the data is read, after the navigation has already looked for it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class DetailsPageFocusTests : UiTestBase
{
    // The page of one category finds it in the list of all categories.
    private const string AllCategories = "/api/categories?status=all";

    [SetUp]
    public async Task SignInNewUser() => await CreateSignedInUserAsync();

    [Test]
    public async Task The_focus_is_on_the_title_of_an_expense_opened_from_the_list()
    {
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        await new ExpensesApi(Context.APIRequest).AddAsync(12.50m, food.Id);

        await OpenWithTheKeyboardAsync("/expenses", Page.GetByTestId("expense-date"));

        await Expect(new ExpenseDetailsPage(Page).Title).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_is_on_the_title_of_an_account_opened_from_the_list()
    {
        await new AccountsApi(Context.APIRequest).AddOnlineAccountAsync("Wallet");

        await OpenWithTheKeyboardAsync("/accounts", Page.GetByTestId("account-name"));

        await Expect(new AccountDetailsPage(Page).Title).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_is_on_the_title_of_a_category_opened_from_the_list()
    {
        await OpenWithTheKeyboardAsync("/categories", new CategoriesPage(Page).Names.GetByText("Food", new() { Exact = true }));

        await Expect(new CategoryDetailsPage(Page).Title).ToBeFocusedAsync();
    }

    // The button that was used disappears with the message, so the focus needs a new place here too.
    [Test]
    public async Task The_focus_is_on_the_title_after_Try_again()
    {
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        await Page.RouteAsync(url => url.Contains(AllCategories), route => route.AbortAsync());
        await Page.GotoAsync(CategoryDetailsPage.PathOf(food.Id));
        var retry = Page.GetByTestId("category-retry");
        await Expect(retry).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });

        await Page.UnrouteAllAsync();
        await retry.PressAsync("Enter");

        await Expect(new CategoryDetailsPage(Page).Title).ToBeFocusedAsync();
    }

    // The page reads the category again after Archive. That is not a new page, so the focus stays where the user is.
    [Test]
    public async Task Reading_the_data_again_does_not_move_the_focus_to_the_title()
    {
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(food.Id);
        var again = await HeldAnswer.OfApiAsync(Page, "GET", AllCategories);

        await details.ArchiveButton.ClickAsync();
        await again.Asked;
        await details.Form.Name.FocusAsync();
        again.Release();

        await Expect(details.Archived).ToBeVisibleAsync();
        await Expect(details.Form.Name).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("End");
        await Page.Keyboard.TypeAsync(" and drinks");
        await Expect(details.Form.Name).ToHaveValueAsync("Food and drinks");
    }

    private async Task OpenWithTheKeyboardAsync(string list, ILocator link)
    {
        await Page.GotoAsync(list);
        await Expect(link).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await link.PressAsync("Enter");
    }
}
