namespace ExpenseTracker.Core.Expenses;

/// <summary>Rules for the parameters of the expense list (US-EXP-04/AC1, AC4, AC19).</summary>
public static class ExpenseListRules
{
    public const int DefaultPageSize = 20;
    public const int SearchMaxLength = 100;

    public const string PageSizeMessage = "Page size must be 20, 50 or 100.";
    public const string PageMessage = "Page must be 1 or greater.";
    public const string PeriodMessage = "The start of the period cannot be after its end.";
    public const string AmountRangeMessage = "The minimum amount cannot be greater than the maximum amount.";
    public static readonly string SearchTooLongMessage = $"Search can have at most {SearchMaxLength} characters.";

    public static IReadOnlyList<int> PageSizes { get; } = [20, 50, 100];

    public static string? ValidatePageSize(int pageSize) => PageSizes.Contains(pageSize) ? null : PageSizeMessage;

    /// <summary>A page after the last one is not an error: it is empty.</summary>
    public static string? ValidatePage(int page) => page >= 1 ? null : PageMessage;

    /// <summary>Both ends are included, so the same day as start and end is a valid period.</summary>
    public static string? ValidatePeriod(DateOnly? from, DateOnly? to) =>
        from is not null && to is not null && from > to ? PeriodMessage : null;

    public static string? ValidateAmountRange(decimal? min, decimal? max) =>
        min is not null && max is not null && min > max ? AmountRangeMessage : null;

    /// <summary>
    /// The text of a minimum or maximum amount in the filter. Empty means no limit (a result without amount and
    /// without error). The same rules as the amount field of the form: a decimal comma or point, no thousands
    /// separator (<c>1,000</c> has three decimals and is rejected, so it is never read as 1 or as 1000).
    /// Unlike an expense, a filter may be 0 and may be above the largest amount (it then just finds nothing).
    /// </summary>
    public static AmountParseResult ParseAmountFilter(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return new AmountParseResult(null, null);
        }

        // [0-9] and not \d, because \d also matches digits of other scripts. No sign: a negative amount finds nothing.
        if (!System.Text.RegularExpressions.Regex.IsMatch(trimmed, "^[0-9]+([.,][0-9]+)?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
        {
            return AmountParseResult.Failure(AmountRules.NotValidNumberMessage);
        }

        if (!decimal.TryParse(trimmed.Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var amount))
        {
            return AmountParseResult.Failure(AmountRules.NotValidNumberMessage);
        }

        // The digits are counted, not the value: 1,000 has the value 1 but three digits after the separator,
        // which is how a thousands separator looks.
        var separator = trimmed.IndexOfAny(['.', ',']);
        return separator >= 0 && trimmed.Length - separator - 1 > 2
            ? AmountParseResult.Failure(AmountRules.TooManyDecimalsMessage)
            : AmountParseResult.Success(amount);
    }

    public static string? ValidateSearch(string? search) =>
        (search?.Trim().Length ?? 0) > SearchMaxLength ? SearchTooLongMessage : null;
}
