using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class MoneyTextTests
{
    // TC-REP-024 (US-REP-01/AC21), boundary values: the thousands separator starts at 1000, and BAM is written KM.
    [Theory]
    [InlineData("999.99", "BAM", "KM 999.99")]
    [InlineData("1000", "BAM", "KM 1,000.00")]
    [InlineData("1234.5", "BAM", "KM 1,234.50")]
    [InlineData("0", "BAM", "KM 0.00")]
    [InlineData("0.01", "BAM", "KM 0.01")]
    [InlineData("10000", "BAM", "KM 10,000.00")]
    [InlineData("999999.99", "BAM", "KM 999,999.99")]
    [InlineData("1234.56", "EUR", "EUR 1,234.56")]
    [InlineData("15", "USD", "USD 15.00")]
    [InlineData("10", "CAD", "CAD 10.00")]
    public void An_amount_is_written_with_two_decimals_and_a_comma_between_thousands(string amount, string currency, string expected) =>
        Assert.Equal(expected, MoneyText.Format(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), currency));
}
