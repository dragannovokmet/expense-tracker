using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

public sealed class CurrencyLabelsTests
{
    // US-ACC-01 notes: the API uses ISO codes, the UI shows BAM as KM and the others unchanged.
    [Theory]
    [InlineData("BAM", "KM")]
    [InlineData("EUR", "EUR")]
    [InlineData("USD", "USD")]
    [InlineData("CAD", "CAD")]
    public void Currency_is_shown_with_the_name_users_know(string code, string expected) =>
        Assert.Equal(expected, CurrencyLabels.Display(code));
}
