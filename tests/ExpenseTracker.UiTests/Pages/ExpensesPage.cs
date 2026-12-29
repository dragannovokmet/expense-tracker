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

    public ILocator List => page.GetByTestId("expense-list");
    public ILocator Rows => page.GetByTestId("expense-row");
    public ILocator TotalCount => page.GetByTestId("total-count");
    public ILocator Results => page.GetByTestId("expense-results");

    public ILocator FiltersButton => page.GetByTestId("toggle-filters");
    public ILocator Filters => page.GetByTestId("expense-filters");

    public ILocator Search => page.GetByLabel("Search");
    public ILocator MinimumAmount => page.GetByLabel("Minimum amount");
    public ILocator MaximumAmount => page.GetByLabel("Maximum amount");
    public ILocator AmountError => page.GetByTestId("amount-error");
    public ILocator ApplyFilters => page.GetByTestId("apply-filters");
    public ILocator ClearFilters => page.GetByTestId("clear-filters");

    public ILocator AddExpenseLink => page.GetByTestId("add-expense");
    public ILocator ExportButton => page.GetByTestId("export-expenses");
    public ILocator ExportError => page.GetByTestId("export-error");
    public ILocator LoadError => page.GetByTestId("expenses-error");
    public ILocator RetryButton => page.GetByTestId("expenses-retry");

    public ILocator From => page.GetByLabel("From");
    public ILocator To => page.GetByLabel("To", new() { Exact = true });
    public ILocator PeriodError => page.GetByTestId("period-error");
    public ILocator SearchError => page.GetByTestId("search-error");
    public ILocator SortBy => page.GetByLabel("Sort by");
    public ILocator Order => page.GetByLabel("Order");
    public ILocator PerPage => page.GetByLabel("Per page");
    public ILocator Totals => page.GetByTestId("totals");

    /// <summary>A check box of the filters (a category, a payment method or an account, "No account"), found by its label.</summary>
    public ILocator FilterOption(string label) => Filters.GetByLabel(label, new() { Exact = true });

    public ILocator PreviousPage => page.GetByTestId("page-previous");
    public ILocator NextPage => page.GetByTestId("page-next");
    public ILocator PageInfo => page.GetByTestId("page-info");

    /// <summary>The row of the expense that has this text in one of its cells (the merchant is enough to find it).</summary>
    public ILocator Row(string text) => Rows.Filter(new() { HasText = text });

    /// <summary>The amounts of the rows on the screen, in the order of the list, as shown (<c>KM 35.58</c>).</summary>
    public async Task<IReadOnlyList<string>> AmountsAsync() =>
        [.. (await page.GetByTestId("expense-amount").AllTextContentsAsync()).Select(t => t.Trim())];

    /// <summary>The merchants of the rows on the screen, in the order of the list (tests give every expense its own merchant).</summary>
    public async Task<IReadOnlyList<string>> MerchantsAsync() =>
        [.. (await page.GetByTestId("expense-merchant").AllTextContentsAsync()).Select(t => t.Trim())];

    /// <summary>Opens the filters, which are closed every time the list is opened. Their fields can be used after this.</summary>
    public async Task OpenFiltersAsync()
    {
        await FiltersButton.ClickAsync();
        await Expect(Filters).ToBeVisibleAsync();
    }

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
