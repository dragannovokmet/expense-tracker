using System.Globalization;
using System.Text.RegularExpressions;

namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// The amount of an expense (US-EXP-01/AC4 to AC8, AC15 to AC18, AC21). An amount is never rounded
/// or truncated: a value with a third decimal is rejected, so a typo is never hidden.
/// </summary>
public static partial class AmountRules
{
    public const decimal Min = 0.01m;
    public const decimal Max = 999999.99m;

    public const string RequiredMessage = "Amount is required.";
    public const string NotValidNumberMessage = "Amount is not a valid number.";
    public const string TooManyDecimalsMessage = "Amount can have at most 2 decimals.";
    public const string NotPositiveMessage = "Amount must be greater than 0.";
    public const string TooLargeMessage = "Amount can be at most 999,999.99.";

    /// <summary>
    /// A number received through the API (a JSON number). A trailing zero is not a third decimal:
    /// <c>35.580</c> has the value 35.58.
    /// </summary>
    public static string? Validate(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
        {
            return TooManyDecimalsMessage;
        }

        if (amount < Min)
        {
            return NotPositiveMessage;
        }

        return amount > Max ? TooLargeMessage : null;
    }

    /// <summary>
    /// The text of the amount field. Spaces around the number are ignored. A decimal comma and a
    /// decimal point are both accepted; a thousands separator is not (<c>1.234</c> has three decimals
    /// and is rejected, so it is never read as 1234). Any text with three or more digits after the separator is
    /// rejected, also <c>1,000</c> and <c>35.580</c>, because it could be a thousands separator.
    /// Only the digits 0 to 9 are numbers.
    /// </summary>
    public static AmountParseResult Parse(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return AmountParseResult.Failure(RequiredMessage);
        }

        if (!NumberPattern().IsMatch(trimmed))
        {
            return AmountParseResult.Failure(NotValidNumberMessage);
        }

        // The digits after the separator are counted, not the value: 1,000 has the value 1, but a user who typed it
        // most likely meant a thousand. It is rejected, so it is never saved as 1.00 (AC18).
        var separator = trimmed.IndexOfAny(['.', ',']);
        if (separator >= 0 && trimmed.Length - separator - 1 > 2)
        {
            return AmountParseResult.Failure(TooManyDecimalsMessage);
        }

        if (!decimal.TryParse(
                trimmed.Replace(',', '.'),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount))
        {
            // Only a number too big for decimal fails here, because the pattern is already checked.
            return AmountParseResult.Failure(trimmed.StartsWith('-') ? NotPositiveMessage : TooLargeMessage);
        }

        var error = Validate(amount);
        return error is null ? AmountParseResult.Success(decimal.Round(amount, 2)) : AmountParseResult.Failure(error);
    }

    // [0-9] and not \d, because \d also matches digits of other scripts.
    [GeneratedRegex("^-?[0-9]+([.,][0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();
}

/// <summary>The amount (with exactly 2 decimals) or the message why the text is not an amount.</summary>
public sealed record AmountParseResult(decimal? Amount, string? Error)
{
    public static AmountParseResult Success(decimal amount) => new(amount, null);

    public static AmountParseResult Failure(string error) => new(null, error);
}
