using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class PaymentRulesTests
{
    // Copied from US-EXP-02 and the notes of TC-EXP-031.
    private const string Cash = "A cash expense cannot have an account or a card.";
    private const string BankTransfer = "A bank transfer must be from a bank account and cannot have a card.";
    private const string CardMismatch = "The card does not belong to the selected account.";

    // Columns of the decision table in docs/test-cases/04-expenses.md.
    public enum Choice
    {
        NoAccount,
        BankAccount,
        OnlineAccount,
        CardOfTheAccount,
        CardOfAnotherAccount,
        CardWithoutAccount,
    }

    private static PaymentSelection Select(PaymentMethod method, Choice choice) => choice switch
    {
        Choice.NoAccount => new(method, null, false),
        Choice.BankAccount => new(method, AccountType.Bank, false),
        Choice.OnlineAccount => new(method, AccountType.Online, false),
        Choice.CardOfTheAccount => new(method, AccountType.Bank, true, true),
        Choice.CardOfAnotherAccount => new(method, AccountType.Bank, true, false),
        Choice.CardWithoutAccount => new(method, null, true),
        _ => throw new ArgumentOutOfRangeException(nameof(choice)),
    };

    // TC-EXP-031, decision table: every row. null = accepted.
    [Theory]
    // Cash: only "no account" is accepted.
    [InlineData(PaymentMethod.Cash, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.Cash, Choice.BankAccount, Cash)]
    [InlineData(PaymentMethod.Cash, Choice.OnlineAccount, Cash)]
    [InlineData(PaymentMethod.Cash, Choice.CardOfTheAccount, Cash)]
    [InlineData(PaymentMethod.Cash, Choice.CardOfAnotherAccount, Cash)]
    [InlineData(PaymentMethod.Cash, Choice.CardWithoutAccount, Cash)]
    // Card and mobile wallet: everything except a card of another account.
    [InlineData(PaymentMethod.Card, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.Card, Choice.BankAccount, null)]
    [InlineData(PaymentMethod.Card, Choice.OnlineAccount, null)]
    [InlineData(PaymentMethod.Card, Choice.CardOfTheAccount, null)]
    [InlineData(PaymentMethod.Card, Choice.CardOfAnotherAccount, CardMismatch)]
    [InlineData(PaymentMethod.Card, Choice.CardWithoutAccount, null)]
    [InlineData(PaymentMethod.MobileWallet, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.MobileWallet, Choice.BankAccount, null)]
    [InlineData(PaymentMethod.MobileWallet, Choice.OnlineAccount, null)]
    [InlineData(PaymentMethod.MobileWallet, Choice.CardOfTheAccount, null)]
    [InlineData(PaymentMethod.MobileWallet, Choice.CardOfAnotherAccount, CardMismatch)]
    [InlineData(PaymentMethod.MobileWallet, Choice.CardWithoutAccount, null)]
    // Online account (PayPal can pass the payment to a card): same as card.
    [InlineData(PaymentMethod.OnlineAccount, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.OnlineAccount, Choice.BankAccount, null)]
    [InlineData(PaymentMethod.OnlineAccount, Choice.OnlineAccount, null)]
    [InlineData(PaymentMethod.OnlineAccount, Choice.CardOfTheAccount, null)]
    [InlineData(PaymentMethod.OnlineAccount, Choice.CardOfAnotherAccount, CardMismatch)]
    [InlineData(PaymentMethod.OnlineAccount, Choice.CardWithoutAccount, null)]
    // Bank transfer: only none or a bank account, never a card.
    [InlineData(PaymentMethod.BankTransfer, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.BankTransfer, Choice.BankAccount, null)]
    [InlineData(PaymentMethod.BankTransfer, Choice.OnlineAccount, BankTransfer)]
    [InlineData(PaymentMethod.BankTransfer, Choice.CardOfTheAccount, BankTransfer)]
    [InlineData(PaymentMethod.BankTransfer, Choice.CardOfAnotherAccount, BankTransfer)]
    [InlineData(PaymentMethod.BankTransfer, Choice.CardWithoutAccount, BankTransfer)]
    // Other: same as card.
    [InlineData(PaymentMethod.Other, Choice.NoAccount, null)]
    [InlineData(PaymentMethod.Other, Choice.BankAccount, null)]
    [InlineData(PaymentMethod.Other, Choice.OnlineAccount, null)]
    [InlineData(PaymentMethod.Other, Choice.CardOfTheAccount, null)]
    [InlineData(PaymentMethod.Other, Choice.CardOfAnotherAccount, CardMismatch)]
    [InlineData(PaymentMethod.Other, Choice.CardWithoutAccount, null)]
    public void Decision_table_of_payment_method_account_and_card(PaymentMethod method, Choice choice, string? error)
    {
        Assert.Equal(error, PaymentRules.Check(Select(method, choice)).Error);
    }

    // TC-EXP-029: a card without an account gives its account; in no other accepted case.
    [Theory]
    [InlineData(PaymentMethod.Card, Choice.CardWithoutAccount, true)]
    [InlineData(PaymentMethod.Other, Choice.CardWithoutAccount, true)]
    [InlineData(PaymentMethod.Card, Choice.CardOfTheAccount, false)]
    [InlineData(PaymentMethod.Card, Choice.NoAccount, false)]
    [InlineData(PaymentMethod.Card, Choice.BankAccount, false)]
    public void The_account_is_taken_from_the_card_only_when_none_is_chosen(
        PaymentMethod method, Choice choice, bool fromCard)
    {
        Assert.Equal(fromCard, PaymentRules.Check(Select(method, choice)).AccountFromCard);
    }

    [Theory]
    [InlineData("Cash", PaymentMethod.Cash)]
    [InlineData("Card", PaymentMethod.Card)]
    [InlineData("MobileWallet", PaymentMethod.MobileWallet)]
    [InlineData("OnlineAccount", PaymentMethod.OnlineAccount)]
    [InlineData("BankTransfer", PaymentMethod.BankTransfer)]
    [InlineData("Other", PaymentMethod.Other)]
    [InlineData("cash", PaymentMethod.Cash)]
    public void A_known_payment_method_name_is_parsed(string text, PaymentMethod expected)
    {
        Assert.True(PaymentRules.TryParse(text, out var method));
        Assert.Equal(expected, method);
    }

    // TC-EXP-020: "Crypto" is not a method; a number is not a method either.
    [Theory]
    [InlineData("Crypto")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public void An_unknown_payment_method_is_not_parsed(string? text)
    {
        Assert.False(PaymentRules.TryParse(text, out _));
    }
}
