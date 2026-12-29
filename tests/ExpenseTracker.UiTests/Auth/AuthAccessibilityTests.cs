using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Auth;

/// <summary>Automatic accessibility check, phone width and keyboard of sign-in and registration (risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AuthAccessibilityTests : UiTestBase
{
    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [TestCase(1280, 720)]
    [TestCase(390, 844)]
    public async Task Sign_in_and_registration_have_no_WCAG_2_1_AA_violations_and_fit_the_screen(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        var login = new LoginPage(Page);
        var register = new RegisterPage(Page);

        await login.GotoAsync();
        await Expect(login.ApiStatus).ToHaveTextAsync("Healthy");
        await CheckAsync("sign-in");

        await login.SignInAsync("not-an-email", Password);
        await Expect(login.EmailError).ToBeVisibleAsync();
        await CheckAsync("sign-in with a wrong email");

        await login.SignInAsync(UniqueEmail(), Password);
        await Expect(login.FormError).ToBeVisibleAsync();
        await CheckAsync("sign-in that was refused");

        await register.GotoAsync();
        await CheckAsync("registration");

        await register.FillAsync("not-an-email", "short", "different");
        await register.SubmitButton.ClickAsync();
        await Expect(register.EmailError).ToBeVisibleAsync();
        await Expect(register.PasswordError).ToBeVisibleAsync();
        await Expect(register.ConfirmPasswordError).ToBeVisibleAsync();
        await CheckAsync("registration with errors");
    }

    // Error guessing: the first thing a user of the keyboard meets. The order of Tab and Enter in the last field.
    [Test]
    public async Task A_user_can_sign_in_with_the_keyboard_only()
    {
        var email = await CreateUserAsync();
        var login = new LoginPage(Page);
        await login.GotoAsync();

        await login.Email.FocusAsync();
        await Page.Keyboard.TypeAsync(email);
        await Page.Keyboard.PressAsync("Tab");
        await Expect(login.Password).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync(Password);
        await Page.Keyboard.PressAsync("Tab");
        await Expect(login.SubmitButton).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(new DashboardPage(Page).Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    private async Task CheckAsync(string state)
    {
        await Page.AssertNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync(state);
    }
}
