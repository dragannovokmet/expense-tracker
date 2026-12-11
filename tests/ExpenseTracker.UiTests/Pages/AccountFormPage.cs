using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>
/// Page object for the account form. The same form is on the new account page and, for changes, on the account
/// details page, so its locators are in one place.
/// </summary>
public sealed class AccountFormPage(IPage page)
{
    public const string NewPath = "/accounts/new";

    public ILocator Heading => page.GetByTestId("new-account-title");
    public ILocator Form => page.GetByTestId("account-form");
    public ILocator AccountType => page.GetByLabel("Account type");
    // Exact: "Card name" also contains the word "name" when the card form is open on the same page.
    public ILocator Name => page.GetByLabel("Name", new() { Exact = true });
    public ILocator Number => page.GetByLabel("Account number");
    public ILocator Country => page.GetByLabel("Country");
    public ILocator Bank => page.GetByLabel("Bank", new() { Exact = true });
    public ILocator Provider => page.GetByLabel("Provider");
    public ILocator Currency => page.GetByLabel("Currency");
    public ILocator SaveButton => page.GetByTestId("save");
    public ILocator CancelButton => page.GetByTestId("cancel");

    public ILocator NameError => page.GetByTestId("name-error");
    public ILocator NumberError => page.GetByTestId("number-error");
    public ILocator CountryError => page.GetByTestId("country-error");
    public ILocator BankError => page.GetByTestId("bank-error");
    public ILocator ProviderError => page.GetByTestId("provider-error");
    public ILocator FormError => page.GetByTestId("form-error");

    /// <summary>The names offered in the list of the Bank or Provider field (the user's own, and for providers the built-in ones).</summary>
    public ILocator BankSuggestions => page.Locator("#own-banks option");
    public ILocator ProviderSuggestions => page.Locator("#providers option");

    public async Task GotoAsync()
    {
        await page.GotoAsync(NewPath);
        await Expect(Heading).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    public async Task FillBankAccountAsync(string name, string number, string? currency = null, string? bankName = null)
    {
        await Name.FillAsync(name);
        await Number.FillAsync(number);

        if (currency is not null)
        {
            await Currency.SelectOptionAsync(currency);
        }

        if (bankName is not null)
        {
            await Bank.FillAsync(bankName);
        }
    }

    public async Task FillOnlineAccountAsync(string name, string provider, string? currency = null)
    {
        await AccountType.SelectOptionAsync("Online");
        await Name.FillAsync(name);
        await Provider.FillAsync(provider);

        if (currency is not null)
        {
            await Currency.SelectOptionAsync(currency);
        }
    }
}
