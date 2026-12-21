using System.Globalization;

using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;

namespace ExpenseTracker.Core.Planned;

/// <summary>
/// The fields of a planned item that differ from an expense (US-PLN-01). Everything else follows the rules of an
/// expense: <see cref="AmountRules"/>, <see cref="ExpenseTextRules"/> (note) and <see cref="PaymentRules"/>.
/// </summary>
public static class PlannedItemRules
{
    public const string DateNotInMonthMessage = "The date must be in the planned month.";
    public const string NeedsPaymentMethodMessage = "An account or a card needs a payment method.";

    /// <summary>
    /// Required, unlike on an expense: an item without a merchant or a date could not be recognized in the list.
    /// </summary>
    public static string? ValidateDescription(string? description) =>
        ExpenseTextRules.Clean(description).Length == 0
            ? ExpenseTextRules.RequiredMessage("Description")
            : ExpenseTextRules.ValidateDescription(description);

    /// <summary>
    /// The optional expected date, written as <c>2026-12-25</c>, without a time of day (US-PLN-01/AC4, AC13).
    /// </summary>
    /// <param name="text">The date of the request; empty means no date.</param>
    /// <param name="month">
    /// The planned month, or <c>null</c> when the month of the request is not valid: then only the format of the date
    /// is checked, so both problems are reported at once.
    /// </param>
    public static ExpectedDateResult ParseExpectedDate(string? text, DateOnly? month)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new(null, null);
        }

        if (!DateOnly.TryParseExact(
                text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return new(null, ExpenseDateRules.NotValidMessage);
        }

        return month is { } planned && MonthRules.Of(date) != MonthRules.Of(planned)
            ? new(null, DateNotInMonthMessage)
            : new(date, null);
    }

    /// <summary>
    /// The payment method is optional here. Without it there can be no account and no card, because the rules depend
    /// on the method (US-PLN-01/AC11). With it, the rules of an expense apply.
    /// </summary>
    public static PaymentCheck CheckPayment(
        PaymentMethod? method, AccountType? accountType, bool hasCard, bool cardBelongsToAccount = true)
    {
        if (method is { } chosen)
        {
            return PaymentRules.Check(new PaymentSelection(chosen, accountType, hasCard, cardBelongsToAccount));
        }

        return new(accountType is not null || hasCard ? NeedsPaymentMethodMessage : null, false);
    }
}

/// <summary>The date (<c>null</c> when there is none), or the message why the text is not allowed.</summary>
public sealed record ExpectedDateResult(DateOnly? Date, string? Error);
