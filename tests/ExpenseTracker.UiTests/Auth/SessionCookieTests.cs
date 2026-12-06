using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class SessionCookieTests : UiTestBase
{
    // The browser part of TC-AUTH-038 (the Set-Cookie attributes are checked by the integration tests).
    private const string CookieName = "expense_tracker_session";

    [Test]
    [Property("TestCase", "TC-AUTH-038")]
    public async Task Session_cookie_is_not_readable_by_page_scripts_after_signing_in()
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);

        await login.GotoAsync();
        await login.SignInAsync(email, Password);
        await Expect(new NavBar(Page).CurrentUser).ToHaveTextAsync(email, new() { Timeout = Timeouts.AppLoad });

        // Control: the session cookie exists in the browser (otherwise "not readable" would prove nothing)...
        var cookies = await Context.CookiesAsync([TestSettings.ApiBaseUrl]);
        Assert.That(cookies.Select(c => c.Name), Does.Contain(CookieName));
        Assert.That(cookies.Single(c => c.Name == CookieName).HttpOnly, Is.True);
        // ...but a script on the page cannot read it.
        var visibleToScripts = await Page.EvaluateAsync<string>("document.cookie");
        Assert.That(visibleToScripts, Does.Not.Contain(CookieName));
    }
}
