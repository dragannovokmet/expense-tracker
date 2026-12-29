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

    // Error guessing: the status is only information, so an answer that cannot be read must not break the page.
    [Test]
    public async Task An_API_status_that_cannot_be_read_is_shown_as_unavailable()
    {
        await UnreadableAnswer.OnAsync(Page, "/health");
        var login = new LoginPage(Page);

        await login.GotoAsync();

        await Expect(login.ApiStatus).ToHaveTextAsync("Unavailable");
    }
}
