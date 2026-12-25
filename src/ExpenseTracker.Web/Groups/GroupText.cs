using System.Globalization;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.Web.Groups;

/// <summary>How the period and the totals of a group are written (US-GRP-01/AC11, AC13).</summary>
public static class GroupText
{
    /// <summary><c>null</c> when the group has no period.</summary>
    public static string? Period(DateOnly? from, DateOnly? to) => (from, to) switch
    {
        ({ } start, { } end) => $"{Date(start)} to {Date(end)}",
        ({ } start, null) => $"From {Date(start)}",
        (null, { } end) => $"Until {Date(end)}",
        _ => null,
    };

    public static string Totals(IEnumerable<CurrencyTotal> totals) =>
        string.Join(" · ", totals.Select(t => MoneyText.Format(t.Amount, t.Currency)));

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
