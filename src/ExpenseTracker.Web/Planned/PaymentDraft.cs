using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.Web.Planned;

/// <summary>What the expense form starts with when a planned item is paid.</summary>
public static class PaymentDraft
{
    // Longer than the messages of the API: they also say what to do (US-PLN-02/AC13, AC14).
    private const string ChooseAnother = " Choose another one.";
    private const string ChooseAnotherOrNone = " Choose another one or leave it empty.";

    public static ExpenseDraft Of(PlannedItem item)
    {
        var hints = new Dictionary<string, string>();

        if (item.CategoryArchived)
        {
            hints["categoryId"] = ExpenseTextRules.CategoryArchivedMessage + ChooseAnother;
        }

        // Without its account the card goes too, and one message is enough (US-PLN-02/AC14).
        if (item.AccountArchived)
        {
            hints["accountId"] = ExpenseTextRules.AccountArchivedMessage + ChooseAnotherOrNone;
        }
        else if (item.CardArchived)
        {
            hints["cardId"] = ExpenseTextRules.CardArchivedMessage + ChooseAnotherOrNone;
        }

        return new ExpenseDraft(
            item.Amount,
            item.Currency,
            item.CategoryArchived ? null : item.CategoryId,
            // As on the new expense form (US-PLN-02/AC15).
            item.PaymentMethod ?? nameof(PaymentMethod.Card),
            item.AccountArchived ? null : item.AccountId,
            item.AccountArchived || item.CardArchived ? null : item.CardId,
            item.Description,
            item.Note,
            hints);
    }
}
