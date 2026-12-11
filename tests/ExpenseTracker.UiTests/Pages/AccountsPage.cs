using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the account list.</summary>
public sealed class AccountsPage(IPage page)
{
    public const string Path = "/accounts";

    public ILocator Title => page.GetByTestId("accounts-title");
    public ILocator AddAccountButton => page.GetByTestId("add-account");
    public ILocator StatusFilter => page.GetByLabel("Show");
    public ILocator Rows => page.GetByTestId("account-row");
    public ILocator EmptyMessage => page.GetByTestId("accounts-empty");
    public ILocator Error => page.GetByTestId("accounts-error");
    public ILocator RetryButton => page.GetByTestId("accounts-retry");

    /// <summary>The row of the account with this name.</summary>
    public ILocator Row(string name) =>
        Rows.Filter(new() { Has = page.GetByTestId("account-name").GetByText(name, new() { Exact = true }) });

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Waits until the list has been loaded (a list or the empty message is shown, not "Loading...").</summary>
    public async Task WaitUntilLoadedAsync() =>
        await Expect(page.GetByTestId("accounts-loading")).ToHaveCountAsync(0, new() { Timeout = Timeouts.AppLoad });
}
