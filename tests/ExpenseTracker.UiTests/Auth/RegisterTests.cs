using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class RegisterTests : UiTestBase
{
    [Test]
    [Category("Smoke")]
    [Property("TestCase", "TC-AUTH-001")]
    public async Task Registering_through_the_form_signs_the_user_in_and_shows_the_empty_expense_list()
    {
        var email = UniqueEmail();
        var register = new RegisterPage(Page);
        var navBar = new NavBar(Page);
        var expenses = new ExpensesPage(Page);

        await register.GotoAsync();
        await register.RegisterAsync(email, Password);

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses", new() { Timeout = Timeouts.AppLoad });
        await Expect(expenses.EmptyMessage).ToHaveTextAsync("No expenses yet.");
        await Expect(navBar.CurrentUser).ToHaveTextAsync(email);
    }

    [Test]
    [Property("TestCase", "TC-AUTH-010")]
    public async Task Different_password_confirmation_is_rejected_and_no_user_is_created()
    {
        var email = UniqueEmail();
        var register = new RegisterPage(Page);

        await register.GotoAsync();
        await register.FillAsync(email, "Lozinka123", "Lozinka124");
        await register.SubmitButton.ClickAsync();

        await Expect(register.ConfirmPasswordError).ToHaveTextAsync("Passwords do not match.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/register");
        // Independent check through the API: the account does not exist (the confirmation is never sent to the API).
        Assert.That(await ApiSignInStatusAsync(email, "Lozinka123"), Is.EqualTo(401));
    }

    [Test]
    [Property("TestCase", "TC-AUTH-011")]
    public async Task Validation_messages_are_shown_next_to_the_fields_and_nothing_is_sent_until_fixed()
    {
        var email = UniqueEmail();
        var register = new RegisterPage(Page);
        var registerRequests = 0;
        Page.Request += (_, request) =>
        {
            if (request.Method == "POST" && request.Url.EndsWith("/api/auth/register", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref registerRequests);
            }
        };

        await register.GotoAsync();
        await register.FillAsync("ana@", "abc", "abc");
        await register.SubmitButton.ClickAsync();

        await Expect(register.EmailError).ToHaveTextAsync("Enter a valid email address.");
        await Expect(register.PasswordError).ToHaveTextAsync("Password must be at least 8 characters and contain a letter and a digit.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/register");
        Assert.That(registerRequests, Is.Zero, "Nothing may be sent while the form is invalid.");

        // Control: once both fields are fixed, the same form is sent and the user is registered.
        await register.RegisterAsync(email, Password);
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses", new() { Timeout = Timeouts.AppLoad });
        Assert.That(registerRequests, Is.EqualTo(1));
    }
}
