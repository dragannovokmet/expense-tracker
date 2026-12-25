using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Export;
using ExpenseTracker.Core.Planned;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Expenses;

/// <summary>
/// Expenses of the signed-in user (US-EXP-01). An expense of another user is answered exactly like one that
/// does not exist: 404 (US-AUTH-04/AC4). A category, account or card of another user in a request is answered
/// like one that does not exist: 400, so the answer never tells that it exists (US-AUTH-04/AC5).
/// </summary>
[ApiController]
[Route("api/expenses")]
public sealed class ExpensesController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    // Messages that only API clients see: the form prevents these cases.
    public const string CategoryNotValidMessage = "Category is not valid.";
    public const string AccountNotValidMessage = "Account is not valid.";
    public const string CardNotValidMessage = "Card is not valid.";
    public const string ChangedMessage = "This expense was changed in the meantime. Reload it.";
    public const string SortMessage = "Sort must be date or amount.";
    public const string DirectionMessage = "Direction must be asc or desc.";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// The user's expenses with filters, search, sorting and paging (US-EXP-04). The totals are over all expenses that
    /// match, not only the page. Equal dates or amounts are ordered by creation, in the direction of the sort, so paging
    /// never shows an expense twice or skips one. A page after the last is empty, not an error.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<ExpenseListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] ExpenseListQuery query)
    {
        AddError("pageSize", ExpenseListRules.ValidatePageSize(query.PageSize));
        AddError("page", ExpenseListRules.ValidatePage(query.Page));
        var methods = ValidateFilters(query);

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var expenses = Filtered(query, methods);

        // Only the list has it: the export must not depend on which expenses are in a group.
        if (query.NoGroup)
        {
            expenses = expenses.Where(e => !db.GroupExpenses.Any(m => m.ExpenseId == e.Id));
        }

        var ordered = Ordered(expenses, query);

        // Three separate reads (count, page, totals): for one user they cannot differ unless the same user changes
        // an expense between them, and then the next request shows the new state.
        var totalCount = await expenses.CountAsync();

        // The offset is computed in long: a huge page number must give an empty page, not an overflow.
        var skip = ((long)query.Page - 1) * query.PageSize;
        var items = skip >= totalCount
            ? []
            : await ordered.Skip((int)skip).Take(query.PageSize).ToListAsync();
        var totals = await expenses
            .GroupBy(e => e.Currency)
            .OrderBy(g => g.Key)
            .Select(g => new CurrencyTotal(g.Key, g.Sum(e => e.Amount)))
            .ToListAsync();

        var ids = items.Select(e => e.Id).ToList();
        var linked = await db.LinkedPlanItemsAsync(UserId, ids);
        var groups = await db.ExpenseGroupsAsync(UserId, ids);

        return Ok(new ExpenseListResponse(
            items.Select(e => ToResponse(e, linked.GetValueOrDefault(e.Id), groups.GetValueOrDefault(e.Id))).ToList(),
            totalCount,
            query.Page,
            query.PageSize,
            totals));
    }

    /// <summary>
    /// All expenses that match the filters, as a CSV file (US-CSV-01): the same filters, search and sorting as the
    /// list, without pages. The file is named by today's date in the user's time zone.
    /// </summary>
    [HttpGet("export")]
    [Produces("text/csv", "application/problem+json")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "text/csv")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Export([FromQuery] ExpenseFilterQuery query)
    {
        var methods = ValidateFilters(query);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        // One query, with the names looked up by the database: there is no limit on the number of expenses, and the
        // names belong to the same read as the expenses.
        var rows = await Ordered(Filtered(query, methods), query)
            .Select(e => new ExpenseCsvRow(
                e.Date,
                e.Amount,
                e.Currency,
                db.Categories.Where(c => c.Id == e.CategoryId).Select(c => c.Name).First(),
                e.PaymentMethod,
                db.Accounts.Where(a => a.Id == e.AccountId).Select(a => a.Name).FirstOrDefault(),
                db.Cards.Where(c => c.Id == e.CardId).Select(c => c.Name).FirstOrDefault(),
                db.Cards.Where(c => c.Id == e.CardId).Select(c => c.Last4).FirstOrDefault(),
                e.Merchant,
                e.Description,
                e.Note,
                db.GroupExpenses
                    .Where(m => m.ExpenseId == e.Id)
                    .Join(db.Groups, m => m.GroupId, g => g.Id, (m, g) => g.Name)
                    .FirstOrDefault()))
            .ToListAsync();

        return File(
            ExpenseCsv.ToBytes(rows),
            "text/csv; charset=utf-8",
            ExpenseCsv.FileName(ExpenseDateRules.Today(clock)));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id)
    {
        var expense = await db.Expenses.SingleOrDefaultAsync(e => e.Id == id && e.UserId == UserId);

        if (expense is null)
        {
            return NotFound();
        }

        return Ok(await WithLinksAsync(expense));
    }

    /// <summary>Adds an expense (US-EXP-01). Every problem of the request is reported, under the name of its field.</summary>
    [HttpPost]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Add(ExpenseRequest request)
    {
        // Locked, so the category, account or card cannot be deleted between the check and the save.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        if (await ValidateAsync(request, existing: null) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        var expense = valid.ToNewExpense(UserId, clock.GetUtcNow());
        db.Expenses.Add(expense);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        // The version is made by the database, so it is known only after saving.
        return CreatedAtAction(nameof(Get), new { id = expense.Id }, ToResponse(expense));
    }

    /// <summary>
    /// Changes an expense (US-EXP-03). The same rules as for a new expense apply, except that an archived category,
    /// account or card the expense already has may stay. The version read with the expense must be sent: a save made
    /// with an old version is a lost update and is refused with 409 (US-EXP-03/AC6).
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Change(Guid id, ExpenseRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        var expense = await db.Expenses.SingleOrDefaultAsync(e => e.Id == id && e.UserId == UserId);
        if (expense is null)
        {
            return NotFound();
        }

        if (request.Version is not { Length: > 0 })
        {
            AddError("version", ExpenseTextRules.RequiredMessage("Version"));
        }

        if (await ValidateAsync(request, expense) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        expense.Amount = valid.Amount;
        expense.Currency = valid.Currency;
        expense.Date = valid.Date;
        expense.CategoryId = valid.CategoryId;
        expense.AccountId = valid.AccountId;
        expense.CardId = valid.CardId;
        expense.PaymentMethod = valid.PaymentMethod;
        expense.Merchant = valid.Merchant;
        expense.Description = valid.Description;
        expense.Note = valid.Note;
        expense.SearchText = SearchPattern.BuildSearchText(valid.Merchant, valid.Description, valid.Note);

        // The save works only if the row still has the version the client read.
        db.Entry(expense).Property(e => e.Version).OriginalValue = request.Version!;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Changed by someone else, or deleted in the meantime.
            db.ChangeTracker.Clear();

            return await db.Expenses.AnyAsync(e => e.Id == id && e.UserId == UserId)
                ? Problem(detail: ChangedMessage, statusCode: StatusCodes.Status409Conflict)
                : NotFound();
        }

        await transaction.CommitAsync();

        return Ok(await WithLinksAsync(expense));
    }

    /// <summary>
    /// Deletes an expense (US-EXP-03/AC3, AC9). It does not check the version: an expense is one row, and the user
    /// confirmed the delete. A second delete of the same expense is 404, not an error.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        // The planned item that the expense paid is planned again (US-PLN-02/AC10), also in a past month. Only the
        // state and the link change, and first: the item must not point to a deleted expense.
        var item = await db.PlannedExpenses.SingleOrDefaultAsync(p => p.ExpenseId == id && p.UserId == UserId);
        if (item is not null)
        {
            item.State = PlannedState.Planned;
            item.ExpenseId = null;
            await db.SaveChangesAsync();
        }

        // The expense leaves its group first: the database does not do it, see GroupExpenseConfiguration. An
        // expense that is not the user's is not touched.
        await db.GroupExpenses
            .Where(m => m.ExpenseId == id && db.Expenses.Any(e => e.Id == id && e.UserId == UserId))
            .ExecuteDeleteAsync();

        var deleted = await db.Expenses.Where(e => e.Id == id && e.UserId == UserId).ExecuteDeleteAsync();
        if (deleted == 0)
        {
            return NotFound();
        }

        await transaction.CommitAsync();

        return NoContent();
    }

    internal static ExpenseResponse ToResponse(
        Expense e, LinkedPlanItem? plannedItem = null, ExpenseGroup? group = null) => new(
        e.Id,
        e.Amount,
        e.Currency,
        e.Date,
        e.CategoryId,
        e.PaymentMethod.ToString(),
        e.AccountId,
        e.CardId,
        e.Merchant,
        e.Description,
        e.Note,
        e.Version,
        plannedItem,
        group);

    /// <summary>Checks the filters and returns the chosen payment methods. Problems are added to the model state.</summary>
    private List<PaymentMethod> ValidateFilters(ExpenseFilterQuery query)
    {
        AddError("period", ExpenseListRules.ValidatePeriod(query.From, query.To));
        AddError("amount", ExpenseListRules.ValidateAmountRange(query.MinAmount, query.MaxAmount));
        AddError("search", ExpenseListRules.ValidateSearch(query.Search));
        if (query.Sort is not ("date" or "amount"))
        {
            AddError("sort", SortMessage);
        }

        if (query.Direction is not ("asc" or "desc"))
        {
            AddError("direction", DirectionMessage);
        }

        var methods = new List<PaymentMethod>();
        foreach (var text in query.PaymentMethods)
        {
            if (PaymentRules.TryParse(text, out var method))
            {
                methods.Add(method);
            }
            else
            {
                AddError("paymentMethod", PaymentRules.NotValidMessage);
            }
        }

        return methods;
    }

    /// <summary>The user's expenses that match the filters and the search.</summary>
    private IQueryable<Expense> Filtered(ExpenseFilterQuery query, List<PaymentMethod> methods)
    {
        var expenses = db.Expenses.Where(e => e.UserId == UserId);

        // The period is by local date: the date part of the stored local time, not the UTC date.
        if (query.From is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            expenses = expenses.Where(e => e.Date.Date >= start);
        }

        if (query.To is { } to)
        {
            var end = to.ToDateTime(TimeOnly.MinValue);
            expenses = expenses.Where(e => e.Date.Date <= end);
        }

        if (query.CategoryIds.Length > 0)
        {
            var categoryIds = query.CategoryIds;
            expenses = expenses.Where(e => categoryIds.Contains(e.CategoryId));
        }

        if (methods.Count > 0)
        {
            expenses = expenses.Where(e => methods.Contains(e.PaymentMethod));
        }

        if (query.AccountIds.Length > 0 || query.NoAccount)
        {
            var accountIds = query.AccountIds.Select(id => (Guid?)id).ToList();
            var noAccount = query.NoAccount;
            expenses = expenses.Where(e => accountIds.Contains(e.AccountId) || (noAccount && e.AccountId == null));
        }

        if (query.MinAmount is { } min)
        {
            expenses = expenses.Where(e => e.Amount >= min);
        }

        if (query.MaxAmount is { } max)
        {
            expenses = expenses.Where(e => e.Amount <= max);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.ToLikePattern(query.Search);
            expenses = expenses.Where(e => EF.Functions.Like(e.SearchText, pattern, SearchPattern.Escape.ToString()));
        }

        return expenses;
    }

    private static IOrderedQueryable<Expense> Ordered(IQueryable<Expense> expenses, ExpenseFilterQuery query)
    {
        var ascending = query.Direction == "asc";

        return (query.Sort, ascending) switch
        {
            ("amount", true) => expenses.OrderBy(e => e.Amount).ThenBy(e => e.Sequence),
            ("amount", false) => expenses.OrderByDescending(e => e.Amount).ThenByDescending(e => e.Sequence),
            (_, true) => expenses.OrderBy(e => e.Date).ThenBy(e => e.Sequence),
            _ => expenses.OrderByDescending(e => e.Date).ThenByDescending(e => e.Sequence),
        };
    }

    private Task<ValidExpense?> ValidateAsync(ExpenseRequest request, Expense? existing) =>
        ExpenseValidator.ValidateAsync(db, clock, UserId, request, existing, ModelState);

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private async Task<ExpenseResponse> WithLinksAsync(Expense expense)
    {
        var linked = await db.LinkedPlanItemsAsync(UserId, [expense.Id]);
        var groups = await db.ExpenseGroupsAsync(UserId, [expense.Id]);

        return ToResponse(expense, linked.GetValueOrDefault(expense.Id), groups.GetValueOrDefault(expense.Id));
    }
}
