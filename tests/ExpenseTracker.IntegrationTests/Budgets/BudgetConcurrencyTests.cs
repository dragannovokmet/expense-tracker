using System.Net;
using System.Net.Http.Json;

using Dapper;

using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Budgets;

/// <summary>
/// Two requests at the same moment (R17). They overlap only sometimes, so each case is repeated, with a new user
/// every time. No answer may ever be a server error.
/// </summary>
public sealed class BudgetConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const int Attempts = 20;

    // TC-BUD-012, for the overall budget and for a category.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Two_saves_of_the_same_month_at_the_same_moment_make_one_budget(bool forCategory)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            var categoryId = forCategory ? await AddCategoryAsync(user.Id, "Food") : (Guid?)null;
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var results = await Task.WhenAll(SetAsync(first, categoryId, 1700m), SetAsync(second, categoryId, 1800m));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK], results);
            await using var db = await TestDatabase.OpenConnectionAsync();
            var stored = (await db.QueryAsync<decimal>(
                "SELECT Amount FROM Budgets WHERE UserId = @Id", new { user.Id })).ToList();
            Assert.Contains(Assert.Single(stored), new[] { 1700m, 1800m });
        }
    }

    // TC-BUD-012, more requests than the one retry might suggest: all of them find no row and all but one lose.
    [Fact]
    public async Task Many_saves_of_an_empty_month_at_the_same_moment_all_succeed()
    {
        const int Requests = 8;

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            var clients = new List<HttpClient>();
            for (var i = 0; i < Requests; i++)
            {
                clients.Add(await SignedInClientAsync(user.Email!));
            }

            var results = await Task.WhenAll(clients.Select((client, i) => SetAsync(client, null, 1700m + i)));
            clients.ForEach(client => client.Dispose());

            Assert.All(results, status => Assert.Equal(HttpStatusCode.OK, status));
            await using var db = await TestDatabase.OpenConnectionAsync();
            Assert.Equal(1, await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Budgets WHERE UserId = @Id", new { user.Id }));
        }
    }

    // US-BUD-01/AC10 and AC11: a budget saved while its category is being deleted is either saved and deleted with
    // the category, or refused as a category that does not exist. Neither request fails.
    [Fact]
    public async Task A_save_while_the_category_is_deleted_never_fails_the_server()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            var hobby = await AddCategoryAsync(user.Id, "Hobby");
            await AddCategoryAsync(user.Id, "Food"); // Hobby is not the last active category
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var save = SetAsync(first, hobby, 100m);
            var delete = second.DeleteAsync($"/api/categories/{hobby}", TestContext.Current.CancellationToken);
            await Task.WhenAll(save, delete);

            Assert.Contains(await save, new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest });
            Assert.Equal(HttpStatusCode.NoContent, (await delete).StatusCode);
            await using var db = await TestDatabase.OpenConnectionAsync();
            Assert.Equal(0, await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Budgets WHERE UserId = @Id", new { user.Id }));
        }
    }

    private async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        using var response = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    private async Task<Guid> AddCategoryAsync(string userId, string name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = new Category
        {
            UserId = userId,
            Name = name,
            NormalizedName = name.ToLowerInvariant(),
            Color = "#2E7D32",
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return category.Id;
    }

    private static async Task<HttpStatusCode> SetAsync(HttpClient client, Guid? categoryId, decimal amount)
    {
        using var response = await client.PutAsJsonAsync(
            "/api/budgets", new { month = "2026-10", categoryId, amount }, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }
}
