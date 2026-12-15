using System.Globalization;

namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// The date of an expense (US-EXP-01/AC9, AC10, AC19, AC20). The user types a local time. This is the
/// only place where a local time becomes a moment with an offset, and where "today" is decided.
/// In Phase 1a every user's time zone is Europe/Sarajevo.
/// </summary>
public static class ExpenseDateRules
{
    public const string TimeZoneId = "Europe/Sarajevo";

    public const string RequiredMessage = "Date is required.";
    public const string NotValidMessage = "Date is not valid.";
    public const string InFutureMessage = "Date cannot be in the future.";
    public const string DoesNotExistMessage =
        "This time does not exist in your time zone because of the daylight saving time change.";

    private static readonly string[] ApiFormats =
    [
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
    ];

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>
    /// The date in the API: local time without an offset, for example <c>2026-03-29T03:00</c>. A value
    /// with an offset (<c>+02:00</c> or <c>Z</c>) or anything that is not a date is not valid.
    /// </summary>
    public static ExpenseDateResult Parse(string? text, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return ExpenseDateResult.Failure(RequiredMessage);
        }

        return DateTime.TryParseExact(
            text.Trim(),
            ApiFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var local)
            ? Resolve(local, clock)
            : ExpenseDateResult.Failure(NotValidMessage);
    }

    /// <summary>
    /// A local time becomes a moment with its offset. A time that does not exist (the hour skipped
    /// when summer time starts) is rejected. A time that happens twice (when summer time ends) is
    /// the first one, with the summer offset; .NET would pick the second one by default.
    /// The day must not be after today's local date; the time of day does not matter. A time that
    /// does not exist is reported before a date in the future. A date too early to be a moment is not valid.
    /// </summary>
    public static ExpenseDateResult Resolve(DateTime local, TimeProvider clock)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);

        if (Zone.IsInvalidTime(local))
        {
            return ExpenseDateResult.Failure(DoesNotExistMessage);
        }

        if (DateOnly.FromDateTime(local) > Today(clock))
        {
            return ExpenseDateResult.Failure(InFutureMessage);
        }

        var offset = Zone.IsAmbiguousTime(local)
            ? Zone.GetAmbiguousTimeOffsets(local).Max()
            : Zone.GetUtcOffset(local);

        // The earliest dates have a UTC moment before year 1, which a DateTimeOffset cannot hold.
        try
        {
            return ExpenseDateResult.Success(new DateTimeOffset(local, offset));
        }
        catch (ArgumentOutOfRangeException)
        {
            return ExpenseDateResult.Failure(NotValidMessage);
        }
    }

    /// <summary>Today's date in the user's time zone, not the UTC date of the server.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(Now(clock));

    /// <summary>The current local time in the user's time zone.</summary>
    public static DateTime Now(TimeProvider clock) =>
        TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime;

    /// <summary>The local date an expense belongs to, for filters and reports. The offset is not used.</summary>
    public static DateOnly LocalDate(DateTimeOffset date) => DateOnly.FromDateTime(date.DateTime);
}

/// <summary>The date with its offset, or the message why the value is not an expense date.</summary>
public sealed record ExpenseDateResult(DateTimeOffset? Date, string? Error)
{
    public static ExpenseDateResult Success(DateTimeOffset date) => new(date, null);

    public static ExpenseDateResult Failure(string error) => new(null, error);
}
