using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class LoginPageTests : UiTestBase
{
    // Replaces the old home-page check: the API status moved to the footer of the sign-in page.
    [Test]
    [Category("Smoke")]
    public async Task Login_page_shows_healthy_api_status()
    {
        var login = new LoginPage(Page);

        await login.GotoAsync();

        await Expect(Page).ToHaveTitleAsync("Sign in - Expense Tracker");
        await Expect(login.Heading).ToBeVisibleAsync();
        await Expect(login.ApiStatus).ToHaveTextAsync("Healthy");
    }
}
