namespace ExpenseTracker.Core.Reports;

/// <summary>
/// The length of a bar in the chart (US-REP-03/AC2, AC5), as a percentage of the full length. The largest amount
/// of a currency has the full length; the others are in proportion. A bar of a positive amount is at least
/// <see cref="MinimumPercent"/> long, so a tiny amount is still visible, and a bar is never longer than the bar
/// of a larger amount.
/// </summary>
public static class BarRules
{
    public const decimal MinimumPercent = 2m;

    public static decimal Length(decimal amount, decimal largest)
    {
        if (amount <= 0m || largest <= 0m)
        {
            return 0m;
        }

        var proportional = amount * 100m / largest;
        return Math.Min(100m, Math.Max(MinimumPercent, proportional));
    }
}
