using Microsoft.Playwright;

using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>The form for a new bank account (US-ACC-01, US-ACC-02). The number rules themselves are unit tests.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AddBankAccountFormTests : AccountsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-ACC-001")]
    public async Task Adding_a_bank_account_shows_it_in_the_list_with_its_bank_and_masked_number()
    {
        var form = new AccountFormPage(Page);
        var list = new AccountsPage(Page);

        await form.GotoAsync();

        // The defaults of the form (US-ACC-01/AC1).
        await Expect(form.Country).ToHaveValueAsync("BA");
        await Expect(form.Currency).ToHaveValueAsync("BAM");

        await form.FillBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/accounts", new() { Timeout = Timeouts.AppLoad });
        var row = list.Row("Tekući račun");
        await Expect(row).ToHaveCountAsync(1);
        await Expect(row.GetByTestId("account-bank")).ToHaveTextAsync("UniCredit Bank");
        await Expect(row.GetByTestId("account-currency")).ToHaveTextAsync("KM");
        await Expect(row.GetByTestId("account-number")).ToHaveTextAsync("****7863");
    }

    // EP + state transitions of the country field: an IBAN of another country, a BiH IBAN, no number.
    [Test]
    [Property("TestCase", "TC-ACC-012")]
    public async Task Country_follows_the_IBAN_and_is_locked_while_an_IBAN_is_typed()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await form.Number.FillAsync(AccountsApi.GermanIban);
        await Expect(form.Country).ToHaveValueAsync("DE");
        await Expect(form.Country).ToBeDisabledAsync();

        await form.Number.FillAsync("BA393380001234567863");
        await Expect(form.Country).ToHaveValueAsync("BA");
        await Expect(form.Country).ToBeDisabledAsync();

        await form.Number.FillAsync("");
        await Expect(form.Country).ToBeEnabledAsync();
        await form.Country.SelectOptionAsync(new SelectOptionValue { Label = "Germany" });
        await Expect(form.Country).ToHaveValueAsync("DE");
    }

    [Test]
    [Property("TestCase", "TC-ACC-023")]
    public async Task Currency_list_offers_KM_EUR_USD_and_CAD_with_KM_selected()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await Expect(form.Currency.Locator("option")).ToHaveTextAsync(["KM", "EUR", "USD", "CAD"]);
        await Expect(form.Currency).ToHaveValueAsync("BAM");
    }

    // One value per rule is enough here: the rules are unit tested, the form only has to show their messages.
    [Test]
    [Property("TestCase", "TC-ACC-024")]
    public async Task Validation_messages_are_shown_next_to_their_fields_and_nothing_is_saved()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        // Empty name, number with a changed check digit.
        await form.Number.FillAsync("3380001234567864");
        await form.SaveButton.ClickAsync();

        await Expect(form.NameError).ToHaveTextAsync("Name is required.");
        await Expect(form.NumberError).ToHaveTextAsync("Account number is not valid (check digits do not match).");

        // A name, no number.
        await form.Name.FillAsync("Tekući račun");
        await form.Number.FillAsync("");
        await form.SaveButton.ClickAsync();

        await Expect(form.NameError).ToHaveCountAsync(0);
        await Expect(form.NumberError).ToHaveTextAsync("Account number is required.");

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{AccountFormPage.NewPath}");
        Assert.That(await Accounts.AccountsAsync(), Is.Empty, "Nothing may be saved when the form shows errors.");
    }

    // The server refuses what the form cannot know (a duplicate) and the form shows it next to the field.
    [Test]
    [Property("TestCase", "TC-ACC-014")]
    public async Task A_duplicate_number_in_the_same_currency_is_reported_next_to_the_number()
    {
        await Accounts.AddBankAccountAsync(AccountsApi.UniqueName(), AccountsApi.UniCredit);
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await form.FillBankAccountAsync(AccountsApi.UniqueName(), "338-000-12345678-63");
        await form.SaveButton.ClickAsync();

        await Expect(form.NumberError).ToHaveTextAsync("You already have an account with this number.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{AccountFormPage.NewPath}");
    }

    // EG: a name is data from the user, shown in the list. It must be shown as text, never run.
    [Test]
    [Property("TestCase", "TC-ACC-025")]
    public async Task An_account_name_with_HTML_is_shown_as_text()
    {
        const string name = """<b>Plata</b><img src=x onerror="window.__xss=1">""";
        var form = new AccountFormPage(Page);
        var list = new AccountsPage(Page);
        await form.GotoAsync();

        await form.FillBankAccountAsync(name, AccountsApi.UniCredit);
        await form.SaveButton.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(1, new() { Timeout = Timeouts.AppLoad });
        await Expect(list.Rows.First.GetByTestId("account-name")).ToHaveTextAsync(name);
        await Expect(list.Rows.First.Locator("b, img")).ToHaveCountAsync(0);
        Assert.That(await Page.EvaluateAsync<bool>("() => window.__xss === undefined"), Is.True, "The script in the name must not run.");
    }

    [Test]
    [Property("TestCase", "TC-ACC-029")]
    public async Task A_recognized_bank_is_shown_and_cannot_be_changed()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await form.Number.FillAsync(AccountsApi.UniCredit);

        await Expect(form.Bank).ToHaveValueAsync("UniCredit Bank");
        await Expect(form.Bank).Not.ToBeEditableAsync();
    }

    // EP: a number that is valid but whose bank code is not in the catalog, and the control with a known code.
    [Test]
    [Property("TestCase", "TC-ACC-030")]
    public async Task An_unknown_bank_code_leaves_the_bank_to_the_user()
    {
        var form = new AccountFormPage(Page);
        var list = new AccountsPage(Page);
        await form.GotoAsync();

        await form.FillBankAccountAsync("Moj račun", AccountsApi.UnknownBank);
        await Expect(form.Bank).ToHaveValueAsync("");
        await Expect(form.Bank).ToBeEditableAsync();

        await form.Bank.FillAsync("Moja banka");
        await form.SaveButton.ClickAsync();

        await Expect(list.Row("Moj račun").GetByTestId("account-bank")).ToHaveTextAsync("Moja banka", new() { Timeout = Timeouts.AppLoad });
    }

    [Test]
    [Property("TestCase", "TC-ACC-032")]
    public async Task A_bank_name_typed_before_is_offered_again()
    {
        await Accounts.AddBankAccountAsync(AccountsApi.UniqueName(), AccountsApi.UnknownBank, bankName: "Moja banka");
        var form = new AccountFormPage(Page);

        await form.GotoAsync();

        await Expect(form.BankSuggestions).ToHaveCountAsync(1);
        await Expect(form.BankSuggestions.First).ToHaveAttributeAsync("value", "Moja banka");
    }

    // EG: the second click comes before the first answer. The form is the protection, so it is tried here too.
    [Test]
    [Property("TestCase", "TC-ACC-076")]
    public async Task A_double_click_on_Save_creates_one_bank_account()
    {
        var name = AccountsApi.UniqueName();
        var form = new AccountFormPage(Page);
        await form.GotoAsync();
        await form.FillBankAccountAsync(name, AccountsApi.UniCredit);

        await form.SaveButton.DblClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/accounts", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Accounts.AccountsAsync()).Count(a => a.Name == name), Is.EqualTo(1));
    }
}
