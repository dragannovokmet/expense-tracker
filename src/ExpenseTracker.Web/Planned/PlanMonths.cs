using System.Globalization;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;

namespace ExpenseTracker.Web.Planned;

/// <summary>Months as the pages of the plan write them, in one place.</summary>
public static class PlanMonths
{
    /// <summary>The current month in the user's time zone, not in the one of the device, kept inside the allowed months.</summary>
    public static DateOnly Current(TimeProvider clock)
    {
        var today = MonthRules.Of(ExpenseDateRules.Today(clock));

        return today < MonthRules.First ? MonthRules.First : today > MonthRules.Last ? MonthRules.Last : today;
    }

    /// <summary>For example <c>2090-12</c>, as the address and the API write it.</summary>
    public static string Text(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>For example "December 2090", as the page shows it.</summary>
    public static string Name(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The address of the plan of the month.</summary>
    public static string PlanOf(string month) => $"planned?month={month}";
}
