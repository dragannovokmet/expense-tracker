using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;

namespace ExpenseTracker.Core.Planned;

/// <summary>
/// Whether a month is past, current or future, in the user's time zone. For what a plan allows, the server decides it with
/// its own clock (US-PLN-05/AC10); the clock of the browser does not matter. The dashboard only shows figures and uses
/// the clock of the browser (US-DSH-01/AC12).
/// </summary>
public enum MonthKind
{
    Past,
    Current,
    Future,
}

public static class MonthKinds
{
    /// <summary>The kind of the month that contains <paramref name="month"/>.</summary>
    public static MonthKind Of(DateOnly month, TimeProvider clock) => Of(month, ExpenseDateRules.Today(clock));

    /// <summary>The same, for a known <paramref name="today"/> in the time zone of the user.</summary>
    public static MonthKind Of(DateOnly month, DateOnly today)
    {
        var current = MonthRules.Of(today);
        var shown = MonthRules.Of(month);

        if (shown == current)
        {
            return MonthKind.Current;
        }

        return shown < current ? MonthKind.Past : MonthKind.Future;
    }
}
