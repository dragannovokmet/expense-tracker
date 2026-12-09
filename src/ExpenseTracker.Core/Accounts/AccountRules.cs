namespace ExpenseTracker.Core.Accounts;

public enum AccountType
{
    Bank,
    Online,
}

/// <summary>
/// Rules for accounts that do not depend on the account number
/// (US-ACC-01/AC10, AC14, AC15 and US-ACC-05/AC3, AC5).
/// </summary>
public static class AccountRules
{
    public const int NameMaxLength = 50;
    public const int BankNameMaxLength = 100;
    public const int ProviderMaxLength = 50;

    public const string NameRequiredMessage = "Name is required.";
    public const string NameTooLongMessage = "Name can have at most 50 characters.";
    public const string ProviderRequiredMessage = "Provider is required.";
    public const string ProviderTooLongMessage = "Provider can have at most 50 characters.";
    public const string BankNameTooLongMessage = "Bank name can have at most 100 characters.";
    public const string UnsupportedCurrencyMessage = "Currency is not supported.";

    /// <summary>ISO 4217 codes. The first one is the default on the form; the UI shows BAM as KM.</summary>
    public static IReadOnlyList<string> Currencies { get; } = ["BAM", "EUR", "USD", "CAD"];

    public static IReadOnlyList<string> Providers { get; } =
        ["PayPal", "AirCash", "Revolut", "Wise", "Skrill", "Payoneer"];

    /// <summary>The length is counted without surrounding spaces, which are not stored.</summary>
    public static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return NameRequiredMessage;
        }

        return name.Trim().Length > NameMaxLength ? NameTooLongMessage : null;
    }

    /// <summary>The form in which names are compared: without case and surrounding spaces.</summary>
    public static string NormalizeName(string name) => name.Trim().ToUpperInvariant();

    public static string? ValidateProvider(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return ProviderRequiredMessage;
        }

        return provider.Trim().Length > ProviderMaxLength ? ProviderTooLongMessage : null;
    }

    /// <summary>A bank name typed by the user. Empty means "no bank name", which is allowed.</summary>
    public static string? ValidateBankName(string? bankName) =>
        bankName is not null && bankName.Trim().Length > BankNameMaxLength ? BankNameTooLongMessage : null;

    public static string? ValidateCurrency(string? currency) =>
        currency is not null && Currencies.Contains(currency) ? null : UnsupportedCurrencyMessage;
}
