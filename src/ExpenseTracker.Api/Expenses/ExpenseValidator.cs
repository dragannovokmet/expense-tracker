using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ExpenseTracker.Api.Expenses;

/// <summary>A request that passed every rule of an expense.</summary>
internal sealed record ValidExpense(
    decimal Amount,
    string Currency,
    DateTimeOffset Date,
    Guid CategoryId,
    Guid? AccountId,
    Guid? CardId,
    PaymentMethod PaymentMethod,
    string Merchant,
    string Description,
    string Note)
{
    public Expense ToNewExpense(string userId, DateTimeOffset createdAt) => new()
    {
        UserId = userId,
        Amount = Amount,
        Currency = Currency,
        Date = Date,
        CategoryId = CategoryId,
        AccountId = AccountId,
        CardId = CardId,
        PaymentMethod = PaymentMethod,
        Merchant = Merchant,
        Description = Description,
        Note = Note,
        SearchText = SearchPattern.BuildSearchText(Merchant, Description, Note),
        CreatedAt = createdAt,
    };
}

/// <summary>
/// The rules of an expense (US-EXP-01, US-EXP-02). A new expense, a changed one and the payment of a planned item
/// (US-PLN-02) are all checked here.
/// </summary>
internal static class ExpenseValidator
{
    /// <summary>
    /// Adds every problem to the model state under the name of its field. Returns <c>null</c> when something is wrong.
    /// The order: required fields and formats first, then the records the request points to, then the payment rules,
    /// then archived records.
    /// </summary>
    /// <param name="existing">The expense that is changed, or <c>null</c> for a new one. An archived category, account
    /// or card that the expense already has is not an error (US-EXP-03/AC5, AC8).</param>
    public static async Task<ValidExpense?> ValidateAsync(
        AppDbContext db,
        TimeProvider clock,
        string userId,
        ExpenseRequest request,
        Expense? existing,
        ModelStateDictionary modelState)
    {
        void AddError(string field, string? message)
        {
            if (message is not null)
            {
                modelState.AddModelError(field, message);
            }
        }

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

        var references = await ReferenceChecks.CheckAsync(
            db,
            userId,
            request.CategoryId,
            request.AccountId,
            request.CardId,
            method,
            existing is null ? null : new KeptReferences(existing.CategoryId, existing.AccountId, existing.CardId),
            modelState);

        return modelState.IsValid
            ? new ValidExpense(
                amount,
                request.Currency!,
                date.Date!.Value,
                references.Category!.Id,
                references.Account?.Id,
                references.Card?.Id,
                method,
                ExpenseTextRules.Clean(request.Merchant),
                ExpenseTextRules.Clean(request.Description),
                ExpenseTextRules.Clean(request.Note))
            : null;
    }
}
