namespace ExpenseTracker.Core.Planned;

/// <summary>
/// The state of a planned item (US-PLN-02). There is no "late" state. <see cref="Paid"/> means an expense is linked
/// to the item.
/// </summary>
public enum PlannedState
{
    Planned,
    Paid,
    Skipped,
}
