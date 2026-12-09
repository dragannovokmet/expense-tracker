namespace ExpenseTracker.Core.Accounts;

public sealed record Bank(string CountryCode, string Code, string Name);

/// <summary>
/// The banks that are recognized from an account number (US-ACC-02), organized by country.
/// Adding a country means one new file with its list.
/// </summary>
public static partial class BankCatalog
{
    public static IReadOnlyList<Bank> All { get; }

    // A static constructor runs after the static fields of every part of this class. An initializer
    // on All could run before a list from another file is set, because their order is not defined.
    static BankCatalog()
    {
        All = [.. BosniaAndHerzegovina];
    }

    /// <summary>
    /// Returns the bank of a stored number (an IBAN without separators), or <c>null</c> when the
    /// code is not in the catalog. Only BiH numbers are recognized (US-ACC-02/AC3).
    /// </summary>
    public static Bank? Recognize(string number)
    {
        // A BiH IBAN is "BA", 2 check digits and then the 3-digit bank code.
        if (!number.StartsWith("BA", StringComparison.Ordinal) || number.Length < 7)
        {
            return null;
        }

        var code = number.Substring(4, 3);

        return All.FirstOrDefault(bank => bank.CountryCode == "BA" && bank.Code == code);
    }
}
