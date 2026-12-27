using System.Text.Json;

namespace ExpenseTracker.ApiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SignInTests : ApiTestBase
{
    // Copied from the acceptance criterion (US-AUTH-02/AC3), not taken from the production code.
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    // TC-AUTH-015, equivalence partitioning: letter case and surrounding spaces of the email are ignored,
    // but any other difference is not.
    [Test]
    public async Task Email_case_and_surrounding_spaces_are_ignored_at_sign_in()
    {
        var email = UniqueEmail();
        await RegisterUserAsync(Api, email);

        var variant = await SignInAsync(await NewContextAsync(), $" {email.ToUpperInvariant()} ");
        var oneCharacterDifferent = await SignInAsync(await NewContextAsync(), email[..^1]);

        Assert.That(variant.Status, Is.EqualTo(200));
        Assert.That(oneCharacterDifferent.Status, Is.EqualTo(401));
        Assert.That(await DetailAsync(oneCharacterDifferent), Is.EqualTo(InvalidCredentialsMessage));
    }

    // TC-AUTH-016, equivalence partitioning: correct password (control) and wrong password.
    // Smoke: registration and sign-in work, and the API does not let everyone in.
    [Test]
    [Category("Smoke")]
    public async Task Wrong_password_is_rejected()
    {
        var email = UniqueEmail();
        await RegisterUserAsync(Api, email);

        var correct = await SignInAsync(await NewContextAsync(), email, Password);
        var wrong = await SignInAsync(await NewContextAsync(), email, "Lozinka124");

        Assert.That(correct.Status, Is.EqualTo(200));
        Assert.That(wrong.Status, Is.EqualTo(401));
        Assert.That(await DetailAsync(wrong), Is.EqualTo(InvalidCredentialsMessage));
    }

    // TC-AUTH-017, error guessing: an unknown email gets the same answer as a wrong password,
    // so the answer does not reveal whether an email has an account.
    [Test]
    public async Task Unknown_email_gets_the_same_answer_as_a_wrong_password()
    {
        var email = UniqueEmail();
        await RegisterUserAsync(Api, email);

        var wrongPassword = await SignInAsync(await NewContextAsync(), email, "Lozinka124");
        var unknownEmail = await SignInAsync(await NewContextAsync(), UniqueEmail(), Password);

        // Both statuses are checked on their own: two identical 500 answers would otherwise pass.
        Assert.That(wrongPassword.Status, Is.EqualTo(401));
        Assert.That(unknownEmail.Status, Is.EqualTo(401));
        Assert.That(await ComparableBodyAsync(unknownEmail), Is.EqualTo(await ComparableBodyAsync(wrongPassword)));
    }

    /// <summary>The response body without "traceId", which is different for every request by design.</summary>
    private static async Task<string> ComparableBodyAsync(Microsoft.Playwright.IAPIResponse response)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());
        var fields = json.RootElement.EnumerateObject()
            .Where(p => p.Name != "traceId")
            .Select(p => $"{p.Name}={p.Value.GetRawText()}");
        return string.Join(";", fields);
    }
}
