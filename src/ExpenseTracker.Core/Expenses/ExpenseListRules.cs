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

    public static string? ValidateSearch(string? search) =>
        (search?.Trim().Length ?? 0) > SearchMaxLength ? SearchTooLongMessage : null;
}
