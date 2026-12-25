using System.Net;
using System.Net.Http.Json;

using Dapper;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Groups;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Groups;

/// <summary>
/// Two requests at the same moment (R17). They overlap only sometimes, so each case is repeated, with a new user
/// every time. No answer may ever be a server error.
/// </summary>
public sealed class GroupConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const int Attempts = 20;

    // TC-GRP-008.
    [Fact]
    public async Task Two_groups_with_one_name_at_the_same_moment_make_one_group()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var results = await Task.WhenAll(AddGroupAsync(first), AddGroupAsync(second));

            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], results.Order());
            await using var db = await TestDatabase.OpenConnectionAsync();
            Assert.Equal(1, await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM [Groups] WHERE UserId = @Id", new { user.Id }));
        }
    }

    // TC-GRP-019: the same expense goes into two groups at the same moment.
    [Fact]
    public async Task An_expense_added_to_two_groups_at_the_same_moment_is_in_one()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            var (expenseId, basket, trip) = await SeedAsync(user.Id);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var results = await Task.WhenAll(PutInAsync(first, basket, expenseId), PutInAsync(second, trip, expenseId));

            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Order());
            await using var db = await TestDatabase.OpenConnectionAsync();
            Assert.Equal(1, await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM GroupExpenses WHERE ExpenseId = @expenseId", new { expenseId }));
        }
    }

    // TC-GRP-013 and TC-GRP-019: deleting the expense while it is added never fails the server.
    [Fact]
    public async Task An_expense_deleted_while_it_is_added_never_fails_the_server()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var user = await factory.CreateUserAsync(Password);
            var (expenseId, basket, _) = await SeedAsync(user.Id);
            using var first = await SignedInClientAsync(user.Email!);
            using var second = await SignedInClientAsync(user.Email!);

            var add = PutInAsync(first, basket, expenseId);
            var delete = second.DeleteAsync($"/api/expenses/{expenseId}", TestContext.Current.CancellationToken);
            await Task.WhenAll(add, delete);

            Assert.Contains(await add, new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest });
            Assert.Equal(HttpStatusCode.NoContent, (await delete).StatusCode);
            await using var db = await TestDatabase.OpenConnectionAsync();
            Assert.Equal(0, await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM GroupExpenses WHERE ExpenseId = @expenseId", new { expenseId }));
        }
    }

    private async Task<HttpClient> SignedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        using var response = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    private async Task<(Guid ExpenseId, Guid BasketId, Guid TripId)> SeedAsync(string userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var category = new Category { UserId = userId, Name = "Food", NormalizedName = "food", Color = "#2E7D32" };
        var expense = new Expense
        {
            UserId = userId,
            Amount = 10m,
            Currency = "BAM",
            Date = new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.FromHours(1)),
            CategoryId = category.Id,
            PaymentMethod = PaymentMethod.Cash,
            SearchText = string.Empty,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        var basket = new Group { UserId = userId, Name = "Basket", NormalizedName = "basket" };
        var trip = new Group { UserId = userId, Name = "Trip", NormalizedName = "trip" };
        db.AddRange(category, expense, basket, trip);
        await db.SaveChangesAsync();

        return (expense.Id, basket.Id, trip.Id);
    }

    private static async Task<HttpStatusCode> AddGroupAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/groups", new { name = "Basket" }, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> PutInAsync(HttpClient client, Guid groupId, Guid expenseId)
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/groups/{groupId}/expenses",
            new { expenseIds = new[] { expenseId } },
            TestContext.Current.CancellationToken);

        return response.StatusCode;
    }
}
