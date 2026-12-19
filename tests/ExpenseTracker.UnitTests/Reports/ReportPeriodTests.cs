using System.Globalization;

using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.UnitTests.Reports;

public sealed class ReportPeriodTests
{
    private static DateOnly D(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static void AssertPeriod(ReportPeriod? period, ReportPeriodKind kind, string from, string to)
    {
        Assert.NotNull(period);
        Assert.Equal(kind, period.Kind);
        Assert.Equal(D(from), period.From);
        Assert.Equal(D(to), period.To);
    }

    // TC-REP-003: the period table of docs/test-cases/05-reports.md (the days of the week were checked outside the app).
    [Theory]
    [InlineData(ReportPeriodKind.Day, "2026-11-16", "2026-11-16", "2026-11-16")]
    [InlineData(ReportPeriodKind.Week, "2026-11-16", "2026-11-16", "2026-11-22")] // Monday: first day
    [InlineData(ReportPeriodKind.Week, "2026-11-22", "2026-11-16", "2026-11-22")] // Sunday: last day, not the first
    [InlineData(ReportPeriodKind.Week, "2026-11-23", "2026-11-23", "2026-11-29")] // Monday: first day of the next week
    [InlineData(ReportPeriodKind.Week, "2026-01-01", "2025-12-29", "2026-01-04")] // year change
    [InlineData(ReportPeriodKind.Week, "2024-02-29", "2024-02-26", "2024-03-03")] // leap day
    [InlineData(ReportPeriodKind.Month, "2024-02-10", "2024-02-01", "2024-02-29")] // leap year
    [InlineData(ReportPeriodKind.Month, "2026-02-10", "2026-02-01", "2026-02-28")] // not a leap year
    [InlineData(ReportPeriodKind.Month, "2026-12-01", "2026-12-01", "2026-12-31")] // first day, 31 days
    [InlineData(ReportPeriodKind.Month, "2026-11-30", "2026-11-01", "2026-11-30")] // last day, 30 days
    public void The_period_has_the_expected_first_and_last_day(ReportPeriodKind kind, string date, string from, string to)
    {
        var period = ReportPeriod.Of(kind, D(date));

        AssertPeriod(period, kind, from, to);
        // Both ends are in the period; the day before the first and the day after the last day are not.
        Assert.True(period!.Contains(D(from)));
        Assert.True(period.Contains(D(to)));
        Assert.False(period.Contains(D(from).AddDays(-1)));
        Assert.False(period.Contains(D(to).AddDays(1)));
    }

    // TC-REP-007: the navigation table. Previous and Next move by one period; February is not skipped from March.
    [Theory]
    [InlineData(ReportPeriodKind.Day, "2024-03-01", "2024-02-29", "2024-02-29", "2024-03-02", "2024-03-02")]
    [InlineData(ReportPeriodKind.Day, "2025-12-31", "2025-12-30", "2025-12-30", "2026-01-01", "2026-01-01")]
    [InlineData(ReportPeriodKind.Week, "2026-01-01", "2025-12-22", "2025-12-28", "2026-01-05", "2026-01-11")]
    [InlineData(ReportPeriodKind.Month, "2026-03-31", "2026-02-01", "2026-02-28", "2026-04-01", "2026-04-30")]
    [InlineData(ReportPeriodKind.Month, "2026-01-15", "2025-12-01", "2025-12-31", "2026-02-01", "2026-02-28")]
    public void Previous_and_Next_move_by_exactly_one_period(
        ReportPeriodKind kind, string openedOn, string previousFrom, string previousTo, string nextFrom, string nextTo)
    {
        var shown = ReportPeriod.Of(kind, D(openedOn))!;

        AssertPeriod(shown.Previous(), kind, previousFrom, previousTo);
        AssertPeriod(shown.Next(), kind, nextFrom, nextTo);
    }

    // TC-REP-016: today is Wednesday 18 November 2026.
    [Theory]
    [InlineData(ReportPeriodKind.Month, "2026-11-10", ReportPeriodKind.Week, "2026-11-16", "2026-11-22")]
    [InlineData(ReportPeriodKind.Month, "2026-11-10", ReportPeriodKind.Day, "2026-11-18", "2026-11-18")]
    [InlineData(ReportPeriodKind.Month, "2026-10-10", ReportPeriodKind.Week, "2026-09-28", "2026-10-04")] // contains 1 Oct
    [InlineData(ReportPeriodKind.Month, "2026-10-10", ReportPeriodKind.Day, "2026-10-01", "2026-10-01")]
    [InlineData(ReportPeriodKind.Week, "2026-10-26", ReportPeriodKind.Month, "2026-10-01", "2026-10-31")] // week 26 Oct - 1 Nov
    public void Switching_the_kind_keeps_today_or_the_first_day_of_the_shown_period(
        ReportPeriodKind from, string shownDate, ReportPeriodKind to, string expectedFrom, string expectedTo)
    {
        var shown = ReportPeriod.Of(from, D(shownDate))!;

        AssertPeriod(shown.SwitchTo(to, D("2026-11-18")), to, expectedFrom, expectedTo);
    }

    // TC-REP-017: the limits of the calendar. Never an exception.
    [Fact]
    public void The_first_week_and_the_last_month_of_the_calendar_exist()
    {
        AssertPeriod(ReportPeriod.Of(ReportPeriodKind.Week, D("0001-01-01")), ReportPeriodKind.Week, "0001-01-01", "0001-01-07");
        AssertPeriod(ReportPeriod.Of(ReportPeriodKind.Month, D("9999-12-31")), ReportPeriodKind.Month, "9999-12-01", "9999-12-31");
    }

    [Fact]
    public void A_week_that_ends_after_the_last_supported_date_does_not_exist()
    {
        // 9999-12-31 is a Friday: its week would end on 2000-01-02 of year 10000.
        Assert.Null(ReportPeriod.Of(ReportPeriodKind.Week, D("9999-12-31")));
    }

    [Fact]
    public void Previous_before_the_first_date_and_Next_after_the_last_date_do_not_exist()
    {
        Assert.Null(ReportPeriod.Of(ReportPeriodKind.Day, D("0001-01-01"))!.Previous());
        Assert.Null(ReportPeriod.Of(ReportPeriodKind.Month, D("9999-12-31"))!.Next());
    }

    // TC-REP-033 (unit part), BVA around today. Today is Wednesday 18 November 2026.
    [Theory]
    [InlineData(ReportPeriodKind.Day, "2026-11-17", true)] // control: yesterday
    [InlineData(ReportPeriodKind.Day, "2026-11-18", false)] // today
    [InlineData(ReportPeriodKind.Day, "2026-11-19", false)] // tomorrow
    [InlineData(ReportPeriodKind.Week, "2026-11-19", false)] // the week 16-22 Nov contains today
    [InlineData(ReportPeriodKind.Week, "2026-11-10", true)] // the week before
    [InlineData(ReportPeriodKind.Month, "2026-11-30", false)] // November contains today
    [InlineData(ReportPeriodKind.Month, "2026-12-01", false)] // first future month
    [InlineData(ReportPeriodKind.Month, "2026-10-31", true)] // October: Next is November
    public void Next_is_offered_only_before_the_period_that_contains_today(ReportPeriodKind kind, string date, bool expected)
    {
        var period = ReportPeriod.Of(kind, D(date))!;

        Assert.Equal(expected, period.CanGoNext(D("2026-11-18")));
    }
}
