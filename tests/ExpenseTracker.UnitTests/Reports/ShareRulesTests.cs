using System.Globalization;

using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.UnitTests.Reports;

public sealed class ShareRulesTests
{
    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    // TC-REP-024, boundary values: one decimal, half up, and "<0.1%" for a positive share below 0.05%.
    [Theory]
    [InlineData("100", "300", "33.3%")]
    [InlineData("200", "300", "66.7%")]
    [InlineData("12.25", "100", "12.3%")] // exactly half: up
    [InlineData("12.24", "100", "12.2%")]
    [InlineData("5.00", "10000", "0.1%")] // exactly 0.05%: rounds up, so it is not "<0.1%"
    [InlineData("4.99", "10000", "<0.1%")]
    [InlineData("0.01", "10000", "<0.1%")]
    [InlineData("10", "10", "100.0%")]
    // TC-REP-018: the shares of the KM column.
    [InlineData("150", "500", "30.0%")]
    [InlineData("100", "500", "20.0%")]
    // TC-REP-030: 60 of 170 is 35.29% and 20 of 170 is 11.76%.
    [InlineData("60", "170", "35.3%")]
    [InlineData("20", "170", "11.8%")]
    public void The_share_is_written_with_one_decimal(string amount, string total, string expected) =>
        Assert.Equal(expected, ShareRules.Format(M(amount), M(total)));

    [Fact]
    public void The_largest_possible_small_share_is_never_written_as_zero()
    {
        // 0.01 of 999999.99 is far below 0.05%.
        Assert.Equal("<0.1%", ShareRules.Format(0.01m, 999999.99m));
    }

    [Fact]
    public void A_zero_amount_is_0_0_percent_and_not_below_the_minimum()
    {
        Assert.Equal("0.0%", ShareRules.Format(0m, 100m));
        Assert.Equal("0.0%", ShareRules.Format(0m, 0m));
    }
}
