using System.Globalization;

using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class PlannedItemRulesTests
{
    private static DateOnly Date(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);

    // TC-PLN-002 and TC-PLN-005, equivalence partitioning and boundary values.
    [Theory]
    [InlineData(null, 0, "Description is required.")]
    [InlineData("   ", 0, "Description is required.")]
    [InlineData("x", 1, null)]
    [InlineData("x", 100, null)]
    [InlineData("x", 101, "Description can have at most 100 characters.")]
    public void The_description_is_required_and_at_most_100_characters(string? text, int length, string? error)
    {
        var description = length > 0 ? new string(text![0], length) : text;

        Assert.Equal(error, PlannedItemRules.ValidateDescription(description));
    }

    // TC-PLN-003, boundary values: the first and the last day of the planned month.
    [Theory]
    [InlineData("2090-12-01", "2090-11-30", "The date must be in the planned month.")]
    [InlineData("2090-12-01", "2090-12-01", null)]
    [InlineData("2090-12-01", "2090-12-31", null)]
    [InlineData("2090-12-01", "2091-01-01", "The date must be in the planned month.")]
    [InlineData("2092-02-01", "2092-02-29", null)]
    [InlineData("2092-02-01", "2092-03-01", "The date must be in the planned month.")]
    // The same month of another year is another month.
    [InlineData("2090-12-01", "2091-12-15", "The date must be in the planned month.")]
    public void The_expected_date_is_in_the_planned_month(string month, string date, string? error)
    {
        var result = PlannedItemRules.ParseExpectedDate(date, Date(month));

        Assert.Equal(error, result.Error);
        Assert.Equal(error is null ? Date(date) : null, result.Date);
    }

    // TC-PLN-013, values that are not a date, also with a valid date of another format or with a time.
    [Theory]
    [InlineData("2090-02-29")]
    [InlineData("2090-12-25T10:00")]
    [InlineData("25.12.2090")]
    [InlineData("abc")]
    public void A_value_that_is_not_a_date_is_not_valid(string text)
    {
        var result = PlannedItemRules.ParseExpectedDate(text, Date("2090-12-01"));

        Assert.Equal("Date is not valid.", result.Error);
        Assert.Null(result.Date);
    }

    // TC-PLN-002: the date is optional.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void No_date_is_allowed(string? text)
    {
        var result = PlannedItemRules.ParseExpectedDate(text, Date("2090-12-01"));

        Assert.Null(result.Error);
        Assert.Null(result.Date);
    }

    // Without a valid month only the format can be checked.
    [Fact]
    public void Without_a_month_only_the_format_of_the_date_is_checked()
    {
        Assert.Null(PlannedItemRules.ParseExpectedDate("2090-12-25", null).Error);
        Assert.Equal("Date is not valid.", PlannedItemRules.ParseExpectedDate("abc", null).Error);
    }

    // TC-PLN-006, decision table: the payment table of docs/test-cases/07-planned-expenses.md.
    [Theory]
    [InlineData(null, null, false, true, null, false)]
    [InlineData(null, AccountType.Bank, false, true, "An account or a card needs a payment method.", false)]
    [InlineData(null, null, true, true, "An account or a card needs a payment method.", false)]
    [InlineData(PaymentMethod.Card, null, true, true, null, true)]
    [InlineData(PaymentMethod.Card, AccountType.Bank, true, false, "The card does not belong to the selected account.", false)]
    [InlineData(PaymentMethod.Cash, AccountType.Bank, false, true, "A cash expense cannot have an account or a card.", false)]
    [InlineData(PaymentMethod.BankTransfer, AccountType.Online, false, true, "A bank transfer must be from a bank account and cannot have a card.", false)]
    public void Account_and_card_follow_the_payment_method(
        PaymentMethod? method,
        AccountType? accountType,
        bool hasCard,
        bool cardBelongs,
        string? error,
        bool accountFromCard)
    {
        var check = PlannedItemRules.CheckPayment(method, accountType, hasCard, cardBelongs);

        Assert.Equal(error, check.Error);
        Assert.Equal(accountFromCard, check.AccountFromCard);
    }
}
