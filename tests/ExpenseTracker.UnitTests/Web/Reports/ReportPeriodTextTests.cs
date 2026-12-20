using ExpenseTracker.Core.Reports;
using ExpenseTracker.Web.Reports;

namespace ExpenseTracker.UnitTests.Web.Reports;

public sealed class ReportPeriodTextTests
{
    // TC-REP-001, TC-REP-007: how the page writes the period it shows.
    [Theory]
    [InlineData(ReportPeriodKind.Day, 2026, 11, 16, "16 November 2026")]
    [InlineData(ReportPeriodKind.Week, 2026, 11, 18, "16 November 2026 – 22 November 2026")]
    [InlineData(ReportPeriodKind.Week, 2026, 1, 1, "29 December 2025 – 4 January 2026")]
    [InlineData(ReportPeriodKind.Month, 2026, 11, 30, "November 2026")]
    [InlineData(ReportPeriodKind.Month, 2024, 2, 10, "February 2024")]
    public void The_period_is_written_in_full(ReportPeriodKind kind, int year, int month, int day, string expected) =>
        Assert.Equal(expected, ReportPeriodText.Format(ReportPeriod.Of(kind, new DateOnly(year, month, day))!));
}
