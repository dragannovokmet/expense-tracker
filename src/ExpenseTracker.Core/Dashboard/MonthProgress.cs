using System.Globalization;

using ExpenseTracker.Core.Months;
using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.Core.Dashboard;

/// <summary>
/// How far a month has come (US-DSH-01/AC2, AC7, AC8, AC11). Today counts twice: it is a day that has passed and also a
/// day that is left, because money is still spent today.
/// </summary>
/// <param name="Kind">Whether the month is past, current or future.</param>
/// <param name="Days">All days of the month.</param>
/// <param name="DaysPassed">The days that count for the average: all in a past month, none in a future one.</param>
/// <param name="DaysLeft">Only in the current month; otherwise <c>null</c>.</param>
public sealed record MonthProgress(MonthKind Kind, int Days, int DaysPassed, int? DaysLeft)
{
    /// <summary>The progress of the month that contains <paramref name="month"/>.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="today">Today in the time zone of the user.</param>
    public static MonthProgress Of(DateOnly month, DateOnly today)
    {
        var shown = MonthRules.Of(month);
        var days = DateTime.DaysInMonth(shown.Year, shown.Month);
        var kind = MonthKinds.Of(shown, today);

        return kind switch
        {
            MonthKind.Past => new MonthProgress(kind, days, days, null),
            MonthKind.Current => new MonthProgress(kind, days, today.Day, days - today.Day + 1),
            _ => new MonthProgress(kind, days, 0, null),
        };
    }

    /// <summary>
    /// The part of the current month that has passed, in percent, cut to one decimal like the used part of a budget, so
    /// that the two can be compared. <c>null</c> in a past or a future month.
    /// </summary>
    public decimal? PassedPercent =>
        Kind == MonthKind.Current ? Math.Truncate(DaysPassed * 1000m / Days) / 10m : null;

    /// <summary>The text of <see cref="PassedPercent"/>, for example <c>54.8%</c>.</summary>
    public string? PassedText =>
        PassedPercent is { } percent ? percent.ToString("0.0", CultureInfo.InvariantCulture) + "%" : null;
}
