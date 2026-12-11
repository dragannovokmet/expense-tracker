using IbanNet;
using IbanNet.Registry;
using IbanNet.Validation.Results;

namespace ExpenseTracker.Core.Accounts;

/// <summary>
/// The outcome of checking an account number. <see cref="Number"/> and <see cref="CountryCode"/>
/// are set only when both errors are <c>null</c>.
/// </summary>
public sealed record AccountNumberResult(
    string? Number,
    string? CountryCode,
    string? NumberError = null,
    string? CountryError = null)
{
    public bool IsValid => NumberError is null && CountryError is null;
}

/// <summary>A country in the country list: its two-letter code and its English name.</summary>
public sealed record CountryOption(string Code, string Name);

/// <summary>
/// Rules for bank account numbers (US-ACC-01/AC2–AC8, AC11, AC13). IBAN rules per country
/// (length, structure, check digits) come from the IbanNet library.
/// </summary>
public static class AccountNumberRules
{
    public const string DefaultCountryCode = "BA";

    public const string RequiredMessage = "Account number is required.";
    public const string CheckDigitsMessage = "Account number is not valid (check digits do not match).";
    public const string UnknownCountryMessage = "Unknown IBAN country code.";
    public const string CountryMismatchMessage = "Country does not match the account number.";

    private const int DomesticLength = 16;

    // The IBAN check digits of every valid BiH domestic number (TC-ACC-005).
    private const string DomesticPrefix = "BA39";

    private static readonly IbanValidator Validator = new();

    /// <summary>
    /// Checks a number as the user or an API client wrote it. A valid number is returned in the form
    /// in which it is stored: an IBAN without separators, in upper case.
    /// </summary>
    /// <param name="input">An IBAN, or a 16-digit BiH domestic number.</param>
    /// <param name="selectedCountryCode">The country chosen on the form or sent by the client, if any.</param>
    public static AccountNumberResult Check(string? input, string? selectedCountryCode = null)
    {
        var cleaned = RemoveSeparators(input);
        var selected = string.IsNullOrWhiteSpace(selectedCountryCode)
            ? null
            : selectedCountryCode.Trim().ToUpperInvariant();

        if (cleaned.Length == 0)
        {
            return Invalid(RequiredMessage);
        }

        var looksLikeIban = cleaned.Length >= 2 && char.IsAsciiLetter(cleaned[0]) && char.IsAsciiLetter(cleaned[1]);

        // The country named in a message: the one in the number, otherwise the selected one.
        var messageCountry = looksLikeIban && FindCountry(cleaned[..2]) is not null
            ? cleaned[..2]
            : selected ?? DefaultCountryCode;

        if (!cleaned.All(char.IsAsciiLetterOrDigit))
        {
            return Invalid(FormatMessage(messageCountry));
        }

        if (!looksLikeIban)
        {
            // The domestic format exists only for Bosnia and Herzegovina.
            if (messageCountry != DefaultCountryCode
                || cleaned.Length != DomesticLength
                || !cleaned.All(char.IsAsciiDigit))
            {
                return Invalid(FormatMessage(messageCountry));
            }

            cleaned = DomesticPrefix + cleaned;
        }

        var validation = Validator.Validate(cleaned);
        var countryCode = cleaned[..2];

        if (!validation.IsValid)
        {
            return Invalid(validation.Error switch
            {
                UnknownCountryCodeResult => UnknownCountryMessage,
                InvalidLengthResult => WrongLengthMessage(countryCode),
                InvalidCheckDigitsResult => CheckDigitsMessage,
                // IbanNet reports the check digits 00, 01 and 99 as illegal characters.
                IllegalCharactersResult when HasDigitsAsCheckDigits(cleaned) => CheckDigitsMessage,
                _ => FormatMessage(countryCode),
            });
        }

        if (selected is not null && selected != countryCode)
        {
            return new AccountNumberResult(null, null, CountryError: CountryMismatchMessage);
        }

        return new AccountNumberResult(cleaned, countryCode);
    }

    /// <summary>The countries with IBANs, by English name. The form offers them in the country list.</summary>
    public static IReadOnlyList<CountryOption> Countries { get; } =
    [
        .. IbanRegistry.Default
            .Select(country => new CountryOption(country.TwoLetterISORegionName, country.EnglishName))
            .OrderBy(country => country.Name, StringComparer.Ordinal),
    ];

    /// <summary>
    /// The country an IBAN is typed for: its first two letters, when they are the code of a country with IBANs.
    /// <c>null</c> while there are no two letters yet, or when they are not a known country (the check then
    /// reports it). A domestic number (digits only) has no country in it.
    /// </summary>
    public static string? DetectCountry(string? input)
    {
        var cleaned = RemoveSeparators(input);

        return cleaned.Length >= 2 && char.IsAsciiLetter(cleaned[0]) && char.IsAsciiLetter(cleaned[1])
               && FindCountry(cleaned[..2]) is not null
            ? cleaned[..2]
            : null;
    }

    /// <summary>Shows a stored number in groups of 4 (US-ACC-01/AC8).</summary>
    public static string Format(string number) =>
        string.Join(' ', number.Chunk(4).Select(group => new string(group)));

    // Spaces, tabs, non-breaking spaces (all "white space") and hyphens.
    // Letters become upper case.
    private static string RemoveSeparators(string? input) =>
        new string([.. (input ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-')]).ToUpperInvariant();

    private static bool HasDigitsAsCheckDigits(string iban) =>
        iban.Length >= 4 && char.IsAsciiDigit(iban[2]) && char.IsAsciiDigit(iban[3]);

    private static IbanCountry? FindCountry(string countryCode) =>
        IbanRegistry.Default.TryGetValue(countryCode, out var country) ? country : null;

    private static string CountryName(string countryCode) =>
        FindCountry(countryCode)?.EnglishName ?? countryCode;

    private static string FormatMessage(string countryCode) =>
        $"Account number format is not valid for {CountryName(countryCode)}.";

    private static string WrongLengthMessage(string countryCode) =>
        $"IBAN has the wrong length for {CountryName(countryCode)}.";

    private static AccountNumberResult Invalid(string message) => new(null, null, message);
}
