namespace ExpenseTracker.Infrastructure.Categories;

/// <summary>
/// Tells whether a category has expenses (US-CAT-03/AC7). The rule that depends on it (no delete) is
/// written and used already, and it gets its answer here.
/// </summary>
/// <remarks>
/// There is no expense table yet, so no category has expenses. When expenses are added, only this
/// query changes; the rule and its caller stay as they are.
/// </remarks>
public sealed class CategoryUsage
{
    public Task<bool> HasExpensesAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
