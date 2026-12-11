using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>The details of an account: reveal, change, archive and delete (US-ACC-04, US-ACC-05).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccountDetailsTests : AccountsUiTestBase
{
    // The number was added as a domestic number with hyphens. It is shown the same way whatever the form it came in.
    [Test]
    [Property("TestCase", "TC-ACC-050")]
    public async Task The_full_number_is_shown_only_after_Reveal_and_always_in_groups_of_4()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", "338-000-12345678-63");
        var details = new AccountDetailsPage(Page);

        await details.GotoAsync(id);

        await Expect(details.Number).ToHaveTextAsync("****7863");
        Assert.That(await Page.ContentAsync(), Does.Not.Contain("3380 0012"), "The number must not be in the page before Reveal.");

        await details.RevealButton.ClickAsync();
        await Expect(details.Number).ToHaveTextAsync("BA39 3380 0012 3456 7863");

        await details.HideButton.ClickAsync();
        await Expect(details.Number).ToHaveTextAsync("****7863");
    }

    [Test]
    [Property("TestCase", "TC-ACC-051")]
    public async Task Renaming_an_account_shows_the_new_name_on_the_page_and_in_the_list()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        var list = new AccountsPage(Page);
        await details.GotoAsync(id);

        await details.EditButton.ClickAsync();
        await details.Form.Name.FillAsync("Plata");
        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Title).ToHaveTextAsync("Plata");
        await list.GotoAsync();
        await Expect(list.Row("Plata")).ToHaveCountAsync(1);
        await Expect(list.Row("Tekući račun")).ToHaveCountAsync(0);
        // Partial: the part with an expense paid from the account comes with the expenses.
    }

    // EP: a number of another known bank, of a bank that is not in the catalog, of another country.
    [Test]
    [Property("TestCase", "TC-ACC-055")]
    public async Task The_bank_is_recognized_again_when_the_number_changes()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);
        await Expect(details.Bank).ToHaveTextAsync("UniCredit Bank");

        // Another known bank.
        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.Intesa);
        await Expect(details.Form.Bank).ToHaveValueAsync("Intesa Sanpaolo Banka");
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Bank).ToHaveTextAsync("Intesa Sanpaolo Banka");

        // A bank that is not in the catalog: UniCredit is gone and the field can be typed in.
        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.UnknownBank);
        await Expect(details.Form.Bank).ToHaveValueAsync("");
        await Expect(details.Form.Bank).ToBeEditableAsync();
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Number).ToHaveTextAsync("****7842");
        await Expect(details.Bank).ToHaveTextAsync("");

        // Another country.
        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.GermanIban);
        await Expect(details.Form.Country).ToHaveValueAsync("DE");
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Country).ToHaveTextAsync("Germany");
        await Expect(details.Bank).ToHaveTextAsync("");
        // Partial: the bank on the expenses of the account comes with the expenses.
    }

    // EG: the edit form of a saved account has no switch for the type; a type is fixed once saved.
    [Test]
    [Property("TestCase", "TC-ACC-071")]
    public async Task The_edit_form_of_a_saved_account_has_no_type_switch()
    {
        var bank = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var online = await Accounts.AddOnlineAccountAsync("AirCash - KM");
        var details = new AccountDetailsPage(Page);

        await details.GotoAsync(bank);
        await details.EditButton.ClickAsync();
        await Expect(details.Form.Form).ToBeVisibleAsync();
        await Expect(details.Form.AccountType).ToHaveCountAsync(0);

        await details.GotoAsync(online);
        await details.EditButton.ClickAsync();
        await Expect(details.Form.Provider).ToHaveValueAsync("AirCash");
        await Expect(details.Form.AccountType).ToHaveCountAsync(0);
    }

    // ST: active -> archived -> active, then delete (an account without expenses).
    [Test]
    [Property("TestCase", "TC-ACC-058")]
    public async Task An_account_can_be_archived_restored_and_deleted_from_its_page()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        var list = new AccountsPage(Page);
        await details.GotoAsync(id);

        await details.ArchiveButton.ClickAsync();
        await Expect(details.Archived).ToBeVisibleAsync();
        await Expect(details.RestoreButton).ToBeVisibleAsync();

        await details.RestoreButton.ClickAsync();
        await Expect(details.Archived).ToHaveCountAsync(0);
        await Expect(details.ArchiveButton).ToBeVisibleAsync();

        // Cancel keeps the account; confirming deletes it and leads back to the list.
        await details.DeleteButton.ClickAsync();
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That(await Accounts.AccountsAsync(), Has.Count.EqualTo(1));

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{AccountsPage.Path}", new() { Timeout = Timeouts.AppLoad });
        await Expect(list.EmptyMessage).ToHaveTextAsync("No accounts yet.");
        Assert.That(await Accounts.AccountsAsync(), Is.Empty);
    }

    // EG: an account that does not exist looks the same as one of another user (US-AUTH-04/AC4).
    [Test]
    [Property("TestCase", "TC-ACC-073")]
    public async Task An_account_that_is_not_the_users_is_shown_as_not_found()
    {
        var other = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.ApiBaseUrl });
        Guid othersId;
        try
        {
            var email = UniqueEmail();
            var register = await other.PostAsync("/api/auth/register", new() { DataObject = new { email, password = Password } });
            Assert.That(register.Status, Is.EqualTo(201), "Setup: the other user must be created.");
            othersId = await new AccountsApi(other).AddBankAccountAsync("Tuđi račun", AccountsApi.UniCredit);
        }
        finally
        {
            await other.DisposeAsync();
        }
        var details = new AccountDetailsPage(Page);

        await Page.GotoAsync(AccountDetailsPage.PathOf(othersId));
        await Expect(details.NotFound).ToHaveTextAsync("Account not found.", new() { Timeout = Timeouts.AppLoad });
        await Expect(details.Title).ToHaveCountAsync(0);

        await Page.GotoAsync(AccountDetailsPage.PathOf(Guid.NewGuid()));
        await Expect(details.NotFound).ToHaveTextAsync("Account not found.", new() { Timeout = Timeouts.AppLoad });
    }
}
