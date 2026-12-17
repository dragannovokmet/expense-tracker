using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the expense list. It offers locators and actions; assertions are in the tests.</summary>
public sealed class ExpensesPage(IPage page)
{
    public const string Path = "/expenses";

    public ILocator Title => page.GetByTestId("expenses-title");
    public ILocator EmptyMessage => page.GetByTestId("expenses-empty");
    public ILocator NoResultsMessage => page.GetByTestId("expenses-no-results");

    public ILocator Rows => page.GetByTestId("expense-row");
    public ILocator TotalCount => page.GetByTestId("total-count");
    public ILocator Results => page.GetByTestId("expense-results");

    public ILocator Search => page.GetByLabel("Search");
    public ILocator MinimumAmount => page.GetByLabel("Minimum amount");
    public ILocator MaximumAmount => page.GetByLabel("Maximum amount");
    public ILocator AmountError => page.GetByTestId("amount-error");
    public ILocator ApplyFilters => page.GetByTestId("apply-filters");
    public ILocator ClearFilters => page.GetByTestId("clear-filters");

    public ILocator PreviousPage => page.GetByTestId("page-previous");
    public ILocator NextPage => page.GetByTestId("page-next");
    public ILocator PageInfo => page.GetByTestId("page-info");

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
