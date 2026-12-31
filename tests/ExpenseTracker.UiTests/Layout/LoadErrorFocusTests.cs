using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>
/// The focus when the data of a page cannot be loaded (keyboard and screen reader, R12). "Try again" goes away while the
/// data loads: when it fails again the focus is on the new "Try again", and when it works on the title.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class LoadErrorFocusTests : UiTestBase
{
    [SetUp]
    public async Task SignInNewUser() => await CreateSignedInUserAsync();

    [TestCase("/", "dashboard-retry", "/api/planned-expenses")]
    [TestCase("/expenses", "expenses-retry", "/api/expenses")]
    [TestCase("/accounts", "accounts-retry", "/api/accounts")]
    [TestCase("/categories", "categories-retry", "/api/categories")]
    [TestCase("/reports", "report-retry", "/api/reports")]
    [TestCase("/budget", "budget-retry", "/api/budgets")]
    [TestCase("/planned", "planned-retry", "/api/planned-expenses")]
    [TestCase("/groups", "groups-retry", "/api/groups")]
    [TestCase("/expenses/new", "expense-form-retry", "/api/cards/for-new-expense")]
    [TestCase("/planned/new", "planned-form-retry", "/api/cards/for-new-expense")]
    public Task The_focus_stays_on_Try_again_or_goes_to_the_title(string address, string retry, string api) =>
        TryAgainAsync(address, retry, api);

    [TestCase("expense")]
    [TestCase("account")]
    [TestCase("category")]
    [TestCase("group")]
    [TestCase("group to change")]
    [TestCase("group to add to")]
    [TestCase("expenses to add")]
    [TestCase("planned item")]
    [TestCase("planned item to pay")]
    public async Task The_focus_stays_on_Try_again_or_goes_to_the_title_on_the_page_of_one(string what)
    {
        var api = Context.APIRequest;
        var food = (await new CategoriesApi(api).FindAsync("Food")).Id;

        await (what switch
        {
            "expense" => TryAgainAsync(
                $"/expenses/{await new ExpensesApi(api).AddAsync(5m, food)}", "expense-retry", "/api/expenses/"),
            "account" => TryAgainAsync(
                $"/accounts/{await new AccountsApi(api).AddOnlineAccountAsync("Wallet")}", "account-retry", "/api/accounts/"),
            "category" => TryAgainAsync($"/categories/{food}", "category-retry", "/api/categories"),
            "group" => TryAgainAsync($"/groups/{await GroupAsync()}", "group-retry", "/api/groups/"),
            "group to change" => TryAgainAsync($"/groups/{await GroupAsync()}/edit", "group-retry", "/api/groups/"),
            "group to add to" => TryAgainAsync($"/groups/{await GroupAsync()}/add", "group-retry", "/api/groups/"),
            "expenses to add" => TryAgainAsync($"/groups/{await GroupAsync()}/add", "expenses-retry", "/api/expenses"),
            "planned item" => TryAgainAsync($"/planned/{await PlannedAsync()}", "planned-item-retry", "/api/planned-expenses/"),
            "planned item to pay" => TryAgainAsync($"/planned/{await PlannedAsync()}/pay", "pay-retry", "/api/planned-expenses/"),
            _ => throw new ArgumentOutOfRangeException(nameof(what), what, null),
        });

        Task<Guid> GroupAsync() => new GroupsApi(api).AddAsync("Trip");

        Task<Guid> PlannedAsync() => new PlannedApi(api).AddAsync("2100-01", "Rent", 5m, food);
    }

    [Test]
    public async Task The_focus_is_not_taken_from_a_link_while_the_data_loads_again()
    {
        await FailedAnswer.OnAsync(Page, "GET", "/api/accounts");
        await Page.GotoAsync("/accounts");
        var accounts = new AccountsPage(Page);
        await Expect(accounts.RetryButton).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        var again = await HeldAnswer.OfApiAsync(Page, "GET", "/api/accounts");
        var link = new NavBar(Page).ExpensesLink;

        await accounts.RetryButton.PressAsync("Enter");
        await again.Asked;
        await link.FocusAsync();
        again.Release();

        await Expect(Page.GetByTestId("accounts-empty")).ToBeVisibleAsync();
        await Expect(link).ToBeFocusedAsync();
    }

    // Archive works, but the account cannot be read again: neither Archive nor Restore is on the page.
    [Test]
    public async Task The_focus_goes_to_Try_again_when_the_account_cannot_be_read_after_Archive()
    {
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(await new AccountsApi(Context.APIRequest).AddOnlineAccountAsync("Wallet"));
        await FailedAnswer.OnAsync(Page, "GET", "/api/accounts/");

        await details.ArchiveButton.PressAsync("Enter");
        var retry = Page.GetByTestId("account-retry");
        await Expect(retry).ToBeFocusedAsync();

        await Page.UnrouteAllAsync();
        await retry.PressAsync("Enter");
        await Expect(details.RestoreButton).ToBeVisibleAsync();
        await Expect(details.Title).ToBeFocusedAsync();
    }

    // The field that was used goes away with the list.
    [Test]
    public async Task The_focus_goes_to_Try_again_when_the_sorted_expenses_cannot_be_loaded()
    {
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        await new ExpensesApi(Context.APIRequest).AddAsync(5m, food.Id);
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await FailedAnswer.OnAsync(Page, "GET", "/api/expenses");

        await list.SortBy.FocusAsync();
        await list.SortBy.SelectOptionAsync("amount");

        await Expect(list.RetryButton).ToBeFocusedAsync();
    }

    // The page also has a place of its own for the focus after these, usually the title. It counts only when the data is there.
    [TestCase("Apply filters")]
    [TestCase("Clear filters")]
    [TestCase("Next")]
    public async Task The_focus_goes_to_Try_again_when_the_expenses_cannot_be_loaded_after(string action)
    {
        await AddExpensesAsync(21);
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 2");
        await list.OpenFiltersAsync();
        await FailedAnswer.OnAsync(Page, "GET", "/api/expenses");

        await (action switch
        {
            "Apply filters" => list.ApplyFilters,
            "Clear filters" => list.ClearFilters,
            _ => list.NextPage,
        }).PressAsync("Enter");

        await Expect(list.RetryButton).ToBeFocusedAsync();
    }

    [TestCase("Search")]
    [TestCase("Next")]
    [TestCase("Add")]
    public async Task The_focus_goes_to_Try_again_when_the_expenses_to_add_cannot_be_loaded_after(string action)
    {
        await AddExpensesAsync(21);
        var groups = new GroupsApi(Context.APIRequest);
        var choose = new AddExpensesPage(Page);
        await choose.GotoAsync(await groups.AddAsync("Trip"));
        await Expect(choose.PageInfo).ToHaveTextAsync("Page 1 of 2");

        if (action == "Add")
        {
            // Taken by another group meanwhile: the choice is refused and the list is read again.
            await choose.Rows.First.GetByRole(AriaRole.Checkbox).CheckAsync();
            var all = await new ExpensesApi(Context.APIRequest).ListAsync();
            await groups.PutInAsync(await groups.AddAsync("Other"), [.. all.Select(e => e.Id)]);
        }

        await FailedAnswer.OnAsync(Page, "GET", "/api/expenses");
        await (action switch
        {
            "Search" => choose.SearchButton,
            "Next" => choose.NextButton,
            _ => choose.AddButton,
        }).PressAsync("Enter");

        await Expect(choose.RetryButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_Try_again_when_the_plan_cannot_be_read_after_Skip()
    {
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        await new PlannedApi(Context.APIRequest).AddAsync("2090-12", "Rent", 5m, food.Id);
        var plan = new PlannedPage(Page);
        await plan.GotoAsync("2090-12");
        await FailedAnswer.OnAsync(Page, "GET", "/api/planned-expenses");

        await plan.Row("Rent").Skip.PressAsync("Enter");

        await Expect(plan.RetryButton).ToBeFocusedAsync();
    }

    [TestCase("Save")]
    [TestCase("Remove")]
    public async Task The_focus_goes_to_Try_again_when_the_budget_cannot_be_read_after(string action)
    {
        await new BudgetsApi(Context.APIRequest).SetAsync("2026-10", 1000m);
        var budget = new BudgetPage(Page);
        await budget.GotoAsync();
        await budget.Amount.FillAsync("2000");
        await FailedAnswer.OnAsync(Page, "GET", "/api/budgets");

        await (action == "Save" ? budget.Save : budget.Overall.Remove).PressAsync("Enter");

        await Expect(budget.RetryButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_Try_again_when_the_group_cannot_be_read_after_Remove()
    {
        await AddExpensesAsync(1);
        var groups = new GroupsApi(Context.APIRequest);
        var id = await groups.AddAsync("Trip");
        await groups.PutInAsync(id, (await new ExpensesApi(Context.APIRequest).ListAsync()).Single().Id);
        var group = new GroupPage(Page);
        await group.GotoAsync(id);
        await FailedAnswer.OnAsync(Page, "GET", "/api/groups/");

        await Page.GetByTestId("remove-expense").PressAsync("Enter");

        await Expect(group.RetryButton).ToBeFocusedAsync();
    }

    private async Task AddExpensesAsync(int count) =>
        await new ExpensesApi(Context.APIRequest).AddManyAsync(
            count, (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id);

    private async Task TryAgainAsync(string address, string retryId, string api)
    {
        await FailedAnswer.OnAsync(Page, "GET", api);
        await Page.GotoAsync(address);
        var retry = Page.GetByTestId(retryId);
        await Expect(retry).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });

        // Held, so the first "Try again" is seen to go away before the second one is checked.
        var again = await HeldAnswer.OnAsync(Page, "GET", api, 500, "{}");
        await retry.PressAsync("Enter");
        await Expect(retry).ToHaveCountAsync(0);
        again.Release();
        await Expect(retry).ToBeFocusedAsync();

        await Page.UnrouteAllAsync();
        await retry.PressAsync("Enter");
        await Expect(retry).ToHaveCountAsync(0);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
    }
}
