using System.Security.Claims;

using ExpenseTracker.Core.Categories;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Categories;

/// <summary>
/// Categories of the signed-in user (US-CAT-01 to US-CAT-03).
/// A category of another user is answered exactly like one that does not exist: 404 (US-AUTH-04/AC4),
/// before anything in the request is checked.
/// </summary>
[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(AppDbContext db, CategoryUsage usage) : ControllerBase
{
    // Messages from the acceptance criteria.
    public const string DuplicateNameMessage = "You already have a category with this name.";
    public const string ArchivedNameMessage = "You have an archived category with this name.";
    public const string ArchivedNameRestoreMessage = ArchivedNameMessage + " Restore it instead?";
    public const string LastActiveMessage = "At least one category must stay active.";
    public const string HasExpensesMessage = "This category has expenses. Archive it instead.";

    /// <summary>The property of the 409 answer that names the archived category to restore (US-CAT-03/AC11).</summary>
    public const string ArchivedIdProperty = "archivedCategoryId";

    private const string NameIndex = "IX_Categories_UserId_NormalizedName";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// The user's categories by name, "Other" last (US-CAT-01/AC3). <c>status</c> is <c>active</c> (default),
    /// <c>archived</c> or <c>all</c>.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<List<CategoryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] string status = "active")
    {
        var query = db.Categories.Where(c => c.UserId == UserId);

        switch (status)
        {
            case "active":
                query = query.Where(c => !c.IsArchived);
                break;
            case "archived":
                query = query.Where(c => c.IsArchived);
                break;
            case "all":
                break;
            default:
                ModelState.AddModelError("status", "Status must be active, archived or all.");
                return ValidationProblem(ModelState);
        }

        var categories = await query.ToListAsync();

        // Sorted here and not in SQL, so the order does not depend on the collation of the database.
        return Ok(CategoryOrder.Sort(categories, c => c.Name).Select(ToResponse).ToList());
    }

    /// <summary>Adds a category (US-CAT-02).</summary>
    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(CategoryRequest request)
    {
        AddError("name", CategoryRules.ValidateName(request.Name));
        AddError("color", CategoryRules.ValidateColor(request.Color));
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var name = request.Name!.Trim();
        var normalizedName = CategoryRules.NormalizeName(name);

        if (await FindByNameAsync(normalizedName) is { } existing)
        {
            return existing.IsArchived
                ? NameConflict(ArchivedNameRestoreMessage, existing.Id)
                : NameConflict(DuplicateNameMessage);
        }

        var color = request.Color is null
            ? CategoryRules.DefaultColor(
                await db.Categories.Where(c => c.UserId == UserId).Select(c => c.Color).ToListAsync())
            : CategoryRules.NormalizeColor(request.Color);

        var category = new Category
        {
            UserId = UserId,
            Name = name,
            NormalizedName = normalizedName,
            Color = color,
        };
        db.Categories.Add(category);

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        return StatusCode(StatusCodes.Status201Created, ToResponse(category));
    }

    /// <summary>Changes name and color. An archived category can be changed and stays archived.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Change(Guid id, CategoryRequest request)
    {
        var category = await FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        AddError("name", CategoryRules.ValidateName(request.Name));

        // The color must be sent, so a request that left it out never changes it to another one.
        AddError("color", CategoryRules.ValidateColor(request.Color ?? string.Empty));
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var name = request.Name!.Trim();
        var normalizedName = CategoryRules.NormalizeName(name);

        // A rename offers no restore (US-CAT-03/AC15).
        if (await FindByNameAsync(normalizedName) is { } existing && existing.Id != category.Id)
        {
            return NameConflict(existing.IsArchived ? ArchivedNameMessage : DuplicateNameMessage);
        }

        category.Name = name;
        category.NormalizedName = normalizedName;
        category.Color = CategoryRules.NormalizeColor(request.Color!);

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        return Ok(ToResponse(category));
    }

    /// <summary>
    /// Archives a category, unless it is the last active one (US-CAT-03/AC8). Archiving an archived
    /// category changes nothing.
    /// </summary>
    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(Guid id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var categories = await LockAllAsync();
        var category = categories.SingleOrDefault(c => c.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        if (IsLastActive(category, categories))
        {
            return Conflicting(LastActiveMessage);
        }

        category.IsArchived = true;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>Restores an archived category. Restoring an active category changes nothing.</summary>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid id)
    {
        var category = await FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        category.IsArchived = false;
        await db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Deletes a category without expenses, unless it is the last active one (US-CAT-03/AC6, AC7, AC9).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var categories = await LockAllAsync();
        var category = categories.SingleOrDefault(c => c.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        // Checked first: for the last active category, archiving is not offered either (US-CAT-03/AC16).
        if (IsLastActive(category, categories))
        {
            return Conflicting(LastActiveMessage);
        }

        if (await usage.HasExpensesAsync(category.Id))
        {
            return Conflicting(HasExpensesMessage);
        }

        // The database does not do this itself, see BudgetConfiguration (US-BUD-01/AC10).
        await db.Budgets.Where(b => b.UserId == UserId && b.CategoryId == category.Id).ExecuteDeleteAsync();

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    private Task<Category?> FindAsync(Guid id) =>
        db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == UserId);

    private Task<Category?> FindByNameAsync(string normalizedName) =>
        db.Categories.SingleOrDefaultAsync(c => c.UserId == UserId && c.NormalizedName == normalizedName);

    /// <summary>
    /// All categories of the user, locked until the transaction ends. A second request that archives or
    /// deletes waits here and then sees what the first one did, so two requests cannot together remove
    /// the last two active categories (TC-CAT-025). The index hint keeps the lock to this user's rows.
    /// </summary>
    private Task<List<Category>> LockAllAsync() =>
        db.Categories
            .FromSql($"""
                SELECT * FROM Categories WITH (UPDLOCK, HOLDLOCK, INDEX(IX_Categories_UserId_NormalizedName))
                WHERE UserId = {UserId}
                """)
            .ToListAsync();

    private static bool IsLastActive(Category category, IEnumerable<Category> all) =>
        !category.IsArchived && all.Count(c => !c.IsArchived) == 1;

    /// <summary>
    /// The unique index is the final check: two requests at the same moment both pass the check in the
    /// code, and the database stops the second one (TC-CAT-012).
    /// </summary>
    private async Task<IActionResult?> SaveOrConflictAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql
            && sql.Message.Contains(NameIndex, StringComparison.Ordinal))
        {
            return NameConflict(DuplicateNameMessage);
        }
    }

    private ObjectResult NameConflict(string message, Guid? archivedId = null)
    {
        ModelState.AddModelError("name", message);

        var problem = ProblemDetailsFactory.CreateValidationProblemDetails(
            HttpContext, ModelState, StatusCodes.Status409Conflict);

        if (archivedId is not null)
        {
            problem.Extensions[ArchivedIdProperty] = archivedId;
        }

        return Conflict(problem);
    }

    private ObjectResult Conflicting(string detail) =>
        Problem(detail: detail, statusCode: StatusCodes.Status409Conflict);

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private static CategoryResponse ToResponse(Category c) => new(c.Id, c.Name, c.Color, c.IsArchived);
}
