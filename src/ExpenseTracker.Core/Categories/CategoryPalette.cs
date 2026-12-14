namespace ExpenseTracker.Core.Categories;

public sealed record PaletteColor(string Name, string Hex);

/// <summary>
/// The colors a category can have (US-CAT-02/AC9). Each has a contrast of at least 3:1 against
/// white. The order matters: it decides the default color.
/// </summary>
public static class CategoryPalette
{
    public static IReadOnlyList<PaletteColor> Colors { get; } =
    [
        new("Green", "#2E7D32"),
        new("Orange", "#E65100"),
        new("Blue", "#1565C0"),
        new("Brown", "#6D4C41"),
        new("Red", "#C62828"),
        new("Purple", "#6A1B9A"),
        new("Pink", "#AD1457"),
        new("Teal", "#00796B"),
        new("Gray", "#546E7A"),
        new("Indigo", "#283593"),
        new("Olive", "#827717"),
        new("Cyan", "#00838F"),
    ];
}
