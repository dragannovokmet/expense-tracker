using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the sign-in page. It offers locators and actions; assertions are in the tests.</summary>
public sealed class LoginPage(IPage page)
{
    public const string Path = "/login";

    public ILocator Heading => page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" });
    public ILocator Email => page.GetByLabel("Email");
    public ILocator Password => page.GetByLabel("Password", new() { Exact = true });
    public ILocator SubmitButton => page.GetByTestId("submit");
    public ILocator EmailError => page.GetByTestId("email-error");
    public ILocator FormError => page.GetByTestId("form-error");
    public ILocator RegisterLink => page.GetByTestId("register-link");
    public ILocator ApiStatus => page.GetByTestId("api-status");

    /// <summary>Opens the page and waits until the app has loaded (the first load of the WebAssembly app is slow).</summary>
    public async Task GotoAsync(string? returnUrl = null)
    {
        var query = returnUrl is null ? "" : $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
        await page.GotoAsync($"{Path}{query}");
        await WaitUntilOpenAsync();
    }

    /// <summary>Waits until the sign-in page is shown (for example after a redirect), whatever the query string is.</summary>
    public async Task WaitUntilOpenAsync()
    {
        await Expect(page).ToHaveURLAsync(new Regex(@"/login(\?.*)?$"), new() { Timeout = Timeouts.AppLoad });
        await Expect(Heading).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    public async Task SignInAsync(string email, string password)
    {
        await Email.FillAsync(email);
        await Password.FillAsync(password);
        await SubmitButton.ClickAsync();
    }
}
