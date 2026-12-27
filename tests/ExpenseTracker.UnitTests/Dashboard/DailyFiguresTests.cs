using System.Globalization;

using ExpenseTracker.Core.Dashboard;

namespace ExpenseTracker.UnitTests.Dashboard;

/// <summary>
/// The table "daily figures" of the test cases (TC-DSH-002, TC-DSH-027), with the same row numbers. "-" is a figure that
/// is not shown, and in the column of the budget a month without one.
/// </summary>
public sealed class DailyFiguresTests
{
    private static DateOnly Date(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly Month(string text) => Date(text + "-01");

    private static decimal? Amount(string text) => text == "-" ? null : decimal.Parse(text, CultureInfo.InvariantCulture);

    // TC-DSH-027, boundary values: the first and the last day, the end of February in a leap year and in an ordinary one,
    // and the days around a change of month and year. Equivalence partitions: past, current and future month.
    [Theory]
    [InlineData("2026-12", "2026-12-17", "54.8%", 15)] // rows 1, 2, 5 to 10 and 15
    [InlineData("2026-12", "2026-12-01", "3.2%", 31)] // row 3
    [InlineData("2026-12", "2026-12-31", "100.0%", 1)] // row 4
    [InlineData("2028-02", "2028-02-28", "96.5%", 2)] // row 11: 28 / 29 is 96.55%, cut and not rounded
    [InlineData("2027-02", "2027-02-28", "100.0%", 1)] // row 12
    [InlineData("2026-11", "2026-12-01", null, null)] // row 13, past
    [InlineData("2027-01", "2026-12-31", null, null)] // row 14, future
    [InlineData("2026-11", "2026-12-17", null, null)] // row 16, past
    [InlineData("2028-02", "2028-03-01", null, null)] // row 17, past
    [InlineData("2025-12", "2026-12-17", null, null)] // row 18, the same month of another year
    public void Only_the_current_month_has_a_passed_part_and_days_left(string month, string today, string? passed, int? left)
    {
        var progress = MonthProgress.Of(Month(month), Date(today));

        Assert.Equal(passed, progress.PassedText);
        Assert.Equal(left, progress.DaysLeft);
    }

    // TC-DSH-002, boundary values and equivalence partitions.
    [Theory]
    [InlineData("2026-12", "2026-12-17", "1700", "850.00", "300.00", "50.00", "36.66")] // 1
    [InlineData("2026-12", "2026-12-17", "1700", "850.00", "0", "50.00", "56.66")] // 2
    [InlineData("2026-12", "2026-12-01", "1700", "100.00", "0", "100.00", "51.61")] // 3
    [InlineData("2026-12", "2026-12-31", "1700", "1600.00", "0", "51.61", "100.00")] // 4
    [InlineData("2026-12", "2026-12-17", "1700", "1700.00", "0", "100.00", "0.00")] // 5: used up
    [InlineData("2026-12", "2026-12-17", "1700", "1850.00", "0", "108.82", "0.00")] // 6: over, never negative
    [InlineData("2026-12", "2026-12-17", "1700", "1500.00", "300.00", "88.24", "0.00")] // 7: more to pay than what remains
    [InlineData("2026-12", "2026-12-17", "1700", "1400.00", "300.00", "82.35", "0.00")] // 8: exactly as much
    [InlineData("2026-12", "2026-12-17", "1700", "0", "0", "0.00", "113.33")] // 9
    [InlineData("2026-12", "2026-12-17", "0.10", "0", "0", "0.00", "0.00")] // 10: less than 0.01 a day
    [InlineData("2028-02", "2028-02-28", "1000", "280.00", "0", "10.00", "360.00")] // 11
    [InlineData("2027-02", "2027-02-28", "1000", "280.00", "0", "10.00", "720.00")] // 12
    [InlineData("2026-11", "2026-12-01", "1700", "900.00", "300.00", "30.00", "-")] // 13: past
    [InlineData("2027-01", "2026-12-31", "1700", "0", "300.00", "-", "-")] // 14: future
    [InlineData("2026-12", "2026-12-17", "-", "850.00", "300.00", "50.00", "-")] // 15: no budget
    [InlineData("2026-11", "2026-12-17", "1700", "0.15", "0", "0.01", "-")] // 16: 0.005, half up
    [InlineData("2028-02", "2028-03-01", "1000", "290.00", "0", "10.00", "-")] // 17: past, with 29 days
    [InlineData("2025-12", "2026-12-17", "1700", "310.00", "0", "10.00", "-")] // 18: the same month of another year
    public void Daily_average_and_what_is_left_per_day(
        string month, string today, string budget, string spent, string stillToPay, string average, string leftPerDay)
    {
        var progress = MonthProgress.Of(Month(month), Date(today));

        Assert.Equal(Amount(average), DailyRules.Average(Amount(spent)!.Value, progress));
        Assert.Equal(
            Amount(leftPerDay),
            DailyRules.LeftPerDay(Amount(budget), Amount(spent)!.Value, Amount(stillToPay)!.Value, progress));
    }
}
