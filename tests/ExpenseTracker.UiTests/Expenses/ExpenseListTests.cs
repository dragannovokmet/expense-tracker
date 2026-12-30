using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>The expense list (US-EXP-04): order, paging, filters, search, totals, empty states and errors.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpenseListTests : ExpensesUiTestBase
{
    // The order of the rows is checked with merchants: every expense of a test has its own.
    private async Task<ExpensesPage> OpenListAsync()
    {
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        return list;
    }

    [Test]
    [Property("TestCase", "TC-EXP-040")]
    public async Task The_newest_expense_is_first_and_a_page_has_20_rows()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(1m, food, date: "2026-03-10T10:00", merchant: "Middle");
        await Expenses.AddAsync(2m, food, date: "2026-03-12T10:00", merchant: "Newest");
        await Expenses.AddAsync(3m, food, date: "2026-03-08T10:00", merchant: "Oldest");

        var list = await OpenListAsync();

        await Expect(list.Rows).ToHaveCountAsync(3);
        Assert.That(await list.MerchantsAsync(), Is.EqualTo(new[] { "Newest", "Middle", "Oldest" }));
        await Expect(list.PerPage).ToHaveValueAsync("20");
    }

    // BVA: 20 expenses are one page, and a 21st makes a second page with the oldest expense.
    [Test]
    [Property("TestCase", "TC-EXP-041")]
    public async Task Twenty_expenses_are_one_page_and_a_21st_goes_to_page_two()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddManyAsync(20, food);
        var list = await OpenListAsync();

        await Expect(list.Rows).ToHaveCountAsync(20);
        await Expect(list.PageInfo).ToHaveCountAsync(0);

        await Expenses.AddAsync(21m, food, date: "2026-01-01T10:00");
        await Page.ReloadAsync();

        await Expect(list.Rows).ToHaveCountAsync(20, new() { Timeout = Timeouts.AppLoad });
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 2");
        await Expect(list.NextPage).ToBeEnabledAsync();
        await list.NextPage.ClickAsync();

        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Rows.First.GetByTestId("expense-amount")).ToHaveTextAsync("KM 21.00");
        await Expect(list.NextPage).ToBeDisabledAsync();
    }

    // EP: page sizes 50 and 100 show that many rows.
    [Test]
    [Property("TestCase", "TC-EXP-042")]
    public async Task A_page_size_of_50_or_100_shows_that_many_rows()
    {
        await Expenses.AddManyAsync(51, await CategoryIdAsync("Food"));
        var list = await OpenListAsync();
        await Expect(list.TotalCount).ToHaveTextAsync("51 expenses");

        await list.PerPage.SelectOptionAsync("50");

        await Expect(list.Rows).ToHaveCountAsync(50);
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 2");

        await list.PerPage.SelectOptionAsync("100");

        await Expect(list.Rows).ToHaveCountAsync(51);
        await Expect(list.PageInfo).ToHaveCountAsync(0);
    }

    // EP: a category filter, also with a category that was archived after it was used.
    [Test]
    [Property("TestCase", "TC-EXP-044")]
    public async Task The_category_filter_finds_the_chosen_categories_also_an_archived_one()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), merchant: "InFood");
        await Expenses.AddAsync(20m, await CategoryIdAsync("Fuel"), merchant: "InFuel");
        var travel = await Categories.FindAsync("Travel");
        await Expenses.AddAsync(30m, travel.Id, merchant: "InTravel");
        await Categories.ArchiveAsync(travel.Id);
        var list = await OpenListAsync();
        await Expect(list.Rows).ToHaveCountAsync(3);

        await list.OpenFiltersAsync();
        await list.FilterOption("Food").CheckAsync();
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("InFood")).ToHaveCountAsync(1);

        await list.FilterOption("Travel (archived)").CheckAsync();
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("InTravel")).ToHaveCountAsync(1);
        await Expect(list.Row("InFuel")).ToHaveCountAsync(0);
    }

    // EP: the search looks in merchant, description and note, ignores case; a control that does not match is not found.
    // BVA: a search of 100 characters works, one of 101 is reported.
    [Test]
    [Property("TestCase", "TC-EXP-047")]
    public async Task Search_finds_merchant_description_and_note_and_a_too_long_search_is_reported()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(1m, food, merchant: "Bingo");
        await Expenses.AddAsync(2m, food, merchant: "Shop2", description: "bingo kartica");
        await Expenses.AddAsync(3m, food, merchant: "Shop3", note: "BINGO");
        await Expenses.AddAsync(4m, food, merchant: "Konzum");
        var list = await OpenListAsync();
        await Expect(list.Rows).ToHaveCountAsync(4);

        await list.OpenFiltersAsync();
        await list.Search.FillAsync("bingo");
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(3);
        await Expect(list.Row("Konzum")).ToHaveCountAsync(0);

        await list.Search.FillAsync(new string('x', 100));
        await list.ApplyFilters.ClickAsync();
        await Expect(list.NoResultsMessage).ToBeVisibleAsync();
        await Expect(list.SearchError).ToHaveCountAsync(0);

        await list.Search.FillAsync(new string('x', 101));
        await list.ApplyFilters.ClickAsync();
        await Expect(list.SearchError).ToHaveTextAsync("Search can have at most 100 characters.");
    }

    // The period: both days are included, and a period that ends before it starts is reported (client side, AC19).
    [Test]
    [Property("TestCase", "TC-EXP-043")]
    public async Task The_period_filter_includes_the_first_and_the_last_day_and_reports_a_reversed_period()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(1m, food, date: "2026-10-31T23:59", merchant: "BeforeOct");
        await Expenses.AddAsync(2m, food, date: "2026-11-01T00:30", merchant: "FirstDay");
        await Expenses.AddAsync(3m, food, date: "2026-11-30T23:59", merchant: "LastDay");
        await Expenses.AddAsync(4m, food, date: "2026-12-01T00:00", merchant: "AfterNov");
        var list = await OpenListAsync();

        await list.OpenFiltersAsync();
        await list.From.FillAsync("2026-11-01");
        await list.To.FillAsync("2026-11-30");
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        Assert.That(await list.MerchantsAsync(), Is.EqualTo(new[] { "LastDay", "FirstDay" }));

        await list.From.FillAsync("2026-11-30");
        await list.To.FillAsync("2026-11-01");
        await list.ApplyFilters.ClickAsync();

        await Expect(list.PeriodError).ToHaveTextAsync("The start of the period cannot be after its end.");
        await Expect(list.Rows).ToHaveCountAsync(2);
    }

    [Test]
    [Property("TestCase", "TC-EXP-052")]
    public async Task A_filter_without_results_says_so_and_clear_filters_shows_everything_again()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(10m, food, merchant: "Konzum");
        await Expenses.AddAsync(20m, food, merchant: "Bingo");
        var list = await OpenListAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);

        await list.OpenFiltersAsync();
        await list.Search.FillAsync("nothing-matches-this");
        await list.ApplyFilters.ClickAsync();

        await Expect(list.NoResultsMessage).ToHaveTextAsync("No expenses found.");
        await Expect(list.EmptyMessage).ToHaveCountAsync(0);

        await list.ClearFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.NoResultsMessage).ToHaveCountAsync(0);
        await Expect(list.Search).ToHaveValueAsync(string.Empty);
    }

    // EP: a total per currency, over all filtered expenses and not only the page shown; KM and EUR are never added together.
    [Test]
    [Property("TestCase", "TC-EXP-053")]
    public async Task Totals_are_per_currency_over_all_filtered_expenses()
    {
        var food = await CategoryIdAsync("Food");
        for (var i = 0; i < 20; i++)
        {
            await Expenses.AddAsync(12m, food);
        }

        await Expenses.AddAsync(10m, food, date: "2026-01-01T10:00");
        await Expenses.AddAsync(15m, food, currency: "EUR");
        var list = await OpenListAsync();

        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 2");
        await Expect(list.Totals).ToHaveTextAsync("KM 250.00 · EUR 15.00");
        await Expect(list.TotalCount).ToHaveTextAsync("22 expenses");

        await list.NextPage.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Totals).ToHaveTextAsync("KM 250.00 · EUR 15.00");
    }

    // EP: "No account" shows the expenses without an account (cash, and a card payment without an account).
    [Test]
    [Property("TestCase", "TC-EXP-054")]
    public async Task The_No_account_filter_shows_the_expenses_without_an_account()
    {
        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddAsync(10m, food, merchant: "WithAccount", accountId: uc);
        await Expenses.AddAsync(20m, food, merchant: "CashPaid", paymentMethod: "Cash");
        await Expenses.AddAsync(30m, food, merchant: "CardNoAccount");
        var list = await OpenListAsync();
        await Expect(list.Rows).ToHaveCountAsync(3);

        await list.OpenFiltersAsync();
        await list.FilterOption("No account").CheckAsync();
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("WithAccount")).ToHaveCountAsync(0);
    }

    // EP: the account filter, also with an archived account; "No account" can be added to the chosen accounts.
    [Test]
    [Property("TestCase", "TC-EXP-055")]
    public async Task The_account_filter_finds_the_chosen_accounts_also_an_archived_one()
    {
        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var intesa = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        await Expenses.AddAsync(10m, food, merchant: "OnUC", accountId: uc);
        await Expenses.AddAsync(20m, food, merchant: "OnIN", accountId: intesa);
        await Expenses.AddAsync(30m, food, merchant: "NoAcc");
        await Accounts.ArchiveAccountAsync(intesa);
        var list = await OpenListAsync();
        await Expect(list.Rows).ToHaveCountAsync(3);

        await list.OpenFiltersAsync();
        await list.FilterOption("UC").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("OnUC")).ToHaveCountAsync(1);

        await list.FilterOption("IN (archived)").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("OnIN")).ToHaveCountAsync(1);

        await list.FilterOption("IN (archived)").UncheckAsync();
        await list.FilterOption("No account").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("NoAcc")).ToHaveCountAsync(1);
    }

    // ST: a changed filter, the search or the sorting goes back to page 1. Moving between pages keeps the filter (control).
    [Test]
    [Property("TestCase", "TC-EXP-056")]
    public async Task A_changed_filter_search_or_sorting_goes_back_to_page_1()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddManyAsync(45, food);
        var list = await OpenListAsync();
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 3 of 3");
        await Expect(list.Rows).ToHaveCountAsync(5);

        await list.OpenFiltersAsync();
        await list.FilterOption("Food").CheckAsync();
        await list.ApplyFilters.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 3");

        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 3 of 3");
        await Expect(list.FilterOption("Food")).ToBeCheckedAsync();

        await list.Search.FillAsync("a");
        await list.Search.FillAsync(string.Empty);
        await list.ApplyFilters.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 3");

        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 3 of 3");

        await list.SortBy.SelectOptionAsync("amount");
        await Expect(list.PageInfo).ToHaveTextAsync("Page 1 of 3");
    }

    // EG: the list cannot be loaded. The message is not "No expenses found."; after Try again the list is shown.
    [Test]
    [Property("TestCase", "TC-EXP-058")]
    public async Task When_the_list_cannot_be_loaded_the_page_says_so_and_can_try_again()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), merchant: "Konzum");
        var list = new ExpensesPage(Page);
        var fail = true;
        await Page.RouteAsync(new Regex(@"/api/expenses\?"), async route =>
        {
            if (fail)
            {
                await route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" });
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await list.GotoAsync();
        await Expect(list.LoadError).ToContainTextAsync("Could not load the expenses. Try again.");
        await Expect(list.NoResultsMessage).ToHaveCountAsync(0);

        fail = false;
        await list.RetryButton.ClickAsync();

        await Expect(list.Row("Konzum")).ToHaveCountAsync(1);
        await Expect(list.LoadError).ToHaveCountAsync(0);
    }

    // ST: deleting the only expense of the last page moves the list to the last page that has expenses, never to an empty
    // page. Control: with two expenses on page 2, page 2 stays open. The list comes back as the user left it.
    [Test]
    [Property("TestCase", "TC-EXP-059")]
    public async Task Deleting_the_only_expense_on_the_last_page_shows_page_1_not_an_empty_page()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddManyAsync(20, food);
        await Expenses.AddAsync(21m, food, date: "2026-01-01T10:00", merchant: "LastOne");
        var list = await OpenListAsync();
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");

        await DeleteFromTheListAsync(list, "LastOne");

        await Expect(list.Rows).ToHaveCountAsync(20);
        await Expect(list.PageInfo).ToHaveCountAsync(0);
        await Expect(list.NoResultsMessage).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-EXP-059")]
    public async Task Deleting_one_of_two_expenses_on_page_2_keeps_page_2_open()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddManyAsync(20, food);
        await Expenses.AddAsync(21m, food, date: "2026-01-01T10:00", merchant: "OldOne");
        await Expenses.AddAsync(22m, food, date: "2026-01-02T10:00", merchant: "OlderButNewer");
        var list = await OpenListAsync();
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(list.Rows).ToHaveCountAsync(2);

        await DeleteFromTheListAsync(list, "OldOne");

        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("OlderButNewer")).ToHaveCountAsync(1);
    }

    // Opens the expense from its row, deletes it and waits until the list is back.
    private async Task DeleteFromTheListAsync(ExpensesPage list, string merchant)
    {
        var details = new ExpenseDetailsPage(Page);
        await list.Row(merchant).GetByTestId("expense-date").ClickAsync();
        await Expect(details.Title).ToBeVisibleAsync();
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(list.Title).ToBeVisibleAsync();
    }

    // A user without expenses gets an invitation, not "No expenses found.". With one expense the list is shown; a filter that
    // matches nothing gives "No expenses found." (and not the invitation).
    [Test]
    [Property("TestCase", "TC-EXP-061")]
    public async Task A_user_without_expenses_sees_an_invitation_and_not_no_results()
    {
        var list = await OpenListAsync();

        await Expect(list.EmptyMessage).ToHaveTextAsync("No expenses yet.");
        await Expect(list.AddExpenseLink).ToBeVisibleAsync();
        await Expect(list.NoResultsMessage).ToHaveCountAsync(0);

        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), merchant: "Konzum");
        await Page.ReloadAsync();

        await Expect(list.Row("Konzum")).ToHaveCountAsync(1, new() { Timeout = Timeouts.AppLoad });
        await Expect(list.EmptyMessage).ToHaveCountAsync(0);

        await list.OpenFiltersAsync();
        await list.Search.FillAsync("nothing-matches-this");
        await list.ApplyFilters.ClickAsync();

        await Expect(list.NoResultsMessage).ToHaveTextAsync("No expenses found.");
        await Expect(list.EmptyMessage).ToHaveCountAsync(0);
    }
}
