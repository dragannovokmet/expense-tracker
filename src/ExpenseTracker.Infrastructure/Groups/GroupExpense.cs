namespace ExpenseTracker.Infrastructure.Groups;

/// <summary>
/// An expense that is in a group. It is a table of its own, not a column of the expense, so adding an expense to a
/// group does not change the version of the expense (US-GRP-02/AC16).
/// </summary>
public sealed class GroupExpense
{
    /// <summary>The key: an expense is in at most one group (US-GRP-02/AC5, AC13).</summary>
    public required Guid ExpenseId { get; init; }

    public required Guid GroupId { get; init; }
}
