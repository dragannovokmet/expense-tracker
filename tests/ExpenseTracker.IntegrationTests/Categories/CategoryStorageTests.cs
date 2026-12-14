using Dapper;

using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Categories;

/// <summary>
/// Rules that the database itself enforces. The rows are written directly, past all checks in the code.
/// </summary>
public sealed class CategoryStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // TC-CAT-012 (database part): the index refuses the second name, however the two requests arrive.
    [Fact]
    public async Task Database_rejects_the_same_name_for_one_user()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        await SaveAsync(Category(userId, "Čaj", "caj"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(Category(userId, "CAJ", "caj")));

        var sqlException = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2601, sqlException.Number); // duplicate key in a unique index
        Assert.Contains("IX_Categories_UserId_NormalizedName", sqlException.Message);
    }

    // TC-CAT-007 (database part): the positive counterpart.
    [Fact]
    public async Task Same_name_is_allowed_for_another_user()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var otherUserId = (await factory.CreateUserAsync()).Id;

        await SaveAsync(Category(userId, "Kindergarten", "kindergarten"));
        await SaveAsync(Category(otherUserId, "Kindergarten", "kindergarten"));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Categories WHERE UserId IN @Ids", new { Ids = new[] { userId, otherUserId } });
        Assert.Equal(2, count);
    }

    private static Category Category(string userId, string name, string normalizedName) => new()
    {
        UserId = userId,
        Name = name,
        NormalizedName = normalizedName,
        Color = "#2E7D32",
    };

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(Category category)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Categories.Add(category);
        await db.SaveChangesAsync();
    }
}
