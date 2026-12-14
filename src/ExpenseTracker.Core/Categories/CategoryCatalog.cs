namespace ExpenseTracker.Core.Categories;

public sealed record PredefinedCategory(string Name, string Color);

/// <summary>
/// The categories every new user gets (US-CAT-01/AC1). Each user owns a copy, so a change here
/// affects only users registered later.
/// </summary>
public static class CategoryCatalog
{
    public static IReadOnlyList<PredefinedCategory> Predefined { get; } =
    [
        new("Food", "#2E7D32"),
        new("Fuel", "#E65100"),
        new("Bills", "#1565C0"),
        new("Housing", "#6D4C41"),
        new("Health", "#C62828"),
        new("Clothing", "#6A1B9A"),
        new("Entertainment", "#AD1457"),
        new("Travel", "#00796B"),
        new("Other", "#546E7A"),
    ];
}
