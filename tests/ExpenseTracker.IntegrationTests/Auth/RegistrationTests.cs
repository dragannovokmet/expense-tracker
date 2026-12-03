using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Dapper;

namespace ExpenseTracker.IntegrationTests.Auth;

public sealed class RegistrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Copied from the acceptance criteria (US-AUTH-01/AC2, TC-AUTH-003), not taken from the production code.
    private const string DuplicateEmailMessage = "An account with this email already exists.";

    // TC-AUTH-012: the registration response contains neither the password nor its hash.
    [Fact]
    public async Task Registration_response_contains_neither_the_password_nor_the_hash()
    {
        using var client = factory.CreateClient();
        var email = ApiFactory.UniqueEmail();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email, password = "Lozinka123" }, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var db = await TestDatabase.OpenConnectionAsync();
        var storedHash = await db.QuerySingleAsync<string>(
            "SELECT PasswordHash FROM AspNetUsers WHERE NormalizedEmail = UPPER(@email)", new { email });

        Assert.DoesNotContain("Lozinka123", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(storedHash, body, StringComparison.Ordinal);
        Assert.DoesNotContain("hash", body, StringComparison.OrdinalIgnoreCase);
    }

    // TC-AUTH-033, error guessing: two registrations with the same email at the same moment.
    // Exactly one succeeds; the other gets the duplicate message, never a server error.
    [Fact]
    public async Task Two_registrations_with_the_same_email_at_the_same_moment_create_one_user()
    {
        var email = ApiFactory.UniqueEmail();
        using var first = factory.CreateClient();
        using var second = factory.CreateClient();

        // Status and body are read first and the responses disposed right away, so an assertion that
        // fails later cannot leave them undisposed.
        var results = await Task.WhenAll(
            RegisterAsync(first, email),
            RegisterAsync(second, email));

        var statuses = results.Select(r => r.Status).OrderBy(s => s).ToArray();
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statuses);

        var rejected = results.Single(r => r.Status == HttpStatusCode.Conflict);
        Assert.Equal(DuplicateEmailMessage, rejected.Body.GetProperty("errors").GetProperty("email")[0].GetString());

        await using var db = await TestDatabase.OpenConnectionAsync();
        var count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM AspNetUsers WHERE NormalizedEmail = UPPER(@email)", new { email });
        Assert.Equal(1, count);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> RegisterAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email, password = "Lozinka123" }, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return (response.StatusCode, body);
    }
}
