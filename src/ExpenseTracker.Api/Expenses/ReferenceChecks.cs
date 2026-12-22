using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Planned;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Expenses;

/// <summary>What a request points to, after the checks. The account can come from the card.</summary>
internal sealed record References(Category? Category, Account? Account, Card? Card);

/// <summary>Records a change may keep although they are archived now (US-EXP-03/AC5, US-PLN-05/AC13).</summary>
internal sealed record KeptReferences(Guid? CategoryId, Guid? AccountId, Guid? CardId);

/// <summary>
/// The checks of category, account and card, shared by expenses and planned items. A record of another user is
/// "not valid", like one that does not exist. Then the payment rules, then archived records.
/// </summary>
internal static class ReferenceChecks
{
    public static async Task<References> CheckAsync(
        AppDbContext db,
        string userId,
        Guid? categoryId,
        Guid? accountId,
        Guid? cardId,
        PaymentMethod? method,
        KeptReferences? kept,
        ModelStateDictionary modelState)
    {
        var category = categoryId is { } wantedCategory
            ? await db.Categories.SingleOrDefaultAsync(c => c.Id == wantedCategory && c.UserId == userId)
            : null;
        if (categoryId is null)
        {
            modelState.AddModelError("categoryId", ExpenseTextRules.RequiredMessage("Category"));
        }
        else if (category is null)
        {
            modelState.AddModelError("categoryId", ExpensesController.CategoryNotValidMessage);
        }

        var account = accountId is { } wantedAccount
            ? await db.Accounts.SingleOrDefaultAsync(a => a.Id == wantedAccount && a.UserId == userId)
            : null;
        if (accountId is not null && account is null)
        {
            modelState.AddModelError("accountId", ExpensesController.AccountNotValidMessage);
        }

        var card = cardId is { } wantedCard
            ? await db.Cards.SingleOrDefaultAsync(
                c => c.Id == wantedCard && db.Accounts.Any(a => a.Id == c.AccountId && a.UserId == userId))
            : null;
        if (cardId is not null && card is null)
        {
            modelState.AddModelError("cardId", ExpensesController.CardNotValidMessage);
        }

        // Payment rules (US-EXP-02). Only when the choices exist and are the user's own.
        if (!modelState.ContainsKey("accountId") && !modelState.ContainsKey("cardId")
            && !modelState.ContainsKey("paymentMethod"))
        {
            var check = PlannedItemRules.CheckPayment(
                method,
                account?.Type,
                card is not null,
                account is not null && card is not null && card.AccountId == account.Id);
            if (check.Error is not null)
            {
                modelState.AddModelError("paymentMethod", check.Error);
            }

            // A card without an account gives its account.
            if (check.AccountFromCard)
            {
                account = await db.Accounts.SingleAsync(a => a.Id == card!.AccountId);
            }
        }

        // Archived records cannot be newly chosen (US-EXP-01/AC23).
        if (category is { IsArchived: true } && category.Id != kept?.CategoryId)
        {
            modelState.AddModelError("categoryId", ExpenseTextRules.CategoryArchivedMessage);
        }

        if (account is { IsArchived: true } && account.Id != kept?.AccountId)
        {
            modelState.AddModelError("accountId", ExpenseTextRules.AccountArchivedMessage);
        }

        if (card is { IsArchived: true } && card.Id != kept?.CardId)
        {
            modelState.AddModelError("cardId", ExpenseTextRules.CardArchivedMessage);
        }

        return new References(category, account, card);
    }
}
