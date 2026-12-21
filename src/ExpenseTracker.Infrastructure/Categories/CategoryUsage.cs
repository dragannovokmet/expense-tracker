using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Categories;

/// <summary>
/// Tells whether a category has expenses or is used by the plan (US-CAT-03/AC7, US-PLN-01/AC9). The rule that
/// depends on it (no delete) asks here.
/// </summary>
/// <remarks>
/// It uses the request's own <see cref="AppDbContext"/>, so inside a transaction it sees the same data as the
/// code around it.
/// </remarks>
public sealed class CategoryUsage(AppDbContext db)
{
    public Task<bool> HasExpensesAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        db.Expenses.AnyAsync(e => e.CategoryId == categoryId, cancellationToken);

    public Task<bool> HasPlannedExpensesAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        db.PlannedExpenses.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
}
