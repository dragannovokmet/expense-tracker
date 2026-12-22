using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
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

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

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

        var ascending = query.Direction == "asc";
        var ordered = (query.Sort, ascending) switch
        {
            ("amount", true) => expenses.OrderBy(e => e.Amount).ThenBy(e => e.Sequence),
            ("amount", false) => expenses.OrderByDescending(e => e.Amount).ThenByDescending(e => e.Sequence),
            (_, true) => expenses.OrderBy(e => e.Date).ThenBy(e => e.Sequence),
            _ => expenses.OrderByDescending(e => e.Date).ThenByDescending(e => e.Sequence),
        };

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

        return Ok(new ExpenseListResponse(items.Select(ToResponse).ToList(), totalCount, query.Page, query.PageSize, totals));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id)
    {
        var expense = await db.Expenses.SingleOrDefaultAsync(e => e.Id == id && e.UserId == UserId);

        return expense is null ? NotFound() : Ok(ToResponse(expense));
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

        var expense = new Expense
        {
            UserId = UserId,
            Amount = valid.Amount,
            Currency = valid.Currency,
            Date = valid.Date,
            CategoryId = valid.CategoryId,
            AccountId = valid.AccountId,
            CardId = valid.CardId,
            PaymentMethod = valid.PaymentMethod,
            Merchant = valid.Merchant,
            Description = valid.Description,
            Note = valid.Note,
            SearchText = SearchPattern.BuildSearchText(valid.Merchant, valid.Description, valid.Note),
            CreatedAt = clock.GetUtcNow(),
        };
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

        return Ok(ToResponse(expense));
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
        var deleted = await db.Expenses.Where(e => e.Id == id && e.UserId == UserId).ExecuteDeleteAsync();

        return deleted == 0 ? NotFound() : NoContent();
    }

    internal static ExpenseResponse ToResponse(Expense e) => new(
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
        e.Version);

    /// <summary>
    /// Adds every problem to the model state under the name of its field. Returns <c>null</c> when something is wrong.
    /// The order: required fields and formats first, then the records the request points to, then the payment rules,
    /// then archived records. A record of another user is "not valid", like one that does not exist.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="existing">The expense that is changed, or <c>null</c> for a new one. An archived category, account
    /// or card that the expense already has is not an error (US-EXP-03/AC5, AC8).</param>
    private async Task<ValidExpense?> ValidateAsync(ExpenseRequest request, Expense? existing)
    {
        // Amount
        decimal amount = default;
        if (request.Amount is null)
        {
            AddError("amount", ExpenseTextRules.RequiredMessage("Amount"));
        }
        else
        {
            amount = request.Amount.Value;
            AddError("amount", AmountRules.Validate(amount));
        }

        // Currency
        if (string.IsNullOrWhiteSpace(request.Currency))
        {
            AddError("currency", ExpenseTextRules.RequiredMessage("Currency"));
        }
        else
        {
            AddError("currency", AccountRules.ValidateCurrency(request.Currency));
        }

        // Date
        var date = ExpenseDateRules.Parse(request.Date, clock);
        AddError("date", date.Error);

        // Payment method
        PaymentMethod method = default;
        if (string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            AddError("paymentMethod", ExpenseTextRules.RequiredMessage("Payment method"));
        }
        else if (!PaymentRules.TryParse(request.PaymentMethod, out method))
        {
            AddError("paymentMethod", PaymentRules.NotValidMessage);
        }

        // Texts
        AddError("merchant", ExpenseTextRules.ValidateMerchant(request.Merchant));
        AddError("description", ExpenseTextRules.ValidateDescription(request.Description));
        AddError("note", ExpenseTextRules.ValidateNote(request.Note));

        // Category, account and card must be the user's own.
        var category = request.CategoryId is { } categoryId
            ? await db.Categories.SingleOrDefaultAsync(c => c.Id == categoryId && c.UserId == UserId)
            : null;
        if (request.CategoryId is null)
        {
            AddError("categoryId", ExpenseTextRules.RequiredMessage("Category"));
        }
        else if (category is null)
        {
            AddError("categoryId", CategoryNotValidMessage);
        }

        var account = request.AccountId is { } accountId
            ? await db.Accounts.SingleOrDefaultAsync(a => a.Id == accountId && a.UserId == UserId)
            : null;
        if (request.AccountId is not null && account is null)
        {
            AddError("accountId", AccountNotValidMessage);
        }

        var card = request.CardId is { } cardId
            ? await db.Cards.SingleOrDefaultAsync(
                c => c.Id == cardId && db.Accounts.Any(a => a.Id == c.AccountId && a.UserId == UserId))
            : null;
        if (request.CardId is not null && card is null)
        {
            AddError("cardId", CardNotValidMessage);
        }

        // Payment rules (US-EXP-02). Only when the choices exist and are the user's own.
        var references = ModelState.ContainsKey("accountId") || ModelState.ContainsKey("cardId")
            || ModelState.ContainsKey("paymentMethod");
        if (!references)
        {
            var check = PaymentRules.Check(new PaymentSelection(
                method,
                account?.Type,
                card is not null,
                account is not null && card is not null && card.AccountId == account.Id));
            AddError("paymentMethod", check.Error);

            // A card without an account gives its account.
            if (check.AccountFromCard)
            {
                account = await db.Accounts.SingleAsync(a => a.Id == card!.AccountId);
            }
        }

        // Archived records cannot be used for a new expense (US-EXP-01/AC23).
        if (category is { IsArchived: true } && category.Id != existing?.CategoryId)
        {
            AddError("categoryId", ExpenseTextRules.CategoryArchivedMessage);
        }

        if (account is { IsArchived: true } && account.Id != existing?.AccountId)
        {
            AddError("accountId", ExpenseTextRules.AccountArchivedMessage);
        }

        if (card is { IsArchived: true } && card.Id != existing?.CardId)
        {
            AddError("cardId", ExpenseTextRules.CardArchivedMessage);
        }

        return ModelState.IsValid
            ? new ValidExpense(
                amount,
                request.Currency!,
                date.Date!.Value,
                category!.Id,
                account?.Id,
                card?.Id,
                method,
                ExpenseTextRules.Clean(request.Merchant),
                ExpenseTextRules.Clean(request.Description),
                ExpenseTextRules.Clean(request.Note))
            : null;
    }

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private sealed record ValidExpense(
        decimal Amount,
        string Currency,
        DateTimeOffset Date,
        Guid CategoryId,
        Guid? AccountId,
        Guid? CardId,
        PaymentMethod PaymentMethod,
        string Merchant,
        string Description,
        string Note);
}
