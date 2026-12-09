using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

public sealed class AccountNumberRulesTests
{
    // Expected messages are copied from the acceptance criteria (US-ACC-01), and the numbers from the
    // test cases, where their check digits were computed outside the app.
    private const string RequiredMessage = "Account number is required.";
    private const string CheckDigitsMessage = "Account number is not valid (check digits do not match).";
    private const string UnknownCountryMessage = "Unknown IBAN country code.";
    private const string BiHFormatMessage = "Account number format is not valid for Bosnia and Herzegovina.";

    // TC-ACC-003, equivalence partitioning: valid domestic numbers.
    [Theory]
    [InlineData("3380001234567863", "BA393380001234567863")]
    [InlineData("1540001234567810", "BA391540001234567810")]
    [InlineData("1990001234567814", "BA391990001234567814")]
    public void Valid_domestic_number_is_stored_as_an_IBAN(string input, string stored)
    {
        AssertValid(input, stored, "BA");
    }

    // TC-ACC-003: a changed digit and two swapped digits.
    [Theory]
    [InlineData("3380001234567864")]
    [InlineData("3380001234567836")]
    public void Domestic_number_with_wrong_check_digits_is_rejected(string input)
    {
        AssertRejected(input, CheckDigitsMessage);
    }

    // TC-ACC-003, boundary value analysis on the length (16), and a letter inside.
    [Theory]
    [InlineData("338000123456786")]    // 15 digits
    [InlineData("33800012345678631")]  // 17 digits
    [InlineData("33800012345A7863")]
    public void Domestic_number_in_the_wrong_format_is_rejected(string input)
    {
        AssertRejected(input, BiHFormatMessage);
    }

    // TC-ACC-004: valid IBANs.
    [Theory]
    [InlineData("BA393380001234567863", "BA")]
    [InlineData("BA391540001234567810", "BA")]
    [InlineData("BA391990001234567814", "BA")]
    [InlineData("BA399990001234567842", "BA")]
    [InlineData("DE89370400440532013000", "DE")]
    [InlineData("GB82WEST12345698765432", "GB")]
    [InlineData("FR1420041010050500013M02606", "FR")]
    [InlineData("NO9386011117947", "NO")]
    public void Valid_IBAN_is_accepted(string iban, string countryCode)
    {
        AssertValid(iban, iban, countryCode);
    }

    // TC-ACC-004: one changed character, two swapped characters, check digits outside 02–98.
    [Theory]
    [InlineData("DE89370400440532013001")]
    [InlineData("DE89370400440532103000")]
    [InlineData("GB82WSET12345698765432")]
    [InlineData("DE00370400440532013000")]
    [InlineData("DE01370400440532013000")]
    [InlineData("DE99370400440532013000")]
    public void IBAN_with_wrong_check_digits_is_rejected(string iban)
    {
        AssertRejected(iban, CheckDigitsMessage);
    }

    // TC-ACC-005, error guessing: every valid BiH IBAN has the check digits 39.
    [Theory]
    [InlineData("BA383380001234567863")]
    [InlineData("BA403380001234567863")]
    public void BiH_IBAN_with_check_digits_other_than_39_is_rejected(string iban)
    {
        AssertRejected(iban, CheckDigitsMessage);
    }

    // TC-ACC-006, boundary value analysis: the exact length of a country passes.
    [Theory]
    [InlineData("BA393380001234567863", "BA")]              // 20
    [InlineData("DE89370400440532013000", "DE")]            // 22
    [InlineData("NO9386011117947", "NO")]                   // 15, the shortest
    [InlineData("LC55HEMM000100010012001200023015", "LC")]  // 32, the longest IbanNet knows
    public void IBAN_of_the_exact_length_is_accepted(string iban, string countryCode)
    {
        AssertValid(iban, iban, countryCode);
    }

    // TC-ACC-006: one character shorter and one longer.
    [Theory]
    [InlineData("BA39338000123456786", "Bosnia and Herzegovina")]
    [InlineData("BA3933800012345678631", "Bosnia and Herzegovina")]
    [InlineData("DE8937040044053201300", "Germany")]
    [InlineData("DE893704004405320130001", "Germany")]
    [InlineData("NO938601111794", "Norway")]
    [InlineData("NO93860111179471", "Norway")]
    [InlineData("LC55HEMM00010001001200120002301", "Saint Lucia")]
    [InlineData("LC55HEMM0001000100120012000230151", "Saint Lucia")]
    public void IBAN_of_the_wrong_length_is_rejected(string iban, string country)
    {
        AssertRejected(iban, $"IBAN has the wrong length for {country}.");
    }

    // TC-ACC-007: no such country, and a real country without IBAN.
    [Theory]
    [InlineData("XX89370400440532013000")]
    [InlineData("US89370400440532013000")]
    public void IBAN_with_an_unknown_country_code_is_rejected(string iban)
    {
        AssertRejected(iban, UnknownCountryMessage);
    }

    // TC-ACC-008: correct check digits, but a letter where BiH allows only digits.
    // The valid counterpart with letters (GB) is in Valid_IBAN_is_accepted.
    [Fact]
    public void IBAN_that_breaks_the_format_of_its_country_is_rejected()
    {
        AssertRejected("BA1833800012345A7863", BiHFormatMessage);
    }

    // TC-ACC-009: separators and letter case do not matter.
    [Theory]
    [InlineData("ba39 3380 0012 3456 7863")]
    [InlineData("BA39-3380-0012-3456-7863")]
    [InlineData("338-000-12345678-63")]
    [InlineData("338 000 12345678 63")]
    [InlineData("BA39  3380--0012 3456 7863")]
    [InlineData("BA39\t3380 0012\t3456 7863")]
    [InlineData("  BA393380001234567863  ")]
    public void Number_is_normalized_before_it_is_checked_and_stored(string input)
    {
        AssertValid(input, "BA393380001234567863", "BA");
    }

    // TC-ACC-010: characters other than digits, letters, spaces and hyphens.
    [Theory]
    [InlineData("338/000/12345678/63")]
    [InlineData("338.000.12345678.63")]
    [InlineData("3380001234567863,")]
    [InlineData("338_000_12345678_63")]
    public void Number_with_other_characters_is_rejected(string input)
    {
        AssertRejected(input, BiHFormatMessage);
    }

    // TC-ACC-022: nothing but separators counts as empty.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("- -")]
    public void Empty_number_is_rejected(string? input)
    {
        AssertRejected(input, RequiredMessage);
    }

    // TC-ACC-013 (unit part): the domestic format is only for BiH.
    [Fact]
    public void Domestic_number_for_another_country_is_rejected()
    {
        var result = AccountNumberRules.Check("3380001234567863", "DE");

        Assert.Equal("Account number format is not valid for Germany.", result.NumberError);
        Assert.Null(result.Number);
    }

    // TC-ACC-013 (unit part): an IBAN decides the country.
    [Fact]
    public void Country_that_does_not_match_the_IBAN_is_a_country_error()
    {
        var mismatch = AccountNumberRules.Check("DE89370400440532013000", "BA");
        var match = AccountNumberRules.Check("DE89370400440532013000", "DE");

        Assert.NotNull(mismatch.CountryError);
        Assert.Null(mismatch.NumberError);
        Assert.Null(mismatch.Number);
        Assert.True(match.IsValid);
    }

    // US-ACC-01/AC8: shown in groups of 4.
    [Theory]
    [InlineData("BA393380001234567863", "BA39 3380 0012 3456 7863")]
    [InlineData("NO9386011117947", "NO93 8601 1117 947")]
    public void Stored_number_is_shown_in_groups_of_4(string stored, string shown)
    {
        Assert.Equal(shown, AccountNumberRules.Format(stored));
    }

    private static void AssertValid(string input, string stored, string countryCode)
    {
        Assert.Equal(new AccountNumberResult(stored, countryCode), AccountNumberRules.Check(input));
    }

    private static void AssertRejected(string? input, string message)
    {
        Assert.Equal(new AccountNumberResult(null, null, message), AccountNumberRules.Check(input));
    }
}
