using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>The form for an online account (US-ACC-05) and the switch between the two kinds of account.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class OnlineAccountFormTests : AccountsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-ACC-065")]
    public async Task The_account_type_switch_changes_the_fields_of_the_form()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await Expect(form.AccountType).ToHaveValueAsync("Bank");
        await Expect(form.Number).ToBeVisibleAsync();
        await Expect(form.Provider).ToHaveCountAsync(0);

        await form.AccountType.SelectOptionAsync("Online");
        await Expect(form.Provider).ToBeVisibleAsync();
        await Expect(form.Number).ToHaveCountAsync(0);
        await Expect(form.Country).ToHaveCountAsync(0);
        await Expect(form.Bank).ToHaveCountAsync(0);

        await form.AccountType.SelectOptionAsync("Bank");
        await Expect(form.Number).ToBeVisibleAsync();
        await Expect(form.Country).ToBeVisibleAsync();
        await Expect(form.Bank).ToBeVisibleAsync();
        await Expect(form.Provider).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-ACC-066")]
    public async Task An_online_account_with_a_provider_from_the_list_is_added_without_a_number()
    {
        var form = new AccountFormPage(Page);
        var list = new AccountsPage(Page);
        await form.GotoAsync();
        await form.AccountType.SelectOptionAsync("Online");

        // The built-in providers of US-ACC-05/AC3, written here as literals.
        var offered = await form.ProviderSuggestions.EvaluateAllAsync<string[]>("options => options.map(o => o.value)");
        Assert.That(offered, Is.SupersetOf(new[] { "PayPal", "AirCash", "Revolut", "Wise", "Skrill", "Payoneer" }));

        await form.FillOnlineAccountAsync("AirCash - KM", "AirCash");
        await form.SaveButton.ClickAsync();

        var row = list.Row("AirCash - KM");
        await Expect(row).ToHaveCountAsync(1, new() { Timeout = Timeouts.AppLoad });
        await Expect(row.GetByTestId("account-provider")).ToHaveTextAsync("AirCash");
        await Expect(row.GetByTestId("account-number")).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-ACC-068")]
    public async Task A_provider_is_required_for_an_online_account()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();

        await form.FillOnlineAccountAsync("AirCash - KM", "   ");
        await form.SaveButton.ClickAsync();

        await Expect(form.ProviderError).ToHaveTextAsync("Provider is required.");
        Assert.That(await Accounts.AccountsAsync(), Is.Empty);
    }

    [Test]
    [Property("TestCase", "TC-ACC-076")]
    public async Task A_double_click_on_Save_creates_one_online_account()
    {
        var form = new AccountFormPage(Page);
        await form.GotoAsync();
        await form.FillOnlineAccountAsync("AirCash - KM", "AirCash");

        await form.SaveButton.DblClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/accounts", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Accounts.AccountsAsync()).Count(a => a.Name == "AirCash - KM"), Is.EqualTo(1));
    }
}
