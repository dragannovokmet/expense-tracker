using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Categories;

internal static class CategoryLock
{
    /// <summary>
    /// All categories of the user, locked until the current transaction ends. A second request that takes the same
    /// lock waits and then sees what the first one did: two requests cannot together remove the last two active
    /// categories (TC-CAT-025), and a budget is not saved for a category that is being deleted. The index hint keeps
    /// the lock to this user's rows.
    /// <para>The hint names the index of <c>CategoryConfiguration</c> on purpose. If that index is renamed, this query
    /// must follow: SQL Server refuses a hint for an index that does not exist.</para>
    /// </summary>
    public static Task<List<Category>> LockCategoriesAsync(this AppDbContext db, string userId) =>
        db.Categories
            .FromSql($"""
                SELECT * FROM Categories WITH (UPDLOCK, HOLDLOCK, INDEX(IX_Categories_UserId_NormalizedName))
                WHERE UserId = {userId}
                """)
            .ToListAsync();
}
