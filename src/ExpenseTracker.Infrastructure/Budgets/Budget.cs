namespace ExpenseTracker.Infrastructure.Budgets;

/// <summary>
/// One change of a budget of one user: from <see cref="Month"/> on, the amount is <see cref="Amount"/>, until
/// the next change (see <c>BudgetTimeline</c>). There is at most one row per user, category and month.
/// </summary>
public sealed class Budget
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    /// <summary><c>null</c> for the overall budget.</summary>
    public Guid? CategoryId { get; init; }

    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }

    /// <summary>In KM. <c>null</c> when the budget is removed from this month on.</summary>
    public decimal? Amount { get; set; }
}
