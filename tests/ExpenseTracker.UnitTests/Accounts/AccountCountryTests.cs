using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

/// <summary>The country on the account form follows the number (US-ACC-01/AC3, TC-ACC-012).</summary>
public sealed class AccountCountryTests
{
    // Equivalence partitions: an IBAN of a known country (with separators and lower case, as typed), a domestic
    // number, a code that is no country, text too short to have a code, and nothing.
    [Theory]
    [InlineData("DE89370400440532013000", "DE")]
    [InlineData("de89 3704 0044 0532 0130 00", "DE")]
    [InlineData("BA393380001234567863", "BA")]
    [InlineData("DE", "DE")]
    [InlineData("3380001234567863", null)]
    [InlineData("XX89370400440532013000", null)]
    [InlineData("US89370400440532013000", null)]
    [InlineData("D", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Country_is_detected_from_the_first_two_letters(string? input, string? expected) =>
        Assert.Equal(expected, AccountNumberRules.DetectCountry(input));

    [Fact]
    public void Country_list_names_the_countries_by_their_english_name()
    {
        Assert.Contains(AccountNumberRules.Countries, c => c.Code == "BA" && c.Name == "Bosnia and Herzegovina");
        Assert.Contains(AccountNumberRules.Countries, c => c.Code == "DE" && c.Name == "Germany");
        Assert.DoesNotContain(AccountNumberRules.Countries, c => c.Code == "US");
    }

    [Fact]
    public void Country_list_has_every_country_once_and_is_sorted_by_name()
    {
        var codes = AccountNumberRules.Countries.Select(c => c.Code).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.Equal(AccountNumberRules.Countries.Select(c => c.Name).Order(StringComparer.Ordinal),
            AccountNumberRules.Countries.Select(c => c.Name));
    }
}
