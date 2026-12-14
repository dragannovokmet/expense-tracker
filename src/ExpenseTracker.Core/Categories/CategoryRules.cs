using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Categories;

/// <summary>Rules for categories (US-CAT-02/AC2, AC4 to AC6, AC8, AC9, AC11, AC12).</summary>
public static class CategoryRules
{
    public const int NameMaxLength = 30;

    public const string NameRequiredMessage = "Name is required.";
    public static readonly string NameTooLongMessage = $"Name can have at most {NameMaxLength} characters.";
    public const string NameLineBreakMessage = "Name cannot contain line breaks or tabs.";
    public const string NameInvisibleMessage = "Name cannot contain invisible characters.";
    public const string ColorNotValidMessage = "Color is not valid.";

    public static string? ValidateName(string? name) =>
        TextRules.ValidateRequired(
            name,
            NameMaxLength,
            new(NameRequiredMessage, NameLineBreakMessage, NameInvisibleMessage, NameTooLongMessage));

    public static string NormalizeName(string name) => TextNormalizer.Normalize(name);

    /// <summary>
    /// <c>null</c> means "no color chosen", which is allowed: the default is assigned. An empty
    /// text is not a color.
    /// </summary>
    public static string? ValidateColor(string? color) =>
        color is null || CategoryPalette.Colors.Any(c => SameColor(c.Hex, color))
            ? null
            : ColorNotValidMessage;

    /// <summary>The form in which a valid color is stored.</summary>
    public static string NormalizeColor(string color) => color.ToUpperInvariant();

    /// <summary>
    /// The first palette color the user does not use yet; when all are used, the least used one.
    /// Ties go to the first in palette order.
    /// </summary>
    /// <param name="usedColors">
    /// The colors of all the user's categories, active and archived, one entry per category.
    /// </param>
    public static string DefaultColor(IEnumerable<string> usedColors)
    {
        var used = usedColors.ToList();

        // MinBy keeps the first of equal elements, so ties follow the palette order.
        return CategoryPalette.Colors.MinBy(c => used.Count(u => SameColor(c.Hex, u)))!.Hex;
    }

    private static bool SameColor(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
