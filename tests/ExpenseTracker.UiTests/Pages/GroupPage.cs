using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the page of one group.</summary>
public sealed class GroupPage(IPage page)
{
    public ILocator Title => page.GetByTestId("group-title");
    public ILocator Period => page.GetByTestId("group-period");
    public ILocator Note => page.GetByTestId("group-note");
    public ILocator Totals => page.GetByTestId("group-totals");
    public ILocator EmptyMessage => page.GetByTestId("group-empty");
    public ILocator NotFound => page.GetByTestId("group-not-found");
    public ILocator Error => page.GetByTestId("group-error");
    public ILocator RetryButton => page.GetByTestId("group-retry");
    public ILocator EditButton => page.GetByTestId("edit-group");
    public ILocator DeleteButton => page.GetByTestId("delete-group");

    public ILocator AddExpensesButton => page.GetByTestId("add-expenses");
    public ILocator ActionError => page.GetByTestId("action-error");
    public ILocator RemoveButton(string merchant) =>
        page.GetByRole(AriaRole.Button, new() { Name = $" {merchant}" });

    public ILocator Expenses => page.GetByTestId("group-expense");
    public ILocator Dates => page.GetByTestId("expense-date");
    public ILocator Merchants => page.GetByTestId("expense-merchant");
    public ILocator Categories => page.GetByTestId("expense-category");
    public ILocator Amounts => page.GetByTestId("expense-amount");

    public static string AddressOf(Guid id) => $"/groups/{id}";

    public async Task GotoAsync(Guid id)
    {
        await page.GotoAsync(AddressOf(id));
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Waits for the page of a group, whatever its ID is.</summary>
    public Task ShownAsync(string name) => Expect(Title).ToHaveTextAsync(name, new() { Timeout = Timeouts.AppLoad });
}
