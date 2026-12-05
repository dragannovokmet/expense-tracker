using System.Text.Json;

using Dapper;

namespace ExpenseTracker.ApiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class RegisterTests : ApiTestBase
{
    // Copied from the acceptance criteria (US-AUTH-01/AC2, AC4, AC5), not taken from the production code.
    private const string DuplicateEmailMessage = "An account with this email already exists.";
    private const string InvalidEmailMessage = "Enter a valid email address.";
    private const string TooWeakMessage = "Password must be at least 8 characters and contain a letter and a digit.";

    // TC-AUTH-002: registration through the API stores exactly one user, with the email normalized.
    [Test]
    public async Task Registration_stores_exactly_one_user()
    {
        var email = UniqueEmail();

        var response = await RegisterAsync(Api, email);

        Assert.That(response.Status, Is.EqualTo(201));
        await using var db = await OpenDatabaseAsync();
        var stored = (await db.QueryAsync<string>(
            "SELECT Email FROM AspNetUsers WHERE NormalizedEmail = UPPER(@email)", new { email })).ToList();
        Assert.That(stored, Is.EqualTo(new[] { email }));
    }

    // TC-AUTH-003: an email that already exists is rejected, and no second user is created.
    [Test]
    public async Task Registration_with_an_existing_email_is_rejected()
    {
        var email = UniqueEmail();
        var first = await RegisterAsync(Api, email);
        Assert.That(first.Status, Is.EqualTo(201));

        var second = await RegisterAsync(await NewContextAsync(), email);

        Assert.That(second.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(second, "email"), Is.EqualTo(DuplicateEmailMessage));
        Assert.That(await CountUsersAsync(email), Is.EqualTo(1));
    }

    // TC-AUTH-004, equivalence partitioning: the email is stored normalized, and variants that differ
    // only in letter case or surrounding spaces count as the same email.
    [Test]
    public async Task Email_is_compared_without_case_and_surrounding_spaces()
    {
        var local = $"Ana+{Guid.NewGuid():N}";
        var normalized = $"{local.ToLowerInvariant()}@example.com";

        var first = await RegisterAsync(Api, $" {local}@Example.COM ");
        Assert.That(first.Status, Is.EqualTo(201));

        await using var db = await OpenDatabaseAsync();
        var storedEmail = await db.QuerySingleAsync<string>(
            "SELECT Email FROM AspNetUsers WHERE NormalizedEmail = UPPER(@normalized)", new { normalized });
        Assert.That(storedEmail, Is.EqualTo(normalized));

        foreach (var variant in new[] { normalized.ToUpperInvariant(), normalized + " ", normalized })
        {
            var response = await RegisterAsync(await NewContextAsync(), variant);
            Assert.That(response.Status, Is.EqualTo(409), $"Variant '{variant}'");
        }

        Assert.That(await CountUsersAsync(normalized), Is.EqualTo(1));
    }

    // Error guessing: a body the API cannot read is rejected with 400, as a ProblemDetails with its "errors" under
    // other keys than "email" and "password". The web app depends on this: it shows a general message for such answers.
    [TestCase("""{"email":5,"password":"Lozinka123"}""")]
    [TestCase("this is not json")]
    public async Task Unreadable_body_is_rejected_with_a_problem_details_400(string body)
    {
        var response = await Api.PostAsync("/api/auth/register",
            new() { Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" }, Data = body });
        var text = await response.TextAsync();
        using var json = JsonDocument.Parse(text);
        var errors = json.RootElement.GetProperty("errors");

        Assert.Multiple(() =>
        {
            Assert.That(response.Status, Is.EqualTo(400));
            Assert.That(response.Headers["content-type"], Does.StartWith("application/problem+json"));
            Assert.That(errors.TryGetProperty("email", out _), Is.False);
            Assert.That(errors.TryGetProperty("password", out _), Is.False);
            Assert.That(errors.EnumerateObject().Count(), Is.GreaterThan(0));
        });
    }

    // TC-AUTH-006, equivalence partitioning: an invalid email is rejected by the API and no user is created.
    [Test]
    public async Task Invalid_email_is_rejected()
    {
        // No user with this email can ever exist, so the count must be 0 even with tests running in parallel.
        const string email = "ana.example.com";

        var response = await RegisterAsync(Api, email);

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "email"), Is.EqualTo(InvalidEmailMessage));
        Assert.That(await CountUsersAsync(email), Is.EqualTo(0));
    }

    // TC-AUTH-009, boundary value analysis: 7 characters are rejected and no user is created;
    // 8 characters are accepted (positive control on the other side of the boundary).
    [Test]
    public async Task Password_length_boundary_is_8_characters()
    {
        var tooShortEmail = UniqueEmail();
        var shortEnoughEmail = UniqueEmail();

        var tooShort = await RegisterAsync(Api, tooShortEmail, "abcdef1");
        var exactlyEight = await RegisterAsync(await NewContextAsync(), shortEnoughEmail, "abcdefg1");

        Assert.That(tooShort.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(tooShort, "password"), Is.EqualTo(TooWeakMessage));
        Assert.That(await CountUsersAsync(tooShortEmail), Is.EqualTo(0));

        Assert.That(exactlyEight.Status, Is.EqualTo(201));
        Assert.That(await CountUsersAsync(shortEnoughEmail), Is.EqualTo(1));
    }

    // TC-AUTH-034, error guessing: spaces around the password are part of it.
    [Test]
    public async Task Password_is_not_trimmed()
    {
        var email = UniqueEmail();
        await RegisterUserAsync(Api, email, " Lozinka123 ");

        var withSpaces = await SignInAsync(await NewContextAsync(), email, " Lozinka123 ");
        var withoutSpaces = await SignInAsync(await NewContextAsync(), email, "Lozinka123");

        Assert.That(withSpaces.Status, Is.EqualTo(200));
        Assert.That(withoutSpaces.Status, Is.EqualTo(401));
    }

    private static async Task<int> CountUsersAsync(string email)
    {
        await using var db = await OpenDatabaseAsync();
        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM AspNetUsers WHERE NormalizedEmail = UPPER(@email)", new { email = email.Trim() });
    }
}
