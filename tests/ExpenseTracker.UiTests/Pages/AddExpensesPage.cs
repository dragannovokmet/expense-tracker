using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for choosing expenses for a group.</summary>
public sealed class AddExpensesPage(IPage page)
{
    public ILocator Title => page.GetByTestId("add-expenses-title");
    public ILocator Search => page.GetByLabel("Search", new() { Exact = true });
    public ILocator SearchButton => page.GetByTestId("search-expenses");
    public ILocator SearchError => page.GetByTestId("search-error");
    public ILocator AddButton => page.GetByTestId("add-chosen");
    public ILocator ChosenCount => page.GetByTestId("chosen-count");
    public ILocator ActionError => page.GetByTestId("action-error");
    public ILocator NothingToAdd => page.GetByTestId("expenses-nothing-to-add");
    public ILocator NoResults => page.GetByTestId("expenses-no-results");
    public ILocator LoadError => page.GetByTestId("expenses-error");
    public ILocator RetryButton => page.GetByTestId("expenses-retry");

    public ILocator Rows => page.GetByTestId("choose-row");
    public ILocator Merchants => page.GetByTestId("expense-merchant");
    public ILocator Categories => page.GetByTestId("expense-category");
    public ILocator PageInfo => page.GetByTestId("page-info");
    public ILocator NextButton => page.GetByTestId("page-next");
    public ILocator PreviousButton => page.GetByTestId("page-previous");

    /// <summary>The checkbox of the expense with this merchant, found by its label.</summary>
    public ILocator Choice(string merchant) => page.GetByRole(AriaRole.Checkbox, new() { Name = $" {merchant}," });

    public static string AddressOf(Guid groupId) => $"/groups/{groupId}/add";

    public async Task GotoAsync(Guid groupId)
    {
        await page.GotoAsync(AddressOf(groupId));
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
