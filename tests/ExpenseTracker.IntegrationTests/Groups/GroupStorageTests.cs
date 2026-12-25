using Dapper;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Groups;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Groups;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Groups;

/// <summary>
/// What the database keeps and enforces for groups, and what happens when a group, an expense or a user is deleted.
/// The rows are written directly, past all checks in the code, and read back with SQL.
/// </summary>
public sealed class GroupStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // TC-GRP-001 (database part).
    [Fact]
    public async Task All_fields_are_stored_exactly()
    {
        var userId = await CreateUserAsync();
        var group = Group(userId, "Put u Mostar, čaršija");
        group.Note = "Weekend\nšetnja";
        group.PeriodFrom = new DateOnly(2026, 11, 1);
        group.PeriodTo = new DateOnly(2026, 11, 3);

        await SaveAsync(group);

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<(string Name, string Note, string PeriodFrom, string PeriodTo)>(
            "SELECT Name, Note, CONVERT(varchar(10), PeriodFrom, 23), CONVERT(varchar(10), PeriodTo, 23) " +
            "FROM [Groups] WHERE UserId = @userId",
            new { userId });
        Assert.Equal(("Put u Mostar, čaršija", "Weekend\nšetnja", "2026-11-01", "2026-11-03"), row);
    }

    // TC-GRP-003 (database part): the index refuses the second name, however the two requests arrive.
    [Fact]
    public async Task Database_rejects_the_same_name_for_one_user()
    {
        var userId = await CreateUserAsync();
        await SaveAsync(Group(userId, "Basket"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(Group(userId, "BASKET")));

        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2601, sql.Number); // duplicate key in a unique index
        Assert.Contains("IX_Groups_UserId_NormalizedName", sql.Message);
    }

    // TC-GRP-003 (database part), the positive counterpart. The two emoji are one name for the default collation.
    [Fact]
    public async Task Same_name_for_another_user_and_names_with_different_emoji_are_allowed()
    {
        var userId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync();

        await SaveAsync(Group(userId, "Trip 🚗"));
        await SaveAsync(Group(userId, "Trip 🚲"));
        await SaveAsync(Group(otherUserId, "Trip 🚗"));

        await using var db = await TestDatabase.OpenConnectionAsync();
        Assert.Equal(3, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [Groups] WHERE UserId IN @Ids", new { Ids = new[] { userId, otherUserId } }));
    }

    // TC-GRP-015 (database part): the expense is the key of the membership.
    [Fact]
    public async Task Database_rejects_an_expense_in_a_second_group()
    {
        var userId = await CreateUserAsync();
        var expenseId = await AddExpenseAsync(userId);
        var basket = Group(userId, "Basket");
        var trip = Group(userId, "Trip");
        await SaveAsync(basket, trip);
        await SaveAsync(new GroupExpense { ExpenseId = expenseId, GroupId = basket.Id });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(new GroupExpense { ExpenseId = expenseId, GroupId = trip.Id }));

        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2627, sql.Number); // duplicate primary key
        Assert.Contains("PK_GroupExpenses", sql.Message);
    }

    // TC-GRP-006 (database part).
    [Fact]
    public async Task Deleting_a_group_keeps_its_expenses_and_the_other_groups()
    {
        var userId = await CreateUserAsync();
        var first = await AddExpenseAsync(userId);
        var second = await AddExpenseAsync(userId);
        var third = await AddExpenseAsync(userId);
        var basket = Group(userId, "Basket");
        var trip = Group(userId, "Trip");
        await SaveAsync(basket, trip);
        await SaveAsync(
            new GroupExpense { ExpenseId = first, GroupId = basket.Id },
            new GroupExpense { ExpenseId = second, GroupId = basket.Id },
            new GroupExpense { ExpenseId = third, GroupId = trip.Id });

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM [Groups] WHERE Id = @Id", new { basket.Id });

        Assert.Equal(3, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Expenses WHERE UserId = @userId", new { userId }));
        var left = await db.QueryAsync<Guid>(
            "SELECT ExpenseId FROM GroupExpenses WHERE ExpenseId IN @Ids",
            new { Ids = new[] { first, second, third } });
        Assert.Equal([third], left);
    }

    // The cascade from the user goes through the group only; the expense side must not stop it.
    [Fact]
    public async Task Deleting_a_user_deletes_their_groups_and_memberships()
    {
        var userId = await CreateUserAsync();
        var expenseId = await AddExpenseAsync(userId);
        var basket = Group(userId, "Basket");
        await SaveAsync(basket);
        await SaveAsync(new GroupExpense { ExpenseId = expenseId, GroupId = basket.Id });

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM AspNetUsers WHERE Id = @userId", new { userId });

        Assert.Equal(0, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM [Groups] WHERE UserId = @userId", new { userId }));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM GroupExpenses WHERE ExpenseId = @expenseId", new { expenseId }));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Expenses WHERE Id = @expenseId", new { expenseId }));
    }

    // Why the API has to remove the membership before it deletes an expense (TC-GRP-013).
    [Fact]
    public async Task Database_rejects_deleting_an_expense_that_is_still_in_a_group()
    {
        var userId = await CreateUserAsync();
        var expenseId = await AddExpenseAsync(userId);
        var basket = Group(userId, "Basket");
        await SaveAsync(basket);
        await SaveAsync(new GroupExpense { ExpenseId = expenseId, GroupId = basket.Id });

        await using var db = await TestDatabase.OpenConnectionAsync();
        var exception = await Assert.ThrowsAsync<SqlException>(
            () => db.ExecuteAsync("DELETE FROM Expenses WHERE Id = @expenseId", new { expenseId }));

        Assert.Equal(547, exception.Number); // conflict with a constraint
    }

    private static Group Group(string userId, string name) => new()
    {
        UserId = userId,
        Name = name,
        NormalizedName = GroupRules.NormalizeName(name),
    };

    private async Task<string> CreateUserAsync() => (await factory.CreateUserAsync()).Id;

    private async Task<Guid> AddExpenseAsync(string userId)
    {
        // The name is random, so one user can have several of these categories.
        var name = $"Food {Guid.NewGuid():N}"[..20];
        var category = new Category { UserId = userId, Name = name, NormalizedName = name, Color = "#2E7D32" };
        var expense = new Expense
        {
            UserId = userId,
            Amount = 35.58m,
            Currency = "BAM",
            Date = new DateTimeOffset(2026, 11, 11, 14, 5, 0, TimeSpan.FromHours(1)),
            CategoryId = category.Id,
            PaymentMethod = PaymentMethod.Cash,
            SearchText = string.Empty,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        await SaveAsync(category, expense);

        return expense.Id;
    }

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
