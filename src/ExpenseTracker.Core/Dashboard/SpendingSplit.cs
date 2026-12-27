using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.Core.Dashboard;

/// <summary>One category of the split, with its share as text (<c>33.3%</c> or <c>&lt;0.1%</c>).</summary>
public sealed record SplitPart<T>(T Category, decimal Amount, string Share);

/// <summary>The smaller categories together: how many they are, their sum and its share.</summary>
public sealed record SplitRest(int Count, decimal Amount, string Share);

/// <summary>
/// The spending of a month split by category (US-DSH-02/AC6 to AC10): the largest categories one by one, and the rest
/// together. The order and the shares are those of the reports.
/// </summary>
/// <param name="Rest"><c>null</c> when every category is shown.</param>
public sealed record SpendingSplit<T>(IReadOnlyList<SplitPart<T>> Largest, SplitRest? Rest);

public static class SpendingSplit
{
    /// <summary>How many categories are shown one by one (AC7).</summary>
    public const int LargestCount = 5;

    /// <summary>The split of the rows. A category without spending is left out, so without any spending the split is empty.</summary>
    public static SpendingSplit<T> Of<T>(IEnumerable<T> categories, Func<T, decimal> amount, Func<T, string> name)
    {
        var ordered = ReportOrder.Categories(categories.Where(category => amount(category) > 0m), amount, name).ToList();
        var total = ordered.Sum(amount);

        var largest = ordered
            .Take(LargestCount)
            .Select(category => new SplitPart<T>(category, amount(category), ShareRules.Format(amount(category), total)))
            .ToList();

        // The share comes from the sum, not from adding rounded shares (note to AC7).
        var rest = ordered.Skip(LargestCount).ToList();
        var restAmount = rest.Sum(amount);

        return new SpendingSplit<T>(
            largest,
            rest.Count == 0 ? null : new SplitRest(rest.Count, restAmount, ShareRules.Format(restAmount, total)));
    }
}
