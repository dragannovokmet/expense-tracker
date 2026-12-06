using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the registration page.</summary>
public sealed class RegisterPage(IPage page)
{
    public const string Path = "/register";

    public ILocator Heading => page.GetByRole(AriaRole.Heading, new() { Name = "Register" });
    public ILocator Email => page.GetByLabel("Email");
    // Exact: "Confirm password" also contains the word "password".
    public ILocator Password => page.GetByLabel("Password", new() { Exact = true });
    public ILocator ConfirmPassword => page.GetByLabel("Confirm password");
    public ILocator SubmitButton => page.GetByTestId("submit");
    public ILocator EmailError => page.GetByTestId("email-error");
    public ILocator PasswordError => page.GetByTestId("password-error");
    public ILocator ConfirmPasswordError => page.GetByTestId("confirm-password-error");
    public ILocator FormError => page.GetByTestId("form-error");

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Heading).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    public async Task FillAsync(string email, string password, string confirmPassword)
    {
        await Email.FillAsync(email);
        await Password.FillAsync(password);
        await ConfirmPassword.FillAsync(confirmPassword);
    }

    public async Task RegisterAsync(string email, string password)
    {
        await FillAsync(email, password, password);
        await SubmitButton.ClickAsync();
    }
}
