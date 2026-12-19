using System.Globalization;

namespace ExpenseTracker.Core.Reports;

/// <summary>
/// The parameters of a report request (US-REP-01/AC14): the kind of period in lower case and a date written
/// as <c>2026-11-16</c>. The client always sends the date; nothing is filled in.
/// </summary>
public static class ReportRequestRules
{
    public const string PeriodMessage = "Period must be day, week or month.";
    public const string DateRequiredMessage = "Date is required.";
    public const string DateNotValidMessage = "Date is not valid.";

    public static ReportRequestResult Parse(string? period, string? date)
    {
        var kind = period switch
        {
            "day" => ReportPeriodKind.Day,
            "week" => ReportPeriodKind.Week,
            "month" => ReportPeriodKind.Month,
            _ => (ReportPeriodKind?)null,
        };

        if (kind is null)
        {
            return ReportRequestResult.Failure(PeriodMessage);
        }

        if (string.IsNullOrWhiteSpace(date))
        {
            return ReportRequestResult.Failure(DateRequiredMessage);
        }

        if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            return ReportRequestResult.Failure(DateNotValidMessage);
        }

        var result = ReportPeriod.Of(kind.Value, day);
        return result is null
            ? ReportRequestResult.Failure(DateNotValidMessage)
            : ReportRequestResult.Success(result);
    }
}

/// <summary>The period of the request, or the message why the request is not valid.</summary>
public sealed record ReportRequestResult(ReportPeriod? Period, string? Error)
{
    public static ReportRequestResult Success(ReportPeriod period) => new(period, null);

    public static ReportRequestResult Failure(string error) => new(null, error);
}
