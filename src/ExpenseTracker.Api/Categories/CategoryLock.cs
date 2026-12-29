using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Categories;

internal static class CategoryLock
{
    /// <summary>
    /// The lock of the user's data for changes that depend on each other: every write of the plan, and every delete of
    /// something the plan may use. The reads of the plan and of a report take it too, so nothing they read is deleted
    /// halfway. It is the lock of the categories, so one lock with one order for all of them, and no deadlock. Needs a
    /// transaction.
    /// </summary>
    public static Task LockUserDataAsync(this AppDbContext db, string userId) => db.LockCategoriesAsync(userId);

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
