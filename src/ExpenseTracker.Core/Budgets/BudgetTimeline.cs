using System.Globalization;

using ExpenseTracker.Core.Months;

namespace ExpenseTracker.Core.Budgets;

/// <summary>
/// One stored change of a budget: from <paramref name="Month"/> on, the amount is <paramref name="Amount"/>.
/// A category of <c>null</c> is the overall budget. An amount of <c>null</c> means the budget is removed from that
/// month on; without it, the earlier amount would become valid again. There is at most one change per category
/// and month.
/// </summary>
public sealed record BudgetChange(Guid? CategoryId, DateOnly Month, decimal? Amount);

/// <summary>
/// A budget is valid from a month until the next change (US-BUD-01). The overall budget and every category have
/// their own changes, which never affect each other (AC3, AC8).
/// </summary>
public static class BudgetTimeline
{
    /// <summary>The amount valid in the month, or <c>null</c> when there is no budget.</summary>
    public static decimal? AmountFor(IEnumerable<BudgetChange> changes, Guid? categoryId, DateOnly month) =>
        changes
            .Where(change => change.CategoryId == categoryId && change.Month <= month)
            .MaxBy(change => change.Month)
            ?.Amount;

    /// <summary>
    /// The last month in which the amount of <paramref name="month"/> is still valid, or <c>null</c> when no later
    /// change ends it (AC4).
    /// </summary>
    public static DateOnly? ValidUntil(IEnumerable<BudgetChange> changes, Guid? categoryId, DateOnly month) =>
        changes
            .Where(change => change.CategoryId == categoryId && change.Month > month)
            .MinBy(change => change.Month)
            ?.Month.AddMonths(-1);

    /// <summary>
    /// Whether removing the budget of the month stores anything. A month without a budget stores nothing (AC15),
    /// so the removal cannot cut off an amount that is entered later for an earlier month.
    /// </summary>
    public static bool RemovalChangesSomething(IEnumerable<BudgetChange> changes, Guid? categoryId, DateOnly month) =>
        AmountFor(changes, categoryId, month) is not null;

    /// <summary>
    /// The question the form asks before a change of past months (AC5, AC14), or <c>null</c> when it saves at once:
    /// for the current or a later month (AC16), and when no month changes its amount (AC15, AC18).
    /// </summary>
    /// <param name="changes">The changes stored before this one.</param>
    /// <param name="categoryId">The category, or <c>null</c> for the overall budget.</param>
    /// <param name="month">The month that is set or removed.</param>
    /// <param name="amount">The new amount, or <c>null</c> for a removal.</param>
    /// <param name="today">Today in the time zone of the user.</param>
    public static string? PastMonthsQuestion(
        IReadOnlyCollection<BudgetChange> changes, Guid? categoryId, DateOnly month, decimal? amount, DateOnly today)
    {
        if (month >= MonthRules.Of(today) || AmountFor(changes, categoryId, month) == amount)
        {
            return null;
        }

        var until = ValidUntil(changes, categoryId, month);
        var months = until switch
        {
            null => $"{Name(month)} and all later months",
            _ when until == month => Name(month),
            _ => $"{Name(month)} to {Name(until.Value)}",
        };

        return $"This changes past months: {months}. Save it?";
    }

    private static string Name(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
