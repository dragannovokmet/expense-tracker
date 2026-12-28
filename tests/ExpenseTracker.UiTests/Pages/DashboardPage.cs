using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>The budget of one category with its bar.</summary>
public sealed class DashboardCategory(ILocator row)
{
    public ILocator Spent => row.GetByTestId("category-budget-spent");
    public ILocator Used => row.GetByTestId("category-budget-used");
    public ILocator Left => row.GetByTestId("category-budget-left");
    public ILocator Warning => row.GetByTestId("category-budget-warning");
    public ILocator ArchivedMark => row.GetByTestId("category-budget-archived");
    private ILocator Bar => row.GetByTestId("category-budget-bar");

    /// <summary>
    /// How much of its frame the bar fills, in percent: what is drawn, not what the page says it drew. The transition of
    /// the bar is ended first, so the width is the final one.
    /// </summary>
    public Task<double> FilledPercentAsync() => Bar.EvaluateAsync<double>("""
        bar => {
            bar.getAnimations().forEach(a => a.finish());
            return 100 * bar.getBoundingClientRect().width / bar.parentElement.getBoundingClientRect().width;
        }
        """);
}

/// <summary>A planned item that is not paid.</summary>
public sealed class DashboardItemToPay(ILocator row)
{
    public ILocator Date => row.GetByTestId("to-pay-date");
    public ILocator Amount => row.GetByTestId("to-pay-amount");
    public ILocator Pay => row.GetByTestId("to-pay-pay");
}

/// <summary>One of the latest expenses.</summary>
public sealed class DashboardExpense(ILocator row)
{
    public ILocator Date => row.GetByTestId("latest-date");
    public ILocator Merchant => row.GetByTestId("latest-merchant");
    public ILocator Description => row.GetByTestId("latest-description");
    public ILocator Category => row.GetByTestId("latest-category");
    public ILocator Amount => row.GetByTestId("latest-amount");
}

/// <summary>Page object for the dashboard, the start page. It offers locators and actions; assertions are in the tests.</summary>
public sealed class DashboardPage(IPage page)
{
    public const string Path = "/";

    public ILocator Title => page.GetByTestId("dashboard-title");
    public ILocator Month => page.GetByTestId("dashboard-month");
    public ILocator Previous => page.GetByTestId("dashboard-previous");
    public ILocator Next => page.GetByTestId("dashboard-next");
    public ILocator Results => page.GetByTestId("dashboard-results");
    public ILocator LoadError => page.GetByTestId("dashboard-error");
    public ILocator RetryButton => page.GetByTestId("dashboard-retry");

    public ILocator EmptyMessage => page.GetByTestId("dashboard-empty");
    public ILocator SetBudget => page.GetByTestId("dashboard-set-budget");
    public ILocator AddExpense => page.GetByTestId("dashboard-add-expense");
    public ILocator EditBudget => page.GetByTestId("dashboard-edit-budget");

    public ILocator Cards => page.GetByTestId("dashboard-cards");
    public ILocator Budget => page.GetByTestId("card-budget");
    public ILocator Spent => page.GetByTestId("card-spent");
    public ILocator Used => page.GetByTestId("card-used");
    public ILocator Remaining => page.GetByTestId("card-remaining");
    public ILocator Warning => page.GetByTestId("card-warning");
    public ILocator Average => page.GetByTestId("card-average");
    public ILocator NotStarted => page.GetByTestId("card-not-started");
    public ILocator PerDay => page.GetByTestId("card-per-day");
    public ILocator StillToPay => page.GetByTestId("card-still-to-pay");
    public ILocator NotIncluded => page.GetByTestId("dashboard-not-included");

    public ILocator NoCategoryBudgets => page.GetByTestId("category-budgets-none");
    public ILocator CategoryNames => page.GetByTestId("category-budget-name");

    /// <summary>The split bar and its parts, and the lines under it in the same order.</summary>
    public ILocator SplitBar => page.GetByTestId("split-bar");
    public ILocator SplitBarParts => page.GetByTestId("split-bar-part");
    public ILocator SplitRows => page.GetByTestId("split-row");
    public ILocator SplitNames => page.GetByTestId("split-name");
    public ILocator SplitAmounts => page.GetByTestId("split-amount");
    public ILocator SplitShares => page.GetByTestId("split-share");
    public ILocator NoSpending => page.GetByTestId("split-none");

    public ILocator SplitArchivedMark(string name) => SplitRows
        .Filter(new() { Has = page.GetByText(name, new() { Exact = true }) }).GetByTestId("split-archived");

    public ILocator ToPayDescriptions => page.GetByTestId("to-pay-description");
    public ILocator NothingToPay => page.GetByTestId("to-pay-none");
    public ILocator ToPayMore => page.GetByTestId("to-pay-more");
    public ILocator AllPlanned => page.GetByTestId("to-pay-all");

    public DashboardItemToPay ToPay(string description) => new(page.GetByTestId("to-pay-row")
        .Filter(new() { Has = page.GetByText(description, new() { Exact = true }) }));

    public ILocator LatestList => page.GetByTestId("latest-list");
    public ILocator LatestMerchants => page.GetByTestId("latest-merchant");
    public ILocator LatestCategories => page.GetByTestId("latest-category");
    public ILocator NoExpenses => page.GetByTestId("latest-none");
    public ILocator AllExpenses => page.GetByTestId("latest-all");

    public DashboardExpense Latest(string merchant) => new(page.GetByTestId("latest-row")
        .Filter(new() { Has = page.GetByText(merchant, new() { Exact = true }) }));

    public DashboardCategory Category(string name) => new(page.GetByTestId("category-budget")
        .Filter(new() { Has = page.GetByText(name, new() { Exact = true }) }));

    /// <summary>Opens the dashboard of the month, or of the current one, and waits until it is shown.</summary>
    public async Task GotoAsync(string? month = null)
    {
        await OpenAsync(month is null ? Path : $"{Path}?month={month}");
        await ShownAsync();
    }

    /// <summary>Opens an address and waits for the title only, for tests where the figures are not expected to appear.</summary>
    public async Task OpenAsync(string address = Path)
    {
        await page.GotoAsync(address);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Waits until a month is on the screen and no other one is loading.</summary>
    public Task ShownAsync() =>
        Expect(Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });

    /// <summary>Waits until the month is on the screen and the page accepts clicks again.</summary>
    public async Task ShowsAsync(string month)
    {
        await Expect(Month).ToHaveTextAsync(month, new() { Timeout = Timeouts.AppLoad });
        await ShownAsync();
    }
}
