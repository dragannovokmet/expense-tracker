using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class SignOutTests : UiTestBase
{
    [Test]
    [Property("TestCase", "TC-AUTH-024")]
    public async Task Signing_out_shows_the_sign_in_page_at_exactly_login()
    {
        await CreateSignedInUserAsync();
        var expenses = new ExpensesPage(Page);
        var navBar = new NavBar(Page);

        await expenses.GotoAsync();
        await navBar.SignOutAsync(); // waits for exactly /login (no returnUrl) and the app

        await Expect(new LoginPage(Page).Heading).ToBeVisibleAsync();
        await Expect(navBar.CurrentUser).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-AUTH-025")]
    public async Task After_signing_out_the_back_button_and_a_direct_address_lead_to_sign_in()
    {
        var email = await CreateSignedInUserAsync();
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        await new ExpensesApi(Context.APIRequest).AddAsync(35.58m, food, merchant: "Konzum");
        var expenses = new ExpensesPage(Page);
        var navBar = new NavBar(Page);
        var login = new LoginPage(Page);

        // Control: signed in, the expense list shows the user's expense.
        await expenses.GotoAsync();
        await Expect(navBar.CurrentUser).ToHaveTextAsync(email);
        await Expect(expenses.Row("Konzum")).ToHaveCountAsync(1);

        await navBar.SignOutAsync();

        // Back leads to the expense page in the history, but it must not show anything of the user.
        await Page.GoBackAsync();
        await login.WaitUntilOpenAsync();
        await Expect(expenses.Title).ToHaveCountAsync(0);
        await Expect(expenses.Rows).ToHaveCountAsync(0);

        await Page.GotoAsync(ExpensesPage.Path);
        await login.WaitUntilOpenAsync();
        await Expect(expenses.Title).ToHaveCountAsync(0);
        await Expect(expenses.Rows).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-AUTH-035")]
    public async Task Signing_out_in_a_second_tab_after_the_session_ended_still_leads_to_sign_in()
    {
        await CreateSignedInUserAsync();
        var tab1 = Page;
        var tab2 = await Context.NewPageAsync();
        var expenses1 = new ExpensesPage(tab1);
        var expenses2 = new ExpensesPage(tab2);

        await expenses1.GotoAsync();
        await expenses2.GotoAsync();

        await new NavBar(tab1).SignOutAsync();

        // Tab 2 still shows the signed-in page, but its session is gone: the server answers 401, which counts as signed out.
        var navBar2 = new NavBar(tab2);
        await Expect(navBar2.CurrentUser).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await navBar2.SignOutAsync();

        await Expect(new LoginPage(tab2).Heading).ToBeVisibleAsync();
        await Expect(navBar2.SignOutError).ToHaveCountAsync(0);
    }

    // EG: the two kinds of failure of the sign-out request: no connection and an error answer from the server.
    [TestCase("connection refused")]
    [TestCase("server error 500")]
    [Property("TestCase", "TC-AUTH-037")]
    public async Task Sign_out_that_the_server_does_not_confirm_keeps_the_user_signed_in(string failure)
    {
        var email = await CreateSignedInUserAsync();
        var expenses = new ExpensesPage(Page);
        var navBar = new NavBar(Page);

        await expenses.GotoAsync();
        await Expect(navBar.CurrentUser).ToHaveTextAsync(email);
        // A marker in the page proves "no reload happened": a reload would delete it.
        await Page.EvaluateAsync("window.__marker = 1");

        await Page.RouteAsync("**/api/auth/logout", async route =>
        {
            if (route.Request.Method == "OPTIONS")
            {
                await route.FallbackAsync(); // the browser's permission check goes to the real API
            }
            else if (failure == "connection refused")
            {
                await route.AbortAsync("connectionrefused");
            }
            else
            {
                await route.FulfillAsync(new()
                {
                    Status = 500,
                    Headers = new Dictionary<string, string>
                    {
                        ["Access-Control-Allow-Origin"] = TestSettings.WebBaseUrl,
                        ["Access-Control-Allow-Credentials"] = "true",
                    },
                });
            }
        });

        await navBar.SignOutButton.ClickAsync();

        // Wait for the message (the state), then check that nothing else happened.
        await Expect(navBar.SignOutError).ToHaveTextAsync("Could not sign out. Check your connection and try again.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses");
        await Expect(navBar.CurrentUser).ToHaveTextAsync(email);
        Assert.That(await Page.EvaluateAsync<int?>("window.__marker"), Is.EqualTo(1), "The page must not have been reloaded.");

        // The session cookie cannot be read by the page, so the proof of "still signed in" is a reload.
        await Page.ReloadAsync();
        await Expect(expenses.Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(navBar.CurrentUser).ToHaveTextAsync(email);

        // Control: with the server available, the same button signs the user out (and the reload removes the marker).
        await Page.EvaluateAsync("window.__marker = 1");
        await Page.UnrouteAsync("**/api/auth/logout");
        await navBar.SignOutAsync();
        Assert.That(await Page.EvaluateAsync<int?>("window.__marker"), Is.Null, "A successful sign-out reloads the page.");
    }
}
