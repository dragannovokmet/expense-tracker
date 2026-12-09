using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Dapper;

namespace ExpenseTracker.IntegrationTests.Accounts;

/// <summary>
/// Two requests at the same moment (R17). Both pass every check in the code, so only the unique index
/// in the database can stop the second one, and the API must turn that into 409, never a server error.
/// </summary>
public sealed class AccountConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";

    // TC-ACC-018: the same number in the same currency, once as a domestic number and once as an IBAN,
    // with different names, so the number index answers and not the name index.
    [Fact]
    public async Task Same_number_sent_twice_at_the_same_moment_creates_one_account()
    {
        var user = await factory.CreateUserAsync(Password);
        using var first = await SignedInClientAsync(user.Email!);
        using var second = await SignedInClientAsync(user.Email!);

        var results = await Task.WhenAll(
            AddAsync(first, new { type = "Bank", name = "First " + Guid.NewGuid().ToString("N")[..8], currency = "BAM", number = "3380001234567863" }),
            AddAsync(second, new { type = "Bank", name = "Second " + Guid.NewGuid().ToString("N")[..8], currency = "BAM", number = "BA393380001234567863" }));

        AssertOneCreatedOneConflict(results, "number", "You already have an account with this number.");
        Assert.Equal(1, await CountAccountsAsync(user.Id));
    }

    // TC-ACC-021: the same name twice for online accounts, which have no number.
    [Fact]
    public async Task Same_name_sent_twice_at_the_same_moment_creates_one_account()
    {
        var user = await factory.CreateUserAsync(Password);
        using var first = await SignedInClientAsync(user.Email!);
        using var second = await SignedInClientAsync(user.Email!);
        var body = new { type = "Online", name = "AirCash - KM", currency = "BAM", provider = "AirCash" };

        var results = await Task.WhenAll(AddAsync(first, body), AddAsync(second, body));

        AssertOneCreatedOneConflict(results, "name", "You already have an account with this name.");
        Assert.Equal(1, await CountAccountsAsync(user.Id));
    }

    private async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        try
        {
            using var response = await ApiFactory.SignInAsync(client, email, Password);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    // The status and the body are read at once and the response is disposed.
    private static async Task<(HttpStatusCode Status, JsonElement Body)> AddAsync(HttpClient client, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/accounts", body, TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return (response.StatusCode, json.RootElement.Clone());
    }

    private static void AssertOneCreatedOneConflict(
        (HttpStatusCode Status, JsonElement Body)[] results, string field, string message)
    {
        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            results.Select(r => r.Status).OrderBy(s => s).ToArray());

        var rejected = results.Single(r => r.Status == HttpStatusCode.Conflict);
        Assert.Equal(message, rejected.Body.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    private static async Task<int> CountAccountsAsync(string userId)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        return await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM Accounts WHERE UserId = @userId", new { userId });
    }
}
