using ExpenseTracker.Core.Text;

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
    public static readonly string NameTooLongMessage = $"Name can have at most {NameMaxLength} characters.";
    public const string ProviderRequiredMessage = "Provider is required.";
    public static readonly string ProviderTooLongMessage =
        $"Provider can have at most {ProviderMaxLength} characters.";
    public static readonly string BankNameTooLongMessage =
        $"Bank name can have at most {BankNameMaxLength} characters.";
    public const string NameLineBreakMessage = "Name cannot contain line breaks or tabs.";
    public const string ProviderLineBreakMessage = "Provider cannot contain line breaks or tabs.";
    public const string BankNameLineBreakMessage = "Bank name cannot contain line breaks or tabs.";
    public const string NameInvisibleMessage = "Name cannot contain invisible characters.";
    public const string ProviderInvisibleMessage = "Provider cannot contain invisible characters.";
    public const string BankNameInvisibleMessage = "Bank name cannot contain invisible characters.";
    public const string UnsupportedCurrencyMessage = "Currency is not supported.";

    /// <summary>ISO 4217 codes. The first one is the default on the form; the UI shows BAM as KM.</summary>
    public static IReadOnlyList<string> Currencies { get; } = ["BAM", "EUR", "USD", "CAD"];

    public static IReadOnlyList<string> Providers { get; } =
        ["PayPal", "AirCash", "Revolut", "Wise", "Skrill", "Payoneer"];

    public static string? ValidateName(string? name) =>
        TextRules.ValidateRequired(
            name,
            NameMaxLength,
            new(NameRequiredMessage, NameLineBreakMessage, NameInvisibleMessage, NameTooLongMessage));

    /// <summary>
    /// The form in which names are compared: without case, diacritics and surrounding spaces.
    /// </summary>
    public static string NormalizeName(string name) => TextNormalizer.Normalize(name);

    public static string? ValidateProvider(string? provider) =>
        TextRules.ValidateRequired(
            provider,
            ProviderMaxLength,
            new(ProviderRequiredMessage, ProviderLineBreakMessage, ProviderInvisibleMessage, ProviderTooLongMessage));

    /// <summary>A bank name typed by the user. Empty means "no bank name", which is allowed.</summary>
    public static string? ValidateBankName(string? bankName) =>
        string.IsNullOrWhiteSpace(bankName)
            ? null
            : TextRules.ValidateSingleLine(
                bankName,
                BankNameMaxLength,
                // A bank name may be left out, so it has no "required" message of its own.
                new(string.Empty, BankNameLineBreakMessage, BankNameInvisibleMessage, BankNameTooLongMessage));

    public static string? ValidateCurrency(string? currency) =>
        currency is not null && Currencies.Contains(currency) ? null : UnsupportedCurrencyMessage;
}
