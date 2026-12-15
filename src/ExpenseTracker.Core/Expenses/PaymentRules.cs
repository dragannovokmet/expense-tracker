using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.Core.Expenses;

public enum PaymentMethod
{
    Cash,
    Card,
    MobileWallet,
    OnlineAccount,
    BankTransfer,
    Other,
}

/// <summary>What the user chose for an expense, reduced to what the rules need.</summary>
/// <param name="Method">How the expense was paid.</param>
/// <param name="AccountType">The type of the chosen account; <c>null</c> when no account is chosen.</param>
/// <param name="HasCard">A card is chosen.</param>
/// <param name="CardBelongsToAccount">
/// The chosen card belongs to the chosen account. Only used when both are chosen.
/// </param>
public sealed record PaymentSelection(
    PaymentMethod Method,
    AccountType? AccountType,
    bool HasCard,
    bool CardBelongsToAccount = true);

/// <summary>The outcome of the payment rules.</summary>
/// <param name="Error">The message why the choice is not allowed, or <c>null</c>.</param>
/// <param name="AccountFromCard">A card is chosen without an account: the account is the card's account.</param>
public sealed record PaymentCheck(string? Error, bool AccountFromCard);

/// <summary>
/// Which combinations of payment method, account and card are allowed (US-EXP-02, decision table of
/// TC-EXP-031). The method decides first, then the card must belong to the account.
/// </summary>
public static class PaymentRules
{
    public const string NotValidMessage = "Payment method is not valid.";
    public const string CashMessage = "A cash expense cannot have an account or a card.";
    public const string BankTransferMessage =
        "A bank transfer must be from a bank account and cannot have a card.";
    public const string CardMismatchMessage = "The card does not belong to the selected account.";

    private static readonly Dictionary<string, PaymentMethod> Methods =
        Enum.GetValues<PaymentMethod>().ToDictionary(m => m.ToString(), m => m, StringComparer.OrdinalIgnoreCase);

    /// <summary>The name of a method as the API receives it. A number is never a method.</summary>
    public static bool TryParse(string? text, out PaymentMethod method)
    {
        method = default;
        return text is not null && Methods.TryGetValue(text.Trim(), out method);
    }

    public static PaymentCheck Check(PaymentSelection selection)
    {
        var hasAccount = selection.AccountType is not null;

        switch (selection.Method)
        {
            case PaymentMethod.Cash when hasAccount || selection.HasCard:
                return new(CashMessage, false);

            case PaymentMethod.BankTransfer when selection.AccountType == AccountType.Online || selection.HasCard:
                return new(BankTransferMessage, false);
        }

        if (hasAccount && selection.HasCard && !selection.CardBelongsToAccount)
        {
            return new(CardMismatchMessage, false);
        }

        return new(null, selection.HasCard && !hasAccount);
    }
}
