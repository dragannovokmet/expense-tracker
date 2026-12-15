namespace ExpenseTracker.Api.Categories;

/// <summary>
/// Request to add or change a category. <c>Color</c> is a palette color as <c>#RRGGBB</c>. A new category
/// may leave it out and gets the default color; a change must send it.
/// </summary>
public sealed record CategoryRequest(string? Name, string? Color);

public sealed record CategoryResponse(Guid Id, string Name, string Color, bool IsArchived);
