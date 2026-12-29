using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>The account list (US-ACC-04/AC1, AC14, AC15, AC16).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccountListTests : AccountsUiTestBase
{
    // EG: the list must not carry the full number at all, not even hidden. The details page does (TC-ACC-050).
    [Test]
    [Property("TestCase", "TC-ACC-049")]
    public async Task The_list_shows_only_the_last_4_digits_of_a_number()
    {
        await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddBankAccountAsync("Njemački račun", AccountsApi.GermanIban);
        var list = new AccountsPage(Page);

        await list.GotoAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("Tekući račun").GetByTestId("account-number")).ToHaveTextAsync("****7863");
        await Expect(list.Row("Njemački račun").GetByTestId("account-number")).ToHaveTextAsync("****3000");

        var html = await Page.ContentAsync();
        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Not.Contain(AccountsApi.UniCredit));
            Assert.That(html, Does.Not.Contain("BA393380001234567863"));
            Assert.That(html, Does.Not.Contain(AccountsApi.GermanIban));
            Assert.That(html, Does.Not.Contain("3380 0012"));
        });
    }

    [Test]
    [Property("TestCase", "TC-ACC-063")]
    public async Task An_empty_list_says_so_and_offers_to_add_an_account()
    {
        var list = new AccountsPage(Page);
        var expenses = new ExpensesPage(Page);

        // The way a user gets here: the link in the top bar.
        await expenses.GotoAsync();
        await new NavBar(Page).AccountsLink.ClickAsync();

        await Expect(list.EmptyMessage).ToHaveTextAsync("No accounts yet.", new() { Timeout = Timeouts.AppLoad });
        await list.AddAccountButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{AccountFormPage.NewPath}");

        // Control: with an account, the list is shown and the message is not.
        await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await list.GotoAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.EmptyMessage).ToHaveCountAsync(0);
    }

    // Error guessing: an answer that cannot be read must not look like a list that still loads, or like an empty one.
    [Test]
    public async Task A_list_that_cannot_be_read_says_so_and_Try_again_shows_it()
    {
        await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var unreadable = await UnreadableAnswer.OnAsync(Page, "/api/accounts?");
        var list = new AccountsPage(Page);
        await Page.GotoAsync("/accounts");

        await Expect(list.Error)
            .ToContainTextAsync("Could not load the accounts. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(list.EmptyMessage).ToHaveCountAsync(0);

        unreadable.Active = false;
        await list.RetryButton.ClickAsync();
        await Expect(list.Row("Tekući račun")).ToHaveCountAsync(1);
        await Expect(list.Error).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-ACC-064")]
    public async Task Online_and_bank_accounts_are_shown_with_what_belongs_to_them()
    {
        await Accounts.AddOnlineAccountAsync("PayPal - EUR", "PayPal", "EUR");
        await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var list = new AccountsPage(Page);

        await list.GotoAsync();

        var paypal = list.Row("PayPal - EUR");
        await Expect(paypal.GetByTestId("account-provider")).ToHaveTextAsync("PayPal");
        await Expect(paypal.GetByTestId("account-currency")).ToHaveTextAsync("EUR");
        await Expect(paypal.GetByTestId("account-number")).ToHaveCountAsync(0);
        await Expect(paypal.GetByTestId("account-bank")).ToHaveCountAsync(0);

        var bank = list.Row("Tekući račun");
        await Expect(bank.GetByTestId("account-bank")).ToHaveTextAsync("UniCredit Bank");
        await Expect(bank.GetByTestId("account-number")).ToHaveTextAsync("****7863");
        await Expect(bank.GetByTestId("account-provider")).ToHaveCountAsync(0);
    }

    // ST: the filter is the way to reach an archived account (US-ACC-04/AC7: archived accounts are not in the default list).
    [Test]
    [Property("TestCase", "TC-ACC-059")]
    public async Task The_filter_shows_active_archived_or_all_accounts()
    {
        await Accounts.AddBankAccountAsync("Aktivni", AccountsApi.UniCredit);
        var archived = await Accounts.AddBankAccountAsync("Arhivirani", AccountsApi.Intesa);
        await Accounts.ArchiveAccountAsync(archived);
        var list = new AccountsPage(Page);

        await list.GotoAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("Aktivni")).ToHaveCountAsync(1);

        await list.StatusFilter.SelectOptionAsync("Archived");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("Arhivirani").GetByTestId("account-archived")).ToBeVisibleAsync();

        await list.StatusFilter.SelectOptionAsync("All");
        await Expect(list.Rows).ToHaveCountAsync(2);

        // Nothing archived for this filter: the message must not claim that there are no accounts at all.
        await Accounts.AddOnlineAccountAsync("PayPal - EUR", "PayPal", "EUR");
        await list.StatusFilter.SelectOptionAsync("Active");
        await Expect(list.Rows).ToHaveCountAsync(2);
    }

    // EG: the API cannot be reached. The page shows a message and a way to try again, and does not crash.
    [Test]
    [Property("TestCase", "TC-ACC-080")]
    public async Task When_the_list_cannot_be_loaded_the_page_says_so_and_can_try_again()
    {
        await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var list = new AccountsPage(Page);
        var fail = true;
        await Page.RouteAsync("**/api/accounts?status=*", async route =>
        {
            if (fail)
            {
                await route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" });
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await list.GotoAsync();
        await Expect(list.Error).ToContainTextAsync("Could not load the accounts. Try again.");

        fail = false;
        await list.RetryButton.ClickAsync();

        await Expect(list.Row("Tekući račun")).ToHaveCountAsync(1);
        await Expect(list.Error).ToHaveCountAsync(0);
    }
}
