using System.Globalization;

namespace ExpenseTracker.Core.Reports;

/// <summary>
/// The share of an amount in the total of its currency (US-REP-02/AC8, AC9): one decimal, half rounded up.
/// A share that would show as 0.0% is written <c>&lt;0.1%</c>, so a real expense never looks like none.
/// The shares are not adjusted to add up to 100.0%: an adjusted share would be wrong.
/// </summary>
public static class ShareRules
{
    public const string BelowMinimum = "<0.1%";

    /// <summary>
    /// The share in percent, rounded to one decimal, half up. Works with exact decimals, so a share of exactly
    /// 0.05% is 0.1 and 12.25% is 12.3. A total of 0 gives 0.
    /// </summary>
    public static decimal Percent(decimal amount, decimal total) =>
        total == 0m ? 0m : Math.Round(amount * 100m / total, 1, MidpointRounding.AwayFromZero);

    /// <summary>The text of the share, for example <c>33.3%</c>, or <c>&lt;0.1%</c> for a positive amount below 0.05%.</summary>
    public static string Format(decimal amount, decimal total)
    {
        var percent = Percent(amount, total);
        return percent == 0m && amount > 0m
            ? BelowMinimum
            : percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }
}
