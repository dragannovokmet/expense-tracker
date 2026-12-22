using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseTracker.IntegrationTests.Expenses;

/// <summary>
/// Two changes of the same expense at the same moment (R18). They overlap only sometimes, so the case is repeated,
/// with a new user every time.
/// </summary>
public sealed class ExpenseConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const int Attempts = 20;

    // TC-EXP-036 (concurrent part): both requests carry the version they read; the database lets one of them in.
    [Fact]
    public async Task Two_changes_with_the_same_version_at_the_same_moment_save_one_and_refuse_the_other()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);
            var categoryId = await AddCategoryAsync(first);
            var (id, version) = await AddExpenseAsync(first, categoryId);

            var results = await Task.WhenAll(
                ChangeAsync(first, id, categoryId, version, 36.58m),
                ChangeAsync(second, id, categoryId, version, 37.58m));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], results.Order().ToArray());
        }
    }

    // TC-EXP-037 (concurrent part): a change and a delete at the same moment never give a server error.
    [Fact]
    public async Task A_change_and_a_delete_at_the_same_moment_never_give_a_server_error()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);
            var categoryId = await AddCategoryAsync(first);
            var (id, version) = await AddExpenseAsync(first, categoryId);

            var results = await Task.WhenAll(
                ChangeAsync(first, id, categoryId, version, 36.58m),
                DeleteAsync(second, id));

            Assert.Contains(HttpStatusCode.NoContent, results);
            Assert.DoesNotContain(HttpStatusCode.InternalServerError, results);
            Assert.All(results, status => Assert.Contains(status, new[] { HttpStatusCode.OK, HttpStatusCode.NoContent, HttpStatusCode.NotFound }));
        }
    }

    // A new expense and the delete of its category or account at the same moment: one of the two is refused, never a
    // server error from the database.
    [Theory]
    [InlineData("categories")]
    [InlineData("accounts")]
    public async Task A_new_expense_and_the_delete_of_what_it_uses_never_give_a_server_error(string kind)
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = await SignedInClientAsync(user.Email!);
        var food = await AddCategoryAsync(client);

        for (var attempt = 0; attempt < Attempts * 3; attempt++)
        {
            object record = kind == "categories"
                ? new { name = $"Hobby {attempt}" }
                : new { type = "Online", name = $"PayPal {attempt}", currency = "BAM", provider = "PayPal" };
            using var created = await client.PostAsJsonAsync(
                $"/api/{kind}", record, TestContext.Current.CancellationToken);
            using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var id = json.RootElement.GetProperty("id").GetGuid();
            var categoryId = kind == "categories" ? id : food;
            Guid? accountId = kind == "accounts" ? id : null;

            var add = client.PostAsJsonAsync(
                "/api/expenses",
                new { amount = 1m, currency = "BAM", date = "2026-11-30T12:00", categoryId, accountId, paymentMethod = "Card" },
                TestContext.Current.CancellationToken);
            var delete = client.DeleteAsync($"/api/{kind}/{id}", TestContext.Current.CancellationToken);
            using var added = await add;
            using var deleted = await delete;

            Assert.Contains(
                (added.StatusCode, deleted.StatusCode),
                new[]
                {
                    (HttpStatusCode.Created, HttpStatusCode.Conflict),
                    (HttpStatusCode.BadRequest, HttpStatusCode.NoContent),
                });
        }
    }

    private async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        using var response = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    private static async Task<Guid> AddCategoryAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/categories", new { name = "Food" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return json.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<(Guid Id, string Version)> AddExpenseAsync(HttpClient client, Guid categoryId)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/expenses",
            new { amount = 35.58m, currency = "BAM", date = "2026-11-30T12:00", categoryId, paymentMethod = "Card" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return (json.RootElement.GetProperty("id").GetGuid(), json.RootElement.GetProperty("version").GetString()!);
    }

    private static async Task<HttpStatusCode> ChangeAsync(HttpClient client, Guid id, Guid categoryId, string version, decimal amount)
    {
        using var response = await client.PutAsJsonAsync(
            $"/api/expenses/{id}",
            new { amount, currency = "BAM", date = "2026-11-30T12:00", categoryId, paymentMethod = "Card", version },
            TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> DeleteAsync(HttpClient client, Guid id)
    {
        using var response = await client.DeleteAsync($"/api/expenses/{id}", TestContext.Current.CancellationToken);

        return response.StatusCode;
    }
}
