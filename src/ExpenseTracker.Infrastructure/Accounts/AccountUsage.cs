using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Accounts;

/// <summary>
/// Tells whether an account or a card has expenses (US-ACC-04/AC4, AC6, AC13, US-ACC-03/AC13) or is used by the plan
/// (US-PLN-01/AC9). The rules that depend on it (no delete, no currency change) ask here.
/// </summary>
/// <remarks>
/// It uses the request's own <see cref="AppDbContext"/>, so inside a transaction it sees the same data as the
/// code around it.
/// </remarks>
public sealed class AccountUsage(AppDbContext db)
{
    public Task<bool> HasExpensesAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        db.Expenses.AnyAsync(e => e.AccountId == accountId, cancellationToken);

    /// <summary>How many expenses an account has, for the question before its number is changed (US-ACC-04/AC4).</summary>
    public Task<int> ExpenseCountAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        db.Expenses.CountAsync(e => e.AccountId == accountId, cancellationToken);

    /// <summary>Tells whether a card has expenses (US-ACC-03/AC13).</summary>
    public Task<bool> CardHasExpensesAsync(Guid cardId, CancellationToken cancellationToken = default) =>
        db.Expenses.AnyAsync(e => e.CardId == cardId, cancellationToken);

    public Task<bool> HasPlannedExpensesAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        db.PlannedExpenses.AnyAsync(p => p.AccountId == accountId, cancellationToken);

    public Task<bool> CardHasPlannedExpensesAsync(Guid cardId, CancellationToken cancellationToken = default) =>
        db.PlannedExpenses.AnyAsync(p => p.CardId == cardId, cancellationToken);
}
