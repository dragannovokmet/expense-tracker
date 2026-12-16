using System.Security.Claims;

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

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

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
        if (await ValidateAsync(request) is not { } valid)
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

        // The version is made by the database, so it is known only after saving.
        return CreatedAtAction(nameof(Get), new { id = expense.Id }, ToResponse(expense));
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
    private async Task<ValidExpense?> ValidateAsync(ExpenseRequest request)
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
        if (category is { IsArchived: true })
        {
            AddError("categoryId", ExpenseTextRules.CategoryArchivedMessage);
        }

        if (account is { IsArchived: true })
        {
            AddError("accountId", ExpenseTextRules.AccountArchivedMessage);
        }

        if (card is { IsArchived: true })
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
