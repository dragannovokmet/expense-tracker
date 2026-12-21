namespace ExpenseTracker.Core.Planned;

/// <summary>The expected date of a copied item (US-PLN-04/AC4 to AC6).</summary>
public static class CopyDateRules
{
    /// <summary>
    /// The same day of the next month. A day that does not exist there becomes the last day of that month
    /// (31 January → 28 or 29 February), which is what <see cref="DateOnly.AddMonths"/> does. The original day is not
    /// remembered: a copy of 28 February is 28 March. An item without a date stays without one.
    /// </summary>
    public static DateOnly? ToNextMonth(DateOnly? expected) => expected?.AddMonths(1);
}
