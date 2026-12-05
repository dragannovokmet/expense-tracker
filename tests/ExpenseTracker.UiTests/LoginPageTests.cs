using ExpenseTracker.UiTests.Pages;

namespace ExpenseTracker.UiTests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class LoginPageTests : PageTest
{
    // Replaces the old home-page check: the API status moved to the footer of the sign-in page.
    [Test]
    public async Task Login_page_shows_healthy_api_status()
    {
        var login = new LoginPage(Page);

        await login.OpenAsync();

        await Expect(Page).ToHaveTitleAsync("Sign in - Expense Tracker");
        await Expect(login.Heading).ToBeVisibleAsync();
        await Expect(login.ApiStatus).ToHaveTextAsync("Healthy");
    }
}
