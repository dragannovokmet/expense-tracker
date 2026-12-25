using System.Globalization;

using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Expenses;

/// <summary>What an expense points to from outside its own row: the planned item it paid and its group.</summary>
internal static class ExpenseLinks
{
    /// <summary>The planned items paid by these expenses, by the ID of the expense.</summary>
    public static async Task<Dictionary<Guid, LinkedPlanItem>> LinkedPlanItemsAsync(
        this AppDbContext db, string userId, IReadOnlyCollection<Guid> expenseIds) =>
        await db.PlannedExpenses
            .Where(p => p.UserId == userId && p.ExpenseId != null && EF.Parameter(expenseIds).Contains(p.ExpenseId.Value))
            .ToDictionaryAsync(
                p => p.ExpenseId!.Value,
                p => new LinkedPlanItem(p.Id, p.Description, p.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)));

    /// <summary>The group of each of these expenses that is in one, by the ID of the expense.</summary>
    public static async Task<Dictionary<Guid, ExpenseGroup>> ExpenseGroupsAsync(
        this AppDbContext db, string userId, IReadOnlyCollection<Guid> expenseIds) =>
        await db.GroupExpenses
            .Where(m => EF.Parameter(expenseIds).Contains(m.ExpenseId))
            .Join(
                db.Groups.Where(g => g.UserId == userId),
                m => m.GroupId,
                g => g.Id,
                (m, g) => new { m.ExpenseId, Group = new ExpenseGroup(g.Id, g.Name) })
            .ToDictionaryAsync(x => x.ExpenseId, x => x.Group);
}
