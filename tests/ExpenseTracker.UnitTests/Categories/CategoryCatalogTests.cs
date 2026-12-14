using ExpenseTracker.Core.Categories;

namespace ExpenseTracker.UnitTests.Categories;

public sealed class CategoryCatalogTests
{
    // TC-CAT-001: names and colors from the palette table.
    [Fact]
    public void There_are_9_predefined_categories_with_their_colors()
    {
        var actual = CategoryCatalog.Predefined.Select(c => (c.Name, c.Color));

        Assert.Equal(
            [
                ("Food", "#2E7D32"),
                ("Fuel", "#E65100"),
                ("Bills", "#1565C0"),
                ("Housing", "#6D4C41"),
                ("Health", "#C62828"),
                ("Clothing", "#6A1B9A"),
                ("Entertainment", "#AD1457"),
                ("Travel", "#00796B"),
                ("Other", "#546E7A"),
            ],
            actual);
    }

    // US-CAT-01/AC1: each predefined category has its own color, taken from the palette.
    [Fact]
    public void Each_predefined_category_has_its_own_palette_color()
    {
        var colors = CategoryCatalog.Predefined.Select(c => c.Color).ToList();

        Assert.Equal(colors.Count, colors.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(colors, color => Assert.Contains(CategoryPalette.Colors, p => p.Hex == color));
    }

    // US-CAT-02/AC9: a color is chosen by its name and sent as #RRGGBB.
    [Fact]
    public void Palette_names_and_values_are_unique_and_well_formed()
    {
        var names = CategoryPalette.Colors.Select(c => c.Name).ToList();
        var values = CategoryPalette.Colors.Select(c => c.Hex).ToList();

        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(values.Count, values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(values, value => Assert.Matches("^#[0-9A-F]{6}$", value));
    }

    // US-CAT-02 notes: at least 3:1 against white (WCAG 2.1, 1.4.11 non-text contrast).
    [Fact]
    public void Every_palette_color_has_enough_contrast_against_white()
    {
        Assert.All(CategoryPalette.Colors, color =>
        {
            var contrast = ContrastAgainstWhite(color.Hex);

            Assert.True(contrast >= 3.0, $"{color.Name} has a contrast of {contrast:F2}:1");
        });
    }

    // The formulas of WCAG 2.1 for relative luminance and contrast ratio.
    private static double ContrastAgainstWhite(string hex)
    {
        double Channel(int start)
        {
            var value = Convert.ToInt32(hex.Substring(start, 2), 16) / 255.0;

            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var luminance = (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));

        return 1.05 / (luminance + 0.05);
    }

    // The palette table in docs/test-cases/03-categories.md, which the form and the API offer.
    [Fact]
    public void Palette_has_12_named_colors_in_order()
    {
        var actual = CategoryPalette.Colors.Select(c => (c.Name, c.Hex));

        Assert.Equal(
            [
                ("Green", "#2E7D32"),
                ("Orange", "#E65100"),
                ("Blue", "#1565C0"),
                ("Brown", "#6D4C41"),
                ("Red", "#C62828"),
                ("Purple", "#6A1B9A"),
                ("Pink", "#AD1457"),
                ("Teal", "#00796B"),
                ("Gray", "#546E7A"),
                ("Indigo", "#283593"),
                ("Olive", "#827717"),
                ("Cyan", "#00838F"),
            ],
            actual);
    }
}
