using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Accounts;

public enum CardType
{
    Debit,
    Credit,
    Charge,
    Prepaid,
}

/// <summary>Rules for cards (US-ACC-03/AC2, AC3, AC9).</summary>
public static class CardRules
{
    public const int NameMaxLength = 50;

    public const string NameRequiredMessage = "Card name is required.";
    public static readonly string NameTooLongMessage =
        $"Card name can have at most {NameMaxLength} characters.";
    public const string NameLineBreakMessage = "Card name cannot contain line breaks or tabs.";
    public const string NameInvisibleMessage = "Card name cannot contain invisible characters.";
    public const string LastDigitsMessage = "Enter the last 4 digits of the card.";

    public static string? ValidateName(string? name) =>
        TextRules.ValidateRequired(
            name,
            NameMaxLength,
            new(NameRequiredMessage, NameLineBreakMessage, NameInvisibleMessage, NameTooLongMessage));

    /// <summary>
    /// Exactly 4 digits, ignoring surrounding spaces. A longer value is rejected, never cut:
    /// the first digits of a card number are not its last digits.
    /// </summary>
    public static string? ValidateLastDigits(string? digits)
    {
        var trimmed = digits?.Trim();

        return trimmed is { Length: 4 } && trimmed.All(char.IsAsciiDigit) ? null : LastDigitsMessage;
    }
}
