using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.UnitTests.Accounts;

public sealed class BankCatalogTests
{
    // TC-ACC-026: both forms of a number give the same bank. The names are written here by hand.
    [Theory]
    [InlineData("3380001234567863", "UniCredit Bank")]
    [InlineData("BA393380001234567863", "UniCredit Bank")]
    [InlineData("1540001234567810", "Intesa Sanpaolo Banka")]
    [InlineData("BA391540001234567810", "Intesa Sanpaolo Banka")]
    [InlineData("1990001234567814", "Sparkasse Bank")]
    [InlineData("BA391990001234567814", "Sparkasse Bank")]
    public void Bank_is_recognized_from_both_forms_of_the_number(string input, string bankName)
    {
        Assert.Equal(bankName, Recognize(input)?.Name);
    }

    // TC-ACC-030 (unit part): a valid number with a code that is not in the catalog.
    [Fact]
    public void Unknown_bank_code_is_not_recognized()
    {
        Assert.Null(Recognize("9990001234567842"));
    }

    // TC-ACC-031 (unit part): a German bank code that starts with 338 is not UniCredit.
    [Theory]
    [InlineData("DE78338000000123456789")]
    [InlineData("DE89370400440532013000")]
    public void Foreign_number_is_not_recognized(string iban)
    {
        Assert.Null(Recognize(iban));
    }

    // US-ACC-02/AC1 and TC-ACC-028 (consistency part).
    [Fact]
    public void Every_bank_code_has_3_digits_and_is_unique()
    {
        Assert.NotEmpty(BankCatalog.All);
        Assert.All(BankCatalog.All, bank => Assert.Matches("^[0-9]{3}$", bank.Code));
        Assert.Equal(BankCatalog.All.Count, BankCatalog.All.Select(bank => bank.Code).Distinct().Count());
    }

    // US-ACC-02/AC1: the lookup works for every code. The IBAN is not a valid account number;
    // only the position of the bank code matters here. Names are checked above.
    [Fact]
    public void Every_bank_code_in_the_catalog_is_recognized()
    {
        Assert.All(BankCatalog.All, bank =>
            Assert.Equal(bank, BankCatalog.Recognize($"BA39{bank.Code}0000000000000")));
    }

    private static Bank? Recognize(string input)
    {
        var number = AccountNumberRules.Check(input).Number;
        Assert.NotNull(number);

        return BankCatalog.Recognize(number);
    }
}
