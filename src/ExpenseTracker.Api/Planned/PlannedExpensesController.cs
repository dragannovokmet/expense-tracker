using System.Globalization;
using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Api.Expenses;
using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Budgets;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;
using ExpenseTracker.Core.Planned;
using ExpenseTracker.Infrastructure.Persistence;
using ExpenseTracker.Infrastructure.Planned;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Planned;

/// <summary>
/// The plan of the signed-in user (US-PLN-01 to US-PLN-05). Whether a month is past, current or future is decided
/// here with the server's clock, never by the client. Every write takes the lock of the user's data first
/// (<see cref="CategoryLock.LockUserDataAsync"/>), so the state it checks cannot change before it is saved. The two
/// reads take it too: they read several tables, and what an item points to must not be deleted in between.
/// </summary>
[ApiController]
[Route("api/planned-expenses")]
public sealed class PlannedExpensesController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    public const string ChangedMessage = "This item was changed in the meantime. Reload it.";
    public const string MonthChangedMessage = "Month cannot be changed.";
    public const string NothingChosenMessage = "Choose at least one item.";
    public const string ItemNotValidMessage = "Item is not valid.";

    private const string MonthFormat = "yyyy-MM";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary><c>GET /api/planned-expenses?month=2026-12</c>: the items, the sums and the budget comparison.</summary>
    [HttpGet]
    [ProducesResponseType<PlanResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] string? month)
    {
        var parsed = MonthRules.Parse(month);
        AddError("month", parsed.Error);
        if (parsed.Month is not { } shown)
        {
            return ValidationProblem(ModelState);
        }

        // Only reads, so the transaction is never committed: it is there to hold the lock.
        await using var transaction = await LockAsync();

        var items = await db.PlannedExpenses
            .Where(p => p.UserId == UserId && p.Month == shown)
            .OrderBy(p => p.ExpectedDate == null).ThenBy(p => p.ExpectedDate).ThenBy(p => p.Sequence)
            .ToListAsync();
        var responses = await ResponsesAsync(items);

        var lines = responses.Select(r => ToLine(r)).ToList();
        var changes = await db.Budgets
            .Where(b => b.UserId == UserId)
            .Select(b => new BudgetChange(b.CategoryId, b.Month, b.Amount))
            .ToListAsync();
        var categories = await db.Categories.Where(c => c.UserId == UserId).ToListAsync();
        var check = PlanBudgetCheck.Check(
            lines,
            BudgetTimeline.AmountFor(changes, null, shown),
            categories.Select(c => new PlanCategory(c.Id, c.Name, BudgetTimeline.AmountFor(changes, c.Id, shown)))
                .ToList());

        return Ok(new PlanResponse(
            Text(shown),
            KindOf(shown),
            MonthRules.Next(shown) is { } next ? KindOf(next) : null,
            responses,
            PlanSums.Of(lines).Select(t => new PlanTotalResponse(t.Currency, t.Planned, t.Paid, t.StillToPay)).ToList(),
            check.Warnings
                .Select(w => new PlanWarningResponse(w.CategoryId, w.Planned, w.Budget, w.Message))
                .ToList(),
            check.NotCompared.Select(a => new PlanAmountResponse(a.Currency, a.Amount)).ToList()));
    }

    /// <summary>
    /// <c>GET /api/planned-expenses/{id}</c>: one item and the kind of its month, for the pages that change or pay it.
    /// An item of another user is not found.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<PlannedItemDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOne(Guid id)
    {
        await using var transaction = await LockAsync();

        var item = await FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        return Ok(new PlannedItemDetailsResponse(KindOf(item.Month), (await ResponsesAsync([item]))[0]));
    }

    /// <summary>Adds an item (US-PLN-01). Every problem of the request is reported, under the name of its field.</summary>
    [HttpPost]
    [ProducesResponseType<PlannedItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(PlannedRequest request)
    {
        await using var transaction = await LockAsync();

        var month = MonthRules.Parse(request.Month);
        AddError("month", month.Error);

        // Before the values: a closed month is closed for any request (US-PLN-05/AC3).
        if (month.Month is { } shown && PlanOperationRules.Add(MonthKinds.Of(shown, clock)) is { } closed)
        {
            return Conflicting(closed);
        }

        if (await ValidateAsync(request, month.Month, existing: null) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        var item = new PlannedExpense
        {
            UserId = UserId,
            Month = month.Month!.Value,
            ExpectedDate = valid.ExpectedDate,
            Amount = valid.Amount,
            Currency = valid.Currency,
            CategoryId = valid.CategoryId,
            PaymentMethod = valid.PaymentMethod,
            AccountId = valid.AccountId,
            CardId = valid.CardId,
            Description = valid.Description,
            Note = valid.Note,
        };
        db.PlannedExpenses.Add(item);
        await db.SaveChangesAsync();
        var response = (await ResponsesAsync([item]))[0];
        await transaction.CommitAsync();

        return StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>
    /// Changes an item (US-PLN-05). In a past month only the note can change. The version read with the item must be
    /// sent; paying and skipping change it too.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<PlannedItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Change(Guid id, PlannedRequest request)
    {
        await using var transaction = await LockAsync();

        var item = await FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        // The month is checked before the values, so an invalid amount in a past month is also "closed".
        var kind = MonthKinds.Of(item.Month, clock);
        if (PlanOperationRules.Change(kind, OnlyTheNoteChanged(item, request)) is { } closed)
        {
            return Conflicting(closed);
        }

        if (request.Version is not { Length: > 0 })
        {
            AddError("version", ExpenseTextRules.RequiredMessage("Version"));
        }

        var month = MonthRules.Parse(request.Month);
        AddError("month", month.Error);
        if (month.Month is { } sent && sent != item.Month)
        {
            AddError("month", MonthChangedMessage);
        }

        if (await ValidateAsync(request, item.Month, item) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        // Compared here and not only by the database: a save that changes nothing sends no update to it.
        if (!request.Version!.AsSpan().SequenceEqual(item.Version))
        {
            return Conflicting(ChangedMessage);
        }

        item.ExpectedDate = valid.ExpectedDate;
        item.Amount = valid.Amount;
        item.Currency = valid.Currency;
        item.CategoryId = valid.CategoryId;
        item.PaymentMethod = valid.PaymentMethod;
        item.AccountId = valid.AccountId;
        item.CardId = valid.CardId;
        item.Description = valid.Description;
        item.Note = valid.Note;
        await db.SaveChangesAsync();
        var response = (await ResponsesAsync([item]))[0];
        await transaction.CommitAsync();

        return Ok(response);
    }

    /// <summary>Deletes one item. The expense of a paid item stays (US-PLN-05/AC4 to AC7).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await using var transaction = await LockAsync();

        var item = await FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        if (PlanOperationRules.Delete(MonthKinds.Of(item.Month, clock), item.State) is { } refused)
        {
            return Conflicting(refused);
        }

        db.PlannedExpenses.Remove(item);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>
    /// Deletes all items of a future month (US-PLN-05/AC8). The body says which items the user was asked about; an item
    /// that is not among them refuses the delete (AC19), also when there is no body. A month without items is 204 too.
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteMonth(
        [FromQuery] string? month,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DeleteMonthRequest? request)
    {
        var parsed = MonthRules.Parse(month);
        AddError("month", parsed.Error);
        if (parsed.Month is not { } shown)
        {
            return ValidationProblem(ModelState);
        }

        await using var transaction = await LockAsync();
        if ((PlanOperationRules.DeleteAll(MonthKinds.Of(shown, clock))
            ?? await DeleteItemsAsync(shown, request?.ItemIds)) is { } refused)
        {
            return Conflicting(refused);
        }

        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>
    /// Pays an item with a new expense (US-PLN-02). The body is that of a new expense and follows its rules; the
    /// planned amount does not change. The expense and the new state are saved together or not at all.
    /// </summary>
    [HttpPost("{id:guid}/pay")]
    [ProducesResponseType<ExpenseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pay(Guid id, ExpenseRequest request)
    {
        await using var transaction = await LockAsync();

        var item = await FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var transition = PlanOperationRules.Pay(item.State);
        if (transition.Error is not null)
        {
            return Conflicting(transition.Error);
        }

        var valid = await ExpenseValidator.ValidateAsync(db, clock, UserId, request, existing: null, ModelState);
        if (valid is null)
        {
            return ValidationProblem(ModelState);
        }

        var expense = valid.ToNewExpense(UserId, clock.GetUtcNow());
        db.Expenses.Add(expense);
        item.State = transition.State;
        item.ExpenseId = expense.Id;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        var month = Text(item.Month);

        return Created(
            $"/api/expenses/{expense.Id}",
            ExpensesController.ToResponse(expense, new LinkedPlanItem(item.Id, item.Description, month)));
    }

    /// <summary>Skips an item. Skipping a skipped item changes nothing (US-PLN-02/AC4, AC16).</summary>
    [HttpPost("{id:guid}/skip")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Skip(Guid id) => MoveAsync(id, PlanOperationRules.Skip);

    /// <summary>A skipped item is planned again (US-PLN-02/AC5, AC16).</summary>
    [HttpPost("{id:guid}/undo-skip")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> UndoSkip(Guid id) => MoveAsync(id, PlanOperationRules.UndoSkip);

    /// <summary>
    /// Copies chosen items to the next month, as planned items without a link (US-PLN-04). A month that has a plan is
    /// not changed unless <c>replace</c> is set, and then only a future one.
    /// </summary>
    [HttpPost("copy")]
    [ProducesResponseType<List<PlannedItemResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Copy(CopyRequest request)
    {
        await using var transaction = await LockAsync();

        var month = MonthRules.Parse(request.Month);
        AddError("month", month.Error);
        var target = month.Month is { } source ? MonthRules.Next(source) : null;
        if (month.Month is not null && target is null)
        {
            // December 2100 has no next month.
            AddError("month", MonthRules.NotValidMessage);
        }

        var ids = request.ItemIds?.Distinct().ToList() ?? [];
        List<PlannedExpense> chosen = [];
        if (ids.Count == 0)
        {
            AddError("itemIds", NothingChosenMessage);
        }
        else if (month.Month is { } from)
        {
            chosen = await db.PlannedExpenses
                .Where(p => p.UserId == UserId && p.Month == from && ids.Contains(p.Id))
                .OrderBy(p => p.Sequence)
                .ToListAsync();
            if (chosen.Count != ids.Count)
            {
                AddError("itemIds", ItemNotValidMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var to = target!.Value;
        var hasItems = await db.PlannedExpenses.AnyAsync(p => p.UserId == UserId && p.Month == to);
        if (PlanOperationRules.Copy(MonthKinds.Of(to, clock), to, hasItems, request.Replace) is { } refused)
        {
            return Conflicting(refused);
        }

        if (request.Replace && await DeleteItemsAsync(to, request.ReplaceIds) is { } notConfirmed)
        {
            return Conflicting(notConfirmed);
        }

        var copies = new List<PlannedExpense>();
        foreach (var item in chosen)
        {
            var copy = new PlannedExpense
            {
                UserId = UserId,
                Month = to,
                ExpectedDate = CopyDateRules.ToNextMonth(item.ExpectedDate),
                Amount = item.Amount,
                Currency = item.Currency,
                CategoryId = item.CategoryId,
                PaymentMethod = item.PaymentMethod,
                AccountId = item.AccountId,
                CardId = item.CardId,
                Description = item.Description,
                Note = item.Note,
            };
            db.PlannedExpenses.Add(copy);
            // One at a time: the order of the copies follows the order in which the database numbers them.
            await db.SaveChangesAsync();
            copies.Add(copy);
        }

        var responses = await ResponsesAsync(copies);
        await transaction.CommitAsync();

        return StatusCode(StatusCodes.Status201Created, responses);
    }

    /// <summary>
    /// Deletes the items of the month, or returns the message of the refusal and deletes nothing. The caller holds the
    /// lock of the user's data and commits.
    /// </summary>
    private async Task<string?> DeleteItemsAsync(DateOnly month, IReadOnlyCollection<Guid>? confirmed)
    {
        var items = db.PlannedExpenses.Where(p => p.UserId == UserId && p.Month == month);
        var existing = await items.Select(p => p.Id).ToListAsync();
        if (PlanOperationRules.DeleteConfirmed(month, existing, confirmed ?? []) is { } refused)
        {
            return refused;
        }

        // ExecuteDelete does not look at the version of the items. That is safe only because of the lock: no other
        // write of the plan can happen until the commit. No delete takes the version from the client (US-PLN-05 notes).
        await items.ExecuteDeleteAsync();

        return null;
    }

    private async Task<IActionResult> MoveAsync(Guid id, Func<PlannedState, PlanTransition> move)
    {
        await using var transaction = await LockAsync();

        var item = await FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var transition = move(item.State);
        if (transition.Error is not null)
        {
            return Conflicting(transition.Error);
        }

        item.State = transition.State;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> LockAsync()
    {
        var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        return transaction;
    }

    private Task<PlannedExpense?> FindAsync(Guid id) =>
        db.PlannedExpenses.SingleOrDefaultAsync(p => p.Id == id && p.UserId == UserId);

    /// <summary>Whether a past month would accept the request: every field except the note is as stored.</summary>
    private static bool OnlyTheNoteChanged(PlannedExpense item, PlannedRequest request)
    {
        var date = PlannedItemRules.ParseExpectedDate(request.ExpectedDate, month: null);
        var method = PaymentRules.TryParse(request.PaymentMethod, out var parsed) ? parsed : (PaymentMethod?)null;

        // A card without an account means the card's account, as everywhere else.
        var sameAccount = request.AccountId == item.AccountId
            || (request.AccountId is null && request.CardId is not null && request.CardId == item.CardId);

        return MonthRules.Parse(request.Month).Month == item.Month
            && date.Error is null
            && date.Date == item.ExpectedDate
            && request.Amount == item.Amount
            && request.Currency == item.Currency
            && request.CategoryId == item.CategoryId
            && method == item.PaymentMethod
            && (method is not null || string.IsNullOrWhiteSpace(request.PaymentMethod))
            && sameAccount
            && request.CardId == item.CardId
            && ExpenseTextRules.Clean(request.Description) == item.Description;
    }

    /// <summary>
    /// The rules of an item: those of an expense for amount, currency, texts and payment, plus its own. Returns
    /// <c>null</c> when something is wrong.
    /// </summary>
    private async Task<ValidItem?> ValidateAsync(PlannedRequest request, DateOnly? month, PlannedExpense? existing)
    {
        var date = PlannedItemRules.ParseExpectedDate(request.ExpectedDate, month);
        AddError("expectedDate", date.Error);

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

        AddError("currency", string.IsNullOrWhiteSpace(request.Currency)
            ? ExpenseTextRules.RequiredMessage("Currency")
            : AccountRules.ValidateCurrency(request.Currency));
        AddError("description", PlannedItemRules.ValidateDescription(request.Description));
        AddError("note", ExpenseTextRules.ValidateNote(request.Note));

        PaymentMethod? method = null;
        if (!string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            if (PaymentRules.TryParse(request.PaymentMethod, out var parsed))
            {
                method = parsed;
            }
            else
            {
                AddError("paymentMethod", PaymentRules.NotValidMessage);
            }
        }

        var references = await ReferenceChecks.CheckAsync(
            db,
            UserId,
            request.CategoryId,
            request.AccountId,
            request.CardId,
            method,
            existing is null ? null : new KeptReferences(existing.CategoryId, existing.AccountId, existing.CardId),
            ModelState);

        return ModelState.IsValid
            ? new ValidItem(
                date.Date,
                decimal.Round(amount, 2),
                request.Currency!,
                references.Category!.Id,
                method,
                references.Account?.Id,
                references.Card?.Id,
                ExpenseTextRules.Clean(request.Description),
                ExpenseTextRules.Clean(request.Note))
            : null;
    }

    /// <summary>The items with their expenses and the archived marks, in the given order.</summary>
    private async Task<List<PlannedItemResponse>> ResponsesAsync(IReadOnlyList<PlannedExpense> items)
    {
        var expenseIds = items.Where(p => p.ExpenseId != null).Select(p => p.ExpenseId!.Value).ToList();
        var paid = await db.Expenses
            .Where(e => e.UserId == UserId && expenseIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => new { e.Amount, e.Currency });

        var archivedCategories = await db.Categories
            .Where(c => c.UserId == UserId && c.IsArchived).Select(c => c.Id).ToListAsync();
        var archivedAccounts = await db.Accounts
            .Where(a => a.UserId == UserId && a.IsArchived).Select(a => a.Id).ToListAsync();
        var cardIds = items.Where(p => p.CardId != null).Select(p => p.CardId!.Value).ToList();
        var cards = await db.Cards
            .Where(c => cardIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => new { c.Name, c.Last4, c.IsArchived });

        return items.Select(p =>
        {
            var expense = p.ExpenseId is { } expenseId ? paid[expenseId] : null;
            var card = p.CardId is { } cardId ? cards[cardId] : null;
            var response = new PlannedItemResponse(
                p.Id,
                Text(p.Month),
                p.ExpectedDate,
                p.Amount,
                p.Currency,
                p.CategoryId,
                p.PaymentMethod?.ToString(),
                p.AccountId,
                p.CardId,
                card?.Name,
                card?.Last4,
                p.Description,
                p.Note,
                p.State.ToString(),
                p.Version,
                p.ExpenseId,
                expense?.Amount,
                expense?.Currency,
                Difference: null,
                archivedCategories.Contains(p.CategoryId),
                p.AccountId is { } accountId && archivedAccounts.Contains(accountId),
                card is { IsArchived: true });

            return response with { Difference = PlanSums.Difference(ToLine(response)) };
        }).ToList();
    }

    private string KindOf(DateOnly month) => MonthKinds.Of(month, clock).ToString().ToLowerInvariant();

    private static PlanLine ToLine(PlannedItemResponse item) => new(
        item.CategoryId,
        item.Amount,
        item.Currency,
        Enum.Parse<PlannedState>(item.State),
        item.PaidAmount,
        item.PaidCurrency);

    private ObjectResult Conflicting(string detail) =>
        Problem(detail: detail, statusCode: StatusCodes.Status409Conflict);

    private static string Text(DateOnly month) => month.ToString(MonthFormat, CultureInfo.InvariantCulture);

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private sealed record ValidItem(
        DateOnly? ExpectedDate,
        decimal Amount,
        string Currency,
        Guid CategoryId,
        PaymentMethod? PaymentMethod,
        Guid? AccountId,
        Guid? CardId,
        string Description,
        string Note);
}
