using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>What the expense list keeps and shows while it works (state of the list, focus, filter input).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpenseListStateTests : UiTestBase
{
    // Decision table: the filter text and the message the user must see (the rules of the amount field, US-EXP-01/AC15, AC18).
    [Property("TestCase", "TC-EXP-062")]
    [TestCase("1,000", "Amount can have at most 2 decimals.")]
    [TestCase("1.000", "Amount can have at most 2 decimals.")]
    [TestCase("abc", "Amount is not a valid number.")]
    [TestCase("1.234,56", "Amount is not a valid number.")]
    public async Task A_filter_amount_that_could_be_misread_is_reported(string text, string message)
    {
        await CreateSignedInUserAsync();
        var categoryId = await new CategoriesApi(Context.APIRequest).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        await new ExpensesApi(Context.APIRequest).AddAsync(10.00m, categoryId);
        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();

        await expenses.OpenFiltersAsync();
        await expenses.MinimumAmount.FillAsync(text);
        await expenses.ApplyFilters.ClickAsync();

        await Expect(expenses.AmountError).ToHaveTextAsync(message);
        await Expect(expenses.Rows).ToHaveCountAsync(1);
    }

    // Positive control of the same level: a decimal comma is a valid filter amount and the list is filtered by it.
    [Test]
    [Property("TestCase", "TC-EXP-062")]
    public async Task A_filter_amount_with_a_decimal_comma_filters_the_list()
    {
        await CreateSignedInUserAsync();
        var categoryId = await new CategoriesApi(Context.APIRequest).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        var api = new ExpensesApi(Context.APIRequest);
        await api.AddAsync(10.00m, categoryId);
        await api.AddAsync(10.50m, categoryId);
        await api.AddAsync(20.00m, categoryId);
        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();
        await Expect(expenses.TotalCount).ToHaveTextAsync("3 expenses");

        await expenses.OpenFiltersAsync();
        await expenses.MinimumAmount.FillAsync("10,5");
        await expenses.ApplyFilters.ClickAsync();

        await Expect(expenses.TotalCount).ToHaveTextAsync("2 expenses");
        await Expect(expenses.AmountError).ToHaveCountAsync(0);
    }

    // The buttons stay on the screen while a page loads, so a keyboard user does not lose the focus (and the place on the page).
    [Test]
    [Property("TestCase", "TC-EXP-063")]
    public async Task The_focus_stays_on_the_Next_button_when_the_next_page_loads()
    {
        await CreateSignedInUserAsync();
        var categoryId = await new CategoriesApi(Context.APIRequest).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        var api = new ExpensesApi(Context.APIRequest);
        await Task.WhenAll(Enumerable.Range(1, 41).Select(i => api.AddAsync(i, categoryId)));
        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();
        await Expect(expenses.PageInfo).ToHaveTextAsync("Page 1 of 3");

        await expenses.NextPage.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(expenses.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await Expect(expenses.NextPage).ToBeFocusedAsync();
        await Expect(expenses.Results).ToHaveAttributeAsync("aria-busy", "false");
    }

    // Negative part of TC-EXP-063: the buttons stay, so a second click before the answer must not skip a page.
    // The answer of the server is slowed down (intercepted), so the second click really comes while the page loads.
    [Test]
    [Property("TestCase", "TC-EXP-063")]
    public async Task A_double_click_on_Next_moves_one_page_only()
    {
        await CreateSignedInUserAsync();
        var categoryId = await new CategoriesApi(Context.APIRequest).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        var api = new ExpensesApi(Context.APIRequest);
        await Task.WhenAll(Enumerable.Range(1, 41).Select(i => api.AddAsync(i, categoryId)));
        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();
        await Expect(expenses.PageInfo).ToHaveTextAsync("Page 1 of 3");

        await Page.RouteAsync(new Regex(@"/api/expenses\?"), async route =>
        {
            await Task.Delay(1000);
            await route.ContinueAsync();
        });
        await expenses.NextPage.DblClickAsync();

        await Expect(expenses.Results).ToHaveAttributeAsync("aria-busy", "false");
        await Expect(expenses.PageInfo).ToHaveTextAsync("Page 2 of 3");
    }

    // A session that ends by itself (here: the cookie is gone) does not reload the page. The next user who signs in
    // in the same open app must not inherit the filters of the previous one.
    [Test]
    [Property("TestCase", "TC-EXP-064")]
    public async Task A_user_who_signs_in_after_the_session_ended_does_not_inherit_the_previous_filters()
    {
        // User B has an expense; the data is set up with a separate client so the browser stays with user A.
        var emailB = await CreateUserAsync();
        var apiB = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.ApiBaseUrl });
        var loginB = await apiB.PostAsync("/api/auth/login", new() { DataObject = new { email = emailB, password = Password } });
        Assert.That(loginB.Status, Is.EqualTo(200), "Setup: user B must be able to sign in through the API.");
        var categoryB = await new CategoriesApi(apiB).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        await new ExpensesApi(apiB).AddAsync(10.00m, categoryB);
        await apiB.DisposeAsync();

        await CreateSignedInUserAsync();
        var categoryA = await new CategoriesApi(Context.APIRequest).AddAsync($"Cat {Guid.NewGuid():N}"[..12]);
        await new ExpensesApi(Context.APIRequest).AddAsync(20.00m, categoryA);
        var expenses = new ExpensesPage(Page);
        await expenses.GotoAsync();

        await expenses.OpenFiltersAsync();
        await expenses.Search.FillAsync("nothing-matches-this");
        await expenses.ApplyFilters.ClickAsync();
        await Expect(expenses.NoResultsMessage).ToBeVisibleAsync();

        // The session of A ends. The next request of the page is answered with 401, and the app sends the user to sign in.
        await Context.ClearCookiesAsync();
        await expenses.ApplyFilters.ClickAsync();
        var login = new LoginPage(Page);
        await login.WaitUntilOpenAsync();

        await login.SignInAsync(emailB, Password);

        await Expect(expenses.Rows).ToHaveCountAsync(1, new() { Timeout = Timeouts.AppLoad });
        await Expect(expenses.NoResultsMessage).ToHaveCountAsync(0);
        await Expect(expenses.Search).ToHaveValueAsync(string.Empty);
    }
}
