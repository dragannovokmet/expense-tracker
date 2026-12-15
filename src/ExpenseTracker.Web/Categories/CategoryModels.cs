using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Categories;

/// <summary>A category in the list, as the API sends it (already sorted).</summary>
public sealed record CategorySummary(Guid Id, string Name, string Color, bool IsArchived);

/// <summary>A category as the form sends it. A new category may leave the color out; a change sends it.</summary>
public sealed record CategoryRequest(string Name, string? Color);

/// <summary>Which categories the list asks for. The values are what the API accepts in <c>?status=</c>.</summary>
public enum CategoryStatusFilter
{
    Active,
    Archived,
    All,
}

/// <summary>The outcome of loading categories: the categories, or a message the page can show.</summary>
public sealed record CategoryListResult(IReadOnlyList<CategorySummary> Categories, string? Error)
{
    public bool Succeeded => Error is null;

    public static CategoryListResult Failure(string message) => new([], message);
}

/// <summary>The outcome of loading one category: the category, or a message. <c>NotFound</c> means it does not exist.</summary>
public sealed record CategoryResult(CategorySummary? Category, string? Error, bool NotFound = false);

/// <summary>The result of a change is the same as for accounts (<see cref="SaveResult"/>).</summary>
internal static class CategoryMessages
{
    public const string LoadFailed = "Could not load the categories. Try again.";
    public const string LoadOneFailed = "Could not load the category. Try again.";
}
