using System.Globalization;

using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class CopyDateRulesTests
{
    // TC-PLN-039, boundary values: the date table of the test cases.
    [Theory]
    [InlineData("2091-01-01", "2091-02-01")]
    [InlineData("2091-01-28", "2091-02-28")]
    [InlineData("2091-01-29", "2091-02-28")]
    [InlineData("2091-01-31", "2091-02-28")]
    [InlineData("2092-01-29", "2092-02-29")]
    [InlineData("2092-01-31", "2092-02-29")]
    [InlineData("2100-01-31", "2100-02-28")] // 2100 is not a leap year
    [InlineData("2091-02-28", "2091-03-28")] // the original day 31 is not remembered
    [InlineData("2092-02-29", "2092-03-29")]
    [InlineData("2091-03-30", "2091-04-30")]
    [InlineData("2091-03-31", "2091-04-30")]
    [InlineData("2090-12-25", "2091-01-25")]
    [InlineData("2090-12-31", "2091-01-31")]
    [InlineData(null, null)]
    public void The_date_moves_by_one_month(string? from, string? to)
    {
        static DateOnly? Date(string? text) =>
            text is null ? null : DateOnly.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal(Date(to), CopyDateRules.ToNextMonth(Date(from)));
    }
}
