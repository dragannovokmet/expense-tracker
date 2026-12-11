namespace ExpenseTracker.Infrastructure.Accounts;

/// <summary>
/// Tells whether an account or a card has expenses (US-ACC-04/AC4, AC6, AC13, US-ACC-03/AC13). The rules that depend on it
/// (no delete, no currency change) are written and used already, and they get their answer here.
/// </summary>
/// <remarks>
/// There is no expense table yet, so no account has expenses. When expenses are added, only these
/// queries change; the rules and their callers stay as they are.
/// </remarks>
public sealed class AccountUsage
{
    public Task<bool> HasExpensesAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    /// <summary>Tells whether a card has expenses (US-ACC-03/AC13).</summary>
    public Task<bool> CardHasExpensesAsync(Guid cardId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
