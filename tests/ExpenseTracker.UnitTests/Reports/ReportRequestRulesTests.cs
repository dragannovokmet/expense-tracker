using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.UnitTests.Reports;

public sealed class ReportRequestRulesTests
{
    // Copied from US-REP-01/AC14.
    private const string PeriodMessage = "Period must be day, week or month.";
    private const string DateRequired = "Date is required.";
    private const string DateNotValid = "Date is not valid.";

    // TC-REP-015, equivalence partitions of the period. The period is written in lower case only.
    [Theory]
    [InlineData("year")]
    [InlineData("Day")]
    [InlineData("MONTH")]
    [InlineData("")]
    [InlineData(null)]
    public void A_period_other_than_day_week_or_month_is_rejected(string? period)
    {
        var result = ReportRequestRules.Parse(period, "2026-11-16");

        Assert.Equal(PeriodMessage, result.Error);
        Assert.Null(result.Period);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void A_missing_date_is_rejected(string? date) =>
        Assert.Equal(DateRequired, ReportRequestRules.Parse("month", date).Error);

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("abc")]
    [InlineData("2026-11-16T10:00")]
    [InlineData("2026-1-5")]
    [InlineData("16.11.2026")]
    public void A_value_that_is_not_a_date_is_rejected(string date) =>
        Assert.Equal(DateNotValid, ReportRequestRules.Parse("month", date).Error);

    // TC-REP-017: a week that would end after 9999-12-31 is "Date is not valid.", never an exception.
    [Fact]
    public void A_week_at_the_end_of_the_calendar_is_not_valid()
    {
        Assert.Equal(DateNotValid, ReportRequestRules.Parse("week", "9999-12-31").Error);
        Assert.Null(ReportRequestRules.Parse("month", "9999-12-31").Error);
    }

    [Theory]
    [InlineData("day", "2026-11-16", "2026-11-16", "2026-11-16")]
    [InlineData("week", "2026-11-18", "2026-11-16", "2026-11-22")]
    [InlineData("month", "2026-11-16", "2026-11-01", "2026-11-30")]
    public void A_valid_request_gives_the_period(string period, string date, string from, string to)
    {
        var result = ReportRequestRules.Parse(period, date);

        Assert.Null(result.Error);
        Assert.Equal(DateOnly.Parse(from, System.Globalization.CultureInfo.InvariantCulture), result.Period!.From);
        Assert.Equal(DateOnly.Parse(to, System.Globalization.CultureInfo.InvariantCulture), result.Period.To);
    }
}
