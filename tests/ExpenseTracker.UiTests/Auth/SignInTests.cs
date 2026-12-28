using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class SignInTests : UiTestBase
{
    [Test]
    [Category("Smoke")]
    [Property("TestCase", "TC-AUTH-014")]
    public async Task Signing_in_through_the_form_shows_the_dashboard()
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);
        var dashboard = new DashboardPage(Page);

        await login.GotoAsync();
        await login.SignInAsync(email, Password);

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/", new() { Timeout = Timeouts.AppLoad });
        // Not the title: it is there also when the dashboard could not be loaded.
        await Expect(dashboard.EmptyMessage).ToContainTextAsync("Nothing here yet for");
        await Expect(new NavBar(Page).CurrentUser).ToHaveTextAsync(email);
    }

    // EP: two classes of wrong credentials. Both must give the same message, so the form does not reveal which accounts exist.
    [TestCase("wrong password", true, "Lozinka124")]
    [TestCase("unknown email", false, "Lozinka123")]
    [Property("TestCase", "TC-AUTH-036")]
    public async Task Wrong_credentials_show_one_message_and_keep_the_user_signed_out(string kind, bool userExists, string password)
    {
        _ = kind; // names the equivalence class in the test report
        var email = userExists ? await CreateUserAsync() : UniqueEmail();
        var login = new LoginPage(Page);

        await login.GotoAsync();
        await login.SignInAsync(email, password);

        await Expect(login.FormError).ToHaveTextAsync("Invalid email or password.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/login");

        // The expense list is not reachable: opening it leads back to sign-in.
        await Page.GotoAsync(ExpensesPage.Path);
        await login.WaitUntilOpenAsync();
        await Expect(new ExpensesPage(Page).Title).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-AUTH-022")]
    public async Task After_signing_in_the_user_returns_to_the_page_they_asked_for()
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);

        await Page.GotoAsync(ExpensesPage.Path);
        await login.WaitUntilOpenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("returnUrl="));

        await login.SignInAsync(email, Password);

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses", new() { Timeout = Timeouts.AppLoad });
        await Expect(new ExpensesPage(Page).Title).ToBeVisibleAsync();
    }

    // EG: the return address is data from the URL, so an attacker can choose it. Every form that can lead to another site is tried.
    [TestCase("https://evil.example")]
    [TestCase("//evil.example")]
    [TestCase(@"/\evil.example")]
    [Property("TestCase", "TC-AUTH-023")]
    public async Task Return_address_to_another_site_is_ignored(string returnUrl)
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);
        var foreignRequests = new List<string>();
        Page.Request += (_, request) =>
        {
            // The host, not the whole address: the app's own sign-in address carries the return address in its query.
            if (new Uri(request.Url).Host.Contains("evil.example", StringComparison.Ordinal))
            {
                lock (foreignRequests)
                {
                    foreignRequests.Add(request.Url);
                }
            }
        };

        await login.GotoAsync(returnUrl);
        await login.SignInAsync(email, Password);

        // The start page of the app is shown on the app's own address.
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/", new() { Timeout = Timeouts.AppLoad });
        await Expect(new DashboardPage(Page).Title).ToBeVisibleAsync();
        lock (foreignRequests)
        {
            Assert.That(foreignRequests, Is.Empty, "The browser must never go to the other site.");
        }
    }
}
