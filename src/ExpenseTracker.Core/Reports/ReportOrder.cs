using ExpenseTracker.Core.Categories;
using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Reports;

/// <summary>The order of the rows of a report: the largest amount first, equal amounts by name (US-REP-02/AC1, AC4, AC11).</summary>
public static class ReportOrder
{
    /// <summary>
    /// Categories: the largest amount first. Equal amounts follow the order of the category list: by name
    /// without regard to case and diacritics, "Other" last.
    /// </summary>
    public static IEnumerable<T> Categories<T>(IEnumerable<T> rows, Func<T, decimal> amount, Func<T, string> name) =>
        rows.OrderByDescending(amount)
            .ThenBy(row => CategoryOrder.IsOther(name(row)))
            .ThenBy(row => TextNormalizer.RemoveDiacritics(name(row)), StringComparer.Ordinal)
            .ThenBy(name, StringComparer.Ordinal);

    /// <summary>
    /// Accounts: the largest amount first, equal amounts by name. Expenses without an account (a <c>null</c> name)
    /// are the group "No account", always last, even when it is the largest.
    /// </summary>
    public static IEnumerable<T> Accounts<T>(IEnumerable<T> rows, Func<T, decimal> amount, Func<T, string?> name) =>
        rows.OrderBy(row => name(row) is null)
            .ThenByDescending(amount)
            .ThenBy(row => TextNormalizer.RemoveDiacritics(name(row) ?? string.Empty), StringComparer.Ordinal)
            .ThenBy(row => name(row) ?? string.Empty, StringComparer.Ordinal);
}
