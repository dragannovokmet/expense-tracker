using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Api.Expenses;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Groups;
using ExpenseTracker.Core.Text;
using ExpenseTracker.Infrastructure.Groups;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Groups;

/// <summary>
/// Groups of expenses of the signed-in user (US-GRP-01, US-GRP-02). A group of another user is answered exactly
/// like one that does not exist: 404, before anything in the request is checked.
/// </summary>
/// <remarks>
/// Everything that depends on the group still being there, or on an expense being free, takes the lock of the
/// user's data first, as deleting an expense does.
/// </remarks>
[ApiController]
[Route("api/groups")]
public sealed class GroupsController(AppDbContext db) : ControllerBase
{
    // Messages from the acceptance criteria.
    public const string DuplicateNameMessage = "You already have a group with this name.";
    public const string NothingChosenMessage = "Choose at least one expense.";
    public const string ExpenseNotValidMessage = "Expense is not valid.";
    public const string AlreadyGroupedMessage = "This expense is already in a group.";

    /// <summary>The property of the answer that names the expenses that cannot be added (US-GRP-02/AC12).</summary>
    public const string RejectedIdsProperty = "rejectedExpenseIds";

    private const string NameIndex = "IX_Groups_UserId_NormalizedName";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>The user's groups by name, with the number and the total of their expenses (US-GRP-01/AC13).</summary>
    [HttpGet]
    [ProducesResponseType<List<GroupResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List()
    {
        var groups = await db.Groups.Where(g => g.UserId == UserId).ToListAsync();
        var sums = await SumsAsync(groupId: null);

        // The order of category names, but "Other" has no special place here.
        return Ok(groups
            .OrderBy(g => TextNormalizer.RemoveDiacritics(g.Name), StringComparer.Ordinal)
            .ThenBy(g => g.Name, StringComparer.Ordinal)
            .Select(g => ToResponse(g, sums[g.Id]))
            .ToList());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<GroupDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id)
    {
        var group = await FindAsync(id);
        if (group is null)
        {
            return NotFound();
        }

        // Joined and not filtered by a list of IDs: a group has no paging, so it may hold many expenses.
        var expenses = await db.GroupExpenses
            .Where(m => m.GroupId == group.Id)
            .Join(db.Expenses.Where(e => e.UserId == UserId), m => m.ExpenseId, e => e.Id, (_, e) => e)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Sequence)
            .ToListAsync();
        var linked = await db.LinkedPlanItemsAsync(UserId, expenses.Select(e => e.Id).ToList());
        var shown = new ExpenseGroup(group.Id, group.Name);

        // The total is computed from the rows that are returned, so the two can never differ.
        var totals = expenses
            .GroupBy(e => e.Currency)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new CurrencyTotal(g.Key, g.Sum(e => e.Amount)))
            .ToList();

        return Ok(new GroupDetailsResponse(
            group.Id,
            group.Name,
            group.Note,
            group.PeriodFrom,
            group.PeriodTo,
            expenses.Select(e => ExpensesController.ToResponse(e, linked.GetValueOrDefault(e.Id), shown)).ToList(),
            totals));
    }

    /// <summary>Adds a group without expenses (US-GRP-01/AC1).</summary>
    [HttpPost]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(GroupRequest request)
    {
        // No transaction and no lock, unlike the other writes: a new group depends on no other record, and the
        // unique index decides between two requests with one name (TC-GRP-008).
        if (Validate(request) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        if (await db.Groups.AnyAsync(g => g.UserId == UserId && g.NormalizedName == valid.NormalizedName))
        {
            return NameConflict();
        }

        var group = new Group
        {
            UserId = UserId,
            Name = valid.Name,
            NormalizedName = valid.NormalizedName,
            Note = valid.Note,
            PeriodFrom = valid.From,
            PeriodTo = valid.To,
        };
        db.Groups.Add(group);

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        return CreatedAtAction(nameof(Get), new { id = group.Id }, ToResponse(group, []));
    }

    /// <summary>
    /// Changes name, note and period; the expenses stay (US-GRP-01/AC12). A group has no version: the last change wins.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Change(Guid id, GroupRequest request)
    {
        // Locked, so the group cannot be deleted between reading and saving it.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        var group = await FindAsync(id);
        if (group is null)
        {
            return NotFound();
        }

        if (Validate(request) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        if (await db.Groups.AnyAsync(
            g => g.UserId == UserId && g.Id != group.Id && g.NormalizedName == valid.NormalizedName))
        {
            return NameConflict();
        }

        group.Name = valid.Name;
        group.NormalizedName = valid.NormalizedName;
        group.Note = valid.Note;
        group.PeriodFrom = valid.From;
        group.PeriodTo = valid.To;

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        var sums = await SumsAsync(group.Id);
        await transaction.CommitAsync();

        return Ok(ToResponse(group, sums[group.Id]));
    }

    /// <summary>Deletes a group. Its expenses stay, without a group (US-GRP-01/AC6).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        // The database removes the memberships with the group.
        var deleted = await db.Groups.Where(g => g.Id == id && g.UserId == UserId).ExecuteDeleteAsync();
        if (deleted == 0)
        {
            return NotFound();
        }

        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>
    /// Adds expenses to a group, all or none (US-GRP-02/AC12). An expense that is not the user's is reported
    /// before one that is already in a group, and the answer names every expense that cannot be added.
    /// </summary>
    [HttpPost("{id:guid}/expenses")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddExpenses(Guid id, AddGroupExpensesRequest request)
    {
        // Locked, so an expense cannot be deleted or put into another group between the check and the save.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        if (await FindAsync(id) is null)
        {
            return NotFound();
        }

        var ids = (request.ExpenseIds ?? []).Distinct().ToList();
        if (ids.Count == 0)
        {
            ModelState.AddModelError("expenseIds", NothingChosenMessage);
            return ValidationProblem(ModelState);
        }

        // EF.Parameter sends the list as one value: SQL Server takes at most 2100 parameters in a command.
        var own = (await db.Expenses
            .Where(e => e.UserId == UserId && EF.Parameter(ids).Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync()).ToHashSet();
        var grouped = (await db.GroupExpenses
            .Where(m => EF.Parameter(ids).Contains(m.ExpenseId))
            .Join(db.Expenses.Where(e => e.UserId == UserId), m => m.ExpenseId, e => e.Id, (m, _) => m.ExpenseId)
            .ToListAsync()).ToHashSet();

        var rejected = ids.Where(i => !own.Contains(i) || grouped.Contains(i)).ToList();
        if (rejected.Count > 0)
        {
            return own.Count < ids.Count
                ? Rejected(ExpenseNotValidMessage, StatusCodes.Status400BadRequest, rejected)
                : Rejected(AlreadyGroupedMessage, StatusCodes.Status409Conflict, rejected);
        }

        db.GroupExpenses.AddRange(ids.Select(expenseId => new GroupExpense { ExpenseId = expenseId, GroupId = id }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>Takes an expense out of a group; the expense is not changed (US-GRP-02/AC6, AC20).</summary>
    [HttpDelete("{id:guid}/expenses/{expenseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveExpense(Guid id, Guid expenseId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        if (await FindAsync(id) is null)
        {
            return NotFound();
        }

        var removed = await db.GroupExpenses
            .Where(m => m.GroupId == id && m.ExpenseId == expenseId)
            .ExecuteDeleteAsync();
        if (removed == 0)
        {
            return NotFound();
        }

        await transaction.CommitAsync();

        return NoContent();
    }

    private Task<Group?> FindAsync(Guid id) => db.Groups.SingleOrDefaultAsync(g => g.Id == id && g.UserId == UserId);

    /// <summary>The number and the total of the expenses, by group and currency.</summary>
    private async Task<ILookup<Guid, (string Currency, int Count, decimal Amount)>> SumsAsync(Guid? groupId)
    {
        var rows = await db.GroupExpenses
            .Where(m => groupId == null || m.GroupId == groupId)
            .Join(
                db.Expenses.Where(e => e.UserId == UserId),
                m => m.ExpenseId,
                e => e.Id,
                (m, e) => new { m.GroupId, e.Currency, e.Amount })
            .GroupBy(r => new { r.GroupId, r.Currency })
            .Select(g => new { g.Key.GroupId, g.Key.Currency, Count = g.Count(), Amount = g.Sum(r => r.Amount) })
            .ToListAsync();

        return rows.ToLookup(r => r.GroupId, r => (r.Currency, r.Count, r.Amount));
    }

    private static GroupResponse ToResponse(Group g, IEnumerable<(string Currency, int Count, decimal Amount)> sums) =>
        new(
            g.Id,
            g.Name,
            g.Note,
            g.PeriodFrom,
            g.PeriodTo,
            sums.Sum(s => s.Count),
            sums.OrderBy(s => s.Currency, StringComparer.Ordinal)
                .Select(s => new CurrencyTotal(s.Currency, s.Amount))
                .ToList());

    /// <summary>Every problem of the request is reported, under the name of its field.</summary>
    private ValidGroup? Validate(GroupRequest request)
    {
        var note = ExpenseTextRules.Clean(request.Note);
        var from = GroupRules.ParseDate(request.From);
        var to = GroupRules.ParseDate(request.To);

        AddError("name", GroupRules.ValidateName(request.Name));
        AddError("note", ExpenseTextRules.ValidateNote(note));
        AddError("from", from.Error);
        AddError("to", to.Error);
        AddError("period", GroupRules.ValidatePeriod(from.Date, to.Date));
        if (!ModelState.IsValid)
        {
            return null;
        }

        var name = request.Name!.Trim();

        return new ValidGroup(name, GroupRules.NormalizeName(name), note, from.Date, to.Date);
    }

    /// <summary>
    /// The unique index is the final check: two requests at the same moment both pass the check in the code,
    /// and the database stops the second one (TC-GRP-008).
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
            return NameConflict();
        }
    }

    private ObjectResult NameConflict()
    {
        ModelState.AddModelError("name", DuplicateNameMessage);

        return Conflict(ProblemDetailsFactory.CreateValidationProblemDetails(
            HttpContext, ModelState, StatusCodes.Status409Conflict));
    }

    private ObjectResult Rejected(string message, int status, IReadOnlyList<Guid> expenseIds)
    {
        ModelState.AddModelError("expenseIds", message);
        var problem = ProblemDetailsFactory.CreateValidationProblemDetails(HttpContext, ModelState, status);
        problem.Extensions[RejectedIdsProperty] = expenseIds;

        return new ObjectResult(problem) { StatusCode = status };
    }

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private sealed record ValidGroup(string Name, string NormalizedName, string Note, DateOnly? From, DateOnly? To);
}
