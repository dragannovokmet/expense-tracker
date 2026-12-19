namespace ExpenseTracker.Core.Reports;

public enum ReportPeriodKind
{
    Day,
    Week,
    Month,
}

/// <summary>
/// The period of a report (US-REP-01): one day, a week from Monday to Sunday, or a calendar month. Both ends
/// are local dates and both are included. This is the only place where the first and the last day of a
/// period are decided, for the API and for the page.
/// </summary>
public sealed record ReportPeriod(ReportPeriodKind Kind, DateOnly From, DateOnly To)
{
    /// <summary>
    /// The period of the given kind that contains the date. A week that would end after the last date the
    /// calendar supports (<c>9999-12-31</c>) does not exist: the result is <c>null</c>.
    /// </summary>
    public static ReportPeriod? Of(ReportPeriodKind kind, DateOnly date)
    {
        switch (kind)
        {
            case ReportPeriodKind.Day:
                return new ReportPeriod(kind, date, date);

            case ReportPeriodKind.Week:
                // DayOfWeek counts from Sunday = 0; the week starts on Monday. 0001-01-01 is a Monday,
                // so the start of a week never falls before the first supported date.
                var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
                var from = date.AddDays(-daysSinceMonday);
                return from.DayNumber + 6 > DateOnly.MaxValue.DayNumber
                    ? null
                    : new ReportPeriod(kind, from, from.AddDays(6));

            case ReportPeriodKind.Month:
                return new ReportPeriod(
                    kind,
                    new DateOnly(date.Year, date.Month, 1),
                    new DateOnly(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month)));

            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    public bool Contains(DateOnly date) => date >= From && date <= To;

    /// <summary>The period of the same kind just before this one (US-REP-01/AC6). <c>null</c> before the first supported date.</summary>
    public ReportPeriod? Previous() => From == DateOnly.MinValue ? null : Of(Kind, From.AddDays(-1));

    /// <summary>The period of the same kind just after this one (US-REP-01/AC6). <c>null</c> after the last supported date.</summary>
    public ReportPeriod? Next() => To == DateOnly.MaxValue ? null : Of(Kind, To.AddDays(1));

    /// <summary>
    /// Whether the page offers Next (US-REP-01/AC7, AC20): not in the period that contains today and not in a
    /// later one, because there are no expenses in the future.
    /// </summary>
    public bool CanGoNext(DateOnly today) => To < today;

    /// <summary>
    /// The period of another kind after the kind of period is switched (US-REP-01/AC15): the one that contains
    /// today when this period does, otherwise the one that contains the first day of this period.
    /// </summary>
    public ReportPeriod? SwitchTo(ReportPeriodKind kind, DateOnly today) =>
        Of(kind, Contains(today) ? today : From);
}
