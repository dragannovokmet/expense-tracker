using ExpenseTracker.Core.Categories;

namespace ExpenseTracker.UnitTests.Categories;

public sealed class CategoryRulesTests
{
    // Copied from US-CAT-02/AC4, AC6 and AC9.
    private const string NameRequiredMessage = "Name is required.";
    private const string NameTooLongMessage = "Name can have at most 30 characters.";
    private const string ColorNotValidMessage = "Color is not valid.";

    // The palette table in docs/test-cases/03-categories.md.
    private const string Green = "#2E7D32";
    private const string Orange = "#E65100";
    private const string Teal = "#00796B";
    private const string Indigo = "#283593";
    private const string Olive = "#827717";
    private const string Cyan = "#00838F";

    private static readonly string[] AllColors =
    [
        "#2E7D32", "#E65100", "#1565C0", "#6D4C41", "#C62828", "#6A1B9A",
        "#AD1457", "#00796B", "#546E7A", "#283593", "#827717", "#00838F",
    ];

    // Colors 1 to 9, the ones of the predefined categories.
    private static readonly string[] NewUserColors = AllColors[..9];

    // TC-CAT-008, boundary value analysis: 1, 30, and 30 with spaces around it.
    [Theory]
    [InlineData("a")]
    [InlineData("123456789012345678901234567890")]
    [InlineData("  123456789012345678901234567890  ")]
    [InlineData("Čišćenje i održavanje")]
    public void Name_within_the_limits_is_accepted(string name)
    {
        Assert.Null(CategoryRules.ValidateName(name));
    }

    // TC-CAT-008.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_name_is_rejected(string? name)
    {
        Assert.Equal(NameRequiredMessage, CategoryRules.ValidateName(name));
    }

    // TC-CAT-008, boundary value analysis: 31.
    [Theory]
    [InlineData("1234567890123456789012345678901")]
    [InlineData("  1234567890123456789012345678901  ")]
    public void Name_of_31_characters_is_rejected(string name)
    {
        Assert.Equal(NameTooLongMessage, CategoryRules.ValidateName(name));
    }

    // TC-CAT-006, equivalence partitioning.
    [Theory]
    [InlineData("Fuel", " fuel ")]
    [InlineData("Fuel", "FUEL")]
    [InlineData("Čišćenje", "ciscenje")]
    [InlineData("Čišćenje", "CIŠĆENJE")]
    public void Names_that_differ_only_in_case_diacritics_and_spaces_are_duplicates(string existing, string entered)
    {
        Assert.Equal(CategoryRules.NormalizeName(existing), CategoryRules.NormalizeName(entered));
    }

    // TC-CAT-006, control.
    [Fact]
    public void Different_names_are_not_duplicates()
    {
        Assert.NotEqual(CategoryRules.NormalizeName("Fuel"), CategoryRules.NormalizeName("Fuel 2"));
    }

    // TC-CAT-011: every palette color, in any letter case, and no color.
    [Theory]
    [InlineData(null)]
    [InlineData("#2E7D32")]
    [InlineData("#E65100")]
    [InlineData("#1565C0")]
    [InlineData("#6D4C41")]
    [InlineData("#C62828")]
    [InlineData("#6A1B9A")]
    [InlineData("#AD1457")]
    [InlineData("#00796B")]
    [InlineData("#546E7A")]
    [InlineData("#283593")]
    [InlineData("#827717")]
    [InlineData("#00838F")]
    [InlineData("#2e7d32")]
    public void Palette_color_or_no_color_is_accepted(string? color)
    {
        Assert.Null(CategoryRules.ValidateColor(color));
    }

    // TC-CAT-011, invalid partition.
    [Theory]
    [InlineData("#FFFFFF")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("")]
    public void Color_outside_the_palette_is_rejected(string color)
    {
        Assert.Equal(ColorNotValidMessage, CategoryRules.ValidateColor(color));
    }

    // TC-CAT-011.
    [Fact]
    public void Color_is_stored_in_upper_case()
    {
        Assert.Equal(Green, CategoryRules.NormalizeColor("#2e7d32"));
    }

    // TC-CAT-010: a new user gets the first unused color.
    [Fact]
    public void Default_color_is_the_first_unused_one()
    {
        Assert.Equal(Indigo, CategoryRules.DefaultColor(NewUserColors));
    }

    // TC-CAT-010: a user without categories.
    [Fact]
    public void Default_color_without_any_category_is_the_first_one()
    {
        Assert.Equal(Green, CategoryRules.DefaultColor([]));
    }

    // TC-CAT-010: a color freed by deleted categories is unused again.
    [Fact]
    public void Color_that_no_category_uses_anymore_is_offered_again()
    {
        var used = AllColors.Where(c => c != Teal);

        Assert.Equal(Teal, CategoryRules.DefaultColor(used));
    }

    // TC-CAT-010: Indigo, Olive, Cyan, then Green.
    [Fact]
    public void Default_colors_fill_the_palette_and_then_start_again()
    {
        var used = NewUserColors.ToList();
        var assigned = new List<string>();

        for (var i = 0; i < 4; i++)
        {
            var color = CategoryRules.DefaultColor(used);
            assigned.Add(color);
            used.Add(color);
        }

        Assert.Equal([Indigo, Olive, Cyan, Green], assigned);
    }

    // TC-CAT-010: when all colors are used, the least used one; ties go to the palette order.
    [Fact]
    public void Least_used_color_is_chosen_when_all_are_used()
    {
        // Every color twice, except Orange and Cyan, which are used once.
        var used = AllColors.Concat(AllColors.Where(c => c != Orange && c != Cyan));

        Assert.Equal(Orange, CategoryRules.DefaultColor(used));
    }

    [Fact]
    public void Stored_color_in_lower_case_counts_as_used()
    {
        Assert.Equal(Orange, CategoryRules.DefaultColor(["#2e7d32"]));
    }

    // US-CAT-02/AC11 and AC12: the messages of a category name.
    [Theory]
    [InlineData("Car\trepair", "Name cannot contain line breaks or tabs.")]
    [InlineData("Car\u200Brepair", "Name cannot contain invisible characters.")]
    public void Name_that_is_not_one_line_of_visible_text_is_rejected(string name, string message)
    {
        Assert.Equal(message, CategoryRules.ValidateName(name));
    }
}
