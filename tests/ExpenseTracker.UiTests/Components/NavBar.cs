using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Components;

/// <summary>The top bar that every page has: app name, signed-in user and the Sign out button.</summary>
public sealed class NavBar(IPage page)
{
    public ILocator AppName => page.GetByTestId("app-name");
    public ILocator CurrentUser => page.GetByTestId("current-user");
    public ILocator SignOutButton => page.GetByTestId("sign-out");
    public ILocator ExpensesLink => page.GetByTestId("nav-expenses");
    public ILocator AccountsLink => page.GetByTestId("nav-accounts");
    public ILocator SignOutError => page.GetByTestId("sign-out-error");

    /// <summary>
    /// Clicks Sign out and waits for the result of a successful sign-out: the page is loaded again at exactly
    /// /login (no return address) and the app is up. It waits for that state, never for a fixed time.
    /// </summary>
    public async Task SignOutAsync()
    {
        await SignOutButton.ClickAsync();
        await Expect(page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/login", new() { Timeout = Timeouts.AppLoad });
        await Expect(AppName).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
