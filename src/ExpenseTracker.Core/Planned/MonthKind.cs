using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;

namespace ExpenseTracker.Core.Planned;

/// <summary>
/// Whether a month is past, current or future. The server decides it with its own clock, in the user's time zone
/// (US-PLN-05/AC10); the clock of the browser does not matter.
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
    public static MonthKind Of(DateOnly month, TimeProvider clock)
    {
        var current = MonthRules.Of(ExpenseDateRules.Today(clock));
        var shown = MonthRules.Of(month);

        if (shown == current)
        {
            return MonthKind.Current;
        }

        return shown < current ? MonthKind.Past : MonthKind.Future;
    }
}
