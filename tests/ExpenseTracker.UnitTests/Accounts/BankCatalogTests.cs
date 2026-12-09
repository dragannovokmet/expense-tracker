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

    // The sourced codes on 2026-12-08, written here by hand (US-ACC-02 notes).
    private static readonly (string Code, string Name)[] SourcedBanks =
    [
        ("101", "Privredna banka Sarajevo"),
        ("102", "Union banka"),
        ("132", "NLB Banka"),
        ("134", "ASA Banka"),
        ("141", "Bosna Bank International"),
        ("154", "Intesa Sanpaolo Banka"),
        ("161", "Raiffeisen Bank"),
        ("186", "ZiraatBank BH"),
        ("194", "ProCredit Bank"),
        ("199", "Sparkasse Bank"),
        ("306", "Addiko Bank"),
        ("338", "UniCredit Bank"),
        ("551", "UniCredit Bank"),
        ("552", "Addiko Bank"),
        ("554", "Naša banka"),
        ("555", "Nova banka"),
        ("562", "NLB Banka"),
        ("567", "Atos Bank"),
        ("571", "Banka Poštanska štedionica"),
        ("572", "MF banka"),
    ];

    // TC-ACC-028: none missing, none extra, the same name for each code.
    [Fact]
    public void Catalog_contains_exactly_the_sourced_banks()
    {
        Assert.Equal(
            SourcedBanks,
            BankCatalog.All.Select(bank => (bank.Code, bank.Name)).OrderBy(bank => bank.Code, StringComparer.Ordinal));
    }

    // TC-ACC-028: consistency of the codes.
    [Fact]
    public void Every_bank_code_has_3_digits_and_is_unique()
    {
        Assert.All(BankCatalog.All, bank => Assert.Matches("^[0-9]{3}$", bank.Code));
        Assert.Equal(BankCatalog.All.Count, BankCatalog.All.Select(bank => bank.Code).Distinct().Count());
    }

    // TC-ACC-027: a valid number built with every code, as a domestic number and as an IBAN.
    [Fact]
    public void Every_bank_code_in_the_catalog_is_recognized()
    {
        Assert.All(BankCatalog.All, bank =>
        {
            var domestic = DomesticNumber(bank.Code);

            Assert.Equal(bank, Recognize(domestic));
            Assert.Equal(bank, Recognize("BA39" + domestic));
        });
    }

    // Bank code, branch, account number and 2 check digits (98 minus the remainder by 97).
    private static string DomesticNumber(string bankCode)
    {
        var digits = bankCode + "00012345678";
        var checkDigits = 98 - (long.Parse(digits + "00") % 97);

        return digits + checkDigits.ToString("00");
    }

    private static Bank? Recognize(string input)
    {
        var number = AccountNumberRules.Check(input).Number;
        Assert.NotNull(number);

        return BankCatalog.Recognize(number);
    }
}
