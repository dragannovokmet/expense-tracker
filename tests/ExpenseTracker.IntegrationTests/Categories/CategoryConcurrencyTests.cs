using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Dapper;

namespace ExpenseTracker.IntegrationTests.Categories;

/// <summary>
/// Two requests at the same moment (R17). They overlap only sometimes, so each case is repeated, with a
/// new user every time.
/// </summary>
public sealed class CategoryConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const int Attempts = 20;

    // TC-CAT-012.
    [Fact]
    public async Task Same_name_sent_twice_at_the_same_moment_creates_one_category()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var results = await Task.WhenAll(AddAsync(first, "Čaj"), AddAsync(second, "caj"));

            Assert.Equal(
                [HttpStatusCode.Created, HttpStatusCode.Conflict],
                results.Select(r => r.Status).Order().ToArray());
            Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM Categories WHERE UserId = @userId", user.Id));
        }
    }

    // TC-CAT-025.
    [Fact]
    public async Task Last_two_active_categories_archived_at_the_same_moment_leave_one_active()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            // The user is created directly, so these two are the only categories.
            var user = await factory.CreateUserAsync(Password);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);
            var food = await AddedIdAsync(first, "Food");
            var fuel = await AddedIdAsync(first, "Fuel");

            var results = await Task.WhenAll(ArchiveAsync(first, food), ArchiveAsync(second, fuel));

            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Order().ToArray());
            Assert.Equal(1, await CountAsync(
                "SELECT COUNT(*) FROM Categories WHERE UserId = @userId AND IsArchived = 0", user.Id));
        }
    }

    private async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        using var response = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    private static async Task<(HttpStatusCode Status, string Body)> AddAsync(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync("/api/categories", new { name }, TestContext.Current.CancellationToken);

        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<Guid> AddedIdAsync(HttpClient client, string name)
    {
        var (status, body) = await AddAsync(client, name);
        Assert.Equal(HttpStatusCode.Created, status);
        using var json = JsonDocument.Parse(body);

        return json.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<HttpStatusCode> ArchiveAsync(HttpClient client, Guid id)
    {
        using var response = await client.PostAsync($"/api/categories/{id}/archive", null, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private static async Task<int> CountAsync(string sql, string userId)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        return await db.QuerySingleAsync<int>(sql, new { userId });
    }
}
