using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

public sealed class AccountRulesTests
{
    // Copied from US-ACC-01/AC10 and US-ACC-05/AC5.
    private const string NameRequiredMessage = "Name is required.";
    private const string NameTooLongMessage = "Name can have at most 50 characters.";
    private const string ProviderRequiredMessage = "Provider is required.";
    private const string ProviderTooLongMessage = "Provider can have at most 50 characters.";
    private const string BankNameTooLongMessage = "Bank name can have at most 100 characters.";

    // TC-ACC-019, boundary value analysis (1 and 50) and local letters.
    [Theory]
    [InlineData("a")]
    [InlineData("12345678901234567890123456789012345678901234567890")]
    [InlineData("Tekući račun – plata")]
    public void Account_name_within_the_limits_is_accepted(string name)
    {
        Assert.Null(AccountRules.ValidateName(name));
    }

    // TC-ACC-019.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_account_name_is_rejected(string? name)
    {
        Assert.Equal(NameRequiredMessage, AccountRules.ValidateName(name));
    }

    // TC-ACC-019, boundary value analysis: surrounding spaces are not counted.
    [Fact]
    public void Spaces_around_a_name_of_50_characters_are_not_counted()
    {
        Assert.Null(AccountRules.ValidateName("  " + new string('a', 50) + "  "));
    }

    // TC-ACC-019, boundary value analysis: 51 without the surrounding spaces.
    [Fact]
    public void Name_of_51_characters_with_surrounding_spaces_is_rejected()
    {
        Assert.Equal(NameTooLongMessage, AccountRules.ValidateName("  " + new string('a', 51) + "  "));
    }

    // TC-ACC-019, boundary value analysis: 51.
    [Fact]
    public void Account_name_of_51_characters_is_rejected()
    {
        Assert.Equal(NameTooLongMessage, AccountRules.ValidateName(new string('a', 51)));
    }

    // TC-ACC-081, equivalence partitioning: names are compared without diacritics.
    [Theory]
    [InlineData("Štednja", "stednja")]
    [InlineData("Štednja", "Stednja")]
    [InlineData("Đački račun", "Djacki racun")]
    public void Names_that_differ_only_in_diacritics_are_equal(string existing, string entered)
    {
        Assert.Equal(AccountRules.NormalizeName(existing), AccountRules.NormalizeName(entered));
    }

    // US-ACC-01/AC14: names are compared without case and surrounding spaces.
    [Fact]
    public void Names_that_differ_only_in_case_and_surrounding_spaces_are_equal()
    {
        Assert.Equal(AccountRules.NormalizeName("PayPal - EUR"), AccountRules.NormalizeName("paypal - eur "));
        Assert.Equal(AccountRules.NormalizeName("Štednja"), AccountRules.NormalizeName("štednja"));
        Assert.NotEqual(AccountRules.NormalizeName("PayPal - EUR"), AccountRules.NormalizeName("PayPal - USD"));
    }

    // TC-ACC-068.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_provider_is_rejected(string? provider)
    {
        Assert.Equal(ProviderRequiredMessage, AccountRules.ValidateProvider(provider));
    }

    // TC-ACC-068, control.
    [Fact]
    public void Provider_name_is_accepted()
    {
        Assert.Null(AccountRules.ValidateProvider("PayPal"));
    }

    // TC-ACC-079, boundary value analysis (1, 50 and 51).
    [Theory]
    [InlineData(1, null)]
    [InlineData(50, null)]
    [InlineData(51, ProviderTooLongMessage)]
    public void Provider_length_is_limited_to_50_characters(int length, string? message)
    {
        Assert.Equal(message, AccountRules.ValidateProvider(new string('a', length)));
        Assert.Equal(message, AccountRules.ValidateProvider("  " + new string('a', length) + "  "));
    }

    // TC-ACC-078, boundary value analysis (1, 100 and 101); no name at all is allowed.
    [Theory]
    [InlineData(1, null)]
    [InlineData(100, null)]
    [InlineData(101, BankNameTooLongMessage)]
    public void Bank_name_length_is_limited_to_100_characters(int length, string? message)
    {
        Assert.Equal(message, AccountRules.ValidateBankName(new string('a', length)));
        Assert.Equal(message, AccountRules.ValidateBankName("  " + new string('a', length) + "  "));
    }

    // TC-ACC-078: nothing typed, or only spaces.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_bank_name_is_accepted(string? bankName)
    {
        Assert.Null(AccountRules.ValidateBankName(bankName));
    }

    // US-ACC-01/AC15: exactly these four ISO codes.
    [Fact]
    public void Supported_currencies_are_BAM_EUR_USD_and_CAD()
    {
        Assert.Equal(["BAM", "EUR", "USD", "CAD"], AccountRules.Currencies);
    }

    // TC-ACC-023 (unit part): each supported code is accepted.
    [Theory]
    [InlineData("BAM")]
    [InlineData("EUR")]
    [InlineData("USD")]
    [InlineData("CAD")]
    public void Supported_currency_is_accepted(string currency)
    {
        Assert.Null(AccountRules.ValidateCurrency(currency));
    }

    // TC-ACC-023 (unit part): KM is a label, not a code.
    [Theory]
    [InlineData("KM")]
    [InlineData("GBP")]
    [InlineData("eur")]
    [InlineData(" EUR")]
    [InlineData("")]
    [InlineData(null)]
    public void Other_currency_is_rejected(string? currency)
    {
        Assert.NotNull(AccountRules.ValidateCurrency(currency));
    }

    // TC-ACC-082: names are one line of text.
    [Theory]
    [InlineData("\n")]
    [InlineData("\t")]
    [InlineData("\u2029")]
    public void Name_provider_and_bank_name_with_a_control_character_inside_are_rejected(string character)
    {
        var text = "My" + character + "money";

        Assert.Equal("Name cannot contain line breaks or tabs.", AccountRules.ValidateName(text));
        Assert.Equal("Provider cannot contain line breaks or tabs.", AccountRules.ValidateProvider(text));
        Assert.Equal("Bank name cannot contain line breaks or tabs.", AccountRules.ValidateBankName(text));
    }

    // TC-ACC-082: names are visible text.
    [Fact]
    public void Name_provider_and_bank_name_with_an_invisible_character_are_rejected()
    {
        const string text = "My\u200Bmoney";

        Assert.Equal("Name cannot contain invisible characters.", AccountRules.ValidateName(text));
        Assert.Equal("Provider cannot contain invisible characters.", AccountRules.ValidateProvider(text));
        Assert.Equal("Bank name cannot contain invisible characters.", AccountRules.ValidateBankName(text));
    }

    // TC-ACC-082: an optional bank name of only invisible characters is not stored as a name.
    [Fact]
    public void Bank_name_of_only_invisible_characters_is_rejected()
    {
        Assert.Equal("Bank name cannot contain invisible characters.", AccountRules.ValidateBankName("\u200B"));
    }
}
