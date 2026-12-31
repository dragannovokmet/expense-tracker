using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Auth;

/// <summary>The focus stays on the button when signing in or registering is refused, or signing out fails (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AuthFocusTests : UiTestBase
{
    [Test]
    public async Task The_focus_stays_on_Sign_in_when_it_is_refused()
    {
        var login = new LoginPage(Page);
        await login.GotoAsync();
        await login.Email.FillAsync(UniqueEmail());
        await login.Password.FillAsync(Password);

        await login.SubmitButton.PressAsync("Enter");

        await Expect(login.FormError).ToBeVisibleAsync();
        await Expect(login.SubmitButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Register_when_the_email_is_taken()
    {
        var email = await CreateUserAsync();
        var register = new RegisterPage(Page);
        await register.GotoAsync();
        await register.FillAsync(email, Password, Password);

        await register.SubmitButton.PressAsync("Enter");

        await Expect(register.EmailError.Or(register.FormError)).ToBeVisibleAsync();
        await Expect(register.SubmitButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Sign_out_when_it_fails()
    {
        await CreateSignedInUserAsync();
        await new ExpensesPage(Page).GotoAsync();
        await FailedAnswer.OnAsync(Page, "POST", "/api/auth/logout");
        var navBar = new NavBar(Page);

        await navBar.SignOutButton.PressAsync("Enter");

        await Expect(navBar.SignOutError).ToBeVisibleAsync();
        await Expect(navBar.SignOutButton).ToBeFocusedAsync();
    }
}
