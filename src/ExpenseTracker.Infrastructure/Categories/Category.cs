using ExpenseTracker.Core.Categories;

namespace ExpenseTracker.Infrastructure.Categories;

/// <summary>A category of one user. The predefined ones are copies that belong to the user too.</summary>
public sealed class Category
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    public required string Name { get; set; }

    /// <summary>The form in which names are compared, see <see cref="CategoryRules.NormalizeName"/>.</summary>
    public required string NormalizedName { get; set; }

    /// <summary>A palette color as <c>#RRGGBB</c> in upper case.</summary>
    public required string Color { get; set; }

    public bool IsArchived { get; set; }

    /// <summary>The categories a new user starts with (US-CAT-01/AC1).</summary>
    public static IEnumerable<Category> PredefinedFor(string userId) =>
        CategoryCatalog.Predefined.Select(predefined => new Category
        {
            UserId = userId,
            Name = predefined.Name,
            NormalizedName = CategoryRules.NormalizeName(predefined.Name),
            Color = predefined.Color,
        });
}
