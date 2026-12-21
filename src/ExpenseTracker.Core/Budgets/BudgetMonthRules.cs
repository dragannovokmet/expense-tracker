using System.Globalization;

namespace ExpenseTracker.Core.Budgets;

/// <summary>
/// The month of a budget (US-BUD-01/AC13, AC20): a calendar month written as <c>2026-12</c>, from January 2000 to
/// December 2100. In code a month is the date of its first day.
/// </summary>
public static class BudgetMonthRules
{
    public const string RequiredMessage = "Month is required.";
    public const string NotValidMessage = "Month is not valid.";

    public static readonly DateOnly First = new(2000, 1, 1);
    public static readonly DateOnly Last = new(2100, 12, 1);

    /// <summary>The month that contains the date.</summary>
    public static DateOnly Of(DateOnly date) => new(date.Year, date.Month, 1);

    public static BudgetMonthResult Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return BudgetMonthResult.Failure(RequiredMessage);
        }

        return DateOnly.TryParseExact(text.Trim(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            && month >= First
            && month <= Last
                ? BudgetMonthResult.Success(month)
                : BudgetMonthResult.Failure(NotValidMessage);
    }

    /// <summary>The month before, or <c>null</c> in the first month (US-BUD-02/AC16).</summary>
    public static DateOnly? Previous(DateOnly month) => Of(month) <= First ? null : Of(month).AddMonths(-1);

    /// <summary>The month after, or <c>null</c> in the last month (US-BUD-02/AC16).</summary>
    public static DateOnly? Next(DateOnly month) => Of(month) >= Last ? null : Of(month).AddMonths(1);
}

/// <summary>The month (its first day), or the message why the text is not a month.</summary>
public sealed record BudgetMonthResult(DateOnly? Month, string? Error)
{
    public static BudgetMonthResult Success(DateOnly month) => new(month, null);

    public static BudgetMonthResult Failure(string error) => new(null, error);
}
