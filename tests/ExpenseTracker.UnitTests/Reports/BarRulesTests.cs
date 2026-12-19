using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.UnitTests.Reports;

public sealed class BarRulesTests
{
    // TC-REP-026: KM Food 200.00, Fuel 100.00, Bills 0.01; EUR Travel 5.00 (each currency has its own largest amount).
    [Fact]
    public void The_largest_bar_is_full_and_the_others_are_in_proportion()
    {
        Assert.Equal(100m, BarRules.Length(200m, 200m));
        Assert.Equal(50m, BarRules.Length(100m, 200m));
        Assert.Equal(100m, BarRules.Length(5m, 5m)); // EUR is not scaled to the KM amounts
    }

    [Fact]
    public void A_tiny_amount_still_has_a_visible_bar()
    {
        // Its real share is 0.005% of the full length.
        Assert.Equal(2m, BarRules.Length(0.01m, 200m));
    }

    [Theory]
    [InlineData("3.99", "200", "2")] // 1.995% -> the minimum
    [InlineData("4.00", "200", "2")] // exactly 2%
    [InlineData("4.02", "200", "2.01")] // just above the minimum: proportional
    public void The_minimum_applies_only_below_two_percent(string amount, string largest, string expected) =>
        Assert.Equal(
            decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            BarRules.Length(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
                decimal.Parse(largest, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void A_bar_is_never_longer_than_the_bar_of_a_larger_amount()
    {
        decimal[] amounts = [0.01m, 0.02m, 1m, 3.99m, 4m, 4.01m, 10m, 199.99m, 200m];

        var lengths = amounts.Select(a => BarRules.Length(a, 200m)).ToArray();

        Assert.Equal(lengths.OrderBy(l => l), lengths);
    }

    [Fact]
    public void No_amount_has_no_bar()
    {
        Assert.Equal(0m, BarRules.Length(0m, 200m));
        Assert.Equal(0m, BarRules.Length(10m, 0m));
    }
}
