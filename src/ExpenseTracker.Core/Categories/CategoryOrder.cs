using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Categories;

/// <summary>
/// The order of categories by name (US-CAT-01/AC3): without regard to case and diacritics, with
/// "Other" last. Applied in the API and not in SQL. The names are compared character by character
/// after the diacritics are removed, so the order does not depend on the collation rules of the
/// machine.
/// </summary>
public static class CategoryOrder
{
    // Each key is computed once per item. Names with the same key still get a fixed order.
    public static IEnumerable<T> Sort<T>(IEnumerable<T> items, Func<T, string> name) =>
        items.OrderBy(item => IsOther(name(item)))
            .ThenBy(item => TextNormalizer.RemoveDiacritics(name(item)), StringComparer.Ordinal)
            .ThenBy(name, StringComparer.Ordinal);

    // Recognized by its name, not by a flag: a renamed "Other" is sorted like any category.
    internal static bool IsOther(string name) =>
        string.Equals(name, "Other", StringComparison.OrdinalIgnoreCase);
}
