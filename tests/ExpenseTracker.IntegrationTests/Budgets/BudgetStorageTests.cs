using System.Net;

using Dapper;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Budgets;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Budgets;

/// <summary>
/// What the database keeps and enforces for budgets, and what happens to them when their category or user is
/// deleted. The rows are written directly, past all checks in the code, and read back with SQL.
/// </summary>
public sealed class BudgetStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const string IndexName = "IX_Budgets_UserId_CategoryId_Month";

    private static readonly DateOnly October = new(2026, 10, 1);
    private static readonly DateOnly November = new(2026, 11, 1);

    // TC-BUD-012 (database part): the index refuses a second overall budget, although its category is NULL.
    [Fact]
    public async Task Database_rejects_a_second_overall_budget_of_the_same_month()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        await SaveAsync(Budget(userId, null, October, 1700m));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(Budget(userId, null, October, 1800m)));

        AssertDuplicate(exception);
    }

    // TC-BUD-012 (database part): the same for a category.
    [Fact]
    public async Task Database_rejects_a_second_category_budget_of_the_same_month()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var food = await AddCategoryAsync(userId, "Food");
        await SaveAsync(Budget(userId, food, October, 300m));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(Budget(userId, food, October, 400m)));

        AssertDuplicate(exception);
    }

    // TC-BUD-012, the positive counterpart: another month, another category and another user are other budgets.
    [Fact]
    public async Task Another_month_category_or_user_is_allowed()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var otherUserId = (await factory.CreateUserAsync()).Id;
        var food = await AddCategoryAsync(userId, "Food");
        var fuel = await AddCategoryAsync(userId, "Fuel");

        await SaveAsync(Budget(userId, null, October, 1700m));
        await SaveAsync(Budget(userId, null, November, null)); // removed from November
        await SaveAsync(Budget(userId, food, October, 300m));
        await SaveAsync(Budget(userId, fuel, October, 200m));
        await SaveAsync(Budget(otherUserId, null, October, 900m));

        Assert.Equal(4, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE UserId = @id", userId));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE UserId = @id", otherUserId));
    }

    // TC-BUD-001 (database part): the amount and the month are stored exactly.
    [Fact]
    public async Task Amount_and_month_are_stored_exactly()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        await SaveAsync(Budget(userId, null, October, 999999.99m));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<(string Month, decimal Amount)>(
            "SELECT CONVERT(varchar(10), Month, 23), Amount FROM Budgets WHERE UserId = @userId", new { userId });
        Assert.Equal("2026-10-01", row.Month);
        Assert.Equal(999999.99m, row.Amount);
    }

    // TC-BUD-010: deleting a category deletes all its budgets and no others.
    [Fact]
    public async Task Deleting_a_category_deletes_its_budgets_only()
    {
        var user = await factory.CreateUserAsync(Password);
        var hobby = await AddCategoryAsync(user.Id, "Hobby");
        var food = await AddCategoryAsync(user.Id, "Food");
        await SaveAsync(Budget(user.Id, hobby, October, 100m));
        await SaveAsync(Budget(user.Id, hobby, November, null));
        await SaveAsync(Budget(user.Id, food, October, 300m));
        await SaveAsync(Budget(user.Id, null, October, 1700m));

        var status = await DeleteCategoryAsync(user.Email!, hobby);

        Assert.Equal(HttpStatusCode.NoContent, status);
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE CategoryId = @id", hobby));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE UserId = @id", user.Id));
    }

    // TC-BUD-010, control: a category that cannot be deleted keeps its budget.
    [Fact]
    public async Task A_category_with_expenses_is_not_deleted_and_keeps_its_budget()
    {
        var user = await factory.CreateUserAsync(Password);
        var food = await AddCategoryAsync(user.Id, "Food");
        await AddCategoryAsync(user.Id, "Fuel"); // Food is not the last active category
        await SaveAsync(Budget(user.Id, food, October, 300m));
        await AddExpenseAsync(user.Id, food);

        var status = await DeleteCategoryAsync(user.Email!, food);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE CategoryId = @id", food));
    }

    // The category budget points to the category without cascade; deleting the user still works.
    [Fact]
    public async Task Deleting_a_user_deletes_their_budgets()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var food = await AddCategoryAsync(userId, "Food");
        await SaveAsync(Budget(userId, food, October, 300m));
        await SaveAsync(Budget(userId, null, October, 1700m));

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM AspNetUsers WHERE Id = @userId", new { userId });

        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM Budgets WHERE UserId = @id", userId));
    }

    private static Budget Budget(string userId, Guid? categoryId, DateOnly month, decimal? amount) => new()
    {
        UserId = userId,
        CategoryId = categoryId,
        Month = month,
        Amount = amount,
    };

    private static void AssertDuplicate(DbUpdateException exception)
    {
        var sqlException = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2601, sqlException.Number); // duplicate key in a unique index
        Assert.Contains(IndexName, sqlException.Message);
    }

    private async Task<Guid> AddCategoryAsync(string userId, string name)
    {
        var category = new Category
        {
            UserId = userId,
            Name = name,
            NormalizedName = name.ToLowerInvariant(),
            Color = "#2E7D32",
        };
        await SaveAsync(category);

        return category.Id;
    }

    private Task AddExpenseAsync(string userId, Guid categoryId) => SaveAsync(new Expense
    {
        UserId = userId,
        Amount = 10m,
        Currency = "BAM",
        Date = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.FromHours(2)),
        CategoryId = categoryId,
        PaymentMethod = PaymentMethod.Cash,
        SearchText = string.Empty,
        CreatedAt = factory.Clock.GetUtcNow(),
    });

    private async Task<HttpStatusCode> DeleteCategoryAsync(string email, Guid id)
    {
        using var client = factory.CreateClient();
        using var signIn = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        using var response = await client.DeleteAsync($"/api/categories/{id}", TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(object entity)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
    }

    private static async Task<int> CountAsync(string sql, object id)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        return await db.ExecuteScalarAsync<int>(sql, new { id });
    }
}
