namespace ExpenseTracker.Core.Accounts;

/// <summary>
/// How a currency is shown to the user. The API and the database use ISO 4217 codes, but the national
/// currency of Bosnia and Herzegovina is known as KM, not BAM.
/// </summary>
public static class CurrencyLabels
{
    public static string Display(string code) => code == "BAM" ? "KM" : code;
}
