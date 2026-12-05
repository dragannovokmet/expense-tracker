using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the sign-in page.</summary>
public sealed class LoginPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" });

    public ILocator ApiStatus => page.GetByTestId("api-status");

    public async Task OpenAsync() => await page.GotoAsync($"{TestSettings.WebBaseUrl}/login");
}
