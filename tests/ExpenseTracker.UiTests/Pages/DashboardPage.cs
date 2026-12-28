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
